using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>One thing a neighbour may say, and what must be so before it is said.</summary>
    [Serializable]
    public struct NeighbourLine
    {
        [Tooltip("Stable id, append-only (person.snake_case). It also settles which of two equal lines comes first.")]
        public string Id;

        [TextArea(2, 3)]
        [Tooltip("What is said. One bubble.")]
        public string Text;

        [Tooltip("What the day, the hour, the tide and the weather must be.")]
        public TalkAsk When;

        [Tooltip("The places (station ids) the speaker must be standing at, any one of them. Empty = anywhere.")]
        public string[] Stations;

        [Tooltip("Deeds he must have done, all of them.")]
        public NeighbourDeedDef[] Needs;

        [Tooltip("Deeds that make the line out of date: once any one of them is done it is not said.")]
        public NeighbourDeedDef[] Unless;

        [Tooltip("It may be said again after this many days. 0 = once in the whole game, as for anything tied to one event, " +
                 "unless it is small talk. The day is kept in the save.")]
        [Min(0)] public int AgainAfterDays;

        [Tooltip("Ordinary small talk, as true another day: with 0 days above it comes back after the settings' number of days.")]
        public bool SmallTalk;
    }

    /// <summary>
    /// What one neighbour has to say about the day, as data: one asset per person under
    /// <c>Resources/NeighbourTalk/People</c>. <see cref="NeighbourTalk"/> picks from it. With no asset, or no
    /// line that fits, the person says the greeting on the <see cref="DialogueDef"/> exactly as before.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/NPC/Neighbour Talk", fileName = "NeighbourTalk")]
    public sealed class NeighbourTalkDef : ScriptableObject
    {
        [Tooltip("Stable id, append-only (neighbour_talk.snake_case).")]
        public string Id = "neighbour_talk.example";

        [Tooltip("Who says these.")]
        public NpcDef Npc;

        [Tooltip("Set it when the person's usual greeting tells the player what to do next: until this deed is " +
                 "done the greeting is always said first, and the line comes after it. Empty = the line is said " +
                 "in the greeting's place.")]
        public NeighbourDeedDef GreetingLeadsUntil;

        public NeighbourLine[] Lines = Array.Empty<NeighbourLine>();
    }
}
