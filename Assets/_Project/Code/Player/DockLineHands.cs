using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The player at her dock lines.</b> Beside a cleat, aboard or ashore, one press of the rope button throws the
    /// line that belongs there, or lets go the one that is on it; then he walks to the other end and does the next.
    /// Which line goes where is <see cref="DockLineHand"/>'s. He is seen doing it: he bends to the cleat and the
    /// line changes when his hand is on it, and a thrown one leaves his hand in the throw and is fast when it lands.
    /// With the painter in his hand on the dock he makes that fast and throws nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DockLineHands : MonoBehaviour
    {
        private enum Doing { Nothing, Reaching, LineInHand, Throwing, InTheAir }

        private readonly List<DockLine> _on = new List<DockLine>(4);
        private PrivateHullCleat[] _hers = System.Array.Empty<PrivateHullCleat>();
        private Vector2[] _fittings = System.Array.Empty<Vector2>();
        private BoatDeckDef _deckDef;
        private Transform _boat;
        private BoatMooring _mooring;
        private BoatController _controller;

        private Doing _doing;
        private DockLine _line;
        private bool _fromTheDock, _pressWaits;
        private float _seconds;
        private Vector2 _from;

        /// <summary>He has a line in hand or in the air.</summary>
        public bool IsBusy => _doing != Doing.Nothing;

        /// <summary>What a press would do now.</summary>
        public DockLineOffer Offer { get; private set; }

        private void OnDisable()
        {
            Drop();
            Offer = DockLineOffer.None;
            _pressWaits = false;
            RopeActionClaim.Reset();
        }

        /// <summary>Once a frame from the one who reads the keys. True when the press was for a line.</summary>
        public bool Tick(ControlMode mode, BoatController boat, BoatMooring mooring, DeckWalkController deck,
                         bool pressed, float dt)
        {
            Bind(boat, mooring);
            if (_doing != Doing.Nothing) GoOn(dt);

            Offer = _doing == Doing.Nothing ? OfferNow(mode, deck) : DockLineOffer.None;
            bool his = _doing != Doing.Nothing || Offer.Press != DockLinePress.Nothing;
            RopeActionClaim.IsClaimed = his;
            bool offered = _doing == Doing.Nothing && his;
            _pressWaits = offered && (_pressWaits || pressed);
            bool refused = false;
            // Pressed while he still straightens from the last one: done when his hands are free, never lost.
            if (_pressWaits && HandActs.FigureOf(Actor)?.IsReaching != true)
            {
                _pressWaits = false;
                refused = !Begin(mode, deck);
            }
            return pressed && his && !refused;
        }

        private void Bind(BoatController boat, BoatMooring mooring)
        {
            Transform root = boat != null ? boat.transform : null;
            BoatDeckDef deck = root != null ? BoatDeckAreas.Resolve(root.gameObject) : null;
            if (root == _boat && deck == _deckDef && mooring == _mooring) return;
            Drop();
            _boat = root;
            _deckDef = deck;
            _mooring = mooring;
            _controller = boat;
            _hers = boat != null ? PrivateHullCleat.Of(root, boat.Hull, deck) : System.Array.Empty<PrivateHullCleat>();
            _fittings = new Vector2[_hers.Length];
            for (int i = 0; i < _hers.Length; i++) _fittings[i] = _hers[i].LocalMetres;
        }

        // ---- what there is to do here -------------------------------------------------------------------------

        private DockLineOffer OfferNow(ControlMode mode, DeckWalkController deck)
        {
            if (_mooring == null || _boat == null || _hers.Length == 0 || !_boat.gameObject.activeInHierarchy) return DockLineOffer.None;
            if (_controller.Velocity.sqrMagnitude > 1f) return DockLineOffer.None;       // not while she makes way
            DockLineSettings s = GameServices.DockLines;
            Vector2 place = _boat.position;
            float heading = -_boat.eulerAngles.z;
            if (mode == ControlMode.OnDeck)
            {
                if (deck == null || transform.parent != _boat) return DockLineOffer.None;
                int nearest = -1;
                float least = s.HandReachMetres;
                for (int i = 0; i < _fittings.Length; i++)
                {
                    float away = Vector2.Distance(deck.DeckLocalPosition, _fittings[i]);
                    if (away > least) continue;
                    least = away;
                    nearest = i;
                }
                if (nearest < 0) return DockLineOffer.None;
                ReadLines();
                return DockLineHand.AtHerFitting(nearest, _fittings, place, heading, MooringCleats.Active, _on, s);
            }
            if (mode != ControlMode.OnFoot) return DockLineOffer.None;
            if (!MooringCleats.TryFindNearestNow(transform.position, CleatSide.Shore, s.HandReachMetres, out IMooringCleat cleat))
                return DockLineOffer.None;
            ReadLines();
            return DockLineHand.AtTheDock(cleat, _fittings, place, heading, _on, s);
        }

        private void ReadLines()
        {
            _on.Clear();
            for (int i = 0; i < _mooring.LineCount; i++)
            {
                IMooringCleat hers = _mooring.LineBoatCleat(i);
                int fitting = -1;
                for (int f = 0; f < _hers.Length; f++) if (hers != null && _hers[f].Id == hers.Id) { fitting = f; break; }
                _on.Add(new DockLine(fitting >= 0 ? DockLineHand.KindOf(fitting, _fittings) : DockLineKind.Bow, fitting,
                                     _mooring.LineShoreCleat(i)));
            }
        }

        // ---- the press ----------------------------------------------------------------------------------------

        private bool Begin(ControlMode mode, DeckWalkController deck)
        {
            _line = Offer.Line;
            _fromTheDock = mode == ControlMode.OnFoot;
            HandDeed deed = Offer.Press == DockLinePress.LetGo ? LetItGo
                          : _fromTheDock && _mooring.IsHeld ? MakeThePainterFast : (HandDeed)TakeItUp;
            _doing = Doing.Reaching;
            Vector2 at = transform.position;
            float height = 0f;
            if (_fromTheDock) at = _line.Ashore.WorldPosition;
            else if (_line.Fitting >= 0)
            {
                // Her fitting as if it stood on the boards he stands on.
                height = _hers[_line.Fitting].LocalMetres.z - deck.DeckHeightMeters;
                IBoatHullPresenter hull = BoatHullPresenterHost.Resolve(_boat.gameObject);
                at += DeckAreaMath.DeckToWorld(_fittings[_line.Fitting] - deck.DeckLocalPosition, 0f,
                    hull != null ? hull.DrawnHeadingDegrees() : -_boat.eulerAngles.z,
                    hull != null ? hull.BakeElevationDegrees : DeckAreaMath.PlanViewElevationDegrees);
            }
            var reach = new HandReach(HandMove.Take, height > 0.45f ? HandPlace.Waist : HandPlace.Handle, at);
            InteractActor actor = Actor;
            IHandFigure figure = HandActs.FigureOf(actor);
            if (figure == null) { deed(actor); return true; }         // nobody to show it: it is done all the same
            if (figure.TryReach(reach, deed)) return true;
            _doing = Doing.Nothing;
            // His arms are full. The painter needs no hand at the bollard: it is laid down or taken up where he stands.
            if (_fromTheDock && _mooring.IsMoored) return false;
            EventBus.Publish(new DevNotice(CarryMath.Message(CarryRefusal.HandsFull)));
            return true;
        }

        private InteractActor Actor => InteractActorProbe.Has ? InteractActorProbe.Current
            : new InteractActor(transform.position, Vector2.zero, _fromTheDock ? InteractContext.OnFoot : InteractContext.OnDeck);

        private PrivateHullCleat Hers => _line.Fitting >= 0 && _line.Fitting < _hers.Length ? _hers[_line.Fitting] : null;

        private void LetItGo(in InteractActor _)
        {
            _doing = Doing.Nothing;
            IMooringCleat hers = null;
            for (int i = 0; i < _mooring.LineCount; i++)
                if (ReferenceEquals(_mooring.LineShoreCleat(i), _line.Ashore)
                    && (Hers == null || _mooring.LineBoatCleat(i).Id == Hers.Id)) { hers = _mooring.LineBoatCleat(i); break; }
            if (hers != null && _mooring.LetGo(hers)) _mooring.LayCoil(hers);
        }

        private void MakeThePainterFast(in InteractActor _)
        {
            _doing = Doing.Nothing;
            PutOn();
        }

        private void TakeItUp(in InteractActor _)
        {
            _mooring.TakeCoil(Hers);
            _doing = Doing.LineInHand;
            _seconds = 0f;
        }

        // ---- and the throw ------------------------------------------------------------------------------------

        private void GoOn(float dt)
        {
            if (_mooring == null || _boat == null || Hers == null && _doing != Doing.Reaching) { Drop(); return; }
            DockLineSettings s = GameServices.DockLines;
            InteractActor actor = Actor;
            IHandFigure figure = HandActs.FigureOf(actor);
            _seconds += dt;
            switch (_doing)
            {
                case Doing.Reaching:
                    if (figure == null || !figure.IsReaching) _doing = Doing.Nothing;       // he thought better of it
                    return;
                case Doing.LineInHand:
                    Show(Hand, 1f, inHand: true);
                    if (figure != null && figure.IsReaching) return;
                    _doing = Doing.Throwing;
                    Vector2 to = Target;
                    if (figure == null) { LetFly(actor); return; }
                    if (!figure.TryReach(new HandReach(HandMove.Put, HandPlace.Throw, to), LetFly)) PutDown();
                    return;
                case Doing.Throwing:
                    Show(Hand, 1f, inHand: true);
                    if (figure != null && !figure.IsReaching) PutDown();     // broken off before it left his hand
                    return;
                case Doing.InTheAir:
                    float t = s.FlightSeconds > 0f ? _seconds / s.FlightSeconds : 1f;
                    if (t < 1f) { Show(BoatMooring.FlightAt(_from, Target, s.FlightRiseMetres, t), 0.4f, inHand: false); return; }
                    _mooring.HideLooseLine();
                    _doing = Doing.Nothing;
                    PutOn();
                    return;
            }
        }

        private void LetFly(in InteractActor _)
        {
            _from = Hand;
            _seconds = 0f;
            _doing = Doing.InTheAir;
        }

        private Vector2 Target => _fromTheDock ? _mooring.PicturedFitting(Hers) : _line.Ashore.WorldPosition;

        // About where a throwing hand is above his feet.
        private Vector2 Hand => (Vector2)transform.position + Vector2.up;

        private void Show(Vector2 tip, float sag01, bool inHand)
        {
            // Thrown from the dock the standing end is the bollard's, and the coil goes to her.
            if (_fromTheDock) _mooring.ShowLooseLine(_line.Ashore, tip, sag01, inHand);
            else _mooring.ShowLooseLine(Hers, tip, sag01, inHand);
        }

        private void PutOn()
        {
            PrivateHullCleat hers = Hers;
            if (hers == null) return;
            float scope = MooringLineMath.Span(hers.WorldPosition, hers.ElevationMeters, _line.Ashore.WorldPosition,
                                               _line.Ashore.ElevationMeters) + GameServices.DockLines.FirstSlackMetres;
            _mooring.TakeCoil(hers);
            if (!_mooring.AddLine(hers, _line.Ashore, scope)) { _mooring.LayCoil(hers); return; }
            if (_mooring.LineCount > 1) _mooring.LieAlongTheDock();
            _mooring.EaseForTheTide(BoatMooring.LowestWater());      // he leaves her slack enough to go down with the water
        }

        private void PutDown()
        {
            PrivateHullCleat hers = Hers;
            Drop();
            if (_mooring != null && hers != null) _mooring.LayCoil(hers);
        }

        private void Drop()
        {
            if (_mooring != null && _doing >= Doing.LineInHand) _mooring.HideLooseLine();
            _doing = Doing.Nothing;
        }
    }
}
