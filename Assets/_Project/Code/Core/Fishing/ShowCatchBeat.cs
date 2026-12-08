using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>How a fisher shows his catch to the camera</b>, once it is in his hand: he steps round, raises it,
    /// holds it up a beat, lowers it, steps back and stows it in front of him. Authored data, no defaults (rule 6). Not a villager's
    /// habit: the beat is the player's to have; a villager carries it only when his activity turns it on
    /// (<see cref="Enabled"/>), for a showcase.
    /// </summary>
    [Serializable]
    public struct ShowCatchScript
    {
        /// <summary>Whether the beat plays at all. Off, he simply holds the fish where the landing left it.</summary>
        public bool Enabled;

        /// <summary>How far he turns (deg, signed, clockwise; -180 brings a man looking out to sea round to the
        /// camera, counter-clockwise), in how many facing steps (each one a footfall), over how long (s, out;
        /// the same back). Each step he turns in the first <see cref="StepPivot01"/> of it, as the foot lifts,
        /// and stands on it for the rest.</summary>
        public float TurnDegrees;
        public int TurnSteps;
        public float TurnSeconds;
        public float StepPivot01;

        /// <summary>The footfalls in one cycle of the walk clip his feet step with (2 for a left-right cycle).</summary>
        public int WalkStepsPerCycle;

        /// <summary>The clip he steps round on, carrying the fish (the rig's <c>walkCarry</c>: the walk's legs, the
        /// fish at his hip in a bent arm, clear of the deck). Empty steps round on the plain walk clip.</summary>
        public string TurnClipKey;

        /// <summary>The clip he shows it on (the rig's show-the-catch clip, <c>showCatch</c>: the free hand
        /// brings the fish up in front of his shoulder, clear of his body, and lifts it). Raise, show and lower
        /// all scrub this one clip.</summary>
        public string ClipKey;

        /// <summary>The raise (s, and the same to lower), the scrub of the clip it starts from (0..1, the hand
        /// low at his side, the walk's arms) and the scrub at its top (0..1, the fish up at his shoulder).</summary>
        public float RaiseSeconds;
        public float RaiseFromScrub01;
        public float RaiseScrub01;

        /// <summary>The show (s, at the top): the small proud lift from the top to <see cref="LiftScrub01"/>
        /// (0..1, the end of the clip's lift) over its first <see cref="LiftSeconds"/>, then held there for the
        /// rest. The lower starts from the lifted hand.</summary>
        public float ShowSeconds;
        public float LiftScrub01;
        public float LiftSeconds;

        /// <summary>The stow, once he is back round to his station: on its own clip (the rig's
        /// <c>stowCatch</c>), over how long (s), up to what scrub (0..1). The hand brings the fish from his side
        /// in front of him, where his own body hides it from the camera, and holds it there to the end of the
        /// landing, so the fish is never seen to leave his hand.</summary>
        public string StowClipKey;
        public float StowSeconds;
        public float StowScrub01;

        /// <summary>The stow clip per facing he stands at once back round, in the rig's order: N, NE, E, SE, S,
        /// SW, W, NW (compass, clockwise from North; the camera looks North). Each puts the fish away on the
        /// side of him the camera sees (the rig's <c>carryStow_&lt;facing&gt;</c>, from the turn clip's first
        /// frame, where the step back ends). Empty = <see cref="StowClipKey"/> at every facing.</summary>
        public string[] StowClipKeysByFacing;

        /// <summary>The stow clip for the facing he stands at once back round (<paramref name="homeHeadingDegrees"/>,
        /// compass): the nearest of <see cref="StowClipKeysByFacing"/>, else <see cref="StowClipKey"/> (also for a
        /// NaN heading: a caller that does not know it).</summary>
        public string StowClipFor(float homeHeadingDegrees)
        {
            if (StowClipKeysByFacing == null || StowClipKeysByFacing.Length == 0 || float.IsNaN(homeHeadingDegrees))
                return StowClipKey;
            string key = StowClipKeysByFacing[IsoFacing.HeadingToFacingIndex(homeHeadingDegrees, StowClipKeysByFacing.Length, 0f)];
            return string.IsNullOrEmpty(key) ? StowClipKey : key;
        }

        /// <summary>The seconds the whole beat takes (0 when off).</summary>
        public float SecondsNeeded => Enabled ? 2f * TurnSeconds + 2f * RaiseSeconds + ShowSeconds + StowSeconds : 0f;

        /// <summary>True when the beat can be played (or is off).</summary>
        public bool IsValid(out string why)
        {
            why = null;
            if (!Enabled) return true;
            if (TurnSteps < 1 || WalkStepsPerCycle < 1) why = "the turn needs at least one step, the walk one footfall";
            else if (string.IsNullOrEmpty(ClipKey) || string.IsNullOrEmpty(StowClipKey)) why = "the show or the stow names no clip";
            else if (StowClipKeysByFacing != null && Array.Exists(StowClipKeysByFacing, string.IsNullOrEmpty))
                why = "a facing's stow names no clip";
            else if (!(TurnSeconds > 0f) || RaiseSeconds < 0f || ShowSeconds < 0f || LiftSeconds < 0f || StowSeconds < 0f)
                why = "a show-catch length is negative (or the turn takes no time)";
            else if (LiftSeconds > ShowSeconds) why = "the lift takes longer than the show";
            else if (!(StepPivot01 > 0f) || StepPivot01 > 1f) why = "the step's pivot is not inside (0, 1]";
            else if (RaiseFromScrub01 < 0f || RaiseFromScrub01 > 1f || RaiseScrub01 < 0f || RaiseScrub01 > 1f
                     || LiftScrub01 < RaiseScrub01 || LiftScrub01 > 1f || StowScrub01 < 0f || StowScrub01 > 1f)
                why = "the raise or its lift is not inside the show clip, in order";
            return why == null;
        }
    }

    /// <summary>Where in the show-catch beat he is.</summary>
    public enum ShowCatchStage { Off, TurnOut, Raise, Show, Lower, TurnBack, Stow, Done }

    /// <summary>The body for one instant of the show-catch beat.</summary>
    public struct ShowCatchPose
    {
        public ShowCatchStage Stage;
        /// <summary>The clip (the turn clip, or "walk", stepping round, the script's show clip raising and holding) and its scrub (0..1).</summary>
        public string StateKey;
        public float Scrub01;
        /// <summary>How far round he is (0..1 of the turn) and the facing that gives, off where he started (deg).</summary>
        public float Turn01;
        public float FacingOffsetDegrees;
        /// <summary>How far the held fish is rolled to show its flat side to the camera (0..1): eased in over the
        /// raise, whole through the show, eased out over the lower, 0 otherwise. The presenter turns the fish about
        /// its hang by this much, so it never flips and is broadside at the hold.</summary>
        public float FaceCamera01;
    }

    /// <summary>
    /// <b>The show-catch beat as a pure function of the seconds since his hand took the fish</b> (shared by
    /// every fisher: a villager's timeline and, later, the player's). Equal inputs, equal pose: no clock, no
    /// randomness, nothing saved.
    /// </summary>
    public static class ShowCatchBeat
    {
        /// <summary>
        /// The pose <paramref name="seconds"/> into the beat. False (stage Off) when the beat is off, invalid
        /// or not begun: the caller keeps its own pose. Past <see cref="ShowCatchScript.SecondsNeeded"/> (stage
        /// Done) it holds the stowed pose, turned home, for as long as the landing runs.
        /// </summary>
        public static bool Evaluate(in ShowCatchScript script, float seconds, out ShowCatchPose pose)
            => Evaluate(in script, seconds, float.NaN, out pose);

        /// <summary>
        /// As <see cref="Evaluate(in ShowCatchScript, float, out ShowCatchPose)"/>, knowing the compass heading he
        /// stands at once back round (<paramref name="homeHeadingDegrees"/>): the stow plays that facing's clip
        /// (<see cref="ShowCatchScript.StowClipFor"/>). NaN = the one <see cref="ShowCatchScript.StowClipKey"/>.
        /// </summary>
        public static bool Evaluate(in ShowCatchScript script, float seconds, float homeHeadingDegrees, out ShowCatchPose pose)
        {
            pose = default;
            if (!script.Enabled || !script.IsValid(out _) || !(seconds >= 0f))
            {
                pose.Stage = ShowCatchStage.Off;
                return false;
            }
            string clip = script.ClipKey;
            float t = seconds;
            if (t < script.TurnSeconds)
            {
                float u = t / script.TurnSeconds;
                Turning(in script, ShowCatchStage.TurnOut, StepTurn01(script.TurnSteps, script.StepPivot01, u), u, ref pose);
                return true;
            }
            t -= script.TurnSeconds;
            if (t < script.RaiseSeconds)
            {
                pose.Stage = ShowCatchStage.Raise;
                pose.StateKey = clip;
                float up = Mathf.SmoothStep(0f, 1f, t / script.RaiseSeconds);
                pose.Scrub01 = Mathf.Lerp(script.RaiseFromScrub01, script.RaiseScrub01, up);
                pose.FaceCamera01 = up;
                Facing(in script, 1f, ref pose);
                return true;
            }
            t -= script.RaiseSeconds;
            if (t < script.ShowSeconds)
            {
                pose.Stage = ShowCatchStage.Show;
                pose.StateKey = clip;
                // The small proud lift from the top, then the hold on the lifted hand.
                float lift = script.LiftSeconds > 0f ? Mathf.SmoothStep(0f, 1f, t / script.LiftSeconds) : 1f;
                pose.Scrub01 = Mathf.Lerp(script.RaiseScrub01, script.LiftScrub01, lift);
                pose.FaceCamera01 = 1f;
                Facing(in script, 1f, ref pose);
                return true;
            }
            t -= script.ShowSeconds;
            if (t < script.RaiseSeconds)
            {
                pose.Stage = ShowCatchStage.Lower;
                pose.StateKey = clip;
                float down = Mathf.SmoothStep(0f, 1f, t / script.RaiseSeconds);
                pose.Scrub01 = Mathf.Lerp(script.LiftScrub01, script.RaiseFromScrub01, down);
                pose.FaceCamera01 = 1f - down;
                Facing(in script, 1f, ref pose);
                return true;
            }
            t -= script.RaiseSeconds;
            if (t < script.TurnSeconds)
            {
                float u = t / script.TurnSeconds;
                Turning(in script, ShowCatchStage.TurnBack, 1f - StepTurn01(script.TurnSteps, script.StepPivot01, u), u, ref pose);
                return true;
            }
            t -= script.TurnSeconds;
            // Home again: the fish goes in front of him, out of the camera's sight, and stays there to the end of
            // the landing (the stow holds past the beat's own length).
            pose.Stage = t < script.StowSeconds ? ShowCatchStage.Stow : ShowCatchStage.Done;
            pose.StateKey = script.StowClipFor(homeHeadingDegrees);
            float stow = script.StowSeconds > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / script.StowSeconds)) : 1f;
            pose.Scrub01 = script.StowScrub01 * stow;
            Facing(in script, 0f, ref pose);
            return true;
        }

        /// <summary>
        /// A turn taken in <paramref name="steps"/> steps: through each step's first <paramref name="pivot01"/>
        /// he turns to the next facing, then stands on it. 0 at the start, 1 at the end, never backwards.
        /// </summary>
        public static float StepTurn01(int steps, float pivot01, float t01)
        {
            if (steps < 1) return Mathf.Clamp01(t01);
            float x = Mathf.Clamp01(t01) * steps;
            int k = Mathf.Min(Mathf.FloorToInt(x), steps - 1);
            float local = x - k;
            float p = pivot01 > 0f ? Mathf.Clamp01(local / pivot01) : 1f;
            return (k + Mathf.SmoothStep(0f, 1f, p)) / steps;
        }

        private static void Turning(in ShowCatchScript script, ShowCatchStage stage, float turn01, float u, ref ShowCatchPose pose)
        {
            pose.Stage = stage;
            pose.StateKey = string.IsNullOrEmpty(script.TurnClipKey) ? CharacterSkinStateMap.Walk : script.TurnClipKey;
            // One footfall per facing step: the walk clip runs half a cycle per step for a left-right cycle.
            float cycles = u * script.TurnSteps / script.WalkStepsPerCycle;
            pose.Scrub01 = cycles - Mathf.Floor(cycles);
            Facing(in script, turn01, ref pose);
        }

        private static void Facing(in ShowCatchScript script, float turn01, ref ShowCatchPose pose)
        {
            pose.Turn01 = turn01;
            pose.FacingOffsetDegrees = script.TurnDegrees * turn01;
        }
    }
}
