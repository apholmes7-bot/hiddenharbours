using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>One piece of the keeper's work: picked up, worked for whole cycles, put down.</summary>
    [Serializable]
    public struct NpcBarTask
    {
        [Tooltip("The one-shot that takes the piece up from his idle into the loop's frame 0 (barPickUpCloth). " +
                 "Empty for work that needs none (barServe).")]
        public string PickUp;

        [Tooltip("The work itself (barWipe, barPour, barPullPint, barPolishGlass, or the one-shot barServe).")]
        public string Loop;

        [Tooltip("How many whole cycles of the work before he puts the piece down.")]
        [Min(1)] public int LoopCycles;

        [Tooltip("The one-shot that sets the piece down, from the loop's frame 0 back to idle. Empty for none.")]
        public string PutDown;
    }

    /// <summary>
    /// <b>The keeper behind the bar</b>, as data: a rest on his feet, then a task (pick-up, the work for whole
    /// cycles, put-down), then the next, and round again (<see cref="TavernClipSchedule.TryKeeperStep"/>). Where he
    /// is in the round is a pure function of the game clock and his key (rule 5); nothing is saved. A task whose
    /// clips his skin does not draw is left out, and with none left he simply stands at his station.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Bar Keeper Activity", fileName = "BarKeeperActivity")]
    public sealed class NpcBarKeeperActivityDef : NpcActivityDef
    {
        [Tooltip("Seconds of game flow he stands at rest between one task and the next.")]
        [Min(0f)] public float RestSeconds = 4f;

        [Tooltip("His work, in order.")]
        public NpcBarTask[] Tasks = Array.Empty<NpcBarTask>();

        [Tooltip("Ground metres his figure is drawn forward of his station while he is at it, so his bar clips land on " +
                 "the counter they were made for (the kit's keeper stands with the counter's near edge 0.24 m ahead of " +
                 "his feet). His station stays where the walk can reach it, clear of the counter; his sprite, sort and " +
                 "save do not move. 0 = drawn on his station.")]
        public float CounterStepMetres;

        [Tooltip("Turn from the station after stepping in, to reach a side burner.")]
        [Range(-90f, 90f)] public float WorkTurnDegrees;

        [Tooltip("Sorting rungs a piece he has set down on the counter (the cloth, the jug, a glass) is drawn over him. " +
                 "He sorts at his station, behind the counter, so a piece resting on its top sorts with the counter's " +
                 "rung plus one: more than the counter is ahead of him, fewer than a customer at the bar is " +
                 "(TavernSetDownTests reads both off the barroom). A piece in his hand keeps sorting with him. " +
                 "0 = with him.")]
        [Min(0)] public int SetDownSortRungs;

        [Tooltip("Where a piece he sets down rests. ClipsOwn: where his clip puts it, which is the counter the bar " +
                 "clips were made for. NoSurfaceInReach: there is no counter in front of him (the hearth's stone " +
                 "face stands where the clip's counter would), so a piece at rest is not drawn and only the piece " +
                 "in his hand is.")]
        public ClipPropSetDown SetDown = ClipPropSetDown.ClipsOwn;

        /// <summary>Where a piece he sets down rests: by default where his clip puts it, on the counter, sorted
        /// over it; at a station with no counter, nowhere (<see cref="SetDown"/>).</summary>
        public ClipPropSurface Surface => new ClipPropSurface
        {
            SortRungs = SetDownSortRungs,
            SetDown = SetDown,
        };
    }
}
