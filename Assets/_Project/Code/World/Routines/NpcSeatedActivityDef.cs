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
    /// at the seat as before.</para>
    ///
    /// <para><b>Life in the seat.</b> Between the held frames she plays a turn of seated clips
    /// (<see cref="Rotation"/>: a sip, a toast, talk, a laugh, cards), each starting and ending on the seated pose.
    /// A clip her skin does not draw is never picked.</para>
    ///
    /// <para><b>Into the seat and out of it.</b> Where her skin draws them, she plays <see cref="SitDownState"/> the
    /// moment her walk ends and <see cref="StandUpState"/> just before the next block sets her walking, timed off the
    /// routine's window at the station (<see cref="TavernClipSchedule.SeatStepAt"/>); her feet stay where her walk
    /// stopped. Without them she snaps into and out of the pose as before.</para>
    ///
    /// <para><b>The seat lift.</b> The seated clips sit on a 0.44 m seat and the furniture's are a little higher,
    /// so a seated figure is drawn <see cref="SeatLiftPx"/> screen pixels up (the tavern kit's 1 px).</para>
    ///
    /// <para>Presentation only: nothing is saved or ticked (rule 5); what is drawn is a pure function of the
    /// routine's pose for the hour and the clock.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Seated Activity", fileName = "SeatedActivity")]
    public sealed class NpcSeatedActivityDef : NpcActivityDef
    {
        [Tooltip("The character clip (a skin mesh-state key) the seated pose is taken from. A skin that does not " +
                 "draw it as a mesh keeps the villager standing.")]
        public string PoseState = "sit_bench";

        [Tooltip("Where in that clip the held pose is, 0 = its first frame, 1 = its last.")]
        [Range(0f, 1f)] public float PoseScrub01;

        [Tooltip("Screen pixels the seated figure is drawn up from the ground point: the furniture's seat height " +
                 "less the seated clips' own (the tavern kit: 0.46 to 0.48 m against 0.44 m, one pixel).")]
        [Min(0f)] public float SeatLiftPx;

        [Tooltip("The seated clips she plays between the held frames, a turn at a time. Every clip should start " +
                 "and end on the seated pose's first frame.")]
        public NpcClipRotation Rotation = new NpcClipRotation();

        [Header("Sitting down and standing up")]
        [Tooltip("The clip played as she arrives on her feet at the seat, from standing into the seated pose (a " +
                 "one-shot ending on PoseState's first frame, her feet where they stopped). Empty, or a clip her skin " +
                 "does not draw: she is seated the instant she arrives, as before.")]
        public string SitDownState = "";

        [Tooltip("The clip played just before she sets off, from the seated pose up onto her feet (a one-shot " +
                 "starting on PoseState's first frame). Empty, or a clip her skin does not draw: she is on her feet the " +
                 "instant she leaves, as before.")]
        public string StandUpState = "";

        [Tooltip("Where the station names the chair and not her feet: metres her feet are ahead of it once she sits. She " +
                 "walks up to the chair, and her feet go out before her as she sinks and come back as she rises, so she " +
                 "never stands in the table. 0: the station names her feet.")]
        [Min(0f)] public float FeetAheadMetres;

        [Header("Her table")]
        [Tooltip("Where a piece her clips set down rests (the mug between sips). ClipsOwn: where the clip puts it, " +
                 "for a table where the clips were made for one (0.56 m ahead of the seat). AtSetDownPoint: on this " +
                 "seat's own table, at SetDownAt. NoSurfaceInReach: no table in reach, so a set-down piece is not " +
                 "drawn (the clips have no pose that keeps it in the hand).")]
        public ClipPropSetDown Table = ClipPropSetDown.ClipsOwn;

        [Tooltip("The set-down piece's grip point on this seat's table, in her own frame: metres to her right (x) and " +
                 "ahead of her ground point (y). Measured off the furniture: the point must leave the whole piece on " +
                 "the table top (TavernSetDownTests).")]
        public Vector2 SetDownAt;

        [Tooltip("Metres this seat's table top stands above the table the clips set the piece down on (the kit's " +
                 "0.76 m), less her seat lift (SeatLiftPx, as a rise): so the piece's foot lands on the top as she is " +
                 "drawn.")]
        public float TableRiseMetres;

        [Tooltip("First frame supplies the drink at rest between turns. Empty at a seat without a drink.")]
        public string DrinkRestState;

        [Tooltip("Sort the drink above the table when the table obscures the sitter.")]
        public int DrinkSortRungs;

        /// <summary>Where a piece her clips set down rests, as the figure's presenter reads it.</summary>
        public ClipPropSurface Surface => new ClipPropSurface
        {
            SortRungs = DrinkSortRungs,
            DrinkRestState = DrinkRestState,
            SipState = Rotation?.SipState,
            SetDown = Table,
            SetDownAt = SetDownAt,
            RiseMetres = TableRiseMetres,
        };

        /// <summary>True when <paramref name="skin"/> draws <see cref="PoseState"/> as a mesh with a clip of its own:
        /// the only skins the seated pose is shown on.</summary>
        public bool DrawsOn(CharacterSkinDef skin) =>
            skin != null && !string.IsNullOrEmpty(PoseState) && skin.DrawsAsMesh(PoseState) &&
            skin.TryGetClip(PoseState, out _);
    }
}
