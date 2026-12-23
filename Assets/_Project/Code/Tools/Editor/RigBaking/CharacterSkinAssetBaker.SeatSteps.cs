using System;
using System.Collections.Generic;
using System.Text;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    // Sitting down and standing up at a seat (NpcSeatedActivityDef.SitDownState / StandUpState). The rig 10 clips
    // sitDown and standUp are baked into every rig 12 villager's skin (they start and end on the seated base pose's
    // first frame, the feet still), but stayed off; this switches them on (MeshStates), so a villager arriving at a
    // seat plays them. A skin without the clips is left alone and its villager keeps the old snap into the seat.
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>The seat clips, in the order they are appended.</summary>
        public static readonly string[] SeatStepStates = { "sitDown", "standUp" };

        /// <summary>The batch entry: switch the seat clips on for every rig 12 villager (<see cref="SwitchOnSeatSteps"/>),
        /// save, and leave the editor (0 on success). Grep the log for <c>[seat-steps] CLI OK</c>.</summary>
        public static void SwitchOnSeatStepsBatchCli()
        {
            try
            {
                Debug.Log(SwitchOnSeatSteps(dryRun: false));
                Debug.Log("[seat-steps] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[seat-steps] CLI FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// <b>SeatSteps</b>, a named and idempotent step: for every villager moved to rig 12
        /// (<see cref="CharacterOutfits.Rig12VillagerKeys"/>), append <see cref="SeatStepStates"/> to what the skin draws
        /// when it carries both clips and does not draw them yet. An EMPTY list (sprites) and a skin missing either clip
        /// are left as found and named in the report. With <paramref name="dryRun"/> nothing is written; run twice, the
        /// second run writes nothing.
        /// </summary>
        public static string SwitchOnSeatSteps(bool dryRun)
        {
            var report = new StringBuilder();
            int changed = 0;
            foreach (string key in CharacterOutfits.Rig12VillagerKeys)
            {
                string path = VariantPathFor(CharacterRigKit.Rig12, key);
                var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
                if (def == null) throw new InvalidOperationException("Missing rig 12 villager skin: " + path);
                var states = new List<string>(def.MeshStates ?? Array.Empty<string>());
                if (states.Count == 0) { report.Append($"  {key}: MeshStates empty (sprites), left as found\n"); continue; }
                bool carries = true;
                foreach (string state in SeatStepStates)
                    if (!def.TryGetClip(state, out _)) carries = false;
                if (!carries) { report.Append($"  {key}: no sitDown/standUp clip, left as found (snaps into the seat)\n"); continue; }
                int before = states.Count;
                foreach (string state in SeatStepStates)
                    if (!states.Contains(state)) states.Add(state);
                if (states.Count == before) { report.Append($"  {key}: already on\n"); continue; }
                changed++;
                report.Append($"  {key}: {(dryRun ? "would switch" : "switched")} on {string.Join(", ", SeatStepStates)}\n");
                if (dryRun) continue;
                def.MeshStates = StatesWithClips(def, states.ToArray());
                EditorUtility.SetDirty(def);
            }
            if (!dryRun && changed > 0) AssetDatabase.SaveAssets();
            return $"[seat-steps] {(dryRun ? "dry run: " : "")}{changed} skin(s) {(dryRun ? "to change" : "changed")}\n" + report;
        }
    }
}
