using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    public sealed partial class PlayerFishingAnimator
    {
        private float _digElapsed = -1f;
        private float _digHeading;
        private ActionTiming _digTimingValue;
        private float _pickElapsed = -1f;
        private float _pickHeading;
        private ActionTiming _pickTimingValue;
        private Vector3 _pickLastPos;
        private Transform _pickLastParent;

        /// <summary>True while the shellfish pick's body clip is in the picture (tests, plates).</summary>
        public bool PickPlaying => _pickElapsed >= 0f;

        private static bool MeshPerformanceOn =>
            GameServices.Config != null && GameServices.Config.MeshFishingAndDig;

        /// <summary>The landing's look: the wired Def, else the shipped one under Resources (null = the old look).</summary>
        public PlayerRodLookDef RodLook =>
            _rodLook != null ? _rodLook : _rodLookConfigured ? null : PlayerRodLookDef.Shipped;

        private bool _rodLookConfigured;

        /// <summary>Wire the landing's look directly (tests / a builder). Null here means NO look (the plain land
        /// clip, no beat), not the Resources lookup an unwired component falls back to.</summary>
        public void ConfigureRodLook(PlayerRodLookDef look)
        {
            _rodLook = look;
            _rodLookConfigured = true;
        }

        /// <summary>True while the landed fish is in the picture: the Landed result, and the show-catch beat after
        /// it while he stands. The rod presenter draws the fish on the line and in his hand while this holds.</summary>
        public bool LandingRunning => _landingSeconds >= 0f && _pose == FishingPose.Land;

        /// <summary>Seconds since the Landed result began (-1 when no landing is in the picture).</summary>
        public float LandingSeconds => LandingRunning ? _landingSeconds : -1f;

        /// <summary>The landing's pose this instant (the lift, the beat's stage, the fish's roll to the camera).</summary>
        public PlayerLandingPose LandingPose =>
            LandingRunning ? PlayerLandingBeat.Evaluate(RodLook, _landingSeconds) : default;

        /// <summary>After the Landed result: does the beat still play? Only the mesh figure plays it (the sprite
        /// sheets have no show-catch), only until it is done, and never once he walks.</summary>
        // The clam is his from the press; it is seen in his hand when the hand comes up with it.
        private float _digShows, _pickShows;

        /// <summary>What he is digging or picking has not come up in his hand yet.</summary>
        public bool CatchStillComing => isActiveAndEnabled && MeshPerformanceOn &&
            ((_digElapsed >= 0f && _digElapsed < _digShows) || (_pickElapsed >= 0f && _pickElapsed < _pickShows));

        private bool LandingDrawnOn()
        {
            PlayerLandingPose pose = PlayerLandingBeat.Evaluate(RodLook, _landingSeconds);
            return PlayerLandingBeat.RunsOn(_phase, pose.Running, MeshPerformanceOn && SkinDrawsLandingBeat(),
                                            !IsStationary);
        }

        /// <summary>Does his skin carry every clip the beat steps through (the lift, the turn, the show, the
        /// stow)? A skin that lacks one hands back at the end of the result, as before the look.</summary>
        private bool SkinDrawsLandingBeat()
        {
            PlayerRodLookDef look = RodLook;
            if (look == null) return false;
            ResolveIsoSkin();
            CharacterSkinDef skin = _isoSkin != null && _isoSkin.Visual != null ? _isoSkin.Visual.Skin : null;
            if (skin == null || !skin.IsUsable()) return false;
            if (!Draws(skin, look.LandClipKey)) return false;
            ShowCatchScript s = look.ShowCatch;
            return !s.Enabled || ((string.IsNullOrEmpty(s.TurnClipKey) || Draws(skin, s.TurnClipKey)) &&
                                  Draws(skin, s.ClipKey) && Draws(skin, s.StowClipKey) && DrawsEvery(skin, s.StowClipKeysByFacing));
        }

        private static bool DrawsEvery(CharacterSkinDef skin, string[] keys)
        {
            if (keys == null) return true;
            foreach (string key in keys)
                if (!Draws(skin, key)) return false;
            return true;
        }

        private static bool Draws(CharacterSkinDef skin, string key) =>
            !string.IsNullOrEmpty(key) && skin.DrawsAsMesh(key) && skin.TryGetClip(key, out _);

        /// <summary>The landing's clip, frame and heading off his own, when the look draws one on this skin.</summary>
        private bool TryLandingMeshPose(CharacterSkinDef skin, float baseHeading, out string key, out int frame,
                                        out float heading)
        {
            key = null; frame = 0; heading = baseHeading;
            if (!LandingRunning) return false;
            PlayerRodLookDef look = RodLook;
            // His own heading is the one he stands at once back round: the stow is that facing's.
            PlayerLandingPose pose = PlayerLandingBeat.Evaluate(look, _landingSeconds, baseHeading);
            if (string.IsNullOrEmpty(pose.StateKey) || !skin.DrawsAsMesh(pose.StateKey) ||
                !skin.TryGetClip(pose.StateKey, out var clip) || !clip.KeysWellFormed(skin.BoneCount)) return false;
            key = pose.StateKey;
            frame = PlayerFishingAnimMath.ScrubFrame(pose.Scrub01, clip.FrameCount);
            heading = baseHeading + PlayerLandingBeat.TurnToCameraOffset(baseHeading, pose.Turn01,
                                                                        look.ShowCatch.TurnDegrees);
            return true;
        }

        /// <summary>The sprite performance remains live underneath the mesh, ready for any fallback.</summary>
        public bool HasBodyPerformance => isActiveAndEnabled &&
            (_active || (MeshPerformanceOn && (_digElapsed >= 0f || _pickElapsed >= 0f)));

        /// <summary>The dig's existing success cue, emitted by both the in-hand and pail paths.
        /// Presentation only: yield, transport, save and input timing are untouched.</summary>
        public void OnDigStrike(JuiceMomentCue cue)
        {
            if (cue.Kind != JuiceMoment.DigStrike || !MeshPerformanceOn || !isActiveAndEnabled) return;
            ResolveIsoSkin();
            if (_isoSkin == null) return;
            var timing = Resources.Load<ActionTimingDef>(LiftFeedback.DigTimingResource);
            if (timing == null || timing.Timing.TotalSeconds <= 0f) return;
            _digTimingValue = timing.Timing;
            _digElapsed = 0f;
            _digShows = timing.CatchShownSeconds;
            _pickElapsed = -1f;   // the newer action owns the body
            Vector2 offset = cue.At - (Vector2)transform.position;
            _digHeading = offset.sqrMagnitude >= MinFacingOffsetM * MinFacingOffsetM
                ? IsoGround.BearingDegrees(offset) : _isoSkin.HeadingDegrees;
            // His back to the camera hides the shovel and the dirt behind him: turn the body a little off
            // straight away so the blade and the toss show past it (presentation only).
            JuiceSettings juice = GameServices.Config != null ? GameServices.Config.Juice : JuiceSettings.Default;
            _digHeading = PlayerFishingAnimMath.DigHeadingAwayTurn(_digHeading, juice.DigAwayTurnDegrees);
        }

        private void AdvanceDig(float dt)
        {
            if (_digElapsed < 0f) return;
            _digElapsed += Mathf.Max(0f, dt);
            if (!MeshPerformanceOn || ActionTimingMath.IsDone(_digElapsed, in _digTimingValue))
            {
                _digElapsed = -1f;
                KeepFacing(_digHeading);
            }
        }

        // His work done, he stands the way he worked, with what he got in the same hand; he does not spin back to
        // the way he last walked. Whoever holds his heading keeps it.
        private void KeepFacing(float heading)
        {
            if (_isoSkin == null || _isoSkin.IsHeadingHeld) return;
            _isoSkin.HoldHeading(Mathf.Repeat(heading, 360f));
            _isoSkin.ReleaseHeading();
        }

        /// <summary>A kept pick at a shellfish bed (Core <see cref="JuiceMoment.ShellPick"/>): the pick clip
        /// starts, facing the bed. The pick itself is instant and already landed; this is presentation only,
        /// timed by <c>Resources/ActionTiming/PickTiming</c>. Public so tests drive the bus's path.</summary>
        public void OnShellPick(JuiceMomentCue cue)
        {
            if (cue.Kind != JuiceMoment.ShellPick || !MeshPerformanceOn || !isActiveAndEnabled) return;
            ResolveIsoSkin();
            if (_isoSkin == null) return;
            var timing = Resources.Load<ActionTimingDef>(PlayerFishingAnimMath.PickTimingResource);
            if (timing == null || timing.Timing.TotalSeconds <= 0f) return;
            _pickTimingValue = timing.Timing;
            _pickElapsed = 0f;
            _pickShows = timing.CatchShownSeconds;
            _digElapsed = -1f;   // the newer action owns the body
            _pickLastPos = transform.localPosition;
            _pickLastParent = transform.parent;
            Vector2 offset = cue.At - (Vector2)transform.position;
            // Facing the bed; a bed under his feet keeps the way he already faces. No away turn: his hands
            // reach in front of him, and the bed is what he looks at.
            _pickHeading = offset.sqrMagnitude >= MinFacingOffsetM * MinFacingOffsetM
                ? IsoGround.BearingDegrees(offset) : _isoSkin.HeadingDegrees;
        }

        /// <summary>The pick runs its timing, and yields the moment he walks off (the hold's own yield speed),
        /// so the press-and-go feel of the instant pick is kept: the clip never holds him in place.</summary>
        private void AdvancePick(float dt, float moveDt)
        {
            if (_pickElapsed < 0f) return;
            _pickElapsed += Mathf.Max(0f, dt);
            Vector3 pos = transform.localPosition;
            bool walked = false;
            if (transform.parent != _pickLastParent) _pickLastParent = transform.parent;
            else if (moveDt > 1e-5f) walked = (pos - _pickLastPos).magnitude / moveDt > Mathf.Max(0f, _holdYieldSpeed);
            _pickLastPos = pos;
            if (walked || !MeshPerformanceOn || ActionTimingMath.IsDone(_pickElapsed, in _pickTimingValue))
            {
                _pickElapsed = -1f;
                KeepFacing(_pickHeading);
            }
        }

        /// <summary>Use the sprite animator's exact pose, clock, cast charge and facing. The skin's
        /// own frame count is used with the SAME timing function, including the big-fish strike hold.
        /// Only our own suspension claim may be bypassed. Every refusal leaves the sprite intact.</summary>
        public bool TryMeshPose(CharacterSkinDef skin, out string key, out int frame, out float heading)
        {
            key = null; frame = 0; heading = 0f;
            if (!HasBodyPerformance || !MeshPerformanceOn || skin == null || !skin.IsUsable()) return false;
            ResolveIsoSkin();
            if (_isoSkin == null) return false;
            if (_active)
            {
                if (_isoSkin.SuspensionCount != 1) return false;
                key = PlayerFishingAnimMath.StateKeyFor(_pose);
                heading = (_rowsAreCounterClockwise ? -1f : 1f) * _row * (360f / Directions);
                // The landing on its own clips (the lift beside him, the turn, the show, the stow); a skin that
                // lacks them keeps the plain land clip below.
                if (TryLandingMeshPose(skin, heading, out string landKey, out int landFrame, out float landHeading))
                {
                    key = landKey; frame = landFrame; heading = landHeading;
                    return true;
                }
            }
            else
            {
                if (_isoSkin.IsSuspended) return false;
                bool pick = _pickElapsed >= 0f;
                key = pick ? PlayerFishingAnimMath.PickStateKey : PlayerFishingAnimMath.DigStateKey;
                heading = pick ? _pickHeading : _digHeading;
            }
            if (key == null || !skin.DrawsAsMesh(key) || !skin.TryGetClip(key, out var clip) ||
                !clip.KeysWellFormed(skin.BoneCount)) return false;
            frame = _active ? FrameFor(_pose, clip.FrameCount)
                : _pickElapsed >= 0f ? ActionTimingMath.FrameFor(_pickElapsed, in _pickTimingValue, clip.FrameCount)
                : ActionTimingMath.FrameFor(_digElapsed, in _digTimingValue, clip.FrameCount);
            return true;
        }
    }
}
