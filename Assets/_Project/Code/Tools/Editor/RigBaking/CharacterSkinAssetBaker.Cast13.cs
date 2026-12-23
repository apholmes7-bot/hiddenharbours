using System;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class CharacterSkinAssetBaker
    {
        const string CastFolder = "Assets/_Project/Data/Characters";
        static CharacterVisualDef Visual(string stem) =>
            AssetDatabase.LoadAssetAtPath<CharacterVisualDef>($"{CastFolder}/{stem}Iso.asset");

        public static void BakeCast13Cli()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-outfitKeys");
            var kit = CharacterRigKit.Rig13;
            string[] keys = at >= 0 ? args[at + 1].Split(',') : WeatherKeys;
            foreach (var key in keys)
            {
                var o = CharacterOutfits.Find(kit, key) ?? throw new ArgumentException(key);
                if (Array.IndexOf(args, "-reuseSkins") >= 0 &&
                    AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(VariantPathFor(kit, key))) continue;
                Debug.Log("[cast13] baking " + o.Key);
                BakeVariant(kit, key, true);
            }
            Debug.Log(WriteTavernTracks(false, kit, keys));
            BakeWeather("winter", keys);
            BakeWeather("rain", keys);
            foreach (string key in keys)
            {
                var o = CharacterOutfits.Find(kit, key);
                var v = Visual(o.Stem);
                if (!v)
                {
                    v = UnityEngine.Object.Instantiate(Visual(o.BaseStem));
                    v.Id = $"visual.{o.Key}_iso";
                    AssetDatabase.CreateAsset(v, $"{CastFolder}/{o.Stem}Iso.asset");
                }
                v.Skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(VariantPathFor(kit, key));
                v.WinterOutfit = AssetDatabase.LoadAssetAtPath<CharacterAttireDef>($"{Wardrobe}/{key}_winter.asset");
                v.RainOutfit = AssetDatabase.LoadAssetAtPath<CharacterAttireDef>($"{Wardrobe}/{key}_rain.asset");
                EditorUtility.SetDirty(v);
                if (CharacterOutfits.Has(CharacterRigKit.Rig10, key)) continue;
                var build = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>($"{CastFolder}/Builds/{o.Stem}Build.asset");
                if (!build)
                {
                    // The two schoolchildren otherwise share the creator's base builds.
                    var path = $"{CastFolder}/VillagerBuilds/{o.Stem}Build.asset";
                    build = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>(path);
                    if (!build)
                    {
                        var original = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>($"{CastFolder}/Builds/{o.BaseStem}Build.asset");
                        build = UnityEngine.Object.Instantiate(original);
                        build.Id = "char_build." + key;
                        build.Outfit = CharacterBuilderDef.LoadShipped().Contract.Preset(o.BasePreset).Values[
                            CharacterBuilderDef.LoadShipped().Contract.FieldIndex("outfit")];
                        AssetDatabase.CreateAsset(build, path);
                    }
                }
                build.Visual = v;
                EditorUtility.SetDirty(build);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[cast13] finished {keys.Length} villagers");
        }
    }
}
