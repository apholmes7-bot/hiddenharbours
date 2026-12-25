using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>One player slot, in region metres. The scene's mark is a reference for the
    /// design boat. Only the gunwale (or bow at the head) belongs on the fender line.</summary>
    public sealed class PlayerBerth : ScriptableObject
    {
        public string Id;
        public string RegionId;
        public Rect Approach;
        public Vector2 Face;
        public float Gap;
        public bool NorthHead;
        public float Heading;
        public float Length, HalfBeam, Draught;
        public Vector2 Roads;
        [Tooltip("Physical deck limits, including the working berths. One record per wharf supplies them.")]
        public Rect Deck;
        [Tooltip("Water already allocated to the local fleet.")]
        public Rect Working;

        public bool Fits(BoatHullDef hull) => hull != null && hull.LengthMeters <= Length
            && HullPresence.HalfBeamOf(hull) <= HalfBeam && hull.DraughtMeters <= Draught;

        public Vector2 Centre(BoatHullDef hull)
        {
            float side = Gap + HullPresence.HalfBeamOf(hull);
            return NorthHead
                ? Face + Vector2.right * (Gap + hull.LengthMeters * .5f)
                : Face + Vector2.down * side;
        }

        /// <summary>From this berth's own wall out over the water, a unit step.</summary>
        public Vector2 AwayFromWall => NorthHead ? Vector2.right : Vector2.down;

        /// <summary>Metres of water between a hull lying here and this berth's wall.</summary>
        public float WallClearance(in HullFootprint hull)
        {
            float reach = float.NegativeInfinity;
            for (int i = 0; i < 4; i++) reach = Mathf.Max(reach, -Vector2.Dot(hull.Corner(i) - hull.Center, AwayFromWall));
            return Vector2.Dot(hull.Center - Face, AwayFromWall) - reach;
        }

        public static void Refuse() => EventBus.Publish(new DevNotice("Too big for this berth. Try open water.", true));

        // Arrival and save restoration cannot discard a player's hull. Leave it outside
        // the harbour if there is no suitable slot. A picker swap can simply be declined.
        public bool Place(Transform boat, BoatHullDef hull, bool canDecline)
        {
            bool fits = Fits(hull);
            if (!fits)
            {
                Refuse();
                if (canDecline) return false;
            }
            boat.SetPositionAndRotation(fits ? Centre(hull) : Roads, Quaternion.Euler(0, 0, -Heading));
            return fits;
        }

        // The mooring line can go slack. Keep the live rotated outline on the water side
        // without cancelling drift along the wall or changing the water simulation.
        public Vector2 FenderOffset(in HullFootprint footprint)
        {
            float minX = float.PositiveInfinity, maxY = float.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                var corner = footprint.Corner(i);
                minX = Mathf.Min(minX, corner.x);
                maxY = Mathf.Max(maxY, corner.y);
            }
            return NorthHead
                ? Vector2.right * Mathf.Max(0, Face.x + Gap - minX)
                : Vector2.down * Mathf.Max(0, maxY - (Face.y - Gap));
        }
    }

    /// <summary>The hull's local berth lookup. No global player or selected harbour.</summary>
    public sealed class BerthChart
    {
        private PlayerBerth[] _slots;
        private PlayerBerth[] Slots => _slots ??= Resources.LoadAll<PlayerBerth>("PlayerBerths");

        public PlayerBerth ById(string id)
        {
            if (!string.IsNullOrEmpty(id))
                foreach (var slot in Slots)
                    if (slot.Id == id) return slot;
            return null;
        }

        public PlayerBerth At(string region, Vector2 position)
        {
            if (string.IsNullOrEmpty(region)) return null;
            foreach (var slot in Slots)
                if (slot.RegionId == region && slot.Approach.Contains(position)) return slot;
            return null;
        }

        /// <summary>
        /// Which way is off the wall a hull lies at, as the berth itself says: at a player's mark always, and in the
        /// water that wall keeps for the local boats when she lies within <paramref name="near"/> metres of it. The
        /// berth knows its wall where no ground or deck shows it, since a quay is drawn away from its plan.
        /// </summary>
        public bool TryWallBeside(string region, in HullFootprint hull, float near, out Vector2 away)
        {
            away = default;
            if (string.IsNullOrEmpty(region)) return false;
            foreach (var slot in Slots)
            {
                if (slot.RegionId != region) continue;
                if (!slot.Approach.Contains(hull.Center)
                    && !(slot.Working.Contains(hull.Center) && slot.WallClearance(hull) < near)) continue;
                away = slot.AwayFromWall;
                return true;
            }
            return false;
        }

        /// <summary>
        /// The berth a hull is laid at when the one at her mark is too small for her: the berth her offer
        /// names (<see cref="BoatDeliveries"/>). Null leaves her at her mark. Loads the offers, so ask only
        /// on a load.
        /// </summary>
        public PlayerBerth DeliveryInstead(string region, Vector2 position, BoatHullDef hull)
        {
            var here = At(region, position);
            if (hull == null || here == null || here.Fits(hull)) return null;
            var named = ById(BoatDeliveries.BerthIdFor(hull.Id));
            return named != null && named.Fits(hull) ? named : null;
        }

        public bool IntersectsDeck(string region, Transform boat, BoatHullDef hull)
        {
            if (string.IsNullOrEmpty(region) || hull == null) return false;
            var outline = HullFootprint.FromBowDirection(boat.position, boat.up, hull.LengthMeters, HullPresence.HalfBeamOf(hull));
            return IntersectsDeck(region, outline);
        }

        internal bool IntersectsDeck(string region, in HullFootprint outline)
        {
            // A hull exactly on the fender line can lose a few float ulps in world coordinates.
            const float tolerance = 1e-4f;
            foreach (var slot in Slots)
            {
                if (slot.RegionId != region || slot.Deck.width <= 0) continue;
                if (slot.Working.width > 0)
                {
                    var reserved = HullFootprint.FromHeading(slot.Working.center, 90f,
                        slot.Working.width, slot.Working.height * .5f);
                    if (outline.SignedGapTo(reserved) < slot.Gap - tolerance) return true;
                }
                var deck = HullFootprint.FromHeading(slot.Deck.center, 90f, slot.Deck.width, slot.Deck.height * .5f);
                if (outline.SignedGapTo(deck) < slot.Gap - tolerance) return true;
            }
            return false;
        }

        public bool FitAtMark(Transform boat, BoatHullDef hull, bool canDecline, string region)
        {
            var slot = At(region, boat.position);
            if (hull == null) return true;
            if (slot == null)
            {
                if (!canDecline || !IntersectsDeck(region, boat, hull)) return true;
                PlayerBerth.Refuse();
                return false;
            }
            // The approach also covers other safe moorings. Preserve their position and heading.
            if (slot.Fits(hull) && !IntersectsDeck(region, boat, hull)) return true;
            return slot.Place(boat, hull, canDecline);
        }
    }
}
