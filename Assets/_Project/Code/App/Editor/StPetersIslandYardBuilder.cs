#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The island yards, made into game content</b>: the henhouse and run with its four hens, the fuel shed and
    /// the kitchen garden bed, from the drawn pieces in <c>docs/art/island-yards</c>. Writes three prefabs, the
    /// flock, the garden's art and bed Defs, and the three site Defs the layer refresh places. Idempotent: it
    /// updates what exists in place (GUIDs kept) and a second run writes the same assets.
    ///
    /// <para><b>Everything is read off the art's sidecars</b>: pivots are in the sprites' import settings,
    /// collider footprints and sort lines come from each piece's <c>gameplay.json</c>, and the hens' walkable
    /// rectangle is derived from the run's wire and sort lines. A sidecar's ground footprint is in plan metres
    /// (+n north); on screen a metre north is <c>sin(40 degrees)</c> units up, the kit's camera.</para>
    /// </summary>
    public static class StPetersIslandYardBuilder
    {
        public const string SidecarFolder = "docs/art/island-yards/gameplay";
        public const string PieceSprites = "Assets/_Project/Art/Sprites/StPeters/Yards";
        public const string HenSprites = "Assets/_Project/Art/Sprites/Creatures";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Decor/IslandYard";
        public const string DataFolder = "Assets/_Project/Data/Regions/StPetersIslandYard";

        public const string HenYardPrefab = PrefabFolder + "/IslandYard_HenYard.prefab";
        public const string FuelShedPrefab = PrefabFolder + "/IslandYard_FuelShed.prefab";
        public const string GardenPrefab = PrefabFolder + "/IslandYard_KitchenGarden.prefab";

        public const string FlockPath = DataFolder + "/HenFlock_st_peters_ginny.asset";
        public const string GardenArtPath = DataFolder + "/GardenBedArt_island_bed.asset";
        public const string GardenBedPath = DataFolder + "/GardenBed_ginny_kitchen.asset";
        public const string HenSitePath = DataFolder + "/IslandYardSite_henhouse.asset";
        public const string FuelSitePath = DataFolder + "/IslandYardSite_fuel_shed.asset";
        public const string GardenSitePath = DataFolder + "/IslandYardSite_kitchen_garden.asset";

        public const string RegionId = "region.st_peters";

        /// <summary>The kit's camera elevation (the shore and yard kits' one camera).</summary>
        public const float ElevationDeg = 40f;
        public static float NorthToScreen => Mathf.Sin(ElevationDeg * Mathf.Deg2Rad);

        /// <summary>How far a hen's feet stay inside each sort line: more than one sorting step
        /// (1 / <see cref="SortingBands.OrdersPerMetre"/> = 0.25 units), so rounding can never tie her with the wire.</summary>
        public const float SortClearanceUnits = 0.3f;

        /// <summary>Half a hen's drawn length side on (about 15 px at 32 px a metre), kept off the side wires.</summary>
        public const float HenHalfLengthUnits = 0.24f;

        /// <summary>The coop's place in the run's frame, plan metres (the import list: the run's north-west corner).</summary>
        public static readonly Vector2 CoopInRunPlan = new Vector2(-0.95f, 0.75f);

        static readonly string[] Plumages = { "red", "white", "black", "buff" };
        static readonly string[] Crops = { "potato", "carrot", "cabbage" };

        // ---- the sites (world units in StPeters.unity; see each Why) ----

        public static readonly Vector2 HenhouseAt = new Vector2(82f, 15f);
        public static readonly Vector2 FuelShedAt = new Vector2(180.5f, 4.2f);
        public static readonly Vector2 GardenAt = new Vector2(83.6f, 18.64f);

        const string HenWhy = "In Aunt Ginny's yard, on the dug ground just south and west of her kitchen garden: the " +
            "hens are kept by the vegetable bed, as a working island household does, out of the lane to her porch. " +
            "The run's whole footprint is clear of colliders, props and the meadow's planted flowers (the first " +
            "site, east of her fence, had 39 meadow plants inside the run).";
        const string FuelWhy = "By the landing, on the mown grass north of the road where it reaches the wharf head, " +
            "between the road and the end of the cannery trolley line: fuel for the boats is kept near the wharf " +
            "and away from houses. Its open front faces the road about a metre back from its edge. Clear of the " +
            "rails, the net shed, the bait store and the meadow's planted flowers.";
        const string GardenWhy = "The kitchen garden plot beside Aunt Ginny's cottage, on the dug ground just south of " +
            "her yard fence: its west edge at x 81.6 and its north edge at y 19.6, 4 m wide by 3 m deep.";

        [MenuItem("Hidden Harbours/World/Island Yard/Build the Island Yard Prefabs and Data")]
        static void BuildMenu() => Build();

        /// <summary>For <c>-executeMethod</c>.</summary>
        public static void BuildBatch()
        {
            bool ok;
            try { Build(); ok = true; }
            catch (Exception e) { Debug.LogError("[IslandYardBuilder] FAILED: " + e); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void Build()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(DataFolder);

            GardenBedArtDef art = BuildGardenArt();
            GardenBedDef bed = BuildGardenBed(art);
            HenFlockDef flock = BuildFlock();

            GameObject henYard = BuildHenYardPrefab(flock);
            GameObject fuel = BuildSinglePrefab(FuelShedPrefab, "IslandYard_FuelShed", "IslandYard_fuelShed", null);
            GameObject garden = BuildSinglePrefab(GardenPrefab, "IslandYard_KitchenGarden", "IslandYard_garden_bare", bed);

            Site(HenSitePath, "yardsite.st_peters_henhouse", "henhouse", henYard, HenhouseAt, HenWhy);
            Site(FuelSitePath, "yardsite.st_peters_fuel_shed", "fuel_shed", fuel, FuelShedAt, FuelWhy);
            Site(GardenSitePath, "yardsite.st_peters_kitchen_garden", "kitchen_garden", garden, GardenAt, GardenWhy);
            AssetDatabase.SaveAssets();
            Debug.Log("[IslandYardBuilder] built the island yard prefabs and data.");
        }

        // =====================================================================================
        //  sidecars
        // =====================================================================================

        [Serializable] sealed class Sidecar { public SidecarSprite sprite; public SidecarCollider[] colliders; public SidecarSort sort; public SidecarStation[] stations; }
        [Serializable] sealed class SidecarSprite { public string file; public int w, h; }
        [Serializable] sealed class SidecarCollider { public string type; public string blocks; public bool gate; }
        [Serializable] sealed class SidecarSort { public float southEdgeM; public float pivotYOffsetUnits; }
        [Serializable] sealed class SidecarStation { public string id; public string verb; }

        /// <summary>A piece's sidecar: the parts JsonUtility reads, plus the collider points it cannot (nested arrays).</summary>
        public sealed class Piece
        {
            public string Key;
            public float SortOffset;
            public List<Vector2[]> FootprintsPlan = new List<Vector2[]>();
            public Dictionary<string, Vector2> StandsPlan = new Dictionary<string, Vector2>();
        }

        public static Piece ReadPiece(string key)
        {
            string path = Path.Combine(SidecarFolder, key + ".gameplay.json");
            if (!File.Exists(path)) throw new InvalidOperationException("no sidecar " + path);
            string json = File.ReadAllText(path);
            var s = JsonUtility.FromJson<Sidecar>(json);
            var piece = new Piece { Key = key, SortOffset = s.sort.pivotYOffsetUnits };
            piece.FootprintsPlan.AddRange(ReadPointLists(json, "\"pts\""));
            foreach (var kv in ReadStands(json)) piece.StandsPlan[kv.Key] = kv.Value;
            return piece;
        }

        /// <summary>Every <c>"pts": [[e, n], ...]</c> list in order.</summary>
        static IEnumerable<Vector2[]> ReadPointLists(string json, string key)
        {
            int at = 0;
            while ((at = json.IndexOf(key, at, StringComparison.Ordinal)) >= 0)
            {
                int open = json.IndexOf('[', at);
                int depth = 0, end = open;
                for (; end < json.Length; end++)
                {
                    if (json[end] == '[') depth++;
                    else if (json[end] == ']' && --depth == 0) break;
                }
                yield return Pairs(json.Substring(open + 1, end - open - 1)).ToArray();
                at = end;
            }
        }

        /// <summary>Each station's id and its stand point (plan metres).</summary>
        static IEnumerable<KeyValuePair<string, Vector2>> ReadStands(string json)
        {
            int at = 0;
            while ((at = json.IndexOf("\"id\":", at, StringComparison.Ordinal)) >= 0)
            {
                int q1 = json.IndexOf('"', at + 5), q2 = json.IndexOf('"', q1 + 1);
                string id = json.Substring(q1 + 1, q2 - q1 - 1);
                int stand = json.IndexOf("\"stand\"", q2, StringComparison.Ordinal);
                int nextId = json.IndexOf("\"id\":", q2, StringComparison.Ordinal);
                if (stand < 0 || (nextId >= 0 && stand > nextId)) { at = q2; continue; }
                int open = json.IndexOf('[', stand), close = json.IndexOf(']', open);
                Vector2 p = Pairs("[" + json.Substring(open + 1, close - open - 1) + "]").First();
                yield return new KeyValuePair<string, Vector2>(id, p);
                at = close;
            }
        }

        static IEnumerable<Vector2> Pairs(string inner)
        {
            int at = 0;
            while ((at = inner.IndexOf('[', at)) >= 0)
            {
                int close = inner.IndexOf(']', at);
                string[] n = inner.Substring(at + 1, close - at - 1).Split(',');
                yield return new Vector2(float.Parse(n[0].Trim(), CultureInfo.InvariantCulture),
                                         float.Parse(n[1].Trim(), CultureInfo.InvariantCulture));
                at = close + 1;
            }
        }

        /// <summary>Plan metres (e, n) to the run's or piece's local screen units.</summary>
        public static Vector2 ToScreen(Vector2 plan) => new Vector2(plan.x, plan.y * NorthToScreen);

        // =====================================================================================
        //  data
        // =====================================================================================

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Sprite PieceSprite(string name)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(PieceSprites + "/" + name + ".png").OfType<Sprite>().FirstOrDefault();
            if (sprite == null) throw new InvalidOperationException("no sprite " + name);
            return sprite;
        }

        static GardenBedArtDef BuildGardenArt()
        {
            var art = LoadOrCreate<GardenBedArtDef>(GardenArtPath);
            art.Id = "gardenart.island_bed";
            art.Bare = PieceSprite("IslandYard_garden_bare");
            art.Crops = Crops.Select(c => new GardenBedCropArt
            {
                CropId = "crop." + c,
                Seedlings = PieceSprite("IslandYard_garden_" + c + "_seedlings"),
                Grown = PieceSprite("IslandYard_garden_" + c + "_grown"),
                Ready = PieceSprite("IslandYard_garden_" + c + "_ready"),
            }).ToArray();
            EditorUtility.SetDirty(art);
            return art;
        }

        /// <summary>
        /// Ginny's bed shows her potatoes sprouting. The game starts on High Summer 1; her plot's first year
        /// sows <c>crop.potato</c> (its rotation's first entry), planted Early Spring 15-28 and 42 days to
        /// mature, so on the first morning the rows are just planted or just showing green, depending on the
        /// seeded sowing day (about 4 worlds in 10 have them green). The bed shows the green rows, the one of the
        /// two with a picture of its own; <c>GardenBedTests</c> checks it against the farm model.
        /// </summary>
        static GardenBedDef BuildGardenBed(GardenBedArtDef art)
        {
            var bed = LoadOrCreate<GardenBedDef>(GardenBedPath);
            bed.Id = "gardenbed.st_peters_ginny_kitchen";
            bed.RegionId = RegionId;
            bed.PlotId = "plot.ginny_kitchen";
            bed.ShownCropId = "crop.potato";
            bed.ShownStage = FarmStage.Sprouting;
            bed.Art = art;
            EditorUtility.SetDirty(bed);
            return bed;
        }

        static HenFlockDef BuildFlock()
        {
            var flock = LoadOrCreate<HenFlockDef>(FlockPath);
            flock.Id = "henflock.st_peters_ginny";
            flock.RegionId = RegionId;
            flock.Hens = Plumages.Select(p =>
            {
                string path = HenSprites + "/Hen_" + p + ".png";
                var byName = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
                var cells = new Sprite[HenSchedule.CellsPerSheet];
                string[] anims = { "stand", "stand", "peck", "peck", "peck", "peck", "walk", "walk", "walk", "walk" };
                int[] frames = { 0, 1, 0, 1, 2, 3, 0, 1, 2, 3 };
                for (int row = 0; row < HenSchedule.SheetRows; row++)
                    for (int col = 0; col < HenSchedule.SheetColumns; col++)
                    {
                        string name = "hen_" + anims[col] + "_" + frames[col] + "_d" + row;
                        if (!byName.TryGetValue(name, out Sprite s)) throw new InvalidOperationException(path + " has no " + name);
                        cells[row * HenSchedule.SheetColumns + col] = s;
                    }
                return new HenEntry { Id = p, Plumage = p, Cells = cells };
            }).ToArray();

            // The walkable rectangle, derived: inside the side wires by half a hen, and at least one sorting step
            // inside the front wire's sort line and the coop's.
            Piece back = ReadPiece("IslandYard_henRunBack"), front = ReadPiece("IslandYard_henRunFront"), coop = ReadPiece("IslandYard_henHouse");
            float innerWire = back.FootprintsPlan.Where(f => f.Max(p => p.y) - f.Min(p => p.y) > 1f)
                .Min(f => f.Min(p => Mathf.Abs(p.x)));
            Vector2 coopAt = ToScreen(CoopInRunPlan);
            float xMax = innerWire - HenHalfLengthUnits;
            float yMin = front.SortOffset + SortClearanceUnits;
            float yMax = coopAt.y + coop.SortOffset - SortClearanceUnits;
            flock.Walkable = Rect.MinMaxRect(Round(-xMax), Round(yMin), Round(xMax), Round(yMax));
            Vector2 pop = coopAt + ToScreen(coop.StandsPlan["popHole"]);
            flock.PopHole = new Vector2(Round(pop.x), Mathf.Clamp(Round(pop.y), flock.Walkable.yMin, flock.Walkable.yMax));
            string problem = flock.Problem();
            if (problem != null) throw new InvalidOperationException("the flock cannot run: " + problem);
            EditorUtility.SetDirty(flock);
            return flock;
        }

        static float Round(float v) => (float)Math.Round(v, 3);

        static void Site(string path, string id, string sceneName, GameObject prefab, Vector2 at, string why)
        {
            var site = LoadOrCreate<IslandYardSiteDef>(path);
            site.Id = id;
            site.RegionId = RegionId;
            site.SceneName = sceneName;
            site.Prefab = prefab;
            site.Position = at;
            site.Why = why;
            EditorUtility.SetDirty(site);
        }

        // =====================================================================================
        //  prefabs
        // =====================================================================================

        static GameObject Part(Transform parent, string name, string spriteKey, Vector2 localAt)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localAt;
            Dress(go, spriteKey);
            return go;
        }

        /// <summary>A piece's renderer, sorter and footprint on <paramref name="go"/>.</summary>
        static void Dress(GameObject go, string spriteKey)
        {
            Piece piece = ReadPiece(spriteKey);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PieceSprite(spriteKey);
            var sort = go.AddComponent<YSortSprite>();
            sort.SortPivotYOffset = piece.SortOffset;
            var poly = go.AddComponent<PolygonCollider2D>();
            poly.pathCount = piece.FootprintsPlan.Count;
            for (int i = 0; i < piece.FootprintsPlan.Count; i++)
                poly.SetPath(i, piece.FootprintsPlan[i].Select(ToScreen).ToArray());
        }

        /// <summary>The prefab's root to dress: the existing prefab's own root, emptied, so its GameObject and
        /// Transform keep their file ids (the scene's instances point at them), or a new one.</summary>
        static GameObject Open(string path, string name)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return new GameObject(name);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            // RequireComponent order: the dependants first, the renderer last.
            foreach (Component c in root.GetComponents<Component>().Where(c => !(c is Transform) && !(c is SpriteRenderer)).ToArray())
                UnityEngine.Object.DestroyImmediate(c);
            foreach (Component c in root.GetComponents<SpriteRenderer>()) UnityEngine.Object.DestroyImmediate(c);
            root.name = name;
            return root;
        }

        static GameObject Save(GameObject root, string path)
        {
            bool existed = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
            if (existed) PrefabUtility.UnloadPrefabContents(root);
            else UnityEngine.Object.DestroyImmediate(root);
            if (!ok || saved == null) throw new InvalidOperationException("could not save " + path);
            return saved;
        }

        static GameObject BuildHenYardPrefab(HenFlockDef flock)
        {
            var root = Open(HenYardPrefab, "IslandYard_HenYard");
            Part(root.transform, "RunBack", "IslandYard_henRunBack", Vector2.zero);
            Part(root.transform, "RunFront", "IslandYard_henRunFront", Vector2.zero);
            Part(root.transform, "Henhouse", "IslandYard_henHouse", ToScreen(CoopInRunPlan));
            var run = root.AddComponent<HenRun>();
            var so = new SerializedObject(run);
            so.FindProperty("_flock").objectReferenceValue = flock;
            so.ApplyModifiedPropertiesWithoutUndo();
            return Save(root, HenYardPrefab);
        }

        static GameObject BuildSinglePrefab(string path, string name, string spriteKey, GardenBedDef bed)
        {
            var root = Open(path, name);
            Dress(root, spriteKey);
            if (bed != null)
            {
                root.GetComponent<SpriteRenderer>().sprite = bed.ShownSprite;
                var garden = root.AddComponent<GardenBed>();
                var so = new SerializedObject(garden);
                so.FindProperty("_bed").objectReferenceValue = bed;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return Save(root, path);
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
