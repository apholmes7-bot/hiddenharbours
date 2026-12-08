using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>The rig 10 clips the game now plays: the shellfish pick (PlayerFishingAnimMath.PickStateKey,
        /// on the ShellPick cue) and the one-thing-in-both-hands carry (CharacterCarryPoseDef's two-hand
        /// fields). They sit after the later idle fidgets in every switch, because a committed def gains them
        /// by <see cref="EnableCarryAndPickStatesCli"/>, which appends. twoHandStart, sitDown, sitIdle and
        /// standUp stay baked but off: nothing plays them yet.</summary>
        static string[] CarryAndPickStates => new[] { "pickShell", "twoHandLift", "twoHandIdle", "twoHandWalk", "twoHandSet" };   // a property: CastMeshStates reads it from another file's initializer

        /// <summary>The pick and two-hand carry states, spelled as the skin keys them.</summary>
        public static string[] CarryAndPickMeshStates() => CarryAndPickStates;

        static string[] WithCarryAndPickStates(string[] existing)
        {
            var states = new List<string>(existing);
            states.AddRange(CarryAndPickStates);
            return states.ToArray();
        }

        /// <summary>The batch entry: switch the pick and two-hand states on, then leave the editor (0 on
        /// success). Grep the log for <c>[carry-pick] CLI OK</c>.</summary>
        public static void EnableCarryAndPickStatesBatchCli()
        {
            try
            {
                EnableCarryAndPickStatesCli();
                Debug.Log("[carry-pick] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[carry-pick] CLI FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Switch the pick and two-hand states on for every committed cast skin (and the live-kit outfits)
        /// that carries their clips, as <see cref="EnableIdleFidgetStatesCli"/> does for the fidgets: an
        /// EMPTY list is left alone (sprites), a def missing a clip is a stale bake and stops the run.
        /// </summary>
        public static void EnableCarryAndPickStatesCli()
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
                    Debug.Log($"[carry-pick] {preset}: MeshStates empty (sprites), left as found");
                    continue;
                }
                foreach (string state in CarryAndPickStates)
                {
                    if (!def.TryGetClip(state, out _))
                        throw new InvalidOperationException(
                            $"{preset} has no '{state}' clip: re-bake the cast from the current rig first.");
                    if (!states.Contains(state)) states.Add(state);
                }
                def.MeshStates = StatesWithClips(def, states.ToArray());
                EditorUtility.SetDirty(def);
                skins++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[carry-pick] switched on {string.Join(", ", CarryAndPickStates)} for {skins} skins.");
        }
    }
}
