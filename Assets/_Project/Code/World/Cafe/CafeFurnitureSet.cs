using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A piece of furniture and what stands on it, ranked as one</b>: the counter with its till, the glass counter
    /// with its price cards. A <see cref="SortingGroup"/> keeps the small things over their counter however close a
    /// guest stands, and the whole set takes one rank on the decor band from the world Y of
    /// <see cref="RankOffsetY"/> over its own point, as a Y-sorted sprite does. Set once: the set does not move.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SortingGroup))]
    [DisallowMultipleComponent]
    public sealed class CafeFurnitureSet : MonoBehaviour
    {
        [Tooltip("World units above this object's point that the set is ranked at.")]
        [SerializeField] private float _rankOffsetY;

        public float RankOffsetY { get => _rankOffsetY; set { _rankOffsetY = value; Rank(); } }

        /// <summary>The decor band's order for something standing at <paramref name="worldY"/>.</summary>
        public static int OrderAt(float worldY) =>
            Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - worldY * SortingBands.OrdersPerMetre),
                        SortingBands.DecorFloor, SortingBands.DecorCeiling);

        private void OnEnable() => Rank();

        private void Rank() => GetComponent<SortingGroup>().sortingOrder = OrderAt(transform.position.y + _rankOffsetY);
    }
}
