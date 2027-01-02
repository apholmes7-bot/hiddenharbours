#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;                 // YSortSprite
using HiddenHarbours.Core;                // ITidalTerrain
using HiddenHarbours.World;               // RoutineDef, RoutineStations, RoutineLanes, VillagerRoutine

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>THE VILLAGE COMES ALIVE</b> — the island's named places, the lanes between them, and the wiring
    /// that puts every placed islander on their own day. <see cref="StPetersInhabitants"/> decided WHO
    /// stands where; this decides where they GO, and it is the placement pass for
    /// <c>design/npcs-and-routines.md</c> §2's routine system (P3, A Living Working Coast).
    ///
    /// <para><b>⭐ EVERY COORDINATE HERE IS DERIVED.</b> A dooryard comes out of its building's own site
    /// through <see cref="StPetersInhabitants.Dooryard"/>; the store's keeper and customer places come out of
    /// the store's drawn door frame (<see cref="StPetersVillageStations"/>); a room point comes out of the baked
    /// <c>InteriorFootprint</c>; and two of the three lanes are literally the dirt paths the terrain
    /// painter already paints (<see cref="StPetersStarterSplat.VillageToSlipPath"/> /
    /// <see cref="StPetersStarterSplat.VillageToBarHeadPath"/>) — so a villager walking east is walking on
    /// ground the world already draws as walked. Move a building and its keeper's door, dooryard, lane node
    /// and route all move with it. #345 is the standing lesson: a copied coordinate is a coordinate that
    /// will stop agreeing.</para>
    ///
    /// <para><b>⚠️ NOTHING HERE IS AUTHORED IN THE SCENE.</b> The station table and the lane network are
    /// rebuilt from scratch every run, the same rule the freezer, the wet bucket, the five islanders and
    /// the store counter already live under — a station dragged in by hand would be silently undone by the
    /// next build, and a villager sent to it would go quietly still.</para>
    ///
    /// <para><b>What it VALIDATES, loudly, against the authored world rather than against these
    /// constants.</b> A person standing in the sea and a lane running through the surf are both authoring
    /// bugs whose only symptom is a villager wading, so every station and every metre of every lane is
    /// checked against the terrain (<see cref="StPetersBuilder.TideMean"/> +
    /// <see cref="StPetersBuilder.TideAmplitude"/>, spring high water) or against the wharf deck's own
    /// footprint — the <see cref="StPetersInhabitants.Footing"/> distinction, lifted from a point to a
    /// path. Every leg's walking time is checked against the block it has to fit inside, because a
    /// villager who is still walking when her next block starts never arrives anywhere.</para>
    /// </summary>
    public static class StPetersRoutines
    {
        /// <summary>The root the station table and the lane network hang under.</summary>
        public const string RootName = "IslandRoutines";

        const string DataRoutines = "Assets/_Project/Data/Routines";

        // =====================================================================================
        //  TUNABLES (rule 6 — every number named, with the reason it is that number)
        // =====================================================================================

        /// <summary>
        /// How far past the doorway wall a villager stands when they are "inside", in metres.
        ///
        /// <para>Past the 0.3 m wall by a comfortable margin, and inside the doorway LANE the furnishing
        /// pass deliberately keeps clear (<c>StPetersInteriors.FurnishingsFor</c>: "the doorway lane —
        /// <c>x</c> within ±0.7 of centre, near the front wall — is left clear on purpose"). So a villager
        /// standing here is standing on floor, not in the bed.</para>
        /// </summary>
        public const float InsideStandInsetMetres = 1.2f;

        /// <summary>How far apart two housemates stand inside one room, in metres — half either side of the
        /// doorway lane's centre, so both are inside the ±0.7 m clear lane and neither is inside the
        /// other.</summary>
        public const float HousemateStrideMetres = 0.6f;

        /// <summary>How far apart the counter's customer slots stand, ALONG the counter, in metres. Wide
        /// enough that three people at once read as three people and not as one flickering sprite.</summary>
        public const float CustomerSlotStrideMetres = 0.9f;

        /// <summary>
        /// How far apart the green's standing slots are, in metres.
        ///
        /// <para><b>⚠️ THE GREEN NEEDS SLOTS FOR THE SAME REASON THE COUNTER DOES, and the first build
        /// proved it.</b> Four of the six villagers end their day on the green; sent to one point they
        /// stood inside each other — the builder's own muster read "Marguerite LeBlanc at (3,7) · Rose
        /// MacIsaac at (3,7)". Wider than the counter's stride because these people are stood about
        /// talking rather than queuing at a plank: about the distance two neighbours leave between them.</para>
        /// </summary>
        public const float GreenSlotStrideMetres = 1.4f;

        /// <summary>How far off a station another villager's variant of it sits, in metres — Eileen's
        /// sunset spot beside Junior's working one. Toward the village, so the offset can only ever move a
        /// station onto HIGHER ground than the one it was derived from.</summary>
        public const float BesideStationMetres = 3f;

        /// <summary>Raymond's digging spot from Junior's, metres (2026-12-20, the director: Raymond digs beside his
        /// son): two strides east of him, on the inland side of the same sand (west of Junior the sand is under spring
        /// high water), so Raymond digs looking out over his son's shoulder toward the bar, clear of Junior's bucket
        /// (south of Junior), of the barrel (south) and of the lookout (east).</summary>
        public static readonly Vector2 FlatsDigBesideOffset = new Vector2(1.8f, -0.5f);

        /// <summary>The way Raymond faces at his digging spot: west-north-west, toward Junior and the bar.</summary>
        public const float FlatsDigBesideHeadingDegrees = 285f;

        /// <summary>How far back along the bar-head road toward the green, in metres, the bar head stands from where the
        /// road passes nearest Junior's digging spot. The bar head is the flats lane's end and the landing the creek
        /// boat and the quad use, so it stays on the road's own line; only Junior (and whoever takes the lookout)
        /// steps down off it onto the sand. About where the road's dirt meets the beach.</summary>
        public const float BarHeadShortOfDigMetres = 1.5f;

        /// <summary>Sample step (m) along a lane when checking it against the terrain. Finer than the
        /// narrowest thing a lane could stray into — the wharf deck is 6 m wide — so a two-metre puddle
        /// cannot hide between samples.</summary>
        public const float LaneSampleStepMetres = 1.5f;

        // ⭐ CottageGardenOffset MOVED to StPetersGinnyPlot.GardenOffset on 2026-08-16, along with the
        // cottage it was an offset FROM. It lived here while the garden was a village fixture; now that
        // Ginny has her own plot, every number about that plot belongs to the plot and this file derives
        // its stations from them. The value changed too — west was her quiet flank in the village and is
        // the FRONT of the house out in the woods, so the garden went round to the south side.

        // =====================================================================================
        //  GEOMETRY (pure — no assets, no scene, so a test can assert the whole layout without either)
        // =====================================================================================

        /// <summary>
        /// The compass heading (degrees, 0 = North, CW) from one world point toward another.
        ///
        /// <para><b>A GROUND bearing</b> (<see cref="IsoGround.BearingDegrees(Vector2, Vector2)"/>) — the
        /// same un-squash <c>BuildingFacing</c> applies, and for the same reason: world XY is the SQUASHED
        /// ground plane.</para>
        ///
        /// <para><b>⚠️ This used to be a plain world-XY <c>atan2</c>, on a premise that has since been
        /// measured false.</b> The argument was that a character is different from a building because
        /// <see cref="IsoCharacterSprite"/> reads its heading off world-XY motion, so a stand heading taken
        /// in the ground plane would disagree with the walk heading and the villager would turn on arrival.
        /// The goal was right and is unchanged — one plane, one answer — but the plane was the wrong one:
        /// ADR 0034 measured the baked character rows and they are evenly-spaced GROUND bearings, so the
        /// presenter now un-squashes its own step too. Both sides moved together; a stated stance and a
        /// walked approach still agree, and both are now agreeing with the artwork rather than with each
        /// other alone.</para>
        /// </summary>
        public static float HeadingTo(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            // Facing the camera is the friendly default for a villager with nowhere to look; IsoGround
            // answers 0 (North) for a degenerate delta, so the fallback stays explicit here.
            return d.sqrMagnitude < 1e-8f ? 180f : IsoGround.BearingDegrees(d);
        }

        /// <summary>A point <paramref name="metres"/> from <paramref name="from"/> toward
        /// <paramref name="toward"/>. The one primitive every derived station here is built out of.</summary>
        public static Vector2 Toward(Vector2 from, Vector2 toward, float metres)
        {
            Vector2 d = toward - from;
            return d.sqrMagnitude < 1e-8f ? from : from + d.normalized * metres;
        }

        /// <summary>
        /// The three checked customer stands, ordered across the counter.
        /// </summary>
        public static Vector2 CustomerSlot(int slot)
        {
            if (slot < -1 || slot > 1) throw new System.ArgumentOutOfRangeException(nameof(slot));
            return StPetersVillageStations.Current[CustomerSlotIds[slot + 1]].Position;
        }

        /// <summary>
        /// Where somebody stands ON the green — offset <paramref name="slot"/> places ACROSS it, so the four
        /// villagers whose evening ends here read as a group of neighbours rather than one flickering
        /// sprite. Slot 0 is the green itself.
        ///
        /// <para>The row runs perpendicular to the hearth→green line, so it is a row facing the way the
        /// village faces and it swings with the village rather than being four more coordinates.</para>
        /// </summary>
        public static Vector2 GreenSlot(int slot)
        {
            Vector2 green = StPetersBuilder.VillageGreen;
            Vector2 fromHearth = green - new Vector2(StPetersBuilder.VillageHearthPos.x,
                                                     StPetersBuilder.VillageHearthPos.y);
            if (fromHearth.sqrMagnitude < 1e-8f) return green;
            fromHearth.Normalize();
            Vector2 across = new Vector2(-fromHearth.y, fromHearth.x);
            return green + across * (slot * GreenSlotStrideMetres);
        }

        /// <summary>
        /// A spot inside a baked room: <see cref="InsideStandInsetMetres"/> past the doorway wall, offset
        /// <paramref name="lateralMetres"/> along that wall from the DRAWN door.
        ///
        /// <para>Measured off the room's own <c>InteriorFootprint</c> — the door's wall
        /// (<c>DoorSign</c>) and its off-centre position (<c>DoorAcrossMetres</c>) — never off the house
        /// family's defaults. The shop kit's room is its shopfront seen from inside, so its street door is
        /// on the OPPOSITE wall and, on the post office, 1.68 m off its centre; a point derived from the
        /// wrong wall would put the postmistress outside her own back wall, and it would look like nothing
        /// at all.</para>
        ///
        /// <para>Clamped inside the walls, so a mis-measured anchor narrows the room rather than putting
        /// somebody in the clapboard.</para>
        /// </summary>
        public static Vector2 InsideStandPoint(in InteriorFootprint room, float lateralMetres)
        {
            float halfLength = room.LengthMetres * 0.5f;
            float halfWidth = room.WidthMetres * 0.5f;
            float inset = Mathf.Min(InsideStandInsetMetres, Mathf.Max(0f, halfLength - 0.1f));

            float across = Mathf.Clamp(room.DoorAcrossMetres + lateralMetres,
                                       -halfWidth + inset, halfWidth - inset);
            float depth = room.DoorSign * (halfLength - inset);
            return room.ModelToWorld(new Vector2(across, depth));
        }

        // =====================================================================================
        //  PLACEMENT
        // =====================================================================================

        /// <summary>
        /// Stand the routine layer up: the station table, the lane network, and one
        /// <see cref="VillagerRoutine"/> per islander who has a routine authored. Returns how many
        /// villagers were set living.
        ///
        /// <para>Null-tolerant throughout, the same way every layer on this island is: a routine asset that
        /// has not imported, an interior that has not been baked, an islander who was skipped — each is
        /// REPORTED and skipped, and the islander keeps the anchored spot they have had since #354. An
        /// island whose routine content is half-authored looks exactly like the island did before routines
        /// existed, which is the only acceptable failure mode for a layer that moves people around.</para>
        /// </summary>
        public static int Place(ITidalTerrain terrain)
        {
            var root = new GameObject(RootName);

            // ---- 1. THE INTERIORS, by the key of the building they are inside. Both placement passes
            //         have already run by the time this does, so the rooms that exist are standing.
            // FindObjectsInactive.Include, and NOT the FindObjectsSortMode overload — that one is obsolete
            // in 6000.5 (two older files in the repo still use it and warn), and a sort order is meaningless
            // here anyway: this indexes by name.
            var interiors = new Dictionary<string, BuildingInterior>(System.StringComparer.Ordinal);
            foreach (BuildingInterior bi in
                     Object.FindObjectsByType<BuildingInterior>(FindObjectsInactive.Include))
                interiors[bi.gameObject.name] = bi;

            // ---- 2. THE LANES.
            var lanes = BuildLanes(root.transform, out Dictionary<string, int> laneNodes);

            // ---- 3. THE STATIONS.
            var stations = BuildStations(root.transform, interiors, laneNodes);

            // ---- 4. VALIDATE against the authored world (never against the constants above).
            ValidateStations(stations, terrain);
            ValidateLanes(lanes, terrain);

            // ---- 5. THE PEOPLE.
            int living = WireVillagers(stations, lanes);

            Debug.Log(
                $"[StPetersRoutines] {stations.Count} station(s), {lanes.NodeCount} lane junction(s), " +
                $"{living} villager(s) living a full day. Where anyone IS at a given hour is a pure " +
                "function of (worldSeed, gameTime) — recomputed, never saved (rule 5).");

            return living;
        }

        // ---- the lane network ----------------------------------------------------------------------

        /// <summary>
        /// The island's lanes, as a tree rooted at the green — see <see cref="RoutineLaneTree"/> for why a
        /// tree. Three branches leave the green: the east–west LANE the buildings stand on, the painted
        /// dirt path EAST to the slip, and the painted dirt path WEST to the flats. Every dooryard hangs
        /// off one of them.
        ///
        /// <para><b>The two painted paths are not re-derived, they are READ.</b> The polylines come
        /// straight out of <see cref="StPetersStarterSplat"/>, which is what the terrain painter dabs the
        /// dirt along, so the lane a villager walks and the dirt the ground draws are the same points and
        /// cannot come apart. Their interior bend points become the edge's via list, REVERSED into the
        /// child→parent order <see cref="RoutineLaneTree"/> stores them in.</para>
        /// </summary>
        /// <summary>
        /// The lane table as plain arrays — no scene, no GameObject, so a test can assert the island's whole
        /// lane network (is it a tree? do the stations hang off nodes that exist? does the painted dirt come
        /// through in the right order?) without building a region.
        /// </summary>
        public readonly struct LaneTable
        {
            public readonly string[] Names;
            public readonly Vector2[] Positions;
            public readonly int[] Parents;
            public readonly int[] ViaStart;
            public readonly int[] ViaCount;
            public readonly Vector2[] Via;

            public LaneTable(string[] names, Vector2[] positions, int[] parents,
                             int[] viaStart, int[] viaCount, Vector2[] via)
            {
                Names = names; Positions = positions; Parents = parents;
                ViaStart = viaStart; ViaCount = viaCount; Via = via;
            }

            public int Count => Names.Length;

            public int IndexOf(string name) => System.Array.IndexOf(Names, name);
        }

        static RoutineLanes BuildLanes(Transform parent, out Dictionary<string, int> nodeIndex)
        {
            LaneTable table = BuildLaneTable();
            nodeIndex = new Dictionary<string, int>(System.StringComparer.Ordinal);
            for (int i = 0; i < table.Count; i++) nodeIndex[table.Names[i]] = i;

            var go = new GameObject(RoutineLanes.ObjectName);
            go.transform.SetParent(parent, worldPositionStays: false);
            var lanes = go.AddComponent<RoutineLanes>();
            lanes.Configure(table.Positions, table.Parents, table.Names,
                            table.ViaStart, table.ViaCount, table.Via);
            lanes.ConfigureFootpath(LaneGinnyPlot, LaneBigPot, StPetersBigPot.FootpathBends);

            string fault = lanes.Validate();
            if (!string.IsNullOrEmpty(fault))
                Debug.LogError(
                    $"[StPetersRoutines] the lane network is unwalkable — {fault}. Every villager will " +
                    "stand still. This is a bug in this file, not in the content.");

            return lanes;
        }

        /// <inheritdoc cref="LaneTable"/>
        public static LaneTable BuildLaneTable()
        {
            var names = new List<string>();
            var positions = new List<Vector2>();
            var parents = new List<int>();
            var viaStart = new List<int>();
            var viaCount = new List<int>();
            var via = new List<Vector2>();

            int Add(string name, Vector2 pos, int parentIndex, Vector2[] bendsChildToParent = null)
            {
                int i = names.Count;
                names.Add(name);
                positions.Add(pos);
                parents.Add(parentIndex);
                viaStart.Add(via.Count);
                int count = bendsChildToParent != null ? bendsChildToParent.Length : 0;
                viaCount.Add(count);
                for (int k = 0; k < count; k++) via.Add(bendsChildToParent[k]);
                return i;
            }

            Vector2 green = StPetersBuilder.VillageGreen;

            // The root: where the life is (the midpoint of the hearth and the start spawn), and the point
            // every door on this island is already turned toward.
            int nGreen = Add(LaneGreen, green, RoutineLaneTree.NoParent);

            // --- the lane, north of the cottage: the store at its centre where the path from the spawn
            //     meets it (#353's own words), the school a little apart to the west, the farmhouse
            //     closing the east end, and the post office set back up the slope opposite the store.
            int nStore = Add(LaneStore, StPetersInhabitants.Dooryard(StPetersBuilder.GeneralStorePos), nGreen);
            Add(LaneSchool, StPetersInhabitants.Dooryard(StPetersBuilder.SchoolPos), nStore);
            Add(LaneFarmhouse, StPetersInhabitants.Dooryard(StPetersBuilder.WhiteFarmhousePos), nStore);
            Add(LanePostOffice, StPetersInhabitants.Dooryard(StPetersShops.PostOfficePos), nStore);

            // --- the two houses that come round the green rather than standing on the lane, and Ginny's
            //     hearth in the middle of it all.
            Add(LaneSaltbox, StPetersInhabitants.Dooryard(StPetersBuilder.RedSaltboxPos), nGreen);
            Add(LaneSageCottage, StPetersInhabitants.Dooryard(StPetersBuilder.SageCottagePos), nGreen);
            Add(LaneCottage, StPetersBuilder.GinnyPos, nGreen);

            // --- EAST, up off the road: Ginny's plot in the woods. The one node that is a walk rather
            //     than a step — 85 m from the green, which at her 1 m/s and a 1800 s day is 1.13 GAME
            //     HOURS each way. That number is why her routine has three blocks and not four, and why
            //     she leaves for the village at 4.5 to be standing on her mark before the game starts at
            //     six. No via-bends: there is no painted path out there yet, and cutting one is the
            //     forest lane's work (its path corridors), not this file's.
            Add(LaneGinnyPlot, StPetersGinnyPlot.Dooryard, nGreen);

            // --- WEST, on the painted dirt: out to the head of the flats where the clam digging is. The
            //     node is the bar head where the road meets the sand (BarHeadOn), not the bar itself, because
            //     the bar FLOODS at every tide (crest 0.88 m against a 2.2 m spring high) and a lane must not
            //     end in the sea.
            // Its parent is the tavern's door yard (set below, once that node exists), not the green: the
            // painted dirt's last stretch to the green runs past the tavern's front, so a walker off the flats
            // for the tavern used to walk 9.75 m on past its door to the green and back again (promo clip 2).
            // Its bends are the DRAWN road's (the terrain plan's bar-head road, read from its asset, so the lane
            // follows the road wherever the plan moves it): off the road at its nearest point to the digger's
            // spot, along it, and up off it where it passes straight in front of the tavern's door (clip 3: the
            // lane used to keep only the painter's two interior bends and walked the grass north of the road).
            Vector2[] road = BarHeadRoadWalk(LoadBarHeadRoad());
            float doorAlong = TavernDoorAlong(road);
            // The node is the BAR HEAD on the road (2026-12-15), not Junior's digging spot: the creek visitors and the
            // quad cross from it, so their way must not walk down to the sand and back. His spot hangs off it as its
            // own station (StationFlatsDig), a short last walk of his own.
            Vector2 barHead = BarHeadOn(road);
            int nFlats = Add(LaneFlatsHead, barHead, nGreen, FlatsBends(road, barHead, doorAlong));

            // --- EAST, on the painted dirt: down the island to the slip, then out along the planks. The
            //     slip end lands ON the wharf deck (BerthTo is inside StPetersWharf.DeckFootprint), which
            //     is why the deck is a legal footing for a lane and not just for a person.
            int nSlip = Add(LaneSlipHead,
                            StPetersLandingLayout.Entry, nGreen,
                            InteriorBends(StPetersLandingLayout.WestEntryWalk()));
            Add(LaneWharfHead, BasilSpot, nSlip);

            // --- WEST, on the road past the green: the tavern's door yard (owner, 2026-12-03). Last, so the
            //     committed scene's table gained it as one appended node and every older index stands.
            //     The walk in from the green keeps to the drawn road, on its sea side past the front, clear of the
            //     post lantern, the kegs, the crate and the rain barrel the road runs past (StPetersTavern
            //     .FrontPass*), and comes up to the door from the road straight in front of it; the flats hang off
            //     it (above).
            int nTavern = Add(LaneTavern, StPetersTavern.Dooryard, nGreen, TavernBends(road, doorAlong));
            parents[nFlats] = nTavern;

            // --- Basil's house on the tavern street (stage 2, 2026-12-15), appended last so every older index
            //     stands: off the tavern's door yard, down to the road in front of his door and along it, the way
            //     the flats lane comes (his door is between the tavern and the flats).
            Vector2 basilYard = StPetersBasilHouse.Dooryard;
            Add(LaneBasilHouse, basilYard, nTavern, FlatsBends(road, basilYard, doorAlong));

            // --- The households, batch 1 (2026-12-19): the three village homes' door yards and the west garden,
            //     appended after Basil's so every older index stands (StPetersFamilies).
            foreach (StPetersFamilies.Node node in StPetersFamilies.Nodes())
                Add(node.Name, node.Position, names.IndexOf(node.Parent), node.Bends);

            // Keep the road and wharf geometry and existing station indices. VillagePlan supplies
            // the street junctions. Family dooryards remain short leaf nodes off their own walks.
            var tree = StPetersVillageYards.Read<VillagePlanDef>("village_plan.st_peters").Tree;
            foreach (var node in tree)
                if (!names.Contains(node.Node)) Add(node.Node, node.Position, RoutineLaneTree.NoParent);

            void Connect(string child, string parent, Vector2 at, params Vector2[] bends)
            {
                int i = names.IndexOf(child), j = names.IndexOf(parent);
                if (i < 0 || j < 0) throw new System.InvalidOperationException(child + " via " + parent);
                positions[i] = at;
                parents[i] = j;
                viaStart[i] = via.Count;
                viaCount[i] = bends.Length;
                via.AddRange(bends);
            }
            foreach (var node in tree)
                if (node.Node != LaneGreen && node.Node != LaneFlatsHead && node.Node != LaneSlipHead &&
                    node.Node != LaneWharfHead && node.Node != LaneGinnyPlot)
                    Connect(node.Node,node.Parent,node.Position,node.Via);
            Connect(LaneGinnyPlot,"green_row_east",StPetersGinnyPlot.Dooryard,new Vector2(62,27));
            Connect(StPetersFamilies.LaneCreamSaltbox,"lane_cream_saltbox",positions[names.IndexOf(StPetersFamilies.LaneCreamSaltbox)]);
            Connect(StPetersFamilies.LaneHarbourGable,"lane_harbour_gable",positions[names.IndexOf(StPetersFamilies.LaneHarbourGable)]);
            Connect(StPetersFamilies.LaneWhiteGable,"lane_white_gable",positions[names.IndexOf(StPetersFamilies.LaneWhiteGable)]);
            Connect(StPetersFamilies.LaneWestGarden,"garden_gate",new Vector2(-19,20),new Vector2(-17.5f,20));
            // --- The Big Pot (2026-12-31): its door yard, up a stride from the road the slip's walk already takes, so the
            //     slip hangs off it as the flats hang off the tavern: going by, nobody steps up to the door.
            int slip = names.IndexOf(LaneSlipHead);
            Vector2[] east = via.GetRange(viaStart[slip], viaCount[slip]).ToArray();
            int past = System.Array.FindIndex(east, b => b.x < StPetersBigPot.Dooryard.x);
            Vector2 foot = Vector2.Lerp(east[past - 1], east[past],
                Mathf.InverseLerp(east[past - 1].x, east[past].x, StPetersBigPot.Dooryard.x));
            Add(LaneBigPot, StPetersBigPot.Dooryard, RoutineLaneTree.NoParent);
            Connect(LaneBigPot, LaneGreen, StPetersBigPot.Dooryard, new[] { foot }.Concat(east.Skip(past)).ToArray());
            Connect(LaneSlipHead, LaneBigPot, positions[slip], east.Take(past).Concat(new[] { foot }).ToArray());
            var compact = new List<Vector2>();
            for (int i=0; i<names.Count; i++)
            {
                int first = viaStart[i];
                viaStart[i] = compact.Count;
                compact.AddRange(via.GetRange(first,viaCount[i]));
            }
            via = compact;
            return new LaneTable(names.ToArray(), positions.ToArray(), parents.ToArray(),
                                 viaStart.ToArray(), viaCount.ToArray(), via.ToArray());
        }

        // ---- the bar-head road, as the terrain plan draws it --------------------------------------

        /// <summary>The terrain plan's bar-head road: the drawn dirt the flats lane and the tavern's walk in keep to.</summary>
        public const string BarHeadRoadAsset = "Assets/_Project/Data/Terrain/StPetersPlan/Path_BarHeadRoad.asset";

        /// <summary>The bar-head road's Def. Refuses (throws) when it is missing: the flats lane follows it.</summary>
        public static PathDef LoadBarHeadRoad()
        {
            var road = AssetDatabase.LoadAssetAtPath<PathDef>(BarHeadRoadAsset);
            if (road == null)
                throw new System.InvalidOperationException(
                    $"[StPetersRoutines] no road at {BarHeadRoadAsset}: the flats lane and the tavern's walk in follow it.");
            return road;
        }

        /// <summary>The road's centre line, green end first, as <see cref="TerrainPlanDerivation.PathLineOf"/> lays it
        /// for the whole plan: the builder's line it names (<see cref="PathDef.LineSource"/>) run on into its join
        /// points (<see cref="TerrainPlanDerivation.JoinedLine"/>).</summary>
        public static Vector2[] BarHeadRoadCentre(PathDef road)
        {
            Vector2[] source = StPetersTerrainPlan.Line(road.LineSource);
            PlanPoint[] joined = TerrainPlanDerivation.JoinedLine(road, TerrainPlanMath.Num(source));
            return joined.Select(p => new Vector2((float)p.X, (float)p.Y)).ToArray();
        }

        /// <summary>The line walked along the road: its centre, with two neighbouring points nearer each other than
        /// the road is wide walked as one, at their middle. The joined line's 0.92 m sideways jog at x -40 (where the
        /// builder's line meets the plan's join points) is a step across the road's own width, not a turn in it; a
        /// walker who took it would sidestep in the middle of the road.</summary>
        public static Vector2[] BarHeadRoadWalk(PathDef road)
        {
            Vector2[] centre = BarHeadRoadCentre(road);
            var walk = new List<Vector2>();
            for (int i = 0; i < centre.Length; i++)
            {
                bool merge = i + 1 < centre.Length && i > 0 && i + 1 < centre.Length - 1 &&
                             Vector2.Distance(centre[i], centre[i + 1]) < road.Width;
                if (merge) { walk.Add((centre[i] + centre[i + 1]) * 0.5f); i++; }
                else walk.Add(centre[i]);
            }
            return walk.ToArray();
        }

        /// <summary>How far along <paramref name="road"/> (from its green end) it passes straight in front of the
        /// tavern's door: where the line from the door yard out the way the door faces
        /// (<see cref="StPetersTavern.DooryardOffset"/>) first meets it. Throws when it never does.</summary>
        public static float TavernDoorAlong(Vector2[] road)
        {
            Vector2 from = StPetersTavern.Dooryard, dir = StPetersTavern.DooryardOffset.normalized;
            float travelled = 0f, best = float.MaxValue, along = -1f;
            for (int i = 0; i + 1 < road.Length; i++)
            {
                Vector2 a = road[i], leg = road[i + 1] - a;
                float len = leg.magnitude;
                float den = dir.x * leg.y - dir.y * leg.x;
                if (len > 0f && Mathf.Abs(den) > 1e-6f)
                {
                    Vector2 w = a - from;
                    float t = (w.x * leg.y - w.y * leg.x) / den;     // along the door's line
                    float u = (w.x * dir.y - w.y * dir.x) / den;     // along this leg, 0..1
                    if (t >= 0f && u >= 0f && u <= 1f && t < best) { best = t; along = travelled + u * len; }
                }
                travelled += len;
            }
            if (along < 0f)
                throw new System.InvalidOperationException(
                    "[StPetersRoutines] the bar-head road never passes in front of the tavern's door, so the walk in has no way up to it.");
            return along;
        }

        /// <summary>The bar head: on the bar-head road's own line, <see cref="BarHeadShortOfDigMetres"/> back toward the
        /// green from where the road passes nearest <see cref="JuniorSpot"/>.</summary>
        public static Vector2 BarHeadOn(Vector2[] road)
        {
            Polyline.NearestPoint(road, 0, road.Length, JuniorSpot, out float digAlong);
            return Polyline.PointAlong(road, 0, road.Length, Mathf.Max(0f, digAlong - BarHeadShortOfDigMetres));
        }

        /// <summary>The bar head, on the terrain plan's drawn road (<see cref="BarHeadOn"/>).</summary>
        public static Vector2 BarHead => BarHeadOn(BarHeadRoadWalk(LoadBarHeadRoad()));

        /// <summary>The flats edge's bends, child→parent: off the road at its nearest point to <paramref name="flats"/>
        /// (none when the node is on the road),
        /// every road point between there and the door, then the road's point in front of the door.</summary>
        public static Vector2[] FlatsBends(Vector2[] road, Vector2 flats, float doorAlong)
        {
            Polyline.NearestPoint(road, 0, road.Length, flats, out float flatsAlong);
            Vector2 onRoad = Polyline.PointAlong(road, 0, road.Length, flatsAlong);
            var bends = new List<Vector2>();
            if (Vector2.Distance(onRoad, flats) > SameBendMetres) bends.Add(onRoad);   // a node on the road needs no step off it
            float[] at = Alongs(road);
            for (int k = road.Length - 1; k >= 0; k--)
                if (at[k] < flatsAlong - SameBendMetres && at[k] > doorAlong + SameBendMetres) bends.Add(road[k]);
            bends.Add(Polyline.PointAlong(road, 0, road.Length, doorAlong));
            return bends.ToArray();
        }

        /// <summary>The tavern edge's bends, child (the door yard) → parent (the green): down to the road in front of
        /// the door, out to the road's sea side (<see cref="StPetersTavern.FrontPassOffsetMetres"/>) past the post
        /// lantern, along it past the yard pieces and the rain barrel, then back to the road's own line at the green.</summary>
        public static Vector2[] TavernBends(Vector2[] road, float doorAlong)
        {
            var bends = new List<Vector2> { Polyline.PointAlong(road, 0, road.Length, doorAlong) };
            float from = doorAlong - StPetersTavern.FrontPassFromMetres, to = doorAlong - StPetersTavern.FrontPassToMetres;
            if (to <= SameBendMetres)
                throw new System.InvalidOperationException("[StPetersRoutines] the tavern's front pass runs past the green end of the road.");
            bends.Add(SeaSide(road, from));
            float[] at = Alongs(road);
            for (int k = road.Length - 1; k >= 0; k--)
                if (at[k] < from - SameBendMetres && at[k] > to + SameBendMetres) bends.Add(SeaSide(road, at[k]));
            bends.Add(SeaSide(road, to));
            return bends.ToArray();
        }

        /// <summary>The point <paramref name="along"/> the road, moved off its centre to the side away from the tavern by
        /// <see cref="StPetersTavern.FrontPassOffsetMetres"/>.</summary>
        static Vector2 SeaSide(Vector2[] road, float along)
        {
            Vector2 p = Polyline.PointAlong(road, 0, road.Length, along);
            Vector2 t = Polyline.TangentAlong(road, 0, road.Length, along).normalized;
            Vector2 n = new Vector2(-t.y, t.x);
            if (Vector2.Dot(n, StPetersTavern.Site - p) > 0f) n = -n;      // away from the house
            return p + n * StPetersTavern.FrontPassOffsetMetres;
        }

        static float[] Alongs(Vector2[] line)
        {
            var at = new float[line.Length];
            for (int i = 1; i < line.Length; i++) at[i] = at[i - 1] + Vector2.Distance(line[i - 1], line[i]);
            return at;
        }

        /// <summary>Two bends nearer than this along a road are one (a road point on top of a foot).</summary>
        const float SameBendMetres = 0.05f;

        /// <summary>The bend points of a painted path — everything but its two ends — REVERSED, because
        /// <see cref="RoutineLaneTree"/> stores an edge's via list in child→parent order and the painter
        /// draws these from the green (the parent) outward.</summary>
        static Vector2[] InteriorBends(Vector2[] paintedPath)
        {
            if (paintedPath == null || paintedPath.Length <= 2) return System.Array.Empty<Vector2>();
            int count = paintedPath.Length - 2;
            var bends = new Vector2[count];
            for (int i = 0; i < count; i++) bends[i] = paintedPath[paintedPath.Length - 2 - i];
            return bends;
        }

        // ---- the station table ---------------------------------------------------------------------

        /// <summary>Every named place the island's routines can send anyone.</summary>
        static RoutineStations BuildStations(Transform parent,
                                            Dictionary<string, BuildingInterior> interiors,
                                            Dictionary<string, int> laneNodes)
        {
            var list = new List<RoutineStationEntry>();
            Vector2 green = StPetersBuilder.VillageGreen;

            void Outdoor(string id, Vector2 pos, float heading, string laneNode, string why) =>
                list.Add(new RoutineStationEntry
                {
                    Id = id, Position = pos, StandHeadingDegrees = heading,
                    Interior = null, LaneNodeName = laneNode, Why = why,
                });

            void Indoor(string id, string buildingKey, float lateral, string laneNode, string why)
            {
                if (!interiors.TryGetValue(buildingKey, out BuildingInterior interior) || interior == null)
                {
                    Debug.LogWarning(
                        $"[StPetersRoutines] '{id}' wanted the inside of '{buildingKey}', which has no " +
                        "baked room standing — so nobody can go in there and whoever was sent will stand " +
                        "still. Bake the room (Hidden Harbours ▸ Art ▸ Bake Interiors / Bake Shops) rather " +
                        "than re-routing the villager.");
                    return;
                }

                InteriorFootprint room = interior.Footprint;
                Vector2 inside = InsideStandPoint(room, lateral);
                list.Add(new RoutineStationEntry
                {
                    Id = id, Position = inside,
                    // Facing INTO the room, away from the door they came through — which is what somebody
                    // who has just come home is doing, and it keeps their back to the cutaway wall.
                    StandHeadingDegrees = HeadingTo(interior.DoorWorld, inside),
                    Interior = interior, LaneNodeName = laneNode, Why = why,
                });
            }

            // --- the green: the one place everybody's evening ends up, so it has SLOTS. Four of six
            //     villagers finish their day here; on one point they stood inside each other.
            for (int slot = 0; slot < GreenSlotIds.Length; slot++)
            {
                Vector2 at = GreenSlot(slot - 1);   // −1, 0, +1, +2 across the green
                Outdoor(GreenSlotIds[slot], at, HeadingTo(at, green), LaneGreen,
                        $"standing on the green, place {slot + 1} of {GreenSlotIds.Length} — the ground " +
                        "between the hearth and the spawn, where the life is");
            }

            // --- Ginny's VILLAGE MARK. Where she has stood since the opening shipped, and it does not
            //     move: a new game starts at hour 6 (GameClock._startHour) with the player waking beside
            //     her, so this is load-bearing for the onboarding whatever happens to her house. Her home
            //     went east into the woods on 2026-08-16; her working day did not follow it, because
            //     that would be rewriting the opening and the opening is the owner's to rewrite.
            Outdoor(StationGinnyVillageMark, StPetersBuilder.GinnyPos, 180f, LaneCottage,
                    "Ginny's mark in the village — the spot the opening's first conversation happens on, " +
                    "and where she is through the working day now that she lives out on her plot");

            // --- Ginny's, on her own land. Both of these DERIVE from StPetersGinnyPlot, so the day the
            //     owner walks the site and moves it, the stations follow the cottage without an edit here.
            Vector2 ginnyStep = StPetersGinnyPlot.Dooryard;
            Outdoor(StationCottageStep, ginnyStep,
                    HeadingTo(ginnyStep, StPetersGinnyPlot.Approach), LaneGinnyPlot,
                    "Ginny's own step, out on her plot in the eastern woods — turned to look back down " +
                    "the way you walk up from the village");

            Vector2 gardenSpot = StPetersGinnyPlot.GardenPos;
            Outdoor(StationCottageGarden, gardenSpot,
                    HeadingTo(gardenSpot, StPetersGinnyPlot.CottagePos), LaneGinnyPlot,
                    "the garden on the cottage's south side — the sunny flank, and the one clear of both " +
                    "the door and the sheds now that she gardens her own ground");

            // --- the dooryards: on your own step with the tea, which is where a neighbour is at seven.
            Vector2 saltbox = StPetersInhabitants.Dooryard(StPetersBuilder.RedSaltboxPos);
            Outdoor(StationSaltboxDooryard, saltbox, HeadingTo(saltbox, green), LaneSaltbox,
                    "the red saltbox's own dooryard, the green's east side");

            Vector2 farmhouse = StPetersInhabitants.Dooryard(StPetersBuilder.WhiteFarmhousePos);
            Outdoor(StationFarmhouseDooryard, farmhouse, HeadingTo(farmhouse, green), LaneFarmhouse,
                    "the white farmhouse's dooryard, closing the lane's east end");

            Vector2 sage = StPetersInhabitants.Dooryard(StPetersBuilder.SageCottagePos);
            Outdoor(StationSageDooryard, sage, HeadingTo(sage, green), LaneSageCottage,
                    "the sage cottage's dooryard — the last house before the shore");

            // --- the store. The KEEPER's spot is at the store's own counter under the awning, on its porch
            //     (2026-12-19: the detached counter in the lane is gone); the three CUSTOMER slots are in front of her.
            Vector2 keeper = StPetersInhabitants.Dooryard(StPetersBuilder.GeneralStorePos);
            Outdoor(StationStoreCounter, keeper, HeadingTo(keeper, green), LaneStore, StoreCounterWhy);
            for (int slot = 0; slot < CustomerSlotIds.Length; slot++)
            {
                Vector2 at = CustomerSlot(slot - 1);   // −1, 0, +1 along the counter
                Outdoor(CustomerSlotIds[slot], at, HeadingTo(at, keeper), LaneStore,
                        $"customer slot {slot + 1} at the store counter, a stride the near side of it");
            }

            // --- the post office: a door to post at from outside, and the counter inside it.
            Vector2 postDoor = StPetersInhabitants.Dooryard(StPetersShops.PostOfficePos);
            Outdoor(StationPostOfficeDoor, postDoor, HeadingTo(postDoor, StPetersShops.PostOfficePos),
                    LanePostOffice, "the post office's own doorstep — where you hand in the day's mail");

            // --- the working spots, west and east.
            Outdoor(StationFlatsHead, BarHead, 270f, LaneFlatsHead, FlatsHeadWhy);
            Outdoor(StationFlatsLookout, FlatsLookout, 270f, LaneFlatsHead, FlatsLookoutWhy);
            Outdoor(StationFlatsDig, JuniorSpot, 270f, LaneFlatsHead, FlatsDigWhy);
            Outdoor(StationFlatsDigBeside, FlatsDigBeside, FlatsDigBesideHeadingDegrees, LaneFlatsHead, FlatsDigBesideWhy);
            Outdoor(StationSlipHead, StPetersLandingLayout.Entry,
                    HeadingTo(StPetersLandingLayout.Entry, BasilSpot),
                    LaneSlipHead,
                    "the shoreward end of the slip, on the planks — where a boat's line gets taken");
            Outdoor(StationWharfHead, BasilSpot, 90f, LaneWharfHead,
                    "up the wharf from the slip head, watching the water (#354's own spot, unmoved) — " +
                    "the dock is the east end, so this is who is there when you come home under power");

            // --- the insides. Homes first, then the two workplaces that are indoors.
            Indoor(StationHomeSaltbox, "redSaltbox", 0f, LaneSaltbox,
                   "the saltbox's keeping room — Rose's");
            Indoor(StationHomeFarmhouse, "whiteFarmhouse", 0f, LaneFarmhouse,
                   "the farmhouse hall — the biggest floor on the island, and the only one that seats four");
            Indoor(StationHomeSageA, "sageCottage", -HousemateStrideMetres, LaneSageCottage,
                   "the fisherman's cottage, one side of the doorway lane — Junior's");
            // Basil's until 2026-12-15, when he moved to his own house on the tavern street (StationHomeBasil). The
            // station is kept, words and all: ids are append-only, and nobody's routine sends anyone here now.
            Indoor(StationHomeSageB, "sageCottage", HousemateStrideMetres, LaneSageCottage,
                   "the same cottage, the other side — Basil's. Two men of the water under one roof, and " +
                   "two people leaving one door at dawn is a thing you can watch happen");
            Indoor(StationHomeBasil, StPetersBasilHouse.Name, 0f, LaneBasilHouse, StPetersBasilHouse.HomeWhy);
            Indoor(StationHomeStore, "generalStore", 0f, LaneStore,
                   "the store's own floor — the storekeeper lives over her shop, which is why the shop is " +
                   "dark at night by the same data that draws her asleep");
            Indoor(StationSchoolDesk, "school", 0f, LaneSchool,
                   "the schoolroom — the teacher's desk at the stove end, facing back down the room");
            Indoor(StationPostOfficeCounter, "postOffice", 0f, LanePostOffice,
                   "behind the post office counter. ⚠️ Its street door is on the OPPOSITE wall to a " +
                   "house's and 1.68 m off its centre, both MEASURED — see InsideStandPoint");

            // --- the households, batch 1 (StPetersFamilies): their homes, dooryards and places of work.
            foreach (StPetersFamilies.IndoorRow row in StPetersFamilies.IndoorRows())
                Indoor(row.Id, row.Building, row.Lateral, row.Lane, row.Why);
            foreach (StPetersFamilies.OutdoorRow row in StPetersFamilies.OutdoorRows())
                Outdoor(row.Id, row.Position, row.Heading, row.Lane, row.Why);

            // --- the tavern's seats: offsets measured off its barroom, so they follow the building.
            if (interiors.TryGetValue(StPetersTavern.BuildingName, out BuildingInterior tavern) && tavern != null)
                list.AddRange(StPetersTavern.Stations(tavern));
            else
                Debug.LogWarning("[StPetersRoutines] no 'tavern' building stands, so its seats are not built.");

            // --- The Big Pot's places, off its drawn room.
            if (interiors.TryGetValue(StPetersBigPot.ObjectName, out BuildingInterior bigPot) && bigPot != null)
                foreach (StPetersBigPot.Place p in StPetersBigPot.Places())
                    list.Add(new RoutineStationEntry
                    {
                        Id = p.Id, Position = p.Position, StandHeadingDegrees = p.Heading, Interior = bigPot,
                        LaneNodeName = LaneBigPot, Why = p.Why, InsideWay = p.Way,
                    });
            else
                Debug.LogWarning("[StPetersRoutines] The Big Pot is not standing, so its places are not built.");

            // Ids are the resolver's only handle, so a duplicate is a silent mis-route.
            var duplicates = list.GroupBy(s => s.Id, System.StringComparer.Ordinal)
                                 .Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
            if (duplicates.Length > 0)
                Debug.LogError(
                    $"[StPetersRoutines] duplicate station id(s): {string.Join(", ", duplicates)}. A " +
                    "routine naming one would resolve to whichever happened to be added first. This is a " +
                    "bug in this file.");

            foreach (RoutineStationEntry s in list)
                if (!laneNodes.ContainsKey(s.LaneNodeName))
                    Debug.LogError(
                        $"[StPetersRoutines] station '{s.Id}' hangs off lane node '{s.LaneNodeName}', " +
                        "which this file does not build. Whoever is sent there will stand still.");

            // Which of the DECLARED stations actually stood. A missing one is always an unbaked interior —
            // reported above, one line per room — and this is the summary the owner reads to know whether
            // "the postmistress is standing still" is a content gap or an art gap.
            var stood = new HashSet<string>(list.Select(s => s.Id), System.StringComparer.Ordinal);
            var absent = AllStationIds.Where(id => !stood.Contains(id)).ToArray();
            var undeclared = stood.Where(id => !AllStationIds.Contains(id)).ToArray();
            if (undeclared.Length > 0)
                Debug.LogError(
                    $"[StPetersRoutines] built station(s) not in AllStationIds: " +
                    $"{string.Join(", ", undeclared)}. The declared list is what the content test checks " +
                    "routines against, so an undeclared station is one a typo could never be caught by.");
            if (absent.Length > 0)
                Debug.LogWarning(
                    $"[StPetersRoutines] {absent.Length} declared station(s) did NOT stand: " +
                    $"{string.Join(", ", absent)} — every one of these is an interior whose room has not " +
                    "been baked. Whoever a routine sends there stays anchored.");

            var go = new GameObject(RoutineStations.ObjectName);
            go.transform.SetParent(parent, worldPositionStays: false);
            var stations = go.AddComponent<RoutineStations>();
            stations.Configure(list.ToArray());
            return stations;
        }

        // ---- validation against the authored world -------------------------------------------------

        /// <summary>
        /// Every station on legal footing: dry at spring high water, on the wharf deck, or inside a room.
        /// Checked against the TERRAIN rather than against the constants above — the #345 lesson, and the
        /// same reason <see cref="StPetersInhabitants"/> carries a <see cref="StPetersInhabitants.Footing"/>
        /// per person. Loud, because a villager standing in the sea is an authoring bug to fix and not a
        /// station to quietly drop.
        /// </summary>
        static void ValidateStations(RoutineStations stations, ITidalTerrain terrain)
        {
            if (stations == null) return;
            float springHigh = StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude;
            Rect deck = StPetersWharf.DeckFootprint();
            int wet = 0;

            foreach (RoutineStationEntry s in stations.Stations)
            {
                if (s.Indoors) continue;                       // a floor is a floor
                if (deck.Contains(s.Position)) continue;       // planks over water are still planks
                if (terrain == null) continue;

                float ground = terrain.ElevationAt(s.Position);
                if (ground > springHigh) continue;

                wet++;
                Debug.LogError(
                    $"[StPetersRoutines] station '{s.Id}' is at {s.Position} where the ground is " +
                    $"{ground:0.00} m — at or below spring high water ({springHigh:0.00} m), and it is not " +
                    $"on the wharf deck ({deck}). Villagers do not stand in the sea. It stands {s.Why}. " +
                    "Move the derivation; do not lower the tide.");
            }

            if (wet == 0)
                Debug.Log($"[StPetersRoutines] all {stations.Count} station(s) on legal footing — dry " +
                          $"above {springHigh:0.00} m, on the wharf deck, or on a baked floor.");
        }

        /// <summary>
        /// Every metre of every lane on legal footing, by the same rule. A lane is sampled rather than
        /// spot-checked at its ends: the whole point of a lane is the ground BETWEEN two places, and the
        /// one that matters most here — the painted dirt east to the slip — crosses the beach toe on its
        /// way onto the planks.
        /// </summary>
        static void ValidateLanes(RoutineLanes lanes, ITidalTerrain terrain)
        {
            if (lanes == null || terrain == null) return;
            float springHigh = StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude;
            Rect deck = StPetersWharf.DeckFootprint();

            int nodeCount = lanes.NodeCount;
            var worst = new Dictionary<string, (Vector2 at, float ground)>(System.StringComparer.Ordinal);

            for (int i = 0; i < nodeCount; i++)
            {
                int p = lanes.NodeParents[i];
                if (p < 0 || p >= nodeCount) continue;

                // Walk the edge as the villager would: child, its bends, then the parent.
                var chain = new List<Vector2> { lanes.NodePositions[i] };
                for (int k = 0; k < lanes.ViaCount[i]; k++) chain.Add(lanes.Via[lanes.ViaStart[i] + k]);
                chain.Add(lanes.NodePositions[p]);

                for (int seg = 0; seg + 1 < chain.Count; seg++)
                {
                    Vector2 a = chain[seg], b = chain[seg + 1];
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / LaneSampleStepMetres));
                    for (int t = 0; t <= steps; t++)
                    {
                        Vector2 at = Vector2.Lerp(a, b, t / (float)steps);
                        if (deck.Contains(at)) continue;
                        float ground = terrain.ElevationAt(at);
                        if (ground > springHigh) continue;

                        string key = lanes.NodeNames[i];
                        if (!worst.TryGetValue(key, out var held) || ground < held.ground)
                            worst[key] = (at, ground);
                    }
                }
            }

            if (worst.Count == 0)
            {
                Debug.Log($"[StPetersRoutines] every lane is dry above spring high water " +
                          $"({springHigh:0.00} m) or on the wharf deck, sampled every " +
                          $"{LaneSampleStepMetres:0.#} m.");
                return;
            }

            foreach (var kv in worst)
                Debug.LogError(
                    $"[StPetersRoutines] the lane from '{kv.Key}' to its junction crosses ground at " +
                    $"{kv.Value.at} that is only {kv.Value.ground:0.00} m — at or below spring high water " +
                    $"({springHigh:0.00} m) and off the wharf deck. Villagers walking it would wade twice " +
                    "a day. Re-route the lane (or move the node inland); do not lower the tide.");
        }

        // ---- the people ----------------------------------------------------------------------------

        /// <summary>
        /// Put every islander who has a routine authored onto their day.
        ///
        /// <para>Matched by ASSET NAME: <see cref="StPetersInhabitants"/> names an islander's GameObject
        /// after their <c>NpcDef</c> asset, and Ginny's is named after hers too, so
        /// <c>routine.Npc.name</c> IS the object to find. Matching on the def rather than on a hard-coded
        /// list is what makes adding the next person's day an asset and not a code change (rule 2).</para>
        ///
        /// <para><b>Their Y-sort goes DYNAMIC, and they tread the grass.</b> An anchored islander sorted
        /// once on enable and stood its dispatch down, which was right while nobody walked; a villager who
        /// crosses the green has to re-sort as they go or they would draw in front of the house they just
        /// walked behind. And a walker who crosses the green should part it — see
        /// <see cref="WireLivingGrass"/>.</para>
        /// </summary>
        static int WireVillagers(RoutineStations stations, RoutineLanes lanes)
        {
            RoutineDef[] routines = LoadRoutines();
            if (routines.Length == 0)
            {
                Debug.LogWarning(
                    $"[StPetersRoutines] no routine assets under {DataRoutines} — every islander stays " +
                    "anchored, exactly as they were before this pass existed. Run Hidden Harbours ▸ World " +
                    "▸ Build St Peters Routines to author them.");
                return 0;
            }

            // Everybody placed who can be talked to — the five islanders and the opening cast — indexed by
            // the name their NpcDef gave them.
            var placed = new Dictionary<string, GameObject>(System.StringComparer.Ordinal);
            foreach (Interactable it in Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include))
                placed[it.gameObject.name] = it.gameObject;

            int living = 0;
            var report = new List<string>();
            var missing = new List<string>();
            var muster = new List<(string who, RoutinePlan plan)>();
            float secondsPerGameHourPreview = GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;

            foreach (RoutineDef routine in routines)
            {
                if (routine == null) continue;
                if (routine.Npc == null)
                {
                    missing.Add($"{routine.Id} (no NPC)");
                    continue;
                }
                if (!placed.TryGetValue(routine.Npc.name, out GameObject go) || go == null)
                {
                    missing.Add($"{routine.Id} → '{routine.Npc.name}' is not placed in this region");
                    continue;
                }

                var villager = go.GetComponent<VillagerRoutine>();
                if (villager == null) villager = go.AddComponent<VillagerRoutine>();
                villager.Configure(routine, stations, lanes, go.GetComponent<SpriteRenderer>());

                WireLivingGrass(go);

                // Report the day the way the owner will read it, and check that every walk fits inside the
                // block it has to happen in — the one authoring error the runtime cannot recover from
                // gracefully, because a villager still walking at the next departure never arrives.
                RoutinePlan plan = RoutinePlanner.Build(routine, stations, lanes, PreviewSeed,
                                                        out _, out string problem);
                if (plan == null)
                {
                    Debug.LogWarning(
                        $"[StPetersRoutines] {routine.Npc.DisplayName}'s day does not resolve: {problem}. " +
                        "She keeps her anchored spot.", go);
                    missing.Add($"{routine.Id} ({problem})");
                    continue;
                }

                float secondsPerGameHour = secondsPerGameHourPreview;
                var overruns = new List<string>();
                float longest = 0f;
                for (int i = 0; i < plan.BlockCount; i++)
                {
                    float travel = plan.TravelHours(i, secondsPerGameHour);
                    float block = RoutineSchedule.GapHours(plan.DepartureHours, i);
                    if (travel > longest) longest = travel;
                    if (travel > block)
                        overruns.Add($"block {i} ({routine.Entries[i].StationId}) needs {travel:0.00} h of " +
                                     $"walking in a {block:0.00} h block");
                }
                if (overruns.Count > 0)
                    Debug.LogError(
                        $"[StPetersRoutines] {routine.Npc.DisplayName}'s day cannot be walked: " +
                        $"{string.Join("; ", overruns)}. She would still be on the lane when her next " +
                        "block began. Give the block more hours, shorten the walk, or walk her faster — " +
                        "all three are one-line edits on her routine asset.", routine);

                living++;
                report.Add($"{routine.Npc.DisplayName}: {plan.BlockCount} block(s), longest walk " +
                           $"{longest * 60f:0} game min");
                muster.Add((routine.Npc.DisplayName, plan));
            }

            Debug.Log($"[StPetersRoutines] {living} of {routines.Length} routine(s) wired: " +
                      $"{string.Join(" · ", report)}.");

            LogTheDay(muster, secondsPerGameHourPreview);

            if (missing.Count > 0)
                Debug.LogWarning(
                    $"[StPetersRoutines] not wired: {string.Join(" · ", missing)}. Those people keep the " +
                    "anchored spot they had before — a visible absence rather than an invisible one.");

            return living;
        }

        /// <summary>
        /// The LIVING-GRASS hooks a walking villager needs, in one idempotent pass (the owner rebuilds the
        /// region repeatedly): the Y-sort goes DYNAMIC (see <see cref="WireVillagers"/>), and a
        /// <see cref="GrassFootstep"/> makes the meadow answer them — the trail is a POOL of
        /// <see cref="GrassFootstep.MaxWalkers"/> slots now (#517), so a villager's trail no longer erases
        /// the player's. Left at the default <see cref="GrassFootstep.Priority"/> 0: the player is built at
        /// <see cref="GrassFootstep.PlayerPriority"/> and eviction is strictly-below, so a full pool drops a
        /// villager's trail (cosmetic), never the player's — and equals never churn each other.
        /// </summary>
        public static void WireLivingGrass(GameObject go)
        {
            var ysort = go.GetComponent<YSortSprite>();
            if (ysort != null) ysort.Dynamic = true;

            if (go.GetComponent<GrassFootstep>() == null)
                go.AddComponent<GrassFootstep>();
        }

        /// <summary>
        /// The hours the muster below is taken at — dawn, mid-morning, the noon queue, the evening on the
        /// green, and after everybody has gone in.
        /// </summary>
        public static readonly float[] MusterHours = { 6f, 9f, 13f, 19f, 23f };

        /// <summary>
        /// <b>WHO IS WHERE, at five hours of the day</b> — the builder's own read-out of what it just wired,
        /// so the owner can see the village happen without playing a thirty-minute day to find out.
        ///
        /// <para>Every figure is <see cref="RoutinePlan.SampleAt"/>, i.e. the same function the runtime
        /// reads, so this is a REPORT and not a second model of the day. It is the closest thing to a proof
        /// sheet that costs nothing: a rendered one would need a camera and a graphics device, and would say
        /// less than the numbers.</para>
        /// </summary>
        static void LogTheDay(List<(string who, RoutinePlan plan)> muster, float secondsPerGameHour)
        {
            if (muster.Count == 0) return;

            var lines = new List<string>();
            foreach (float hour in MusterHours)
            {
                var at = new List<string>();
                foreach ((string who, RoutinePlan plan) in muster)
                {
                    RoutinePose pose = plan.SampleAt(hour, secondsPerGameHour);
                    string what = pose.Shelter == RoutineShelter.Outdoors
                        ? (pose.Walking ? "walking" : "at")
                        : (pose.Walking ? "walking (indoors)" : "INSIDE");
                    at.Add($"{who} {what} ({pose.Position.x:0},{pose.Position.y:0}) [{pose.Activity}]");
                }
                lines.Add($"  {hour:00}:00 — {string.Join(" · ", at)}");
            }

            Debug.Log("[StPetersRoutines] THE VILLAGE'S DAY, as this build wired it:\n" +
                      string.Join("\n", lines) +
                      "\n  (sampled through RoutinePlan.SampleAt at the preview seed " + PreviewSeed +
                      " — the same function the runtime reads, so this is a report and not a second model.)");
        }

        /// <summary>
        /// The seed the BUILDER previews a day with. It is not the runtime's — the runtime takes the live
        /// <c>IEnvironmentService.WorldSeed</c> — and it does not need to be: the jitter it drives is
        /// clamped to well under half of the smallest block, so a walk that fits at this seed fits at every
        /// seed. Fixed rather than random so two builder runs report the same numbers.
        /// </summary>
        public const int PreviewSeed = 0;

        /// <summary>This island's routine assets, in a stable order by id.</summary>
        public static RoutineDef[] LoadRoutines() =>
            RoutineCatalog.LoadRegion(StPetersLayerRefresh.StPetersRegionId);

        // =====================================================================================
        //  THE NAMES (ids are content — one place, append-only, snake_case)
        // =====================================================================================

        // Lane junctions.
        public const string LaneGreen = "green";
        public const string LaneStore = "lane_store";
        public const string LaneSchool = "lane_school";
        public const string LaneFarmhouse = "lane_farmhouse";
        public const string LanePostOffice = "lane_post_office";
        public const string LaneSaltbox = "yard_saltbox";
        public const string LaneSageCottage = "yard_sage_cottage";
        public const string LaneCottage = "yard_cottage";

        /// <summary>
        /// Ginny's plot, out in the eastern woods — the one lane node that is not in or beside the
        /// village. It hangs off the green like every other yard, which makes her walk in a straight run
        /// down the island; there is no painted path out there to give it bends yet, and inventing one
        /// would be the forest lane's road, not this file's.
        /// </summary>
        public const string LaneGinnyPlot = "yard_ginny_plot";
        public const string LaneFlatsHead = "flats_head";
        public const string LaneSlipHead = "slip_head";
        public const string LaneBigPot = "yard_big_pot";
        public const string LaneWharfHead = "wharf_head";

        /// <summary>A stride in front of the tavern's street door, off the green (owner, 2026-12-03). Derived
        /// from <see cref="StPetersTavern.Site"/>, so moving the tavern moves it.</summary>
        public const string LaneTavern = "lane_tavern";

        /// <summary>A stride in front of Basil's door on the tavern street (2026-12-15), off the tavern's door yard.
        /// Derived from <see cref="StPetersBasilHouse.Site"/>, so moving the house moves it.</summary>
        public const string LaneBasilHouse = "yard_basil_house";

        // Stations.
        const string P = "station.st_peters.";
        public const string StationGreenA = P + "green_a";
        public const string StationGreenB = P + "green_b";
        public const string StationGreenC = P + "green_c";
        public const string StationGreenD = P + "green_d";
        /// <summary>Her own step. ⚠ It FOLLOWS THE COTTAGE — since 2026-08-16 that is out on her plot in
        /// the woods, not in the village. The id is unchanged because ids are append-only and stable
        /// (CLAUDE.md §5) and because it still means exactly what it says: the step of Ginny's
        /// cottage.</summary>
        public const string StationCottageStep = P + "cottage_step";

        /// <summary>Her garden. Follows the cottage too — see <see cref="StationCottageStep"/>.</summary>
        public const string StationCottageGarden = P + "cottage_garden";

        /// <summary>
        /// <b>The mark the opening's first conversation happens on</b>, in the village, four metres off
        /// the green. NEW on 2026-08-16 and the reason the cottage could move at all: a new game starts
        /// at hour 6 with the player waking beside Ginny, so when her HOME went east this had to stay
        /// behind as its own declared spot rather than travel with the step it used to be part of.
        /// </summary>
        public const string StationGinnyVillageMark = P + "ginny_village_mark";
        public const string StationSaltboxDooryard = P + "saltbox_dooryard";
        public const string StationFarmhouseDooryard = P + "farmhouse_dooryard";
        public const string StationSageDooryard = P + "sage_dooryard";
        public const string StationStoreCounter = P + "store_counter";
        /// <summary>Why the storekeeper's station is where it is: the store's own counter, under its awning (the
        /// detached counter that stood across the lane was taken away 2026-12-19).</summary>
        public const string StoreCounterWhy = "at the store counter under the awning, on the porch by the door";
        public const string StationStoreCustomerA = P + "store_customer_a";
        public const string StationStoreCustomerB = P + "store_customer_b";
        public const string StationStoreCustomerC = P + "store_customer_c";
        public const string StationPostOfficeDoor = P + "post_office_door";
        public const string StationPostOfficeCounter = P + "post_office_counter";
        public const string StationSchoolDesk = P + "school_desk";
        public const string StationFlatsHead = P + "flats_head";
        public const string StationFlatsLookout = P + "flats_lookout";
        /// <summary>Junior's digging spot on the sand, off the bar head's lane node (2026-12-15).</summary>
        public const string StationFlatsDig = P + "flats_dig";
        /// <summary>Raymond's digging spot beside Junior's (2026-12-20), off the same lane node.</summary>
        public const string StationFlatsDigBeside = P + "flats_dig_b";
        public const string StationSlipHead = P + "slip_head";
        public const string StationWharfHead = P + "wharf_head";
        public const string StationHomeSaltbox = P + "home_saltbox";
        public const string StationHomeFarmhouse = P + "home_farmhouse";
        public const string StationHomeSageA = P + "home_sage_a";
        public const string StationHomeSageB = P + "home_sage_b";
        public const string StationHomeStore = P + "home_store";

        /// <summary>Basil's home, inside his own house on the tavern street (2026-12-15).</summary>
        public const string StationHomeBasil = P + "home_basil";

        // The tavern's six seats (owner, 2026-12-03): three stools at the bar, three places at the tables.
        public const string StationTavernBarA = P + "tavern_bar_a";
        public const string StationTavernBarB = P + "tavern_bar_b";
        public const string StationTavernBarC = P + "tavern_bar_c";
        public const string StationTavernTableA = P + "tavern_table_a";
        public const string StationTavernTableB = P + "tavern_table_b";
        public const string StationTavernTableC = P + "tavern_table_c";

        // Round 5 (owner 2026-12-03: "a new resident" who keeps the tavern and lives over it): his two places.
        public const string StationTavernKeeper = P + "tavern_keeper";
        public const string StationHomeTavern = P + "home_tavern";

        // Round 8 (owner 2026-12-04: the flat can be visited, so the keeper must really live in it): his rooms
        // upstairs, on storey 1.
        public const string StationTavernFlatBed = P + "tavern_flat_bed";
        public const string StationTavernFlatKitchen = P + "tavern_flat_kitchen";
        public const string StationTavernFlatArmchair = P + "tavern_flat_armchair";

        // The keeper's other place of work while the bar is open: the kitchen stove in the backroom, through the staff
        // door behind the bar, where he goes now and then to see to the pot and comes back to the bar.
        public const string StationTavernStove = P + "tavern_stove";

        // The stage against the barroom's north wall, where the booths stood: the band's place on a music evening.
        // Its station is the stage's front middle; every part's own spot is measured from it (tavern_band.st_peters).
        public const string StationTavernStage = P + "tavern_stage";

        /// <summary>The keeper's three places upstairs in the flat (storey 1).</summary>
        public static readonly string[] TavernFlatStationIds =
            { StationTavernFlatBed, StationTavernFlatKitchen, StationTavernFlatArmchair };

        /// <summary>The tavern's stations, in the order <see cref="StPetersTavern.AllStations"/> lays them: the
        /// seats, then the keeper's places (behind the bar, the stair foot, his three upstairs, then the stove), then
        /// the stage.</summary>
        public static readonly string[] TavernStationIds =
        {
            StationTavernBarA, StationTavernBarB, StationTavernBarC,
            StationTavernTableA, StationTavernTableB, StationTavernTableC,
            StationTavernKeeper, StationHomeTavern,
            StationTavernFlatBed, StationTavernFlatKitchen, StationTavernFlatArmchair,
            StationTavernStove,
            StationTavernStage,
        };

        /// <summary>The places of the tavern's music: the stage. Not a customer's seat and not the keeper's; its
        /// blocks keep the tavern's hours as a seat's do.</summary>
        public static readonly string[] TavernMusicStationIds = { StationTavernStage };

        /// <summary>The keeper's places of work while the bar is open: behind the bar, and the stove he tends.</summary>
        public static readonly string[] TavernKeeperWorkStationIds = { StationTavernKeeper, StationTavernStove };

        /// <summary>The six places a villager sits as a customer: the tavern's stations less the keeper's. The
        /// hours rule (nobody sent in while it is shut, one block one seat) is about these; the keeper's day
        /// runs past closing, to tidy up and go up to bed.</summary>
        public static readonly string[] TavernSeatIds =
        {
            StationTavernBarA, StationTavernBarB, StationTavernBarC,
            StationTavernTableA, StationTavernTableB, StationTavernTableC,
        };

        /// <summary>The counter's three customer slots, in the order they are laid along it.</summary>
        public static readonly string[] CustomerSlotIds =
            { StationStoreCustomerA, StationStoreCustomerB, StationStoreCustomerC };

        /// <summary>The green's four standing slots, in the order they are laid across it. Index 1 is the
        /// green itself (offset 0) — Ginny's, because it is the one nearest her own step.</summary>
        public static readonly string[] GreenSlotIds =
            { StationGreenA, StationGreenB, StationGreenC, StationGreenD };

        /// <summary>
        /// Every station this region declares. <see cref="BuildStations"/> checks that it produced exactly
        /// this set (less any interior that has not been baked), and <c>StPetersRoutineContentTests</c>
        /// checks that every routine asset names one of them — so a typo in a routine is a red test rather
        /// than a villager who quietly stands still for the rest of the milestone.
        /// </summary>
        public static readonly string[] AllStationIds = new[]
        {
            StationGreenA, StationGreenB, StationGreenC, StationGreenD,
            StationCottageStep, StationCottageGarden, StationGinnyVillageMark,
            StationSaltboxDooryard, StationFarmhouseDooryard, StationSageDooryard,
            StationStoreCounter, StationStoreCustomerA, StationStoreCustomerB, StationStoreCustomerC,
            StationPostOfficeDoor, StationPostOfficeCounter, StationSchoolDesk,
            StationFlatsHead, StationFlatsLookout, StationSlipHead, StationWharfHead,
            StationHomeSaltbox, StationHomeFarmhouse, StationHomeSageA, StationHomeSageB,
            StationHomeStore,
            StationTavernBarA, StationTavernBarB, StationTavernBarC,
            StationTavernTableA, StationTavernTableB, StationTavernTableC,
            StationTavernKeeper, StationHomeTavern,
            StationTavernFlatBed, StationTavernFlatKitchen, StationTavernFlatArmchair,
            StationTavernStove, StationTavernStage,
            StationFlatsDig,
            StationHomeBasil,
            StationFlatsDigBeside,
        }.Concat(StPetersFamilies.AllStationIds).Concat(StPetersBigPot.StationIds)
            .Union(HallSquarePlan.Stations.Select(row => P + row.Get("id").Text)).ToArray();

        /// <summary>Every lane junction this region declares — the names a station may hang off.</summary>
        public static string[] AllLaneNodeNames => new[]
        {
            LaneGreen, LaneStore, LaneSchool, LaneFarmhouse, LanePostOffice,
            LaneSaltbox, LaneSageCottage, LaneCottage, LaneGinnyPlot,
            LaneFlatsHead, LaneSlipHead, LaneWharfHead, LaneTavern,
            LaneBasilHouse, LaneBigPot,
        }.Concat(StPetersFamilies.LaneNodeNames)
            .Union(StPetersVillageYards.Read<VillagePlanDef>("village_plan.st_peters").Tree.Select(n => n.Node)).ToArray();

        // =====================================================================================
        //  THE TWO SPOTS THIS FILE SHARES WITH THE ANCHORED PLACEMENT
        // =====================================================================================

        /// <summary>Junior's working spot — the head of the flats. Taken from
        /// <see cref="StPetersInhabitants"/>' own derivation rather than retyped, so the man and his
        /// station cannot end up in two places.</summary>
        public static Vector2 JuniorSpot => PersonSpot("JuniorPoirier");

        /// <summary>The flats lookout: <see cref="BesideStationMetres"/> from Junior's spot toward the green, so it is
        /// on higher ground than the digging and between it and the village.</summary>
        public static Vector2 FlatsLookout => Toward(JuniorSpot, StPetersBuilder.VillageGreen, BesideStationMetres);

        /// <summary>Raymond's digging spot: <see cref="FlatsDigBesideOffset"/> from Junior's.</summary>
        public static Vector2 FlatsDigBeside => JuniorSpot + FlatsDigBesideOffset;

        /// <summary>The three flats stations' reasons, as the station table carries them.</summary>
        public const string FlatsHeadWhy =
            "the bar head, where the bar-head road meets the sand - the landing the creek boat and the quad cross " +
            "from, and the end of the lane west (on the road since 2026-12-15)";
        public const string FlatsDigWhy =
            "the head of the flats, on the sand above the tide with his barrel up the beach behind him - where a " +
            "man who digs for a living stands, looking west out over the bar, a few strides down off the road's end";
        public const string FlatsDigBesideWhy =
            "two strides east of Junior's digging, on the inland side of the same sand, looking out past him to the " +
            "bar - where his father digs beside him for part of the afternoon tide";
        public const string FlatsLookoutWhy =
            "a few strides inland of the digging, looking west - the sun goes down over the bar, and this is the " +
            "only place on the island you can watch it do that";

        /// <summary>Basil's spot up the wharf, by the same rule.</summary>
        public static Vector2 BasilSpot => PersonSpot("BasilSamson");

        static Vector2 PersonSpot(string assetName)
        {
            foreach (StPetersInhabitants.Person p in StPetersInhabitants.People)
                if (string.Equals(p.AssetName, assetName, System.StringComparison.Ordinal))
                    return p.Position;

            Debug.LogError(
                $"[StPetersRoutines] '{assetName}' is not in StPetersInhabitants.People any more, so the " +
                "lane that ends at their working spot has nowhere to end. Falling back to the green, " +
                "which is wrong but visible.");
            return StPetersBuilder.VillageGreen;
        }
    }
}
#endif
