using System;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class CharacterSkinAssetBaker
    {
        public const string LoadPath = "Assets/_Project/Art/Characters/Iso/FisherLoadAnchors.json";

        // Use the same extractor and key packing as ComposeV9, preserving the existing
        // bind mesh, seated calibrations, switches and prop tracks on each skin.
        public static void BakeKeyed()
        {
            foreach (var kit in new[] { CharacterRigKit.Rig10, CharacterRigKit.Rig12 })
            {
                using var host = RigScriptHostFactory.Create();
                CharacterSkinExtractor.Load9ForSkins(host, kit);
                bool live = kit == CharacterRigKit.Rig10;
                var addon = live ? CharacterClipAddOn.Keyed10 : CharacterClipAddOn.Keyed12;
                var names = host.EvaluateString(addon.TakenClipsJs + ".join(',')").Split(',');
                var paths = new List<string>();
                if (live) paths.AddRange(Directory.GetFiles(AssetFolder, "*.asset"));
                else
                {
                    foreach (var key in CharacterOutfits.Rig12VillagerKeys) paths.Add(VariantPathFor(kit, key));
                    File.WriteAllText(LoadPath, host.EvaluateString(LoadExport));
                    AssetDatabase.ImportAsset(LoadPath);
                }
                foreach (string path in paths)
                {
                    var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path.Replace('\\', '/'));
                    if (!def) throw new InvalidOperationException(path);
                    var bones = CharacterSkinExtractor.ReadSkeleton9(host, def.Preset);
                    if (bones.Length != def.BoneCount) throw new InvalidOperationException(path);
                    for (int i = 0; i < bones.Length; i++)
                        if (bones[i].Id != def.Bones[i].Id) throw new InvalidOperationException(path);
                    var clips = new List<CharacterSkinDef.SkinClip>(def.Clips);
                    var states = new List<string>(def.MeshStates);
                    float worst = 0;
                    string at = "";
                    foreach (string name in names)
                    {
                        var rc = CharacterSkinExtractor.ReadClip9(host, def.Preset, name, bones, out string state);
                        var clip = ToClip(rc, state, bones.Length, ref worst, ref at);
                        clip.PackKeys();
                        clip.Face = rc.Face;
                        clip.Tool = rc.Tool;
                        clips.RemoveAll(c => c.StateKey == state);
                        clips.Add(clip);
                        if (states.Count > 0 && !states.Contains(state)) states.Add(state);
                    }
                    def.Clips = clips.ToArray();
                    def.MeshStates = StatesWithClips(def, states.ToArray());
                    def.ReachPx = CharacterSkinPose.MeasureReach(def);
                    if (!def.IsUsable()) throw new InvalidOperationException(path);
                    EditorUtility.SetDirty(def);
                    Debug.Log($"[keyed] {path} {names.Length} clips");
                }
            }
            AssetDatabase.SaveAssets();
        }

        // Keep the full basis rather than Euler angles. The hand span defines local X.
        const string LoadExport = @"(() => {
          const C = CharacterIso12, v = ([x,y,z]) => ({x,y,z});
          return JSON.stringify({Loads:C.KEYED.tables.filter(s=>/^(carry|crate)/.test(s.name)).map(s=>({
            State:s.name, Travel:s.travel||0, Frames:Array.from({length:s.frames},(_,k)=>{
              const p=C.pinsOf(C.evalClip(s.name,k/s.frames,'fisher')), a=p.load;
              return {Left:v(p.handL),Right:v(p.handR),Centre:v(a.c),Across:v(a.ax[0]),
                Forward:v(a.ax[1]),Up:v(a.ax[2]),Ground:a.hold==='ground'};
            })
          }))}, C.R7, 1);
        })()";
    }
}
