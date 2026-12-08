using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>The stow after the show-catch beat, one clip per facing in the rig's order (N, NE, E, SE, S,
        /// SW, W, NW): rig 10.3's stow add-on's <c>carryStow_&lt;facing&gt;</c>, frame 0 = <c>walkCarry</c> frame 0,
        /// the last frame = <c>hold</c> frame 0 (<see cref="CharacterClipAddOn.Stow10"/>). The show-catch script's
        /// <see cref="ShowCatchScript.StowClipKeysByFacing"/> names them. They sit after the pick and carry states
        /// in every switch, because a committed def gains them by <see cref="EnableStowStatesCli"/>, which appends.</summary>
        static string[] StowStates => new[]
        {
            "carryStow_N", "carryStow_NE", "carryStow_E", "carryStow_SE",
            "carryStow_S", "carryStow_SW", "carryStow_W", "carryStow_NW",
        };   // a property: CastMeshStates reads it from another file's initializer

        /// <summary>The stow states, spelled as the skin keys them.</summary>
        public static string[] StowMeshStates() => StowStates;

        static string[] WithStowStates(string[] existing)
        {
            var states = new List<string>(existing);
            states.AddRange(StowStates);
            return states.ToArray();
        }

        /// <summary>
        /// The batch entry for the stow add-on: re-bake every committed skin from the live rig with its clip
        /// add-ons (the cast in <see cref="CastBakeOrder"/>, then the outfits), switch the stow states on
        /// (<see cref="EnableStowStatesCli"/>), re-lift the builder tables, save, and leave the editor (0 on
        /// success). Grep the log for <c>[stow] CLI OK</c>.
        /// </summary>
        public static void BakeAndEnableStowBatchCli()
        {
            string current = null;
            try
            {
                foreach ((string preset, string stem) in CastBakeOrder())
                {
                    current = preset;
                    Bake(preset, freshMeshStates: CastMeshStates);
                    Debug.Log($"[stow] baked {preset} ({LinkSkin(stem, preset)})");
                }
                foreach (CharacterOutfits.Outfit outfit in CharacterOutfits.All)
                {
                    if (outfit.Kit != LiveKit) continue;
                    current = outfit.Key;
                    Bake(outfit.Key, freshMeshStates: CastMeshStates);
                    Debug.Log($"[stow] baked outfit {outfit.Key} ({LinkSkin(outfit.Stem, outfit.Key)})");
                }
                current = "the switch";
                EnableStowStatesCli();
                current = "the builder tables";
                Debug.Log(CharacterBuilderContractBaker.Bake());
                AssetDatabase.SaveAssets();
                Debug.Log("[stow] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[stow] CLI FAILED at '{current}': {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Switch the stow states on for every committed cast skin (and the live-kit outfits) that carries
        /// their clips, as <see cref="EnableCarryAndPickStatesCli"/> does: an EMPTY list is left alone
        /// (sprites), a def missing a clip is a stale bake and stops the run.
        /// </summary>
        public static void EnableStowStatesCli()
        {
            int skins = 0;
            var presets = new List<string>();
            foreach (var entry in CastBakeOrder()) presets.Add(entry.preset);
            foreach (CharacterOutfits.Outfit outfit in CharacterOutfits.All)
                if (outfit.Kit == LiveKit) presets.Add(outfit.Key);
            foreach (string preset in presets)
            {
                var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(AssetPathFor(preset));
                if (def == null) throw new InvalidOperationException("Missing supported skin: " + preset);
                var states = new List<string>(def.MeshStates ?? Array.Empty<string>());
                if (states.Count == 0)
                {
                    Debug.Log($"[stow] {preset}: MeshStates empty (sprites), left as found");
                    continue;
                }
                foreach (string state in StowStates)
                {
                    if (!def.TryGetClip(state, out _))
                        throw new InvalidOperationException(
                            $"{preset} has no '{state}' clip: re-bake the cast from the current rig and its add-ons first.");
                    if (!states.Contains(state)) states.Add(state);
                }
                def.MeshStates = StatesWithClips(def, states.ToArray());
                EditorUtility.SetDirty(def);
                skins++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[stow] switched on {string.Join(", ", StowStates)} for {skins} skins.");
        }
    }
}
