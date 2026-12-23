using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Audio.Editor
{
    /// <summary>
    /// The region themes' import. Two parts, both idempotent:
    /// <list type="bullet">
    ///   <item><b>Import settings</b> (<see cref="OnPreprocessAudio"/>): every clip under
    ///   <see cref="ThemesFolder"/> is imported Streaming, Vorbis, its own sample rate, stereo, not normalised,
    ///   before its first import, so nothing is encoded twice. The same settings the tavern waltz uses: Vorbis
    ///   keeps the exact frame count (MP3 would pad the loop), and streaming keeps minutes of stereo out of
    ///   memory.</item>
    ///   <item><b>The def</b> (<see cref="BuildStPetersVillage"/>): reads the composer's cue sheet that sits
    ///   beside the four mixes and writes its timeline (sample rate, loop frames, tempo, meter, the bar-line
    ///   frames) and the four clips onto the def. The tunables (hours, levels, fades) are left as they are, so
    ///   running it again after an inspector edit changes nothing but the timeline.</item>
    /// </list>
    /// </summary>
    public sealed class RegionThemeImport : AssetPostprocessor
    {
        /// <summary>Where region theme mixes live (one folder per theme).</summary>
        public const string ThemesFolder = "Assets/_Project/Audio/Music/RegionThemes";

        /// <summary>Where the defs live (the director loads every one from Resources).</summary>
        public const string DefsFolder = "Assets/_Project/Audio/Resources/RegionMusic";

        // Vorbis quality (0..1): the tavern waltz's setting, transparent for this music.
        private const float Quality = 0.7f;

        /// <summary>Where the rest of the score lives (sea, title, stingers and the place tunes, one folder per
        /// piece). The same import as the region themes, except the stingers (see <see cref="StingersFolder"/>).</summary>
        public const string ScoreFolder = "Assets/_Project/Audio/Music/Score";

        /// <summary>The stingers: a few seconds each, played on a moment, so they are held compressed in memory
        /// and preloaded (a stream would open late), never streamed.</summary>
        public const string StingersFolder = ScoreFolder + "/Stingers";

        private void OnPreprocessAudio()
        {
            if (assetPath.StartsWith(StingersFolder + "/", StringComparison.Ordinal))
                Apply((AudioImporter)assetImporter, stream: false);
            else if (assetPath.StartsWith(ThemesFolder + "/", StringComparison.Ordinal)
                     || assetPath.StartsWith(ScoreFolder + "/", StringComparison.Ordinal))
                Apply((AudioImporter)assetImporter, stream: true);
        }

        /// <summary>Sets the theme import on <paramref name="importer"/>; true if anything changed. Not forced
        /// to mono, so no normalisation runs (Unity normalises only a downmix): the masters' levels are kept.
        /// <paramref name="stream"/> false is a short cue: compressed in memory and preloaded.</summary>
        internal static bool Apply(AudioImporter importer, bool stream = true)
        {
            var before = importer.defaultSampleSettings;
            var load = stream ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            bool preload = !stream;
            bool changed = importer.forceToMono || importer.ambisonic || importer.loadInBackground != stream
                || before.loadType != load
                || before.compressionFormat != AudioCompressionFormat.Vorbis
                || !Mathf.Approximately(before.quality, Quality)
                || before.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate
                || before.preloadAudioData != preload;
            importer.forceToMono = false;
            importer.ambisonic = false;
            importer.loadInBackground = stream;
            var s = before;
            s.loadType = load;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = Quality;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = preload;
            importer.defaultSampleSettings = s;
            // The serialized normalise and 3D flags have no public setter: cleared here so the meta says what
            // the clip is (stereo, never normalised, played 2D), like the tavern waltz's.
            var so = new SerializedObject(importer);
            changed |= ClearFlag(so, "normalize");
            changed |= ClearFlag(so, "3D");
            so.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        private static bool ClearFlag(SerializedObject so, string name)
        {
            var p = so.FindProperty(name) ?? so.FindProperty("m_" + char.ToUpperInvariant(name[0]) + name.Substring(1));
            if (p == null)
            {
                var names = new System.Text.StringBuilder();
                var it = so.GetIterator();
                for (bool enter = true; it.Next(enter); enter = false) names.Append(it.name).Append(' ');
                Debug.LogWarning("[RegionThemeImport] the importer has no serialized '" + name + "'; it has: " + names);
                return false;
            }
            switch (p.propertyType)
            {
                case SerializedPropertyType.Boolean when p.boolValue: p.boolValue = false; return true;
                case SerializedPropertyType.Integer when p.intValue != 0: p.intValue = 0; return true;
                default: return false;
            }
        }

        // ---- the St Peters village theme ---------------------------------------------------------------

        private const string StPetersFolder = ThemesFolder + "/StPetersVillage";
        private const string StPetersStem = "st_peters_village";
        private const string StPetersDefPath = DefsFolder + "/StPetersVillage.asset";
        private const string StPetersId = "music.st_peters_village";
        private const string StPetersRegionId = "region.st_peters";

        /// <summary>The cue sheet's fields the def takes (the rest of the sheet is documentation).</summary>
        [Serializable]
        private sealed class CueSheet
        {
            public float bpm;
            public string meter;
            public int sample_rate;
            public int channels;
            public int bars;
            public int loop_start_frame;
            public int end_frame_exclusive;
            public int[] bar_start_frames;
        }

        [MenuItem("Hidden Harbours/Audio/Rebuild St Peters village theme def")]
        public static void BuildStPetersVillage()
        {
            AssetDatabase.Refresh();
            string cuePath = StPetersFolder + "/" + StPetersStem + ".cue-points.json";
            string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, cuePath);
            if (!File.Exists(full)) throw new FileNotFoundException("no cue sheet", cuePath);
            var cue = JsonUtility.FromJson<CueSheet>(File.ReadAllText(full));
            if (cue == null || cue.bar_start_frames == null || cue.bar_start_frames.Length != cue.bars)
                throw new InvalidDataException(cuePath + ": the bar list does not hold " + (cue?.bars ?? 0) + " bars");
            if (cue.loop_start_frame != 0)
                throw new InvalidDataException(cuePath + ": the loop must start at frame 0");

            var def = AssetDatabase.LoadAssetAtPath<RegionThemeDef>(StPetersDefPath);
            bool created = def == null;
            if (created)
            {
                Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName, DefsFolder));
                def = ScriptableObject.CreateInstance<RegionThemeDef>();
            }

            def.Id = StPetersId;
            def.RegionId = StPetersRegionId;
            def.Dawn = Clip("dawn");
            def.Day = Clip("day");
            def.Dusk = Clip("dusk");
            def.Night = Clip("night");
            def.SampleRate = cue.sample_rate;
            def.LoopFrames = cue.end_frame_exclusive;
            def.Bpm = cue.bpm;
            def.BeatsPerBar = BeatsPerBar(cue.meter);
            def.BarStartFrames = (int[])cue.bar_start_frames.Clone();

            if (created) AssetDatabase.CreateAsset(def, StPetersDefPath);
            else EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();
            Debug.Log($"[RegionThemeImport] {StPetersDefPath}: {def.BarStartFrames.Length} bars, {def.LoopFrames} frames, " +
                      $"{def.Bpm} bpm {cue.meter} ({(created ? "created" : "updated")})");
        }

        private static AudioClip Clip(string state)
        {
            string path = StPetersFolder + "/" + StPetersStem + "_" + state + ".wav";
            // A clip imported before this postprocessor existed keeps its first settings: set them and
            // reimport (same meta, same guid). A no-op once they are right.
            if (AssetImporter.GetAtPath(path) is AudioImporter importer && Apply(importer)) importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new FileNotFoundException("no mix", path);
            return clip;
        }

        private static int BeatsPerBar(string meter)
        {
            if (string.IsNullOrEmpty(meter)) throw new InvalidDataException("the cue sheet has no meter");
            int slash = meter.IndexOf('/');
            string top = slash > 0 ? meter.Substring(0, slash) : meter;
            return int.Parse(top, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
