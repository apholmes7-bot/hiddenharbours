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
        static PlayerBerth[] _slots;

        public static PlayerBerth At(string region, Vector2 position)
        {
            if (string.IsNullOrEmpty(region)) return null;
            _slots ??= Resources.LoadAll<PlayerBerth>("PlayerBerths");
            foreach (var slot in _slots)
                if (slot.RegionId == region && slot.Approach.Contains(position)) return slot;
            return null;
        }

        public static bool IntersectsDeck(string region, Transform boat, BoatHullDef hull)
        {
            if (string.IsNullOrEmpty(region) || hull == null) return false;
            var outline = HullFootprint.FromBowDirection(boat.position, boat.up, hull.LengthMeters, HullPresence.HalfBeamOf(hull));
            _slots ??= Resources.LoadAll<PlayerBerth>("PlayerBerths");
            foreach (var slot in _slots)
            {
                if (slot.RegionId != region || slot.Deck.width <= 0) continue;
                var deck = HullFootprint.FromHeading(slot.Deck.center, 90f, slot.Deck.width, slot.Deck.height * .5f);
                if (outline.SignedGapTo(deck) < slot.Gap) return true;
            }
            return false;
        }

        public bool Fits(BoatHullDef hull) => hull != null && hull.LengthMeters <= Length
            && HullPresence.HalfBeamOf(hull) <= HalfBeam && hull.DraughtMeters <= Draught;

        public Vector2 Centre(BoatHullDef hull)
        {
            float side = Gap + HullPresence.HalfBeamOf(hull);
            return NorthHead
                ? Face + new Vector2(Gap + hull.LengthMeters * .5f, side)
                : Face + Vector2.down * side;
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

        public static bool FitAtMark(Transform boat, BoatHullDef hull, bool canDecline, string region = null)
        {
            var slot = At(region ?? GameServices.CurrentRegionId, boat.position);
            if (hull == null) return true;
            if (slot == null)
            {
                if (!canDecline || !IntersectsDeck(region ?? GameServices.CurrentRegionId, boat, hull)) return true;
                Refuse();
                return false;
            }
            return slot.Place(boat, hull, canDecline);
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
}
