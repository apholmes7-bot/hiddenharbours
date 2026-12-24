using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    // Proposal skins: a preset baked from a kit that is NOT the live one, into its own folder under its
    // own id, beside the shipped skin of the same preset. A proposal is linked from nothing: no
    // CharacterVisualDef, no scene and no table names it. They exist to be looked at next to what ships
    // (the next-iteration art pass, 2026-11-11) and to be adopted or deleted. Adopted ones are the villagers
    // moved to rig 12 (CharacterOutfits.Rig12VillagerKeys): same folder, same id form, and the villager's
    // visual def names the skin; the rig 10 skin it replaced stays in place.
    //
    // The compose is the shipped one (ComposeV9 on a host that holds the variant's kit). This file only
    // chooses the kit, the path and the id, and writes the asset; Bake() and the cast bake are untouched.
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>Where proposal skins live: never <see cref="AssetFolder"/>, which holds the cast's.</summary>
        public const string VariantFolder = "Assets/_Project/Data/Characters/SkinNext";

        /// <summary>The proposal skins the next-iteration passes bake: the player and the elder woman
        /// from rig 11.0; and from rig 12.4 (the character rig 12 intake, 2026-12-08) the player, the
        /// elder woman, whose person row is the stooped stance, and the boy, whose proportions are the
        /// child's by rule. Rig 12's bake with the person row of <see cref="CharacterRigKit.PersonRowsFile"/>
        /// (<see cref="CharacterPersonRows"/>), so every one of them has the big head.</summary>
        public static (CharacterRigKit kit, string preset)[] NextVariants() => new[]
        {
            (CharacterRigKit.Rig11, "fisher"),
            (CharacterRigKit.Rig11, "nan"),
            (CharacterRigKit.Rig12, "fisher"),
            (CharacterRigKit.Rig12, "nan"),
            (CharacterRigKit.Rig12, "boy"),
            (CharacterRigKit.Rig13, "fisher"),
            (CharacterRigKit.Rig13, "nan"),
            (CharacterRigKit.Rig13, "boy"),
        };

        /// <summary>The variant's file stem and id tail: <c>fisher_rig11</c>.</summary>
        public static string VariantStem(CharacterRigKit kit, string preset) =>
            $"{preset}_rig{kit.Pass.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

        public static string VariantPathFor(CharacterRigKit kit, string preset) =>
            $"{VariantFolder}/{VariantStem(kit, preset)}.asset";

        /// <summary>The variant's stable id (<c>charskin.fisher_rig11</c>): its own, never the shipped
        /// preset's.</summary>
        public static string VariantIdFor(CharacterRigKit kit, string preset) =>
            "charskin." + VariantStem(kit, preset);

        /// <summary>
        /// Bake <paramref name="preset"/> from <paramref name="kit"/> into its own asset. Refuses the
        /// live kit: a preset's skin from the live kit is the shipped one, and <see cref="Bake"/> writes
        /// it. A fresh variant draws every state of <see cref="CastMeshStates"/> it carries a clip for
        /// (the seated helm clips are calibrated against rig 10 alone and are not baked here); a
        /// refresh keeps the list its asset holds.
        /// </summary>
        public static CharacterSkinDef BakeVariant(CharacterRigKit kit, string preset,
                                                   Action<string, float> progress = null) =>
            BakeVariant(kit, preset, withClipAddOns: false, progress);

        /// <summary><see cref="BakeVariant(CharacterRigKit, string, Action{string, float})"/>, with the kit's clip
        /// add-ons (<see cref="CharacterRigKit.ClipAddOns"/>: rig 12's stow copy) baked like the rig's own clips
        /// when <paramref name="withClipAddOns"/>: a villager moved to rig 12 keeps the stowed-carry clips its
        /// rig 10 skin has. Proposals are baked without them.</summary>
        public static CharacterSkinDef BakeVariant(CharacterRigKit kit, string preset, bool withClipAddOns,
                                                   Action<string, float> progress = null)
        {
            if (kit == null) throw new ArgumentNullException(nameof(kit));
            if (string.IsNullOrEmpty(preset)) throw new ArgumentNullException(nameof(preset));
            if (kit == LiveKit)
                throw new InvalidOperationException(
                    $"{kit} is the live kit; '{preset}' from it is the shipped skin. Bake it with Bake().");

            string path = VariantPathFor(kit, preset);
            EnsureFolder(VariantFolder);
            var existing = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
            bool created = existing == null;

            SkinBake bake;
            using (IRigScriptHost host = RigScriptHostFactory.Create())
            {
                if (withClipAddOns) CharacterSkinExtractor.Load9ForSkins(host, kit);
                else CharacterSkinExtractor.Load9(host, kit);
                bake = ComposeV9(host, preset, existing, progress);
            }

            CharacterSkinDef def = bake.Def;
            def.Id = VariantIdFor(kit, preset);
            if (kit == CharacterRigKit.Rig13 && CharacterOutfits.Has(kit, preset))
            {
                SelectPersonalIdles(def);
                def.MeshStates = Array.ConvertAll(def.Clips, clip => clip.StateKey);
                foreach (var clip in def.Clips)
                    if (!clip.KeysWellFormed(def.BoneCount)) throw new InvalidOperationException(preset + "/" + clip.StateKey);
            }
            def.ReachPx = CharacterSkinPose.MeasureReach(def);

            if (created && def.MeshStates.Length == 0)
            {
                var states = new List<string>();
                foreach (string state in CastMeshStates)
                    if (def.TryGetClip(state, out _)) states.Add(state);
                def.MeshStates = StatesWithClips(def, states.ToArray());
            }

            if (!created)
                foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (sub is Mesh old)
                    {
                        AssetDatabase.RemoveObjectFromAsset(old);
                        UnityEngine.Object.DestroyImmediate(old, allowDestroyingAssets: true);
                    }

            if (created) AssetDatabase.CreateAsset(def, path);
            AssetDatabase.AddObjectToAsset(def.BindMesh, def);
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path);

            Debug.Log(
                $"[char-skin] variant {(created ? "Created" : "Refreshed")} {path} — {def.Id} from {kit}\n" +
                $"  bind mesh {bake.Built.Triangles:N0} tris / {bake.Built.Vertices:N0} verts, " +
                $"{def.BoneCount} bones, {def.Clips.Length} clips, {bake.TotalFrames} frames\n" +
                $"  TOTAL {bake.TotalBytes / 1024.0:N1} KB (bind {bake.BindBytes / 1024.0:N1} + " +
                $"clips {bake.ClipBytes / 1024.0:N1})\n" +
                $"  key ({def.KeyScreen.x:F4}, {def.KeyScreen.y:F4}, {def.KeyScreen.z:F4}), " +
                $"{def.Materials.Length} materials, MeshStates [{string.Join(", ", def.MeshStates)}]\n" +
                $"  rig {def.SourceRigPath} rev {def.SourceRigRevision} sha {def.SourceRigSha256[..12]}…\n" +
                $"  usable = {def.IsUsable()}");
            return def;
        }

        /// <summary>Headless entry (<c>-executeMethod</c>): every proposal skin of
        /// <see cref="NextVariants"/>. Fails loud on the first that fails and exits 1. Grep the log for
        /// the closing marker; a fresh worktree's first run skips <c>-executeMethod</c>.</summary>
        public static void BakeNextVariantsCli() => BakeNextVariantsOf(null);

        static void SelectPersonalIdles(CharacterSkinDef def)
        {
            var personal = CharacterOutfits.PersonalIdles(def.Preset);
            if (personal.Length == 0) return;
            def.Clips = Array.FindAll(def.Clips, clip =>
                !clip.Anim.StartsWith("idle", StringComparison.Ordinal) ||
                clip.Anim.Length == 4 || !char.IsUpper(clip.Anim[4]) ||
                Array.IndexOf(personal, clip.Anim) >= 0);
            foreach (string state in personal)
                if (!def.TryGetClip(state, out _)) throw new InvalidOperationException(def.Preset + "/" + state);
        }

        // The three trial skins have been promoted. Refresh the entire catalog
        // so the trial entry point cannot erase the calibrated player states.
        public static void BakeRig13VariantsCli() => BakePlayer13Cli();

        public static void BakeRig12VariantsCli() => BakeNextVariantsOf(CharacterRigKit.Rig12);

        /// <summary>Headless entry (<c>-executeMethod</c>): the villagers moved to rig 12
        /// (<see cref="CharacterOutfits.Rig12VillagerKeys"/>), each in its rig 10 outfit on rig 12's body, into
        /// the same folder and id form as the proposals (<c>charskin.eileen_doiron_rig12</c>). Unlike a
        /// proposal, the villager's visual def names this skin; the rig 10 skin stays where it is. Fails loud
        /// on the first that fails and exits 1.</summary>
        public static void BakeRig12VillagersCli()
        {
            string current = null;
            try
            {
                int baked = 0;
                foreach (string key in CharacterOutfits.Rig12VillagerKeys)
                {
                    current = VariantStem(CharacterRigKit.Rig12, key);
                    BakeVariant(CharacterRigKit.Rig12, key, withClipAddOns: true);
                    baked++;
                }
                Debug.Log($"[char-skin] CLI rig 12 villager bake OK, {baked} skins.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[char-skin] CLI rig 12 villager bake FAILED at '{current}': {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Every proposal skin of <see cref="NextVariants"/> from <paramref name="only"/> (null:
        /// every kit). Fails loud on the first that fails and exits 1.</summary>
        static void BakeNextVariantsOf(CharacterRigKit only)
        {
            string current = null;
            try
            {
                int baked = 0;
                foreach ((CharacterRigKit kit, string preset) in NextVariants())
                {
                    if (kit == CharacterRigKit.Rig13 || (only != null && kit != only)) continue;
                    current = VariantStem(kit, preset);
                    BakeVariant(kit, preset);
                    baked++;
                }
                Debug.Log($"[char-skin] CLI variant bake OK — {baked} skins.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[char-skin] CLI variant bake FAILED at '{current}': {e}");
                EditorApplication.Exit(1);
            }
        }
    }
}
