using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Sitting down</b> at a station: a booth bench, a bar stool, a chair (promo clip 2's barroom, where
    /// everybody stood in the booths and in front of the bar). A routine block whose <see cref="RoutineEntry.Doing"/>
    /// is one of these shows the villager in a held seated pose once they have arrived, and on their feet again the
    /// moment they set off.
    ///
    /// <para><b>No new art.</b> The pose is one frame of a clip every villager's skin already carries: the rig's
    /// seated-helm clips (<c>drive_helm_bowrider</c>, seat 0.36 m over the floor; <c>drive_helm_go_fast</c>,
    /// 0.56 m) are a person sat with their feet on the floor and their hands forward at chest height, which is what
    /// somebody at a table or a bar looks like. Which clip and which frame is this asset's data, so a seated idle
    /// clip, when one is drawn, is a one-field change here.</para>
    ///
    /// <para>Presentation only: nothing is saved or ticked (rule 5); what is drawn is a pure function of the
    /// routine's pose for the hour.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Seated Activity", fileName = "SeatedActivity")]
    public sealed class NpcSeatedActivityDef : NpcActivityDef
    {
        [Tooltip("The character clip (a skin mesh-state key) the seated pose is taken from — one every villager's " +
                 "skin draws as a mesh. drive_helm_bowrider sits at a low bench height, drive_helm_go_fast at a " +
                 "stool height.")]
        public string PoseState = "drive_helm_bowrider";

        [Tooltip("Where in that clip the held pose is, 0 = its first frame, 1 = its last.")]
        [Range(0f, 1f)] public float PoseScrub01;
    }
}
