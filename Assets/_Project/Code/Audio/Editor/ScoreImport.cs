using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Audio.Editor
{
    /// <summary>
    /// <b>The rest of the score's defs</b>, built from the composer's cue sheets that sit beside the mixes under
    /// <see cref="RegionThemeImport.ScoreFolder"/>: the title loop, the three place tunes (home, light station,
    /// general store), the sea theme and the stinger set, each a Def under <see cref="DefsFolder"/>.
    ///
    /// <para><b>Idempotent.</b> Every run rewrites only what the cue sheets and the mixes say (the clips, the
    /// sample rate, the loop length, the pulse, the meter, the bar lines). The tunables (levels, fades, the
    /// places' areas and hours, the sea's thresholds, the stingers' rules) are written once, when a def is
    /// created, and never again, so an inspector edit survives a rebuild. Touches no scene.</para>
    /// </summary>
    public static class ScoreImport
    {
        /// <summary>Where the defs live (the director loads every one from Resources).</summary>
        public const string DefsFolder = "Assets/_Project/Audio/Resources/ScoreMusic";

        private const string Score = RegionThemeImport.ScoreFolder;
        private const string StPeters = "region.st_peters";

        /// <summary>The cue sheet's fields the defs take (the rest of the sheet is documentation).</summary>
        [Serializable]
        private sealed class CueSheet
        {
            public float pulse;
            public string meter;
            public int sample_rate;
            public int channels;
            public int bars;
            public int loop_end_exclusive;
            public int[] bar_start_frames;
        }

        [MenuItem("Hidden Harbours/Audio/Rebuild score defs (title, places, sea, stingers)")]
        public static void BuildAll()
        {
            AssetDatabase.Refresh();
            BuildTitle();
            BuildPlace("music.home", "Home", "home", "Home", new[] { "evening", "night" }, created: d =>
            {
                // The player's home: Ginny's cottage on her plot, both storeys (the upper one is drawn up the
                // screen over the ground floor, so the rectangle reaches up over it). Indoors only.
                d.Areas = new[] { Rect.MinMaxRect(79.0f, 25.2f, 89.0f, 35.0f) };
                d.IndoorsOnly = true;
                d.MixRule = PlaceMixRule.AlternateAtNight;
            });
            BuildPlace("music.light_station", "LightStation", "light_station", "LightStation", new[] { "day", "night" }, created: d =>
            {
                // The light station at the north-east point: the tower, the keepers' house and the ground
                // between them, ashore, in or out of doors.
                d.Areas = new[] { Rect.MinMaxRect(190.0f, 48.0f, 217.0f, 70.0f) };
                d.IndoorsOnly = false;
                d.MixRule = PlaceMixRule.AlternateAtNight;
            });
            // The general store: the open mix, and the quiet mix while a conversation is up (Core's
            // DialogueOpened / DialogueClosed).
            BuildPlace("music.general_store", "GeneralStore", "store", "Store", new[] { "open", "quiet" }, created: d =>
            {
                d.Areas = new[] { Rect.MinMaxRect(-2.0f, 31.7f, 7.0f, 39.2f) };
                d.IndoorsOnly = true;
                d.MixRule = PlaceMixRule.AlternateWhileTalking;
            });
            BuildSea();
            BuildStingers();
            AssetDatabase.SaveAssets();
        }

        private static void BuildTitle()
        {
            const string folder = Score + "/Title";
            var cue = ReadCue(folder + "/title.cue-points.json");
            var def = LoadOrCreate<ScoreThemeDef>("Title", out bool created);
            def.Id = "music.title";
            def.Role = ScoreRole.Title;
            def.Mixes = new[] { Clip(folder + "/title_loop.wav", stream: true) };
            // The title cue sheet lists the full piece's 26 bars; the loop is the first 24, ending where the
            // loop file ends (title_full.wav, the ending, is for video and not played).
            int loop = def.Mixes[0].samples;
            ApplyTimeline(def, cue, loop);
            if (created)
            {
                def.FadeInSeconds = 1f;
                def.FadeOutSeconds = 2f;
            }
            Save(def, "Title", created);
        }

        private static void BuildPlace(string id, string assetName, string stem, string folderName, string[] mixes,
                                       Action<ScoreThemeDef> created)
        {
            string folder = Score + "/" + folderName;
            var cue = ReadCue(folder + "/" + stem + ".cue-points.json");
            var def = LoadOrCreate<ScoreThemeDef>(assetName, out bool isNew);
            def.Id = id;
            def.Role = ScoreRole.Place;
            var clips = new AudioClip[mixes.Length];
            for (int i = 0; i < mixes.Length; i++) clips[i] = Clip(folder + "/" + stem + "_" + mixes[i] + ".wav", stream: true);
            def.Mixes = clips;
            ApplyTimeline(def, cue, cue.loop_end_exclusive);
            if (isNew)
            {
                def.RegionId = StPeters;
                def.FadeInSeconds = 1f;
                def.FadeOutSeconds = 2f;
                created(def);
            }
            Save(def, assetName, isNew);
        }

        private static void BuildSea()
        {
            const string folder = Score + "/Sea";
            var cue = ReadCue(folder + "/sea.cue-points.json");
            var def = LoadOrCreate<ScoreThemeDef>("Sea", out bool created);
            def.Id = "music.sea";
            def.Role = ScoreRole.Sea;
            def.Mixes = new[]
            {
                Clip(folder + "/sea_calm.wav", stream: true),
                Clip(folder + "/sea_breeze.wav", stream: true),
                Clip(folder + "/sea_rough.wav", stream: true),
            };
            ApplyTimeline(def, cue, cue.loop_end_exclusive);
            if (created)
            {
                def.OpenWaterRegionIds = new[] { "region.east_water", "region.south_water", "region.west_water" };
                def.FadeInSeconds = 4f;
                def.FadeOutSeconds = 5f;
            }
            Save(def, "Sea", created);
        }

        private static void BuildStingers()
        {
            const string folder = Score + "/Stingers";
            var def = LoadOrCreate<StingerSetDef>("Stingers", out bool created);
            def.Id = "music.stingers";
            def.NewDay = Clip(folder + "/sting_new_day.wav", stream: false);
            def.Sleep = Clip(folder + "/sting_sleep.wav", stream: false);
            def.Home = Clip(folder + "/sting_home.wav", stream: false);
            def.BigCatch = Clip(folder + "/sting_big_catch.wav", stream: false);
            def.WeatherTurns = Clip(folder + "/sting_weather_turns.wav", stream: false);
            def.Done = Clip(folder + "/sting_done.wav", stream: false);
            Save(def, "Stingers", created);
        }

        // ---- helpers ---------------------------------------------------------------------------------------

        private static void ApplyTimeline(ScoreThemeDef def, CueSheet cue, int loopFrames)
        {
            if (loopFrames <= 0) throw new InvalidDataException(def.Id + ": no loop length");
            int bars = 0;
            foreach (int f in cue.bar_start_frames) if (f < loopFrames) bars++;
            var list = new int[bars];
            Array.Copy(cue.bar_start_frames, list, bars);
            def.SampleRate = cue.sample_rate;
            def.LoopFrames = loopFrames;
            def.Bpm = cue.pulse;
            def.BeatsPerBar = BeatsPerBar(cue.meter);
            def.BarStartFrames = list;
        }

        private static CueSheet ReadCue(string assetPath)
        {
            string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
            if (!File.Exists(full)) throw new FileNotFoundException("no cue sheet", assetPath);
            var cue = JsonUtility.FromJson<CueSheet>(File.ReadAllText(full));
            if (cue == null || cue.bar_start_frames == null || cue.bar_start_frames.Length != cue.bars)
                throw new InvalidDataException(assetPath + ": the bar list does not hold " + (cue?.bars ?? 0) + " bars");
            if (cue.bar_start_frames.Length == 0 || cue.bar_start_frames[0] != 0)
                throw new InvalidDataException(assetPath + ": the first bar must start at frame 0");
            return cue;
        }

        private static T LoadOrCreate<T>(string assetName, out bool created) where T : ScriptableObject
        {
            string path = DefsFolder + "/" + assetName + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<T>(path);
            created = def == null;
            if (!created) return def;
            Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName, DefsFolder));
            return ScriptableObject.CreateInstance<T>();
        }

        private static void Save(ScriptableObject def, string assetName, bool created)
        {
            string path = DefsFolder + "/" + assetName + ".asset";
            if (created) AssetDatabase.CreateAsset(def, path);
            else EditorUtility.SetDirty(def);
            Debug.Log($"[ScoreImport] {path} ({(created ? "created" : "updated")})");
        }

        private static AudioClip Clip(string path, bool stream)
        {
            // A clip imported before the postprocessor knew its folder keeps its first settings: set them and
            // reimport (same meta, same guid). A no-op once they are right.
            if (AssetImporter.GetAtPath(path) is AudioImporter importer && RegionThemeImport.Apply(importer, stream))
                importer.SaveAndReimport();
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
