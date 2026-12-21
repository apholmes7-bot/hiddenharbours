using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A place in the tavern's music</b>: a villager who, once she has got to the station her block names, takes
    /// her own spot measured from it (<see cref="OffsetFromStation"/>, <see cref="FacingDegrees"/>) and plays one
    /// beat-locked loop there (<see cref="StateKey"/>: a band part or a dance step, 24 frames over two bars of the
    /// waltz). The frame is read off the music's phase over the band's cycle
    /// (<see cref="TavernBandDef.LoopPhase"/>), never off a frame counter, so every player and dancer is on the same
    /// beat as the loop that is heard.
    ///
    /// <para>Presentation only, as every activity: nothing is saved or ticked (rule 5), and what is drawn is a pure
    /// function of her routine's pose, the music's phase and the data. On a skin that does not draw the clip she
    /// simply stands at her spot.</para>
    /// </summary>
    public abstract class NpcBeatLoopActivityDef : NpcActivityDef
    {
        [Tooltip("The band and evening this part belongs to: its cycle length, its tempo when no music clock is " +
                 "heard, and the venue whose loop it follows.")]
        public TavernBandDef Band;

        [Tooltip("The clip played here (a skin mesh-state key), e.g. playFiddle or danceLead. A beat-locked loop: " +
                 "its frames run over Band.BeatsPerLoop beats.")]
        public string StateKey = "";

        [Tooltip("True for a clip made on rig 12's seated base pose (the accordion, guitar and bodhran): she sits on " +
                 "the stool at her spot and is drawn SeatLiftPx up.")]
        public bool Seated;

        [Tooltip("Screen pixels a seated player is drawn up from the ground point: the stool's seat height less the " +
                 "seated clips' own (the tavern kit: 0.46 to 0.48 m against 0.44 m, one pixel). 0 when standing.")]
        [Min(0f)] public float SeatLiftPx;

        [Tooltip("Where her spot is from the station her block names, in metres: x east, y north (the room's own " +
                 "axes). Measured off the furniture as it stands, so the spot moves with the room.")]
        public Vector2 OffsetFromStation;

        [Tooltip("Which way she faces at her spot (degrees, 0 = North, clockwise; 180 faces the camera).")]
        [Range(0f, 360f)] public float FacingDegrees = 180f;

        /// <summary>Seated parts name the stool centre. The rig origin is at the feet.</summary>
        public Vector2 FootOffset => Seated
            ? SeatSorting.Ahead(FacingDegrees) * SeatSorting.SeatBehindFeetMetres
            : Vector2.zero;

        /// <inheritdoc/>
        /// <remarks>Indoors only: the band and the floor are the tavern's.</remarks>
        public override bool ValidAt(bool stationIndoors, out string why)
        {
            why = stationIndoors ? null : "a band part or a dance spot is in a room, never outdoors";
            return stationIndoors;
        }

        /// <inheritdoc/>
        public override bool TryPlaceAt(in RoutineStationEntry station, out Vector2 position, out float headingDegrees)
        {
            position = station.Position + OffsetFromStation;
            headingDegrees = Mathf.Repeat(FacingDegrees, 360f);
            return true;
        }

        /// <summary>True when <paramref name="skin"/> draws <see cref="StateKey"/> as a mesh with frames: the only
        /// skins she plays on.</summary>
        public bool DrawsOn(CharacterSkinDef skin) => FramesOn(skin) > 0;

        /// <summary>How many frames <see cref="StateKey"/> has on <paramref name="skin"/>, or 0 when it does not
        /// draw it.</summary>
        public int FramesOn(CharacterSkinDef skin)
        {
            if (skin == null || string.IsNullOrEmpty(StateKey) || !skin.DrawsAsMesh(StateKey)
                || !skin.TryGetClip(StateKey, out CharacterSkinDef.SkinClip clip))
                return 0;
            return clip.FrameCount > 0 ? clip.FrameCount : 0;
        }

        /// <summary>
        /// Her pose at <paramref name="loopPhase01"/> of the band's cycle on <paramref name="skin"/>: the clip and the
        /// scrub that shows its frame for that phase. False when the skin does not draw the clip. Pure.
        /// </summary>
        public bool TryPoseAt(CharacterSkinDef skin, double loopPhase01, out string stateKey, out float scrub01)
        {
            int frames = FramesOn(skin);
            stateKey = frames > 0 ? StateKey : null;
            scrub01 = frames > 0 ? TavernClipSchedule.BeatLoopScrub(loopPhase01, frames) : float.NaN;
            return frames > 0;
        }

        /// <summary>The band's phase now, from the venue's music clock (or the figure clock while none is heard).</summary>
        public double LoopPhase(IMusicClock music, double flowSeconds) =>
            Band != null ? Band.LoopPhase(music, flowSeconds) : 0d;
    }
}
