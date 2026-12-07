#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>A dry run of <see cref="Step"/> for records that are not placed yet.</b> It plans the named records exactly as the
    /// step would once they say <see cref="KeySceneDef.Placed"/>, on the committed scene text, and writes the patch, the
    /// step's own report and a site sheet (where each row would stand, what its picture covers, its walls, and whether any
    /// wall stands on the Route 91 bridge deck) to a folder. It never writes the scene or a record. It also proves the
    /// patch idempotent in memory: planning twice gives the same patch, and a second plan on the scene it would leave is
    /// empty.
    /// </summary>
    public static partial class NineMileCreekKeyScenePieces
    {
        /// <summary>The records the town bridge and Falls bake draws.</summary>
        public static readonly string[] PreviewSceneIds = { "keyscene.nmc_the_falls", "keyscene.nmc_town_bridge" };

        /// <summary>Where the preview writes when <c>HH_PREVIEW_OUT</c> is not set.</summary>
        public const string PreviewFolder = PatchFolder + "/preview";

        /// <summary>The named records, by id, whether or not they are placed.</summary>
        public static List<(KeySceneDef scene, string path)> ScenesById(IEnumerable<string> ids)
        {
            var want = new HashSet<string>(ids, StringComparer.Ordinal);
            var found = new List<(KeySceneDef, string)>();
            foreach (string guid in AssetDatabase.FindAssets("t:KeySceneDef", new[] { KeySceneFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var scene = AssetDatabase.LoadAssetAtPath<KeySceneDef>(path);
                if (scene != null && want.Contains(scene.Id)) found.Add((scene, path));
            }
            foreach (string id in want)
                if (!found.Any(f => f.Item1.Id == id)) throw new Refusal($"{Step}: no record {id} under {KeySceneFolder}.");
            if (found.Any(f => f.Item1.RegionId != RegionId || PlacedByTheirOwnSteps.Contains(f.Item1.Id)))
                throw new Refusal($"{Step}: a previewed record is not one this step places.");
            return found.OrderBy(s => s.Item1.Id, StringComparer.Ordinal).ToList();
        }

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Key scene pieces: town bridge and Falls (preview, writes nothing to the scene)")]
        public static void Preview() => Preview(PreviewOut(), PreviewSceneIds);

        /// <summary>The batch entry. Exits 1 on any refusal.</summary>
        public static void PreviewCli()
        {
            try
            {
                Preview(PreviewOut(), PreviewSceneIds);
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        static string PreviewOut()
        {
            string env = System.Environment.GetEnvironmentVariable("HH_PREVIEW_OUT");
            return string.IsNullOrEmpty(env) ? PreviewFolder : env;
        }

        public static List<LayerPatch> Preview(string outFolder, IEnumerable<string> ids)
        {
            string before = File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);
            List<ScenePlan> plans = PlanScenes(ScenesById(ids));
            List<LayerPatch> patches = Plan(before, plans, out string after);

            // Idempotent: the same plan twice, and nothing left to do on the scene it would write.
            List<LayerPatch> again = Plan(before, PlanScenes(ScenesById(ids)), out string after2);
            if (after2 != after || again.Count != patches.Count || !again.Select(p => p.ToYaml()).SequenceEqual(patches.Select(p => p.ToYaml())))
                throw new Refusal($"{Step}: two plans of the same records differ.");
            List<LayerPatch> second = Plan(after, PlanScenes(ScenesById(ids)), out string after3);
            if (second.Any(p => !p.IsEmpty) || after3 != after) throw new Refusal($"{Step}: a second plan on the planned scene is not empty.");

            Directory.CreateDirectory(outFolder);
            var utf8 = new UTF8Encoding(false);
            foreach (LayerPatch p in patches)
                File.WriteAllText(Path.Combine(outFolder, NineMileCreekGroundSteps.PatchFileName(p)), p.ToYaml(), utf8);
            int added = after.Split('\n').Length - before.Split('\n').Length;
            string summary = string.Join("\n", patches.Select(p => p.Summary())) + "\n\n" + Report(plans)
                + $"\nscene lines: {before.Split('\n').Length} -> {after.Split('\n').Length} ({added:+#;-#;0}); "
                + "a repeat plan is identical and a second plan on the planned scene is empty.\nDRY RUN: the scene and the records were not written.\n";
            File.WriteAllText(Path.Combine(outFolder, Step + ".preview.summary.txt"), summary, utf8);
            File.WriteAllText(Path.Combine(outFolder, Step + ".preview.sites.tsv"), Sites(plans), utf8);
            Debug.Log("[" + Step + "] Preview (dry run):\n" + summary);
            return patches;
        }

        /// <summary>One line per placed row: where it stands, the world box its picture covers, its sort order, its walls,
        /// and whether a wall stands on the Route 91 bridge deck (the road the player and vehicles cross by).</summary>
        static string Sites(List<ScenePlan> plans)
        {
            var sb = new StringBuilder("scene\tid\tsprite\tatX\tatY\tsortY\tpicMinX\tpicMinY\tpicMaxX\tpicMaxY\twalls\twallOnBridgeDeck\twallPolygons\n");
            Rect deck = NineMileCreekGroundPlan.BridgeDeck;
            string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            foreach (ScenePlan plan in plans)
                foreach (var (row, art) in plan.Placed)
                {
                    Bounds b = art.Sprite.bounds;
                    Vector2 min = row.At + (Vector2)b.min, max = row.At + (Vector2)b.max;
                    var worldWalls = art.Walls.Select(w => w.Select(p => row.At + p).ToArray()).ToList();
                    bool onDeck = worldWalls.Any(w => w.Any(p => deck.Contains(p)) || PolygonCovers(w, deck.center));
                    sb.Append(plan.Scene.Id).Append('\t').Append(row.Id).Append('\t').Append(art.Sprite.name).Append('\t')
                        .Append(N(row.At.x)).Append('\t').Append(N(row.At.y)).Append('\t').Append(N(art.SortY)).Append('\t')
                        .Append(N(min.x)).Append('\t').Append(N(min.y)).Append('\t').Append(N(max.x)).Append('\t').Append(N(max.y)).Append('\t')
                        .Append(worldWalls.Count).Append('\t').Append(onDeck ? "YES" : "no").Append('\t')
                        .Append(string.Join(" | ", worldWalls.Select(w => string.Join(" ", w.Select(p => N(p.x) + "," + N(p.y))))))
                        .Append('\n');
                }
            return sb.ToString();
        }

        static bool PolygonCovers(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y)
                    && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }
    }
}
#endif
