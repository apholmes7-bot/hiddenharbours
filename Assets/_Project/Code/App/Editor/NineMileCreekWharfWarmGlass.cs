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
    /// <b>The wharf's windows lit at night.</b> One named step, <c>29-wharf-warm-glass</c>, writing one root,
    /// <c>NmcWharfWarmGlass</c>, whole, as a text patch on the committed scene.
    ///
    /// <para><b>Why.</b> The warm-glass kit (<c>docs/art/rigs/nmc-warm-glass</c>) baked a lit-window overlay (<c>_glow</c>)
    /// for every creek building with glass: warm panes only, the day picture's exact size, rect and pivot per sprite. Its
    /// manifest (<see cref="ManifestPath"/>) lists each building's day picture, its overlay, and which overlay sprite goes
    /// with which day sprite. Nothing placed the wharf's overlays: the sheds, stores, fish market, harbour office,
    /// restaurant and the boat yard's shed showed dark glass at night.</para>
    ///
    /// <para><b>What it writes.</b> For every day picture of a manifest building that a renderer under the wharf's roots
    /// (<see cref="BuildingRoots"/>) draws, one object standing on that renderer's world point, holding the matching overlay
    /// sprite (renderer off in the scene file, so the editor shows the day; drawn over the night's darkness at
    /// <see cref="SceneLight.MaxSortingOrder"/>) and a <see cref="NightGlass"/> that shows it from dusk to dawn, the same
    /// way the key scene pieces' <c>litGlass</c> does. The glass is its own root, not a child of the building, so the steps
    /// that write the buildings stay idempotent; the plan reads each building where the scene stands it, so a re-run after
    /// a building moves follows it.</para>
    ///
    /// <para><b>What it checks.</b> Each overlay sprite has its day sprite's rect size, pivot and pixels per metre (so every
    /// pane lands on its drawn window), the building's renderer is unflipped and its chain unscaled and unrotated, and each
    /// building is drawn once. It deletes nothing outside its own root, and writes no runtime code, save or Def.</para>
    /// </summary>
    public static class NineMileCreekWharfWarmGlass
    {
        public const string Step = "29-wharf-warm-glass";
        public const string RootName = "NmcWharfWarmGlass";
        public const string ManifestPath = "docs/art/rigs/nmc-warm-glass/glow.manifest.json";
        public const string ManifestSchema = "hidden-harbours/nmc-warm-glass-manifest@1";
        public const string PatchFolder = "artifacts/nmc-wharf-warm-glass";
        /// <summary>The scene roots whose buildings take glass: the wharf's land side and its boat yard.</summary>
        public static readonly string[] BuildingRoots = { "NmcWharfLandSide", "NmcWharfBoatYard" };
        /// <summary>A glass object's name: this and its overlay's building in the kit manifest (the day picture's name).
        /// Not the building object's own name: tests count a placed piece by its id in the scene text.</summary>
        public const string GlassPrefix = "litGlass.";
        // A pivot read back from a sprite may differ from its twin by float rounding only: well under an art pixel.
        const float PivotTolerancePx = 0.01f;

        /// <summary>One building's lit glass: where it stands and the two sprites.</summary>
        public sealed class Pane
        {
            public string Building, Manifest, DayPath, GlowPath;
            public Vector2 At;
            public Sprite Day, Glow;
            public string GlassName => GlassPrefix + Manifest;
        }

        public sealed class GlassPlan
        {
            public readonly List<Pane> Panes = new List<Pane>();
            /// <summary>Manifest buildings no renderer under <see cref="BuildingRoots"/> draws (not on the wharf).</summary>
            public readonly List<string> NotOnTheWharf = new List<string>();
        }

        sealed class Entry
        {
            public string Name, Day, Glow;
            public readonly Dictionary<string, string> GlowFor = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        // =====================================================================================================
        //  Read and verify
        // =====================================================================================================

        static List<Entry> ReadManifest()
        {
            if (!File.Exists(ManifestPath)) throw new Refusal($"{Step}: no {ManifestPath}.");
            Json json = Json.Parse(File.ReadAllText(ManifestPath), ManifestPath);
            if (json.Get("schema")?.Text != ManifestSchema) throw new Refusal($"{Step}: {ManifestPath} is not {ManifestSchema}.");
            var entries = new List<Entry>();
            foreach (Json b in json.Get("buildings").Items)
            {
                var e = new Entry
                {
                    Name = b.Get("name").Str(ManifestPath + " name"),
                    Day = b.Get("day").Str(ManifestPath + " day"),
                    Glow = b.Get("glow").Str(ManifestPath + " glow"),
                };
                foreach (Json s in b.Get("sprites").Items)
                    e.GlowFor.Add(s.Get("day").Str(e.Name + " sprite day"), s.Get("glow").Str(e.Name + " sprite glow"));
                entries.Add(e);
            }
            foreach (var shed in NmcTownLayer.Wharf.pieces.Where(p => p.role == "building"))
            {
                var e = entries.Single(x => x.Name == shed.replaces.Single());
                e.Day = NmcTownLayer.Art + shed.picture + ".png";
                e.Glow = NmcTownLayer.Art + shed.picture + "_night.png";
                e.GlowFor.Clear();
                e.GlowFor.Add(shed.picture, shed.picture + "_night");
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

        public static GlassPlan PlanGlass(SceneYaml scene)
        {
            var plan = new GlassPlan();
            var roots = new HashSet<string>(BuildingRoots, StringComparer.Ordinal);
            var renderers = scene.Docs.Where(d => d.ClassId == 212 && !d.Stripped).ToList();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Entry e in ReadManifest())
            {
                string dayGuid = AssetDatabase.AssetPathToGUID(e.Day);
                if (string.IsNullOrEmpty(dayGuid)) throw new Refusal($"{Step}: {e.Day} is not imported.");
                Sprite[] daySprites = AssetDatabase.LoadAllAssetsAtPath(e.Day).OfType<Sprite>().ToArray();
                Sprite[] glowSprites = AssetDatabase.LoadAllAssetsAtPath(e.Glow).OfType<Sprite>().ToArray();
                int found = 0;
                foreach (Doc sr in renderers)
                {
                    Match m = SpriteRefRx.Match(sr.Field("m_Sprite") ?? "");
                    if (!m.Success || m.Groups[2].Value != dayGuid) continue;
                    Doc go = scene.Require(sr.FieldRef("m_GameObject"), e.Name + " renderer");
                    var (root, at) = Standing(scene, go);
                    if (!roots.Contains(root)) continue;
                    string building = go.Field("m_Name");
                    if (!seen.Add(building)) throw new Refusal($"{Step}: {building} draws more than one lit-glass picture.");
                    if (sr.Field("m_FlipX") != "0" || sr.Field("m_FlipY") != "0") throw new Refusal($"{Step}: {building} is drawn flipped.");
                    long fileId = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    Sprite day = daySprites.SingleOrDefault(s => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out _, out long id) && id == fileId)
                        ?? throw new Refusal($"{Step}: {building} draws sprite {fileId}, which {e.Day} does not hold.");
                    if (!e.GlowFor.TryGetValue(day.name, out string glowName))
                        throw new Refusal($"{Step}: the manifest gives {day.name} no overlay.");
                    Sprite glow = glowSprites.SingleOrDefault(s => s.name == glowName)
                        ?? throw new Refusal($"{Step}: {e.Glow} holds no sprite {glowName} (is it imported?).");
                    if (glow.rect.size != day.rect.size || (glow.pivot - day.pivot).magnitude > PivotTolerancePx
                        || !Mathf.Approximately(glow.pixelsPerUnit, day.pixelsPerUnit))
                        throw new Refusal($"{Step}: {glowName} is not cut like {day.name} (size, pivot or pixels per metre).");
                    plan.Panes.Add(new Pane { Building = building, Manifest = e.Name, DayPath = e.Day, GlowPath = e.Glow, At = at, Day = day, Glow = glow });
                    found++;
                }
                if (found == 0) plan.NotOnTheWharf.Add(e.Name);
                if (found > 1) throw new Refusal($"{Step}: {e.Name} is drawn {found} times on the wharf; its glass needs a name per building.");
            }
            plan.Panes.Sort((a, b) => string.CompareOrdinal(a.Building, b.Building));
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

        public static LayerPatch Place(SceneYaml scene, GlassPlan plan)
        {
            Doc current = W.ExistingRoot(scene, RootName);
            var ids = new IdAllocator(scene, current == null ? new HashSet<long>() : scene.SubtreeOf(current.FileId));
            long Alloc(string key) => ids.Next("nmc-warm-glass/" + RootName + "/" + key);
            long go = Alloc("go"), tr = Alloc("tr");
            var wanted = new List<(string name, string text)>();
            var children = new List<long>();
            ObjRef material = new EditorKeySceneAssets().SpriteMaterial;
            ScriptRef nightGlass = W.Script("Assets/_Project/Code/Art/NightGlass.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.NightGlass");
            foreach (Pane p in plan.Panes)
            {
                string key = p.Building;
                long pg = Alloc(key + "/go"), pt = Alloc(key + "/tr"), sr = Alloc(key + "/sprite"), ng = Alloc(key + "/night");
                wanted.Add((key + "/go", W.GameObjectYaml(pg, p.GlassName, new List<long> { pt, sr, ng })));
                wanted.Add((key + "/tr", W.TransformYaml(pt, pg, p.At, new List<long>(), tr)));
                wanted.Add((key + "/sprite", Hidden(W.SpriteRendererYaml(sr, pg, material, W.SpriteAsset(p.Glow), SceneLight.MaxSortingOrder))));
                wanted.Add((key + "/night", W.MonoBehaviourYaml(ng, pg, nightGlass, new[] {
                    "  _glass: {fileID: " + sr.ToString(CultureInfo.InvariantCulture) + "}" })));
                children.Add(pt);
            }
            wanted.Insert(0, (RootName + "/go", W.GameObjectYaml(go, RootName, new[] { tr })));
            wanted.Insert(1, (RootName + "/tr", W.TransformYaml(tr, go, Vector2.zero, children, 0)));
            return W.WriteRoot(scene, RootName, go, wanted, Step);
        }

        /// <summary>The patch on <paramref name="sceneText"/> and, in <paramref name="after"/>, the scene it writes.</summary>
        public static LayerPatch Plan(string sceneText, out string after, out GlassPlan plan)
        {
            SceneYaml scene = SceneYaml.Parse(sceneText);
            plan = PlanGlass(scene);
            LayerPatch patch = Place(scene, plan);
            after = patch.IsEmpty ? sceneText : patch.Apply(scene).Render();
            return patch;
        }

        public static string Report(GlassPlan plan)
        {
            var sb = new StringBuilder();
            sb.Append(plan.Panes.Count.ToString(CultureInfo.InvariantCulture)).Append(" buildings take lit glass:\n");
            foreach (Pane p in plan.Panes)
                sb.Append("  ").Append(p.GlassName).Append(": ").Append(p.Glow.name).Append(" over ").Append(p.Day.name)
                  .Append(" at (").Append(p.At.x.ToString("0.###", CultureInfo.InvariantCulture)).Append(", ")
                  .Append(p.At.y.ToString("0.###", CultureInfo.InvariantCulture)).Append(")\n");
            if (plan.NotOnTheWharf.Count > 0)
                sb.Append("Not on the wharf (no picture drawn under ").Append(string.Join(", ", BuildingRoots)).Append("): ")
                  .Append(string.Join(", ", plan.NotOnTheWharf)).Append('\n');
            return sb.ToString();
        }

        // =====================================================================================================
        //  The menu and the batch entries
        // =====================================================================================================

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Wharf warm glass (dry run)")]
        public static void DryRun() => Run(apply: false);

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Apply wharf warm glass")]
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
            LayerPatch patch = Plan(before, out string after, out GlassPlan plan);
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
