using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>One clip a villager may play at her station, and how often against the others.</summary>
    [Serializable]
    public struct NpcClipChoice
    {
        [Tooltip("The character clip (a skin mesh-state key: drinkSeated, talkStanding, leanOnBar). Empty = the " +
                 "activity's own resting pose for the turn. A clip her skin does not draw is never picked.")]
        public string StateKey;

        [Tooltip("How often, against the other choices' weights. 0 = never.")]
        [Min(0f)] public float Weight;

        [Tooltip("The prop in hand, or none. Leave empty until the clip's props are drawn: a prop the figure " +
                 "cannot hold makes the whole clip refused.")]
        public HeldPropMeshDef HeldProp;

        [Tooltip("True for a loop made over the band's cycle (footTap, clapAlongSeated, clapAlong: 24 frames over two " +
                 "bars of the waltz). Picked only while the rotation's Band plays (its hours), and drawn ON the music's " +
                 "beat: its frame is the band's own (TavernBandDef.LoopPhase), and it plays only the band's whole " +
                 "cycles that fall inside its turn, so it starts and stops on its first frame.")]
        public bool BeatLocked;
    }

    /// <summary>
    /// <b>A turn of clips at a station</b>, as data: time at the station is cut into turns of
    /// <see cref="TurnSeconds"/>, and each turn plays one weighted choice, picked by a hash of the villager's key
    /// and the turn's index, so it is a pure function of the clock (rule 5) and nothing is saved. A one-shot plays
    /// once from the turn's start; a loop plays whole cycles from its frame 0 for as much of the turn as they fill.
    /// The rest of the turn is the activity's resting pose.
    ///
    /// <para><b>Keeping the beat.</b> A beat-locked choice (<see cref="NpcClipChoice.BeatLocked"/>) is in the draw only
    /// while <see cref="Band"/> plays, and its frame is the band's phase, the same audio-clock seam the players and
    /// dancers read (<see cref="TavernClipSchedule.BeatLoopPhase"/>), not the turn's own clock. The turn still says
    /// WHO taps and WHEN, so neighbours do not all start together and the long stillness stays.</para>
    /// </summary>
    [Serializable]
    public sealed class NpcClipRotation
    {
        [Tooltip("Seconds of game flow per turn. Longer than the longest one-shot in the list, or it is cut.")]
        [Min(0f)] public float TurnSeconds = 8f;

        [Tooltip("The clips she may play, each with its weight.")]
        public NpcClipChoice[] Clips = Array.Empty<NpcClipChoice>();

        [Tooltip("Play one cycle of this clip on a regular turn, staggered by villager.")]
        public string SipState;
        [Min(0)] public int SipEveryTurns;

        [Tooltip("The band whose beat the beat-locked choices keep, and in whose hours (TavernBandDef.PlaysFromHour " +
                 "to PlaysUntilHour) they are picked. None: a beat-locked choice is never picked.")]
        public TavernBandDef Band;

        /// <summary>True when <see cref="Band"/> plays at <paramref name="hourOfDay"/>: the beat-locked choices are in
        /// the draw. Pure.</summary>
        public bool BandPlaysAt(float hourOfDay) => Band != null && Band.PlaysAt(hourOfDay);

        /// <summary>
        /// The clip this turn plays at <paramref name="flowSeconds"/>, through <paramref name="lengths"/> (which
        /// clips she draws, and how long each is), with the band silent (no beat-locked choice). False when the turn
        /// plays the resting pose, or the clip is over.
        /// </summary>
        public bool TryAt<TLengths>(double flowSeconds, uint key, in TLengths lengths, out string stateKey,
                                    out float scrub01, out HeldPropMeshDef heldProp)
            where TLengths : struct, TavernClipSchedule.IClipLengths =>
            TryAt(flowSeconds, key, in lengths, false, 0d, out stateKey, out scrub01, out heldProp);

        /// <summary>
        /// The clip this turn plays at <paramref name="flowSeconds"/>. While <paramref name="bandPlaying"/> the
        /// beat-locked choices are in the draw, and one picked is shown at the band's
        /// <paramref name="bandLoopPhase01"/> (<see cref="TavernClipSchedule.TryBeatCycleScrub"/>). False when the turn
        /// plays the resting pose, or the clip is over (or, beat-locked, the band's cycle is not wholly in the turn).
        /// Pure; allocation-free.
        /// </summary>
        public bool TryAt<TLengths>(double flowSeconds, uint key, in TLengths lengths, bool bandPlaying,
                                    double bandLoopPhase01, out string stateKey, out float scrub01,
                                    out HeldPropMeshDef heldProp)
            where TLengths : struct, TavernClipSchedule.IClipLengths
        {
            stateKey = null;
            scrub01 = float.NaN;
            heldProp = null;
            bool beat = bandPlaying && Band != null;
            int pick = TavernClipSchedule.PickTurn(Clips, TurnSeconds, flowSeconds, key, in lengths, beat, out double into);
            if (SipEveryTurns > 0 && TurnSeconds > 0 && !string.IsNullOrEmpty(SipState)
                && lengths.TryClip(SipState, out float sipLength, out _))
            {
                double turn = Math.Floor(flowSeconds / TurnSeconds + TavernClipSchedule.KeyPhase01(key));
                double phase = Math.Floor(TavernClipSchedule.Hash01(key, 0) * SipEveryTurns);
                if ((turn + phase) % SipEveryTurns == 0)
                {
                    if (!TavernClipSchedule.TryTurnScrub(into, TurnSeconds, sipLength, false, out scrub01)) return false;
                    stateKey = SipState;
                    return true;
                }
            }
            if (pick < 0 || string.IsNullOrEmpty(Clips[pick].StateKey)) return false;
            if (Clips[pick].BeatLocked)
            {
                if (!lengths.TryFrames(Clips[pick].StateKey, out int frames)
                    || !TavernClipSchedule.TryBeatCycleScrub(into, TurnSeconds, bandLoopPhase01, Band.LoopSeconds, frames,
                                                             out scrub01))
                    return false;
            }
            else
            {
                if (!lengths.TryClip(Clips[pick].StateKey, out float seconds, out bool loop)) return false;
                if (!TavernClipSchedule.TryTurnScrub(into, TurnSeconds, seconds, loop, out scrub01)) return false;
            }
            stateKey = Clips[pick].StateKey;
            heldProp = Clips[pick].HeldProp;
            return true;
        }
    }
}
