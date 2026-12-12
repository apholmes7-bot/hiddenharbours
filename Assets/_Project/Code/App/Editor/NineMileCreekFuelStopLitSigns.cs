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
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using W = HiddenHarbours.App.Editor.NineMileCreekWharfLandSide;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The fuel stop's signs lit at night.</b> One named step, <c>30-fuel-stop-lit-signs</c>, writing one root,
    /// <c>NmcFuelStopLitSigns</c>, whole, as a text patch on the committed scene.
    ///
    /// <para><b>Why.</b> The fuel stop kit (<c>docs/art/rigs/fuel-stop</c>) bakes a glow sheet beside each lit piece's day
    /// sheet: the store's name and OPEN 24/7, the canopy's fascia and pump headers, the semi lane's fascia and pump
    /// headers, the pylon's name and OPEN 24/7, and the ice box's ICE. Each glow sheet has its day sheet's size, cells and
    /// pivots, transparent but for the lit tubes and letters. Its contract (<see cref="ContractPath"/>) lists them under
    /// each piece's <c>glow</c>. The day pieces stand on the forecourt (step 19); nothing placed their glow, so the
    /// signs went as dark as the walls at night.</para>
    ///
    /// <para><b>What it writes.</b> For every glow sheet of a contract piece whose day picture a drawn renderer under the
    /// fuel stop's root (<see cref="StationRoot"/>) shows, one object standing on that renderer's world point, holding
    /// the glow sprite of the same cell (renderer off in the scene file, so the editor shows the day; drawn over the
    /// night's darkness at <see cref="SceneLight.MaxSortingOrder"/>) and a <see cref="NightGlass"/> that shows it from
    /// dusk to dawn, as the wharf's lit windows are (step 29). The station is open around the clock (OPEN 24/7), so a
    /// sign the kit burns in opening hours burns all night too. The glow is its own root, not a child of the piece, so
    /// step 19 stays idempotent; the plan reads each piece where the scene stands it.</para>
    ///
    /// <para><b>What it leaves.</b> The kit's cast lights (a coloured wash per sign) are not stood: the forecourt's own
    /// lamps already fill the lamp pool budget (<see cref="LampShadowProfile.MaxPools"/>) here, and nine more candidates
    /// would take pools from the lot lights. A hidden renderer (the canopy's see-through ghost) is not a drawn piece.
    /// It checks each glow sprite has its day sprite's rect size, pivot and pixels per metre and lights that cell, the
    /// piece's renderer is unflipped and its chain unscaled and unrotated, and each sign is drawn once. It deletes
    /// nothing outside its own root, and writes no runtime code, save or Def.</para>
    /// </summary>
    public static class NineMileCreekFuelStopLitSigns
    {
        public const string Step = "30-fuel-stop-lit-signs";
        public const string RootName = "NmcFuelStopLitSigns";
        public const string ContractPath = "Assets/_Project/Art/Sprites/NineMileCreek/FuelStop/fuelStop.contract.json";
        public const string ContractSchema = "hidden-harbours/fuel-stop-contract@1";
        public const string PatchFolder = "artifacts/nmc-fuel-stop-lit-signs";
        /// <summary>The scene root whose pieces take their glow: the fuel stop (its forecourt stands under it).</summary>
        public const string StationRoot = NineMileCreekStation.RootName;
        /// <summary>A glow object's name: this and the kit's sign id (<c>store.open</c>). Not the piece object's own name:
        /// tests count a placed piece by its id in the scene text.</summary>
        public const string GlowPrefix = "litSign.";
        // A pivot read back from a sprite may differ from its twin by float rounding only: well under an art pixel.
        const float PivotTolerancePx = 0.01f;

        /// <summary>One lit sign: where it stands and the two sprites.</summary>
        public sealed class Sign
        {
            public string Id, Piece, PieceObject, DayPath, GlowPath;
            public Vector2 At;
            public Sprite Day, Glow;
            public string GlowName => GlowPrefix + Id;
        }

        public sealed class SignPlan
        {
            public readonly List<Sign> Signs = new List<Sign>();
            /// <summary>Contract signs whose piece no drawn renderer under <see cref="StationRoot"/> shows.</summary>
            public readonly List<string> NotAtTheStation = new List<string>();
            /// <summary>Pieces with glow that are drawn outside the station too (left dark: not this step's).</summary>
            public readonly List<string> DrawnElsewhere = new List<string>();
        }

        sealed class Glow
        {
            public string Sign, Sheet;
            public int[] LitPixels;
        }

        sealed class Entry
        {
            public string Key, Sheet;
            public readonly List<Glow> Glows = new List<Glow>();
        }

        // =====================================================================================================
        //  Read and verify
        // =====================================================================================================

        static List<Entry> ReadContract()
        {
            if (!File.Exists(ContractPath)) throw new Refusal($"{Step}: no {ContractPath}.");
            Json json = Json.Parse(File.ReadAllText(ContractPath), ContractPath);
            if (json.Get("schema")?.Text != ContractSchema) throw new Refusal($"{Step}: {ContractPath} is not {ContractSchema}.");
            var entries = new List<Entry>();
            foreach (Json p in json.Get("pieces").Items)
            {
                Json glow = p.Get("glow");
                if (glow == null) continue;
                var e = new Entry { Key = p.Get("key").Str(ContractPath + " key"), Sheet = p.Get("sheet").Str(ContractPath + " sheet") };
                // One glow is written as an object, several as a list.
                foreach (Json g in glow.Kind == Json.Of.Array ? glow.Items : new List<Json> { glow })
                    e.Glows.Add(new Glow
                    {
                        Sign = g.Get("sign").Str(e.Key + " glow sign"),
                        Sheet = g.Get("sheet").Str(e.Key + " glow sheet"),
                        LitPixels = g.Get("litPixels").Items.Select(n => n.Int(e.Key + " litPixels")).ToArray(),
                    });
                // An empty glow list (every unlit piece writes one) has nothing to light.
                if (e.Glows.Count > 0) entries.Add(e);
            }
            return entries;
        }

        static readonly Regex SpriteRefRx = new Regex(@"^\{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: 3\}$");

        /// <summary>The top root's name of a GameObject, and its world point (its transform chain, which must be plain).</summary>
        static (string root, Vector2 at) Standing(SceneYaml scene, Doc go)
        {
            Vector3 at = Vector3.zero;
            string root = null;
            for (Doc tr = scene.TransformOf(go); tr != null;)
            {
                if ((ParseVec3(tr.Field("m_LocalScale")) - Vector3.one).sqrMagnitude > 1e-8f || tr.Field("m_LocalRotation") != "{x: 0, y: 0, z: 0, w: 1}")
                    throw new Refusal($"{Step}: {go.Field("m_Name")}'s chain is scaled or turned.");
                at += ParseVec3(tr.Field("m_LocalPosition"));
                long father = tr.FieldRef("m_Father");
                if (father == 0) root = scene.Require(tr.FieldRef("m_GameObject"), "root").Field("m_Name");
                tr = father == 0 ? null : scene.Require(father, go.Field("m_Name") + " parent");
            }
            return (root, at);
        }

        public static SignPlan PlanSigns(SceneYaml scene)
        {
            var plan = new SignPlan();
            var renderers = scene.Docs.Where(d => d.ClassId == 212 && !d.Stripped && d.Field("m_Enabled") == "1").ToList();
            string folder = Path.GetDirectoryName(ContractPath).Replace('\\', '/');
            foreach (Entry e in ReadContract())
            {
                string dayPath = folder + "/" + e.Sheet + ".png";
                string dayGuid = AssetDatabase.AssetPathToGUID(dayPath);
                if (string.IsNullOrEmpty(dayGuid)) throw new Refusal($"{Step}: {dayPath} is not imported.");
                Sprite[] daySprites = AssetDatabase.LoadAllAssetsAtPath(dayPath).OfType<Sprite>().ToArray();
                int found = 0, elsewhere = 0;
                foreach (Doc sr in renderers)
                {
                    Match m = SpriteRefRx.Match(sr.Field("m_Sprite") ?? "");
                    if (!m.Success || m.Groups[2].Value != dayGuid) continue;
                    Doc go = scene.Require(sr.FieldRef("m_GameObject"), e.Key + " renderer");
                    var (root, at) = Standing(scene, go);
                    if (root != StationRoot) { elsewhere++; continue; }
                    string piece = go.Field("m_Name");
                    if (sr.Field("m_FlipX") != "0" || sr.Field("m_FlipY") != "0") throw new Refusal($"{Step}: {piece} is drawn flipped.");
                    long fileId = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    Sprite day = daySprites.SingleOrDefault(s => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out _, out long id) && id == fileId)
                        ?? throw new Refusal($"{Step}: {piece} draws sprite {fileId}, which {dayPath} does not hold.");
                    string cell = day.name.StartsWith(e.Sheet + "_", StringComparison.Ordinal) ? day.name.Substring(e.Sheet.Length + 1) : null;
                    if (!int.TryParse(cell, NumberStyles.None, CultureInfo.InvariantCulture, out int frame))
                        throw new Refusal($"{Step}: {day.name} is not a numbered cell of {e.Sheet}.");
                    foreach (Glow g in e.Glows)
                    {
                        if (frame >= g.LitPixels.Length || g.LitPixels[frame] <= 0)
                            throw new Refusal($"{Step}: {g.Sheet} lights nothing in cell {frame}, the one {piece} shows.");
                        string glowPath = folder + "/" + g.Sheet + ".png", glowName = g.Sheet + "_" + cell;
                        Sprite glow = AssetDatabase.LoadAllAssetsAtPath(glowPath).OfType<Sprite>().SingleOrDefault(s => s.name == glowName)
                            ?? throw new Refusal($"{Step}: {glowPath} holds no sprite {glowName} (is it imported?).");
                        if (glow.rect.size != day.rect.size || (glow.pivot - day.pivot).magnitude > PivotTolerancePx
                            || !Mathf.Approximately(glow.pixelsPerUnit, day.pixelsPerUnit))
                            throw new Refusal($"{Step}: {glowName} is not cut like {day.name} (size, pivot or pixels per metre).");
                        plan.Signs.Add(new Sign { Id = g.Sign, Piece = e.Key, PieceObject = piece, DayPath = dayPath, GlowPath = glowPath, At = at, Day = day, Glow = glow });
                    }
                    found++;
                }
                if (found == 0) plan.NotAtTheStation.AddRange(e.Glows.Select(g => g.Sign));
                if (found > 1) throw new Refusal($"{Step}: {e.Key} is drawn {found} times at the station; its signs need a name per piece.");
                if (elsewhere > 0) plan.DrawnElsewhere.Add(e.Key + " (" + elsewhere.ToString(CultureInfo.InvariantCulture) + ")");
            }
            plan.Signs.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return plan;
        }

        // =====================================================================================================
        //  The patch
        // =====================================================================================================

        /// <summary>A component's text with its own <c>m_Enabled</c> off: the scene file shows the day.</summary>
        static string Hidden(string componentYaml)
        {
            const string on = "\n  m_Enabled: 1\n";
            int at = componentYaml.IndexOf(on, StringComparison.Ordinal);
            if (at < 0) throw new Refusal($"{Step}: a component with no enabled flag to clear.");
            return componentYaml.Substring(0, at) + "\n  m_Enabled: 0\n" + componentYaml.Substring(at + on.Length);
        }

        public static LayerPatch Place(SceneYaml scene, SignPlan plan)
        {
            Doc current = W.ExistingRoot(scene, RootName);
            var ids = new IdAllocator(scene, current == null ? new HashSet<long>() : scene.SubtreeOf(current.FileId));
            long Alloc(string key) => ids.Next("nmc-fuel-stop-lit-signs/" + RootName + "/" + key);
            long go = Alloc("go"), tr = Alloc("tr");
            var wanted = new List<(string name, string text)>();
            var children = new List<long>();
            ObjRef material = new EditorKeySceneAssets().SpriteMaterial;
            ScriptRef nightGlass = W.Script("Assets/_Project/Code/Art/NightGlass.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.NightGlass");
            foreach (Sign s in plan.Signs)
            {
                string key = s.Id;
                long sg = Alloc(key + "/go"), st = Alloc(key + "/tr"), sr = Alloc(key + "/sprite"), ng = Alloc(key + "/night");
                wanted.Add((key + "/go", W.GameObjectYaml(sg, s.GlowName, new List<long> { st, sr, ng })));
                wanted.Add((key + "/tr", W.TransformYaml(st, sg, s.At, new List<long>(), tr)));
                wanted.Add((key + "/sprite", Hidden(W.SpriteRendererYaml(sr, sg, material, W.SpriteAsset(s.Glow), SceneLight.MaxSortingOrder))));
                wanted.Add((key + "/night", W.MonoBehaviourYaml(ng, sg, nightGlass, new[] {
                    "  _glass: {fileID: " + sr.ToString(CultureInfo.InvariantCulture) + "}" })));
                children.Add(st);
            }
            wanted.Insert(0, (RootName + "/go", W.GameObjectYaml(go, RootName, new[] { tr })));
            wanted.Insert(1, (RootName + "/tr", W.TransformYaml(tr, go, Vector2.zero, children, 0)));
            return W.WriteRoot(scene, RootName, go, wanted, Step);
        }

        /// <summary>The patch on <paramref name="sceneText"/> and, in <paramref name="after"/>, the scene it writes.</summary>
        public static LayerPatch Plan(string sceneText, out string after, out SignPlan plan)
        {
            SceneYaml scene = SceneYaml.Parse(sceneText);
            plan = PlanSigns(scene);
            LayerPatch patch = Place(scene, plan);
            after = patch.IsEmpty ? sceneText : patch.Apply(scene).Render();
            return patch;
        }

        public static string Report(SignPlan plan)
        {
            var sb = new StringBuilder();
            sb.Append(plan.Signs.Count.ToString(CultureInfo.InvariantCulture)).Append(" signs take their glow:\n");
            foreach (Sign s in plan.Signs)
                sb.Append("  ").Append(s.GlowName).Append(": ").Append(s.Glow.name).Append(" over ").Append(s.Day.name)
                  .Append(" (").Append(s.PieceObject).Append(") at (")
                  .Append(s.At.x.ToString("0.###", CultureInfo.InvariantCulture)).Append(", ")
                  .Append(s.At.y.ToString("0.###", CultureInfo.InvariantCulture)).Append(")\n");
            if (plan.NotAtTheStation.Count > 0)
                sb.Append("Not at the station (no piece drawn under ").Append(StationRoot).Append("): ")
                  .Append(string.Join(", ", plan.NotAtTheStation)).Append('\n');
            if (plan.DrawnElsewhere.Count > 0)
                sb.Append("Also drawn outside the station, left dark: ").Append(string.Join(", ", plan.DrawnElsewhere)).Append('\n');
            return sb.ToString();
        }

        // =====================================================================================================
        //  The menu and the batch entries
        // =====================================================================================================

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Fuel stop lit signs (dry run)")]
        public static void DryRun() => Run(apply: false);

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Apply fuel stop lit signs")]
        public static void Apply() => Run(apply: true);

        public static void DryRunCli() => Cli(() => Run(apply: false));

        /// <summary>Applies the step, then applies it again: the second run must leave the scene's bytes as the first left
        /// them, and a third plan must be empty. Writes both hashes beside the patches.</summary>
        public static void ApplyTwiceCli() => Cli(() =>
        {
            Run(apply: true);
            string first = Sha(NineMileCreekLayerRefresh.ScenePath);
            Run(apply: true);
            string second = Sha(NineMileCreekLayerRefresh.ScenePath);
            File.WriteAllText(Path.Combine(PatchFolder, Step + ".apply-twice.txt"), first + "\n" + second + "\n", new UTF8Encoding(false));
            if (first != second) throw new Refusal(Step + ": the second apply changed the scene's bytes.");
            if (!Plan(File.ReadAllText(NineMileCreekLayerRefresh.ScenePath), out _, out _).IsEmpty)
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
            try
            {
                run();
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
            LayerPatch patch = Plan(before, out string after, out SignPlan plan);
            // idempotent: the same plan twice, and nothing left to do on the scene it writes
            LayerPatch twice = Plan(before, out string after2, out _);
            if (twice.ToYaml() != patch.ToYaml() || after2 != after) throw new Refusal(Step + ": two plans differ.");
            if (!Plan(after, out _, out _).IsEmpty) throw new Refusal(Step + ": a second plan on the planned scene is not empty.");
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            string summary = patch.Summary() + "\n\n" + Report(plan) + (apply ? "" : "DRY RUN: the scene was not written.\n");
            File.WriteAllText(Path.Combine(PatchFolder, NineMileCreekGroundSteps.PatchFileName(patch)), patch.ToYaml(), utf8);
            File.WriteAllText(Path.Combine(PatchFolder, Step + ".summary.txt"), summary, utf8);
            if (apply && after != before) File.WriteAllText(path, after, utf8);
            Debug.Log("[" + Step + "] " + (apply ? "Applied" : "Dry run") + ":\n" + summary);
            return patch;
        }
    }
}
#endif
