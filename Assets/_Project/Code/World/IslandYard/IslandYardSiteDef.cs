using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Where one island-yard piece stands</b>: the henhouse and run, the fuel shed, the kitchen garden bed.
    /// One asset per placed piece under <c>Data/Regions/StPetersIslandYard/</c>, id <c>yardsite.snake_case</c>
    /// (rule 2). The piece itself is a prefab; this asset only says which prefab, where, and why there.
    ///
    /// <para>Read by the St Peters layer refresh's island-yard step, which stands one instance of
    /// <see cref="Prefab"/> at <see cref="Position"/> under the scene's island-yard root, named
    /// <see cref="SceneName"/>. Moving a piece is an edit here and a re-run of that step; the scene is never
    /// hand-edited.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Island Yard Site", fileName = "IslandYardSite")]
    public sealed class IslandYardSiteDef : ScriptableObject
    {
        [Tooltip("Stable id, `yardsite.snake_case` (`yardsite.st_peters_henhouse`).")]
        public string Id;
        [Tooltip("The region the piece stands in (`region.snake_case`).")]
        public string RegionId;
        [Tooltip("The scene object's name under the island-yard root (`henhouse`). Unique within the region; " +
                 "renaming it makes the step replace the object.")]
        public string SceneName;
        [Tooltip("The prefab the step places.")]
        public GameObject Prefab;
        [Tooltip("The prefab root's position in the region scene (world units: x east, y up the screen).")]
        public Vector2 Position;
        [Tooltip("Why it stands here, in words.")]
        [TextArea] public string Why;

        /// <summary>The scene object's name (<see cref="SceneName"/>, never null).</summary>
        public string ObjectName => SceneName ?? "";
    }
}
