using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>Every voyage record, in one list the game can load</b> (deckhand slice S2). The records live one
    /// per hull under <c>Data/Boats/Voyages/</c> (ADR 0003); this asset, at
    /// <c>Data/Resources/Boats/BoatVoyageLibrary.asset</c>, only points at them so the live
    /// <see cref="BoatVoyageCatalog"/> can be built without the editor. It holds no hulls: a hull joins
    /// the catalog when the game meets it (<see cref="BoatVoyageRegistration"/>), so no hull art is loaded
    /// for this list. Content validation checks it lists every record exactly once.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Boat Voyage Library", fileName = "BoatVoyageLibrary")]
    public sealed class BoatVoyageLibrary : ScriptableObject
    {
        /// <summary>Where the one shipped asset loads from under <c>Resources</c>.</summary>
        public const string ResourcesPath = "Boats/BoatVoyageLibrary";

        [Tooltip("Every BoatVoyageDef, once each. Add a record here when you add one under Data/Boats/Voyages.")]
        public BoatVoyageDef[] Voyages = Array.Empty<BoatVoyageDef>();

        /// <summary>The shipped asset, or null when it is missing.</summary>
        public static BoatVoyageLibrary Load() => Resources.Load<BoatVoyageLibrary>(ResourcesPath);
    }
}
