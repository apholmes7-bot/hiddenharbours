using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Audio.Editor
{
    /// <summary>
    /// Writes the outdoor tuning (place loops, songbirds, the sea by nearness) into the public clip set, so every value
    /// is on the asset and editable in the inspector rather than only a code default. The songbird phrases are the
    /// clips in <c>Ambient/Songbirds</c>, in name order. Run from the menu, or in batch mode with
    /// <c>-executeMethod HiddenHarbours.Audio.Editor.OutdoorTuningWriter.WriteFromBatch</c>.
    /// </summary>
    public static class OutdoorTuningWriter
    {
        private const string SetPath = "Assets/_Project/Audio/Resources/AudioClipSet.asset";
        private const string PhraseFolder = "Assets/_Project/Audio/Ambient/Songbirds";

        [MenuItem("Hidden Harbours/Audio/Write Outdoor Tuning Into The Clip Set")]
        public static void Write()
        {
            var set = AssetDatabase.LoadAssetAtPath<AudioClipSetDef>(SetPath);
            if (set == null) { Debug.LogError($"[OutdoorTuningWriter] no clip set at {SetPath}"); return; }
            AudioClip[] phrases = AssetDatabase.FindAssets("t:AudioClip", new[] { PhraseFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .Where(c => c != null)
                .ToArray();
            Undo.RecordObject(set, "Write outdoor tuning");
            var tuning = new OutdoorAudioTuning();
            tuning.Songbirds.Phrases = phrases;
            set.Outdoor = tuning;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OutdoorTuningWriter] wrote the outdoor tuning into {SetPath}: {tuning.Places.Length} place rows, " +
                      $"{phrases.Length} songbird phrases, place ease {tuning.PlaceEaseSeconds} s");
        }

        /// <summary>Batch mode entry point.</summary>
        public static void WriteFromBatch()
        {
            AssetDatabase.Refresh();
            Write();
        }
    }
}
