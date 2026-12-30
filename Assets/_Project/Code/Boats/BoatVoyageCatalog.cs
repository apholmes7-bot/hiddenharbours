using System;
using System.Collections.Generic;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>Joins each voyage record to the hull it is for</b> (crew slice R2): the record's minimums and
    /// work, the hull's <see cref="BoatHullDef.CrewSlots"/> as the day limit, and the hull's interior
    /// <c>sleep</c> anchors as the bunks (<see cref="HullBunks.Of"/>). The Core
    /// <see cref="IVoyageCatalog"/> the roster reads through <see cref="GameServices.Voyages"/>.
    ///
    /// <para><b>Grows as hulls are met</b> (deckhand slice S2). Built from the hulls and records the
    /// caller holds, then <see cref="AddHull"/> and <see cref="AddOwner"/> join more hulls as they are
    /// met at runtime: <see cref="BoatVoyageRegistration"/> registers one live catalog and feeds it the
    /// fleet's hulls and every moored boat's owner. It is also the Core <see cref="IBoatOwnerHulls"/>
    /// (owner id to hull id). A record whose hull is not met is left out: no spec is better than a spec
    /// with made-up limits. The first record for a hull wins.</para>
    /// </summary>
    public sealed class BoatVoyageCatalog : IVoyageCatalog, IBoatOwnerHulls
    {
        private readonly Dictionary<string, BoatVoyageDef> _recordByHull = new Dictionary<string, BoatVoyageDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, VoyageSpec> _specs = new Dictionary<string, VoyageSpec>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _hullOfOwner = new Dictionary<string, string>(StringComparer.Ordinal);

        public BoatVoyageCatalog(IEnumerable<BoatHullDef> hulls, IEnumerable<BoatVoyageDef> voyages)
        {
            if (voyages != null)
                foreach (var v in voyages)
                    if (v != null && !string.IsNullOrEmpty(v.HullId) && !_recordByHull.ContainsKey(v.HullId))
                        _recordByHull.Add(v.HullId, v);
            if (hulls != null)
                foreach (var h in hulls) AddHull(h);
        }

        /// <summary>How many hulls have a spec.</summary>
        public int Count => _specs.Count;

        public bool TryGet(string hullId, out VoyageSpec spec)
        {
            spec = null;
            return !string.IsNullOrEmpty(hullId) && _specs.TryGetValue(hullId, out spec);
        }

        /// <summary>Join this hull to its voyage record. True when the hull now has a spec (already, or just
        /// added); false for a null hull, a hull with no id, or one with no voyage record.</summary>
        public bool AddHull(BoatHullDef hull)
        {
            if (hull == null || string.IsNullOrEmpty(hull.Id)) return false;
            if (_specs.ContainsKey(hull.Id)) return true;
            if (!_recordByHull.TryGetValue(hull.Id, out var record)) return false;
            VoyageSpec spec = SpecFor(hull, record);
            if (spec == null) return false;
            _specs.Add(hull.Id, spec);
            return true;
        }

        /// <summary>Record which hull this owner sails, and join that hull (<see cref="AddHull"/>). True when
        /// the owner is known and the hull has a spec. An owner already known keeps its first hull.</summary>
        public bool AddOwner(BoatOwnerDef owner)
        {
            if (owner == null || string.IsNullOrEmpty(owner.Id) || owner.Boat == null) return false;
            if (!AddHull(owner.Boat)) return false;
            if (!_hullOfOwner.ContainsKey(owner.Id)) _hullOfOwner.Add(owner.Id, owner.Boat.Id);
            return true;
        }

        public bool TryGetHull(string ownerId, out string hullId)
        {
            hullId = null;
            return !string.IsNullOrEmpty(ownerId) && _hullOfOwner.TryGetValue(ownerId, out hullId);
        }

        /// <summary>One hull's spec: the record joined with the two numbers the hull owns.</summary>
        public static VoyageSpec SpecFor(BoatHullDef hull, BoatVoyageDef voyage)
        {
            if (hull == null || voyage == null) return null;
            return voyage.ToSpec(hull.CrewSlots, HullBunks.Of(hull), hull.Propulsion.IsTowed());
        }
    }

    /// <summary>A hull's bunks, read the one way (<see cref="BunkCount.Of"/>) from the interior her
    /// visual names. No visual or no interior is no bunk.</summary>
    public static class HullBunks
    {
        public static int Of(BoatHullDef hull)
            => hull != null && hull.Visual != null ? BunkCount.Of(hull.Visual.Interior) : 0;
    }
}
