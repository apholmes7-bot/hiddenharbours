using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Layer a thing that MOVES by its world Y</b>, for a module that builds a walker at runtime and must not
    /// name the Art module's sorter (rule 4). The runtime twin of what the region builders do at edit time to every
    /// placed villager (a dynamic Y-sort, so she re-sorts as she walks). Implemented in Art; null until Art
    /// registers, in which case the walker simply keeps its renderer's order.
    /// </summary>
    public interface IMoverSortingService
    {
        /// <summary>Give <paramref name="host"/> (which carries a <see cref="SpriteRenderer"/>) a per-frame Y-sort.
        /// Idempotent.</summary>
        void MakeMover(GameObject host);
    }

    /// <summary>The one registered <see cref="IMoverSortingService"/>, or null.</summary>
    public static class MoverSorting
    {
        public static IMoverSortingService Service { get; set; }
    }
}
