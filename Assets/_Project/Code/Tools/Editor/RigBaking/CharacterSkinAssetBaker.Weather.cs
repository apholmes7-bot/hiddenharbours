using System;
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

        public static void BakeRain() => BakeWeather("rain");
        public static void BakeWinter() => BakeWeather("winter");

        // Optional -outfitKeys a,b,c refreshes only those wearers, preserving the
        // other assets and their embedded mesh ids.
        public static void BakeWeatherCli()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-outfitKeys");
            string[] keys = at < 0 ? CharacterOutfits.Rig12VillagerKeys : args[at + 1].Split(',');
            foreach (string key in keys)
                if (Array.IndexOf(CharacterOutfits.Rig12VillagerKeys, key) < 0)
                    throw new ArgumentException($"Unknown rig 12 villager {key}");
            BakeWeather("winter", keys);
            BakeWeather("rain", keys);
        }

        static void BakeWeather(string weather, string[] keys = null)
        {
            EnsureFolder(Wardrobe);
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9ForSkins(host, CharacterRigKit.Rig12);
            host.Execute(File.ReadAllText(WeatherKit));
            foreach (string key in keys ?? CharacterOutfits.Rig12VillagerKeys)
            {
                var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(VariantPathFor(CharacterRigKit.Rig12, key));
                host.Execute($"CharacterIso12.dressForWeather('{key}','{weather}');");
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
                else if (def.BindMesh)
                {
                    // CopySerialized can retain the previous native vertex stream
                    // across a change of topology. Replace the embedded mesh as
                    // BakeVariant does, retaining the asset and its external GUID.
                    var old = def.BindMesh;
                    AssetDatabase.RemoveObjectFromAsset(old);
                    UnityEngine.Object.DestroyImmediate(old, allowDestroyingAssets: true);
                }
                def.BindMesh = built.Mesh;
                AssetDatabase.AddObjectToAsset(built.Mesh, def);
                def.Wearer = skin;
                def.Id = $"attire.{key}_{weather}";
                def.Materials = RampsV9(mats);
                EditorUtility.SetDirty(def);
                Debug.Log($"[weather] {def.Id} {built.Vertices} vertices for {skin.Clips.Length} clips");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
