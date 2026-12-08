#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using static HiddenHarbours.App.Editor.NmcBuildingShells;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>NINE MILE CREEK'S THREE HOUSES FOR SALE, AS WALK-IN SHELLS</b> (owner: modest houses of the period for
    /// sale in the town, each with real rooms; every residence has a kitchen and a bathroom). The same route as
    /// the town's other new buildings: each is a <see cref="NmcBuildingShells.Shell"/> that
    /// <see cref="NmcBuildingShells.BuildPrefabs"/> builds into a seamless room (ADR 0036) and one named scene
    /// patch stands under <see cref="NmcBuildingShells.RootName"/>; <see cref="NmcBuildingArt"/> then dresses the
    /// prefab in the baked art (<c>docs/art/rigs/nmc-wholesale-homes-kit</c>).
    ///
    /// <para><b>The plan frame.</b> Every number below is the art rig's own plan metres (e east, n north, the main
    /// body's centre at 0), so the walls the player walks into are the walls the cutaway draws. A shell's model frame
    /// is centred on its footprint, so where the footprint takes in an ell its centre sits off the body's centre by
    /// <see cref="CentreGablePlanOffset"/> and every model x is the plan e less that offset.</para>
    ///
    /// <para><b>What is solid inside.</b> The partitions (cut down in the art, full height for walking), and the
    /// pieces that stand against a wall and that nobody walks through: the kitchen counters and the tubs. Beds,
    /// sofas and tables are drawn into the cutaway and left walkable, so no doorway is ever blocked by a bed.</para>
    ///
    /// <para><b>No sale is wired.</b> No <c>HomeDoor</c> and no resident. Each house is listed by its own
    /// home record in <c>Data/Homes</c>, which holds its price: <c>home.nmc_shore_lane_saltbox</c>,
    /// <c>home.nmc_sale_house_centre_gable</c> and <c>home.nmc_sale_house_bungalow</c>.</para>
    /// </summary>
    public static class NmcSaleHouses
    {
        // Constants only here (no static readonly reads of NmcBuildingShells): NmcBuildingShells.All reads these
        // shells while its own statics initialise, so nothing here may read a static of it that is not a const.

        /// <summary>The partition height for walking (the art draws it cut down at 1.1 m).</summary>
        const float PartitionMetres = 2.4f;
        /// <summary>A kitchen counter's and a tub's height, metres.</summary>
        const float CounterMetres = 0.9f, TubMetres = 0.55f;

        /// <summary>The centre gable's footprint takes in its back-kitchen ell, so its centre sits this far east of
        /// the main body's centre (the art's pivot): the footprint runs e -4.5 to 8.0.</summary>
        public const float CentreGablePlanOffset = 1.75f;

        /// <summary>The front yard each house keeps clear of trees and hedges in front of its door, beyond the
        /// town's footprint margin, metres: the bungalow's site had a red oak standing over its east end.</summary>
        public const float FrontYardMetres = 2.5f;

        static readonly Color Floor = new Color(0.66f, 0.55f, 0.40f);
        static readonly Color Wall = new Color(0.86f, 0.82f, 0.72f);
        static readonly Color Fitted = new Color(0.80f, 0.80f, 0.78f);

        /// <summary>A partition from the rig's <c>pt(e0, e1, n0, n1, gaps, along)</c>, as the solid runs between its
        /// doorways, shifted by <paramref name="dx"/> into the shell's model frame.</summary>
        static IEnumerable<Block> Partition(string name, float e0, float e1, float n0, float n1, bool alongE, float dx,
                                            params float[] gaps)
        {
            float a = alongE ? e0 : n0, end = alongE ? e1 : n1;
            int k = 0;
            var cuts = new List<(float, float)>();
            for (int i = 0; i + 1 < gaps.Length; i += 2) cuts.Add((gaps[i], gaps[i + 1]));
            cuts.Sort((p, q) => p.Item1.CompareTo(q.Item1));
            foreach ((float g0, float g1) in cuts)
            {
                if (g0 > a) yield return Run(name + "_" + k++, a, g0);
                a = Mathf.Max(a, g1);
            }
            if (end > a) yield return Run(name + "_" + k, a, end);

            Block Run(string n, float from, float to) => alongE
                ? new Block(n, from - dx, to - dx, n0, n1, PartitionMetres, Wall, true)
                : new Block(n, e0 - dx, e1 - dx, from, to, PartitionMetres, Wall, true);
        }

        static Block Solid(string name, float e0, float e1, float n0, float n1, float height, float dx) =>
            new Block(name, e0 - dx, e1 - dx, n0, n1, height, Fitted, true);

        static Zone Room(string name, float e0, float e1, float n0, float n1, float dx) =>
            new Zone(name, e0 - dx, e1 - dx, n0, n1, Floor);

        static Block[] Concat(params IEnumerable<Block>[] parts)
        {
            var all = new List<Block>();
            foreach (var p in parts) all.AddRange(p);
            return all.ToArray();
        }

        // ---- the saltbox on Shore Lane ------------------------------------------------------------------------

        /// <summary>
        /// <b>The fisherman's saltbox</b> (<c>structure.nmc_shore_lane_6</c>, listed as
        /// <c>home.nmc_shore_lane_saltbox</c>): the Shore Lane key scene's lot 6, gable end to the sea, the deck
        /// door to the camera. The key scene stands it at (-196, -160); it stands 2.2 m further south and 2.2 m
        /// further west here, so its walls keep the town's 2 m margin from the round end of the lot's yard
        /// (<c>yard.nmc_shore_lane_6</c>, which runs down from the lane to y -155 for the lane door the art draws in
        /// the north wall). The lean-to
        /// gear shed on the west end is solid from outside and not walked into; the deck is walked on.
        /// </summary>
        public static readonly Shell Saltbox = new Shell
        {
            Name = "NmcHouseShoreLaneSaltbox", Step = "24-sale-house-saltbox",
            Why = "the for-sale saltbox on Shore Lane's lot 6 (structure.nmc_shore_lane_6, home.nmc_shore_lane_saltbox)",
            BuildingKey = "shore_lane_saltbox",
            Centre = new Vector2(-198.2f, -162.2f),
            WidthMetres = 7.2f, LengthMetres = 10f, EavesMetres = 3.7f,
            DoorOnPlusY = false, DoorAcrossMetres = -0.35f, YardMetres = FrontYardMetres,
            ShellTint = Wall, FloorTint = Floor,
            Zones = new[]
            {
                Room("Living", -3.6f, 0.6f, -5f, -0.8f, 0f), Room("Kitchen", 0.6f, 3.6f, -5f, 0.6f, 0f),
                Room("Bedroom", -3.6f, -0.6f, -0.8f, 2.6f, 0f), Room("Stair", -0.6f, 0.6f, -0.8f, 2.6f, 0f),
                Room("Bath", 0.6f, 3.6f, 0.6f, 2.6f, 0f), Room("Mudroom", -3.6f, 3.6f, 2.6f, 5f, 0f),
            },
            Blocks = Concat(
                Partition("WallLivingKitchen", 0.55f, 0.65f, -5f, 2.6f, false, 0f, -2.2f, -1.3f, 1.0f, 1.8f),
                Partition("WallLivingBedroom", -3.6f, 0.55f, -0.85f, -0.75f, true, 0f, -2.4f, -1.6f, -0.5f, 0.5f),
                Partition("WallKitchenBath", 0.65f, 3.6f, 0.55f, 0.65f, true, 0f, 1.6f, 2.4f),
                Partition("WallMudroom", -3.6f, 3.6f, 2.55f, 2.65f, true, 0f, -0.5f, 0.5f, -3.3f, -2.5f),
                Partition("WallStair", -0.65f, -0.55f, -0.75f, 2.55f, false, 0f),
                new[]
                {
                    Solid("KitchenCounter", 1.2f, 3.45f, -4.85f, -4.25f, CounterMetres, 0f),
                    Solid("Tub", 2.85f, 3.5f, 0.75f, 2.45f, TubMetres, 0f),
                    // the lean-to gear shed, outside the west wall: solid from outside, drawn by the exterior
                    Solid("GearShed", -7.2f, -3.6f, -4.0f, 1.2f, 3.2f, 0f),
                }),
        };

        // ---- the centre-gable house ---------------------------------------------------------------------------

        /// <summary>
        /// <b>The centre-gable storey-and-a-half</b> (<c>structure.nmc_sale_house_centre_gable</c>, proposed id, no
        /// listing): butter clapboard, the back-kitchen ell to the east. The footprint takes in the ell (the kitchen
        /// is in it), so it is 12.5 m by 7 m; the ground in front of the ell, inside that rectangle, is closed off
        /// (<c>EllForecourt</c>), and the main body's east wall becomes an inner wall with the doorway to the ell.
        /// Site: on the inland side of Shore Lane's north-west run, a short walk from the lane.
        /// </summary>
        public static readonly Shell CentreGable = new Shell
        {
            Name = "NmcHouseCentreGable", Step = "25-sale-house-centre-gable",
            Why = "the for-sale centre-gable house by Shore Lane (structure.nmc_sale_house_centre_gable, proposed)",
            BuildingKey = "sale_house_centre_gable",
            Centre = new Vector2(-232f + CentreGablePlanOffset, -128f),
            WidthMetres = 12.5f, LengthMetres = 7f, EavesMetres = 4.1f,
            DoorOnPlusY = false, DoorAcrossMetres = -CentreGablePlanOffset, YardMetres = FrontYardMetres,
            ShellTint = Wall, FloorTint = Floor,
            Zones = new[]
            {
                Room("Parlour", -4.5f, -1.0f, -3.5f, 0.5f, CentreGablePlanOffset),
                Room("Hall", -1.0f, 1.0f, -3.5f, 0.5f, CentreGablePlanOffset),
                Room("Bedroom", 1.0f, 4.5f, -3.5f, 0.5f, CentreGablePlanOffset),
                Room("Bath", -4.5f, -1.8f, 0.5f, 3.5f, CentreGablePlanOffset),
                Room("Dining", -1.8f, 4.5f, 0.5f, 3.5f, CentreGablePlanOffset),
                Room("Kitchen", 4.5f, 8.0f, -0.5f, 3.5f, CentreGablePlanOffset),
            },
            Blocks = Concat(
                Partition("WallParlourHall", -1.05f, -0.95f, -3.5f, 0.5f, false, CentreGablePlanOffset, -2.6f, -1.7f),
                Partition("WallHallBedroom", 0.95f, 1.05f, -3.5f, 0.5f, false, CentreGablePlanOffset, -2.6f, -1.7f),
                Partition("WallFrontBack", -4.5f, 4.5f, 0.45f, 0.55f, true, CentreGablePlanOffset, -0.8f, 0.0f, 2.0f, 2.9f),
                Partition("WallBathDining", -1.85f, -1.75f, 0.55f, 3.5f, false, CentreGablePlanOffset, 1.6f, 2.4f),
                Partition("WallBodyEll", 4.35f, 4.5f, -3.5f, 3.5f, false, CentreGablePlanOffset, 0.6f, 1.5f),
                new[]
                {
                    // the ground in front of the ell and the ell's south wall, inside the footprint's rectangle
                    new Block("EllForecourt", 4.5f - CentreGablePlanOffset, 8.0f - CentreGablePlanOffset, -3.5f, -0.35f,
                              PartitionMetres, Wall, true),
                    Solid("KitchenCounter", 4.75f, 6.6f, -0.35f, 0.25f, CounterMetres, CentreGablePlanOffset),
                    Solid("Tub", -4.35f, -2.6f, 2.75f, 3.35f, TubMetres, CentreGablePlanOffset),
                }),
        };

        // ---- the hip-roof bungalow ----------------------------------------------------------------------------

        /// <summary>
        /// <b>The hip-roof bungalow</b> (<c>structure.nmc_sale_house_bungalow</c>, proposed id, no listing): sage
        /// clapboard, a red hip roof, the picture window. 11.5 m by 7.5 m, one storey; the door in the middle of
        /// the south face. Site: across Shore Lane's north-west run from the centre gable, on its inland side.
        /// </summary>
        public static readonly Shell Bungalow = new Shell
        {
            Name = "NmcHouseHipBungalow", Step = "26-sale-house-bungalow",
            Why = "the for-sale hip-roof bungalow by Shore Lane (structure.nmc_sale_house_bungalow, proposed)",
            BuildingKey = "sale_house_bungalow",
            Centre = new Vector2(-204f, -124f),
            WidthMetres = 11.5f, LengthMetres = 7.5f, EavesMetres = 3.05f,
            DoorOnPlusY = false, DoorAcrossMetres = -0.1f, YardMetres = FrontYardMetres,
            ShellTint = Wall, FloorTint = Floor,
            Zones = new[]
            {
                Room("Living", -5.75f, -0.8f, -3.75f, 0.6f, 0f), Room("Hall", -0.8f, 0.6f, -3.75f, 0.6f, 0f),
                Room("Bedroom", 0.6f, 3.4f, -3.75f, 0.6f, 0f), Room("SmallBedroom", 3.4f, 5.75f, -3.75f, 0.6f, 0f),
                Room("Kitchen", -5.75f, -0.8f, 0.6f, 3.75f, 0f), Room("Bath", -0.8f, 1.8f, 0.6f, 3.75f, 0f),
                Room("Utility", 1.8f, 5.75f, 0.6f, 3.75f, 0f),
            },
            Blocks = Concat(
                Partition("WallLivingHall", -0.85f, -0.75f, -3.75f, 0.6f, false, 0f, -2.6f, -1.0f),
                Partition("WallHallBedroom", 0.55f, 0.65f, -3.75f, 0.6f, false, 0f, -1.0f, -0.15f),
                Partition("WallBedrooms", 3.35f, 3.45f, -3.75f, 0.6f, false, 0f, -0.6f, 0.25f),
                Partition("WallFrontBack", -5.75f, 5.75f, 0.55f, 0.65f, true, 0f, -2.0f, -1.0f, -0.55f, 0.35f, 2.4f, 3.2f),
                Partition("WallKitchenBath", -0.85f, -0.75f, 0.65f, 3.75f, false, 0f),
                Partition("WallBathUtility", 1.75f, 1.85f, 0.65f, 3.75f, false, 0f),
                new[]
                {
                    Solid("KitchenCounter", -5.6f, -2.0f, 3.0f, 3.6f, CounterMetres, 0f),
                    Solid("KitchenCounterEnd", -5.6f, -5.0f, 1.4f, 3.0f, CounterMetres, 0f),
                    Solid("Tub", -0.65f, 1.65f, 3.0f, 3.6f, TubMetres, 0f),
                }),
        };

        /// <summary>The three, in step order.</summary>
        public static readonly Shell[] All = { Saltbox, CentreGable, Bungalow };
    }
}
#endif
