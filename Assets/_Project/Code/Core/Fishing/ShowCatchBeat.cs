using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>How a fisher shows his catch to the camera</b>, once it is in his hand: he steps round, raises it,
    /// holds it up a beat, lowers it and steps back. Authored data, no defaults (rule 6). Not a villager's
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

        /// <summary>The raise (s, and the same to lower), the scrub of the landing clip it starts from (0..1,
        /// the hand low, as close to the walk's arms as the clip comes) and the scrub at its top (0..1, the hand
        /// up with the fish), the hold at the top (s), and the small lift through the hold: how far along the
        /// clip it goes and back (scrub) at what rate (Hz). The top is a measured pose, not a guess: the frame
        /// whose free hand stands highest on screen at the turned facing.</summary>
        public float RaiseSeconds;
        public float RaiseFromScrub01;
        public float RaiseScrub01;
        public float ShowSeconds;
        public float BobScrub01;
        public float BobHz;

        /// <summary>The seconds the whole beat takes (0 when off).</summary>
        public float SecondsNeeded => Enabled ? 2f * TurnSeconds + 2f * RaiseSeconds + ShowSeconds : 0f;

        /// <summary>True when the beat can be played (or is off).</summary>
        public bool IsValid(out string why)
        {
            why = null;
            if (!Enabled) return true;
            if (TurnSteps < 1 || WalkStepsPerCycle < 1) why = "the turn needs at least one step, the walk one footfall";
            else if (!(TurnSeconds > 0f) || RaiseSeconds < 0f || ShowSeconds < 0f || BobHz < 0f)
                why = "a show-catch length or rate is negative (or the turn takes no time)";
            else if (!(StepPivot01 > 0f) || StepPivot01 > 1f) why = "the step's pivot is not inside (0, 1]";
            else if (RaiseFromScrub01 < 0f || RaiseFromScrub01 > 1f || RaiseScrub01 < 0f || RaiseScrub01 > 1f
                     || BobScrub01 < 0f || RaiseScrub01 - BobScrub01 < 0f)
                why = "the raise or its lift is not inside the landing clip";
            return why == null;
        }
    }

    /// <summary>Where in the show-catch beat he is.</summary>
    public enum ShowCatchStage { Off, TurnOut, Raise, Show, Lower, TurnBack, Done }

    /// <summary>The body for one instant of the show-catch beat.</summary>
    public struct ShowCatchPose
    {
        public ShowCatchStage Stage;
        /// <summary>The clip ("walk" stepping round, "land" raising and holding) and its scrub (0..1).</summary>
        public string StateKey;
        public float Scrub01;
        /// <summary>How far round he is (0..1 of the turn) and the facing that gives, off where he started (deg).</summary>
        public float Turn01;
        public float FacingOffsetDegrees;
    }

    /// <summary>
    /// <b>The show-catch beat as a pure function of the seconds since his hand took the fish</b> (shared by
    /// every fisher: a villager's timeline and, later, the player's). Equal inputs, equal pose: no clock, no
    /// randomness, nothing saved.
    /// </summary>
    public static class ShowCatchBeat
    {
        /// <summary>
        /// The pose <paramref name="seconds"/> into the beat. False (stage Off or Done, turned 0) when the beat
        /// is off, invalid, not begun or over: the caller keeps its own pose.
        /// </summary>
        public static bool Evaluate(in ShowCatchScript script, float seconds, out ShowCatchPose pose)
        {
            pose = default;
            if (!script.Enabled || !script.IsValid(out _) || !(seconds >= 0f))
            {
                pose.Stage = ShowCatchStage.Off;
                return false;
            }
            string land = FishingBeatMath.StateKeyFor(FishingPose.Land);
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
                pose.StateKey = land;
                pose.Scrub01 = Mathf.Lerp(script.RaiseFromScrub01, script.RaiseScrub01, Mathf.SmoothStep(0f, 1f, t / script.RaiseSeconds));
                Facing(in script, 1f, ref pose);
                return true;
            }
            t -= script.RaiseSeconds;
            if (t < script.ShowSeconds)
            {
                pose.Stage = ShowCatchStage.Show;
                pose.StateKey = land;
                // The small lift: a dip back along the clip and up again, starting and ending at the top.
                float lift = 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * script.BobHz * t));
                pose.Scrub01 = script.RaiseScrub01 - script.BobScrub01 * lift;
                Facing(in script, 1f, ref pose);
                return true;
            }
            t -= script.ShowSeconds;
            if (t < script.RaiseSeconds)
            {
                pose.Stage = ShowCatchStage.Lower;
                pose.StateKey = land;
                pose.Scrub01 = Mathf.Lerp(script.RaiseScrub01, script.RaiseFromScrub01, Mathf.SmoothStep(0f, 1f, t / script.RaiseSeconds));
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
            pose.Stage = ShowCatchStage.Done;
            return false;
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
            pose.StateKey = CharacterSkinStateMap.Walk;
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
