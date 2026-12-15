using System;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Which tavern clip plays now, and at which point in it</b>: the pure arithmetic behind the seated and
    /// standing turns (<see cref="NpcClipRotation"/>), the keeper's work behind the bar
    /// (<see cref="NpcBarKeeperActivityDef"/>) and the band's frame from the music's phase. Every answer is a
    /// function of the game clock, the villager's key and the data (rule 5): no hidden randomness, nothing saved.
    /// Allocation-free.
    /// </summary>
    public static class TavernClipSchedule
    {
        /// <summary>Which clips a figure draws, and how long each one is.</summary>
        public interface IClipLengths
        {
            /// <summary>True when the figure draws <paramref name="stateKey"/>; its length in seconds at its own
            /// rate, and whether it loops.</summary>
            bool TryClip(string stateKey, out float seconds, out bool loop);

            /// <summary>True when the figure draws <paramref name="stateKey"/>; how many frames it has (a
            /// beat-locked loop's frame is read off the music's phase over them).</summary>
            bool TryFrames(string stateKey, out int frames);
        }

        /// <summary>The lengths a skin's own clips give, for the clips it draws as a mesh.</summary>
        public readonly struct SkinClipLengths : IClipLengths
        {
            private readonly CharacterSkinDef _skin;

            public SkinClipLengths(CharacterSkinDef skin) => _skin = skin;

            /// <inheritdoc/>
            public bool TryClip(string stateKey, out float seconds, out bool loop)
            {
                seconds = 0f;
                loop = false;
                if (_skin == null || string.IsNullOrEmpty(stateKey) || !_skin.DrawsAsMesh(stateKey)
                    || !_skin.TryGetClip(stateKey, out CharacterSkinDef.SkinClip clip)
                    || clip.FrameCount <= 0 || !(clip.FramesPerSecond > 0f))
                    return false;
                seconds = clip.FrameCount / clip.FramesPerSecond;
                loop = clip.Loop;
                return true;
            }

            /// <inheritdoc/>
            public bool TryFrames(string stateKey, out int frames)
            {
                frames = 0;
                if (_skin == null || string.IsNullOrEmpty(stateKey) || !_skin.DrawsAsMesh(stateKey)
                    || !_skin.TryGetClip(stateKey, out CharacterSkinDef.SkinClip clip) || clip.FrameCount <= 0)
                    return false;
                frames = clip.FrameCount;
                return true;
            }
        }

        /// <summary>The tolerance a frame index is floored with, so a phase that lands on a frame's start by
        /// arithmetic lands on that frame and not the one before (the rig floors its own frames the same way).</summary>
        public const double FrameEpsilon = 1e-6;

        /// <summary>A key's own offset into a cycle, 0..1, so neighbours do not change clip together.</summary>
        public static double KeyPhase01(uint key) => key / 4294967296.0;

        /// <summary>A stable 0..1 from a key and an index (splitmix64): the same on every run and machine.</summary>
        public static double Hash01(uint key, long index)
        {
            unchecked
            {
                ulong z = ((ulong)key << 32) ^ (ulong)index;
                z += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                z ^= z >> 31;
                return (z >> 11) * (1.0 / 9007199254740992.0);
            }
        }

        /// <summary>
        /// The choice this turn plays: time is cut into turns of <paramref name="turnSeconds"/>, offset by the
        /// key, and each turn picks among the choices the figure can play (an empty key, the resting pose, always
        /// can) by weight. -1 when nothing can be picked. <paramref name="into"/> is the seconds into the turn.
        /// </summary>
        public static int PickTurn<TLengths>(NpcClipChoice[] clips, float turnSeconds, double flowSeconds, uint key,
                                             in TLengths lengths, out double into)
            where TLengths : struct, IClipLengths =>
            PickTurn(clips, turnSeconds, flowSeconds, key, in lengths, false, out into);

        /// <summary>
        /// As <see cref="PickTurn{TLengths}(NpcClipChoice[], float, double, uint, in TLengths, out double)"/>, with the
        /// beat-locked choices (<see cref="NpcClipChoice.BeatLocked"/>) in the draw only while
        /// <paramref name="bandPlaying"/>. With the band silent they are left out of the weights altogether, so every
        /// other turn picks exactly what it picked before they were added.
        /// </summary>
        public static int PickTurn<TLengths>(NpcClipChoice[] clips, float turnSeconds, double flowSeconds, uint key,
                                             in TLengths lengths, bool bandPlaying, out double into)
            where TLengths : struct, IClipLengths
        {
            into = 0d;
            if (clips == null || clips.Length == 0 || !(turnSeconds > 0f) || double.IsNaN(flowSeconds)
                || double.IsInfinity(flowSeconds))
                return -1;
            double t = flowSeconds + KeyPhase01(key) * turnSeconds;
            double turn = Math.Floor(t / turnSeconds);
            into = t - turn * turnSeconds;

            double total = 0d;
            for (int i = 0; i < clips.Length; i++)
                if (Usable(in clips[i], in lengths, bandPlaying)) total += clips[i].Weight;
            if (!(total > 0d)) return -1;

            double r = Hash01(key, (long)turn) * total;
            int last = -1;
            for (int i = 0; i < clips.Length; i++)
            {
                if (!Usable(in clips[i], in lengths, bandPlaying)) continue;
                last = i;
                r -= clips[i].Weight;
                if (r < 0d) return i;
            }
            return last;
        }

        private static bool Usable<TLengths>(in NpcClipChoice c, in TLengths lengths, bool bandPlaying)
            where TLengths : struct, IClipLengths =>
            c.Weight > 0f && (!c.BeatLocked || bandPlaying)
            && (string.IsNullOrEmpty(c.StateKey) || lengths.TryClip(c.StateKey, out _, out _));

        /// <summary>The tolerance, in seconds, a band cycle's edges are compared to its turn's with: the music's phase
        /// and the figure clock are read as doubles a frame apart, so a cycle starting on the turn's own first instant
        /// must not be refused for a rounding hair.</summary>
        public const double CycleEdgeSeconds = 1e-4;

        /// <summary>
        /// <b>A beat-locked clip inside its turn</b> (a listener's foot tap or clap): the frame is the band's own for
        /// <paramref name="loopPhase01"/> (<see cref="BeatLoopScrub"/>, the same seam the players use), never a frame
        /// counter or the turn's own clock. It plays only the band cycles that lie wholly inside the turn: the cycle
        /// now playing began <c>phase x loopSeconds</c> ago, and it is shown only if that is no earlier than the turn's
        /// start and it ends by the turn's end. So the clip always starts and stops on its first frame (the seated
        /// pose), on the music's downbeat, and a turn too short for any whole cycle after its start rests. False when
        /// the cycle is not inside the turn or nothing can be shown.
        /// </summary>
        public static bool TryBeatCycleScrub(double into, float turnSeconds, double loopPhase01, double loopSeconds,
                                             int loopFrames, out float scrub01)
        {
            scrub01 = float.NaN;
            if (loopFrames <= 0 || !(loopSeconds > 0d) || double.IsNaN(into) || double.IsInfinity(into)
                || double.IsNaN(loopPhase01) || double.IsInfinity(loopPhase01))
                return false;
            double p = loopPhase01 - Math.Floor(loopPhase01);
            double cycleStart = into - p * loopSeconds;
            if (cycleStart < -CycleEdgeSeconds || cycleStart + loopSeconds > turnSeconds + CycleEdgeSeconds) return false;
            scrub01 = BeatLoopScrub(p, loopFrames);
            return true;
        }

        /// <summary>Where a seated villager is in getting into or out of her seat.</summary>
        public enum SeatStep
        {
            /// <summary>In the seat (or no clip to get there): the seat's own pose and turns.</summary>
            Seated = 0,
            /// <summary>Just arrived on her feet, playing the sit-down clip into the seated pose.</summary>
            SittingDown = 1,
            /// <summary>About to set off, playing the stand-up clip out of the seated pose.</summary>
            StandingUp = 2,
        }

        /// <summary>
        /// <b>Sitting down and standing up</b>, from the station's window on the clock: for the first
        /// <paramref name="sitDownSeconds"/> after she arrives (<paramref name="secondsSinceArrival"/>, 0 the instant her
        /// walk ends) she plays the sit-down clip, and for the last <paramref name="standUpSeconds"/> before the next
        /// block sets her walking (<paramref name="secondsUntilDeparture"/>) the stand-up clip, both as one-shots
        /// scrubbed by the clock. A block she did not walk into (<paramref name="walkedIn"/> false: she was already in
        /// this seat) has no sit-down, and one she does not walk out of (<paramref name="walksOff"/> false) no
        /// stand-up, so a sitter who stays put through a change of block never bobs. A length of 0 (her skin has no
        /// such clip) is no step: she is seated the instant she arrives and on her feet the instant she leaves, as
        /// before. The sit-down wins where a very short block would hold both. Pure.
        /// </summary>
        public static SeatStep SeatStepAt(double secondsSinceArrival, double secondsUntilDeparture, bool walkedIn,
                                          bool walksOff, float sitDownSeconds, float standUpSeconds, out float scrub01)
        {
            scrub01 = float.NaN;
            if (walkedIn && sitDownSeconds > 0f && secondsSinceArrival >= 0d && secondsSinceArrival < sitDownSeconds)
            {
                scrub01 = (float)(secondsSinceArrival / sitDownSeconds);
                return SeatStep.SittingDown;
            }
            if (walksOff && standUpSeconds > 0f && secondsUntilDeparture > 0d && secondsUntilDeparture <= standUpSeconds)
            {
                scrub01 = Math.Min((float)((standUpSeconds - secondsUntilDeparture) / standUpSeconds), 1f - (float)FrameEpsilon);
                return SeatStep.StandingUp;
            }
            return SeatStep.Seated;
        }

        /// <summary>True while <paramref name="hourOfDay"/> is in <c>[fromHour, untilHour)</c> on the day's clock,
        /// wrapping past midnight when <paramref name="untilHour"/> is the earlier. Equal hours: never. Pure.</summary>
        public static bool InHours(float hourOfDay, float fromHour, float untilHour)
        {
            if (float.IsNaN(hourOfDay)) return false;
            float h = Wrap(hourOfDay), from = Wrap(fromHour), until = Wrap(untilHour);
            if (from == until) return false;
            return from < until ? h >= from && h < until : h >= from || h < until;
        }

        private static float Wrap(float hour)
        {
            float h = hour % RoutineSchedule.HoursPerDay;
            return h < 0f ? h + RoutineSchedule.HoursPerDay : h;
        }

        /// <summary>
        /// Where in its clip a turn is, <paramref name="into"/> seconds in: a one-shot plays once and is over; a
        /// loop plays whole cycles from frame 0 for as many as fit the turn (at least one), so it ends on the frame
        /// it began on. False once the clip is over for the turn.
        /// </summary>
        public static bool TryTurnScrub(double into, float turnSeconds, float clipSeconds, bool loop, out float scrub01)
        {
            scrub01 = float.NaN;
            if (!(clipSeconds > 0f) || into < 0d) return false;
            if (!loop)
            {
                if (into >= clipSeconds) return false;
                scrub01 = (float)(into / clipSeconds);
                return true;
            }
            int cycles = Math.Max(1, (int)Math.Floor(turnSeconds / clipSeconds));
            if (into >= cycles * (double)clipSeconds) return false;
            double cycle = into / clipSeconds;
            scrub01 = (float)(cycle - Math.Floor(cycle));
            return true;
        }

        /// <summary>
        /// The keeper's step at <paramref name="flowSeconds"/>: each task in turn, a rest of
        /// <paramref name="restSeconds"/> on his feet (false: he stands), then the task's pick-up, its loop for
        /// whole cycles, its put-down; then the next task, and round again. A task whose clips his skin does not
        /// draw is left out. The cycle is offset by his key. False when he rests or nothing can be played.
        /// </summary>
        public static bool TryKeeperStep<TLengths>(NpcBarTask[] tasks, float restSeconds, double flowSeconds, uint key,
                                                   in TLengths lengths, out string stateKey, out float scrub01)
            where TLengths : struct, IClipLengths
        {
            stateKey = null;
            scrub01 = float.NaN;
            if (tasks == null || tasks.Length == 0 || double.IsNaN(flowSeconds) || double.IsInfinity(flowSeconds))
                return false;
            float rest = Math.Max(0f, restSeconds);

            double cycle = 0d;
            for (int i = 0; i < tasks.Length; i++)
                if (TaskSeconds(in tasks[i], in lengths, out double s)) cycle += rest + s;
            if (!(cycle > 0d)) return false;

            double t = flowSeconds + KeyPhase01(key) * cycle;
            t -= Math.Floor(t / cycle) * cycle;

            for (int i = 0; i < tasks.Length; i++)
            {
                NpcBarTask task = tasks[i];
                if (!TaskSeconds(in task, in lengths, out double taskSeconds)) continue;
                if (t < rest) return false;
                t -= rest;
                if (t >= taskSeconds) { t -= taskSeconds; continue; }

                if (Length(task.PickUp, in lengths, out float pick))
                {
                    if (t < pick) return Step(task.PickUp, t / pick, out stateKey, out scrub01);
                    t -= pick;
                }
                lengths.TryClip(task.Loop, out float loopSeconds, out _);
                double loopTotal = loopSeconds * (double)Math.Max(1, task.LoopCycles);
                if (t < loopTotal)
                {
                    double c = t / loopSeconds;
                    return Step(task.Loop, c - Math.Floor(c), out stateKey, out scrub01);
                }
                t -= loopTotal;
                if (Length(task.PutDown, in lengths, out float put) && t < put)
                    return Step(task.PutDown, t / put, out stateKey, out scrub01);
                return false;
            }
            return false;
        }

        /// <summary>A task's whole length (pick-up, its cycles, put-down), or false when the loop is missing or
        /// one of the clips it names is not drawn.</summary>
        public static bool TaskSeconds<TLengths>(in NpcBarTask task, in TLengths lengths, out double seconds)
            where TLengths : struct, IClipLengths
        {
            seconds = 0d;
            if (!lengths.TryClip(task.Loop, out float loop, out _)) return false;
            float pick = 0f, put = 0f;
            if (!string.IsNullOrEmpty(task.PickUp) && !lengths.TryClip(task.PickUp, out pick, out _)) return false;
            if (!string.IsNullOrEmpty(task.PutDown) && !lengths.TryClip(task.PutDown, out put, out _)) return false;
            seconds = pick + loop * (double)Math.Max(1, task.LoopCycles) + put;
            return true;
        }

        private static bool Length<TLengths>(string key, in TLengths lengths, out float seconds)
            where TLengths : struct, IClipLengths
        {
            seconds = 0f;
            return !string.IsNullOrEmpty(key) && lengths.TryClip(key, out seconds, out _) && seconds > 0f;
        }

        private static bool Step(string key, double scrub, out string stateKey, out float scrub01)
        {
            stateKey = key;
            scrub01 = (float)Math.Min(Math.Max(scrub, 0d), 1d);
            return true;
        }

        /// <summary>
        /// <b>The band and dance seam</b>: the frame of a beat-locked loop (the waltz clips: 24 frames over six
        /// beats) from the music's phase over the loop, 0..1 (<c>PhaseOver(beatsPerLoop)</c>). The kit's rule,
        /// <c>frame = floor((beatsSinceDownbeat mod beatsPerLoop) x framesPerBeat)</c>, written over a phase: the
        /// frame is <c>floor(phase x loopFrames)</c>, a phase outside 0..1 wrapped. The clip's own ms is never read.
        /// </summary>
        public static int FrameFromLoopPhase(double phase01, int loopFrames)
        {
            if (loopFrames <= 0 || double.IsNaN(phase01) || double.IsInfinity(phase01)) return 0;
            double p = phase01 - Math.Floor(phase01);
            int f = (int)Math.Floor(p * loopFrames + FrameEpsilon);
            return f < 0 ? 0 : f >= loopFrames ? f - loopFrames : f;
        }

        /// <summary>The music's phase over a loop of <paramref name="beatsPerLoop"/> beats, from the beats since a
        /// downbeat: <c>(beats mod beatsPerLoop) / beatsPerLoop</c>.</summary>
        public static double LoopPhaseFromBeats(double beatsSinceDownbeat, int beatsPerLoop)
        {
            if (beatsPerLoop <= 0 || double.IsNaN(beatsSinceDownbeat) || double.IsInfinity(beatsSinceDownbeat)) return 0d;
            double b = beatsSinceDownbeat / beatsPerLoop;
            return b - Math.Floor(b);
        }

        /// <summary>The scrub a beat-locked frame is shown at through a figure beat (the presenter shows
        /// <c>floor(scrub x frames)</c>): the middle of the frame, so float steps never cross into a neighbour.</summary>
        public static float ScrubForFrame(int frame, int loopFrames) =>
            loopFrames <= 0 ? 0f : (frame + 0.5f) / loopFrames;

        /// <summary>
        /// <b>Where the band is in its two-bar cycle</b>, 0..1: the venue loop's own phase over
        /// <paramref name="beatsPerLoop"/> beats (<see cref="IMusicClock.PhaseOver"/>) while that loop is playing in
        /// <paramref name="venueId"/>, so the bow turns on the beat that is heard. With no such loop playing (no
        /// audio device, the loop not yet started, a test) the phase is counted on the figure clock at
        /// <paramref name="fallbackBpm"/> instead, so the band still keeps one time between them and the answer is a
        /// pure function of the game clock. Allocation-free.
        /// </summary>
        public static double BeatLoopPhase(IMusicClock music, string venueId, int beatsPerLoop, float fallbackBpm,
                                           double flowSeconds)
        {
            if (beatsPerLoop <= 0) return 0d;
            if (music != null && music.Playing && string.Equals(music.VenueId, venueId, StringComparison.Ordinal))
            {
                double p = music.PhaseOver(beatsPerLoop);
                return double.IsNaN(p) || double.IsInfinity(p) ? 0d : p - Math.Floor(p);
            }
            if (!(fallbackBpm > 0f) || double.IsNaN(flowSeconds) || double.IsInfinity(flowSeconds)) return 0d;
            return LoopPhaseFromBeats(flowSeconds * fallbackBpm / 60d, beatsPerLoop);
        }

        /// <summary>The scrub that shows a beat-locked loop of <paramref name="loopFrames"/> frames at
        /// <paramref name="phase01"/>: the middle of the kit's frame for that phase. The pose is a pure function of
        /// the phase.</summary>
        public static float BeatLoopScrub(double phase01, int loopFrames) =>
            ScrubForFrame(FrameFromLoopPhase(phase01, loopFrames), loopFrames);
    }
}
