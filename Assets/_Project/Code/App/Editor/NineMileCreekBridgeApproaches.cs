#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using W = HiddenHarbours.App.Editor.NineMileCreekWharfLandSide;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The road onto the Route 91 river bridge, on both banks.</b> One named step, <c>22-town-bridge-approaches</c>,
    /// writing one root, <c>NmcBridgeApproaches</c>, whole, as a text patch on the committed scene.
    ///
    /// <para><b>Why.</b> The bridge's picture is drawn squashed (ADR 0042: a plan metre north is sin 40 of a metre up the
    /// screen), while the road network lays Route 91 and the bridge's standable deck in plan metres. So the drawn deck stops
    /// short of where the road ends on each bank: on the south bank by several metres, where the road's end cap met nothing.
    /// The key scene bake draws an approach for each bank (the bridge's own deck carried on, at its height and width, kit piece
    /// <c>routeApproach</c>) from the drawn deck end to just past the network's bridge seat, and lists it in the town bridge
    /// manifest under <c>approaches</c>. This step stands those pictures in the scene.</para>
    ///
    /// <para><b>What it checks before it writes.</b> Each approach meets the bridge's placement and the network's seat on
    /// its bank (the seat the bake measured is the network's, and the picture reaches past it); the south approach draws in
    /// front of the bridge and the north one behind it (the bridge sorts from its deck's far edge, step 21). It places nothing
    /// while the town bridge record is not placed, and refuses rather than leave approaches standing without their bridge.</para>
    ///
    /// <para><b>What it clears.</b> The planting standing under the bridge and its approaches (the field planter's trees,
    /// hedgerows, understorey and marsh, laid before the bridge was placed) is retired through the same patch machinery the
    /// fuel stop and the building shells use (<see cref="NineMileCreekGroundSteps.PadPlanting(SceneYaml, string, Rect, string, string)"/>),
    /// over the bridge's deck in plan metres and the approaches' drawn reach: a tree under a road deck is drawn through it.</para>
    ///
    /// <para><b>What it does not do.</b> Walking is the network's: the bridge's standable deck already covers the plan span
    /// the approaches are drawn over, and its parapet walls are step 21's. An approach is a picture with a static y-sort.</para>
    /// </summary>
    public static class NineMileCreekBridgeApproaches
    {
        public const string Step = "22-town-bridge-approaches";
        public const string RootName = "NmcBridgeApproaches";
        public const string ManifestPath = NineMileCreekKeyScenePieces.ArtFolder + "/KeyScenes/TownBridge/TownBridge.bake.json";
        public const string BridgeSceneId = "keyscene.nmc_town_bridge";
        /// <summary>How far a seat may sit from where the bake measured it, metres: the network moved under the bake.</summary>
        public const float SeatTolerance = 0.01f;

        /// <summary>One approach as the bake drew it and where it stands.</summary>
        public sealed class Approach
        {
            public string Id, Of, BridgeId, SpritePath, SpriteName;
            public long SpriteFileId;
            public Vector2 At, Seat;
            public float DeckEdgeY, FarEdgeY, TopY;
            public Sprite Sprite;
            /// <summary>The sort line: the top of the picture. A road lies flat, so whoever stands on it draws over it.</summary>
            public float SortY => TopY;
            /// <summary>Which bank: +1 north, -1 south.</summary>
            public int Side => FarEdgeY > DeckEdgeY ? 1 : -1;
        }

        /// <summary>The plan: the approaches to stand (none while the bridge is not placed) and the bridge's sort line.</summary>
        public sealed class ApproachPlan
        {
            public bool BridgePlaced;
            public float BridgeSortY;
            public readonly List<Approach> Approaches = new List<Approach>();
            public readonly List<string> Meets = new List<string>();
            /// <summary>The ground the bridge and its approaches take, plan metres: no planting stands on it.</summary>
            public Rect Clearance;
        }

        /// <summary>The planting roots the field planter writes, cleared under the bridge.</summary>
        public static readonly string[] PlantingRoots = { "CreekHedgerows", "CreekTrees", "CreekUnderstorey", "CreekMarsh" };

        // =====================================================================================================
        //  Read and verify
        // =====================================================================================================

        public static ApproachPlan PlanApproaches() => PlanApproaches(BridgeRecordPlaced());

        static bool BridgeRecordPlaced()
        {
            var scene = NineMileCreekKeyScenePieces.ScenesById(new[] { BridgeSceneId }).Single().scene;
            return scene.Placed;
        }

        /// <summary>The plan for a bridge placed or not (the preview passes true to see what would stand).</summary>
        public static ApproachPlan PlanApproaches(bool bridgePlaced)
        {
            var plan = new ApproachPlan { BridgePlaced = bridgePlaced };
            if (!File.Exists(ManifestPath)) throw new Refusal($"{Step}: no {ManifestPath} (run the key scene bake).");
            Json json = Json.Parse(File.ReadAllText(ManifestPath), ManifestPath);
            Json list = json.Get("approaches");
            if (list == null || list.Kind != Json.Of.Array) throw new Refusal($"{Step}: {ManifestPath} lists no approaches (re-run the key scene bake).");
            string folder = json.Get("folder").Str(ManifestPath + " folder");
            NineMileCreekRoadNetwork.Network net = NineMileCreekRoadNetwork.Load();
            foreach (Json a in list.Items)
            {
                string id = a.Get("id").Str(ManifestPath + " approach id");
                if (a.Get("meets").IsTrue) { plan.Meets.Add(id); continue; }
                var ap = new Approach
                {
                    Id = id, Of = a.Get("of").Str(id + " of"), BridgeId = a.Get("bridge").Str(id + " bridge"),
                    SpriteName = a.Get("sprite").Str(id + " sprite"),
                    SpritePath = folder + "/" + a.Get("file").Str(id + " file"),
                    SpriteFileId = long.Parse(a.Get("spriteFileId").Str(id + " spriteFileId"), CultureInfo.InvariantCulture),
                    At = new Vector2(a.Get("atX").Float(id + " atX"), a.Get("atY").Float(id + " atY")),
                    Seat = new Vector2(a.Get("seatX").Float(id + " seatX"), a.Get("seatY").Float(id + " seatY")),
                    DeckEdgeY = a.Get("deckEdgeY").Float(id + " deckEdgeY"),
                    FarEdgeY = a.Get("farEdgeY").Float(id + " farEdgeY"),
                    TopY = a.Get("topY").Float(id + " topY"),
                };
                // the bridge it meets: its placement and its deck, as step 21 sorts it
                Json placement = json.Get("placements").Items.SingleOrDefault(p => p.Get("id").Text == ap.Of)
                    ?? throw new Refusal($"{Step}: {id} meets {ap.Of}, which the bake does not place.");
                Json gameplay = json.Get("gameplay").Items.SingleOrDefault(g => g.Get("sprite").Text == placement.Get("sprite").Text)
                    ?? throw new Refusal($"{Step}: {ap.Of} carries no gameplay in {ManifestPath}.");
                var deck = NineMileCreekKeyScenePieces.DeckOf(gameplay.Get("anchors"), ap.Of)
                    ?? throw new Refusal($"{Step}: {ap.Of} carries no raised deck.");
                int dir = placement.Get("dir").Int(ap.Of + " dir");
                var bridgeAt = new Vector2(placement.Get("atX").Float(ap.Of + " atX"), placement.Get("atY").Float(ap.Of + " atY"));
                plan.BridgeSortY = bridgeAt.y + NineMileCreekKeyScenePieces.DeckFarEdge(deck.box, dir);
                if (dir % 4 != 0) throw new Refusal($"{Step}: {ap.Of} faces {dir}; the clearance is laid for a bridge along north-south.");
                float yMin = Mathf.Min(bridgeAt.y + deck.box.z, ap.Side < 0 ? ap.FarEdgeY : float.MaxValue);
                float yMax = Mathf.Max(bridgeAt.y + deck.box.w, ap.Side > 0 ? ap.FarEdgeY : float.MinValue);
                Rect take = Rect.MinMaxRect(bridgeAt.x + deck.box.x, yMin, bridgeAt.x + deck.box.y, yMax);
                plan.Clearance = plan.Clearance.width > 0f
                    ? Rect.MinMaxRect(Mathf.Min(plan.Clearance.xMin, take.xMin), Mathf.Min(plan.Clearance.yMin, take.yMin),
                                      Mathf.Max(plan.Clearance.xMax, take.xMax), Mathf.Max(plan.Clearance.yMax, take.yMax))
                    : take;
                if (Mathf.Abs(ap.At.x - bridgeAt.x) > 1e-3f) throw new Refusal($"{Step}: {id} does not stand on {ap.Of}'s axis.");
                // the network's seat on this bank: the bake measured this one
                NineMileCreekRoadNetwork.Bridge nb = net.Bridges.SingleOrDefault(b => b.Id == ap.BridgeId)
                    ?? throw new Refusal($"{Step}: the road network has no {ap.BridgeId}.");
                Vector2 seat = ap.Side > 0 ? (nb.A.y > nb.B.y ? nb.A : nb.B) : (nb.A.y > nb.B.y ? nb.B : nb.A);
                if ((seat - ap.Seat).magnitude > SeatTolerance)
                    throw new Refusal($"{Step}: {id} was drawn to a seat at {ap.Seat}, the network's is at {seat}: re-run the key scene bake.");
                // the picture reaches from the drawn deck end past the seat, so no ground shows between bridge and road
                if (ap.Side * (ap.FarEdgeY - seat.y) < 0f)
                    throw new Refusal($"{Step}: {id} ends at {ap.FarEdgeY:0.###}, short of the road's end at {seat.y:0.###}.");
                // the south approach draws over the bridge's abutment; the north one behind its newels
                if (ap.Side < 0 ? ap.SortY >= plan.BridgeSortY : ap.SortY <= plan.BridgeSortY)
                    throw new Refusal($"{Step}: {id} sorts at {ap.SortY:0.###}, on the wrong side of the bridge's line {plan.BridgeSortY:0.###}.");
                if (bridgePlaced) ap.Sprite = NineMileCreekKeyScenePieces.LoadSprite(ap.SpritePath, ap.SpriteName, ap.SpriteFileId);
                plan.Approaches.Add(ap);
            }
            if (!bridgePlaced) plan.Approaches.Clear();
            return plan;
        }

        // =====================================================================================================
        //  The patch
        // =====================================================================================================

        public static LayerPatch Place(SceneYaml scene, ApproachPlan plan)
        {
            Doc current = W.ExistingRoot(scene, RootName);
            if (!plan.BridgePlaced)
            {
                if (current != null) throw new Refusal($"{Step}: {RootName} stands while the town bridge is not placed; take the root out with the bridge.");
                return LayerPatch.Retirement(Step, RootName, 0).Seal(scene);   // nothing to do: an empty patch
            }
            var ids = new IdAllocator(scene, current == null ? new HashSet<long>() : scene.SubtreeOf(current.FileId));
            long Alloc(string key) => ids.Next("nmc-approaches/" + RootName + "/" + key);
            long go = Alloc("go"), tr = Alloc("tr");
            var wanted = new List<(string name, string text)>();
            var children = new List<long>();
            ObjRef material = new EditorKeySceneAssets().SpriteMaterial;
            ScriptRef sortScript = W.Script("Assets/_Project/Code/Art/YSortSprite.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.YSortSprite");
            foreach (Approach ap in plan.Approaches)
            {
                long pg = Alloc(ap.Id + "/go"), pt = Alloc(ap.Id + "/tr"), sr = Alloc(ap.Id + "/sprite"), sort = Alloc(ap.Id + "/sort");
                int order = YSortSprite.OrderFor(ap.SortY, SortingBands.DecorBase, SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
                wanted.Add((ap.Id + "/go", W.GameObjectYaml(pg, ap.Id, new List<long> { pt, sr, sort })));
                wanted.Add((ap.Id + "/tr", W.TransformYaml(pt, pg, ap.At, new List<long>(), tr)));
                wanted.Add((ap.Id + "/sprite", W.SpriteRendererYaml(sr, pg, material, W.SpriteAsset(ap.Sprite), order)));
                wanted.Add((ap.Id + "/sort", W.MonoBehaviourYaml(sort, pg, sortScript, new[] {
                    "  _dynamic: 0", "  _baseOrder: " + F(SortingBands.DecorBase), "  _orderPerUnit: " + F(SortingBands.OrdersPerMetre),
                    "  _minOrder: " + SortingBands.DecorFloor.ToString(CultureInfo.InvariantCulture),
                    "  _maxOrder: " + SortingBands.DecorCeiling.ToString(CultureInfo.InvariantCulture),
                    "  _pivotYOffset: " + F(ap.SortY - ap.At.y) })));
                children.Add(pt);
            }
            wanted.Insert(0, (RootName + "/go", W.GameObjectYaml(go, RootName, new[] { tr })));
            wanted.Insert(1, (RootName + "/tr", W.TransformYaml(tr, go, Vector2.zero, children, 0)));
            return W.WriteRoot(scene, RootName, go, wanted, Step);
        }

        /// <summary>The patch on <paramref name="sceneText"/> and, in <paramref name="after"/>, the scene it writes.</summary>
        public static LayerPatch Plan(string sceneText, ApproachPlan plan, out string after)
        {
            SceneYaml scene = SceneYaml.Parse(sceneText);
            LayerPatch patch = Place(scene, plan);
            after = patch.IsEmpty ? sceneText : patch.Apply(scene).Render();
            return patch;
        }

        /// <summary>The whole step on <paramref name="sceneText"/>: the approaches' root, then the planting cleared under the
        /// bridge (nothing while the bridge is not placed). <paramref name="after"/> is the scene it writes.</summary>
        public static List<LayerPatch> PlanAll(string sceneText, ApproachPlan plan, out string after)
        {
            var patches = new List<LayerPatch> { Plan(sceneText, plan, out after) };
            if (!plan.BridgePlaced) return patches;
            foreach (string root in PlantingRoots)
            {
                SceneYaml scene = SceneYaml.Parse(after);
                LayerPatch clear = NineMileCreekGroundSteps.PadPlanting(scene, root, plan.Clearance, Step, "under the Route 91 river bridge");
                patches.Add(clear);
                if (!clear.IsEmpty) after = clear.Apply(scene).Render();
            }
            return patches;
        }

        static string F(float value) => value == 0f ? "0" : value.ToString("G9", CultureInfo.InvariantCulture);

        public static string Report(ApproachPlan plan)
        {
            var sb = new StringBuilder();
            if (!plan.BridgePlaced) sb.Append("The town bridge record is not placed: no approach stands.\n");
            foreach (Approach ap in plan.Approaches)
                sb.Append(ap.Id).Append(": at ").Append(ap.At.x.ToString("0.###", CultureInfo.InvariantCulture)).Append(", ")
                  .Append(ap.At.y.ToString("0.###", CultureInfo.InvariantCulture)).Append("; drawn from the deck end at ")
                  .Append(ap.DeckEdgeY.ToString("0.###", CultureInfo.InvariantCulture)).Append(" to ")
                  .Append(ap.FarEdgeY.ToString("0.###", CultureInfo.InvariantCulture)).Append(" past the road's end at ")
                  .Append(ap.Seat.y.ToString("0.###", CultureInfo.InvariantCulture)).Append("; sorts at ")
                  .Append(ap.SortY.ToString("0.###", CultureInfo.InvariantCulture)).Append(ap.Side < 0 ? " (in front of" : " (behind")
                  .Append(" the bridge's ").Append(plan.BridgeSortY.ToString("0.###", CultureInfo.InvariantCulture)).Append(")\n");
            foreach (string id in plan.Meets) sb.Append(id).Append(": the drawn deck already meets the road; nothing drawn.\n");
            if (plan.BridgePlaced)
                sb.Append("Planting cleared over x ").Append(plan.Clearance.xMin.ToString("0.###", CultureInfo.InvariantCulture)).Append("..")
                  .Append(plan.Clearance.xMax.ToString("0.###", CultureInfo.InvariantCulture)).Append(", y ")
                  .Append(plan.Clearance.yMin.ToString("0.###", CultureInfo.InvariantCulture)).Append("..")
                  .Append(plan.Clearance.yMax.ToString("0.###", CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }

        // =====================================================================================================
        //  The menu and the batch entries
        // =====================================================================================================

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Town bridge approaches (dry run)")]
        public static void DryRun() => Run(apply: false);

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Apply town bridge approaches")]
        public static void Apply() => Run(apply: true);

        public static void DryRunCli() => Cli(apply: false);
        public static void ApplyCli() => Cli(apply: true);

        /// <summary>Runs the step, then plans it again on the scene it leaves, which must be empty. Exits 1 on any refusal.</summary>
        static void Cli(bool apply)
        {
            try
            {
                Run(apply);
                if (apply)
                {
                    List<LayerPatch> again = PlanAll(File.ReadAllText(NineMileCreekLayerRefresh.ScenePath), PlanApproaches(), out _);
                    if (!again.All(p => p.IsEmpty)) throw new Refusal(Step + ": a second plan is not empty.");
                    Debug.Log("[" + Step + "] APPLIED; a second plan is empty.");
                }
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static LayerPatch Run(bool apply)
        {
            string path = NineMileCreekLayerRefresh.ScenePath;
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == path)
                        throw new Refusal("NineMileCreek is open. Close it before applying text patches.");
            string before = File.ReadAllText(path);
            ApproachPlan plan = PlanApproaches();
            List<LayerPatch> patches = PlanAll(before, plan, out string after);
            LayerPatch patch = patches[0];
            // idempotent: the same plan twice, and nothing left to do on the scene it writes
            List<LayerPatch> twice = PlanAll(before, PlanApproaches(), out string after2);
            if (twice.Count != patches.Count || twice.Select(p => p.ToYaml()).Where((y, i) => y != patches[i].ToYaml()).Any() || after2 != after)
                throw new Refusal(Step + ": two plans differ.");
            if (!PlanAll(after, PlanApproaches(), out _).All(p => p.IsEmpty)) throw new Refusal(Step + ": a second plan on the planned scene is not empty.");
            Directory.CreateDirectory(NineMileCreekKeyScenePieces.PatchFolder);
            var utf8 = new UTF8Encoding(false);
            string summary = string.Join("\n", patches.Select(p => p.Summary())) + "\n\n" + Report(plan)
                             + (apply ? "" : "DRY RUN: the scene was not written.\n");
            foreach (LayerPatch p in patches)
                File.WriteAllText(Path.Combine(NineMileCreekKeyScenePieces.PatchFolder, NineMileCreekGroundSteps.PatchFileName(p)), p.ToYaml(), utf8);
            File.WriteAllText(Path.Combine(NineMileCreekKeyScenePieces.PatchFolder, Step + ".summary.txt"), summary, utf8);
            if (apply && after != before) File.WriteAllText(path, after, utf8);
            Debug.Log("[" + Step + "] " + (apply ? "Applied" : "Dry run") + ":\n" + summary);
            return patch;
        }
    }
}
#endif
