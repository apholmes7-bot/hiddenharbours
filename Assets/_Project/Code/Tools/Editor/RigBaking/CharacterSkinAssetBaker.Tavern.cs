using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    // The tavern-life clips (CharacterClipAddOn.Tavern12) on the villagers moved to rig 12. Their skins are baked
    // with rig 12's clip add-ons (BakeVariant withClipAddOns), so the clips are in every one of them; this file
    // switches them on (MeshStates), together with the seated base pose they start and end on, and only the clips
    // the add-on makes for that villager's build: a child never draws the bar clips, leanOnBar, drinkStanding or
    // playFiddle (the add-on's own fits(), TUNABLES.notFor).
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>Rig 12's seated pose: the seated tavern clips start and end on its frame 0, and a seated villager
        /// holds it between them.</summary>
        public const string SeatedBaseState = "sitIdle";

        /// <summary>
        /// The states a rig 12 villager's skin draws for the tavern: <see cref="SeatedBaseState"/>, then every
        /// tavern clip the add-on makes for <paramref name="preset"/>'s build, in the add-on's order. Read off
        /// <paramref name="host"/>, which must hold rig 12 with its clip add-ons.
        /// </summary>
        public static string[] TavernStatesFor(IRigScriptHost host, string preset)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (string.IsNullOrEmpty(preset)) throw new ArgumentNullException(nameof(preset));
            var kit = CharacterSkinExtractor.KitOf(host);
            if ((kit != CharacterRigKit.Rig12 && kit != CharacterRigKit.Rig13) || !CharacterSkinExtractor.HoldsClipAddOns(host))
                throw new InvalidOperationException("The tavern states are read on a host holding rig 12 or 13 with its clip add-ons.");
            string g = kit.GlobalName;
            string p = "'" + preset.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
            string list = host.EvaluateString(
                $"{g}.TAVERN.clips.filter(function(n){{return {g}.TAVERN.fits(n,{p});}}).join(',')");
            var states = new List<string> { SeatedBaseState };
            foreach (string n in list.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) states.Add(n);
            return states.ToArray();
        }

        /// <summary>
        /// The batch entry: re-bake every villager moved to rig 12 (<see cref="CharacterOutfits.Rig12VillagerKeys"/>)
        /// with rig 12's clip add-ons, switch the tavern states on (<see cref="EnableRig12TavernStates"/>), save, and
        /// leave the editor (0 on success). Grep the log for <c>[tavern] CLI OK</c>.
        /// </summary>
        public static void BakeAndEnableRig12TavernCli()
        {
            string current = null;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                Debug.Log("[tavern] CLI start");
                foreach (string key in CharacterOutfits.Rig12VillagerKeys)
                {
                    current = VariantStem(CharacterRigKit.Rig12, key);
                    string villager = current;
                    // One line a step, with the time and the managed heap, so a run that stalls names its clip.
                    BakeVariant(CharacterRigKit.Rig12, key, withClipAddOns: true, (step, _) =>
                        Debug.Log($"[tavern] {villager} {step} t={watch.Elapsed.TotalSeconds:F1}s " +
                                  $"heap={GC.GetTotalMemory(false) / (1024 * 1024)}MB"));
                }
                current = "the switch";
                EnableRig12TavernStates();
                current = TavernPropTrackStep;
                Debug.Log(WriteRig12TavernPropTracks(dryRun: false));
                AssetDatabase.SaveAssets();
                Debug.Log("[tavern] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[tavern] CLI FAILED at '{current}': {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Switch the tavern states (<see cref="TavernStatesFor"/>) on for every villager moved to rig 12, appended
        /// after what each skin already draws. An EMPTY list is left alone (sprites); a skin missing one of the
        /// clips is a stale bake and stops the run. Running it twice changes nothing.
        /// </summary>
        public static void EnableRig12TavernStates()
        {
            int skins = 0;
            using (IRigScriptHost host = RigScriptHostFactory.Create())
            {
                CharacterSkinExtractor.Load9ForSkins(host, CharacterRigKit.Rig12);
                foreach (string key in CharacterOutfits.Rig12VillagerKeys)
                {
                    string path = VariantPathFor(CharacterRigKit.Rig12, key);
                    var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
                    if (def == null) throw new InvalidOperationException("Missing rig 12 villager skin: " + path);
                    var states = new List<string>(def.MeshStates ?? Array.Empty<string>());
                    if (states.Count == 0)
                    {
                        Debug.Log($"[tavern] {key}: MeshStates empty (sprites), left as found");
                        continue;
                    }
                    foreach (string state in TavernStatesFor(host, key))
                    {
                        if (!def.TryGetClip(state, out _))
                            throw new InvalidOperationException(
                                $"{key} has no '{state}' clip: re-bake it from rig 12 with its clip add-ons first.");
                        if (!states.Contains(state)) states.Add(state);
                    }
                    def.MeshStates = StatesWithClips(def, states.ToArray());
                    EditorUtility.SetDirty(def);
                    skins++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[tavern] switched the tavern states on for {skins} rig 12 villagers.");
        }
    }
}
