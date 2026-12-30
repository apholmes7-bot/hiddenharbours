#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// The built yard table used by mowing, grass suppression and boundary placement.
    /// Five rows use V1 outlines. The two west homes, the cottage plot and camper lot keep
    /// their existing geometry. The post office and cream saltbox outlines stay unbound.
    /// Active V1 rows hold their hulls with a .6 m margin; held rows retain the circle check.
    /// </summary>
    public static class StPetersYards
    {
        /// <summary>Stable keys. Anything asking for a specific yard asks by one of these.</summary>
        public const string SchoolYard = "School";
        public const string GeneralStoreYard = "GeneralStore";
        public const string WhiteFarmhouseYard = "WhiteFarmhouse";
        public const string RedSaltboxYard = "RedSaltbox";
        public const string SageCottageYard = "SageCottage";
        public const string HarbourGableYard = "HarbourGable";
        public const string WhiteGableYard = "WhiteGable";
        public const string GinnyPlotYard = "GinnyPlot";
        public const string CamperLotYard = "CamperLot";

        /// <summary>
        /// The largest building footprint on the island, as a half-diagonal (m) — the general store's
        /// 8.00 × 10.00 m shell, 6.40 m at any facing.
        ///
        /// <para><b>⚠ THIS IS NOT <see cref="StPetersGrass.BuildingClearanceMetres"/> AND MUST NOT BECOME
        /// IT.</b> That number is 7 m: the footprint PLUS the margin that keeps the meadow off a wall.
        /// A yard is asked a different question — <i>does the lawn reach the building's walls</i> — and
        /// the 0.60 m of margin is exactly what this village has no room to spend twice.
        /// <c>StPetersYardTests</c> pins the ordering, so if a bigger shell ever raises the clearance this
        /// number is next to it and gets looked at.</para>
        /// </summary>
        public const float DwellingFootprintRadiusMetres = 6.4f;

        /// <summary>
        /// The camper's own reserved ground (m).
        ///
        /// <para><b>⚠ STATED, NOT READ, AND THE REASON IS A SILENT FAILURE.</b>
        /// <see cref="StPetersCamperLot.FootprintRadiusMetres"/> comes off the camper sidecar and is
        /// documented to return <b>zero</b> when that sidecar cannot be read. A yard whose SHAPE derived
        /// from it would quietly become a different rectangle on any run where the asset was missing —
        /// the yard would still build, still paint and still fence, in the wrong place. So the geometry
        /// takes this constant and <c>StPetersYardTests</c> pins it against the sidecar when the sidecar
        /// reads, reporting rather than passing vacuously when it does not.</para>
        /// </summary>
        public const float CamperFootprintRadiusMetres = 5.21f;

        /// <summary>How far a building stands in from the BACK boundary of its yard, over and above its
        /// own footprint (m). A stride: enough that the lawn closes behind the house rather than ending
        /// at its wall, and no more, because in this village every centimetre spent behind a house is one
        /// the lawn in front of it does not get.</summary>
        public const float BackSetMarginMetres = 0.6f;

        /// <summary>The gaps in Aunt Ginny's rail where the plot path comes in and where she goes out to her
        /// garden (m): a cart's width, no leaf. Her rail runs up the screen, so at the kit's own 1.8 m the near post and its shadow lay
        /// over the path it had been opened for and the fence read as shut.</summary>
        public const float GinnyGapMetres = 3.0f;

        /// <summary>
        /// The table.
        ///
        /// <para><b>⚠ A PROPERTY, not a <c>static readonly</c> array</b> — the same type-initialisation
        /// trap <see cref="NineMileCreekRoads.PublicTownLots"/> carries its own warning about. A static
        /// field initialised from another type's statics binds at type-init time, and a run where this
        /// type initialised first would take a set of <c>Vector3.zero</c>s and put every yard on the
        /// origin with nothing failing. Memoised for the same reason
        /// <see cref="StPetersWoodlandZones.Zones"/> is: the meadow asks about tens of thousands of
        /// candidate sites per build.</para>
        /// </summary>
        public static IReadOnlyList<Yard> Yards
        {
            get
            {
                if (_yards != null) return _yards;

                float r = DwellingFootprintRadiusMetres;
                float back = r + BackSetMarginMetres;

                var rows = new List<Yard>
                {
                    // V1 bindings; the two west homes keep their main yard geometry below.
                    StPetersVillageYards.FromDef(SchoolYard),
                    StPetersVillageYards.FromDef(GeneralStoreYard),

                    // Kept, not Striped: the owner held his original three (school, store, sage
                    // cottage) when offered the swap. Her pickets carry the pride here.
                    WhiteFarmhouse(r),

                    RedSaltbox(r),

                    StPetersVillageYards.FromDef(SageCottageYard),
                    StPetersVillageYards.FromDef(HarbourGableYard),
                    StPetersVillageYards.FromDef(WhiteGableYard),
                    // Post office and cream saltbox YardDefs stay unbound until the side-entry item.

                    // ---- Aunt Ginny's, out on her own plot in the eastern woods --------------------
                    // ⚠ HER DOORYARD, NOT HER PLOT. StPetersGinnyPlot.ClearingRadius (20 m) is the land
                    // she holds and the woods stand off; this is the part of it she MOWS. It is narrow
                    // and DEEP — a strip running down the way her lane comes up from the village —
                    // because that is both what a dooryard is and the one shape that leaves her three
                    // sheds outside it. They sit on rough grass on their own clearance discs, which is
                    // what a let-go rural property looks like and what stops the plot reading as tended.
                    OnPlotPath(Yard.Facing(GinnyPlotYard, StPetersGinnyPlot.CottagePos, r,
                                new Vector2(13.0f, 18.0f), StPetersGinnyPlot.Approach, YardFence.SplitRail,
                                "split rail, half of it leaning: the fence is still there because nobody " +
                                "took it away, not because anybody keeps it",
                                back, mown: MownStyle.Rough)),

                    // ---- the camper on the back lot ------------------------------------------------
                    Yard.Facing(CamperLotYard, StPetersCamperLot.LotPos, CamperFootprintRadiusMetres,
                                new Vector2(11.0f, 11.5f), StPetersGinnyPlot.CottagePos, YardFence.None,
                                "a second dwelling (ADR 0037) on the back of her land — mown ground " +
                                "round the door and no fence, because you do not fence off a corner of " +
                                "your own lot",
                                CamperFootprintRadiusMetres + BackSetMarginMetres,
                                mown: MownStyle.Kept),
                };

                _yards = rows.ToArray();
                return _yards;
            }
        }

        static Yard[] _yards;

        /// <summary>Drop the memo. Nothing in a build needs this — the table is a pure function of
        /// authored constants — but a test that moves a building and wants the yards to follow does.
        /// </summary>
        public static void InvalidateCache() => _yards = null;

        /// <summary>Is this ground inside somebody's yard? The question the meadow asks.</summary>
        public static bool IsInsideAYard(Vector2 p) => YardPlan.IsInsideAny(Yards, p);

        /// <summary>The yard called <paramref name="name"/>, or a failure naming the table.</summary>
        public static Yard Require(string name) => YardPlan.Require(Yards, name);

        static Vector2 V2(Vector3 v) => new Vector2(v.x, v.y);

        // ---- the two homesteads east of the green ---------------------------------------------------

        /// <summary>The farmhouse yard's ground half-extents (m), along the house's own two axes:
        /// south-west (front, porch side), north-east, south-east and north-west. Each is at least the
        /// dwelling radius over the depth-squashed distance factor, so the world circle the yard tests hold
        /// it to fits inside.</summary>
        public const float FarmhouseFrontMetres = 8.9f, FarmhouseBackMetres = 8.4f,
                           FarmhouseSouthEastMetres = 8.4f, FarmhouseNorthWestMetres = 8.9f;

        /// <summary>The red saltbox yard, axis-aligned with the house (west, east, south, north edges in
        /// world metres). The north and south runs are six post-and-rail panels each.</summary>
        public const float SaltboxWest = 16.1f, SaltboxEast = 32.42f, SaltboxSouth = -1.62f, SaltboxNorth = 14.7f;

        // The two Rose’s Lane gates are centred on the south-facing doors.
        static Yard WhiteFarmhouse(float radius) => Homestead(WhiteFarmhouseYard, "white_farmhouse");
        static Yard RedSaltbox(float radius) => Homestead(RedSaltboxYard, "red_saltbox");

        static Yard Homestead(string name, string key)
        {
            var lot = StPetersVillageYards.Read<LotDef>("lot.st_peters." + key);
            var yard = StPetersVillageYards.Read<YardDef>("yard.st_peters." + key);
            var plan = StPetersVillageYards.Read<VillagePlanDef>("village_plan.st_peters");
            var hull = System.Array.Find(plan.Footprints, f => f.Id == lot.FootprintId).LocalBounds;
            return StPetersVillageYards.FromData(name, lot.Position, hull, yard.Outline, yard.Gate, yard.Fence, yard.Mown);
        }

        /// <summary>World offset of a point <paramref name="s"/> ground metres along bearing 45° and
        /// <paramref name="t"/> along bearing 315°, drawn on the ¾ camera.</summary>
        public static Vector2 IsoGroundDiagonal(float s, float t)
        {
            const float invRoot2 = 0.70710678f;
            return new Vector2((s - t) * invRoot2, (s + t) * invRoot2 * IsoGround.GroundDepthScale);
        }

        // Her entrance follows the actual walk, including its last bend before the step. The second opening is
        // on the line she walks from her step to her garden, outside the south rail.
        static Yard OnPlotPath(Yard yard)
        {
            var path = StPetersVillageYards.Read<RouteDef>("route.stpeters.plot_path").Points;
            var gates = new[] { CrossingOf(yard, path), CrossingOf(yard, StPetersGinnyPlot.Dooryard, StPetersGinnyPlot.GardenPos) };
            return new Yard(yard.Name, yard.Owner, yard.OwnerRadiusMetres, yard.Polygon, yard.Fence,
                gates, yard.Reason, yard.Mown, GinnyGapMetres);
        }

        static Vector2 CrossingOf(in Yard yard, params Vector2[] path)
        {
            for (int i = 1; i < path.Length; i++)
            for (int k = 0; k < yard.Polygon.Count; k++)
            {
                yard.Polygon.Edge(k, out var a, out var b);
                if (!VillageGeometry.Intersects(a, b, path[i-1], path[i])) continue;
                var normal = Vector2.Perpendicular(path[i] - path[i-1]);
                float fraction = Vector2.Dot(normal, path[i-1] - a) / Vector2.Dot(normal, b - a);
                return Vector2.Lerp(a, b, fraction);
            }
            throw new System.InvalidOperationException("The plot path and the garden walk must each cross Ginny's rail.");
        }
    }
}
#endif
