using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Standing about at a station</b> (a customer at the bar, someone by the stove), as data: a turn of clips
    /// (<see cref="NpcClipRotation"/>), between which she stands at her idle as before. Presentation only: what is
    /// drawn is a pure function of the clock and her key (rule 5), and nothing is saved. A clip her skin does not
    /// draw is never picked, so on a skin without them she simply stands.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Standing Activity", fileName = "StandingActivity")]
    public sealed class NpcStandingActivityDef : NpcActivityDef
    {
        [Tooltip("The clips she plays while she stands here, a turn at a time.")]
        public NpcClipRotation Rotation = new NpcClipRotation();
    }
}
