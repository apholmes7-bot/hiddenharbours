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

        // Keep old assets for regression comparisons. Switch the catalog only when
        // every eligible build has a calibrated stroke and all four helm clips.
        public static void BakePlayer13Cli()
        {
            var kit = CharacterRigKit.Rig13;
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9ForSkins(host, kit);
            var builds = CharacterBuilderDef.LoadShipped().Builds;
            var skins = new CharacterSkinDef[builds.Length];
            for (int i = 0; i < builds.Length; i++)
            {
                string key = builds[i].Preset;
                var def = skins[i] = BakeVariant(kit, key, true);
                def.MeshStates = Array.ConvertAll(def.Clips, x => x.StateKey);
                if (key != "boy" && key != "girl")
                {
                    var bones = CharacterSkinExtractor.ReadSkeleton9(host, key);
                    AppendSeatedHelms(host, def, bones, true);
                    AppendRowStroke(host, def, bones, true);
                }
                AppendRide(host, def, CharacterSkinExtractor.ReadSkeleton9(host, key));
                def.ReachPx = CharacterSkinPose.MeasureReach(def);
                EditorUtility.SetDirty(def);
            }
            for (int i = 0; i < builds.Length; i++)
            {
                builds[i].Visual.Skin = skins[i];
                EditorUtility.SetDirty(builds[i].Visual);
            }
            Debug.Log(CharacterBuilderContractBaker.Bake());
            AssetDatabase.SaveAssets();
        }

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
                // Cumberland's golfers still use the shared preset for both scene placement and repaint.
                if (build && build.Preset != key) continue;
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
            if (keys.Length == CharacterOutfits.Rig13Villagers.Length) BakeActivities13Cli();
            Debug.Log($"[cast13] finished {keys.Length} villagers");
        }
    }
}
