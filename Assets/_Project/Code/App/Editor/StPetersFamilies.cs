#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The St Peters households, batch 1</b> (director, 2026-12-19: "Yes, as proposed"; the family table is
    /// <c>seat/v86/families/PROPOSAL.md</c> outside the repo). Three empty village homes get their people, the white
    /// farmhouse gets the Poiriers beside Eileen, and the store gets Marguerite's husband:
    /// <list type="bullet">
    /// <item>the cream saltbox: Angus and Theresa Gillis;</item>
    /// <item>the white gable: Paul and Monique Landry (their children come in batch 2);</item>
    /// <item>the harbour gable: Dougie MacNeil and Rene Chiasson, who work the wharf stage;</item>
    /// <item>the white farmhouse: Raymond and Gisele Poirier, Junior's parents, with Eileen boarding;</item>
    /// <item>over the store: Fernand Comeau, with Marguerite.</item>
    /// </list>
    /// This file holds the places they need, as <see cref="StPetersRoutines"/> holds everyone else's: four lane junctions
    /// (appended after every older node, so every older index stands) and the stations hung off them. The ids are
    /// content: append-only, snake_case. The scene gets them through the named layer-refresh step
    /// <see cref="StPetersLayerRefresh.PlanFamilies"/>, never by a rebuild.
    /// </summary>
    public static class StPetersFamilies
    {
        // ---- lane junctions --------------------------------------------------------------------------------------

        /// <summary>A stride in front of the cream saltbox's door, off the post office lane.</summary>
        public const string LaneCreamSaltbox = "yard_cream_saltbox";
        /// <summary>A stride in front of the harbour gable's door, off the store lane by the gap between the school and the store.</summary>
        public const string LaneHarbourGable = "yard_harbour_gable";
        /// <summary>A stride in front of the white gable's door, at the east end of the row, off the cream saltbox's yard.</summary>
        public const string LaneWhiteGable = "yard_white_gable";
        /// <summary>The path between the west garden's bed rows, off the green.</summary>
        public const string LaneWestGarden = "yard_west_garden";

        /// <summary>The four junctions, in the order they are appended to the lane table.</summary>
        public static readonly string[] LaneNodeNames = { LaneCreamSaltbox, LaneHarbourGable, LaneWhiteGable, LaneWestGarden };

        // ---- stations --------------------------------------------------------------------------------------------

        const string P = "station.st_peters.";
        public const string StationHomeCreamA = P + "home_cream_a";
        public const string StationHomeCreamB = P + "home_cream_b";
        public const string StationHomeHarbourA = P + "home_harbour_a";
        public const string StationHomeHarbourB = P + "home_harbour_b";
        public const string StationHomeWhiteGableA = P + "home_white_gable_a";
        public const string StationHomeWhiteGableB = P + "home_white_gable_b";
        public const string StationHomeFarmhouseB = P + "home_farmhouse_b";
        public const string StationHomeFarmhouseC = P + "home_farmhouse_c";
        public const string StationHomeStoreB = P + "home_store_b";
        public const string StationCreamDooryardA = P + "cream_dooryard_a";
        public const string StationCreamDooryardB = P + "cream_dooryard_b";
        public const string StationHarbourDooryardA = P + "harbour_dooryard_a";
        public const string StationHarbourDooryardB = P + "harbour_dooryard_b";
        public const string StationWhiteGableDooryardA = P + "white_gable_dooryard_a";
        public const string StationWhiteGableDooryardB = P + "white_gable_dooryard_b";
        public const string StationFarmhouseDooryardB = P + "farmhouse_dooryard_b";
        public const string StationFarmhouseDooryardC = P + "farmhouse_dooryard_c";
        public const string StationGardenRowsA = P + "garden_rows_a";
        public const string StationGardenRowsB = P + "garden_rows_b";
        public const string StationWharfStageA = P + "wharf_stage_a";
        public const string StationWharfStageB = P + "wharf_stage_b";
        public const string StationWharfStageC = P + "wharf_stage_c";
        /// <summary>A fifth place on the green, a stride beyond green_a on the far side from the hearth's line.</summary>
        public const string StationGreenE = P + "green_e";

        /// <summary>Every station this file declares, in the order the scene step appends them.</summary>
        public static readonly string[] AllStationIds =
        {
            StationHomeCreamA, StationHomeCreamB, StationHomeHarbourA, StationHomeHarbourB,
            StationHomeWhiteGableA, StationHomeWhiteGableB, StationHomeFarmhouseB, StationHomeFarmhouseC, StationHomeStoreB,
            StationCreamDooryardA, StationCreamDooryardB, StationHarbourDooryardA, StationHarbourDooryardB,
            StationWhiteGableDooryardA, StationWhiteGableDooryardB, StationFarmhouseDooryardB, StationFarmhouseDooryardC,
            StationGardenRowsA, StationGardenRowsB, StationWharfStageA, StationWharfStageB, StationWharfStageC,
            StationGreenE,
        };

        // ---- the tunables (the geometry's own numbers, named) -----------------------------------------------------

        /// <summary>Two people on one dooryard stand this far either side of the door's line: close enough to talk.</summary>
        public const float DooryardPairHalfMetres = 0.5f;
        /// <summary>How far a gardener stands off the centre of the bed row she works, on the path side.</summary>
        public const float GardenStandOffMetres = 1.6f;
        /// <summary>How many half-metre steps past Gisele Raymond stands in the farmhouse dooryard. The gate side of
        /// the step is about 0.34 m off the yard's front pickets, so he read as standing in the fence; 1.5 m past
        /// her he is about 1 m clear of it and clear of the shrubs either side.</summary>
        public const int FarmFenceClearanceSteps = 3;
        /// <summary>Where along the wharf deck, from the slip head (0) to Basil's spot (1), the three stage hands work.</summary>
        public static readonly float[] WharfStageAlong = { 0.3f, 0.5f, 0.7f };
        /// <summary>The green slot index (as <see cref="StPetersRoutines.GreenSlot"/> counts) of the fifth place.</summary>
        public const int GreenESlot = -2;

        /// <summary>The west garden's common and the two bed rows the households work (Data/Regions/StPetersVillage).</summary>
        public const string WestGardenPath = "Assets/_Project/Data/Regions/StPetersVillage/commons.st_peters.west_garden.asset";
        public const string GardenBedA = "prop.stp_vl_common_garden_beds_04";
        public const string GardenBedB = "prop.stp_vl_common_garden_beds_03";

        /// <summary>The garden lane's one bend, child to parent: north of the tavern's roof and clear of the hearth, so
        /// the walk to the beds does not cut across the barroom.</summary>
        public static readonly Vector2 WestGardenBend = new Vector2(-2f, 17f);

        /// <summary>The harbour gable's lane comes down the gap between the school and the store (school east wall
        /// x -7.46, store west wall x -4.14, both measured from the village station frames) to the store lane.</summary>
        public static readonly Vector2 HarbourGableBend = new Vector2(-5.8f, 29.5f);

        // ---- the houses -------------------------------------------------------------------------------------------

        /// <summary>A village home's ground floor as it stands (its baked room at its site and facing).</summary>
        public static InteriorFootprint HouseFootprint(string key)
        {
            StPetersVillage.Site site = StPetersVillage.Sites.Single(s => s.Key == key);
            VillageBuildingCatalog.Placement shell = VillageBuildingCatalog.Find(key);
            if (!shell.IsValid) throw new InvalidOperationException($"no {key} in the village building contract.");
            InteriorCatalog.Placement room = InteriorCatalog.FindRoom(key);
            if (!room.IsValid) throw new InvalidOperationException($"the interior kit has no room '{key}'.");
            return LightStationInteriors.FootprintFor(room, StPetersVillage.FacingFor(shell, site), site.Position);
        }

        /// <summary>A stride out from a house's door, the way the tavern's and Basil's door yards are.</summary>
        public static Vector2 HouseDooryard(string key)
        {
            InteriorFootprint fp = HouseFootprint(key);
            Vector2 site = StPetersVillage.Sites.Single(s => s.Key == key).Position;
            return fp.DoorWorld + (fp.DoorWorld - site).normalized * StPetersTavern.DooryardStrideMetres;
        }

        /// <summary>One of a dooryard's two standing places: <paramref name="side"/> -1 or +1 across the door's line.</summary>
        public static Vector2 DooryardPlace(Vector2 dooryard, Vector2 houseSite, int side)
        {
            Vector2 outward = (dooryard - houseSite).normalized;
            Vector2 across = new Vector2(-outward.y, outward.x);
            return dooryard + across * (side * DooryardPairHalfMetres);
        }

        /// <summary>A bed row's centre in the west garden.</summary>
        public static Vector2 GardenBed(string pieceId)
        {
            var commons = AssetDatabase.LoadAssetAtPath<CommonsDef>(WestGardenPath);
            if (commons == null) throw new InvalidOperationException("no west garden commons at " + WestGardenPath);
            VillagePlacement bed = commons.Furniture.SingleOrDefault(f => f.PieceId == pieceId);
            if (bed == null) throw new InvalidOperationException($"the west garden has no {pieceId}.");
            return bed.Position;
        }

        /// <summary>The two gardeners' places: bed A from its south side, bed B from its north side, both on the path between the rows.</summary>
        public static Vector2 GardenRowsA => GardenBed(GardenBedA) + Vector2.down * GardenStandOffMetres;
        public static Vector2 GardenRowsB => GardenBed(GardenBedB) + Vector2.up * GardenStandOffMetres;

        /// <summary>The garden junction: midway between the two gardeners' places.</summary>
        public static Vector2 WestGardenYard => (GardenRowsA + GardenRowsB) * 0.5f;

        /// <summary>A stage hand's place on the planks.</summary>
        public static Vector2 WharfStage(int i) =>
            Vector2.Lerp(StPetersLandingLayout.Entry, StPetersRoutines.BasilSpot, WharfStageAlong[i]);

        // ---- the lane table's four nodes ------------------------------------------------------------------------

        /// <summary>One appended junction: its name, position, parent's name and bends (child to parent).</summary>
        public readonly struct Node
        {
            public readonly string Name, Parent;
            public readonly Vector2 Position;
            public readonly Vector2[] Bends;
            public Node(string name, Vector2 position, string parent, params Vector2[] bends)
            {
                Name = name; Position = position; Parent = parent; Bends = bends ?? Array.Empty<Vector2>();
            }
        }

        /// <summary>The four junctions, in append order.</summary>
        public static IReadOnlyList<Node> Nodes() => new[]
        {
            new Node(LaneCreamSaltbox, HouseDooryard("creamSaltbox"), StPetersRoutines.LanePostOffice),
            new Node(LaneHarbourGable, HouseDooryard("harbourGable"), StPetersRoutines.LaneStore, HarbourGableBend),
            new Node(LaneWhiteGable, HouseDooryard("whiteGable"), LaneCreamSaltbox),
            new Node(LaneWestGarden, WestGardenYard, StPetersRoutines.LaneGreen, WestGardenBend),
        };

        // ---- the station rows ------------------------------------------------------------------------------------

        /// <summary>An indoor station: which building's room, how far across from its door, its lane and its reason.</summary>
        public readonly struct IndoorRow
        {
            public readonly string Id, Building, Lane, Why;
            public readonly float Lateral;
            public IndoorRow(string id, string building, float lateral, string lane, string why)
            {
                Id = id; Building = building; Lateral = lateral; Lane = lane; Why = why;
            }
        }

        /// <summary>An outdoor station.</summary>
        public readonly struct OutdoorRow
        {
            public readonly string Id, Lane, Why;
            public readonly Vector2 Position;
            public readonly float Heading;
            public OutdoorRow(string id, Vector2 position, float heading, string lane, string why)
            {
                Id = id; Position = position; Heading = heading; Lane = lane; Why = why;
            }
        }

        static float Stride => StPetersRoutines.HousemateStrideMetres;

        /// <summary>The homes inside: two places a house, a stride either side of the door's line, as the sage
        /// cottage's housemates have; the farmhouse's two more either side of Eileen's, and Fernand's beside
        /// Marguerite's on the store's floor.</summary>
        public static IReadOnlyList<IndoorRow> IndoorRows() => new[]
        {
            new IndoorRow(StationHomeCreamA, "creamSaltbox", -Stride, LaneCreamSaltbox, "the cream saltbox's kitchen, one side - Angus's"),
            new IndoorRow(StationHomeCreamB, "creamSaltbox", Stride, LaneCreamSaltbox, "the cream saltbox's kitchen, the other side - Theresa's"),
            new IndoorRow(StationHomeHarbourA, "harbourGable", -Stride, LaneHarbourGable, "the harbour gable, one side - Dougie's"),
            new IndoorRow(StationHomeHarbourB, "harbourGable", Stride, LaneHarbourGable, "the harbour gable, the other side - Rene's"),
            new IndoorRow(StationHomeWhiteGableA, "whiteGable", -Stride, LaneWhiteGable, "the white gable, one side - Paul's"),
            new IndoorRow(StationHomeWhiteGableB, "whiteGable", Stride, LaneWhiteGable, "the white gable, the other side - Monique's"),
            new IndoorRow(StationHomeFarmhouseB, "whiteFarmhouse", -Stride, StPetersRoutines.LaneFarmhouse,
                          "the farmhouse hall beside the boarder's place - Raymond's"),
            new IndoorRow(StationHomeFarmhouseC, "whiteFarmhouse", Stride, StPetersRoutines.LaneFarmhouse,
                          "the farmhouse hall, the boarder's other side - Gisele's"),
            new IndoorRow(StationHomeStoreB, "generalStore", Stride, StPetersRoutines.LaneStore,
                          "the store's floor beside the storekeeper's place - her husband's, and his back room by day"),
        };

        /// <summary>The places outdoors.</summary>
        public static IReadOnlyList<OutdoorRow> OutdoorRows()
        {
            Vector2 green = StPetersBuilder.VillageGreen;
            var rows = new List<OutdoorRow>();
            void Yard(string a, string b, string key, string lane, string what)
            {
                Vector2 site = StPetersVillage.Sites.Single(s => s.Key == key).Position;
                Vector2 yard = HouseDooryard(key);
                Vector2 pa = DooryardPlace(yard, site, -1), pb = DooryardPlace(yard, site, 1);
                rows.Add(new OutdoorRow(a, pa, StPetersRoutines.HeadingTo(site, pa), lane, what + "'s dooryard, one side of the step"));
                rows.Add(new OutdoorRow(b, pb, StPetersRoutines.HeadingTo(site, pb), lane, what + "'s dooryard, the other side of the step"));
            }
            Yard(StationCreamDooryardA, StationCreamDooryardB, "creamSaltbox", LaneCreamSaltbox, "the cream saltbox");
            Yard(StationHarbourDooryardA, StationHarbourDooryardB, "harbourGable", LaneHarbourGable, "the harbour gable");
            Yard(StationWhiteGableDooryardA, StationWhiteGableDooryardB, "whiteGable", LaneWhiteGable, "the white gable");

            // The farmhouse's own dooryard is Eileen's (StationFarmhouseDooryard); the Poiriers stand either side of it.
            Vector2 farm = StPetersBuilder.WhiteFarmhousePos;
            Vector2 farmYard = StPetersInhabitants.Dooryard(StPetersBuilder.WhiteFarmhousePos);
            // The gate side of the step runs into the pickets and a shrub, so Raymond stands past Gisele instead,
            // further along the dooryard from the gate, where the front fence has fallen back.
            Vector2 fb = DooryardPlace(farmYard, farm, 2),
                    fc = DooryardPlace(farmYard, farm, 2 + FarmFenceClearanceSteps);
            rows.Add(new OutdoorRow(StationFarmhouseDooryardB, fb, StPetersRoutines.HeadingTo(fb, green), StPetersRoutines.LaneFarmhouse,
                                    "the farmhouse dooryard, beside the boarder's step"));
            rows.Add(new OutdoorRow(StationFarmhouseDooryardC, fc, StPetersRoutines.HeadingTo(fc, green), StPetersRoutines.LaneFarmhouse,
                                    "the farmhouse dooryard, past the boarder's step and clear of the pickets - where the hens are seen to"));

            rows.Add(new OutdoorRow(StationGardenRowsA, GardenRowsA, 0f, LaneWestGarden,
                                    "in the west garden at the family's rows, facing the bed"));
            rows.Add(new OutdoorRow(StationGardenRowsB, GardenRowsB, 180f, LaneWestGarden,
                                    "in the west garden at the next rows over, facing the bed"));

            string[] stage = { StationWharfStageA, StationWharfStageB, StationWharfStageC };
            for (int i = 0; i < stage.Length; i++)
                rows.Add(new OutdoorRow(stage[i], WharfStage(i), 180f, StPetersRoutines.LaneSlipHead,
                                        $"on the wharf planks between the slip head and the pier head, place {i + 1} of 3 - the stage where the fish is split"));

            Vector2 e = StPetersRoutines.GreenSlot(GreenESlot);
            rows.Add(new OutdoorRow(StationGreenE, e, StPetersRoutines.HeadingTo(e, green), StPetersRoutines.LaneGreen,
                                    "standing on the green, a fifth place beyond the first - room for one more in the evening"));
            return rows;
        }

        // ---- who is placed --------------------------------------------------------------------------------------

        /// <summary>The villagers this batch stands in the scene (their NpcDef asset names, which are their
        /// GameObjects' names), each with the dooryard place they are first stood on.</summary>
        public static IReadOnlyList<(string npcAsset, string firstStation)> Placed => new[]
        {
            ("AngusGillis", StationCreamDooryardA), ("TheresaGillis", StationCreamDooryardB),
            ("PaulLandry", StationWhiteGableDooryardA), ("MoniqueLandry", StationWhiteGableDooryardB),
            ("DougieMacNeil", StationHarbourDooryardA), ("ReneChiasson", StationHarbourDooryardB),
            ("RaymondPoirier", StationFarmhouseDooryardC), ("GiselePoirier", StationFarmhouseDooryardB),
            ("FernandComeau", StPetersRoutines.StationStoreCustomerC),
        };
    }
}
#endif
