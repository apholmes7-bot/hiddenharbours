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
        [Tooltip("Why the size limits above are what they are.")]
        [TextArea] public string SizeNote;
        public Vector2 Roads;
        [Tooltip("Physical deck limits, including the working berths. One record per wharf supplies them.")]
        public Rect Deck;
        [Tooltip("Water already allocated to the local fleet.")]
        public Rect Working;
        [Tooltip("Which way that water runs along its width, in degrees clockwise from north. 90 = east and west.")]
        public float WorkingBearing = 90f;
        [Tooltip("Set where this wall is a neighbour's berth: he may make fast here himself, but a hull the game " +
                 "lays goes to this other berth, and that berth's size limits are the ones in force.")]
        public PlayerBerth LaidAt;

        [Tooltip("A quay face drawn below its lip: metres above chart datum of that lip. The hull then lies with " +
                 "her drawn side at the drawn foot of the wall, at every tide. 0 = lie on the plan line (Face, Gap).")]
        public float LipElevation;
        [Tooltip("Which way that lip is drawn to run, in degrees clockwise from north, water to starboard.")]
        public float WallBearing = 90f;

        public bool HasDrawnWall => LipElevation > 0f;

        // Out from the wall, over the water.
        private Vector2 Seaward
        {
            get
            {
                float b = WallBearing * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(b), -Mathf.Sin(b));
            }
        }

        // A hull is drawn in the three-quarter view: her depth is squashed, the wharf plan is not.
        private float DrawnReachToWall(in HullFootprint hull, bool drawn)
        {
            float squash = drawn ? IsoGround.GroundDepthScale : 1f, reach = float.NegativeInfinity;
            Vector2 seaward = Seaward;
            for (int i = 0; i < 4; i++)
            {
                Vector2 arm = hull.Corner(i) - hull.Center;
                arm.y *= squash;
                reach = Mathf.Max(reach, -Vector2.Dot(arm, seaward));
            }
            return reach;
        }

        // Straight down the screen from the lip to the sea, less what the same sea lifts the hull: the water
        // level cancels, so one line serves every tide.
        private float DrawnFootOffLip => -TidalRide.ScreenRise(LipElevation, 0f) * Seaward.y;

        /// <summary>Metres of drawn water between her drawn side and the drawn foot of the wall. Negative when
        /// she is drawn over the wall.</summary>
        public float DrawnClearance(in HullFootprint hull) =>
            Vector2.Dot(hull.Center - Face, Seaward) - DrawnFootOffLip - DrawnReachToWall(hull, true);

        /// <summary>From where she is drawn against the wall to where she lies against it by plan. Everything
        /// that measures a reach between ship and shore measures from there: only the picture stands off.
        /// Whole while she lies as near the wall as the shift is long, gone at twice that.</summary>
        public Vector2 PlanSide(in HullFootprint hull)
        {
            if (!HasDrawnWall) return Vector2.zero;
            float apart = DrawnFootOffLip + DrawnReachToWall(hull, true) - Gap - DrawnReachToWall(hull, false);
            return -Seaward * Mathf.Clamp(2f * apart - Mathf.Abs(DrawnClearance(hull)), 0f, Mathf.Max(0f, apart));
        }

        public bool Fits(BoatHullDef hull) => LaidAt != null ? LaidAt.Fits(hull)
            : hull != null && hull.LengthMeters <= Length
            && HullPresence.HalfBeamOf(hull) <= HalfBeam && hull.DraughtMeters <= Draught;

        public Vector2 Centre(BoatHullDef hull) => Centre(hull.LengthMeters, HullPresence.HalfBeamOf(hull));

        /// <summary>Where a hull of this size lies against this wall. The neighbours' berths along it take
        /// their distance off the wall from here too, so two boats beside each other meet it alike.</summary>
        public Vector2 Centre(float lengthMetres, float halfBeamMetres)
        {
            if (HasDrawnWall)
                return Face + Seaward * (DrawnFootOffLip + DrawnReachToWall(HullFootprint.FromHeading(
                    Vector2.zero, Heading, lengthMetres, halfBeamMetres), true));
            return NorthHead
                ? Face + Vector2.right * (Gap + lengthMetres * .5f)
                : Face + Vector2.down * (Gap + halfBeamMetres);
        }

        /// <summary>From this berth's own wall out over the water, a unit step.</summary>
        public Vector2 AwayFromWall => HasDrawnWall ? Seaward : NorthHead ? Vector2.right : Vector2.down;

        /// <summary>What a hull's depth is squashed by when it is measured against this berth's wall: 1 for a plan
        /// line, the view's own scale for a drawn face.</summary>
        public float WallDepthScale => HasDrawnWall ? IsoGround.GroundDepthScale : 1f;

        /// <summary>Metres of water between a hull lying here and this berth's wall.</summary>
        public float WallClearance(in HullFootprint hull)
        {
            if (HasDrawnWall) return DrawnClearance(hull);
            float reach = float.NegativeInfinity;
            for (int i = 0; i < 4; i++) reach = Mathf.Max(reach, -Vector2.Dot(hull.Corner(i) - hull.Center, AwayFromWall));
            return Vector2.Dot(hull.Center - Face, AwayFromWall) - reach;
        }

        public const string NoticeTooBig = "She's a little too big for this berth. There's room for her in open water.";
        public const string NoticeAtTheRoads = "No berth here is big enough for her, so she's lying safe out in deep water.";

        public static void Refuse() => EventBus.Publish(new DevNotice(NoticeTooBig, true));

        // Arrival and save restoration cannot discard a player's hull. Leave it outside
        // the harbour if there is no suitable slot. A picker swap can simply be declined.
        public bool Place(Transform boat, BoatHullDef hull, bool canDecline)
        {
            if (LaidAt != null) return LaidAt.Place(boat, hull, canDecline);
            bool fits = Fits(hull);
            if (!fits)
            {
                if (canDecline)
                {
                    Refuse();
                    return false;
                }
                EventBus.Publish(new DevNotice(NoticeAtTheRoads, true));
            }
            boat.SetPositionAndRotation(fits ? Centre(hull) : Roads, Quaternion.Euler(0, 0, -Heading));
            return fits;
        }

        // The mooring line can go slack. Keep the live rotated outline on the water side
        // without cancelling drift along the wall or changing the water simulation.
        public Vector2 FenderOffset(in HullFootprint footprint)
        {
            if (HasDrawnWall) return Seaward * Mathf.Max(0f, -DrawnClearance(footprint));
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

        /// <summary><see cref="PlayerBerth.PlanSide"/> at the berth she is in, or zero.</summary>
        public Vector2 PlanSide(string region, Transform boat, BoatHullDef hull)
        {
            if (hull == null) return Vector2.zero;
            var slot = At(region, boat.position);
            if (slot == null || !slot.HasDrawnWall || !slot.Fits(hull)) return Vector2.zero;
            return slot.PlanSide(HullFootprint.FromBowDirection(boat.position, boat.up, hull.LengthMeters,
                HullPresence.HalfBeamOf(hull)));
        }

        /// <summary>
        /// The berth whose wall a hull lies at, or null: at a player's mark always, and in the
        /// water that wall keeps for the local boats when she lies within <paramref name="near"/> metres of it. The
        /// berth knows its wall where no ground or deck shows it, since a quay is drawn away from its plan.
        /// </summary>
        public PlayerBerth WallBeside(string region, in HullFootprint hull, float near)
        {
            if (string.IsNullOrEmpty(region)) return null;
            foreach (var slot in Slots)
            {
                if (slot.RegionId != region) continue;
                if (!slot.Approach.Contains(hull.Center)
                    && !(slot.Working.Contains(hull.Center) && slot.WallClearance(hull) < near)) continue;
                return slot;
            }
            return null;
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

        public bool IntersectsDeck(string region, in HullFootprint outline)
        {
            // A hull exactly on the fender line can lose a few float ulps in world coordinates.
            const float tolerance = 1e-4f;
            foreach (var slot in Slots)
            {
                if (slot.RegionId != region) continue;
                if (slot.HasDrawnWall && slot.Approach.Contains(outline.Center) &&
                    slot.DrawnClearance(outline) < -tolerance) return true;
                if (slot.Working.width > 0)
                {
                    var reserved = HullFootprint.FromHeading(slot.Working.center, slot.WorkingBearing,
                        slot.Working.width, slot.Working.height * .5f);
                    if (outline.SignedGapTo(reserved) < slot.Gap - tolerance) return true;
                }
                if (slot.Deck.width <= 0) continue;
                var deck = HullFootprint.FromHeading(slot.Deck.center, 90f, slot.Deck.width, slot.Deck.height * .5f);
                if (outline.SignedGapTo(deck) < slot.Gap - tolerance) return true;
            }
            return false;
        }

        /// <summary>A saved boat is laid clear of the drawn wall where she lay along it: a hand's breadth off the
        /// planks, never the length of the berth away to its mark.</summary>
        public void LayOffTheWall(Transform boat, BoatHullDef hull, string region)
        {
            var slot = hull != null ? At(region, boat.position) : null;
            if (slot == null || !slot.HasDrawnWall || !slot.Fits(hull)) return;
            boat.position += (Vector3)slot.FenderOffset(HullFootprint.FromBowDirection(boat.position, boat.up,
                hull.LengthMeters, HullPresence.HalfBeamOf(hull)));
        }

        /// <summary>Is this point in the solid of a wharf? No boat's middle can be.</summary>
        public bool InsideAWharf(string region, Vector2 at)
        {
            foreach (var slot in Slots)
                if (slot.RegionId == region && slot.Deck.width > 0 && slot.Deck.Contains(at)) return true;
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
