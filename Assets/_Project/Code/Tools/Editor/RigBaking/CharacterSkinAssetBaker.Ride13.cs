using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>The figures that ride: the bodies a player can wear. Nobody else sits on a quad, a trike or a bike, and
        /// what they do not use they do not carry.</summary>
        public static string[] RiderPresets() => Array.ConvertAll(CharacterBuilderDef.LoadShipped().Builds, b => b.Preset);

        /// <summary>The rider's clips onto every player figure of rig 13. Its mesh and the clips it already has are not
        /// touched. Grep the log for <c>[ride13] CLI OK</c>.</summary>
        public static void BakeRide13Cli()
        {
            try
            {
                using var host = RigScriptHostFactory.Create();
                CharacterSkinExtractor.Load9ForSkins(host, CharacterRigKit.Rig13);
                int skins = 0;
                long keys = 0;
                foreach (string preset in RiderPresets())
                {
                    string path = VariantPathFor(CharacterRigKit.Rig13, preset);
                    var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
                    if (!def) throw new InvalidOperationException("no rig 13 skin: " + path);
                    keys += AppendRide(host, def, CharacterSkinExtractor.ReadSkeleton9(host, preset));
                    def.ReachPx = CharacterSkinPose.MeasureReach(def);
                    EditorUtility.SetDirty(def);
                    AssetDatabase.SaveAssetIfDirty(def);
                    skins++;
                }
                Debug.Log($"[ride13] CLI OK: {skins} skins, {keys * 28 / 1048576.0:F2} MB of keys");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[ride13] CLI FAILED: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // Returns the bone keys added.
        static long AppendRide(IRigScriptHost host, CharacterSkinDef def, RigBone[] bones)
        {
            if (bones.Length != def.BoneCount) throw new InvalidOperationException("Skin skeleton changed: " + def.Id);
            for (int i = 0; i < bones.Length; i++)
                if (bones[i].Id != def.Bones[i].Id) throw new InvalidOperationException("Skin bone order changed: " + def.Id);
            string[] names = host.EvaluateString("CharacterIso13.RIDE.names().join(',')").Split(',');
            var clips = new List<CharacterSkinDef.SkinClip>(def.Clips);
            clips.RemoveAll(c => RiderPose.IsRide(c.StateKey));
            var states = new List<string>(def.MeshStates);
            states.RemoveAll(RiderPose.IsRide);
            long keys = 0;
            float worst = 0f;
            string at = "";
            foreach (string name in names)
            {
                var rc = CharacterSkinExtractor.ReadClip9(host, def.Preset, name, bones, out string state);
                if (state != name) throw new InvalidOperationException(name + " would be keyed " + state);
                var clip = ToClip(rc, state, bones.Length, ref worst, ref at);
                clip.Face = rc.Face;
                clip.Tool = rc.Tool;
                clips.Add(clip);
                states.Add(state);
                keys += (long)rc.Frames * bones.Length;
            }
            def.Clips = clips.ToArray();
            def.MeshStates = states.ToArray();
            return keys;
        }
    }
}
