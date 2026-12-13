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
    }

    /// <summary>
    /// <b>A turn of clips at a station</b>, as data: time at the station is cut into turns of
    /// <see cref="TurnSeconds"/>, and each turn plays one weighted choice, picked by a hash of the villager's key
    /// and the turn's index, so it is a pure function of the clock (rule 5) and nothing is saved. A one-shot plays
    /// once from the turn's start; a loop plays whole cycles from its frame 0 for as much of the turn as they fill.
    /// The rest of the turn is the activity's resting pose.
    /// </summary>
    [Serializable]
    public sealed class NpcClipRotation
    {
        [Tooltip("Seconds of game flow per turn. Longer than the longest one-shot in the list, or it is cut.")]
        [Min(0f)] public float TurnSeconds = 8f;

        [Tooltip("The clips she may play, each with its weight.")]
        public NpcClipChoice[] Clips = Array.Empty<NpcClipChoice>();

        /// <summary>
        /// The clip this turn plays at <paramref name="flowSeconds"/>, through <paramref name="lengths"/> (which
        /// clips she draws, and how long each is). False when the turn plays the resting pose, or the clip is over.
        /// </summary>
        public bool TryAt<TLengths>(double flowSeconds, uint key, in TLengths lengths, out string stateKey,
                                    out float scrub01, out HeldPropMeshDef heldProp)
            where TLengths : struct, TavernClipSchedule.IClipLengths
        {
            stateKey = null;
            scrub01 = float.NaN;
            heldProp = null;
            int pick = TavernClipSchedule.PickTurn(Clips, TurnSeconds, flowSeconds, key, in lengths, out double into);
            if (pick < 0 || string.IsNullOrEmpty(Clips[pick].StateKey)) return false;
            if (!lengths.TryClip(Clips[pick].StateKey, out float seconds, out bool loop)) return false;
            if (!TavernClipSchedule.TryTurnScrub(into, TurnSeconds, seconds, loop, out scrub01)) return false;
            stateKey = Clips[pick].StateKey;
            heldProp = Clips[pick].HeldProp;
            return true;
        }
    }
}
