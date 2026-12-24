using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;

namespace HiddenHarbours.Tests.RigBaking
{
    public class CharacterRig13BudgetTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void RecordSkinPayload(bool current)
        {
            var paths = new HashSet<string>();
            string Legacy(string key) => $"{CharacterSkinAssetBaker.AssetFolder}/{key}.asset";
            string New(string key) => CharacterSkinAssetBaker.VariantPathFor(CharacterRigKit.Rig13, key);
            foreach (var build in CharacterBuilderDef.LoadShipped().Builds)
                paths.Add(current ? New(build.Preset) : Legacy(build.Preset));
            foreach (var o in CharacterOutfits.Rig13Villagers)
            {
                var former = CharacterSkinAssetBaker.VariantPathFor(CharacterRigKit.Rig12, o.Key);
                paths.Add(current ? New(o.Key) : File.Exists(former) ? former :
                    File.Exists(Legacy(o.Key)) ? Legacy(o.Key) : Legacy(o.BasePreset));
            }
            long disk = 0, objects = 0, meshes = 0, keys = 0;
            int frames = 0;
            foreach (string path in paths)
            {
                var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
                Assert.IsNotNull(skin, path);
                disk += new FileInfo(path).Length;
                objects += Profiler.GetRuntimeMemorySizeLong(skin);
                meshes += Profiler.GetRuntimeMemorySizeLong(skin.BindMesh);
                foreach (var clip in skin.Clips)
                {
                    frames += clip.FrameCount;
                    keys += (long)clip.FrameCount * skin.BoneCount * (3 + 4) * sizeof(float);
                }
            }
            Debug.Log($"[rig13-budget] current={current} unique={paths.Count} disk={disk} profilerDefs={objects} profilerMeshes={meshes} decodedKeys={keys} frames={frames}");
        }
    }
}
