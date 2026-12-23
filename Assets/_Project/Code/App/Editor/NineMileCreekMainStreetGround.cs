#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using W = HiddenHarbours.App.Editor.NineMileCreekWharfLandSide;
using K = HiddenHarbours.App.Editor.NineMileCreekKeyScenePieces;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The main street's ground, finished: its lamps, and two trees moved off its lots.</b> One named step,
    /// <c>32-main-street-ground</c>.
    ///
    /// <para><b>The ground itself is not this step's.</b> Water Street, the two lanes behind the blocks, the parking
    /// rows and stalls, the east court, the brick frontage walks, the corner walk, the brick square and its slab path
    /// are all already in the road network (<see cref="NineMileCreekRoadNetwork"/>, road kit v4, NMC H4), and the
    /// road floor draws them from its baked chunks at run time (<c>RoadFloorStreamer</c>). The chunks are a
    /// build product (<c>node tools/nmc-roads/bake-chunks.cjs</c>, not committed), so a checkout that has never run
    /// the bake shows lawn there. Nothing here paves.</para>
    ///
    /// <para><b>The lamps.</b> The record stands fifteen lamps along the street (<c>boardwalkLamp</c> rows). The shared
    /// set pieces kit it names draws no picture of that piece yet, so step 31 leaves them waiting; but the town bridge's
    /// own bake drew the same piece, and the bridge (the street's south end) stands it as its street lamp
    /// (<see cref="BridgeStreetLampRow"/>, the 4.2 m post). This step stands the street's lamp rows, under their own
    /// ids, through step 21's own placer (<see cref="K.PlaceScene"/>) with that picture, and each with the street
    /// record's own light for the row, in its own root (<see cref="LampsRootName"/>). A row whose point is inside a
    /// building the street stands, or on a building lot, is skipped and named.</para>
    ///
    /// <para><b>The trees.</b> Two trees the creek's planting stood on ground the street now builds on are moved, not
    /// deleted: each to the nearest point (a half-metre spiral from where it stood) that is the lot rule's clearance
    /// (<see cref="NineMileCreekRoadNetwork.LotCorridorClearanceMetres"/>) from every building lot, every carriageway
    /// and walk of the network, every wall and piece the street stands, every lamp this step stands and every other
    /// tree. Only their transforms' positions change.</para>
    ///
    /// <para>One root written whole and two transforms edited under the planting's root; a second plan is empty.</para>
    /// </summary>
    public static class NineMileCreekMainStreetGround
    {
        public const string Step = "32-main-street-ground";
        /// <summary>The lamps' record id: the street's own, with its lamps placed apart from step 31's root.</summary>
        public const string LampsSceneId = "keyscene.nmc_main_street_lamps";
        public static string LampsRootName => K.RootNameFor(LampsSceneId);
        public const string PatchFolder = "artifacts/nmc-main-street-ground";
        public const string TreesRootName = "CreekTrees";
        public const string LampRowPiece = "boardwalkLamp";
        public const string BridgeRecordPath = K.KeySceneFolder + "/KeyScene_nmc_town_bridge.asset";
        /// <summary>The bridge's street lamp, whose picture the street's lamps share.</summary>
        public const string BridgeStreetLampRow = "prop.nmc_street_lamp_w_01";

        /// <summary>The trees the street's buildings stand on, each by its name and where the planting stood it.</summary>
        public static readonly (string name, Vector2 from, string why)[] Moves =
        {
            ("RedSpruce_1", new Vector2(-160.37424f, 264.3932f), "inside the east row's block (structure.nmc_main_street_east_row)"),
            ("WhiteCedar_0", new Vector2(-178.16156f, 255.30565f), "against Route 91's town carriageway between the corner block and the east row"),
        };

        /// <summary>How far a moved tree keeps from everything the street stands: the lot rule's clearance.</summary>
        public static float ClearMetres => NineMileCreekRoadNetwork.LotCorridorClearanceMetres;

        /// <summary>The spiral the search walks: half-metre rings, sixteen bearings each, out to this far.</summary>
        const float RingMetres = 0.5f, SearchMetres = 30f;
        const int Bearings = 16;

        // =====================================================================================================
        //  The lamps
        // =====================================================================================================

        public sealed class LampSite
        {
            public string RowId;
            public Vector2 At;
            public KeySceneLight Light;
            public string Skipped;
        }

        /// <summary>The record's lamp rows, where each stands or why it does not, and the plan step 21's placer writes.</summary>
        public static List<LampSite> PlanLamps(K.ScenePlan street, out K.ScenePlan lamps)
        {
            KeySceneDef bridgeRecord = AssetDatabase.LoadAssetAtPath<KeySceneDef>(BridgeRecordPath)
                ?? throw new Refusal($"{Step}: no record at {BridgeRecordPath}.");
            K.ScenePlan bridge = K.PlanScenes(new List<(KeySceneDef, string)> { (bridgeRecord, BridgeRecordPath) }).Single();
            var (bridgeRow, bridgeArt) = bridge.Placed.SingleOrDefault(p => p.row.Id == BridgeStreetLampRow);
            if (bridgeRow == null || bridgeRow.Piece != LampRowPiece)
                throw new Refusal($"{Step}: the town bridge stands no {LampRowPiece} as {BridgeStreetLampRow}.");

            KeySceneDef record = UnityEngine.Object.Instantiate(street.Scene);
            record.Id = LampsSceneId;
            record.hideFlags = HideFlags.DontSave;
            lamps = new K.ScenePlan { Scene = record, ScenePath = street.ScenePath };
            var sites = new List<LampSite>();
            var walls = StreetWalls(street);
            foreach (KeyScenePiece row in street.Scene.Pieces.Where(r => r.Piece == LampRowPiece))
            {
                var at = (Vector2)row.At;
                var site = new LampSite
                {
                    RowId = row.Id, At = at,
                    Light = (street.Scene.Lights ?? Array.Empty<KeySceneLight>()).SingleOrDefault(l => l != null && l.PieceId == row.Id)
                            ?? throw new Refusal($"{Step}: the record has no light for {row.Id}."),
                };
                site.Skipped = walls.Where(w => InPolygon(at, w.poly)).Select(w => "inside " + w.id).FirstOrDefault()
                               ?? NineMileCreekGroundMasks.Lots.Where(l => l.Contains(at.x, at.y, 0)).Select(l => "on the lot " + l.Id).FirstOrDefault();
                sites.Add(site);
                if (site.Skipped != null) { lamps.Waiting.Add(row); continue; }
                KeySceneLight l = site.Light;
                var art = new K.Resolved
                {
                    Route = bridgeArt.Route + " (the town bridge's " + BridgeStreetLampRow + ")",
                    Sprite = bridgeArt.Sprite, Night = bridgeArt.Night, Glow = bridgeArt.Glow, GlowPath = bridgeArt.GlowPath,
                    Def = bridgeArt.Def, DefPath = bridgeArt.DefPath,
                    SortY = bridgeArt.SortY - bridgeRow.At.y + row.At.y,
                    Walls = bridgeArt.Walls.Select(w => w.ToArray()).ToList(),
                    // the street record's own light for the row, as step 21 fits a record light
                    Lights = new List<K.PieceLight> { new K.PieceLight
                    {
                        Offset = new Vector2(l.At.x, l.At.y), Height = l.At.z, Colour = l.Colour, ReachMetres = l.ReachMetres,
                        Intensity = l.Intensity, When = l.When, CastsShadows = bridgeArt.Lights.Select(b => b.CastsShadows).DefaultIfEmpty(true).First(),
                        From = street.Scene.Id,
                    } },
                };
                lamps.Placed.Add((row, art));
            }
            return sites;
        }

        static List<(string id, Vector2[] poly)> StreetWalls(K.ScenePlan street) =>
            street.Placed.SelectMany(p => p.art.Walls.Select(w => (p.row.Id, w.Select(v => (Vector2)p.row.At + v).ToArray()))).ToList();

        static bool InPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y)
                    && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        static float DistanceToPolygon(Vector2 p, Vector2[] poly)
        {
            if (InPolygon(p, poly)) return 0f;
            float d = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                d = Mathf.Min(d, NineMileCreekRoadNetwork.PointToSegment(p, poly[j], poly[i]));
            return d;
        }

        public static LayerPatch PlaceLamps(SceneYaml scene, K.ScenePlan lamps) => K.PlaceScene(scene, lamps, Step);

        static string I(int v) => v.ToString(CultureInfo.InvariantCulture);

        // =====================================================================================================
        //  The trees
        // =====================================================================================================

        public sealed class TreeMove
        {
            public string Name, Why;
            public Vector2 From, To;
        }

        /// <summary>Where each tree goes: the nearest clear point to where the planting stood it.</summary>
        public static List<TreeMove> PlanTrees(SceneYaml scene, K.ScenePlan street, NineMileCreekRoadNetwork.Network net, List<LampSite> lamps)
        {
            var walls = StreetWalls(street);
            var pieces = street.Placed.Select(p => (Vector2)p.row.At).ToList();
            var lampFeet = lamps.Where(l => l.Skipped == null).Select(l => l.At).ToList();
            // the moved trees themselves are not obstacles, wherever the search may already have put them
            var others = PlantedTrees(scene).Where(t => !Moves.Any(m => m.name == t.name && (t.at - m.from).magnitude <= SearchMetres)).ToList();
            var moves = new List<TreeMove>();
            foreach (var (name, from, why) in Moves)
            {
                bool Clear(Vector2 p) =>
                    NineMileCreekGroundMasks.Lots.All(l => !l.Contains(p.x, p.y, ClearMetres))
                    && net.Routes.All(r => Distance(p, r) >= r.HalfWidth + ClearMetres)
                    && walls.All(w => DistanceToPolygon(p, w.poly) >= ClearMetres)
                    && pieces.All(q => (q - p).magnitude >= ClearMetres)
                    && lampFeet.All(q => (q - p).magnitude >= ClearMetres)
                    && others.All(t => (t.at - p).magnitude >= ClearMetres)
                    && moves.All(m => (m.To - p).magnitude >= ClearMetres);
                Vector2? to = null;
                for (float r = RingMetres; r <= SearchMetres && to == null; r += RingMetres)
                    for (int b = 0; b < Bearings && to == null; b++)
                    {
                        float a = b * Mathf.PI * 2f / Bearings;
                        Vector2 p = from + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r;
                        p = new Vector2(Mathf.Round(p.x * 100f) / 100f, Mathf.Round(p.y * 100f) / 100f);
                        if (Clear(p)) to = p;
                    }
                moves.Add(new TreeMove { Name = name, Why = why, From = from, To = to ?? throw new Refusal($"{Step}: no clear ground within {SearchMetres} m of {name}.") });
            }
            return moves;
        }

        static float Distance(Vector2 p, NineMileCreekRoadNetwork.Route r)
        {
            float d = float.MaxValue;
            if (r.Points == null || r.Points.Length == 0) return d;
            if (r.Points.Length == 1) return (r.Points[0] - p).magnitude;
            for (int i = 0; i + 1 < r.Points.Length; i++) d = Mathf.Min(d, NineMileCreekRoadNetwork.PointToSegment(p, r.Points[i], r.Points[i + 1]));
            return d;
        }

        /// <summary>Every tree the planting stands (its trunk anchors), by name and world point.</summary>
        static List<(string name, Vector2 at, Doc tr)> PlantedTrees(SceneYaml scene)
        {
            var trees = new List<(string, Vector2, Doc)>();
            foreach (Doc d in scene.Docs.Where(d => d.ClassId == 114 && !d.Stripped
                         && (d.Field("m_EditorClassIdentifier") ?? "").EndsWith(".TreeTrunkAnchor", StringComparison.Ordinal)))
            {
                Doc go = scene.Require(d.FieldRef("m_GameObject"), "a tree");
                Doc tr = scene.TransformOf(go);
                trees.Add((go.Field("m_Name"), WorldOf(scene, tr), tr));
            }
            return trees;
        }

        static Vector2 LocalXY(Doc tr)
        {
            Match m = Regex.Match(tr.Field("m_LocalPosition") ?? "", @"x: ([-\d.eE+]+), y: ([-\d.eE+]+)");
            return m.Success ? new Vector2(float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)) : Vector2.zero;
        }

        static Vector2 WorldOf(SceneYaml scene, Doc tr)
        {
            Vector2 at = Vector2.zero;
            for (Doc t = tr; t != null; t = t.FieldRef("m_Father") == 0 ? null : scene.Require(t.FieldRef("m_Father"), "a parent"))
                at += LocalXY(t);
            return at;
        }

        public static LayerPatch MoveTrees(SceneYaml scene, List<TreeMove> moves)
        {
            Doc root = scene.RootNamed(TreesRootName);
            var patch = new LayerPatch(Step, TreesRootName, root.FileId);
            HashSet<long> mine = scene.SubtreeOf(root.FileId);
            var trees = PlantedTrees(scene).Where(t => mine.Contains(t.tr.FileId)).ToList();
            foreach (TreeMove m in moves)
            {
                var at = trees.Where(t => t.name == m.Name && ((t.at - m.From).magnitude < 0.01f || (t.at - m.To).magnitude < 0.01f)).ToList();
                if (at.Count != 1) throw new Refusal($"{Step}: {at.Count} trees named {m.Name} at {m.From} or {m.To} under {TreesRootName}.");
                var (_, now, tr) = at[0];
                if ((now - m.To).magnitude < 0.001f) continue;
                Vector2 parent = WorldOf(scene, tr) - LocalXY(tr);
                Vector2 local = m.To - parent;
                string text = Regex.Replace(tr.Text, @"(?m)^  m_LocalPosition: \{x: [^,]+, y: [^,]+, z: ([^}]+)\}",
                    mm => "  m_LocalPosition: {x: " + F(local.x) + ", y: " + F(local.y) + ", z: " + mm.Groups[1].Value + "}");
                patch.Edit(tr, text, TreesRootName + "/" + m.Name + " moved from " + m.From + " to " + m.To + " (" + m.Why + ")");
            }
            return patch.Seal(scene);
        }

        // =====================================================================================================
        //  The plan, the menu and the batch entries
        // =====================================================================================================

        public sealed class GroundPlan
        {
            public List<LampSite> Lamps;
            public K.ScenePlan LampPlan;
            public List<TreeMove> Trees;
        }

        public static GroundPlan PlanGround(SceneYaml scene)
        {
            K.ScenePlan street = NineMileCreekMainStreet.PlanStreet();
            var net = NineMileCreekRoadNetwork.Load();
            var lamps = PlanLamps(street, out K.ScenePlan lampPlan);
            return new GroundPlan { Lamps = lamps, LampPlan = lampPlan, Trees = PlanTrees(scene, street, net, lamps) };
        }

        /// <summary>The patches on <paramref name="sceneText"/> and, in <paramref name="after"/>, the scene they write.</summary>
        public static List<LayerPatch> Plan(string sceneText, out string after, out GroundPlan plan)
        {
            plan = PlanGround(SceneYaml.Parse(sceneText));
            var patches = new List<LayerPatch>();
            after = sceneText;
            GroundPlan p = plan;
            foreach (Func<SceneYaml, LayerPatch> step in new Func<SceneYaml, LayerPatch>[] { s => PlaceLamps(s, p.LampPlan), s => MoveTrees(s, p.Trees) })
            {
                SceneYaml scene = SceneYaml.Parse(after);
                LayerPatch patch = step(scene);
                patches.Add(patch);
                after = patch.IsEmpty ? after : patch.Apply(scene).Render();
            }
            return patches;
        }

        public static string Report(GroundPlan plan)
        {
            var sb = new StringBuilder();
            sb.Append("lamps: ").Append(plan.Lamps.Count(l => l.Skipped == null)).Append(" stand, ").Append(plan.Lamps.Count(l => l.Skipped != null)).Append(" skipped\n");
            foreach (LampSite l in plan.Lamps)
                sb.Append("  ").Append(l.RowId).Append(" at ").Append(l.At).Append(l.Skipped == null ? " stands, reach " + l.Light.ReachMetres.ToString(CultureInfo.InvariantCulture) + " m" : " SKIPPED: " + l.Skipped).Append('\n');
            foreach (TreeMove m in plan.Trees)
                sb.Append("tree ").Append(m.Name).Append(": ").Append(m.From).Append(" -> ").Append(m.To).Append(" (").Append(m.Why).Append(")\n");
            return sb.ToString();
        }

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Main street ground (dry run)")]
        public static void DryRun() => Run(apply: false);

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Apply main street ground")]
        public static void Apply() => Run(apply: true);

        public static void DryRunCli() => Cli(() => Run(apply: false));

        public static void ApplyTwiceCli() => Cli(() =>
        {
            Run(apply: true);
            string first = Sha(NineMileCreekLayerRefresh.ScenePath);
            Run(apply: true);
            string second = Sha(NineMileCreekLayerRefresh.ScenePath);
            File.WriteAllText(Path.Combine(PatchFolder, Step + ".apply-twice.txt"), first + "\n" + second + "\n", new UTF8Encoding(false));
            if (first != second) throw new Refusal(Step + ": the second apply changed the scene.");
            if (Plan(File.ReadAllText(NineMileCreekLayerRefresh.ScenePath), out _, out _).Any(p => !p.IsEmpty))
                throw new Refusal(Step + ": a plan on the applied scene is not empty.");
            Debug.Log("[" + Step + "] APPLIED twice; the second changed nothing (" + second + ").");
        });

        static string Sha(string path)
        {
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(File.ReadAllBytes(path)).Select(b => b.ToString("x2")));
        }

        static void Cli(Action run)
        {
            try { run(); EditorApplication.Exit(0); }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        public static List<LayerPatch> Run(bool apply)
        {
            string path = NineMileCreekLayerRefresh.ScenePath;
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == path)
                        throw new Refusal("NineMileCreek is open. Close it before applying text patches.");
            string before = File.ReadAllText(path);
            List<LayerPatch> patches = Plan(before, out string after, out GroundPlan plan);
            List<LayerPatch> twice = Plan(before, out string after2, out _);
            if (string.Join("\n", twice.Select(p => p.ToYaml())) != string.Join("\n", patches.Select(p => p.ToYaml())) || after2 != after)
                throw new Refusal(Step + ": two plans differ.");
            if (Plan(after, out _, out _).Any(p => !p.IsEmpty)) throw new Refusal(Step + ": a second plan on the planned scene is not empty.");
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            foreach (LayerPatch p in patches)
                File.WriteAllText(Path.Combine(PatchFolder, NineMileCreekGroundSteps.PatchFileName(p)), p.ToYaml(), utf8);
            string summary = string.Join("\n", patches.Select(p => p.Summary())) + "\n\n" + Report(plan)
                             + (apply ? "" : "DRY RUN: the scene was not written.\n");
            File.WriteAllText(Path.Combine(PatchFolder, Step + ".summary.txt"), summary, utf8);
            if (apply && after != before) File.WriteAllText(path, after, utf8);
            Debug.Log("[" + Step + "] " + (apply ? "Applied" : "Dry run") + ":\n" + summary);
            return patches;
        }
    }
}
#endif
