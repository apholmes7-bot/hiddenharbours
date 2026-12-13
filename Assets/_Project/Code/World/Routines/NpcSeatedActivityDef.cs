using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Sitting down</b> at a station: a booth bench, a bar stool, a chair (promo clip 2's barroom, where
    /// everybody stood in the booths and in front of the bar). A routine block whose <see cref="RoutineEntry.Doing"/>
    /// is one of these shows the villager in a held seated pose once they have arrived, and on their feet again the
    /// moment they set off.
    ///
    /// <para><b>Only with a real seated clip.</b> The pose is one frame of the clip <see cref="PoseState"/> names, and
    /// it is shown only on a skin that draws that clip (<see cref="DrawsOn"/>); on any other skin the villager stands
    /// at the seat as before. No skin carries a seated clip yet (the borrowed seated-helm poses read as somebody
    /// gripping a wheel, so they are not used), so today everybody stands; when the seated clips are drawn and added
    /// to the skins, they sit, with no change here.</para>
    ///
    /// <para>Presentation only: nothing is saved or ticked (rule 5); what is drawn is a pure function of the
    /// routine's pose for the hour.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Seated Activity", fileName = "SeatedActivity")]
    public sealed class NpcSeatedActivityDef : NpcActivityDef
    {
        [Tooltip("The character clip (a skin mesh-state key) the seated pose is taken from. A skin that does not " +
                 "draw it as a mesh keeps the villager standing.")]
        public string PoseState = "sit_bench";

        [Tooltip("Where in that clip the held pose is, 0 = its first frame, 1 = its last.")]
        [Range(0f, 1f)] public float PoseScrub01;

        /// <summary>True when <paramref name="skin"/> draws <see cref="PoseState"/> as a mesh with a clip of its own:
        /// the only skins the seated pose is shown on.</summary>
        public bool DrawsOn(CharacterSkinDef skin) =>
            skin != null && !string.IsNullOrEmpty(PoseState) && skin.DrawsAsMesh(PoseState) &&
            skin.TryGetClip(PoseState, out _);
    }
}
