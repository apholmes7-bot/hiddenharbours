using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>A named place on the ground where loads are dropped</b> — a wharf head, a store door. It counts
    /// the goods on loads standing inside it, and when a machine sets a load down inside it, it publishes
    /// <see cref="LoadDelivered"/> with its <see cref="SpotId"/>: the one seam a delivery, a store's stock
    /// or a job hooks to (nothing consumes it yet). A rectangle centred on the transform, turned with it.
    /// Nothing is saved.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PalletSpot : MonoBehaviour
    {
        [Tooltip("This spot's key (spot.snake_case style), what LoadDelivered carries.")]
        [SerializeField] private string _spotId = "";

        [Tooltip("Half the spot's size, metres (x across, y along the transform's up).")]
        [SerializeField] private Vector2 _halfExtents = new Vector2(2f, 2f);

        public string SpotId => _spotId;
        public Vector2 HalfExtents => _halfExtents;

        public void Configure(string spotId, Vector2 halfExtents)
        {
            _spotId = spotId ?? "";
            _halfExtents = halfExtents;
        }

        /// <summary>True when a world point lies inside the spot.</summary>
        public bool Contains(Vector2 world) =>
            ForkMath.Contains(transform.position, transform.eulerAngles.z, _halfExtents, world);

        /// <summary>Units of a good on loads standing on the ground inside the spot.</summary>
        public float UnitsOf(string goodId) =>
            GoodsLoadMath.UnitsInArea(Liftables.All, transform.position, transform.eulerAngles.z,
                                      _halfExtents, goodId);

        private void OnEnable() => EventBus.Subscribe<LoadSetDown>(OnSetDown);
        private void OnDisable() => EventBus.Unsubscribe<LoadSetDown>(OnSetDown);

        private void OnSetDown(LoadSetDown e)
        {
            if (Contains(e.Position)) EventBus.Publish(new LoadDelivered(_spotId, e.LiftableId, e.VehicleId));
        }
    }
}
