#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern street, stage 1</b> (owner 2026-12-15: the tavern quarter is option 3, a street, built in stages;
    /// stage 1 is the outbuildings, the cedar and the yard props, all from art the game already has). This builds the
    /// pieces' prefabs and one <see cref="IslandYardSiteDef"/> per piece under
    /// <see cref="StPetersLayerRefresh.TavernStreetFolder"/>; the named scene step
    /// <see cref="StPetersLayerRefresh.TavernStreetStep"/> stands them, and <see cref="StPetersTavernStreetClearance"/>
    /// keeps the plant field off them.
    ///
    /// <para><b>Each piece is made the way its neighbours are.</b></para>
    /// <list type="bullet">
    /// <item>The woodshed and the net loft are the village kit's outbuilding sheets (<c>Village_&lt;key&gt;.png</c>,
    /// the <c>wharfBuilding2</c> rig) at one facing, with the village decor prefab's renderer and sorter and one solid
    /// footprint collider: the kit sidecar's <c>footprintWd</c> x <c>footprintLn</c>, turned to the facing and
    /// foreshortened to screen. No shadow component and no door: like the island yard's fuel shed, the tavern and every
    /// village house, they carry no <see cref="SpriteShadow"/>, and with no room inside they offer nothing.</item>
    /// <item>The privy is the washroom kit's own <c>Outhouse.prefab</c>, unchanged: its door opens and the player can
    /// sit in it.</item>
    /// <item>The upturned dory is the Whelps yard's <c>IslandYard_DoryKeelUp.prefab</c>, unchanged.</item>
    /// <item>The white cedar is made through <see cref="AcadianTreeCatalog.Configure"/>, the one path every St Peters
    /// tree is planted through (renderer, sorter, trunk anchor, reflection, shadow).</item>
    /// <item>The yard props are made the way the village dressing stands its roadside pieces
    /// (<see cref="StPetersVillageDressing"/>): the yard kit's pieces through <see cref="YardCatalog.Configure"/>, the
    /// wharf decor pieces as a renderer and a sorter.</item>
    /// </list>
    ///
    /// <para>A prefab that already exists is kept as it is (the scene's instances point at its file ids); delete it to
    /// rebuild it. The site Defs are rewritten from <see cref="Pieces"/> on every run.</para>
    /// </summary>
    public static class StPetersTavernStreetBuilder
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/Decor/TavernStreet";
        public const string VillagePrefabFolder = "Assets/_Project/Prefabs/Decor/Buildings/Village";
        public const string VillageSpriteFolder = "Assets/_Project/Art/Sprites/Buildings/Village";
        public const string OuthousePrefab = "Assets/_Project/Prefabs/Washrooms/Outhouse.prefab";
        public const string RegionId = "region.st_peters";
        public const int VillageFacings = 8;

        /// <summary><see cref="PieceKind.Tree"/> is a pass-4 tree (<see cref="AcadianTreeCatalog"/>); <see cref="PieceKind.Tree6"/>
        /// a pass-6 tree (<see cref="TreeKit6Plant"/>: the stepped light and a year of states).</summary>
        public enum PieceKind { Outbuilding, Privy, Boat, Tree, YardProp, DecorProp, House, Hedge, Flower, Tree6, Smokehouse, Walk }

        /// <summary>The stage-3 kinds, made from the tavern street kit (<see cref="StPetersTavernStreetKit"/>).</summary>
        public static bool IsKitKind(PieceKind k) =>
            k == PieceKind.Hedge || k == PieceKind.Flower || k == PieceKind.Smokehouse || k == PieceKind.Walk;

        /// <summary>A tree of either pass: it stands on its trunk alone, and the crown is open above.</summary>
        public static bool IsTree(PieceKind k) => k == PieceKind.Tree || k == PieceKind.Tree6;

        /// <summary>One piece: its scene name, site id, where it stands, why, and what it is made from.</summary>
        public sealed class Piece
        {
            public string Name, SiteId, Why;
            public PieceKind Kind;
            public Vector2 At;
            /// <summary>Outbuilding: the village sheet key and facing cell. Props: the kit piece key and kit dir.
            /// Tree and Tree6: the species and the variant.</summary>
            public string Key;
            public int Cell;
            /// <summary>A piece that stands an existing prefab unchanged.</summary>
            public string ExistingPrefab;
            /// <summary>The village plan's registry id, for the pieces the plan lists (the buildings and the tree).</summary>
            public string PlanId;
            /// <summary>Outbuilding: sheet columns cut off the facing's left edge, so a weed the sheet paints beside the
            /// building's west wall is not drawn where a neighbour stands (0: the facing whole).</summary>
            public int TrimLeftPx;
            /// <summary>Hedge: the kit piece of each 1 m cell, west to east (<c>EndW</c>, <c>RunEwA</c>..., <c>EndE</c>);
            /// <see cref="Key"/> is the height (<c>hedge100</c>, <c>hedge50</c>) and <see cref="At"/> the west cell's
            /// ground centre.</summary>
            public string[] Parts;

            public string PrefabPath => ExistingPrefab ?? $"{PrefabFolder}/TavernStreet_{Name}.prefab";
            public string SitePath => $"{StPetersLayerRefresh.TavernStreetFolder}/IslandYardSite_tavern_{Name}.asset";
            public bool IsBuilding => Kind == PieceKind.Outbuilding || Kind == PieceKind.Privy || Kind == PieceKind.House ||
                                      Kind == PieceKind.Smokehouse;
        }

        /// <summary>Where a piece's site stands: its spot, or for a stone walk the corner its cut sprite hangs from.</summary>
        public static Vector2 SiteAt(Piece p) =>
            p.Kind == PieceKind.Walk ? StPetersTavernStreetKit.WalkOrigin(WalkOf(p)) : p.At;

        public static StPetersTavernStreetKit.Walk WalkOf(Piece p) =>
            StPetersTavernStreetKit.Walks.Single(w => w.Name == p.Key);

        /// <summary>A hedge cell's ground centre: the run's west cell plus a metre a cell.</summary>
        public static Vector2 HedgeCell(Piece p, int i) => p.At + new Vector2(i * HedgeCellMetres, 0f);

        /// <summary>A hedge cell's length along its run (the kit's 32 px ground cell), m.</summary>
        public const float HedgeCellMetres = 1f;

        /// <summary>The stage-1 pieces. Spots are the tavern-quarter study's (2026-12-15) except where noted.</summary>
        public static readonly Piece[] Pieces =
        {
            new Piece { Name = "woodshed", SiteId = "yardsite.st_peters_tavern_woodshed", Kind = PieceKind.Outbuilding,
                Key = "ginnyWoodshed", Cell = 2, At = new Vector2(-17.3f, 7.6f), PlanId = "building.stp_tavern_woodshed",
                // The sheet paints a grass tuft 3.2 m west of the shed's centre, half-way up its side (columns 38-48 of
                // the d2 cell). Basil's house stands 0.5 m off that side and sorts behind the shed, so the tuft drew on
                // his roof's east eave. Columns 0-48 hold nothing else: the roof begins at column 49.
                TrimLeftPx = 49,
                Why = "West of the tavern, side-on to the road with its door to the east, toward the tavern's west gable: " +
                      "the tavern's woodshed. 0.9 m east of the study's spot (-18.2, 7.6): broadside its footprint is " +
                      "5.55 m across, and at the study's spot its west wall stood 0.4 m inside the ground kept for a " +
                      "later white gable house at (-24, 8.6). Here it keeps 0.5 m from that ground and 1.25 m from the " +
                      "tavern's west wall." },
            new Piece { Name = "privy", SiteId = "yardsite.st_peters_tavern_privy", Kind = PieceKind.Privy,
                ExistingPrefab = OuthousePrefab, At = new Vector2(-15.2f, 10.6f), PlanId = "building.stp_tavern_privy",
                Why = "Behind the woodshed, off the tavern's north-west corner, its door to the south: the tavern's " +
                      "privy. West of the strip north of the tavern that is kept empty for a later widening." },
            new Piece { Name = "net_loft", SiteId = "yardsite.st_peters_tavern_net_loft", Kind = PieceKind.Outbuilding,
                Key = "stPetersNetLoft", Cell = 4, At = new Vector2(-30f, 8f), PlanId = "building.stp_net_loft",
                Why = "At the west end of the street, gable and door to the road: a net loft above the flake meadow. " +
                      "0.5 m west of the ground kept for the later white gable house. Its door is drawn shut and " +
                      "offers nothing, as the St Peters net shed's and the island yard's fuel shed's do (solid walls, " +
                      "no way in yet); the ground before it is kept clear for when it opens." },
            new Piece { Name = "white_cedar", SiteId = "yardsite.st_peters_tavern_white_cedar", Kind = PieceKind.Tree,
                Key = "WhiteCedar", Cell = 2, At = new Vector2(-13.9f, 8.2f), PlanId = "tree.stp_vl_tavern_cedar_01",
                Why = "In the 1.25 m gap between the woodshed and the tavern's west wall, its foot behind both front " +
                      "lines: each wall draws over its own edge of the crown, so the tree shows only in the gap and " +
                      "above the roofs, hiding neither wall nor door. Moved from the study's (-16.3, 5.4), where it " +
                      "stood in front of the woodshed and hid a third of it." },
            new Piece { Name = "upturned_dory", SiteId = "yardsite.st_peters_tavern_upturned_dory", Kind = PieceKind.Boat,
                ExistingPrefab = "Assets/_Project/Prefabs/Decor/IslandYard/IslandYard_DoryKeelUp.prefab",
                At = new Vector2(-21.3f, -1.6f),
                Why = "South of the road, opposite the woodshed: a dory turned over on her cribs on the meadow." },
            new Piece { Name = "planter_door", SiteId = "yardsite.st_peters_tavern_planter_door", Kind = PieceKind.YardProp,
                Key = "barrelPlanter", Cell = 4, At = new Vector2(-8.9f, 5.45f),
                Why = "Against the tavern's front wall, west of the door step." },
            new Piece { Name = "planter_corner", SiteId = "yardsite.st_peters_tavern_planter_corner", Kind = PieceKind.YardProp,
                Key = "barrelPlanter", Cell = 4, At = new Vector2(-14f, 5.4f),
                Why = "At the tavern's south-west corner." },
            new Piece { Name = "menu_board", SiteId = "yardsite.st_peters_tavern_menu_board", Kind = PieceKind.DecorProp,
                Key = "chalkSign", Cell = 4, At = new Vector2(-9.9f, 5.35f),
                Why = "The tavern's chalk board, against the front wall west of the door." },
            new Piece { Name = StPetersBasilHouse.Name, SiteId = "yardsite.st_peters_tavern_basil_house", Kind = PieceKind.House,
                Key = StPetersBasilHouse.ShellKey, At = StPetersBasilHouse.Site, PlanId = "building.stp_basil_house",
                Why = "Stage 2 (owner 2026-12-15): Basil Samson's own house, on the ground stage 1 kept for it between the " +
                      "net loft and the woodshed, its door to the road. The white gable's shell and rooms; he moved out of " +
                      "the sage cottage, which Junior keeps." },
            new Piece { Name = "basil_anchor", SiteId = "yardsite.st_peters_tavern_basil_anchor", Kind = PieceKind.YardProp,
                Key = "anchorSet", Cell = 4, At = new Vector2(-14.9f, 4.1f),
                Why = "A boat man's sign on the road: an old anchor set in the open grass between Basil's house and the " +
                      "tavern, clear of his porch (round 2: it crowded the porch's west rail at (-26.2, 5.2))." },
            new Piece { Name = "basil_sawhorses", SiteId = "yardsite.st_peters_tavern_basil_sawhorses", Kind = PieceKind.YardProp,
                Key = "sawhorses", Cell = 4, At = new Vector2(-17.2f, 4.1f),
                Why = "Sawhorses on the open grass by the road before the woodshed, where Basil trims a plank for a dory " +
                      "he is mending (round 2: against his porch at (-21.9, 5.0) they read as a table on it)." },
            new Piece { Name = "woodpile", SiteId = "yardsite.st_peters_tavern_woodpile", Kind = PieceKind.DecorProp,
                Key = "woodStack", Cell = 4, At = new Vector2(-19f, 5.75f),
                Why = "Split wood stacked against the woodshed's front wall. Moved from the study's (-14.4, 9.4), which " +
                      "stood in front of the privy's door." },

            // ---- stage 3 (owner 2026-12-16): the tavern street kit ----
            // Round 3 left the tavern without a stone walk: the road reaches within half a metre of its step, and a walk
            // cut to the road's edge, behind the old flat slab, was a scrap of stones with a grass hole.
            new Piece { Name = "walk_basil", SiteId = "yardsite.st_peters_tavern_walk_basil", Kind = PieceKind.Walk,
                Key = "basil",
                Why = "Stage 3: a stone walk from the foot of Basil's porch steps down to the road, on his house walk." },
            // Round 2: the tavern's 50 cm hedge is left out. The lawn's road side runs on the slant the road climbs,
            // the kit's runs are east-west, and between the corner planter, the farm stand and the walk there is no
            // straight 4 m of lawn by the road; a two-cell clump there read as a stray bush.
            new Piece { Name = "hedge_road_w", SiteId = "yardsite.st_peters_tavern_hedge_road_w", Kind = PieceKind.Hedge,
                Key = "hedge100", Parts = new[] { "EndW", "RunEwA", "EndE" }, At = new Vector2(-27.35f, 3.65f),
                Why = "Stage 3: a 1 m hedge along the road's north edge before Basil's house, from his walk west to just " +
                      "short of the fish flake's legs (round 2: three cells, as long as the walk and the flake allow)." },
            new Piece { Name = "hedge_road_e", SiteId = "yardsite.st_peters_tavern_hedge_road_e", Kind = PieceKind.Hedge,
                Key = "hedge100", Parts = new[] { "EndW", "RunEwA", "RunEwB", "EndE" }, At = new Vector2(-22.75f, 3.65f),
                Why = "Stage 3: a 1 m hedge along the road's north edge from Basil's walk east to just short of the scrub " +
                      "at the road verge (round 2: four cells, the wayside bench moved to its road side); open from the " +
                      "scrub east, so the woodshed's front, the sawhorses and the anchor are reached from the road." },
            new Piece { Name = "flower_bed_wall", SiteId = "yardsite.st_peters_tavern_flower_bed_wall", Kind = PieceKind.Flower,
                Key = "flowerBedWall", At = new Vector2(-12.2f, 5.5f),
                Why = "Stage 3: a 2 m flower bed against the tavern's front wall west of the door." },
            new Piece { Name = "flowers_basil_w", SiteId = "yardsite.st_peters_tavern_flowers_basil_w", Kind = PieceKind.Flower,
                Key = "flowerClumpDaisy", At = new Vector2(-25.5f, 4.6f),
                Why = "Stage 3: daisies at the foot of Basil's porch, west of his steps." },
            new Piece { Name = "flowers_basil_e", SiteId = "yardsite.st_peters_tavern_flowers_basil_e", Kind = PieceKind.Flower,
                Key = "flowerClumpLupin", At = new Vector2(-21.0f, 4.75f),
                Why = "Stage 3: lupins at his house's south-east corner, behind the hedge's west end." },
            new Piece { Name = "old_apple", SiteId = "yardsite.st_peters_tavern_old_apple", Kind = PieceKind.Tree6,
                Key = "AppleTree", Cell = 1, At = new Vector2(-27.6f, -2.7f), PlanId = "tree.stp_vl_tavern_apple_01",
                Why = "An old dooryard apple on the meadow south of the road, opposite Basil's house: the pass-6 tree " +
                      "(its open, crooked variant), in blossom, leaf, fruit and autumn at their dates. It replaces the " +
                      "street kit's apple, 1.2 m further west, so its wide crown clears the upturned dory; its midday shadow " +
                      "reaches the road's south edge; its trunk stands on the grass north of the marsh's reeds." },
            new Piece { Name = "smokehouse", SiteId = "yardsite.st_peters_tavern_smokehouse", Kind = PieceKind.Smokehouse,
                Key = "smokehouse", At = new Vector2(-15.6f, -3.2f),
                Why = "Stage 3: a smokehouse on the meadow south of the road, east of the upturned dory, its back to the " +
                      "road and its door to the south, kept clear. Solid, no way in. Its roof stays below the road, so " +
                      "nobody on the road walks behind it." },
            new Piece { Name = "flowers_smoke_w", SiteId = "yardsite.st_peters_tavern_flowers_smoke_w", Kind = PieceKind.Flower,
                Key = "flowerClumpRose", At = new Vector2(-17.9f, -3.35f),
                Why = "Stage 3: a rose at the smokehouse's south-west corner." },
            new Piece { Name = "flowers_smoke_e", SiteId = "yardsite.st_peters_tavern_flowers_smoke_e", Kind = PieceKind.Flower,
                Key = "flowerClumpLupin", At = new Vector2(-13.3f, -3.35f),
                Why = "Stage 3: lupins at the smokehouse's south-east corner." },
            new Piece { Name = "walk_tavern", SiteId = "yardsite.st_peters_tavern_walk_tavern", Kind = PieceKind.Walk,
                Key = "tavern",
                Why = "A short stone landing from under the tavern's planked step down to the road (2026-12-20), Basil's " +
                      "walk's tile: the step no longer stands on bare grass apart from the road it is reached from." },
        };

        public static Piece Find(string name) => Pieces.Single(p => p.Name == name);

        /// <summary>The kit sidecar beside a village sheet: its footprint across the door wall and along the ridge, m.</summary>
        public static Vector2 VillageFootprint(string key)
        {
            string json = File.ReadAllText($"{VillageSpriteFolder}/Village_{key}.json");
            float Read(string field)
            {
                int at = json.IndexOf("\"" + field + "\"", StringComparison.Ordinal);
                if (at < 0) throw new InvalidOperationException($"Village_{key}.json has no {field}.");
                int colon = json.IndexOf(':', at), end = json.IndexOfAny(new[] { ',', '\n', '}' }, colon);
                return float.Parse(json.Substring(colon + 1, end - colon - 1).Trim(), System.Globalization.CultureInfo.InvariantCulture);
            }
            return new Vector2(Read("footprintWd"), Read("footprintLn"));
        }

        /// <summary>An outbuilding's ground footprint on screen, centred on its pivot: the door wall's width across
        /// the screen when the door faces the camera or away (cells 0 and 4), the ridge across it side-on (2 and 6),
        /// each foreshortened north-south. Diagonal cells are refused: their footprint is a parallelogram.</summary>
        public static Vector2[] FootprintScreen(string key, int cell)
        {
            if (cell < 0 || cell >= VillageFacings || cell % 2 != 0)
                throw new InvalidOperationException($"{key}: facing cell {cell} is not one of 0, 2, 4, 6.");
            Vector2 f = VillageFootprint(key);
            bool sideOn = cell == 2 || cell == 6;
            float hx = (sideOn ? f.y : f.x) * 0.5f;
            float hy = (sideOn ? f.x : f.y) * 0.5f * SpriteLightMath.GroundDepthScale;
            hx = (float)Math.Round(hx, 3); hy = (float)Math.Round(hy, 3);
            return new[] { new Vector2(-hx, -hy), new Vector2(hx, -hy), new Vector2(hx, hy), new Vector2(-hx, hy) };
        }

        /// <summary>Where a trimmed facing is kept: a Sprite asset over the same sheet texture.</summary>
        public const string TrimmedSpriteFolder = VillageSpriteFolder + "/Trimmed";

        /// <summary>The sprite a piece draws: its village facing, or that facing with <see cref="Piece.TrimLeftPx"/>
        /// columns cut off its left edge. The cut keeps the sheet, the pixels per unit and the world position of every
        /// pixel kept (the pivot moves with the cut), so the building stands exactly where its facing would.</summary>
        public static Sprite FacingSprite(Piece p)
        {
            Sprite whole = VillageFacing(p.Key, p.Cell);
            if (p.TrimLeftPx <= 0) return whole;
            string path = $"{TrimmedSpriteFolder}/Village_{p.Key}_d{p.Cell}_trimL{p.TrimLeftPx}.asset";
            var trimmed = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (trimmed != null) return trimmed;
            Rect r = whole.rect;
            if (p.TrimLeftPx >= r.width) throw new InvalidOperationException($"{p.Name}: a trim of {p.TrimLeftPx} px leaves nothing.");
            var cut = new Rect(r.x + p.TrimLeftPx, r.y, r.width - p.TrimLeftPx, r.height);
            var pivot = new Vector2((whole.pivot.x - p.TrimLeftPx) / cut.width, whole.pivot.y / cut.height);
            trimmed = Sprite.Create(whole.texture, cut, pivot, whole.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            trimmed.name = System.IO.Path.GetFileNameWithoutExtension(path);
            EnsureFolder(TrimmedSpriteFolder);
            AssetDatabase.CreateAsset(trimmed, path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Sprite VillageFacing(string key, int cell) =>
            AssetDatabase.LoadAllAssetsAtPath($"{VillageSpriteFolder}/Village_{key}.png").OfType<Sprite>()
                .SingleOrDefault(s => s.name == $"Village_{key}_d{cell}")
            ?? throw new InvalidOperationException($"no Village_{key}_d{cell} in Village_{key}.png.");

        [MenuItem("Hidden Harbours/World/St Peters/Build the Tavern Street Prefabs and Sites")]
        static void BuildMenu() => Build();

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernStreetBuilder.BuildBatch</c>.</summary>
        public static void BuildBatch()
        {
            bool ok;
            try { Build(); ok = true; }
            catch (Exception e) { Debug.LogError("[TavernStreetBuilder] FAILED: " + e); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void Build()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(StPetersLayerRefresh.TavernStreetFolder);
            foreach (string line in StPetersTavernStreetKit.Import()) Debug.Log("[TavernStreetBuilder] kit: " + line);
            foreach (Piece p in Pieces)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.PrefabPath);
                if (prefab == null)
                {
                    if (p.ExistingPrefab != null) throw new InvalidOperationException("no prefab at " + p.ExistingPrefab);
                    prefab = Save(MakePiece(p), p.PrefabPath);
                    Debug.Log($"[TavernStreetBuilder] built {p.PrefabPath}");
                }
                else if (p.Kind == PieceKind.Outbuilding && prefab.GetComponent<SpriteRenderer>().sprite != FacingSprite(p))
                {
                    // Kept prefab, new facing (a trim): edited in place, so its guid and the scene's instance stand.
                    GameObject contents = PrefabUtility.LoadPrefabContents(p.PrefabPath);
                    try
                    {
                        contents.GetComponent<SpriteRenderer>().sprite = FacingSprite(p);
                        PrefabUtility.SaveAsPrefabAsset(contents, p.PrefabPath);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(contents); }
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.PrefabPath);
                    Debug.Log($"[TavernStreetBuilder] re-faced {p.PrefabPath}");
                }
                else if (p.Kind == PieceKind.Hedge && !HasCells(prefab, p))
                {
                    // Kept prefab, new run of cells: written over in place, so its guid and the scene's instance stand.
                    prefab = Save(MakePiece(p), p.PrefabPath);
                    Debug.Log($"[TavernStreetBuilder] re-ran {p.PrefabPath}: {string.Join(", ", p.Parts)}");
                }
                var site = AssetDatabase.LoadAssetAtPath<IslandYardSiteDef>(p.SitePath);
                if (site == null)
                {
                    site = ScriptableObject.CreateInstance<IslandYardSiteDef>();
                    AssetDatabase.CreateAsset(site, p.SitePath);
                }
                site.Id = p.SiteId;
                site.RegionId = RegionId;
                site.SceneName = p.Name;
                site.Prefab = prefab;
                site.Position = SiteAt(p);
                site.Why = p.Why;
                EditorUtility.SetDirty(site);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[TavernStreetBuilder] {Pieces.Length} pieces: prefabs under {PrefabFolder}, sites under {StPetersLayerRefresh.TavernStreetFolder}.");
        }

        /// <summary>The piece's GameObject, made the way its neighbours are (see the class remarks).</summary>
        static GameObject MakePiece(Piece p)
        {
            string name = "TavernStreet_" + p.Name;
            switch (p.Kind)
            {
                case PieceKind.Outbuilding:
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{VillagePrefabFolder}/Village_{p.Key}.prefab")
                                 ?? throw new InvalidOperationException($"no Village_{p.Key}.prefab");
                    var go = (GameObject)UnityEngine.Object.Instantiate(source);
                    go.name = name;
                    var sr = go.GetComponent<SpriteRenderer>();
                    sr.sprite = FacingSprite(p);
                    if (go.GetComponent<YSortSprite>() == null) throw new InvalidOperationException($"Village_{p.Key} has no sorter.");
                    var poly = go.AddComponent<PolygonCollider2D>();
                    poly.pathCount = 1;
                    poly.SetPath(0, FootprintScreen(p.Key, p.Cell));
                    return go;
                }
                case PieceKind.House:
                    return StPetersBasilHouse.Build(name);
                case PieceKind.Tree:
                {
                    var placement = AcadianTreeCatalog.Scan().FirstOrDefault(x => x.Species == p.Key);
                    if (!placement.IsValid) throw new InvalidOperationException($"no {p.Key} in the tree contract.");
                    Sprite sprite = AcadianTreeCatalog.LoadVariant(placement, p.Cell)
                                    ?? throw new InvalidOperationException($"no {p.Key} variant {p.Cell}.");
                    var go = new GameObject(name);
                    AcadianTreeCatalog.Configure(go, placement, sprite, AcadianTreeCatalog.LoadMaterial());
                    return go;
                }
                case PieceKind.YardProp:
                case PieceKind.DecorProp:
                {
                    var piece = new VillagePiece
                    {
                        Id = "prop.stp_vl_tavern_" + p.Name, Kit = p.Kind == PieceKind.YardProp ? "yardIso" : NineMileCreekDressing.DecorFamily,
                        Piece = p.Key, Position = p.At, Dir = p.Cell, OptionsJson = "{}", MetadataJson = "{}",
                    };
                    StPetersVillageDressing.Row row = StPetersVillageDressing.Resolve("tavern_street", piece, false);
                    Sprite sprite = StPetersVillageDressing.SpriteFor(row)
                                    ?? throw new InvalidOperationException($"no art for {p.Key} dir {p.Cell}.");
                    var go = new GameObject(name);
                    if (row.Kit == "yardIso") YardCatalog.Configure(go, YardCatalog.Find(row.Key), sprite);
                    else
                    {
                        go.AddComponent<SpriteRenderer>().sprite = sprite;
                        go.AddComponent<YSortSprite>();
                    }
                    return go;
                }
                case PieceKind.Hedge:
                {
                    // One sorter per 1 m cell (the kit: "pivot at the cell ground centre, sort there"), and one solid
                    // band along the whole run at the kit's thickness, so nobody walks through it.
                    var go = new GameObject(name);
                    float thick = 0f;
                    for (int i = 0; i < p.Parts.Length; i++)
                    {
                        PropPieceDef def = StPetersTavernStreetKit.Def(p.Key + p.Parts[i]);
                        thick = Mathf.Max(thick, def.RunColliderThicknessMetres);
                        var cell = new GameObject($"cell_{i}_{p.Parts[i]}");
                        cell.transform.SetParent(go.transform, false);
                        cell.transform.localPosition = new Vector3(i * HedgeCellMetres, 0f, 0f);
                        Foliage(cell, def.Sprites[0], def.CastsShadow);
                    }
                    float hx = (float)Math.Round(HedgeCellMetres * 0.5f, 3), x1 = (p.Parts.Length - 1) * HedgeCellMetres + hx;
                    float hy = (float)Math.Round(thick * 0.5f * SpriteLightMath.GroundDepthScale, 3);
                    var poly = go.AddComponent<PolygonCollider2D>();
                    poly.pathCount = 1;
                    poly.SetPath(0, new[] { new Vector2(-hx, -hy), new Vector2(x1, -hy), new Vector2(x1, hy), new Vector2(-hx, hy) });
                    return go;
                }
                case PieceKind.Flower:
                {
                    PropPieceDef def = StPetersTavernStreetKit.Def(p.Key);
                    var go = new GameObject(name);
                    Foliage(go, def.Sprites[0], def.CastsShadow);
                    return go;
                }
                case PieceKind.Tree6:
                {
                    // The pass-6 tree: its species Def and baked sheets, the stepped material, the season driver's
                    // renderer, the tree class's sun shadow and a trunk-sized collider (TreeKit6Plant).
                    TreeSpeciesDef def = TreeKit6Catalog.LoadDefs().SingleOrDefault(d => d.SpeciesKey == p.Key)
                                         ?? throw new InvalidOperationException($"no pass-6 Def for {p.Key}.");
                    var go = new GameObject(name);
                    TreeKit6Plant.Configure(go, def, p.Cell);
                    return go;
                }
                case PieceKind.Smokehouse:
                {
                    // A building like the woodshed beside it: the default sprite material, a sorter at its front wall's
                    // foot, one solid footprint, no shadow and no door.
                    PropPieceDef def = StPetersTavernStreetKit.Def(p.Key);
                    var go = new GameObject(name);
                    go.AddComponent<SpriteRenderer>().sprite = def.Sprites[0];
                    go.AddComponent<YSortSprite>();
                    var poly = go.AddComponent<PolygonCollider2D>();
                    poly.pathCount = def.Colliders.Length;
                    for (int i = 0; i < def.Colliders.Length; i++) poly.SetPath(i, def.Colliders[i].Points);
                    return go;
                }
                case PieceKind.Walk:
                {
                    // Flat on the ground under every figure, as the key scenes' floor pads are: no sorter, no shadow.
                    PropPieceDef def = StPetersTavernStreetKit.Def(WalkOf(p).Stem);
                    var go = new GameObject(name);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = def.Sprites[0];
                    sr.sortingOrder = HiddenHarbours.Core.SortingBands.DecorFloor;
                    return go;
                }
                default:
                    throw new InvalidOperationException($"{p.Name} stands an existing prefab; nothing to build.");
            }
        }

        /// <summary>A kit plant: the island shrubs' lit material (it draws the player through it), a sorter at its
        /// foot and, when its Def says so, the shrubs' shadow.</summary>
        static void Foliage(GameObject go, Sprite sprite, bool casts)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(StPetersWoodsPlanter.LitShrubMaterialPath)
                                ?? throw new InvalidOperationException("no " + StPetersWoodsPlanter.LitShrubMaterialPath);
            go.AddComponent<YSortSprite>();
            if (casts) go.AddComponent<SpriteShadow>();
        }

        /// <summary>True when a hedge prefab holds exactly the piece's cells, in order.</summary>
        static bool HasCells(GameObject prefab, Piece p)
        {
            Transform t = prefab.transform;
            if (t.childCount != p.Parts.Length) return false;
            for (int i = 0; i < p.Parts.Length; i++)
                if (t.GetChild(i).name != $"cell_{i}_{p.Parts[i]}") return false;
            return true;
        }

        static GameObject Save(GameObject go, string path)
        {
            go.transform.position = Vector3.zero;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path, out bool ok);
            UnityEngine.Object.DestroyImmediate(go);
            if (!ok || saved == null) throw new InvalidOperationException("could not save " + path);
            return saved;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
#endif
