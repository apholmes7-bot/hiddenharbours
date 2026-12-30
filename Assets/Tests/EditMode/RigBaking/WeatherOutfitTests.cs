using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    public class WeatherOutfitTests
    {
        sealed class Reading : IAttireWeather
        {
            public bool Cold { get; set; }
            public bool Raining { get; set; }
        }

        [TestCase(false, false, WeatherOutfit.Ordinary)]
        [TestCase(true, false, WeatherOutfit.Winter)]
        [TestCase(false, true, WeatherOutfit.Rain)]
        [TestCase(true, true, WeatherOutfit.Rain)]
        public void DoorAndWeatherAreIndependentOfPreviousOutfit(bool cold, bool rain, WeatherOutfit outside)
        {
            var weather = new Reading { Cold = cold, Raining = rain };
            Assert.AreEqual(outside, WeatherAttire.Choose(false, weather));
            Assert.AreEqual(WeatherOutfit.Ordinary, WeatherAttire.Choose(true, weather));
            Assert.AreEqual(outside, WeatherAttire.Choose(false, weather));
        }

        [Test]
        public void EveryMigratedVisualHasMatchingOutfits()
        {
            foreach (var o in CharacterOutfits.Rig13Villagers)
            {
                var v = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(
                    $"Assets/_Project/Data/Characters/{o.Stem}Iso.asset");
                Assert.IsNotNull(v.Skin, o.Key);
                Assert.AreSame(v.Skin, v.WinterOutfit.Wearer, o.Key);
                Assert.AreSame(v.Skin, v.RainOutfit.Wearer, o.Key);
                Assert.AreEqual($"attire.{o.Key}_winter", v.WinterOutfit.Id);
                Assert.AreEqual($"attire.{o.Key}_rain", v.RainOutfit.Id);
            }
        }

        [Test]
        public void CastRepaintsAndDefaultOutfitsShareOnePaletteWithoutEmbeddedMeshes()
        {
            TextAsset page = null;
            foreach (var o in CharacterOutfits.Rig13Villagers)
            {
                var build = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>(
                    $"Assets/_Project/Data/Characters/VillagerBuilds/{o.Stem}Build.asset");
                foreach (string season in new[] { "winter", "rain" })
                {
                    string path = $"Assets/_Project/Data/Characters/Weather/{o.Key}_{season}.asset";
                    var def = AssetDatabase.LoadAssetAtPath<CharacterAttireDef>(path);
                    Assert.IsNull(AssetDatabase.LoadAssetAtPath<Mesh>(path), path);
                    Assert.IsNotNull(def.Palette, path);
                    if (!page) page = def.Palette;
                    Assert.AreSame(page, def.Palette, path);
                    var ramps = System.Array.ConvertAll(def.Materials, m => m.Colors);
                    byte[] rgb = System.Convert.FromBase64String(page.text);
                    for (int m = 0; m < ramps.Length; ++m)
                        for (int k = 0; k < ramps[m].Length; ++k)
                        {
                            int p = 3 * ((def.PaletteRow + m) * def.PaletteWidth + k);
                            Assert.AreEqual(ramps[m][k], new Color32(rgb[p], rgb[p+1], rgb[p+2], 255), path);
                        }
                    if (!build) continue;
                    Assert.IsTrue(CharacterBuilder.TryRepaint(CharacterBuilderDef.LoadShipped(),
                        def.Wearer, o.BasePreset, build, out var colours, out var problem), problem);
                    if (def.ApplyPerson(ramps, colours)) Assert.IsTrue(def.MatchesPerson(ramps), path);
                }
            }
        }


        [Test]
        public void OrdinaryBakePixelsUnchangedByKit()
        {
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9ForSkins(host, CharacterRigKit.Rig12);
            host.Execute(@"function ordinary(key) {
                const r = CharacterIso12;
                return [0,2,4,6].map(dir => r.render({build:key,dir:dir,clip:'walk',frame:2}).rgba);
            }
            var original = {};");
            foreach (string key in CharacterOutfits.Rig12VillagerKeys)
                host.Execute($"original.{key}=ordinary('{key}');");
            host.Execute(File.ReadAllText(CharacterSkinAssetBaker.WeatherKit));
            host.Execute("CharacterIso12.clearCache();");
            foreach (string key in CharacterOutfits.Rig12VillagerKeys)
                Assert.IsTrue(host.EvaluateBool($"ordinary('{key}').every((a,i)=>a.every((v,j)=>v===original.{key}[i][j]))"), key);
        }

        [Test]
        public void WinterKitKeepsTheScarfOnBothSidesAndExpressionsAtTheEnd()
        {
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9ForSkins(host, CharacterRigKit.Rig12);
            host.Execute(File.ReadAllText(CharacterSkinAssetBaker.WeatherKit));
            host.Execute(@"function checkWinter(key) {
                const r = CharacterIso12;
                r.dressForWeather(key, 'winter');
                const {faces, groups} = r.buildOf(key).mesh;
                const scarf = faces.filter(f => f.part==='collar' && f.mat==='apron');
                const hasTail = side => scarf.some(f => f.v.every(p => side*p[1]>0) &&
                    Math.max(...f.v.map(p=>p[2])) - Math.min(...f.v.map(p=>p[2])) > 0.10);
                const start = faces.findIndex(f => f.group);
                return hasTail(1) && hasTail(-1) && start >= 0 && faces.slice(start).every(f => f.group) &&
                    Object.entries(groups).every(([name,[i,n]]) =>
                        faces.slice(i,i+n).every(f => f.group === name));
            }");
            foreach (string key in CharacterOutfits.Rig12VillagerKeys)
                Assert.IsTrue(host.EvaluateBool($"checkWinter('{key}')"), key);
        }

        [TestCase("rain")]
        [TestCase("winter")]
        public void EveryBindFitsEveryClip(string weather)
        {
            foreach (var person in CharacterOutfits.Rig13Villagers)
            {
                string key = person.Key;
                var def = AssetDatabase.LoadAssetAtPath<CharacterAttireDef>(
                    $"Assets/_Project/Data/Characters/Weather/{key}_{weather}.asset");
                Assert.IsNotNull(def, key);
                var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(
                    CharacterSkinAssetBaker.VariantPathFor(CharacterRigKit.Rig13, key));
                Assert.AreSame(skin, def.Wearer);
                Assert.IsTrue(skin.IsUsable());
                Mesh bind = def.Expand();
                Assert.AreEqual(0, bind.bindposes.Length, key);
                Assert.IsTrue(CharacterSkinPose.TryFaceRuns(bind.triangles, bind.vertexCount, out _, out _),
                    $"{def.Id} lost its consecutive face vertices");
                var vertices = bind.vertices;
                var normals = bind.normals;
                var weights = bind.boneWeights;
                var posed = new Vector3[vertices.Length];
                var directions = new Vector3[vertices.Length];
                var world = new Matrix4x4[skin.BoneCount];
                var matrices = new Matrix4x4[world.Length];
                var inverse = skin.BindMesh.bindposes;
                Object.DestroyImmediate(bind);
                foreach (var clip in skin.Clips)
                {
                    Assert.IsTrue(clip.KeysWellFormed(world.Length), clip.StateKey);
                    CharacterSkinPose.ComposeWorld(clip, clip.FrameCount / 2, skin.Bones, world);
                    for (int i = 0; i < world.Length; ++i) matrices[i] = world[i] * inverse[i];
                    CharacterSkinPose.Skin(matrices, weights, vertices, normals, posed, directions);
                    foreach (var v in posed)
                        if (!float.IsFinite(v.sqrMagnitude)) Assert.Fail($"{key} {clip.StateKey}");
                }
                TestContext.WriteLine($"{key} {weather} {skin.Clips.Length} clips");
            }
        }
    }
}
