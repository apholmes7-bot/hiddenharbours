using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>The first body a new player wears, to look at before the rest are baked. Log:
        /// <c>[hand-acts] CLI OK</c>.</summary>
        public static void BakeHandActsPlayerCli()
            => BakeHandActs(new[] { CharacterBuilderDef.LoadShipped().Build(CharacterBuilderDef.LoadShipped().PlayerDefaultBuildId).Preset });

        /// <summary>Every body the player can choose.</summary>
        public static void BakeHandActsPlayerBodiesCli()
            => BakeHandActs(Array.ConvertAll(CharacterBuilderDef.LoadShipped().Builds, b => b.Preset));

        // Adds the reach clips (CharacterClipAddOn.Pick13) to skins already baked, and touches nothing else in them.
        static void BakeHandActs(string[] presets)
        {
            string current = null;
            try
            {
                CharacterRigKit kit = CharacterRigKit.Rig13;
                using IRigScriptHost host = RigScriptHostFactory.Create();
                CharacterSkinExtractor.Load9ForSkins(host, kit);
                string[] names = host.EvaluateString(CharacterClipAddOn.Pick13.TakenClipsJs + ".join(',')").Split(',');
                foreach (string preset in presets)
                {
                    current = preset;
                    var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(VariantPathFor(kit, preset));
                    if (def == null) throw new InvalidOperationException("no skin to add to");
                    var bones = CharacterSkinExtractor.ReadSkeleton9(host, preset);
                    var clips = new List<CharacterSkinDef.SkinClip>(def.Clips);
                    var states = new List<string>(def.MeshStates);
                    float worst = 0f;
                    string at = "";
                    foreach (string name in names)
                    {
                        RigSkinClip read = CharacterSkinExtractor.ReadClip9(host, preset, name, bones, out string state);
                        CharacterSkinDef.SkinClip clip = ToClip(read, state, bones.Length, ref worst, ref at);
                        clip.Face = read.Face ?? Array.Empty<byte>();
                        clip.Tool = read.Tool ?? Array.Empty<CharacterSkinDef.ToolKey>();
                        if (!clip.KeysWellFormed(def.BoneCount)) throw new InvalidOperationException(state + " does not fit its bones");
                        clip.PackKeys();
                        clips.RemoveAll(c => c.StateKey == state);
                        clips.Add(clip);
                        if (!states.Contains(state)) states.Add(state);
                    }
                    def.Clips = clips.ToArray();
                    def.MeshStates = states.ToArray();
                    def.ReachPx = CharacterSkinPose.MeasureReach(def);
                    EditorUtility.SetDirty(def);
                    Debug.Log($"[hand-acts] baked {def.Id}, {names.Length} clips, {def.Clips.Length} in all");
                }
                AssetDatabase.SaveAssets();
                Debug.Log("[hand-acts] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[hand-acts] CLI FAILED at '{current}': {e}");
                EditorApplication.Exit(1);
            }
        }
    }
}
