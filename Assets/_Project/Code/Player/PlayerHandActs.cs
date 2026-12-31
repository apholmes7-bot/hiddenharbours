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
        private IsoCharacterSprite _character;
        private IReachingHands _hands;

        private float _bearing;        // from his feet to the thing, fixed as he begins to bend
        private bool _holdsHeading;
        private bool _keyStillDown;    // he was walking when he pressed: that is not walking away
        private bool _again;
        private float _againArc;
        private bool _onFoot;
        private Transform _stoodOn;
        private Vector2 _deckStart;
        private string _region;

        public bool IsReaching => _run.Active;

        /// <summary>The run itself: what the figure, the tests and the film read.</summary>
        public HandActRun Run => _run;

        public void Configure(HandActDef def) => _def = def;

        private void Awake()
        {
            TryGetComponent(out _walk);
            TryGetComponent(out _deck);
            TryGetComponent(out _character);
            TryGetComponent(out _hands);
        }

        private void OnEnable() => HandActs.Register(InteractActor.LocalPlayerKey, this);

        private void OnDisable()
        {
            End();
            HandActs.Unregister(InteractActor.LocalPlayerKey, this);
        }

        public bool TryReach(in HandReach reach, HandDeed atContact)
        {
            HandActDef def = _def != null ? _def : HandActDef.Shipped;
            if (def == null || _run.Active || !isActiveAndEnabled || atContact == null) return false;
            bool both = reach.Thing != null && HandSlots.NeedsBothHands(reach.Thing);
            if (!def.TryRow(reach.Place, both, out HandActDef.Row row)) return false;

            _onFoot = OnItsFeet;
            Vector2 to = reach.At - (Vector2)transform.position;
            float toward = to.sqrMagnitude > 0.0025f ? IsoGround.BearingDegrees(to) : Heading;
            CarryHandSide hand = both ? CarryHandSide.Both : _hands != null ? _hands.HandFor(in reach, toward) : CarryHandSide.Right;
            _run.Begin(in reach, in row, hand, def.ComeLimitSeconds, atContact);
            _again = false;
            _stoodOn = transform.parent;
            _region = GameServices.CurrentRegionId;
            _deckStart = _deck != null ? _deck.DeckLocalPosition : Vector2.zero;
            _keyStillDown = _onFoot && _walk.AskedMove.sqrMagnitude > 0.0001f;
            Advance(0f);   // close enough already: he is bending on the frame of the press
            return true;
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
            bool met = _run.Now == HandActRun.Stage.Rising;
            if (MovedOn() || (!met && Interrupted())) { End(); _again = false; return; }
            if (ControlIntentGates.WorldStopped) return;   // after contact: he straightens when the game goes on

            bool wasBending = _run.Bending;
            Vector2 left = ToGo();
            bool close = !_run.Row.ComesToIt || !_onFoot || left.sqrMagnitude <= Shift * Shift;
            HandDeed deed = _run.Step(seconds, close, Leaving(met));
            if (!_run.Active && deed == null) { bool rose = met; End(); if (rose) PressAgain(); else _again = false; return; }

            if (_run.Bending && !wasBending) TurnToIt();
            Walk(left);
            if (deed != null) deed(ActorNow());
        }

        // ---- his feet ------------------------------------------------------------------------------

        private float Shift => (_def != null ? _def : HandActDef.Shipped).ShiftMeters;

        // From his feet to where he must stand for his palm to meet it.
        private Vector2 ToGo()
        {
            if (!_run.Row.ComesToIt || !_onFoot) return Vector2.zero;
            Vector2 to = _run.Reach.At - (Vector2)transform.position;
            Vector2 way = _run.Bending || to.sqrMagnitude < 0.0025f ? Compass(_run.Bending ? _bearing : Heading) : to.normalized;
            return to - way * _run.Row.PalmMeters;
        }

        private void Walk(Vector2 left)
        {
            if (!_onFoot) return;
            if (_run.Now == HandActRun.Stage.Coming) _walk.Guide(left.normalized, null);
            else if (_run.Now == HandActRun.Stage.Reaching && _run.SecondsToContact > 0f)
                _walk.Guide(Vector2.zero, left / Mathf.Max(_run.SecondsToContact, Time.fixedDeltaTime));
            else if (_run.Now == HandActRun.Stage.Rising || _run.Now == HandActRun.Stage.Reaching)
                _walk.Guide(Vector2.zero, Vector2.zero);
        }

        private bool Leaving(bool met)
        {
            if (!_onFoot)
                return _deck != null && _deck.isActiveAndEnabled && (_deck.DeckLocalPosition - _deckStart).sqrMagnitude > 0.0004f;
            bool asked = _walk.AskedMove.sqrMagnitude > 0.0001f;
            if (!asked) _keyStillDown = false;
            return asked && (met || !_keyStillDown);
        }

        // ---- his heading ---------------------------------------------------------------------------

        private bool OnItsFeet => _walk != null && _walk.OnItsFeet;

        private float Heading => _character != null ? _character.HeadingDegrees : 0f;

        private void TurnToIt()
        {
            Vector2 to = _run.Reach.At - (Vector2)transform.position;
            _bearing = to.sqrMagnitude > 0.0025f ? IsoGround.BearingDegrees(to) : Heading;
            if (!_onFoot || _character == null || _character.IsHeadingHeld || _run.Reach.Place == HandPlace.OtherHand) return;
            _character.HoldHeading(Mathf.Repeat(_bearing - _run.PalmTurnDegrees, 360f));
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
            return _run.Bending && _onFoot && _run.Reach.Place is HandPlace.Ground or HandPlace.Handle;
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
            => transform.parent != _stoodOn || OnItsFeet != _onFoot
               || !string.Equals(GameServices.CurrentRegionId, _region, System.StringComparison.Ordinal);

        private bool Interrupted()
            => InteractionGate.IsBlocked || ControlIntentGates.WorldStopped
               || (_onFoot && _walk.Swimming);

        private void End()
        {
            _run.Stop();
            if (_walk != null) _walk.EndGuide();
            if (_holdsHeading && _character != null) _character.ReleaseHeading();
            _holdsHeading = false;
        }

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
            Vector2 facing = _onFoot ? _walk.FacingUnit : Vector2.zero;
            return new InteractActor(transform.position, facing,
                                     _deck != null && _deck.isActiveAndEnabled ? InteractContext.OnDeck : InteractContext.OnFoot);
        }

        // ---- the picture ---------------------------------------------------------------------------

        public bool HasBodyPerformance => _run.Bending && !string.IsNullOrEmpty(_run.ClipKey);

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
