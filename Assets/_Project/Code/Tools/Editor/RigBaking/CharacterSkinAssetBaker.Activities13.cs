using System;
using System.Collections.Generic;
using System.Globalization;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class CharacterSkinAssetBaker
    {
        // A weekend shift can require different tools from the ordinary day.
        public static IEnumerable<(NpcDef npc, NpcActivityDef activity)> RoutineActivities()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:RoutineDef", new[] { "Assets/_Project/Data" }))
            {
                var routine = AssetDatabase.LoadAssetAtPath<RoutineDef>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var entry in routine.Entries)
                    if (entry.Doing) yield return (routine.Npc, entry.Doing);
                foreach (var day in routine.WeeklyDays ?? Array.Empty<RoutineWeeklyDay>())
                    foreach (var entry in day.Entries)
                        if (entry.Doing) yield return (routine.Npc, entry.Doing);
            }
        }

        static HashSet<string> RoutineStows(string preset)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (npc, activity) in RoutineActivities())
            {
                if (activity is not NpcAnglingActivityDef angling || npc.Build?.Visual?.Skin?.Preset != preset)
                    continue;
                var show = angling.Script.ShowCatch;
                keys.Add(show.StowClipKey);
                if (show.StowClipKeysByFacing != null) keys.UnionWith(show.StowClipKeysByFacing);
            }
            return keys;
        }

        // Refresh only the requested skins. Keep the existing weather meshes and visual links.
        public static void BakeActivitySkins13Cli()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-outfitKeys");
            if (index < 0) throw new ArgumentException("Specify -outfitKeys");
            var kit = CharacterRigKit.Rig13;
            var keys = args[index + 1].Split(',');
            foreach (string key in keys) BakeVariant(kit, key, true);
            Debug.Log(WriteTavernTracks(false, kit, keys));
            BakeActivities13(keys);
        }

        /// <summary>Who stands at a stove: the tavern's keeper and the cook of The Big Pot.</summary>
        static readonly string[] Cooks13 = { "hubert", "aunt_ginny" };

        /// <summary>Put the kitchen clips on The Big Pot's cook, on the skin she already has.</summary>
        public static void BakeBigPotCookCli() => BakeActivities13(new[] { "aunt_ginny" });

        public static void BakeActivities13Cli() => BakeActivities13(null);

        static void BakeActivities13(string[] keys)
        {
            var kit = CharacterRigKit.Rig13;
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9ForSkins(host, kit);
            foreach (var outfit in CharacterOutfits.Rig13Villagers)
            {
                if (keys != null && Array.IndexOf(keys, outfit.Key) < 0) continue;
                var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(VariantPathFor(kit, outfit.Key));
                if (!def) throw new InvalidOperationException(outfit.Key);
                SelectPersonalIdles(def);
                if (Array.IndexOf(Cooks13, outfit.Key) >= 0)
                    foreach (var clip in host.EvaluateString("CharacterIso13.KITCHEN.clips.join(',')").Split(','))
                        StampActivity(host, def, clip);
                StampActivity(host, def);
                def.MeshStates = Array.ConvertAll(def.Clips, clip => clip.StateKey);
                def.ReachPx = CharacterSkinPose.MeasureReach(def);
                EditorUtility.SetDirty(def);
            }
            if (keys == null || Array.IndexOf(keys, "hubert") >= 0)
            {
                BakeSpoon();
                Debug.Log(WriteTavernTracks(false, kit, new[] { "hubert" }));
            }
            if (keys == null || Array.IndexOf(keys, "aunt_ginny") >= 0)
                Debug.Log(WriteTavernTracks(false, kit, new[] { "aunt_ginny" }));
            StampCafe(host, keys);
            AssetDatabase.SaveAssets();
        }

        // Only the occupied couple and the keeper of the general store have these jobs.
        static void StampActivity(IRigScriptHost host, CharacterSkinDef def, string clipName = null)
        {
            string state = clipName ?? def.Preset switch
            {
                "lionel_cormier" => "waltzLead",
                "bernadette_pitre" => "waltzFollow",
                "marguerite_leblanc" => "turnSign",
                "hubert" => "warmHands",
                "angus_gillis" or "eileen_doiron" or "basil" => "lookSea",
                _ => null
            };
            if (state == null) return;
            var bones = CharacterSkinExtractor.ReadSkeleton9(host, def.Preset);
            var rc = CharacterSkinExtractor.ReadClip9(host, def.Preset, state, bones, out _);
            float worst = 0f;
            string at = "";
            var clip = ToClip(rc, state, bones.Length, ref worst, ref at);
            clip.Face = rc.Face;
            clip.Tool = rc.Tool;
            var clips = new List<CharacterSkinDef.SkinClip>(def.Clips);
            clips.RemoveAll(c => c.StateKey == state);
            clips.Add(clip);
            def.Clips = clips.ToArray();
            if (!state.StartsWith("waltz", StringComparison.Ordinal)) return;

            string role = state == "waltzLead" ? "Lead" : "Follow";
            var spot = AssetDatabase.LoadAssetAtPath<NpcDanceActivityDef>(
                $"Assets/_Project/Data/NPCs/Activities/DanceCoupleA{role}.asset");
            spot.StateKey = state;
            spot.WaltzBeats = (int)host.EvaluateNumber("CharacterIso13.DANCE.WALTZ.beats");
            spot.WaltzMiddle = new Vector2[rc.Frames];
            spot.WaltzPartner = new Vector2[rc.Frames];
            for (int f = 0; f < rc.Frames; f++)
            {
                string u = (f / (double)rc.Frames).ToString("R", CultureInfo.InvariantCulture);
                string row = host.EvaluateString("(function(C,u){" +
                    $"var s=C.evalClip('{state}',u,__hhClip.build),p=C.pinsOf(s).life.at,d=C.DANCE;" +
                    "var m=d.middle(u*d.WALTZ.beats);return [d.WALTZ.radius+m[0],m[1],p[0],p[1]].join(',');" +
                    "})(CharacterIso13," + u + ")");
                var v = Array.ConvertAll(row.Split(','), n => float.Parse(n, CultureInfo.InvariantCulture));
                spot.WaltzMiddle[f] = new Vector2(v[0], v[1]);
                spot.WaltzPartner[f] = new Vector2(v[2], v[3]);
            }
            EditorUtility.SetDirty(spot);
        }
    }
}
