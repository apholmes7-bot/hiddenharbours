using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A tavern's band and its dance floor, as data</b> (ADR 0003): one asset per band, keyed by a stable,
    /// append-only <see cref="Id"/> (<c>tavern_band.snake_case</c>). It holds what every part shares: the cycle the
    /// clips are made over (two bars of the waltz, six beats), the tempo the band keeps when no music clock is heard,
    /// the station every spot is measured from, and the line-up (<see cref="Players"/>, one part per instrument) and
    /// the floor's spots (<see cref="Dancers"/>), and the two places they are in: the stage on the room's back wall
    /// (<see cref="StageArea"/>) and the dance floor in front of it (<see cref="DanceFloor"/>).
    ///
    /// <para><b>Who plays is the routines'.</b> A villager plays a part on the evenings her routine has a block that
    /// names it; nothing here picks people. Content tests hold the two together (one part per instrument, every
    /// player free at that hour and grown).</para>
    ///
    /// <para>Presentation only: nothing is saved, nothing ticks (rule 5). The band's phase is the venue loop's own
    /// while it plays (<see cref="MusicClocks.Current"/>), and otherwise a pure function of the figure clock.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Tavern Band", fileName = "TavernBand")]
    public sealed class TavernBandDef : ScriptableObject
    {
        /// <summary>The id prefix every band id carries.</summary>
        public const string IdPrefix = "tavern_band.";

        [Tooltip("Stable id, append-only (tavern_band.snake_case).")]
        public string Id = "tavern_band.example";

        [Tooltip("The tavern the band plays in. Its id is the venue the music clock must be playing in.")]
        public TavernDef Tavern;

        [Tooltip("The venue loop the band plays to (music.snake_case). Its tempo and FallbackBpm are held equal by a " +
                 "content test.")]
        public string MusicId = "";

        [Tooltip("Beats in one cycle of the band's and dancers' clips: two bars of 3/4 is six. The kit's clips are " +
                 "24 frames over these beats.")]
        [Min(1)] public int BeatsPerLoop = 6;

        [Tooltip("The tempo kept when no music clock is heard in the tavern (no audio device, the loop not started): " +
                 "the music's own beats a minute.")]
        [Min(1f)] public float FallbackBpm = 66f;

        [Tooltip("The hour the band strikes up (0..24): the routine blocks that name its parts begin here, and the " +
                 "listeners' beat-locked clips (NpcClipChoice.BeatLocked) are picked from here. A content test holds " +
                 "it to the venue loop's own hours.")]
        [Range(0f, 24f)] public float PlaysFromHour = 21.5f;

        [Tooltip("The hour the band stops (0..24; earlier than PlaysFromHour wraps past midnight).")]
        [Range(0f, 24f)] public float PlaysUntilHour = 23f;

        [Tooltip("The station every part's and spot's offset is measured from, and that the routine blocks naming " +
                 "them send the villager to (an existing tavern station: the way in is its own).")]
        public string AnchorStationId = "";

        [Tooltip("The stage: the rectangle the players stand and sit on, in metres from the anchor station (x east, y " +
                 "north, the room's own axes as OffsetFromStation; y at the ground's depth scale). Every part's spot is " +
                 "inside it; nothing but the players' own stools stands on it.")]
        public Rect StageArea;
        [Min(0f)] public float StageHeightMetres;
        public float StageLift => StageHeightMetres * HiddenHarbours.Core.IsoGround.HeightScale;

        [Tooltip("The dance floor: kept clear of furniture, in front of the stage, in metres from the anchor station " +
                 "(as StageArea). Every dance spot is inside it.")]
        public Rect DanceFloor;

        [Tooltip("The way the couples travel round the dance floor while the band plays: the oval, the hold between " +
                 "partners, the lap's length, the pace through the turns and the ease on and off it. Kept inside the " +
                 "floor by a content test.")]
        public TavernDanceCircuit Circuit;

        [Tooltip("The line-up: one part per instrument.")]
        public NpcBandActivityDef[] Players = System.Array.Empty<NpcBandActivityDef>();

        [Tooltip("The dance floor's spots, a lead and a follow per couple.")]
        public NpcDanceActivityDef[] Dancers = System.Array.Empty<NpcDanceActivityDef>();

        [Tooltip("One line on the band, for the owner reading the table. Authoring note only.")]
        [TextArea] public string Why = "";

        /// <summary>The venue the band's music clock must be playing in: the tavern's id, or empty.</summary>
        public string VenueId => Tavern != null ? Tavern.Id : string.Empty;

        /// <summary>The band's phase over its cycle, 0..1, now (<see cref="TavernClipSchedule.BeatLoopPhase"/>).</summary>
        public double LoopPhase(IMusicClock music, double flowSeconds) =>
            TavernClipSchedule.BeatLoopPhase(music, VenueId, BeatsPerLoop, FallbackBpm, flowSeconds);

        /// <summary>Seconds in one of the band's cycles at its tempo: <see cref="BeatsPerLoop"/> beats at
        /// <see cref="FallbackBpm"/> (the venue loop's own tempo, held equal by a content test).</summary>
        public double LoopSeconds => FallbackBpm > 0f ? BeatsPerLoop * 60d / FallbackBpm : 0d;

        /// <summary>True while the band plays at <paramref name="hourOfDay"/>: from <see cref="PlaysFromHour"/> up to
        /// (not at) <see cref="PlaysUntilHour"/>, wrapping past midnight when the second is the earlier. Pure.</summary>
        public bool PlaysAt(float hourOfDay) => TavernClipSchedule.InHours(hourOfDay, PlaysFromHour, PlaysUntilHour);
    }
}
