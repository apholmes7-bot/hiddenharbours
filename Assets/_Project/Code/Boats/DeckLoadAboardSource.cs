using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>What a boat publishes on deck, weighed by her load ledger.</b> Reads the Core <see cref="IDeckLoad"/>
    /// on the same object (another fisher's boat publishes her pots aboard through it) and hands its
    /// <see cref="IDeckLoad.DeckLoadKg"/> to the boat's <see cref="BoatLoadAboard"/> as one load source, so a
    /// deck stacked with pots sits lower and comes up as they go over the side.
    ///
    /// <para><b>Drawn sink only.</b> Those boats are kinematic: nothing reads the ledger's speed, inertia or helm
    /// factors on them; <see cref="MeshHullDriver"/> reads its eased sink and trim. The publisher owns the count
    /// and the mass (its trap's <c>TrapDef.MassKg</c>, the one authored number per trap); nothing here is saved.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DeckLoadAboardSource : MonoBehaviour, ILoadAboardSource
    {
        private IDeckLoad _deck;

        /// <summary>The published deck load, kg; 0 while disabled or with no publisher (or one destroyed).</summary>
        public float LoadAboardKg
        {
            get
            {
                if (!(enabled && gameObject.activeInHierarchy)) return 0f;
                if (_deck == null || (_deck is Object o && o == null)) return 0f;
                float kg = _deck.DeckLoadKg;
                return kg > 0f ? kg : 0f;
            }
        }

        /// <summary>
        /// Make <paramref name="root"/>'s published deck load count in her load: mount a ledger if she has none
        /// (told <paramref name="hull"/> only if nothing has set her hull yet: a boat with a controller keeps the
        /// controller's), and this source on the same object, registered with it. Idempotent; event time only.
        /// </summary>
        public static DeckLoadAboardSource Mount(GameObject root, BoatHullDef hull)
        {
            if (root == null) return null;
            var ledger = root.GetComponent<BoatLoadAboard>();
            if (ledger == null) ledger = root.AddComponent<BoatLoadAboard>();
            if (ledger.Hull == null && hull != null) ledger.SetHull(hull);
            var source = root.GetComponent<DeckLoadAboardSource>();
            if (source == null) source = root.AddComponent<DeckLoadAboardSource>();
            source._deck = root.GetComponent<IDeckLoad>();
            ledger.AddSource(source);
            return source;
        }
    }
}
