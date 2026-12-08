#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The villagers' own outfits, in a placed scene.</b> A region scene holds its own reference to the visual each
    /// villager was placed with (<see cref="IsoCharacterSprite"/> <c>_visual</c>, and the renderer's first cell), so a
    /// villager whose <see cref="NpcDef.Build"/> now wears its own outfit keeps drawing the old body until that one
    /// reference moves. This step moves it, and nothing else:
    /// <list type="bullet">
    /// <item>for every placed villager (found by the <see cref="Interactable"/> naming its NpcDef) whose build wears a
    /// villager outfit, <c>_visual</c> and the renderer's first cell are pointed at the outfit's visual;</item>
    /// <item>a villager whose build changes a person colour the outfit keeps from its base (hair, trim) gets one
    /// <see cref="CastFigureColours"/>, which paints those materials over the outfit at run time; a villager that no
    /// longer needs it loses it.</item>
    /// </list>
    /// One patch per scene root that holds such a villager. The keepers' root is left to the keepers step, which writes
    /// it whole and dresses its keepers from their NpcDef the same way (visual and <see cref="CastFigureColours"/>); the
    /// runner re-plans that step with this one. Scene-agnostic: run on St Peters and on Nine Mile Creek
    /// (<see cref="VillagerOutfitsRefresh"/>). A second plan on the patched scene is empty.
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string VillagerOutfitsStep = "VillagerOutfits";

        /// <summary>One villager's dress as the step reads it: plain values, so a test can plan with no assets.</summary>
        public sealed class VillagerDress
        {
            /// <summary>The NpcDef asset's name (the placed GameObject is named after it).</summary>
            public string Name;
            public string NpcGuid;
            public ObjRef Visual;
            public ObjRef Build;
            /// <summary>The base preset the outfit is baked over, when the build paints a person colour over it;
            /// null when the outfit's own colours are the build's.</summary>
            public string RepaintOver;
        }

        public interface IVillagerOutfitAssets
        {
            IReadOnlyList<VillagerDress> Villagers();
            /// <summary>The cell a placed villager is seeded with: the visual's first idle cell at that heading.</summary>
            SpriteRef Seed(ObjRef visual, float headingDegrees);
            /// <summary>True when the visual draws this sprite (an outfit draws its base's sheets, so the cell a
            /// villager already holds usually stays).</summary>
            bool Draws(ObjRef visual, ObjRef sprite);
            ScriptRef ScriptFor(Type type);
        }

        /// <summary>The editor's answer: every NpcDef whose build wears a villager outfit (a
        /// <see cref="Tools.RigBaking.CharacterOutfits"/> key that is not a core preset).</summary>
        public sealed class EditorVillagerOutfitAssets : IVillagerOutfitAssets
        {
            public const string NpcFolder = "Assets/_Project/Data/NPCs";
            readonly EditorVillageLightAssets _scripts = new EditorVillageLightAssets();
            public ScriptRef ScriptFor(Type type) => _scripts.ScriptFor(type);

            public IReadOnlyList<VillagerDress> Villagers()
            {
                var list = new List<VillagerDress>();
                foreach (string guid in AssetDatabase.FindAssets("t:NpcDef", new[] { NpcFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    CharacterBuildDef build = AssetDatabase.LoadAssetAtPath<NpcDef>(path)?.Build;
                    if (!WearsAVillagerOutfit(build, out _)) continue;
                    if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(build.Visual, out string vg, out long vid) ||
                        !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(build, out string bg, out long bid))
                        throw new Refusal($"{VillagerOutfitsStep}: {path}'s build or visual is not an asset.");
                    list.Add(new VillagerDress
                    {
                        Name = Path.GetFileNameWithoutExtension(path), NpcGuid = guid,
                        Visual = new ObjRef(vid, vg, 2), Build = new ObjRef(bid, bg, 2),
                        RepaintOver = RepaintBaseFor(build),
                    });
                }
                return list.OrderBy(d => d.Name, StringComparer.Ordinal).ToList();
            }

            /// <summary>True when the build wears a villager outfit (a <see cref="Tools.RigBaking.CharacterOutfits"/>
            /// key that is not a core preset) with a visual to draw it; <paramref name="basePreset"/> is the outfit's
            /// base.</summary>
            public static bool WearsAVillagerOutfit(CharacterBuildDef build, out string basePreset)
            {
                basePreset = null;
                if (build == null || build.Visual == null || string.IsNullOrEmpty(build.Preset)) return false;
                if (CharacterBuildsBuilder.Presets.Any(p => p.preset == build.Preset)) return false;
                Tools.RigBaking.CharacterOutfits.Outfit outfit =
                    Tools.RigBaking.CharacterOutfits.All.FirstOrDefault(o => o.Key == build.Preset);
                if (outfit == null) return false;
                basePreset = outfit.BasePreset;
                return true;
            }

            /// <summary>The base preset to paint the build's person colours over its outfit from, or null when the
            /// outfit's skin already holds every colour the build names (or the build wears no villager outfit).</summary>
            public static string RepaintBaseFor(CharacterBuildDef build) =>
                WearsAVillagerOutfit(build, out string basePreset) &&
                NeedsRepaint(CharacterBuilderDef.LoadShipped(), build, basePreset) ? basePreset : null;

            /// <summary>True when painting the build over the outfit's skin changes any colour the skin holds.</summary>
            public static bool NeedsRepaint(CharacterBuilderDef builder, CharacterBuildDef build, string basePreset)
            {
                CharacterSkinDef skin = build.Visual.Skin;
                if (skin == null) throw new Refusal($"{VillagerOutfitsStep}: {build.Id}'s visual has no skin.");
                if (!CharacterBuilder.TryRepaint(builder, skin, basePreset, build, out Color32[][] colours, out string why))
                    throw new Refusal($"{VillagerOutfitsStep}: {build.Id} cannot be painted over '{basePreset}': {why}");
                for (int m = 0; m < colours.Length; m++)
                {
                    Color32[] was = skin.Materials[m].Colors;
                    for (int i = 0; i < was.Length; i++)
                        if (was[i].r != colours[m][i].r || was[i].g != colours[m][i].g || was[i].b != colours[m][i].b ||
                            was[i].a != colours[m][i].a) return true;
                }
                return false;
            }

            public bool Draws(ObjRef visual, ObjRef sprite)
            {
                var def = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(AssetDatabase.GUIDToAssetPath(visual.Guid));
                if (def == null || string.IsNullOrEmpty(sprite.Guid)) return false;
                foreach (Sprite s in EditorUtility.CollectDependencies(new UnityEngine.Object[] { def }).OfType<Sprite>())
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string g, out long id) && g == sprite.Guid && id == sprite.FileId)
                        return true;
                return false;
            }

            public SpriteRef Seed(ObjRef visual, float headingDegrees)
            {
                var def = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(AssetDatabase.GUIDToAssetPath(visual.Guid));
                if (def == null) throw new Refusal($"{VillagerOutfitsStep}: no visual {visual.Guid}.");
                Sprite first = def.SpriteFor(CharacterGait.Idle, def.FacingRowFor(headingDegrees), 0);
                if (first == null) throw new Refusal($"{VillagerOutfitsStep}: {def.Id} has no idle cell to seed with.");
                return EditorShoreRockSprites.RefOf(first);
            }
        }

        /// <summary>Plan the step on one scene: one sealed patch per root that holds a villager to dress.</summary>
        public static List<LayerPatch> PlanVillagerOutfits(SceneYaml scene, string sceneKey, IVillagerOutfitAssets assets)
        {
            var byGuid = new Dictionary<string, VillagerDress>(StringComparer.Ordinal);
            foreach (VillagerDress v in assets.Villagers()) byGuid[v.NpcGuid] = v;

            var placed = new List<(Doc go, VillagerDress dress)>();
            foreach (Doc d in scene.Docs)
            {
                if (d.Stripped || !d.IsScript(typeof(Interactable).FullName)) continue;
                string guid = ObjRef.Parse(d.Field("_npc")).Guid;
                if (guid == null || !byGuid.TryGetValue(guid, out VillagerDress v)) continue;
                placed.Add((scene.Require(d.FieldRef("m_GameObject"), v.Name), v));
            }

            var patches = new Dictionary<long, LayerPatch>();
            var order = new List<long>();
            var ids = new IdAllocator(scene);
            ScriptRef? paintScript = null;
            foreach (var (go, v) in placed.OrderBy(p => p.go.FileId))
            {
                Doc root = VillagerRootOf(scene, go);
                // The keepers' root is written whole by its own step, which dresses its keepers the same way
                // (visual and colours from the NpcDef): re-plan that step for them, never patch under it.
                if (root.Field("m_Name") == KeepersRootName) continue;
                if (!patches.TryGetValue(root.FileId, out LayerPatch patch))
                {
                    patches[root.FileId] = patch = new LayerPatch(VillagerOutfitsStep, root.Field("m_Name"), root.FileId);
                    order.Add(root.FileId);
                }
                string who = go.Field("m_Name");
                List<Doc> comps = scene.ComponentsOf(go);
                Doc iso = OneOf(comps, d => d.IsScript(typeof(IsoCharacterSprite).FullName), who, "IsoCharacterSprite");
                Doc sr = OneOf(comps, d => d.ClassId == SpriteRendererClass, who, "SpriteRenderer");
                var paints = comps.Where(d => d.IsScript(typeof(CastFigureColours).FullName)).ToList();
                if (paints.Count > 1) throw new Refusal($"{VillagerOutfitsStep}: {who} holds {paints.Count} CastFigureColours.");
                Doc paint = paints.FirstOrDefault();

                if (!ObjRef.Parse(iso.Field("_visual")).SameTarget(v.Visual))
                {
                    patch.Edit(iso, SetField(iso.Text, "_visual", v.Visual.Yaml), who + "/IsoCharacterSprite (wears its own outfit)");
                    string heading = iso.Field("_initialHeadingDegrees");
                    if (!assets.Draws(v.Visual, ObjRef.Parse(sr.Field("m_Sprite"))))
                    {
                        SpriteRef seed = assets.Seed(v.Visual, string.IsNullOrEmpty(heading) ? 180f : ParseFloat(heading));
                        patch.Edit(sr, SetField(SetField(sr.Text, "m_Sprite", seed.Sprite.Yaml), "m_Size", Vec2Yaml(seed.Size)),
                                   who + "/SpriteRenderer (seeded with the outfit's first cell)");
                    }
                    patch.Note(who, "wears its own outfit", $"{sceneKey}: _visual {iso.Field("_visual")} -> {v.Visual.Yaml}");
                }

                if (v.RepaintOver != null)
                {
                    ScriptRef script = paintScript ?? (paintScript = assets.ScriptFor(typeof(CastFigureColours))).Value;
                    long id = paint?.FileId ?? ids.Next($"{VillagerOutfitsStep}/{sceneKey}/{who}/{go.FileId}/CastFigureColours");
                    string text = MonoBehaviourYaml(id, go.FileId, script, new[]
                    {
                        "  _build: " + v.Build.Yaml, "  _basePreset: " + Plain(v.RepaintOver),
                    });
                    if (paint == null)
                    {
                        patch.Add(text, who + "/CastFigureColours");
                        patch.Edit(go, WithComponentListed(go.Text, id), who + " (gains CastFigureColours)");
                        patch.Note(who, "paints its own person colours over the outfit", "over " + v.RepaintOver);
                    }
                    else patch.Edit(paint, text, who + "/CastFigureColours");
                }
                else if (paint != null)
                {
                    patch.Delete(paint, who + "/CastFigureColours");
                    patch.Edit(go, WithComponentUnlisted(go.Text, paint.FileId), who + " (loses CastFigureColours)");
                    patch.Note(who, "no longer paints over its outfit");
                }
            }
            return order.Select(r => patches[r].Seal(scene)).ToList();
        }

        static Doc VillagerRootOf(SceneYaml scene, Doc go)
        {
            Doc tr = scene.TransformOf(go);
            for (int depth = 0; depth < 64; depth++)
            {
                long father = tr.FieldRef("m_Father");
                if (father == 0) return scene.Require(tr.FieldRef("m_GameObject"), "a villager's root");
                tr = scene.Require(father, "a villager's parent transform");
            }
            throw new Refusal($"{VillagerOutfitsStep}: '{go.Field("m_Name")}' hangs more than 64 deep.");
        }

        static Doc OneOf(List<Doc> comps, Func<Doc, bool> match, string who, string what)
        {
            var hits = comps.Where(match).ToList();
            if (hits.Count != 1) throw new Refusal($"{VillagerOutfitsStep}: {who} holds {hits.Count} {what} components; the step needs one.");
            return hits[0];
        }

        static string WithComponentListed(string goText, long component)
        {
            var lines = new List<string>(goText.Split('\n'));
            int head = lines.IndexOf("  m_Component:");
            if (head < 0) throw new Refusal($"{VillagerOutfitsStep}: {lines[0]} has no component list.");
            int end = head + 1;
            while (end < lines.Count && lines[end].StartsWith("  - component: ", StringComparison.Ordinal)) end++;
            lines.Insert(end, "  - component: {fileID: " + Id(component) + "}");
            return string.Join("\n", lines);
        }

        static string WithComponentUnlisted(string goText, long component)
        {
            string entry = "  - component: {fileID: " + Id(component) + "}";
            var lines = goText.Split('\n').ToList();
            if (lines.Count(l => l == entry) != 1) throw new Refusal($"{VillagerOutfitsStep}: {lines[0]} does not list &{component} once.");
            lines.Remove(entry);
            return string.Join("\n", lines);
        }
    }

    /// <summary>
    /// <b>The villager-outfits layer refresh, per scene.</b> Plans <see cref="StPetersLayerRefresh.PlanVillagerOutfits"/>
    /// on St Peters and on Nine Mile Creek from the committed scene text and writes each patch to its folder. The dry run
    /// writes only the patches; the scene is never rebuilt and never saved by the editor.
    /// </summary>
    public static class VillagerOutfitsRefresh
    {
        public const string NineMileCreekScenePath = "Assets/_Project/Scenes/NineMileCreek.unity";

        public static readonly (string Key, string Path, string Folder)[] Scenes =
        {
            ("st-peters", StPetersLayerRefresh.ScenePath, "artifacts/villager-outfits/st-peters"),
            ("nine-mile-creek", NineMileCreekScenePath, "artifacts/villager-outfits/nine-mile-creek"),
        };

        [MenuItem("Hidden Harbours/World/Villager Outfits (dry run)")]
        public static void DryRun() => Run(false);

        [MenuItem("Hidden Harbours/World/Villager Outfits (apply)")]
        public static void Apply() => Run(true);

        /// <summary>The <c>-executeMethod</c> entry for the dry run. Exits 1 on any refusal.</summary>
        public static void DryRunBatch() => HeronViewRoutinesBuilder.RunCli(() => Run(false));

        /// <summary>The <c>-executeMethod</c> entry that applies the patches to both scene files as text. Exits 1 on any
        /// refusal; a second dry run afterwards must plan nothing.</summary>
        public static void ApplyBatch() => HeronViewRoutinesBuilder.RunCli(() => Run(true));

        /// <summary>The step's patches on one scene. On St Peters the keepers step is re-planned with them: its root is
        /// written whole by that step, which dresses its keepers from their NpcDef the same way.</summary>
        public static List<StPetersLayerRefresh.LayerPatch> Plan(StPetersLayerRefresh.SceneYaml scene, string key,
                                                                 StPetersLayerRefresh.IVillagerOutfitAssets assets)
        {
            List<StPetersLayerRefresh.LayerPatch> patches = StPetersLayerRefresh.PlanVillagerOutfits(scene, key, assets);
            if (key == Scenes[0].Key)
            {
                StPetersLayerRefresh.LayerPatch keepers = StPetersLayerRefresh.Keepers(scene, StPetersLayerRefresh.LoadKeeperPosts(),
                                                                                      new StPetersLayerRefresh.EditorKeeperAssets());
                if (!keepers.IsEmpty) patches.Add(keepers);
            }
            return patches;
        }

        public static Dictionary<string, List<StPetersLayerRefresh.LayerPatch>> Run(bool apply)
        {
            var assets = new StPetersLayerRefresh.EditorVillagerOutfitAssets();
            var all = new Dictionary<string, List<StPetersLayerRefresh.LayerPatch>>();
            var utf8 = new UTF8Encoding(false);
            var report = new StringBuilder();
            foreach (var (key, path, folder) in Scenes)
            {
                if (apply)
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                        if (SceneManager.GetSceneAt(i).path == path)
                            throw new StPetersLayerRefresh.Refusal($"{path} is open. Close it before applying text patches.");
                string before = File.ReadAllText(path);
                var scene = StPetersLayerRefresh.SceneYaml.Parse(before);
                List<StPetersLayerRefresh.LayerPatch> patches = Plan(scene, key, assets);
                Directory.CreateDirectory(folder);
                foreach (string stale in Directory.GetFiles(folder, "*.yaml")) File.Delete(stale);
                string after = before;
                for (int n = 0; n < patches.Count; n++)
                {
                    File.WriteAllText(Path.Combine(folder, $"{n:00}.{patches[n].Step}.{patches[n].Root}.yaml"),
                                      patches[n].ToYaml(), utf8);
                    after = patches[n].ApplyTo(after);
                    report.Append(key).Append(": ").Append(patches[n].Summary()).Append('\n');
                }
                if (patches.Count == 0) report.Append(key).Append(": nothing to change\n");
                if (apply && after != before) File.WriteAllText(path, after, utf8);
                all[key] = patches;
            }
            Directory.CreateDirectory("artifacts/villager-outfits");
            File.WriteAllText("artifacts/villager-outfits/summary.txt", report.ToString(), utf8);
            if (apply) AssetDatabase.Refresh();
            Debug.Log($"[VillagerOutfits] {(apply ? "Applied" : "Dry run")}:\n{report}");
            return all;
        }
    }
}
#endif
