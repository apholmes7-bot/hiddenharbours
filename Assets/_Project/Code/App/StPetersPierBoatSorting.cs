using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.App
{
    /// <summary>
    /// The persistent hull drops behind this pier while she lies on its north side. The wharf deck sorts
    /// below the decor band (<see cref="SortingBands.WharfDeckMin"/> to <see cref="SortingBands.WharfDeckMax"/>),
    /// so a hull sorting by where she lies would draw over the deck she is moored behind.
    ///
    /// <para><b>An input, not a writer</b> (ADR 0059 decision 4). The boat's own sorting component asks
    /// <see cref="TryOrderAt"/> each frame and writes her group once; south of the pier (or off its ends)
    /// this rule stands aside and she sorts by where she lies, in front of the pier and among its pilings.
    /// It used to write the same group every <c>LateUpdate</c> as a second writer.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SortingGroup))]
    public sealed class StPetersPierBoatSorting : MonoBehaviour, IHullSortingInput
    {
        [SerializeField] private Rect _pier;
        [Tooltip("The order she takes while she lies north of the pier: under the wharf deck rows south of her.")]
        [SerializeField] private int _behindOrder = -1;

        /// <summary>The pier's deck footprint, read back for tests.</summary>
        public Rect Pier => _pier;

        /// <summary>The order she takes behind the pier, read back for tests.</summary>
        public int BehindOrder => _behindOrder;

        /// <summary>Set the pier's deck footprint and the order she takes behind it.</summary>
        public void Configure(Rect pier, int behindOrder)
        {
            _pier = pier; _behindOrder = behindOrder;
        }

        /// <summary>True when <paramref name="at"/> lies north of the pier, between its ends.</summary>
        public static bool Behind(Rect pier, Vector2 at) => Behind(pier, at, 0f);

        /// <summary>
        /// True when a hull centred at <paramref name="at"/>, reaching <paramref name="halfExtentX"/>
        /// either side of it east and west, lies north of the pier with any of her length between its
        /// ends.
        ///
        /// <para><b>Her length, not her root (2026-12-03).</b> Lying alongside the north face past the
        /// pier head, the St Peters dory's root was off the end while her stern still lay behind the
        /// deck. Measured at the root she sorted in front, and her picture, which the low tide draws
        /// south of her plan, was drawn over the planks.</para>
        /// </summary>
        public static bool Behind(Rect pier, Vector2 at, float halfExtentX) =>
            at.x + halfExtentX >= pier.xMin && at.x - halfExtentX <= pier.xMax && at.y > pier.yMax;

        /// <summary>How far her outline reaches east and west of her centre this instant: the widest
        /// corner of her <see cref="HullFootprint"/>, or 0 for a hull with no registered outline.</summary>
        public static float HalfExtentX(in HullFootprint footprint)
        {
            float reach = 0f;
            for (int i = 0; i < 4; i++)
                reach = Mathf.Max(reach, Mathf.Abs(footprint.Corner(i).x - footprint.Center.x));
            return reach;
        }

        /// <inheritdoc/>
        public bool TryOrderAt(Vector2 waterlinePivot, out int order)
        {
            order = _behindOrder;
            if (!enabled) return false;
            if (_presence == null) TryGetComponent(out _presence);
            float reach = _presence != null ? HalfExtentX(_presence.Footprint) : 0f;
            return Behind(_pier, waterlinePivot, reach);
        }

        private IHullPresence _presence;
    }
}
