using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>A counted deck load</b> — N items of a stated mass riding a boat, as one load source. Put it on
    /// a boat root (or a child) and the boat's load ledger counts it: 125 × 32 kg is a full deck of
    /// lobster traps. This is how a feel test or a plate puts a known load aboard today, and the shape
    /// a deck-stack system can drive later (<see cref="Set"/>) until it carries its own source.
    ///
    /// <para>Nothing here is saved; whatever owns the count owns its persistence.</para>
    /// </summary>
    public sealed class DeckLoadWeight : MonoBehaviour, ILoadAboardSource
    {
        [Tooltip("How many items ride the deck.")]
        [Min(0)] [SerializeField] private int _count;

        [Tooltip("What each weighs, kg. 0 = the shared trap assumption (GameConfig.BoatLoad.DefaultTrapMassKg).")]
        [Min(0f)] [SerializeField] private float _kgEach;

        /// <summary>How many items ride the deck.</summary>
        public int Count => _count;

        /// <summary>What each weighs, kg, the trap assumption standing in for 0.</summary>
        public float KgEach => _kgEach > 0f ? _kgEach : Mathf.Max(0f, GameServices.BoatLoad.DefaultTrapMassKg);

        public float LoadAboardKg => _count > 0 ? _count * KgEach : 0f;

        private ILoadAboard _ledger;

        // Added at run time after the ledger first looked for its sources: register directly (the ledger
        // counts a source once however it arrives).
        private void OnEnable()
        {
            _ledger = GetComponentInParent<ILoadAboard>();
            if (_ledger != null) _ledger.AddSource(this);
        }

        private void OnDisable()
        {
            if (_ledger != null) _ledger.RemoveSource(this);
            _ledger = null;
        }

        /// <summary>Set the count and (optionally) the per-item mass; 0 kg keeps the trap assumption.</summary>
        public void Set(int count, float kgEach = 0f)
        {
            _count = Mathf.Max(0, count);
            _kgEach = Mathf.Max(0f, kgEach);
        }
    }
}
