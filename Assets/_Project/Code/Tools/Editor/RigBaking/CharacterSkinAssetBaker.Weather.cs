using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using HiddenHarbours.Art;
using System.IO;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class CharacterSkinAssetBaker
    {
        const string Wardrobe = "Assets/_Project/Data/Characters/Weather";
        public const string WeatherKit = "docs/art/rigs/character/rig12/Art/characterIsoRig12.weather.js";

        static string[] WeatherKeys => Array.ConvertAll(CharacterOutfits.Rig13Villagers, o => o.Key);

        public static void BakeRain() => BakeWeather("rain");
        public static void BakeWinter() => BakeWeather("winter");

        // Optional -outfitKeys a,b,c refreshes only those wearers, preserving the
        // other geometry patches. Repack the shared palette after each cut.
        public static void BakeWeatherCli()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-outfitKeys");
            string[] keys = at < 0 ? WeatherKeys : args[at + 1].Split(',');
            foreach (string key in keys)
                if (Array.IndexOf(WeatherKeys, key) < 0)
                    throw new ArgumentException($"Unknown rig 13 villager {key}");
            BakeWeather("winter", keys);
            BakeWeather("rain", keys);
        }

        static void BakeWeather(string weather, string[] keys = null)
        {
            EnsureFolder(Wardrobe);
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9ForSkins(host, CharacterRigKit.Rig13);
            foreach (string key in keys ?? WeatherKeys)
            {
                var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(VariantPathFor(CharacterRigKit.Rig13, key));
                host.Execute($"(function(C,r){{if(r.weather){{Object.assign(C.BUILDS[r.key],r.weather['{weather}']);" +
                    $"C.clearCache();}}else C.dressForWeather(r.key,'{weather}');}})(CharacterIso13,__hhPeople.find(r=>r.key==='{key}'));");
                var (bones, groups, _, mats, _, _, built) = BindV9(host, key, null);
                if (bones.Length != skin.BoneCount || !System.Linq.Enumerable.SequenceEqual(groups, skin.FaceGroups))
                    throw new InvalidOperationException($"Face or bone contract changed on {key}");
                for (int i = 0; i < bones.Length; ++i)
                    if (bones[i].Id != skin.Bones[i].Id || bones[i].RestPos.ToVector3() != skin.Bones[i].RestPosition)
                        throw new InvalidOperationException($"Changed joint {key}/{bones[i].Id}");

                string path = $"{Wardrobe}/{key}_{weather}.asset";
                var def = AssetDatabase.LoadAssetAtPath<CharacterAttireDef>(path);
                if (!def)
                {
                    def = ScriptableObject.CreateInstance<CharacterAttireDef>();
                    AssetDatabase.CreateAsset(def, path);
                }
                foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (item is Mesh old)
                    {
                        AssetDatabase.RemoveObjectFromAsset(old);
                        UnityEngine.Object.DestroyImmediate(old, allowDestroyingAssets: true);
                    }
                def.Wearer = skin;
                def.Id = $"attire.{key}_{weather}";
                def.Materials = RampsV9(mats);
                try
                {
                    def.Patch = PackBind(skin.BindMesh, built.Mesh);
                    VerifyPatch(def, built.Mesh);
                }
                finally { UnityEngine.Object.DestroyImmediate(built.Mesh); }
                EditorUtility.SetDirty(def);
                Debug.Log($"[weather] {def.Id} {built.Vertices} vertices for {skin.Clips.Length} clips");
            }
            BakePalette();
            AssetDatabase.SaveAssets();
        }

        static void WriteStream<T>(BinaryWriter output, T[] source, T[] target, Action<BinaryWriter,T> literal)
            where T : struct, IEquatable<T>
        {
            var lookup = new Dictionary<T,int>();
            for (int i = 0; i < source.Length; ++i) lookup.TryAdd(source[i], i);
            for (int i = 0; i < target.Length;)
            {
                if (!lookup.TryGetValue(target[i], out int start))
                {
                    output.Write((ushort)0);
                    literal(output, target[i++]);
                    continue;
                }
                int n = 1;
                while (start + n < source.Length && i + n < target.Length &&
                       source[start + n].Equals(target[i + n])) ++n;
                output.Write(checked((ushort)n));
                output.Write(checked((ushort)start));
                i += n;
            }
        }

        static string PackBind(Mesh source, Mesh target)
        {
            if (!source.bindposes.SequenceEqual(target.bindposes) ||
                !CharacterSkinPose.TryFaceRuns(target.triangles, target.vertexCount, out _, out int[] counts))
                throw new InvalidDataException("Outfit must use the wearer's bind poses and rig triangle fans.");

            using var data = new MemoryStream();
            using (var output = new BinaryWriter(new DeflateStream(data, System.IO.Compression.CompressionLevel.Optimal, true)))
            {
                bool skirtWeights = target.boneWeights.Any(w => w.weight2 != 0f);
                if (skirtWeights) output.Write((ushort)0);
                output.Write(checked((ushort)target.vertexCount));
                void Vector(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
                WriteStream(output, source.vertices, target.vertices, Vector);
                WriteStream(output, source.normals, target.normals, Vector);
                WriteStream(output, source.boneWeights, target.boneWeights, (w, b) =>
                {
                    w.Write(checked((byte)b.boneIndex0)); w.Write(b.weight0);
                    w.Write(checked((byte)b.boneIndex1)); w.Write(b.weight1);
                    if (skirtWeights) { w.Write(checked((byte)b.boneIndex2)); w.Write(b.weight2); }
                });
                for (int channel = 0; channel < 3; ++channel)
                    WriteStream(output, CharacterAttireDef.Channel(source, channel),
                        CharacterAttireDef.Channel(target, channel), (w, a) => { Vector(w, a); w.Write(a.w); });
                foreach (int count in counts) output.Write(checked((byte)count));
            }
            return Convert.ToBase64String(data.ToArray());
        }

        static void VerifyPatch(CharacterAttireDef def, Mesh original)
        {
            Mesh mesh = def.Expand();
            try
            {
                if (!mesh.vertices.SequenceEqual(original.vertices) || !mesh.normals.SequenceEqual(original.normals) ||
                    !mesh.boneWeights.SequenceEqual(original.boneWeights) || !mesh.triangles.SequenceEqual(original.triangles))
                    throw new InvalidDataException($"Outfit patch changed geometry on {def.Id}");
                for (int c = 0; c < 3; ++c)
                    if (!CharacterAttireDef.Channel(mesh, c).SequenceEqual(CharacterAttireDef.Channel(original, c)))
                        throw new InvalidDataException($"Outfit patch changed UV{c} on {def.Id}");
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }

        // One lossless RGB page. Build the dark lookup separately for each outfit:
        // the rig resolves matching colours against that outfit's ramps only.
        static void BakePalette()
        {
            const string path = Wardrobe + "/WeatherPalette.txt";
            var outfits = new Dictionary<CharacterAttireDef, CharacterOutfits.Outfit>();
            foreach (string key in WeatherKeys)
                foreach (string season in new[] { "winter", "rain" })
                {
                    var def = AssetDatabase.LoadAssetAtPath<CharacterAttireDef>($"{Wardrobe}/{key}_{season}.asset");
                    if (def) outfits.Add(def, CharacterOutfits.Find(CharacterRigKit.Rig13, key));
                }
            int width = outfits.Keys.Max(d => d.Materials.Max(m => m.Colors.Length));
            using var bytes = new MemoryStream();
            foreach (var def in outfits.Keys.OrderBy(d => d.Id, StringComparer.Ordinal))
            {
                def.PaletteWidth = width;
                def.PaletteRow = (int)bytes.Length / (3 * width);
                var ramps = def.Materials.Select(m => m.Colors).ToArray();
                WriteBands(ramps);
                def.PersonRow = def.PaletteRow;
                var wearer = outfits[def];
                var build = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>(
                    $"Assets/_Project/Data/Characters/VillagerBuilds/{wearer.Stem}Build.asset");
                if (!build) build = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>(
                    $"Assets/_Project/Data/Characters/Builds/{wearer.Stem}Build.asset");
                if (!build) continue;
                if (!CharacterBuilder.TryRepaint(CharacterBuilderDef.LoadShipped(), def.Wearer, wearer.BasePreset,
                        build, out var colours, out var problem)) throw new InvalidDataException(problem);
                if (!def.ApplyPerson(ramps, colours)) continue;
                def.PersonRow = (int)bytes.Length / (3 * width);
                WriteBands(ramps);
            }

            void WriteBands(Color32[][] ramps)
            {
                var dark = IsoFacetMath.BuildDarkenedRamps(ramps);
                for (int band = 0; band < 3; ++band)
                    for (int m = 0; m < ramps.Length; ++m)
                        for (int x = 0; x < width; ++x)
                        {
                            int k = Math.Min(x, ramps[m].Length - 1);
                            Color32 c = band == 0 ? ramps[m][k] : band == 1 ? dark[m][k] : ramps[m][Math.Max(0, k - 1)];
                            bytes.WriteByte(c.r); bytes.WriteByte(c.g); bytes.WriteByte(c.b);
                        }
            }
            File.WriteAllText(path, Convert.ToBase64String(bytes.ToArray()));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var page = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            foreach (var def in outfits.Keys.OrderBy(d => d.Id, StringComparer.Ordinal))
            {
                def.Palette = page;
                EditorUtility.SetDirty(def);
            }
        }
    }
}
