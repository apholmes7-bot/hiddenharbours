#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    // The light station's rooms in St Peters: the same named, re-runnable light station step, asked to stand the
    // keepers' house and the tower as their walk-in prefabs (LightStationInteriors) in place of the solid blocks.
    // Its dry run writes the patch and a report of where each room would stand and what it would overlap; it never
    // writes the scene. Applying is ticking LightStationDef.StandRoomsInScene and applying the light station step.
    public static partial class StPetersLayerRefresh
    {
        public const string LightStationRoomsReportName = "LightStation.rooms.overlaps.txt";

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Light Station Rooms Patch (dry run)")]
        static void WriteLightStationRoomsMenu()
        {
            try { Debug.Log(LightStationRoomsDryRun()); }
            catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The rooms dry run for <c>-executeMethod</c>: writes the patch and the report, never the scene;
        /// a refusal fails the run.</summary>
        public static void WriteLightStationRoomsPatchBatch()
        {
            int code = 0;
            try { Debug.Log(LightStationRoomsDryRun()); }
            catch (Exception e) { Debug.LogError("[StPetersLayerRefresh] light station rooms dry run refused: " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>
        /// The patch the light station step would write with the rooms stood, and where they would stand: each
        /// room's place in the world, its footprint against the solid part's, and every collider and sprite of the
        /// rest of the scene its walls would reach. Opens StPeters.unity to read it and never saves it.
        /// </summary>
        public static string LightStationRoomsDryRun()
        {
            LayerPatch patch = RunLightStation(apply: false, standRooms: true);
            var report = new StringBuilder();
            report.AppendLine("Light station rooms dry run (nothing written to " + ScenePath + ")");
            report.AppendLine("Patch: " + Path.Combine(PatchFolder, patch.Step + ".rooms.patch.yaml"));
            report.AppendLine(patch.Summary());

            LightStationContract contract = LoadLightStationContract();
            List<LightStationPlacement> stations = LoadLightStations();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var spawned = new List<GameObject>();
            try
            {
                GameObject root = scene.GetRootGameObjects().SingleOrDefault(g => g.name == LightStationRootName)
                    ?? throw new Refusal($"{LightStationStep}: {ScenePath} has no {LightStationRootName}.");
                foreach (LightStationPlacement station in stations)
                {
                    Transform stationTr = root.transform.Find(station.Def.Id)
                        ?? throw new Refusal($"{LightStationStep}: {LightStationRootName} has no {station.Def.Id}.");
                    report.AppendLine($"Station {station.Def.Id}: tower foot at {Fmt(station.TowerAt)}");
                    foreach (var (partName, prefabPath) in new[]
                             {
                                 (LightStationInteriors.ResidencePartName, LightStationInteriors.PrefabPath),
                                 (LightStationInteriors.TowerPartName, LightStationInteriors.TowerPrefabPath),
                             })
                    {
                        LightStationContract.Part part = contract.parts.Single(p => p.name == partName);
                        Vector2 at = station.TowerAt + part.offsetMetres.V;
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)
                            ?? throw new Refusal($"{LightStationStep}: {prefabPath} is not built.");
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                        spawned.Add(instance);
                        instance.transform.position = new Vector3(at.x, at.y, 0f);
                        Physics2D.SyncTransforms();
                        ReportRoom(report, partName, part, at, instance, stationTr);
                    }
                }
            }
            finally
            {
                foreach (GameObject go in spawned) if (go != null) Object.DestroyImmediate(go);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // the scene is let go, unsaved
            }

            Directory.CreateDirectory(PatchFolder);
            string text = report.ToString();
            File.WriteAllText(Path.Combine(PatchFolder, LightStationRoomsReportName), text, new UTF8Encoding(false));
            return "[StPetersLayerRefresh] " + text;
        }

        static void ReportRoom(StringBuilder report, string partName, LightStationContract.Part part, Vector2 at,
                               GameObject instance, Transform stationTr)
        {
            var interior = instance.GetComponent<BuildingInterior>();
            InteriorFootprint fp = interior.FootprintFor(0);
            var corners = new[]
            {
                fp.ModelToWorld(new Vector2(-fp.WidthMetres * 0.5f, -fp.LengthMetres * 0.5f)),
                fp.ModelToWorld(new Vector2(fp.WidthMetres * 0.5f, -fp.LengthMetres * 0.5f)),
                fp.ModelToWorld(new Vector2(fp.WidthMetres * 0.5f, fp.LengthMetres * 0.5f)),
                fp.ModelToWorld(new Vector2(-fp.WidthMetres * 0.5f, fp.LengthMetres * 0.5f)),
            };
            float minX = corners.Min(c => c.x), maxX = corners.Max(c => c.x), minY = corners.Min(c => c.y), maxY = corners.Max(c => c.y);
            report.AppendLine($"  {PartObjectName(partName)} as {Path.GetFileName(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(instance)))}:" +
                              $" ground centre {Fmt(at)}, room {fp.WidthMetres:0.00} x {fp.LengthMetres:0.00} m, world box x {minX:0.00}..{maxX:0.00}, y {minY:0.00}..{maxY:0.00}," +
                              $" door at {Fmt(interior.DoorWorld)}");
            foreach (var plan in part.footprints ?? Array.Empty<LightStationContract.Plan>())
            {
                Vector2 c = at + plan.centreMetres.V, h = plan.halfMetres.V;
                report.AppendLine($"    the solid part's footprint '{plan.name}': x {c.x - h.x:0.00}..{c.x + h.x:0.00}, y {c.y - h.y:0.00}..{c.y + h.y:0.00}");
            }

            var box = new Bounds(new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f), new Vector3(maxX - minX, maxY - minY, 1f));
            var own = new HashSet<Transform>(instance.GetComponentsInChildren<Transform>(true));
            own.UnionWith(stationTr.GetComponentsInChildren<Transform>(true));
            var hits = new SortedSet<string>(StringComparer.Ordinal);
            // The room's walls as one solid shape, to measure a neighbour's REAL collider against, not its box.
            var probe = new GameObject("rooms dry run footprint probe");
            try
            {
                var shape = probe.AddComponent<PolygonCollider2D>();
                shape.SetPath(0, corners);
                Physics2D.SyncTransforms();
                foreach (Collider2D c in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (c == shape || own.Contains(c.transform) || !c.enabled || c.isTrigger) continue;
                    Bounds b = c.bounds;
                    b.extents = new Vector3(b.extents.x, b.extents.y, 1f);
                    if (!b.Intersects(box)) continue;
                    bool inside = fp.Contains(b.ClosestPoint(fp.ModelToWorld(Vector2.zero)), 0f);
                    ColliderDistance2D d = Physics2D.Distance(shape, c);
                    string real = !d.isValid ? "; real shapes: not measurable"
                        : d.isOverlapped ? $"; real shapes OVERLAP by {-d.distance:0.00} m near ({d.pointB.x:0.00}, {d.pointB.y:0.00})"
                        : $"; real shapes clear by {d.distance:0.00} m (nearest at ({d.pointB.x:0.00}, {d.pointB.y:0.00}))";
                    hits.Add($"collider {PathOf(c.transform)} ({c.GetType().Name}) box x {b.min.x:0.00}..{b.max.x:0.00}, y {b.min.y:0.00}..{b.max.y:0.00}" +
                             (inside ? " REACHES INTO THE ROOM'S BOX" : " beside the room's box") + real);
                }
            }
            finally { Object.DestroyImmediate(probe); }
            foreach (SpriteRenderer s in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (own.Contains(s.transform) || !s.enabled) continue;
                if (fp.Contains(s.transform.position, 0f))
                    hits.Add($"sprite {PathOf(s.transform)} stands at {Fmt(s.transform.position)}, inside the room's walls");
            }
            if (hits.Count == 0) report.AppendLine("    overlaps: none");
            else
            {
                report.AppendLine($"    overlaps ({hits.Count}):");
                foreach (string h in hits) report.AppendLine("      " + h);
            }
        }

        static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (; t != null; t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        static string Fmt(Vector2 v) => $"({v.x:0.00}, {v.y:0.00})";
    }
}
#endif
