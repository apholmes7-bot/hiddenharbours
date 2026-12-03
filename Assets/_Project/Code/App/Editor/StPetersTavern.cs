#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>THE ST PETERS TAVERN</b> (owner, 2026-12-03: "a place for villagers to congregate at night and some
    /// through the day, it's open 12-12"). ONE movable prefab, built from the shop kit's baked tavern shell and
    /// barroom, and two named text patches on the scene: the instance under IslandShops, and its six seats and
    /// door-yard junction appended to the island's routine tables.
    ///
    /// <para><b>Moving it.</b> Change <see cref="Site"/> and re-run <see cref="Apply"/>: the instance, the seats
    /// and the junction all follow, because every one of them is derived from the site. The seats are offsets
    /// from the building's ground centre, measured off the barroom's facing-4 plan.</para>
    ///
    /// <para><b>Unstaffed, and nothing for sale.</b> The bar has no keeper until the owner names and dresses one
    /// (<see cref="TavernDef.KeeperStaffed"/>); no goods, no economy. The hours live in the
    /// <see cref="TavernDef"/> asset, and <see cref="TavernDoor"/> shuts the door outside them.</para>
    /// </summary>
    public static class StPetersTavern
    {
        /// <summary>The shop kit's key for the tavern's shell and barroom.</summary>
        public const string Key = "tavern";

        /// <summary>The building's GameObject name: what <see cref="TavernDef.BuildingName"/> and the store
        /// front's <c>BuildingName</c> find it by.</summary>
        public const string BuildingName = "tavern";

        public const string PrefabFolder = "Assets/_Project/Prefabs/Buildings/StPeters";
        public const string PrefabPath = PrefabFolder + "/Tavern.prefab";
        public const string DefPath = "Assets/_Project/Data/Regions/StPetersVillage/tavern.st_peters.asset";
        public const string PatchFolder = "artifacts/st-peters-tavern";

        /// <summary>URP's Sprite-Lit-Default, which every village shell and room draws with.</summary>
        public const string LitMaterialGuid = "a97c105638bdf8b4a8650670310a4cd3";

        /// <summary>The ground centre: on the road west of the green, door turned to the road. Clear of every
        /// path, building and the hearth ring (see the site overview in the hand-back).</summary>
        public static readonly Vector2 Site = new Vector2(-7.25f, 8.6875f);

        /// <summary>The junction the villagers walk to, from the ground centre: a stride and a bit out in front of
        /// the street door (door at +1.9 m across the 8 m front, the front wall 3.375 m south of centre).</summary>
        public static readonly Vector2 DooryardOffset = new Vector2(1.9f, -4.575f);

        /// <summary>How far the junction may sit from a stride in front of the door the room actually has.</summary>
        public const float DooryardToleranceMetres = 0.35f;

        /// <summary>The stride in front of the door the junction stands at.</summary>
        public const float DooryardStrideMetres = 1.2f;

        /// <summary>How far inside the walls every seat must stand, so a person never stands in one.</summary>
        public const float SeatInsetMetres = 0.4f;

        public static Vector2 Dooryard => Site + DooryardOffset;

        /// <summary>One seat: an offset from the ground centre and the way the sitter faces (0 = north,
        /// clockwise).</summary>
        public readonly struct Seat
        {
            public readonly string Id;
            public readonly Vector2 Offset;
            public readonly float Heading;
            public readonly string Why;

            public Seat(string id, Vector2 offset, float heading, string why)
            {
                Id = id; Offset = offset; Heading = heading; Why = why;
            }
        }

        public static readonly Seat[] Seats =
        {
            new Seat(StPetersRoutines.StationTavernBarA, new Vector2(0.56f, 0.78f), 0f, "a stool at the bar, the west end"),
            new Seat(StPetersRoutines.StationTavernBarB, new Vector2(1.56f, 0.78f), 0f, "a stool at the bar, the middle"),
            new Seat(StPetersRoutines.StationTavernBarC, new Vector2(2.56f, 0.78f), 0f, "a stool at the bar, the east end"),
            new Seat(StPetersRoutines.StationTavernTableA, new Vector2(-2.5f, -1.2f), 90f, "the small table by the stove, west side"),
            new Seat(StPetersRoutines.StationTavernTableB, new Vector2(-0.55f, -1.2f), 270f, "the small table by the stove, east side"),
            new Seat(StPetersRoutines.StationTavernTableC, new Vector2(1.2f, -1.4f), 90f, "the long table, its west bench"),
        };

        /// <summary>The seats' rows at <paramref name="site"/>.</summary>
        public static List<TavernStationRow> Rows(Vector2 site) => Seats.Select(s => new TavernStationRow
        {
            Id = s.Id, Position = site + s.Offset, Heading = s.Heading, Why = s.Why,
        }).ToList();

        /// <summary>The seats as a built world's station entries, for the routine builder.</summary>
        public static IEnumerable<RoutineStationEntry> Stations(BuildingInterior tavern) =>
            Seats.Select(s => new RoutineStationEntry
            {
                Id = s.Id, Position = (Vector2)tavern.transform.position + s.Offset, StandHeadingDegrees = s.Heading,
                Interior = tavern, LaneNodeName = StPetersRoutines.LaneTavern, Why = s.Why,
            });

        // ---- the prefab ------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Build the Prefab")]
        public static void BuildPrefab()
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(DefPath)
                      ?? throw new Refusal($"no TavernDef at {DefPath}.");
            ShopCatalog.Placement shell = ShopCatalog.FindShell(Key);
            if (!shell.IsValid) throw new Refusal($"'{Key}' is not in the shop contract; bake the shops first.");
            int facing = ShopCatalog.FacingToward(shell, Site, Site + Vector2.down);
            Sprite sprite = ShopCatalog.LoadFacing(shell, facing)
                            ?? throw new Refusal($"the tavern shell has no facing-{facing} sprite; slice the shop sheets.");
            Material lit = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(LitMaterialGuid))
                           ?? throw new Refusal("URP's Sprite-Lit-Default is not in the project.");

            var go = new GameObject(BuildingName);
            try
            {
                SpriteRenderer sr = ShopCatalog.Configure(go, shell, sprite);
                var stood = BuildingInteriorStander.Stand(go, Key, InteriorFamily.Shop, facing, occupant: null,
                                                          upperPlanKey: null, shell: sr, logPrefix: "[StPetersTavern]");
                if (!stood.Enterable) throw new Refusal("the tavern's barroom did not stand; bake the shop levels.");
                foreach (SpriteRenderer r in go.GetComponentsInChildren<SpriteRenderer>(true)) r.sharedMaterial = lit;
                go.AddComponent<TavernDoor>().Configure(def);
                Directory.CreateDirectory(PrefabFolder);
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath, out bool saved);
                if (!saved) throw new Refusal($"could not save {PrefabPath}.");
                Debug.Log($"[StPetersTavern] Built {PrefabPath}: shell d{facing}, barroom stood, TavernDoor on {def.Id}.");
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Stand the prefab at <see cref="Site"/> for a moment and check the seats and the junction
        /// against the room it really has. Refuses a seat outside the floor or a junction off the door.</summary>
        public static string CheckAgainstTheRoom()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)
                         ?? throw new Refusal($"no prefab at {PrefabPath}.");
            var go = (GameObject)Object.Instantiate(prefab);
            try
            {
                go.transform.position = new Vector3(Site.x, Site.y, 0f);
                var bi = go.GetComponent<BuildingInterior>();
                InteriorFootprint floor = bi.Footprint;
                var log = new StringBuilder();
                foreach (TavernStationRow row in Rows(Site))
                {
                    if (!floor.Contains(row.Position, SeatInsetMetres))
                        throw new Refusal($"{row.Id} at {row.Position} is not {SeatInsetMetres} m inside the tavern's floor.");
                    log.Append($"{row.Id} {row.Position} ok; ");
                }
                Vector2 door = bi.DoorWorld;
                Vector2 yard = door + Vector2.down * DooryardStrideMetres;
                float off = Vector2.Distance(yard, Dooryard);
                if (off > DooryardToleranceMetres)
                    throw new Refusal($"the junction {Dooryard} is {off:0.00} m from a stride in front of the door ({yard}).");
                log.Append($"door {door}, junction {Dooryard} ({off:0.00} m off the stride)");
                return log.ToString();
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the scene -------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Write the Patches (dry run)")]
        public static void DryRun() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Apply the Patches")]
        public static void Apply() => Run(true);

        public static List<LayerPatch> Run(bool apply)
        {
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == ScenePath)
                        throw new Refusal($"{ScenePath} is open. Close it before applying text patches.");
            string check = CheckAgainstTheRoom();
            var facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), PrefabPath);
            string before = File.ReadAllText(ScenePath);
            SceneYaml scene = SceneYaml.Parse(before);

            LayerPatch instance = PlanTavernInstance(scene, facts, BuildingName, Site);
            scene = instance.Apply(scene);
            long interior = TavernInteriorId(scene, facts, BuildingName);
            LayerPatch routines = PlanTavernRoutines(scene, interior, Rows(Site), StPetersRoutines.LaneTavern, Dooryard,
                                                     StPetersRoutines.LaneGreen);
            scene = routines.Apply(scene);
            var patches = new List<LayerPatch> { instance, routines };

            string after = scene.Render();
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            for (int i = 0; i < patches.Count; i++)
                File.WriteAllText(Path.Combine(PatchFolder, $"{i:00}.{patches[i].Step}.{patches[i].Root}.yaml"), patches[i].ToYaml(), utf8);
            if (apply && after != before) File.WriteAllText(ScenePath, after, utf8);
            if (apply) AssetDatabase.Refresh();
            Debug.Log($"[StPetersTavern] {(apply ? "Applied" : "Dry run")} ({check}):\n" +
                      string.Join("\n", patches.Select(p => p.Summary())));
            return patches;
        }

        /// <summary>Batch: build the prefab, patch the scene, keep the plant field off the new floor.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavern.ApplyBatch</c></summary>
        public static void ApplyBatch()
        {
            try
            {
                BuildPrefab();
                AssetDatabase.Refresh();
                Run(true);
                StPetersBuildingClearance.ApplyToGround();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[StPetersTavern] FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
