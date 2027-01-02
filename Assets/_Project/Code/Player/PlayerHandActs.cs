using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The player's body doing what his hands do.</b> The rule and the clock are Core's
    /// (<see cref="HandActs"/>, <see cref="HandActRun"/>); this only lends them his feet, his heading, his keys
    /// and his figure. Before the clip (default order) so he is planted on the frame of the press.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-20)]
    public sealed class PlayerHandActs : MonoBehaviour, IHandFigure
    {
        private readonly HandActRun _run = new HandActRun();
        private HandActDef _def;
        private IReachingFeet _walk;
        private DeckWalkController _deck;
        private DeckRiderVisual _faces;   // aboard, while he bends
        private IsoCharacterSprite _character;
        private IReachingHands _hands;

        private float _bearing;        // from his feet to the thing, fixed as he begins to bend
        private bool _holdsHeading;
        private bool _keyStillDown;    // he was walking when he pressed: that is not walking away
        private bool _again;
        private float _againArc;
        private IReachingFeet _feet;   // his own ashore, his own on a deck; null where he only turns his hands to it
        private Transform _stoodOn;
        private Vector2 _stoodAt;      // where that was: a boat goes on under him while he bends
        private string _region, _beganIn;   // the place last reported standing round him, and where the act began

        // Between a chest and his bucket the hand makes two movements, and what it carries is seen in it from the end of
        // the one to the end of the other.
        // To make room for it, the rod in that hand goes on his back first.
        private enum Leg { Only, FromTheBucket, ToTheBucket, ToHisBack }
        private Leg _leg;
        private bool _twoLegs, _seenInHand;
        private HandReach _whole;
        private HandDeed _wholeDeed;
        private CarryHandSide _wholeHand;

        public bool IsReaching => _run.Active;

        ICarrier IHandFigure.Hands => _hands as ICarrier;

        /// <summary>The run itself: what the figure, the tests and the film read.</summary>
        public HandActRun Run => _run;

        public void Configure(HandActDef def) => _def = def;

        private void Awake()
        {
            if (TryGetComponent(out PlayerWalkController walk)) _walk = walk;   // the deck's feet answer to the same name
            TryGetComponent(out _deck);
            TryGetComponent(out _character);
            TryGetComponent(out _hands);
        }

        private void OnEnable()
        {
            HandActs.Register(InteractActor.LocalPlayerKey, this);
            EventBus.Subscribe<RegionReported>(OnRegionReported);
        }

        private void OnDisable()
        {
            End();
            HandActs.Unregister(InteractActor.LocalPlayerKey, this);
            EventBus.Unsubscribe<RegionReported>(OnRegionReported);
        }

        private void OnRegionReported(RegionReported now) => _region = now.RegionId;

        public bool TryReach(in HandReach reach, HandDeed atContact)
        {
            HandActDef def = _def != null ? _def : HandActDef.Shipped;
            if (def == null || _run.Active || !isActiveAndEnabled || atContact == null) return false;
            // A long fish needs both hands free, and hangs from one of them by the jaw: that one takes it.
            bool both = NeedsBoth(in reach);
            if (!def.TryRow(in reach, both, out HandActDef.Row row)) return false;
            if (!both && _hands != null && _hands.ArmsFull) return false;

            _feet = FeetNow;
            _again = false;
            _stoodOn = transform.parent;
            _beganIn = _region;
            _stoodAt = _stoodOn != null ? (Vector2)_stoodOn.position : Vector2.zero;
            _keyStillDown = _feet != null && _feet.AskedMove.sqrMagnitude > 0.0001f;
            _twoLegs = _seenInHand = false;
            ICarriable tool = _hands?.GivesWayTo(in reach);
            if (tool != null && def.TryRow(HandPlace.Back, false, out HandActDef.Row behind))
            {
                _whole = reach;
                _wholeDeed = atContact;
                _leg = Leg.ToHisBack;
                var there = new HandReach(HandMove.Put, HandPlace.Back, transform.position, tool);
                _run.Begin(in there, in behind, _hands.HandFor(in there, Heading), def.ComeLimitSeconds, (in InteractActor _) => _hands.PutOnBack(tool));
            }
            else BeginWhole(def, in reach, row, both, atContact);
            Advance(0f);   // close enough already: he is bending on the frame of the press
            return true;
        }

        private void BeginWhole(HandActDef def, in HandReach reach, HandActDef.Row row, bool both, HandDeed atContact)
        {
            row.ComesToIt |= reach.ComesUp;
            Vector2 to = reach.At - (Vector2)transform.position;
            float toward = to.sqrMagnitude > 0.0025f ? IsoGround.BearingDegrees(to) : Heading;
            CarryHandSide hand = both ? CarryHandSide.Both : _hands != null ? _hands.HandFor(in reach, toward) : CarryHandSide.Right;
            // Set down low, a load for both arms leaves them when the set-down clip lets go of it.
            if (both && reach.Stands != null && reach.Place == HandPlace.Ground && reach.Move == HandMove.Put
                && _hands != null && _hands.TrySetDownRelease(out float lets, out float ends))
            {
                row.ContactSeconds = lets;
                row.FreeSeconds = row.LengthSeconds = ends;
            }
            _whole = reach;
            _wholeHand = hand;
            _twoLegs = reach.GoesAcross && _hands != null && def.TryRow(HandPlace.OtherHand, false, out _);
            _leg = _twoLegs && reach.Move == HandMove.Put ? Leg.FromTheBucket : Leg.Only;
            _seenInHand = false;
            // How near he must stand is this body's own reach; the row's numbers are for a figure drawn without one.
            if (row.ComesToIt && !reach.HasFeet && _hands != null && _hands.TryPalmAtContact(in row, hand, out float palm, out float turn))
            {
                row.PalmMeters = palm;
                row.PalmTurnDegrees = turn;
            }
            _wholeDeed = _twoLegs ? (in InteractActor now) => MeetTheChest(atContact, in now) : atContact;
            if (_leg == Leg.FromTheBucket) BeginAcross(def, HandMove.Take, (in InteractActor _) => _seenInHand = true);
            else _run.Begin(in reach, in row, hand, def.ComeLimitSeconds, _wholeDeed);
        }

        private static bool NeedsBoth(in HandReach reach)
            => reach.BothArms || reach.Thing != null && HandSlots.NeedsBothHands(reach.Thing) && reach.Thing is not CarriableCatch;

        private void BeginAcross(HandActDef def, HandMove move, HandDeed atContact)
        {
            def.TryRow(HandPlace.OtherHand, false, out HandActDef.Row row);
            var reach = new HandReach(move, HandPlace.OtherHand, transform.position);
            _run.Begin(in reach, in row, _wholeHand, def.ComeLimitSeconds, atContact);
        }

        private void MeetTheChest(HandDeed deed, in InteractActor now)
        {
            _seenInHand = _whole.Move == HandMove.Take;
            if (_seenInHand) _hands.HoldBucketPicture(true);   // it shows the fish once the hand has put it in
            deed(now);
        }

        // The movement is over: on to the other half, if there is one and he is staying.
        private bool NextLeg()
        {
            if ((!_twoLegs && _leg != Leg.ToHisBack) || Leaving(false)) return false;
            HandActDef def = _def != null ? _def : HandActDef.Shipped;
            if (_leg == Leg.ToHisBack)
            {
                bool both = NeedsBoth(in _whole);
                HandReach whole = _whole;
                if (!def.TryRow(in whole, both, out HandActDef.Row its)) return false;
                BeginWhole(def, in whole, its, both, _wholeDeed);
                return true;
            }
            if (_leg == Leg.FromTheBucket)
            {
                _leg = Leg.Only;
                def.TryRow(_whole.Place, false, out HandActDef.Row row);
                _run.Begin(in _whole, in row, _wholeHand, def.ComeLimitSeconds, _wholeDeed);
                return true;
            }
            if (_leg != Leg.Only || !_seenInHand) return false;
            _leg = Leg.ToTheBucket;
            BeginAcross(def, HandMove.Put, (in InteractActor _) => { _seenInHand = false; _hands.HoldBucketPicture(false); });
            return true;
        }

        /// <summary>The catch his hand is seen to carry between a chest and his bucket.</summary>
        internal bool TryAcross(out CatchItem item, out CarryHandSide hand)
        {
            item = _whole.Across;
            hand = _wholeHand;
            return _seenInHand && _run.Active;
        }

        public void RememberPress(float facingArcDegrees)
        {
            _again = true;
            _againArc = facingArcDegrees;
        }

        private void Update()
        {
            if (_run.Active) Advance(Time.deltaTime);
        }

        private void Advance(float seconds)
        {
            // Taking a fish out of his own bucket to bring it there, he may still think better of it.
            bool met = _leg != Leg.FromTheBucket && (_leg == Leg.ToTheBucket || _run.Now == HandActRun.Stage.Rising);
            if (MovedOn() || (!met && Interrupted())) { End(); _again = false; return; }
            if (ControlIntentGates.WorldStopped) return;   // after contact: he straightens when the game goes on

            bool wasBending = _run.Bending;
            Vector2 left = ToGo();
            bool close = !_run.Row.ComesToIt || _feet == null || left.sqrMagnitude <= Shift * Shift;
            HandDeed deed = _run.Step(seconds, close, Leaving(met));
            if (!_run.Active && deed == null && NextLeg())
            {
                wasBending = false;   // to the chest he turns, as for any other reach
                deed = _run.Step(0f, true, false);
            }
            if (!_run.Active && deed == null) { bool rose = met; End(); if (rose) PressAgain(); else _again = false; return; }

            if (_run.Bending && !wasBending) TurnToIt();
            Walk(left);
            if (deed == null) return;
            _metOn = Time.frameCount;
            if (_run.Reach.Stands != null && _run.Reach.Move == HandMove.Take) _hands?.ComesFrom(_run.Reach.Stands, _run.Row.LieSeconds);
            deed(ActorNow());
        }

        private int _metOn = -1;

        // ---- his feet ------------------------------------------------------------------------------

        private float Shift => (_def != null ? _def : HandActDef.Shipped).ShiftMeters;

        // From his feet to where he must stand for his palm to meet it.
        private Vector2 At => _run.Reach.At + Drift;

        private Vector2 Drift => _stoodOn != null ? (Vector2)_stoodOn.position - _stoodAt : Vector2.zero;

        private Vector2 ToGo()
        {
            if (!_run.Row.ComesToIt || _feet == null) return Vector2.zero;
            if (_run.Reach.HasFeet) return _run.Reach.Feet + Drift - (Vector2)transform.position;
            Vector2 to = At - (Vector2)transform.position;
            Vector2 way = _run.Bending || to.sqrMagnitude < 0.0025f ? Compass(_run.Bending ? _bearing : Heading) : to.normalized;
            return to - way * _run.Row.PalmMeters;
        }

        private void Walk(Vector2 left)
        {
            if (_feet == null) return;
            if (_run.Now == HandActRun.Stage.Coming) _feet.Guide(left.normalized, null);
            else if (_run.Now == HandActRun.Stage.Reaching && _run.SecondsToContact > 0f)
                _feet.Guide(Vector2.zero, left / Mathf.Max(_run.SecondsToContact, Time.fixedDeltaTime));
            else if (_run.Now == HandActRun.Stage.Rising || _run.Now == HandActRun.Stage.Reaching)
                _feet.Guide(Vector2.zero, Vector2.zero);
        }

        private bool Leaving(bool met)
        {
            if (_feet == null) return false;
            bool asked = _feet.AskedMove.sqrMagnitude > 0.0001f;
            if (!asked) _keyStillDown = false;
            return asked && (met || !_keyStillDown);
        }

        // ---- his heading ---------------------------------------------------------------------------

        private IReachingFeet FeetNow => _walk != null && _walk.OnItsFeet ? _walk
                                       : _deck != null && ((IReachingFeet)_deck).OnItsFeet ? _deck : null;

        private float Heading => _character != null ? _character.HeadingDegrees : 0f;

        private void TurnToIt()
        {
            Vector2 to = At - (Vector2)transform.position;
            _bearing = to.sqrMagnitude > 0.0025f ? IsoGround.BearingDegrees(to) : Heading;
            if (_feet == null || _character == null || _run.Reach.Place is HandPlace.OtherHand or HandPlace.Back) return;
            float heading = _run.Reach.HasFeet ? _run.Reach.Facing : Mathf.Repeat(_bearing - _run.PalmTurnDegrees, 360f);
            if (ReferenceEquals(_feet, _deck))   // aboard, the rider says which way he faces
            {
                if (TryGetComponent(out _faces)) _faces.FaceWork(heading);
                return;
            }
            if (_character.IsHeadingHeld) return;
            _character.HoldHeading(heading);
            _holdsHeading = true;
        }

        /// <summary>How much of the way over <paramref name="thing"/> in his hand still lies, as on the ground (1), or
        /// already hangs (0). Only the thing he is taking or putting down.</summary>
        internal float Lying01(ICarriable thing) => ReferenceEquals(_run.Reach.Thing, thing) ? _run.Lying01 : 0f;

        /// <summary>Where straight ahead of his palm is while he bends to the ground, and the ground right under it:
        /// what a thing put down is put on.</summary>
        internal bool TryPalm(out float bearing, out Vector2 under)
        {
            bearing = _bearing;
            under = (Vector2)transform.position + Compass(_bearing) * _run.Row.PalmMeters;
            return _run.Bending && _feet != null && _run.Reach.Place is HandPlace.Ground or HandPlace.Handle;
        }

        // A metre of ground that way, as the picture draws it: his palm is nearer his feet to the north and south.
        private static Vector2 Compass(float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r) * IsoGround.GroundDepthScale);
        }

        // ---- broken off, or done -------------------------------------------------------------------

        // Off the ground he stood on: aboard, ashore, into a vehicle, another region.
        private bool MovedOn()
            => transform.parent != _stoodOn || !ReferenceEquals(FeetNow, _feet)
               || !string.Equals(_region, _beganIn, System.StringComparison.Ordinal);

        private bool Interrupted()
            => InteractionGate.IsBlocked || ControlIntentGates.WorldStopped
               || (_feet != null && _feet.Swimming);

        private void End()
        {
            _run.Stop();
            _twoLegs = false;
            _leg = Leg.Only;
            if (_seenInHand && _hands != null) _hands.HoldBucketPicture(false);
            _seenInHand = false;
            _feet?.EndGuide();
            if (_holdsHeading && _character != null) _character.ReleaseHeading();
            _holdsHeading = false;
            if (_faces != null) _faces.EndFaceWork();
            _faces = null;
        }

        internal bool WantsToWalk => FeetNow is { } feet && feet.AskedMove.sqrMagnitude > 0.0001f;

        private void PressAgain()
        {
            if (!_again) return;
            _again = false;
            InteractVerb.TryPress(ActorNow(), _againArc);
        }

        private InteractActor ActorNow()
        {
            if (InteractActorProbe.Has)
            {
                InteractActor known = InteractActorProbe.Current;
                return known.At(transform.position);
            }
            Vector2 facing = _feet != null ? _feet.FacingUnit : Vector2.zero;
            return new InteractActor(transform.position, facing,
                                     _deck != null && _deck.isActiveAndEnabled ? InteractContext.OnDeck : InteractContext.OnFoot);
        }

        // ---- the picture ---------------------------------------------------------------------------

        public bool HasBodyPerformance => _run.Bending && !string.IsNullOrEmpty(_run.ClipKey)
            // Of both arms one goes to it, and then it is in both.
            && (_run.Hand != CarryHandSide.Both || ByAWay || _run.Reach.Place == HandPlace.Pour || (_run.Reach.Move == HandMove.Take && _run.Now == HandActRun.Stage.Reaching));

        /// <summary>He stands at a load for both his arms and is lifting it or setting it down.</summary>
        internal bool HasBothHandsOnIt => _run.Active && _run.Hand == CarryHandSide.Both && _run.Now != HandActRun.Stage.Coming;

        /// <summary>He bends to set a load on its place with both arms: the body sets it down while it is still his.</summary>
        internal bool SetsDownBoth => _run.Bending && ToAPlace && _run.Reach.Move == HandMove.Put && _run.Reach.Place == HandPlace.Ground;

        /// <summary>At chest height a load goes between his arms and its place with no lifting from the ground.</summary>
        internal bool KeepsUpright => _run.Active && (ByAWay || _run.Reach.Place == HandPlace.Pour || (ToAPlace && _run.Reach.Place != HandPlace.Ground));

        private bool ByAWay => !string.IsNullOrEmpty(_run.Row.Way);

        /// <inheritdoc/>
        public bool TryWay(out string way, out bool clipShowsIt)
        {
            bool now = _run.Bending && ByAWay;
            way = now ? _run.Row.Way : null;
            clipShowsIt = now && _run.Row.ClipShowsIt;
            return now;
        }

        private bool ToAPlace => _run.Hand == CarryHandSide.Both && _run.Reach.Stands != null;

        /// <summary>The one frame a load is his and the lift is not drawn yet: it still stands where it stood.</summary>
        internal bool OnlyNowTookIt => HasBothHandsOnIt && _run.Reach.Move == HandMove.Take && Time.frameCount == _metOn;

        /// <summary>The body's frame of the reach. False = this skin has no such clip: he stands, and the thing
        /// still waits for its moment.</summary>
        public bool TryMeshPose(CharacterSkinDef skin, out string key, out int frame, out float heading)
        {
            key = null; frame = 0; heading = Heading;
            if (!HasBodyPerformance || skin == null || !skin.IsUsable() || _character == null || _character.IsSuspended) return false;
            string clipKey = _run.ClipKey;
            if (!skin.DrawsAsMesh(clipKey) || !skin.TryGetClip(clipKey, out CharacterSkinDef.SkinClip clip)
                || !clip.KeysWellFormed(skin.BoneCount)) return false;
            key = clipKey;
            frame = _run.Frame(clip.FrameCount);
            return true;
        }
    }
}
