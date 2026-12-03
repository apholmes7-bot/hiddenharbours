using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>How the player's own rod fishing is drawn</b> from the release to the stow: the current water's splash,
    /// the cast's flight off the rod tip, the landed fish on the line and into his free hand, and the show-catch
    /// beat (owner ruling 2026-11-28: "show-catch to camera is a PLAYER animation; a landed fish never floats
    /// unattached; a turn is animated, never a spin"). The same dials a villager's <see cref="AnglerLook"/> and
    /// <see cref="AnglerScript"/> author for him, read here by the player's presenter and animator.
    ///
    /// <para><b>Presentation only.</b> Nothing here touches the bite, the fight, the timings the fishing
    /// controller keeps, the inputs or the catch: the Landed result still lasts what it always did. The landing
    /// beat simply runs on in the picture after the result hands back to Idle, until the stow, and yields at once
    /// when he moves or casts again (no input is locked). Nothing is saved; the beat is a function of the seconds
    /// since the landing began.</para>
    ///
    /// <para>One asset under Resources (<see cref="ResourcesPath"/>); a presenter may be wired with another.
    /// No defaults here (rule 6): the asset authors every number.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Fishing/Player Rod Look", fileName = "PlayerRodLook")]
    public sealed class PlayerRodLookDef : ScriptableObject
    {
        /// <summary>Where the shipped look lives (Resources root: <c>Data/Resources</c>).</summary>
        public const string ResourcesPath = "Fishing/PlayerRodLook";

        [Tooltip("Stable id, type.snake_case, APPEND-ONLY (rod_look.player).")]
        public string Id;

        [Header("Splash (the current water's, shared with the wharf angler)")]
        [Tooltip("The splash flipbook thrown at touchdown, the take, her break, a jump's re-entry and the water " +
                 "exit. Empty keeps the presenter's own wired sheet.")]
        public Sprite[] SplashFrames;
        [Tooltip("The splash's playback rate (frames per second).")]
        [Min(0.1f)] public float SplashFps;

        [Header("Surface ripples (the hooked fish working, the line sinking)")]
        [Tooltip("The first splash frame played as a ring: the open, spreading rings after the column and crown. " +
                 "Each ring is born where the fish or the line breaks the water, stays there and plays from this " +
                 "frame to the splash's last, then ends.")]
        [Min(0)] public int RippleFirstFrame;
        [Tooltip("The rings' playback rate (frames per second). 0 keeps the old single swirl.")]
        [Min(0f)] public float RippleFps;
        [Tooltip("Seconds between rings while she holds (no load on the rod).")]
        [Min(0.01f)] public float RippleCalmSeconds;
        [Tooltip("Seconds between rings while she pulls (full load): she is loudest when she runs.")]
        [Min(0.01f)] public float RippleWorkingSeconds;
        [Tooltip("How many rings can be on the water at once; a new one past that takes the oldest's place.")]
        [Min(1)] public int RippleCount;

        /// <summary>True when the rings can be drawn: a rate, and ring frames inside the splash.</summary>
        public bool DrawsRipples => RippleFps > 0f && RippleCount > 0 && SplashFrames != null
                                    && RippleFirstFrame >= 0 && RippleFirstFrame < SplashFrames.Length;

        [Header("The cast's flight")]
        [Tooltip("How far into the line's flight (0..1) the rod has swept forward and the line leaves its tip.")]
        [Range(0f, 1f)] public float CastLeaveAt01;
        [Tooltip("How high the line's end lobs above the straight path at the top of its flight (m).")]
        [Min(0f)] public float CastArcHeightM;
        [Tooltip("After touchdown, the seconds over which the line falls from its flying tightness to its sag.")]
        [Min(0f)] public float CastSettleSeconds;

        [Header("The landing: the lift, on the line, into his hand")]
        [Tooltip("How near his feet the hooked fish is ever drawn on the water (m, along her bearing from him). " +
                 "Reeled in closer, she is drawn held this far out, so she breaks the surface for the lift out on " +
                 "the water and is swung in on the line; the exit splash lands there, clear of him. 0 draws her at " +
                 "her published point. Presentation only.")]
        [Min(0f)] public float LandBreakOutM;
        [Tooltip("The clip the lift is scrubbed on (the rig's landBeside: the rod swung out to his rod side, the " +
                 "fish taken low and wide in his free hand). Empty plays the plain land clip as before.")]
        public string LandClipKey;
        [Tooltip("How long the lift takes (s): the land clip is scrubbed once over this, then the show begins.")]
        [Min(0.01f)] public float LandLiftSeconds;
        [Tooltip("When his free hand takes the fish (s into the landing). Before it she hangs on the line.")]
        [Min(0f)] public float LandTakeSeconds;
        [Tooltip("How far under the rod tip she hangs on the way in (m).")]
        [Min(0f)] public float LandHookDropM;
        [Tooltip("By what share of the take she hangs under the tip (0..1); outside (0, 1) she goes straight in.")]
        [Range(0f, 1f)] public float LandUnderTipAt01;
        [Tooltip("How far she swings on the line either way (deg), dying out by the take, and how fast (Hz).")]
        [Min(0f)] public float LandSwingDegrees;
        [Min(0f)] public float LandSwingHz;
        [Tooltip("Once she is in hand, over how long (s) the line's end leaves her mouth for a slack tail, and the " +
                 "tail's length under the tip (m). 0 s keeps it in her mouth.")]
        [Min(0f)] public float LandUnhookSeconds;
        [Min(0f)] public float LandUnhookTailM;
        [Tooltip("At the show his fist closes this far down her from the mouth (m), so her head stands clear.")]
        [Min(0f)] public float ShowGripFromMouthM;

        [Header("The show-catch beat (after the lift)")]
        [Tooltip("He steps round to the camera, holds the fish up, lowers it, steps back and stows it. Enabled " +
                 "off: he holds it where the lift left it until the result ends.")]
        public ShowCatchScript ShowCatch;

        /// <summary>The landing's dials on the line and into the hand, as the shared hold takes them.</summary>
        public LandingHang Hang => new LandingHang
        {
            TakeSeconds = LandTakeSeconds,
            HookDropM = LandHookDropM,
            UnderTipAt01 = LandUnderTipAt01,
            SwingDegrees = LandSwingDegrees,
            SwingHz = LandSwingHz,
            GripFromMouthM = ShowGripFromMouthM,
        };

        /// <summary>The whole landing in the picture (s): the lift, then the show-catch beat (0 when it is off).</summary>
        public float LandingSecondsNeeded => LandLiftSeconds + ShowCatch.SecondsNeeded;

        /// <summary>True when the look can be drawn: the show-catch beat is valid, the take inside the lift.</summary>
        public bool IsValid(out string why)
        {
            why = null;
            if (!(LandLiftSeconds > 0f)) why = "the lift takes no time";
            else if (LandTakeSeconds > LandLiftSeconds) why = "the hand takes the fish after the lift has ended";
            else if (!ShowCatch.IsValid(out string showWhy)) why = "show-catch: " + showWhy;
            else if (SplashFrames != null && SplashFrames.Length > 0 && !(SplashFps > 0f)) why = "the splash has no rate";
            else if (RippleFps > 0f && !DrawsRipples) why = "the ripples start past the splash's last frame";
            return why == null;
        }

        private static PlayerRodLookDef s_shipped;
        private static bool s_shippedLoaded;

        /// <summary>The shipped look under Resources, loaded once (null when absent: the old look).</summary>
        public static PlayerRodLookDef Shipped
        {
            get
            {
                if (!s_shippedLoaded)
                {
                    s_shippedLoaded = true;
                    s_shipped = Resources.Load<PlayerRodLookDef>(ResourcesPath);
                }
                return s_shipped;
            }
        }
    }

    /// <summary>
    /// <b>The landed fish on the line and into the hand</b>: the dials <see cref="LandedCatchHold.TryDrawLanding"/>
    /// takes, from a villager's <see cref="AnglerLook"/> or the player's <see cref="PlayerRodLookDef"/>, so both
    /// land a fish by the one path.
    /// </summary>
    public struct LandingHang
    {
        public float TakeSeconds;
        public float HookDropM;
        public float UnderTipAt01;
        public float SwingDegrees;
        public float SwingHz;
        public float GripFromMouthM;

        public static LandingHang From(in AnglerLook look) => new LandingHang
        {
            TakeSeconds = look.LandTakeSeconds,
            HookDropM = look.LandHookDropM,
            UnderTipAt01 = look.LandUnderTipAt01,
            SwingDegrees = look.LandSwingDegrees,
            SwingHz = look.LandSwingHz,
            GripFromMouthM = look.ShowGripFromMouthM,
        };
    }

    /// <summary>Where the player's landing is in the picture: the lift, the show-catch beat's stages, done.</summary>
    public struct PlayerLandingPose
    {
        /// <summary>True while the landing is drawn (the lift or the beat); false once it is over.</summary>
        public bool Running;
        /// <summary>True through the lift (before the show-catch beat begins).</summary>
        public bool Lifting;
        public ShowCatchStage Stage;
        /// <summary>The clip and its scrub (0..1); null keeps the plain land clip.</summary>
        public string StateKey;
        public float Scrub01;
        /// <summary>How far round he is (0..1 of the turn to the camera) and the villager-style offset it gives.</summary>
        public float Turn01;
        public float FacingOffsetDegrees;
        public float FaceCamera01;
    }

    /// <summary>
    /// <b>The player's landing as a pure function of the seconds since it began</b>: the lift on the look's land
    /// clip, then the shared show-catch beat (<see cref="ShowCatchBeat"/>), the same beat the wharf angler plays.
    /// Equal inputs, equal pose: no clock, no randomness, nothing saved.
    /// </summary>
    public static class PlayerLandingBeat
    {
        public static PlayerLandingPose Evaluate(PlayerRodLookDef look, float secondsLanded)
        {
            var pose = new PlayerLandingPose { Stage = ShowCatchStage.Off };
            if (look == null || !(secondsLanded >= 0f) || !look.IsValid(out _)) return pose;
            if (secondsLanded < look.LandLiftSeconds)
            {
                pose.Running = true;
                pose.Lifting = true;
                pose.StateKey = string.IsNullOrEmpty(look.LandClipKey) ? null : look.LandClipKey;
                pose.Scrub01 = Mathf.Clamp01(secondsLanded / look.LandLiftSeconds);
                return pose;
            }
            if (!ShowCatchBeat.Evaluate(in look.ShowCatch, secondsLanded - look.LandLiftSeconds, out ShowCatchPose show))
            {
                // No beat: he holds the lift's last frame for as long as the result is shown.
                pose.Running = false;
                pose.StateKey = string.IsNullOrEmpty(look.LandClipKey) ? null : look.LandClipKey;
                pose.Scrub01 = 1f;
                return pose;
            }
            pose.Running = show.Stage != ShowCatchStage.Done;
            pose.Stage = show.Stage;
            pose.StateKey = show.StateKey;
            pose.Scrub01 = show.Scrub01;
            pose.Turn01 = show.Turn01;
            pose.FacingOffsetDegrees = show.FacingOffsetDegrees;
            pose.FaceCamera01 = show.FaceCamera01;
            return pose;
        }

        /// <summary>
        /// How far off his own heading he stands <paramref name="turn01"/> of the way round to the camera
        /// (compass degrees, 0 = North, clockwise; the camera looks North, so he faces it at South). The player
        /// can land a fish facing any way, so his turn is the way round to the camera, not the villager's fixed
        /// turn: a man already facing the camera turns not at all. Straight away from it, he turns the way the
        /// script's <see cref="ShowCatchScript.TurnDegrees"/> names.
        /// </summary>
        public static float TurnToCameraOffset(float headingDegrees, float turn01, float scriptTurnDegrees)
        {
            const float south = 180f;
            const float halfTurn = 180f;
            float delta = Mathf.DeltaAngle(headingDegrees, south);
            if (Mathf.Abs(Mathf.Abs(delta) - halfTurn) < 0.5f)
                delta = scriptTurnDegrees < 0f ? -halfTurn : halfTurn;
            return delta * Mathf.Clamp01(turn01);
        }

        /// <summary>
        /// Does the landing go on in the picture this frame? Through the Landed result always; after it, while
        /// the result has handed back to Idle, only until the beat is over, while the mesh figure draws him, and
        /// never once he moves (he walks off with the fish: the carry takes over) or casts again (any other phase).
        /// </summary>
        public static bool RunsOn(FishingPhase phase, bool beatRunning, bool meshDraws, bool moving)
        {
            if (phase == FishingPhase.Landed) return true;
            return phase == FishingPhase.Idle && beatRunning && meshDraws && !moving;
        }
    }
}
