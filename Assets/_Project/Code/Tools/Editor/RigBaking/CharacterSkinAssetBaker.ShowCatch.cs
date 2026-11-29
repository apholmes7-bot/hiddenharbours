using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>The rig's show-the-catch clip (rig 10 ANIMS showCatch), spelled as the skin keys it: the
        /// free hand brings the fish up beside the shoulder, square to the camera, the rod held up in the other
        /// hand. The game scrubs it (ShowCatchBeat, the show-catch script's ClipKey).</summary>
        public const string ShowCatchState = "showCatch";

        /// <summary>The rig's stow-the-catch clip (rig 10 ANIMS stowCatch): back round to the water, the free
        /// hand brings the fish from his side in front of his belly, where his body hides it from the camera.
        /// The game scrubs it after the show (the show-catch script's StowClipKey).</summary>
        public const string StowCatchState = "stowCatch";

        /// <summary>The rig's land-beside clip (rig 10 ANIMS landBeside): a villager's landing, the rod swung up and out
        /// to his rod side so the fish hangs outboard of his shoulder, the free hand reaching across his chest to
        /// take it there and bringing it across to the carry at his hip. The game scrubs it in place of
        /// <c>land</c> when the angler's script names it (its LandClipKey).</summary>
        public const string LandBesideState = "landBeside";

        /// <summary>The rig's carry walk (rig 10 ANIMS walkCarry): the walk's legs, the rod up, the fish carried at his
        /// hip in a bent arm. The game steps him round on it (the show-catch script's TurnClipKey).</summary>
        public const string WalkCarryState = "walkCarry";

        static string[] WithShowCatchState(string[] existing)
        {
            var states = new List<string>(existing) { ShowCatchState, StowCatchState, LandBesideState, WalkCarryState };
            return states.ToArray();
        }

        /// <summary>
        /// The batch entry for a rig that gained the show-catch clip: re-bake every committed skin from the
        /// live rig (the cast through <see cref="BakeCastCli"/>'s order, then the outfits, which draw the same
        /// rig), switch the clip on (<see cref="EnableShowCatchStateCli"/>), save, and leave the editor (0 on
        /// success). Grep the log for <c>[show-catch] CLI OK</c>: a fresh worktree's first run skips
        /// <c>-executeMethod</c> and still exits 0.
        /// </summary>
        public static void BakeAndEnableShowCatchBatchCli()
        {
            string current = null;
            try
            {
                foreach ((string preset, string stem) in CastBakeOrder())
                {
                    current = preset;
                    Bake(preset, freshMeshStates: CastMeshStates);
                    Debug.Log($"[show-catch] baked {preset} ({LinkSkin(stem, preset)})");
                }
                foreach (CharacterOutfits.Outfit outfit in CharacterOutfits.All)
                {
                    if (outfit.Kit != LiveKit) continue;
                    current = outfit.Key;
                    Bake(outfit.Key, freshMeshStates: CastMeshStates);
                    Debug.Log($"[show-catch] baked outfit {outfit.Key} ({LinkSkin(outfit.Stem, outfit.Key)})");
                }
                current = "the switch";
                EnableShowCatchStateCli();
                AssetDatabase.SaveAssets();
                Debug.Log("[show-catch] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[show-catch] CLI FAILED at '{current}': {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Switch the show-catch and stow-catch states on for every committed skin that fishes (its MeshStates already draws
        /// the landing, <c>land</c>) and carries the clip. A re-bake keeps a committed def's MeshStates, so a
        /// state the rig gained after the def was made needs this step, as the idle fidgets did. A skin that
        /// does not fish, or draws sprites (an EMPTY list), is left as found; a fishing skin missing the clip is
        /// a stale bake and stops the run.
        /// </summary>
        public static void EnableShowCatchStateCli()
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
                if (!states.Contains("land"))
                {
                    Debug.Log($"[show-catch] {preset}: draws no landing, left as found");
                    continue;
                }
                foreach (string clip in new[] { ShowCatchState, StowCatchState, LandBesideState, WalkCarryState })
                {
                    if (!def.TryGetClip(clip, out _))
                        throw new InvalidOperationException(
                            $"{preset} has no '{clip}' clip: re-bake the cast from the current rig first.");
                    if (!states.Contains(clip)) states.Add(clip);
                }
                def.MeshStates = StatesWithClips(def, states.ToArray());
                EditorUtility.SetDirty(def);
                skins++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[show-catch] switched on {ShowCatchState}, {StowCatchState}, {LandBesideState} and {WalkCarryState} for {skins} skins.");
        }
    }
}
