#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern's front door opens</b>: ONE named step on the tavern prefab (<see cref="StPetersTavern.PrefabPath"/>),
    /// dry run first, that stands the door and nothing else.
    /// <list type="bullet">
    /// <item><b>The art.</b> The open door strip baked from the house rig (<c>docs/art/st-peters-tavern/bake_tavern_door.mjs</c>,
    /// <see cref="Stem"/> and its three light channels) imported as the shell's sheets are: sprites at 32 px a metre,
    /// point filtered, uncompressed, one sprite a frame, each pivoted so the frame lands on the shell's door when both
    /// stand at the building's point; the channels linear, the emitter one byte.</item>
    /// <item><b>The door's numbers</b>, <see cref="DoorDefPath"/> (<see cref="DoorLeafDef"/>, <see cref="DoorId"/>), made once
    /// with the class defaults and never overwritten: the owner tunes it.</item>
    /// <item><b>The leaf</b> (<see cref="LeafName"/>), a child at the building's point drawing the open pictures one order
    /// over the shell with the shell's material and the strip's light channels, run by a <see cref="DoorLeaf"/> on the
    /// root; its glass and doorway glow with the shell's ground floor (<see cref="TavernLamps"/>).</item>
    /// <item><b>The light through it</b>: a steady window spill (<see cref="LightPresets.Kind.WindowGlow"/>, pool only) on
    /// the step in front of the door, by <see cref="TavernDef"/>'s door-spill numbers, under a parent
    /// (<see cref="SpillName"/>) the tavern's lamps switch; the door switches the light itself while it is open.</item>
    /// </list>
    /// <para>The scene is not touched: it holds an instance of the prefab. Applying twice writes nothing the second time.</para>
    /// </summary>
    public static class StPetersTavernDoor
    {
        public const string StepName = "TavernDoor";
        const string Log = "[TavernDoor]";

        /// <summary>The strip's file stem in the tavern's art folder.</summary>
        public const string Stem = "TavernDoor_Leaf";

        /// <summary>The light channels beside the strip, in the order the binder takes them.</summary>
        public static readonly string[] ChannelSuffixes = { "_mask", "_normal", "_emit" };

        /// <summary>The door's numbers.</summary>
        public const string DoorDefPath = "Assets/_Project/Data/Regions/StPetersVillage/door.st_peters_tavern.asset";
        public const string DoorId = "door.st_peters_tavern";

        /// <summary>The leaf's child on the tavern root.</summary>
        public const string LeafName = "door leaf";

        /// <summary>The spill's parent on the tavern root (switched with the lamps) and its light (switched by the door).</summary>
        public const string SpillName = "door spill", SpillLightName = "light.st_peters.tavern_door_spill";

        public enum Change { Unchanged, Added, Updated }

        // ---- the art -------------------------------------------------------------------------------------------

        [Serializable]
        public sealed class Sidecar
        {
            public int frames, frameW, frameH, ppu, cell;
            public float pivotX, pivotY;
            public float[] open;
        }

        public static string SheetPath(string suffix = "") => $"{StPetersTavern.ArtFolder}/{Stem}{suffix}.png";
        public static string SidecarPath => $"{StPetersTavern.ArtFolder}/{Stem}.json";

        /// <summary>The bake's sidecar beside the strip.</summary>
        public static Sidecar ReadSidecar()
        {
            string abs = Path.Combine(Directory.GetCurrentDirectory(), SidecarPath);
            if (!File.Exists(abs)) throw new StPetersLayerRefresh.Refusal($"{StepName}: no {SidecarPath}; run bake_tavern_door.mjs.");
            Sidecar s = JsonUtility.FromJson<Sidecar>(File.ReadAllText(abs));
            if (s == null || s.frames < 1 || s.frameW < 1 || s.frameH < 1 || s.ppu < 1)
                throw new StPetersLayerRefresh.Refusal($"{StepName}: {SidecarPath} does not describe a strip.");
            if (s.cell != StPetersTavern.ExteriorFacing)
                throw new StPetersLayerRefresh.Refusal($"{StepName}: the strip was baked at cell {s.cell}; the tavern stands at {StPetersTavern.ExteriorFacing}.");
            return s;
        }

        /// <summary>A frame's sprite name in the sheet with <paramref name="suffix"/>.</summary>
        public static string FrameName(int frame, string suffix = "") => $"{Stem}{suffix}_f{frame}";

        static bool Linear(string suffix) => suffix.Length > 0;

        /// <summary>Is the sheet imported as it should be: a sliced sprite strip, the frames named and pivoted?</summary>
        static bool Imported(string suffix, Sidecar s)
        {
            var imp = AssetImporter.GetAtPath(SheetPath(suffix)) as TextureImporter;
            if (imp == null) return false;
            if (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Multiple
                || !Mathf.Approximately(imp.spritePixelsPerUnit, s.ppu) || imp.filterMode != FilterMode.Point
                || imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed
                || imp.sRGBTexture == Linear(suffix) || imp.alphaIsTransparency == Linear(suffix))
                return false;
            if (suffix == "_emit")
            {
                TextureImporterPlatformSettings want = EmitPlatform();
                TextureImporterPlatformSettings have = imp.GetPlatformTextureSettings(want.name);
                if (have.overridden != want.overridden || have.format != want.format) return false;
            }
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath(suffix)).OfType<Sprite>().ToArray();
            if (sprites.Length != s.frames) return false;
            var pivot = new Vector2(s.pivotX, s.frameH - s.pivotY);   // Sprite.pivot: pixels from the frame's bottom-left
            for (int f = 0; f < s.frames; f++)
            {
                Sprite sp = sprites.FirstOrDefault(x => x.name == FrameName(f, suffix));
                if (sp == null || sp.rect != new Rect(f * s.frameW, 0, s.frameW, s.frameH) || (sp.pivot - pivot).sqrMagnitude > 1e-4f)
                    return false;
            }
            return true;
        }

        /// <summary>The emitter's platform override, as the shell's emitter has it (one byte a texel).</summary>
        static TextureImporterPlatformSettings EmitPlatform()
        {
            string shellEmit = $"{StPetersTavern.ArtFolder}/{VillageBuildingKit.StemFor(StPetersTavern.RoomKey, VillageBuildingKit.Channel.Emit)}.png";
            var src = AssetImporter.GetAtPath(shellEmit) as TextureImporter
                      ?? throw new StPetersLayerRefresh.Refusal($"{StepName}: no importer for {shellEmit}.");
            return src.GetPlatformTextureSettings("Standalone");
        }

        /// <summary>Import the strip and its channels where they are not imported as they should be. Returns how
        /// many sheets were (or would be) re-imported.</summary>
        public static int PrepareArt(Sidecar s, bool apply, StringBuilder log)
        {
            int n = 0;
            foreach (string suffix in new[] { "" }.Concat(ChannelSuffixes))
            {
                bool ok = Imported(suffix, s);
                log.Append($"{Log}   {(ok ? "Unchanged" : "Updated"),-9} {SheetPath(suffix)} ({s.frames} frames of {s.frameW}x{s.frameH})\n");
                if (ok) continue;
                n++;
                if (!apply) continue;
                if (!ApplianceSheetSlicer.Slice(SheetPath(suffix), 1, s.frames, s.frameW, s.frameH,
                                                new Vector2(s.pivotX, s.pivotY), s.ppu, (r, c) => FrameName(c, suffix)))
                    throw new StPetersLayerRefresh.Refusal($"{StepName}: slicing {SheetPath(suffix)} failed; see the errors above.");
                var imp = (TextureImporter)AssetImporter.GetAtPath(SheetPath(suffix));
                imp.sRGBTexture = !Linear(suffix);
                imp.alphaIsTransparency = !Linear(suffix);
                if (suffix == "_emit") imp.SetPlatformTextureSettings(EmitPlatform());
                imp.SaveAndReimport();
            }
            return n;
        }

        /// <summary>The frames, in order, from the imported strip.</summary>
        public static Sprite[] Frames(Sidecar s)
        {
            Sprite[] all = AssetDatabase.LoadAllAssetsAtPath(SheetPath()).OfType<Sprite>().ToArray();
            var frames = new Sprite[s.frames];
            for (int f = 0; f < s.frames; f++)
                frames[f] = all.FirstOrDefault(x => x.name == FrameName(f))
                            ?? throw new StPetersLayerRefresh.Refusal($"{StepName}: {SheetPath()} has no sprite {FrameName(f)}.");
            return frames;
        }

        // ---- the door's numbers ----------------------------------------------------------------------------------

        /// <summary>Make the door's def where it is missing (never touched once it exists).</summary>
        public static (Change change, DoorLeafDef def) EnsureDef(bool apply)
        {
            var def = AssetDatabase.LoadAssetAtPath<DoorLeafDef>(DoorDefPath);
            if (def != null) return (Change.Unchanged, def);
            if (!apply) return (Change.Added, null);
            def = ScriptableObject.CreateInstance<DoorLeafDef>();
            def.Id = DoorId;
            def.Why = "The Dory & Lantern's front door: swings in as someone comes up the step, shuts a moment after the " +
                      "last one is clear; never on anyone, never in the way of the walk.";
            AssetDatabase.CreateAsset(def, DoorDefPath);
            AssetDatabase.SaveAssets();
            return (Change.Added, def);
        }

        // ---- the leaf and the light ------------------------------------------------------------------------------

        // Not `??`: a missing component is Unity's fake null, which `??` does not see.
        static T Ensure<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static Transform Child(Transform parent, string name) =>
            parent.Cast<Transform>().FirstOrDefault(t => t.name == name);

        /// <summary>Where the light through the door stands, from the building's point: out from the threshold.</summary>
        public static Vector2 SpillOffset(BuildingInterior interior, TavernDef def)
        {
            InteriorFootprint fp = interior.Footprint;
            Vector2 door = fp.WorldToModel(interior.DoorWorld);
            float outward = fp.DoorSign >= 0f ? 1f : -1f;
            return fp.ModelToWorld(door + new Vector2(0f, outward * def.DoorSpillOutMetres)) - (Vector2)interior.transform.position;
        }

        static bool LeafMatches(Transform leaf, SpriteRenderer shell, Sprite[] frames, Texture2D[] channels)
        {
            if (leaf.localPosition != Vector3.zero || leaf.localRotation != Quaternion.identity || leaf.localScale != Vector3.one) return false;
            var sr = leaf.GetComponent<SpriteRenderer>();
            var binder = leaf.GetComponent<SpriteLightBinder>();
            if (sr == null || binder == null) return false;
            if (sr.sharedMaterial != shell.sharedMaterial || sr.sprite != frames[0] || sr.enabled
                || sr.sortingLayerID != shell.sortingLayerID || sr.sortingOrder != shell.sortingOrder + DoorLeaf.OrderAboveShell)
                return false;
            var so = new SerializedObject(binder);
            return so.FindProperty("_lightSheet").objectReferenceValue == channels[0]
                   && so.FindProperty("_normalSheet").objectReferenceValue == channels[1]
                   && so.FindProperty("_emitSheet").objectReferenceValue == channels[2]
                   && so.FindProperty("_rimGateSheet").objectReferenceValue == null;
        }

        static void WriteLeaf(GameObject go, SpriteRenderer shell, Sprite[] frames, Texture2D[] channels)
        {
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var sr = Ensure<SpriteRenderer>(go);
            sr.sharedMaterial = shell.sharedMaterial;
            sr.sprite = frames[0];
            sr.sortingLayerID = shell.sortingLayerID;
            sr.sortingOrder = shell.sortingOrder + DoorLeaf.OrderAboveShell;
            sr.enabled = false;   // the door shows shut (the shell's own picture) until someone comes to it
            var binder = Ensure<SpriteLightBinder>(go);
            binder.SetSheets(channels[0], channels[1], emitSheet: channels[2]);
        }

        static float SpillBloomLift(TavernDef def) => def.DoorSpillHeightMetres * IsoGround.HeightScale;

        static bool SpillMatches(Transform parent, Transform light, Vector2 offset, TavernDef def)
        {
            if (parent.localPosition != Vector3.zero || parent.gameObject.activeSelf) return false;
            if (((Vector2)light.localPosition - offset).sqrMagnitude > 1e-8f || light.gameObject.activeSelf) return false;
            var l = light.GetComponent<SceneLight>();
            var p = light.GetComponent<PreconfiguredLight>();
            if (l == null || p == null) return false;
            var so = new SerializedObject(l);
            var po = new SerializedObject(p);
            return !so.FindProperty("_indoor").boolValue
                   && !so.FindProperty("_castsShadows").boolValue
                   && Mathf.Approximately(so.FindProperty("_lampHeightMeters").floatValue, def.DoorSpillHeightMetres)
                   && Mathf.Approximately(so.FindProperty("_bloomLiftMetres").floatValue, SpillBloomLift(def))
                   && !so.FindProperty("_poolFlickers").boolValue
                   && po.FindProperty("_preset").intValue == (int)LightPresets.Kind.WindowGlow
                   && Mathf.Approximately(po.FindProperty("_intensityScale").floatValue, def.DoorSpillIntensityScale)
                   && Mathf.Approximately(po.FindProperty("_reachOverrideMetres").floatValue, def.DoorSpillReachMetres)
                   && Mathf.Approximately(po.FindProperty("_fittingWidthMetres").floatValue, 0f)
                   && po.FindProperty("_poolOnly").boolValue;
        }

        static void WriteSpill(Transform parent, Transform light, Vector2 offset, TavernDef def)
        {
            parent.localPosition = Vector3.zero;
            parent.gameObject.SetActive(false);   // TavernLamps lights it with the lamps
            light.localPosition = new Vector3(offset.x, offset.y, 0f);
            light.gameObject.SetActive(false);    // the door lights it while it is open
            SceneLight l = Ensure<SceneLight>(light.gameObject);
            PreconfiguredLight p = Ensure<PreconfiguredLight>(light.gameObject);
            var so = new SerializedObject(l);
            so.FindProperty("_indoor").boolValue = false;
            so.FindProperty("_castsShadows").boolValue = false;
            so.FindProperty("_lampHeightMeters").floatValue = def.DoorSpillHeightMetres;
            so.FindProperty("_bloomLiftMetres").floatValue = SpillBloomLift(def);
            so.FindProperty("_poolFlickers").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            var po = new SerializedObject(p);
            po.FindProperty("_preset").intValue = (int)LightPresets.Kind.WindowGlow;
            po.FindProperty("_intensityScale").floatValue = def.DoorSpillIntensityScale;
            po.FindProperty("_reachOverrideMetres").floatValue = def.DoorSpillReachMetres;
            po.FindProperty("_fittingWidthMetres").floatValue = 0f;
            po.FindProperty("_poolOnly").boolValue = true;
            po.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool DoorMatches(DoorLeaf door, DoorLeafDef def, string id, SpriteRenderer leaf, SpriteRenderer shell,
                                Sprite[] frames, GameObject spill) =>
            door.Def == def && door.BuildingId == id && door.Leaf == leaf && door.Spill == spill
            && new SerializedObject(door).FindProperty("_shell").objectReferenceValue == shell
            && door.Frames.Count == frames.Length && door.Frames.SequenceEqual(frames);

        static int AddTo(SerializedObject so, string field, Object item, bool apply)
        {
            SerializedProperty list = so.FindProperty(field);
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == item) return 0;
            if (!apply) return 1;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = item;
            so.ApplyModifiedPropertiesWithoutUndo();
            return 1;
        }

        /// <summary>
        /// Stand the leaf, its light and its door on the tavern rooted at <paramref name="building"/> (the prefab on
        /// disk, or the one <see cref="StPetersTavern.BuildPrefab"/> is building). Returns how many things were (or
        /// would be) written, one log line each.
        /// </summary>
        public static int Stand(GameObject building, TavernDef def, DoorLeafDef doorDef, Sidecar s, bool apply, StringBuilder log)
        {
            var shell = building.GetComponent<SpriteRenderer>();
            if (shell == null) throw new StPetersLayerRefresh.Refusal($"{StepName}: the tavern root has no shell.");
            var interior = building.GetComponent<BuildingInterior>();
            if (interior == null) throw new StPetersLayerRefresh.Refusal($"{StepName}: the tavern has no BuildingInterior.");
            var lamps = building.GetComponent<TavernLamps>();
            if (lamps == null) throw new StPetersLayerRefresh.Refusal($"{StepName}: the tavern has no TavernLamps.");
            if (building.GetComponent<TavernDoor>() == null) throw new StPetersLayerRefresh.Refusal($"{StepName}: the tavern has no TavernDoor (its hours).");
            Sprite[] frames = Frames(s);
            var channels = ChannelSuffixes.Select(x => AssetDatabase.LoadAssetAtPath<Texture2D>(SheetPath(x))
                                                       ?? throw new StPetersLayerRefresh.Refusal($"{StepName}: {SheetPath(x)} is not imported.")).ToArray();
            int n = 0;

            Transform leaf = Child(building.transform, LeafName);
            Change leafChange = leaf == null ? Change.Added : LeafMatches(leaf, shell, frames, channels) ? Change.Unchanged : Change.Updated;
            if (apply && leafChange != Change.Unchanged)
            {
                if (leaf == null) { leaf = new GameObject(LeafName).transform; leaf.SetParent(building.transform, false); }
                WriteLeaf(leaf.gameObject, shell, frames, channels);
            }
            log.Append($"{Log}   {leafChange,-9} the leaf '{LeafName}': {frames.Length} open frames over the shell (order +{DoorLeaf.OrderAboveShell}), its light channels bound\n");
            if (leafChange != Change.Unchanged) n++;

            Vector2 offset = SpillOffset(interior, def);
            Transform spill = Child(building.transform, SpillName);
            Transform light = spill != null ? Child(spill, SpillLightName) : null;
            Change spillChange = spill == null || light == null ? Change.Added : SpillMatches(spill, light, offset, def) ? Change.Unchanged : Change.Updated;
            if (apply && spillChange != Change.Unchanged)
            {
                if (spill == null) { spill = new GameObject(SpillName).transform; spill.SetParent(building.transform, false); }
                if (light == null) { light = new GameObject(SpillLightName).transform; light.SetParent(spill, false); }
                WriteSpill(spill, light, offset, def);
            }
            log.Append($"{Log}   {spillChange,-9} the light through the door at {offset.x:0.###}, {offset.y:0.###} (WindowGlow, pool only, " +
                       $"x{def.DoorSpillIntensityScale:0.##}, reach {def.DoorSpillReachMetres:0.##} m, {def.DoorSpillHeightMetres:0.##} m up)\n");
            if (spillChange != Change.Unchanged) n++;

            var door = building.GetComponent<DoorLeaf>();
            SpriteRenderer leafSr = leaf != null ? leaf.GetComponent<SpriteRenderer>() : null;
            GameObject lightGo = light != null ? light.gameObject : null;
            Change doorChange = door == null ? Change.Added
                : doorDef != null && DoorMatches(door, doorDef, def.Id, leafSr, shell, frames, lightGo) ? Change.Unchanged : Change.Updated;
            if (apply && doorChange != Change.Unchanged)
            {
                if (door == null) door = building.AddComponent<DoorLeaf>();
                door.Configure(doorDef, def.Id, leafSr, shell, frames, lightGo);
                EditorUtility.SetDirty(door);
            }
            log.Append($"{Log}   {doorChange,-9} DoorLeaf on the root: {DoorId}, event id {def.Id}\n");
            if (doorChange != Change.Unchanged) n++;

            var lampsSo = new SerializedObject(lamps);
            int switched = spill != null ? AddTo(lampsSo, "_lit", spill.gameObject, apply) : 1;
            int glows = leafSr != null ? AddTo(lampsSo, "_glowsWithShell", leafSr, apply) : 1;
            log.Append($"{Log}   {(switched + glows > 0 ? "Updated" : "Unchanged"),-9} TavernLamps: the spill switched with the lamps ({switched} added), " +
                       $"the leaf glowing with the shell ({glows} added)\n");
            if (switched + glows > 0) n++;
            return n;
        }

        /// <summary>Plan the step against the prefab on disk; with <paramref name="apply"/>, write exactly that.</summary>
        public static int RunPrefab(bool apply, StringBuilder log)
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(StPetersTavern.DefPath)
                      ?? throw new StPetersLayerRefresh.Refusal($"{StepName}: no TavernDef at {StPetersTavern.DefPath}.");
            Sidecar s = ReadSidecar();
            int n = PrepareArt(s, apply, log);
            (Change defChange, DoorLeafDef doorDef) = EnsureDef(apply);
            log.Append($"{Log}   {defChange,-9} {DoorDefPath} ({DoorId})\n");
            if (defChange != Change.Unchanged) n++;
            if (!apply && n > 0)
            {
                log.Append($"{Log}   (the prefab is planned once the art and the def are in)\n");
                return n + 1;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(StPetersTavern.PrefabPath);
            try
            {
                int m = Stand(root, def, doorDef, s, apply, log);
                if (apply && m > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, StPetersTavern.PrefabPath, out bool saved);
                    if (!saved) throw new StPetersLayerRefresh.Refusal($"{StepName}: could not save {StPetersTavern.PrefabPath}.");
                }
                return n + m;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>For <see cref="StPetersTavern.BuildPrefab"/>: stand the door on a tavern being built (art and def
        /// already in; a missing one refuses).</summary>
        public static void StandInBuild(GameObject building, TavernDef def)
        {
            Sidecar s = ReadSidecar();
            var doorDef = AssetDatabase.LoadAssetAtPath<DoorLeafDef>(DoorDefPath)
                          ?? throw new StPetersLayerRefresh.Refusal($"{StepName}: no {DoorDefPath}; run the TavernDoor step.");
            Stand(building, def, doorDef, s, apply: true, new StringBuilder());
        }

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Front Door (dry run)")]
        public static void DryRun() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Front Door (apply)")]
        public static void Apply() => Run(true);

        /// <summary>Plan; on <paramref name="apply"/>, write, then plan again and refuse unless that plan is empty.</summary>
        public static int Run(bool apply)
        {
            var log = new StringBuilder();
            log.Append($"{Log} {StepName} {(apply ? "apply" : "dry run")} on {StPetersTavern.PrefabPath}\n");
            int n = RunPrefab(apply, log);
            if (apply)
            {
                AssetDatabase.SaveAssets();
                var again = new StringBuilder();
                int second = RunPrefab(false, again);
                log.Append($"{Log} second plan on what was written: {second} change(s)\n").Append(again);
                if (second != 0) throw new StPetersLayerRefresh.Refusal($"{StepName}: a second run would still write {second} thing(s); not idempotent.");
            }
            log.Append($"{Log} {n} thing(s) {(apply ? "written" : "would be written")}.");
            Debug.Log(log.ToString());
            return n;
        }

        /// <summary>Batch: the dry run. <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernDoor.DryRunBatch</c></summary>
        public static void DryRunBatch() => Batch(false);

        /// <summary>Batch: the dry run, then apply, then plan again and fail if the second run would write anything.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernDoor.ApplyBatch</c></summary>
        public static void ApplyBatch() => Batch(true);

        static void Batch(bool apply)
        {
            try
            {
                Run(false);
                if (apply) Run(true);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Log} FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
