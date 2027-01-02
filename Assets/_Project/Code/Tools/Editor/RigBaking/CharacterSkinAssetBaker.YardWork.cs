using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    // The player's work out of doors: the axe, the bar and the scythe as held meshes, the clips that swing them, and on
    // each clip the rig's own place and attitude of the tool for every frame. Added to the player's bodies as they stand;
    // nothing else in a skin is touched.
    public static partial class CharacterSkinAssetBaker
    {
        public static void BakeYardWorkPlayerBodiesCli()
        {
            string current = "the tools";
            try
            {
                HeldPropFamily family = HeldPropFleet.FamilyNamed(HeldPropMeshDef.YardFamily);
                var pieces = new Dictionary<string, HeldPropMeshDef>(StringComparer.Ordinal);
                IReadOnlyList<string> variants;
                using (IRigScriptHost tools = RigScriptHostFactory.Create()) variants = HeldPropFleet.VariantsOf(tools, family);
                foreach (string v in variants)
                    {
                        HeldPropMeshDef made = RigPropMeshBaker.BakeHeld(HeldPropFleet.Make(family, v));
                        made.FlatTones = true;
                        EditorUtility.SetDirty(made);
                        Debug.Log($"[yard-work] {made.Id}: {made.SourceFaceCount} faces");
                    }
                AssetDatabase.SaveAssets();

                CharacterRigKit kit = CharacterRigKit.Rig13;
                using IRigScriptHost host = RigScriptHostFactory.Create();
                CharacterSkinExtractor.Load9ForSkins(host, kit, CharacterClipAddOn.YardWork13);
                string[] names = CharacterClipAddOn.YardWork13
                    .SelectMany(a => host.EvaluateString(a.TakenClipsJs + ".join(',')").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)).ToArray();
                foreach (string preset in Array.ConvertAll(CharacterBuilderDef.LoadShipped().Builds, b => b.Preset))
                {
                    current = preset;
                    var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(VariantPathFor(kit, preset));
                    if (def == null) throw new InvalidOperationException("no skin to add to");
                    var bones = CharacterSkinExtractor.ReadSkeleton9(host, preset);
                    var clips = new List<CharacterSkinDef.SkinClip>(def.Clips);
                    var states = new List<string>(def.MeshStates);
                    var tracks = new List<ClipPropTrack>(def.ClipProps ?? Array.Empty<ClipPropTrack>());
                    float worst = 0f;
                    string at = "";
                    foreach (string name in names)
                    {
                        RigSkinClip read = CharacterSkinExtractor.ReadClip9(host, preset, name, bones, out string state);
                        CharacterSkinDef.SkinClip clip = ToClip(read, state, bones.Length, ref worst, ref at);
                        clip.Face = read.Face ?? Array.Empty<byte>();
                        clip.Tool = read.Tool ?? Array.Empty<CharacterSkinDef.ToolKey>();
                        if (!clip.KeysWellFormed(def.BoneCount)) throw new InvalidOperationException(state + " does not fit its bones");
                        int frames = clip.FrameCount;
                        clip.PackKeys();
                        clips.RemoveAll(c => c.StateKey == state);
                        clips.Add(clip);
                        if (!states.Contains(state)) states.Add(state);
                        tracks.RemoveAll(t => t.StateKey == state);
                        if (!TryReadTrack(host, preset, state, frames, family, pieces, out ClipPropTrack track, "LIFE", variants))
                        {
                            if (!name.StartsWith("shove", StringComparison.Ordinal)) throw new InvalidOperationException(state + " holds no tool");
                            continue;   // he pushes with his bare hands
                        }
                        tracks.Add(track);
                    }
                    def.Clips = clips.ToArray();
                    def.MeshStates = states.ToArray();
                    def.ClipProps = tracks.ToArray();
                    def.ReachPx = CharacterSkinPose.MeasureReach(def);
                    EditorUtility.SetDirty(def);
                    Debug.Log($"[yard-work] baked {def.Id}, {names.Length} clips, {def.Clips.Length} in all");
                }
                AssetDatabase.SaveAssets();
                Debug.Log("[yard-work] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[yard-work] CLI FAILED at '{current}': {e}");
                EditorApplication.Exit(1);
            }
        }
    }
}
