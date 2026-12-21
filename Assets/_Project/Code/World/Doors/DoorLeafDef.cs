using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>How a front door swings, as data</b>: how far out and in someone has to be before it opens for them, how
    /// fast it opens and shuts, how long it waits after the last person is clear, and the space it will never shut
    /// through. Read by <see cref="DoorLeaf"/>; one asset per kind of door, keyed by a stable, append-only
    /// <see cref="Id"/> (<c>door.snake_case</c>). Nothing here is state or saved (rule 5).
    ///
    /// <para>Distances are metres in the building's own frame: <i>out</i> along the way the door faces, <i>in</i>
    /// into the room, <i>across</i> along the wall from the doorway's middle.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Door Leaf", fileName = "DoorLeaf")]
    public sealed class DoorLeafDef : ScriptableObject
    {
        /// <summary>Stable id, <c>door.snake_case</c>. Append-only.</summary>
        public string Id = "door.example";

        [Tooltip("Overhead detail to draw across the doorway, in pixels from the bottom left of the shell cell. Empty for a plain door.")]
        public RectInt CanopyPixels;

        [Tooltip("A free-standing fixture painted into the shell. Pixels from the lower left of the cell, " +
                 "with the bottom edge on its foot. Empty for a plain frontage.")]
        public RectInt FrontFixturePixels;

        [Header("Who it opens for")]
        [Tooltip("How far out from the threshold, metres, someone coming to the door makes it open: the step and a stride beyond.")]
        [Min(0f)] public float ReachOutMetres = 2.2f;

        [Tooltip("How far into the room, metres, someone on their way out makes it open.")]
        [Min(0f)] public float ReachInMetres = 1.2f;

        [Tooltip("How far along the wall either side of the doorway's middle, metres, still counts as at the door.")]
        [Min(0f)] public float ReachAcrossMetres = 1.1f;

        [Header("Where it never shuts on anyone")]
        [Tooltip("How far into the room the leaf sweeps as it opens, metres: nobody standing in it is shut on.")]
        [Min(0f)] public float SweepInMetres = 1.1f;

        [Tooltip("How far out from the threshold, metres, someone still counts as in the doorway.")]
        [Min(0f)] public float SweepOutMetres = 0.45f;

        [Tooltip("How far along the wall either side of the doorway's middle, metres, the sweep reaches.")]
        [Min(0f)] public float SweepAcrossMetres = 0.8f;

        [Header("Timing")]
        [Tooltip("Seconds from shut to fully open at its own pace, for someone walking up.")]
        [Min(0.01f)] public float OpenSeconds = 0.35f;

        [Tooltip("The fastest it may open, seconds shut to open: someone running at it is never held up, it just " +
                 "opens this fast at most. Below OpenSeconds.")]
        [Min(0.01f)] public float FastestOpenSeconds = 0.1f;

        [Tooltip("How long, seconds, the last person to come through must be clear of the door before it starts to shut.")]
        [Min(0f)] public float LingerSeconds = 0.6f;

        [Tooltip("Seconds from fully open to shut.")]
        [Min(0.01f)] public float CloseSeconds = 0.45f;

        [Tooltip("How long before someone hurrying reaches the threshold, seconds, the door aims to be fully open; " +
                 "closer than that it opens at its fastest.")]
        [Min(0.01f)] public float LeastArrivalSeconds = 0.05f;

        [Header("The light through it")]
        [Tooltip("How open the door must be (0 to 1) before the warm light through it falls on the step.")]
        [Range(0f, 1f)] public float SpillFromOpen = 0.25f;

        [Tooltip("How uneven the warm glow in the open doorway is (the grain a lit window pane shows through its " +
                 "curtains). 0 = flat bands of warm colour. Only this door's picture takes it; windows keep their look.")]
        [Min(0f)] public float GlowUnevenness = 0f;

        [Tooltip("One line on this door, for the owner reading the table. Authoring note only.")]
        [TextArea] public string Why;
    }
}
