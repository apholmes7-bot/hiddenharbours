using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Which side of a waltzing couple she dances.</summary>
    public enum DanceRole
    {
        Lead = 0,
        Follow = 1,
    }

    /// <summary>
    /// <b>One dancer's spot on the tavern floor</b>, as data: half of a couple's side-by-side waltz balance (the kit's
    /// <c>danceLead</c> and <c>danceFollow</c>: facing the same way, inside hands joined, the follow 0.56 m to the
    /// lead's right). Both halves of a couple carry the same <see cref="CoupleId"/>, face the same way and step on
    /// the band's phase, so they start together on the downbeat. The couple's spacing is held by a content test.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Dance Spot", fileName = "DanceSpot")]
    public sealed class NpcDanceActivityDef : NpcBeatLoopActivityDef
    {
        [Tooltip("Lead (the left of the pair) or follow (to the lead's right).")]
        public DanceRole Role;

        [Tooltip("The couple this spot is half of: the lead and the follow share it (couple.snake_case).")]
        public string CoupleId = "";
    }
}
