using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>The skipper puts his own lines on.</b> He is alone: he brings her alongside first, leaves the wheel, walks
    /// the washboard to her bow fitting, throws, makes fast, goes aft and does the stern line. Then he goes up the
    /// ladder, after the passenger if the passenger is going. A hull whose rig names no fittings, or whose deck was
    /// never measured, keeps the one line <see cref="MakeTheLinesFast"/> always gave her.
    /// </summary>
    public sealed partial class ArrivalOpening
    {
        /// <summary>His pose while he works, as the mesh figure takes it: a clip and its frame. Says where the hands
        /// are drawn, which is where a line in them starts.</summary>
        private sealed class WorkingPose : IFigureLoad
        {
            public string State { get; private set; }
            public int Frame { get; private set; }
            public Vector2 Hand { get; private set; }
            public bool HandKnown { get; private set; }

            public CharacterCarryPoseDef.Row Sockets => new CharacterCarryPoseDef.Row
                { SocketLeft = "carry_L", SocketRight = "carry_R", BodyBone = "pelvis" };

            public void Set(IsoCharacterSprite who, string state, float at01)
            {
                CharacterSkinDef skin = who != null && who.Visual != null ? who.Visual.Skin : null;
                if (state == null || skin == null || !skin.DrawsAsMesh(state) || !skin.TryGetClip(state, out var clip))
                {
                    State = null;
                    HandKnown = false;
                    return;
                }
                State = state;
                Frame = Mathf.Clamp(Mathf.FloorToInt(at01 * clip.FrameCount), 0, clip.FrameCount - 1);
            }

            public void Place(Matrix4x4 figure, Vector3 left, Vector3 right, Vector3 body, int drawnFrame)
            {
                Hand = figure.MultiplyPoint3x4(right);
                HandKnown = true;
            }
        }

        [Header("The skipper goes ashore")]
        [Tooltip("How long (s) he stands back from the ladder with his lines on, for the passenger to go first.")]
        [Min(0f)] [SerializeField] private float _afterYouSeconds = 3f;
        [Tooltip("How far (m) aft of the ladder he stands back.")]
        [Min(0f)] [SerializeField] private float _standBackMetres = 1.4f;
        [Tooltip("How far (m) in from the cleat he then stands on the dock.")]
        [Min(0f)] [SerializeField] private float _standOnDockMetres = 0.9f;

        private readonly List<DockLine> _dockLines = new List<DockLine>(3);
        private PrivateHullCleat[] _hers;
        private RopeWork _ropeWork;
        private WorkingPose _workPose;
        private bool _ropeWorkHonest;
        private bool _haulsIn;
        private Vector2 _thrownFrom;
        private bool _wasInTheAir;

        private enum GoingAshore { Not, StandingBack, AfterYou, ToTheLadder, Gone }
        private GoingAshore _going;
        private float _afterYouTimer;
        private WashboardCrossing _hisCrossing;
        private SkipperAshore _skipperAshore;

        /// <summary>The skipper at his lines, or null: before he leaves the wheel, and on a hull he need not.</summary>
        public RopeWork RopeWork => _ropeWork;
        /// <summary>He is on the ladder or about to be, so nobody else starts down or up it.</summary>
        public bool SkipperHasTheLadder
            => _going == GoingAshore.ToTheLadder || (_skipperAshore != null && _skipperAshore.OnTheLadder);
        public bool SkipperIsAshore => _skipperAshore != null && !_skipperAshore.OnTheLadder;
        public BoatMooring Mooring => _mooring;
        /// <summary>Where she is to lie. Only once her passage is laid.</summary>
        public BerthPilot.Berth BerthPose => _pilotage.Berth;

        private bool WorkingTheLines => _ropeWork != null;

        private float _lyingShort;
        private bool _noRopeWork;

        /// <summary>She has come to rest beside her berth without closing the last of it: her way ran out at the
        /// mark while she was still crabbing in. Nothing more comes of waiting, so he puts his lines on and hauls
        /// her in to her place. True once he is at it.</summary>
        private bool HauledInFromHere(float dt)
        {
            if (_noRopeWork) return false;
            bool lies = _pilotage.Phase == PilotagePhase.Alongside && BerthingPilot.IsStopped(_helm.Velocity)
                        && WithinTheHaul();
            _lyingShort = lies ? _lyingShort + dt : 0f;
            if (_lyingShort < GameServices.DockLines.LiesShortSeconds) return false;
            if (!BeginTheRopeWork(honest: true)) { _noRopeWork = true; return false; }
            _boat.Stop();
            _boat.enabled = false;
            return true;
        }

        /// <summary>Near enough to her berth, and straight enough, to be hauled in to it on her lines.</summary>
        private bool WithinTheHaul()
            => Vector2.Distance(_helm.Position, _pilotage.Berth.Position) <= GameServices.DockLines.HaulFromMetres
               && Mathf.Abs(ArrivalPilot.Wrap180(_helm.HeadingDegrees - _berthHeadingDegrees))
                  <= _pilotage.Alongside.HeadingToleranceDegrees;

        private bool BeginTheRopeWork(bool honest)
        {
            if (_mooring == null || _pilotage == null || _skipper == null || _skipper.Boat == null) return false;
            if (_cabin == null || !FindTheSkipper() || _skipperSkin == null) return false;
            if (!TryHelmStation(out Vector3 wheel)) return false;
            BoatDeckDef deck = BoatDeckAreas.Resolve(_boatRoot.gameObject);
            _hers = PrivateHullCleat.Of(_boatRoot, _skipper.Boat, deck);
            if (_hers.Length == 0) return false;

            _haulsIn = honest || WithinTheHaul();      // by the stopwatch too, when her lines can bring her in
            Vector2 place = _helm.Position;
            float heading = _helm.HeadingDegrees;
            BerthPilot.Berth berth = _pilotage.Berth;
            float side = Vector2.Dot(-berth.Seaward, BerthPilot.Starboard(_berthHeadingDegrees));
            var fittings = new Vector2[_hers.Length];
            for (int i = 0; i < fittings.Length; i++) fittings[i] = _hers[i].LocalMetres;
            DockLineSettings s = GameServices.DockLines;
            // For where she will lie once hauled in, which is her berth; tied up by the stopwatch, where she is if that is too far.
            DockLinePlan.Choose(fittings, _skipper.Boat.LengthMeters, _haulsIn ? berth.Position : place,
                                _haulsIn ? _berthHeadingDegrees : heading, side, MooringCleats.Active, s, _dockLines);
            if (_dockLines.Count == 0) return false;

            var jobs = new RopeWork.Job[_dockLines.Count];
            for (int i = 0; i < jobs.Length; i++)
                jobs[i] = new RopeWork.Job(fittings[_dockLines[i].Fitting],
                                           DockLinePlan.ToLocal(_dockLines[i].Ashore.WorldPosition, place, heading));
            _ropeWork = new RopeWork(deck, wheel, jobs, s);
            _ropeWorkHonest = honest;
            _workPose = new WorkingPose();
            _pilotage.Moor(_helm);                // his hands are off the wheel: no more steering, no going round
            Debug.Log($"[ArrivalOpening] alongside; the skipper leaves the wheel with {jobs.Length} lines to put on.");
            return true;
        }

        private void TickTheRopeWork()
        {
            if (_ropeWork.Now == RopeWork.Beat.Done) return;
            int line = _ropeWork.Line;
            bool caught = _ropeWork.Tick(Time.deltaTime);
            DrawTheLooseLine();
            if (caught) PutOn(_dockLines[line], last: line == _dockLines.Count - 1);
            if (_ropeWork.Now != RopeWork.Beat.Done) return;

            _mooring.EaseForTheTide(LowestWaterLevel());
            _scopeEased = true;
            TiedUp(_ropeWorkHonest);
            _mooredTimer = _mooredBeatSeconds;    // the lines going on were the beat
            Debug.Log($"[ArrivalOpening] {_mooring.LineCount} lines on in {_ropeWork.TotalSeconds:F1} s.");
        }

        private void PutOn(in DockLine line, bool last)
        {
            PrivateHullCleat hers = _hers[line.Fitting];
            float scope = MooringLineMath.Span(hers.WorldPosition, hers.ElevationMeters,
                                               line.Ashore.WorldPosition, line.Ashore.ElevationMeters)
                          + GameServices.DockLines.FirstSlackMetres;
            _linesFast |= _mooring.AddLine(hers, line.Ashore, scope);
            // Both ends held: the last of the gap is hauled in on them. Tied up by the stopwatch she lies where she is.
            if (last && _mooring.LineCount > 1)
            {
                if (_haulsIn) _mooring.LieAt(_pilotage.Berth.Position, _berthHeadingDegrees);
                else _mooring.LieAt(_boatRoot.position);
            }
        }

        private void DrawTheLooseLine()
        {
            if (_ropeWork.Now != RopeWork.Beat.Throwing) { _mooring.HideLooseLine(); _wasInTheAir = false; return; }
            DockLine line = _dockLines[_ropeWork.Line];
            Vector2 hand = HisHand();
            if (_ropeWork.InTheAir && !_wasInTheAir) _thrownFrom = hand;
            _wasInTheAir = _ropeWork.InTheAir;
            Vector2 tip = _ropeWork.InTheAir
                ? BoatMooring.FlightAt(_thrownFrom, line.Ashore.WorldPosition,
                                       GameServices.DockLines.FlightRiseMetres, _ropeWork.Flight01)
                : hand;
            _mooring.ShowLooseLine(_hers[line.Fitting], tip, _ropeWork.InTheAir ? 0.4f : 1f, coilInHand: !_ropeWork.InTheAir);
        }

        private Vector2 HisHand()
        {
            if (_workPose != null && _workPose.HandKnown) return _workPose.Hand;
            // Drawn as a sprite: about where a throwing hand is above his feet.
            return _skipperFigure != null ? (Vector2)_skipperFigure.position + Vector2.up : (Vector2)_boatRoot.position;
        }

        /// <summary>Where he is and what he is at, in place of the wheel.</summary>
        private void PoseAtTheLines(ref Vector3 stand, float heading)
        {
            stand = _ropeWork.Stand;
            _skipperSkin.HoldHeading(heading + _ropeWork.Bearing);
            _skipperSkin.HoldSpeed(_ropeWork.WalkSpeed);
            string clip = _ropeWork.Now switch
            {
                RopeWork.Beat.Throwing => CharacterClipStateMap.Toss,
                RopeWork.Beat.MakingFast => CharacterClipStateMap.Haul,
                _ => !_ropeWork.Climbing ? null
                    : _ropeWork.ClimbingUp ? CharacterClipStateMap.Board : CharacterClipStateMap.BoardDown,
            };
            _skipperSkin.FigureLoad = _workPose;
            _workPose.Set(_skipperSkin, clip, _ropeWork.Beat01);
        }

        // ---- and then ashore ----------------------------------------------------------------------------------

        /// <summary>Every frame once his lines are on, the passenger ashore or not.</summary>
        private void TickTheSkipperGoingAshore(float dt)
        {
            if (_ropeWork == null || _boatRoot == null) return;
            if (_skipperAshore != null)
            {
                // Her region switched off and on again stands him on her deck anew; he is ashore.
                if (_skipperRenderer != null && _skipperRenderer.enabled) _skipperRenderer.enabled = false;
                _skipperAshore.Tick(dt);
                return;
            }
            if (_phase != Phase.Moored && _phase != Phase.HandedOver) return;
            if (_going == GoingAshore.StandingBack || _going == GoingAshore.ToTheLadder) _ropeWork.Tick(dt);

            switch (_going)
            {
                case GoingAshore.Not:
                    if (!TryHisCrossing(out _hisCrossing)) { _going = GoingAshore.Gone; return; }
                    _ropeWork.GoTo(new Vector2(_hisCrossing.Cap.x, _hisCrossing.Cap.y - _standBackMetres));
                    _going = GoingAshore.StandingBack;
                    break;
                case GoingAshore.StandingBack:
                    if (_ropeWork.Now == RopeWork.Beat.Done) _going = GoingAshore.AfterYou;
                    break;
                case GoingAshore.AfterYou:
                    _afterYouTimer += dt;
                    if (_stepping || (_phase == Phase.Moored && _afterYouTimer < _afterYouSeconds)) return;
                    _ropeWork.GoTo(_hisCrossing.Cap);
                    _going = GoingAshore.ToTheLadder;
                    break;
                case GoingAshore.ToTheLadder:
                    if (_ropeWork.Now != RopeWork.Beat.Done) return;
                    _going = GoingAshore.Gone;
                    if (TryHisCrossing(out _hisCrossing)) StepUpTheLadder();
                    break;
            }
        }

        private bool TryHisCrossing(out WashboardCrossing path)
        {
            path = default;
            if (HullVisual() == null || HullVisual().Deck == null || !HullVisual().Deck.HasWashboards()) return false;
            if (!BoardingLadders.TryFindNearestNow(_stepAshore, GameServices.LadderBoarding.LadderReachMetres,
                                                   out IBoardingLadder ladder)) return false;
            if (_boatRoot.GetComponentInChildren<IHullMeshRenderer>()?.PosedMesh == null) return false;
            Vector2 at = DeckAreaMath.WorldToDeck(ladder.WorldPosition - (Vector2)_boatRoot.position, 0f,
                                                  DrawnHeadingDegrees(), BakeElevationDegrees());
            float water = _boatRoot.GetComponent<IHullTideRide>()?.WaterlineNow() ?? 0f;
            return WashboardCrossing.TryCreate(HullVisual(), at, water, ladder, out path,
                Vector2.Distance(ladder.WorldPosition, _stepAshore) / GameServices.DockLines.WalkMetresPerSecond);
        }

        private void StepUpTheLadder()
        {
            // By the cleat his last line went to, clear of the ladder's head, looking at his boat.
            Vector2 cleat = _dockLines[_dockLines.Count - 1].Ashore.WorldPosition;
            Vector2 inland = -_pilotage.Berth.Seaward;
            _skipperAshore = new SkipperAshore(_skipper.Id, _skipper.Skipper, transform,
                _boatRoot.GetComponentInChildren<IHullMeshRenderer>().PosedMesh, _hisCrossing, _stepAshore,
                cleat + inland * _standOnDockMetres, ArrivalPilot.CompassOf(_pilotage.Berth.Seaward),
                GameServices.DockLines.WalkMetresPerSecond);
            if (_skipperRenderer != null) _skipperRenderer.enabled = false;
        }

        /// <summary>Whoever listens for his words looks where he is now.</summary>
        private Transform WhereHeIs() => _skipperAshore != null ? _skipperAshore.Figure : SkipperTransform();
    }
}
