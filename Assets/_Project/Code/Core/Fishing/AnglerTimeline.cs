using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>How a villager's fishing session runs</b>: every beat length, the cast, and the fight's shape, as
    /// authored data (a World activity Def carries one). No defaults (rule 6). A session sits on a fixed slot
    /// of <see cref="SlotSeconds"/>, at least the longest session; rest pads the remainder.
    /// </summary>
    [Serializable]
    public struct AnglerScript
    {
        /// <summary>One session slot (s). Must be at least <see cref="LongestSessionSeconds"/>.</summary>
        public float SlotSeconds;

        /// <summary>The wind-back (scrubbed), the release and flight, the wait (picked per slot between
        /// min and max), the bite tell, and the strike that opens the fight (s).</summary>
        public float CastBackSeconds, CastSeconds, WaitMinSeconds, WaitMaxSeconds, BiteSeconds, StrikeSeconds;

        /// <summary>The fight unseen and at the surface (picked per fish between min and max), the landing
        /// and hold-up, and the empty retrieve when nothing bites (s).</summary>
        public float DeepMinSeconds, DeepMaxSeconds, SurfaceMinSeconds, SurfaceMaxSeconds;
        public float LandSeconds, EmptyRetrieveSeconds;

        /// <summary>How long the landing's lift takes (s): the land clip is scrubbed once over this, then he
        /// holds its last frame (the fish up) for the rest of <see cref="LandSeconds"/>. In (0, LandSeconds].
        /// The release, the strike and the lift are each scrubbed once over their own beat, never looped, so a
        /// skin whose clips loop still reads them as single moves.</summary>
        public float LandLiftSeconds;

        /// <summary>The clip the landing's lift is scrubbed on: empty for the shared landing (<c>land</c>, the
        /// player's too), or a villager's own (the rig's <c>landBeside</c>: the rod swung out to his rod side so the
        /// fish hangs outboard of his shoulder, the free hand reaching across to take it). Authored data.</summary>
        public string LandClipKey;

        /// <summary>How far he casts (m), at what bearing off his station's heading (deg, clockwise), and how
        /// far a slot may turn it either way (deg).</summary>
        public float CastReachM, CastBearingDegrees, CastBearingJitterDegrees;

        /// <summary>The fight's shape: how far she runs across the line (m), the band the line's tension
        /// moves in (0..1), and the rate of her runs (Hz).</summary>
        public float RunSwingM, TensionMin01, TensionMax01, FightWaveHz;

        /// <summary>How far to the side of his stand she comes in by the end of the fight (m, toward his rod
        /// hand; 0 = straight in). Eased in over the fight, so at the wall she thrashes beside him, not hidden
        /// behind his head and shoulders on screen.</summary>
        public float LandAsideM;

        /// <summary>Water awareness (<see cref="AnglerWaterMath"/>): the longest cast he will make along the same
        /// bearing when his usual reach would land on dry ground at the tide (m; 0 = never longer than
        /// <see cref="CastReachM"/>), the least water the bobber must land in (m), and how often through a
        /// session the tide is re-read at the bobber, in game seconds (0 = never mid-session).</summary>
        public float LongCastReachM, MinBobberDepthM, WaterRecheckSeconds;

        /// <summary>The show-catch beat of the landing (<see cref="ShowCatchBeat"/>): once the lift is over
        /// (<see cref="LandLiftSeconds"/>) he steps round, raises the fish to the camera, holds it up, lowers it
        /// and steps back, inside <see cref="LandSeconds"/>. Off (<see cref="ShowCatchScript.Enabled"/>), he holds
        /// the fish where the lift left it. A player's beat a villager carries only for a showcase.</summary>
        public ShowCatchScript ShowCatch;

        /// <summary>The longest a session can run, catch or none: the slot must hold it.</summary>
        public float LongestSessionSeconds => CastBackSeconds + CastSeconds + WaitMaxSeconds
            + Mathf.Max(BiteSeconds + DeepMaxSeconds + SurfaceMaxSeconds + LandSeconds, EmptyRetrieveSeconds);

        /// <summary>True when the script can be played: every length non-negative, each min at most its max,
        /// the tension band inside 0..1, and a slot that holds the longest session.</summary>
        public bool IsValid(out string why)
        {
            why = null;
            if (CastBackSeconds < 0f || CastSeconds < 0f || WaitMinSeconds < 0f || BiteSeconds < 0f
                || StrikeSeconds < 0f || DeepMinSeconds < 0f || SurfaceMinSeconds < 0f || LandSeconds < 0f
                || EmptyRetrieveSeconds < 0f || CastReachM < 0f || RunSwingM < 0f || FightWaveHz < 0f
                || LandAsideM < 0f)
                why = "a length, reach, swing or rate is negative";
            else if (LongCastReachM < 0f || MinBobberDepthM < 0f || WaterRecheckSeconds < 0f)
                why = "a long-cast reach, bobber depth or re-check cadence is negative";
            else if (LongCastReachM > 0f && LongCastReachM < CastReachM)
                why = $"the long cast ({LongCastReachM} m) is shorter than the usual one ({CastReachM} m)";
            else if (WaitMaxSeconds < WaitMinSeconds || DeepMaxSeconds < DeepMinSeconds
                     || SurfaceMaxSeconds < SurfaceMinSeconds)
                why = "a max is below its min";
            else if (!(LandLiftSeconds > 0f) || LandLiftSeconds > LandSeconds)
                why = "the landing's lift is not inside (0, LandSeconds]";
            else if (!ShowCatch.IsValid(out string showWhy))
                why = "the show-catch beat: " + showWhy;
            else if (LandLiftSeconds + ShowCatch.SecondsNeeded > LandSeconds)
                why = "the show-catch beat does not fit in the landing after the lift";
            else if (TensionMin01 < 0f || TensionMax01 > 1f || TensionMax01 < TensionMin01)
                why = "the tension band is not inside 0..1";
            else if (!(SlotSeconds > 0f) || SlotSeconds < LongestSessionSeconds)
                why = $"the slot ({SlotSeconds} s) does not hold the longest session ({LongestSessionSeconds} s)";
            return why == null;
        }
    }

    /// <summary>Where a villager angler is in his session at one instant: the phase, the body's beat, and the
    /// full <see cref="FishingState"/> the shared rod-fight pieces draw.</summary>
    public struct AnglerBeat
    {
        public long Slot;
        /// <summary>The slot's start on the figure's clock.</summary>
        public double SlotStartSeconds;

        /// <summary>The phase (Idle while he rests out the slot), when it began and the seconds into it.</summary>
        public FishingPhase Phase;
        public double PhaseStartSeconds;
        public float SecondsInPhase;

        /// <summary>The body clip's state key (<see cref="FishingBeatMath"/>), null when no beat is played;
        /// the beat's start; and its scrub (NaN = the clip's own rate). The figure beat stand's answer.</summary>
        public string StateKey;
        public double BeatStartSeconds;
        public float Scrub01;

        public FishingState State;

        /// <summary>
        /// The fish that will take this slot's bait, while he waits for her: her species id and weight, and the
        /// seconds left before she bites (NaN, with a null id, when no bite is coming in this wait: an empty
        /// slot, or the tide leaving the bobber dry first). Presentation reads it to draw her swimming in; the
        /// same slot's catch the bite already names, so nothing new is drawn from the sim (rule 5).
        /// </summary>
        public string ApproachFishId;
        public float ApproachKg;
        public float SecondsToBite;

        /// <summary>
        /// The show-catch beat (<see cref="AnglerScript.ShowCatch"/>): how far round he is turned to show his
        /// catch (0 = facing his station's heading, 1 = turned the whole way), and the compass heading he faces
        /// with it (deg, 0 = North, clockwise). 0 and his station's heading outside the beat.
        /// </summary>
        public float ShowCatchTurn01;
        public float FacingDegrees;

        /// <summary>How far the held fish is rolled to face the camera (<see cref="ShowCatchPose.FaceCamera01"/>):
        /// 0 outside the raise, show and lower.</summary>
        public float ShowCatchFaceCamera01;

        /// <summary>True while a session is under way (any phase but Idle).</summary>
        public bool InSession => Phase != FishingPhase.Idle;
    }

    /// <summary>
    /// <b>A villager's fishing session as a pure function of the clock</b> (ADR 0053 §11). Equal inputs give
    /// the equal beat: <c>(script, catch, worldSeed, keyHash, heading, now)</c>, where <c>now</c> is the
    /// clock the figure poses on (<see cref="IGameClock.FlowSeconds"/>) and the key hash is
    /// <see cref="FigureKeyHash.Of"/> of the NPC id. Sessions sit on a fixed slot grid offset by his key, so
    /// the slot index is O(1) at any game age: <c>floor((now - keyPhase) / SlotSeconds)</c>. Each slot's
    /// wait and cast bearing are a hash of <c>(worldSeed, keyHash, slot)</c>, and the fight's length and runs
    /// fold in the fish exactly as <see cref="FishFightSeed"/> does. Never <c>Random</c>, never
    /// <c>string.GetHashCode</c>, nothing saved: a hold or a load can shift the grid by the held span, which
    /// is presentation only.
    ///
    /// <para>The timeline never asks for the catch: the stand reads <see cref="IShoreCatchFacts"/> once per
    /// slot and passes it in. Whether a slot may begin at all (he was at the station at its start and the
    /// routine keeps him there to its end) is <see cref="SlotMayBegin"/>, also pure.</para>
    ///
    /// FLAG lead-architect: new Core contract.
    /// </summary>
    public static class AnglerTimeline
    {
        // Hashing constants (MurmurHash3's finalizer and the 32-bit golden-ratio stream step), not tunables.
        private const uint MixA = 0x85EBCA6Bu, MixB = 0xC2B2AE35u, StreamStep = 0x9E3779B9u;
        private const float UnitScale = 1f / 16777216f;   // 24 hash bits to [0, 1)
        // The second wave of her runs is the first's rate times the golden ratio, so the two never fall
        // back into step: a shape constant, not a tunable.
        private const float SecondWaveRatio = 1.6180339887f;
        private const float TwoPi = 2f * Mathf.PI;

        private const uint StreamKeyPhase = 0, StreamWait = 1, StreamBearing = 2;
        private const uint StreamDeep = 3, StreamSurface = 4, StreamWaveA = 5, StreamWaveB = 6, StreamSide = 7;

        /// <summary>His key's offset of the slot grid (s, in [0, SlotSeconds)), so two anglers side by side do
        /// not cast in step.</summary>
        public static double KeyPhaseSeconds(in AnglerScript script, int worldSeed, uint keyHash)
            => U01(Mix((uint)worldSeed ^ keyHash), StreamKeyPhase) * (double)script.SlotSeconds;

        /// <summary>The slot <paramref name="now"/> falls in. O(1).</summary>
        public static long SlotIndex(in AnglerScript script, int worldSeed, uint keyHash, double now)
        {
            if (!(script.SlotSeconds > 0f)) return 0;
            return (long)Math.Floor((now - KeyPhaseSeconds(in script, worldSeed, keyHash)) / script.SlotSeconds);
        }

        /// <summary>When slot <paramref name="slot"/> begins, on the same clock.</summary>
        public static double SlotStartSeconds(in AnglerScript script, int worldSeed, uint keyHash, long slot)
            => KeyPhaseSeconds(in script, worldSeed, keyHash) + slot * (double)script.SlotSeconds;

        /// <summary>
        /// May slot <paramref name="slot"/> be played: it begins no earlier than he arrived at the station
        /// and ends no later than the routine takes him away (both on the same clock). Arriving mid-slot he
        /// stands and watches until the next boundary; he never walks off mid-fight.
        /// </summary>
        public static bool SlotMayBegin(in AnglerScript script, int worldSeed, uint keyHash, long slot,
                                        double arrivalSeconds, double departureSeconds)
        {
            double start = SlotStartSeconds(in script, worldSeed, keyHash, slot);
            return start >= arrivalSeconds && start + script.SlotSeconds <= departureSeconds;
        }

        /// <summary>
        /// Where he is at <paramref name="now"/>. <paramref name="hasCatch"/> false (or a catch with no fish
        /// id) plays cast, wait, empty retrieve, rest. <paramref name="stationHeadingDegrees"/> is the
        /// compass heading he faces at his station (0 = North, clockwise). An invalid script is all rest.
        /// </summary>
        public static void Evaluate(in AnglerScript script, in ShoreCatch shoreCatch, bool hasCatch, int worldSeed,
                                    uint keyHash, float stationHeadingDegrees, double now, out AnglerBeat beat)
            => Evaluate(in script, in shoreCatch, hasCatch, worldSeed, keyHash, stationHeadingDegrees, now,
                        default, out beat);

        /// <summary>
        /// As above, fishing over <paramref name="edge"/> (measured from his stand, so the same frame as the
        /// offsets): the cast aim and the fish through the fight are kept on its water side, so a fish never
        /// crosses the deck he stands on. The landing still lifts her to his hand. An unset edge changes
        /// nothing.
        /// </summary>
        public static void Evaluate(in AnglerScript script, in ShoreCatch shoreCatch, bool hasCatch, int worldSeed,
                                    uint keyHash, float stationHeadingDegrees, double now, in ShoreEdge shoreEdge,
                                    out AnglerBeat beat)
            => Evaluate(in script, in shoreCatch, hasCatch, worldSeed, keyHash, stationHeadingDegrees, now,
                        in shoreEdge, default, out beat);

        /// <summary>
        /// As above, at the tide (<paramref name="water"/>, the slot's <see cref="AnglerWaterMath.Plan"/>): a slot
        /// whose cast would land dry is all rest, the cast goes out to the plan's reach, the fish in the fight is
        /// held off the bared ground too, and from the moment the tide leaves the bobber dry he reels in empty.
        /// An unset plan changes nothing.
        /// </summary>
        public static void Evaluate(in AnglerScript script, in ShoreCatch shoreCatch, bool hasCatch, int worldSeed,
                                    uint keyHash, float stationHeadingDegrees, double now, in ShoreEdge shoreEdge,
                                    in AnglerWater water, out AnglerBeat beat)
        {
            beat = default;
            beat.Scrub01 = float.NaN;
            beat.SecondsToBite = float.NaN;
            beat.FacingDegrees = stationHeadingDegrees;
            if (!script.IsValid(out _)) return;

            long slot = SlotIndex(in script, worldSeed, keyHash, now);
            double slotStart = SlotStartSeconds(in script, worldSeed, keyHash, slot);
            beat.Slot = slot;
            beat.SlotStartSeconds = slotStart;
            if (water.IsSet && !water.Casts) return;   // no water in reach: he rests the slot out, rod up

            uint slotHash = SlotHash(worldSeed, keyHash, slot);
            float wait = Mathf.Lerp(script.WaitMinSeconds, script.WaitMaxSeconds, U01(slotHash, StreamWait));
            Vector2 dir = CastDirection(in script, worldSeed, keyHash, slot, stationHeadingDegrees);
            Vector2 aim = shoreEdge.Clamp(dir * (water.IsSet ? water.ReachM : script.CastReachM));

            bool fish = hasCatch && !string.IsNullOrEmpty(shoreCatch.FishId);
            uint fightHash = fish ? Mix(slotHash ^ (uint)FishFightSeed.For(shoreCatch.FishId, shoreCatch.WeightKg)) : 0u;
            float deep = fish ? Mathf.Lerp(script.DeepMinSeconds, script.DeepMaxSeconds, U01(fightHash, StreamDeep)) : 0f;
            float surface = fish ? Mathf.Lerp(script.SurfaceMinSeconds, script.SurfaceMaxSeconds, U01(fightHash, StreamSurface)) : 0f;

            // The session's phases, end to end from the slot's start.
            double t = now - slotStart;
            double edge = 0d;
            FishingPhase phase = FishingPhase.Idle;
            double phaseStart = 0d;
            float phaseLength = 0f;
            if (Step(ref edge, script.CastBackSeconds, t, FishingPhase.WindBack, ref phase, ref phaseStart, ref phaseLength)
                || Step(ref edge, script.CastSeconds, t, FishingPhase.Cast, ref phase, ref phaseStart, ref phaseLength)
                || Step(ref edge, wait, t, FishingPhase.Waiting, ref phase, ref phaseStart, ref phaseLength))
            { }
            else if (fish)
            {
                if (Step(ref edge, script.BiteSeconds, t, FishingPhase.Bite, ref phase, ref phaseStart, ref phaseLength)
                    || Step(ref edge, deep, t, FishingPhase.FightDeep, ref phase, ref phaseStart, ref phaseLength)
                    || Step(ref edge, surface, t, FishingPhase.FightSurface, ref phase, ref phaseStart, ref phaseLength)
                    || Step(ref edge, script.LandSeconds, t, FishingPhase.Landed, ref phase, ref phaseStart, ref phaseLength))
                { }
            }
            else Step(ref edge, script.EmptyRetrieveSeconds, t, FishingPhase.NoBite, ref phase, ref phaseStart, ref phaseLength);

            // The tide left the bobber dry before the session was over: from then he reels in, empty.
            double dryAt = water.IsSet ? water.DryAtSeconds : double.PositiveInfinity;
            if (t >= dryAt && dryAt < SessionSeconds(in script, wait, fish, deep, surface))
            {
                fish = false;
                double end = dryAt + Mathf.Max(0f, script.EmptyRetrieveSeconds);
                phase = t < end ? FishingPhase.NoBite : FishingPhase.Idle;
                phaseStart = dryAt;
                phaseLength = script.EmptyRetrieveSeconds;
            }

            beat.Phase = phase;
            if (phase == FishingPhase.Idle) return;

            float inPhase = (float)(t - phaseStart);
            if (fish && phase == FishingPhase.Waiting)
            {
                double biteAt = script.CastBackSeconds + script.CastSeconds + wait;
                if (!(dryAt <= biteAt))
                {
                    beat.ApproachFishId = shoreCatch.FishId;
                    beat.ApproachKg = shoreCatch.WeightKg;
                    beat.SecondsToBite = (float)(biteAt - t);
                }
            }
            beat.PhaseStartSeconds = slotStart + phaseStart;
            beat.SecondsInPhase = inPhase;
            float progress = phaseLength > 0f ? Mathf.Clamp01(inPhase / phaseLength) : 1f;

            // The body: one mapping (FishingBeatMath), the fight's clock running across deep and surface.
            double fightStart = script.CastBackSeconds + script.CastSeconds + wait + script.BiteSeconds;
            float inFight = (float)(t - fightStart);
            FishingPose pose = FishingBeatMath.PoseFor(phase, inFight, script.StrikeSeconds, stationary: true);
            beat.StateKey = FishingBeatMath.StateKeyFor(pose);
            beat.BeatStartSeconds = pose == FishingPose.Strike || pose == FishingPose.Reel
                ? slotStart + fightStart : beat.PhaseStartSeconds;
            // One pass of each single move, then its last frame: the wind-back by its charge, the release over
            // the cast, the strike over its beat, the lift over its own length. Bite and reel loop by design.
            switch (pose)
            {
                case FishingPose.CastBack:
                case FishingPose.CastRelease:
                    beat.Scrub01 = progress;
                    break;
                case FishingPose.Strike:
                    beat.Scrub01 = script.StrikeSeconds > 0f ? Mathf.Clamp01(inFight / script.StrikeSeconds) : 1f;
                    break;
                case FishingPose.Land:
                    if (!string.IsNullOrEmpty(script.LandClipKey)) beat.StateKey = script.LandClipKey;
                    beat.Scrub01 = Mathf.Clamp01(inPhase / script.LandLiftSeconds);
                    break;
            }

            // The line: the cast aim from the release on, the fish from the bite on.
            string fishId = null;
            float kg = 0f, size = 0f, tension = 0f, landing = 0f, depth = 0f;
            Vector2 offset = Vector2.zero, run = Vector2.zero;
            bool fighting = phase == FishingPhase.FightDeep || phase == FishingPhase.FightSurface;
            if (fish && (phase == FishingPhase.Bite || fighting || phase == FishingPhase.Landed))
            {
                fishId = shoreCatch.FishId;
                kg = shoreCatch.WeightKg;
                size = shoreCatch.Size01;
            }
            if (fighting)
            {
                float span = deep + surface;
                float p = span > 0f ? Mathf.Clamp01(inFight / span) : 1f;
                float k = TwoPi * script.FightWaveHz;
                float phiA = U01(fightHash, StreamWaveA) * TwoPi, phiB = U01(fightHash, StreamWaveB) * TwoPi;
                float side = U01(fightHash, StreamSide) < 0.5f ? -1f : 1f;
                float a = k * inFight + phiA, b = k * SecondWaveRatio * inFight + phiB;
                float swing = 0.5f * (Mathf.Sin(a) + Mathf.Sin(b));                   // -1..1
                float swingRate = 0.5f * k * (Mathf.Cos(a) + SecondWaveRatio * Mathf.Cos(b));
                var perp = new Vector2(-dir.y, dir.x) * (side * script.RunSwingM);
                // She is drawn in from where the hook went in, running across the line as she comes.
                offset = aim * (1f - p) + perp * (swing * (1f - p));
                float pRate = span > 0f ? 1f / span : 0f;
                run = -aim * pRate + perp * (swingRate * (1f - p) - swing * pRate);
                // ...and in to the side of his rod hand, eased in, so at the wall she is beside him.
                float facingRad = stationHeadingDegrees * Mathf.Deg2Rad;   // he faces his station through the fight
                var rodSide = new Vector2(Mathf.Cos(facingRad), -Mathf.Sin(facingRad)) * script.LandAsideM;
                offset += rodSide * (p * p * (3f - 2f * p));
                run += rodSide * (6f * p * (1f - p) * pRate);
                // Held off the bared ground, then at the deck's edge: she runs along each, never in over the mud
                // or the planks.
                HoldOff(in water.Waterline, ref offset, ref run);
                HoldOff(in shoreEdge, ref offset, ref run);
                if (run.sqrMagnitude > 0f) run.Normalize();
                tension = Mathf.Lerp(script.TensionMin01, script.TensionMax01, 0.5f + 0.25f * (Mathf.Sin(a) - Mathf.Sin(b)));
                landing = p;
                depth = phase == FishingPhase.FightDeep && deep > 0f ? 1f - Mathf.Clamp01(inFight / deep) : 0f;
            }
            else if (phase == FishingPhase.Landed)
            {
                landing = 1f;
                // Showing the catch, once the lift has put it in his hand: the beat's clip and scrub, and his facing.
                // Back round he faces his station again: the stow is that facing's.
                if (ShowCatchBeat.Evaluate(in script.ShowCatch, inPhase - script.LandLiftSeconds, stationHeadingDegrees,
                                           out ShowCatchPose show))
                {
                    beat.StateKey = show.StateKey;
                    beat.Scrub01 = show.Scrub01;
                    beat.BeatStartSeconds = beat.PhaseStartSeconds + script.LandLiftSeconds;
                    beat.ShowCatchTurn01 = show.Turn01;
                    beat.ShowCatchFaceCamera01 = show.FaceCamera01;
                    beat.FacingDegrees = stationHeadingDegrees + show.FacingOffsetDegrees;
                }
            }

            // The rod's charge while he winds back; through the cast, how far into the release he is (the line's
            // flight is drawn off it, from the rod tip to the aim, which stays the landing spot throughout).
            float charge = phase == FishingPhase.WindBack || phase == FishingPhase.Cast ? progress : 0f;
            beat.State = new FishingState(phase, tension, landing, fishId, fishId, default, kg, depth, false, tension,
                                          offset.x, offset.y, charge, aim.x, aim.y, 0f, run.x, run.y, size);
        }

        /// <summary>The compass direction (unit) slot <paramref name="slot"/>'s cast goes out along, from his
        /// heading, the script's bearing and the slot's jitter. Pure.</summary>
        public static Vector2 CastDirection(in AnglerScript script, int worldSeed, uint keyHash, long slot,
                                            float stationHeadingDegrees)
        {
            uint slotHash = SlotHash(worldSeed, keyHash, slot);
            float jitter = (U01(slotHash, StreamBearing) * 2f - 1f) * script.CastBearingJitterDegrees;
            float bearingRad = (stationHeadingDegrees + script.CastBearingDegrees + jitter) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(bearingRad), Mathf.Cos(bearingRad));   // compass: 0 = +y, clockwise
        }

        /// <summary>How long this slot's session runs from the slot's start (s), catch or none.</summary>
        private static double SessionSeconds(in AnglerScript script, float wait, bool fish, float deep, float surface)
        {
            double s = Mathf.Max(0f, script.CastBackSeconds) + Mathf.Max(0f, script.CastSeconds) + Mathf.Max(0f, wait);
            return fish
                ? s + Mathf.Max(0f, script.BiteSeconds) + Mathf.Max(0f, deep) + Mathf.Max(0f, surface)
                  + Mathf.Max(0f, script.LandSeconds)
                : s + Mathf.Max(0f, script.EmptyRetrieveSeconds);
        }

        private static void HoldOff(in ShoreEdge edge, ref Vector2 offset, ref Vector2 run)
        {
            if (!edge.IsSet || edge.OutwardDistance(offset) >= edge.MarginM) return;
            offset = edge.Clamp(offset);
            float inward = Vector2.Dot(run, edge.Outward);
            if (inward < 0f) run -= edge.Outward * inward;
        }

        private static bool Step(ref double edge, float length, double t, FishingPhase next,
                                 ref FishingPhase phase, ref double phaseStart, ref float phaseLength)
        {
            double end = edge + Mathf.Max(0f, length);
            if (t >= edge && t < end)
            {
                phase = next;
                phaseStart = edge;
                phaseLength = length;
                return true;
            }
            edge = end;
            return false;
        }

        private static uint SlotHash(int worldSeed, uint keyHash, long slot)
        {
            unchecked
            {
                uint h = Mix((uint)worldSeed ^ keyHash);
                h = Mix(h ^ (uint)slot);
                return Mix(h ^ (uint)(slot >> 32));
            }
        }

        private static float U01(uint hash, uint stream)
        {
            unchecked { return (Mix(hash ^ (stream * StreamStep)) >> 8) * UnitScale; }
        }

        private static uint Mix(uint h)
        {
            unchecked
            {
                h ^= h >> 16;
                h *= MixA;
                h ^= h >> 13;
                h *= MixB;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
