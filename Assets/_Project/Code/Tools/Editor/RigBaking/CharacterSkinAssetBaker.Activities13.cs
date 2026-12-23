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
        public static void BakeActivities13Cli()
        {
            var kit = CharacterRigKit.Rig13;
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9ForSkins(host, kit);
            foreach (var outfit in CharacterOutfits.Rig13Villagers)
            {
                var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(VariantPathFor(kit, outfit.Key));
                if (!def) throw new InvalidOperationException(outfit.Key);
                SelectPersonalIdles(def);
                StampActivity(host, def);
                def.MeshStates = Array.ConvertAll(def.Clips, clip => clip.StateKey);
                def.ReachPx = CharacterSkinPose.MeasureReach(def);
                EditorUtility.SetDirty(def);
            }
            AssetDatabase.SaveAssets();
        }

        // Only the occupied couple and the keeper of the general store have these jobs.
        static void StampActivity(IRigScriptHost host, CharacterSkinDef def)
        {
            string state = def.Preset switch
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
