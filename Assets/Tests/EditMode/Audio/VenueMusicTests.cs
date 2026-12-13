using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// A venue's own music (the St Peters tavern's evening waltz): the beat clock's arithmetic, the
    /// open/closed and inside/outside mix, and the content gate on every <see cref="VenueMusicDef"/>.
    /// Nothing here is pinned to one recording: the content tests read tempo and length from the Def, so a
    /// new recording of the piece passes them as long as its Def tells the truth about it.
    /// </summary>
    public class VenueMusicTests
    {
        // A loop shaped like the waltz: 48 beats at 66 bpm, 48 kHz, a whole number of samples.
        private const int Rate = 48000;
        private const float Bpm = 66f;
        private const int BeatsPerBar = 3;
        private const int LoopBeats = 48;
        private static readonly long LoopSamples = (long)System.Math.Floor(MusicClockMath.LoopSamplesAtTempo(LoopBeats, Bpm, Rate));

        private static LoopClock Started()
        {
            var clock = new LoopClock("music.test", "venue.test", Bpm, BeatsPerBar, LoopBeats);
            clock.Restart(LoopSamples, Rate);
            return clock;
        }

        // ---- the clock's arithmetic -----------------------------------------------------------------

        [Test]
        public void ABeatAt66Bpm_IsElevenTwelfthsOfASecond_AndTheLoopIs48Beats()
        {
            Assert.That(MusicClockMath.SecondsPerBeat(66.0), Is.EqualTo(0.909090909).Within(1e-9));
            Assert.That(MusicClockMath.SecondsPerBeat(66.0) * 3, Is.EqualTo(2.727272727).Within(1e-9), "one bar");
            Assert.That(MusicClockMath.LoopSamplesAtTempo(48, 66.0, 48000), Is.EqualTo(2094545.4545).Within(1e-3));
            Assert.That(MusicClockMath.SecondsPerBeat(0.0), Is.EqualTo(0.0), "no tempo, no beat");
        }

        [Test]
        public void BeatFromSamplePosition_CountsAgainstTheLoopsOwnLength()
        {
            Assert.That(MusicClockMath.BeatInLoop(0, LoopSamples, LoopBeats), Is.EqualTo(0.0));
            Assert.That(MusicClockMath.BeatInLoop(LoopSamples / 2.0, LoopSamples, LoopBeats), Is.EqualTo(24.0).Within(1e-9));
            double secondBar = MusicClockMath.SecondsPerBeat(Bpm) * 3 * Rate;
            Assert.That(MusicClockMath.BeatInLoop(secondBar, LoopSamples, LoopBeats), Is.EqualTo(3.0).Within(1e-5));
            double last = MusicClockMath.BeatInLoop(LoopSamples - 1, LoopSamples, LoopBeats);
            Assert.That(last, Is.LessThan(48.0).And.GreaterThan(47.9999), "the last sample is just short of the top");
            Assert.That(MusicClockMath.BeatInLoop(LoopSamples, LoopSamples, LoopBeats), Is.EqualTo(0.0), "the loop's end is its top");
            Assert.That(MusicClockMath.BeatInLoop(LoopSamples + LoopSamples / 4.0, LoopSamples, LoopBeats), Is.EqualTo(12.0).Within(1e-9));
        }

        [TestCase(0.0, 0, 0)]
        [TestCase(0.99, 0, 0)]
        [TestCase(1.0, 1, 0)]
        [TestCase(2.5, 2, 0)]
        [TestCase(3.0, 0, 1)]
        [TestCase(3.5, 0, 1)]
        [TestCase(47.9, 2, 15)]
        public void BeatInBarAndBar_ForAWaltz(double beat, int beatInBar, int bar)
        {
            Assert.That(MusicClockMath.BeatInBar(beat, BeatsPerBar), Is.EqualTo(beatInBar));
            Assert.That(MusicClockMath.Bar(beat, BeatsPerBar), Is.EqualTo(bar));
        }

        [TestCase(0.0, 0.0)]
        [TestCase(1.5, 0.25)]
        [TestCase(3.0, 0.5)]
        [TestCase(6.0, 0.0)]
        [TestCase(46.5, 0.75)]
        [TestCase(48.0, 0.0)]
        [TestCase(51.0, 0.5)]
        public void SixBeatPhase_StartsAtTheLoopsTopAndRepeatsEightTimesAPass(double beats, double phase)
            => Assert.That(MusicClockMath.Phase(beats, 6.0), Is.EqualTo(phase).Within(1e-9));

        [Test]
        public void LoopClock_TracksTheSamplePosition_AndCountsAPassAtTheWrap()
        {
            var clock = Started();
            Assert.That(clock.Playing, Is.True);
            clock.Read((long)(LoopSamples * (24.5 / LoopBeats)));   // halfway through the downbeat of bar 8
            Assert.That(clock.Beat, Is.EqualTo(24.5).Within(1e-4));
            Assert.That(clock.BeatInBar, Is.EqualTo(0));
            Assert.That(clock.Bar, Is.EqualTo(8));
            clock.Read((long)(LoopSamples * (26.5 / LoopBeats)));
            Assert.That(clock.BeatInBar, Is.EqualTo(2), "the third beat of the bar");
            Assert.That(clock.Bar, Is.EqualTo(8));

            clock.Read(LoopSamples - 600);
            Assert.That(clock.Passes, Is.EqualTo(0));
            double before = clock.BeatsSinceStart;

            clock.Read(424);   // 1,024 samples later, across the join
            Assert.That(clock.Passes, Is.EqualTo(1), "the wrap is one pass");
            Assert.That(clock.Beat, Is.LessThan(0.01), "back at the top");
            double step = clock.BeatsSinceStart - before;
            double expected = 1024.0 / LoopSamples * LoopBeats;
            Assert.That(step, Is.EqualTo(expected).Within(1e-9),
                "BeatsSinceStart runs straight through the join: no gap and no double count");

            clock.Read(400);   // a small step back is a resync, not a wrap
            Assert.That(clock.Passes, Is.EqualTo(1));
        }

        [Test]
        public void LoopClock_SixBeatPhaseIsContinuousAcrossTheJoin()
        {
            var clock = Started();
            clock.Read(LoopSamples - 1);
            double end = clock.PhaseOver(6.0);
            Assert.That(end, Is.GreaterThan(0.9999), "the last sample of the pass is the end of a six-beat cycle");
            clock.Read(0);
            Assert.That(clock.PhaseOver(6.0), Is.EqualTo(0.0).Within(1e-9), "and the top is the start of the next");
            Assert.That(clock.BeatsSinceStart, Is.EqualTo(48.0).Within(1e-9));
        }

        [Test]
        public void LoopClock_UnderACapture_AdvancesByTheFrameStepNotTheSource()
        {
            var clock = Started();
            const float step = 1f / 60f;
            for (int i = 0; i < 60; i++) clock.Advance(step);   // one captured second
            Assert.That(clock.Captured, Is.True);
            Assert.That(clock.Beat, Is.EqualTo(1.1).Within(1e-4), "66 bpm is 1.1 beats a second");

            // Run on past the join on captured frames alone: the passes still count.
            int frames = (int)System.Math.Ceiling(MusicClockMath.SecondsPerBeat(Bpm) * LoopBeats * 60.0);
            for (int i = 0; i < frames; i++) clock.Advance(step);
            Assert.That(clock.Passes, Is.EqualTo(1));
            Assert.That(clock.BeatsSinceStart, Is.EqualTo((60 + frames) / 60.0 * 1.1).Within(1e-3));

            clock.Read(LoopSamples / 4);   // the capture ended: the source's word again
            Assert.That(clock.Captured, Is.False);
            Assert.That(clock.Beat, Is.EqualTo(12.0).Within(1e-4));
        }

        [Test]
        public void LoopClock_HoldsItsBeatWhenStopped_AndStartsAgainFromTheTop()
        {
            var clock = Started();
            clock.Read(LoopSamples / 2);
            clock.Stop();
            Assert.That(clock.Playing, Is.False);
            clock.Read(10);
            Assert.That(clock.Beat, Is.EqualTo(24.0).Within(1e-4), "a stopped clock does not move");
            clock.Restart(LoopSamples, Rate);
            Assert.That(clock.Beat, Is.EqualTo(0.0));
            Assert.That(clock.Passes, Is.EqualTo(0));
        }

        // ---- open/closed and inside/outside ------------------------------------------------------------

        private static VenueMusicDef Tuning()
        {
            var def = ScriptableObject.CreateInstance<VenueMusicDef>();
            def.OutsideGain = 0.5f;
            def.OutsideFullMetres = 5f;
            def.AudibleRadiusMetres = 25f;
            def.OutsideCutoffHz = 1000f;
            def.InsideCutoffHz = 16000f;
            return def;
        }

        [Test]
        public void Open_FadesInOverItsTime_NeverAHardStart()
        {
            float level = 0f;
            level = VenueMusicLogic.StepFade(level, true, 1f, 4f, 5f);
            Assert.That(level, Is.EqualTo(0.25f).Within(1e-6), "a quarter of the way after a quarter of the fade");
            for (int i = 0; i < 3; i++) level = VenueMusicLogic.StepFade(level, true, 1f, 4f, 5f);
            Assert.That(level, Is.EqualTo(1f));
            Assert.That(VenueMusicLogic.ShouldStart(true, false), Is.True);
            Assert.That(VenueMusicLogic.ShouldStart(true, true), Is.False, "already started");
            Assert.That(VenueMusicLogic.ShouldStart(false, false), Is.False, "closed: nothing starts");
        }

        [Test]
        public void Closed_FadesOutThenStops()
        {
            float level = 1f;
            level = VenueMusicLogic.StepFade(level, false, 2.5f, 4f, 5f);
            Assert.That(level, Is.EqualTo(0.5f).Within(1e-6));
            Assert.That(VenueMusicLogic.ShouldStop(false, true, level), Is.False, "still fading: not stopped yet");
            level = VenueMusicLogic.StepFade(level, false, 2.5f, 4f, 5f);
            Assert.That(level, Is.EqualTo(0f));
            Assert.That(VenueMusicLogic.ShouldStop(false, true, level), Is.True);
            Assert.That(VenueMusicLogic.ShouldStop(true, true, 0f), Is.False, "wanted again: it keeps playing");
        }

        [Test]
        public void Inside_IsFullAndOpen_OutsideIsQuieterAndMuffled()
        {
            var def = Tuning();
            try
            {
                Assert.That(VenueMusicLogic.Placement(1f, 0f, def), Is.EqualTo(1f), "in the room: full presence");
                Assert.That(VenueMusicLogic.Placement(1f, 100f, def), Is.EqualTo(1f), "in the room distance does not matter");
                Assert.That(VenueMusicLogic.Placement(0f, 3f, def), Is.EqualTo(0.5f), "by the walls: the outside level");
                Assert.That(VenueMusicLogic.Placement(0f, 15f, def), Is.GreaterThan(0f).And.LessThan(0.5f), "falling with distance");
                Assert.That(VenueMusicLogic.Placement(0f, 25f, def), Is.EqualTo(0f), "silent at the edge of earshot");
                Assert.That(VenueMusicLogic.Placement(0.5f, 3f, def), Is.EqualTo(0.75f).Within(1e-6), "crossing the threshold blends");

                Assert.That(VenueMusicLogic.CutoffHz(0f, def.OutsideCutoffHz, def.InsideCutoffHz), Is.EqualTo(1000f).Within(0.5f));
                Assert.That(VenueMusicLogic.CutoffHz(1f, def.OutsideCutoffHz, def.InsideCutoffHz), Is.EqualTo(16000f).Within(1f));
                Assert.That(VenueMusicLogic.CutoffHz(0.5f, def.OutsideCutoffHz, def.InsideCutoffHz), Is.EqualTo(4000f).Within(1f),
                    "halfway in log frequency is the geometric mean");

                float inside = 0f;
                inside = VenueMusicLogic.StepInside(inside, true, 0.3f, 0.6f);
                Assert.That(inside, Is.EqualTo(0.5f).Within(1e-6), "the walls open over the blend time");
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void SourceVolumeAndSongBus_FollowPresence()
        {
            Assert.That(VenueMusicLogic.Presence(0.5f, 0.5f), Is.EqualTo(0.25f));
            Assert.That(VenueMusicLogic.SourceVolume(0.6f, 1f, 0.8f), Is.EqualTo(0.48f).Within(1e-6));
            Assert.That(VenueMusicLogic.SourceVolume(0.6f, 0f, 0.8f), Is.EqualTo(0f), "absent: silent");
            Assert.That(VenueMusicLogic.SongBusGain(1f, 1f), Is.EqualTo(0f), "the songs give way at full presence");
            Assert.That(VenueMusicLogic.SongBusGain(0.5f, 1f), Is.EqualTo(0.5f));
            Assert.That(VenueMusicLogic.SongBusGain(1f, 0f), Is.EqualTo(1f), "a yield of zero leaves the songs alone");
        }

        [TestCase(2f, 1f)]
        [TestCase(5f, 1f)]
        [TestCase(25f, 0f)]
        [TestCase(40f, 0f)]
        public void DistanceFalloff_Edges(float distance, float expected)
            => Assert.That(VenueMusicLogic.DistanceFalloff(distance, 5f, 25f), Is.EqualTo(expected));

        // ---- content: every venue music Def -----------------------------------------------------------

        private static VenueMusicDef[] Defs()
        {
            var defs = Resources.LoadAll<VenueMusicDef>(AudioDirector.VenueMusicFolder);
            Assert.That(defs, Is.Not.Empty, "no VenueMusicDef under Resources/" + AudioDirector.VenueMusicFolder);
            return defs;
        }

        [Test]
        public void VenueMusicDefs_HaveStableIdsAndSaneTunables()
        {
            var defs = Defs();
            Assert.That(defs.Select(d => d.Id).Distinct().Count(), Is.EqualTo(defs.Length), "ids are unique");
            foreach (var d in defs)
            {
                Assert.That(d.Id, Does.Match(@"^music\.[a-z0-9]+(_[a-z0-9]+)*$"), d.name);
                Assert.That(d.VenueId, Does.Match(@"^[a-z]+(_[a-z]+)*\.[a-z0-9]+(_[a-z0-9]+)*$"), d.Id + " names its venue");
                Assert.That(d.Bpm, Is.GreaterThan(0f), d.Id);
                Assert.That(d.BeatsPerBar, Is.GreaterThan(0), d.Id);
                Assert.That(d.LoopBeats % d.BeatsPerBar, Is.EqualTo(0), d.Id + ": a loop is a whole number of bars");
                Assert.That(d.Volume, Is.GreaterThan(0f), d.Id + " would be silent");
                Assert.That(d.OutsideGain, Is.LessThanOrEqualTo(1f), d.Id + ": outside is not louder than inside");
                Assert.That(d.OutsideFullMetres, Is.LessThan(d.AudibleRadiusMetres), d.Id);
                Assert.That(d.OutsideCutoffHz, Is.LessThan(d.InsideCutoffHz), d.Id + ": the walls take the top off, not add it");
                Assert.That(d.FadeInSeconds, Is.GreaterThan(0f), d.Id + ": never a hard start");
                Assert.That(d.FadeOutSeconds, Is.GreaterThan(0f), d.Id + ": never a hard stop");
            }
        }

        [Test]
        public void VenueMusicDefs_NameAVenueThatExists()
        {
            // The venue's Def lives in World, which this assembly does not reference: read its id as data.
            var ids = AssetDatabase.FindAssets("t:TavernDef")
                .Select(g => AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(o => o != null)
                .Select(o => new SerializedObject(o).FindProperty("Id")?.stringValue)
                .ToArray();
            foreach (var d in Defs())
                Assert.That(ids, Does.Contain(d.VenueId), d.Id + " plays in a venue no Def names");
        }

        [Test]
        public void VenueMusicLoops_AreTheLengthTheirDefSays_AndImportedToStream()
        {
            foreach (var d in Defs())
            {
                Assert.That(d.Loop, Is.Not.Null, d.Id + " has no loop");
                double seconds = (double)d.Loop.samples / d.Loop.frequency;
                double expected = d.LoopBeats * MusicClockMath.SecondsPerBeat(d.Bpm);
                Assert.That(seconds, Is.EqualTo(expected).Within(0.001),
                    $"{d.Id}: the clip is {seconds:F6} s but {d.LoopBeats} beats at {d.Bpm} bpm is {expected:F6} s. " +
                    "A new recording needs its Def's tempo and length to match it, or the beat clock lies.");
                Assert.That(d.Loop.channels, Is.GreaterThanOrEqualTo(1));

                string path = AssetDatabase.GetAssetPath(d.Loop);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                Assert.That(importer, Is.Not.Null, path);
                var s = importer.defaultSampleSettings;
                Assert.That(s.loadType, Is.EqualTo(AudioClipLoadType.Streaming),
                    d.Id + ": a long music loop streams; decompressed it would hold tens of MB on a phone");
                Assert.That(s.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis), d.Id);
                Assert.That(s.sampleRateSetting, Is.EqualTo(AudioSampleRateSetting.PreserveSampleRate),
                    d.Id + ": resampling would change the frame count the beat clock counts against");
                Assert.That(importer.forceToMono, Is.False, d.Id + ": the loop is stereo");
            }
        }

        // ---- the tavern's band waltz ------------------------------------------------------------------
        // Pinned to the delivered band recording (its readme's numbers): 2,094,545 frames of 48 kHz stereo,
        // 66 bpm, 3/4, 16 bars, frame 0 the first downbeat, loop bar 9 (the B section) at frame 1,047,273.

        private const string TavernMusicId = "music.tavern_waltz";
        private const string BandLoopPath = "Assets/_Project/Audio/Music/TavernWaltz/tavern_waltz_band_loop.wav";
        private const string StandInLoopPath = "Assets/_Project/Audio/Music/TavernWaltz/tavern_waltz_loop.wav";
        private const int BandLoopFrames = 2094545;
        private const int BandLoopRate = 48000;
        private const int BandLoopChannels = 2;
        private const int BandLoopBars = 16;
        private const long BandSectionBFrame = 1047273;
        private const int BandSectionBBar = 8;   // 0-based: loop bar 9

        private static VenueMusicDef TavernDef()
        {
            var def = Defs().FirstOrDefault(d => d.Id == TavernMusicId);
            Assert.That(def, Is.Not.Null, "no VenueMusicDef with id " + TavernMusicId);
            return def;
        }

        [Test]
        public void TavernWaltz_PlaysTheBandRecording_AndTheStandInStaysInTheProject()
        {
            var def = TavernDef();
            Assert.That(def.Loop, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(def.Loop), Is.EqualTo(BandLoopPath), "the tavern plays the band version");
            Assert.That(AssetDatabase.LoadAssetAtPath<AudioClip>(StandInLoopPath), Is.Not.Null,
                "the stand-in recording stays in the project for the recorded video");
        }

        [Test]
        public void TavernWaltz_BandLoop_IsTheDeliveredFrameCount_At48kStereo()
        {
            var clip = TavernDef().Loop;
            Assert.That(clip.frequency, Is.EqualTo(BandLoopRate));
            Assert.That(clip.channels, Is.EqualTo(BandLoopChannels));
            Assert.That(clip.samples, Is.EqualTo(BandLoopFrames), "the import neither padded nor trimmed the loop");
        }

        [Test]
        public void TavernWaltz_TempoData_Is66Bpm_ThreeFour_SixteenBars()
        {
            var def = TavernDef();
            Assert.That(def.Bpm, Is.EqualTo(66f));
            Assert.That(def.BeatsPerBar, Is.EqualTo(3));
            Assert.That(def.LoopBeats, Is.EqualTo(BandLoopBars * def.BeatsPerBar));
        }

        [Test]
        public void TavernWaltz_ClockReadsFrameZeroAsTheFirstDownbeat_AndTheBSectionOnItsBar()
        {
            var def = TavernDef();
            var clock = LoopClock.For(def);
            clock.Restart(def.Loop.samples, def.Loop.frequency);
            clock.Read(0);
            Assert.That(clock.Beat, Is.EqualTo(0.0));
            Assert.That(clock.Bar, Is.EqualTo(0));
            Assert.That(clock.BeatInBar, Is.EqualTo(0), "frame zero is a downbeat");
            Assert.That(clock.PhaseOver(6.0), Is.EqualTo(0.0), "and the start of a two-bar animation cycle");

            clock.Read(BandSectionBFrame);
            Assert.That(clock.Bar, Is.EqualTo(BandSectionBBar));
            Assert.That(clock.BeatInBar, Is.EqualTo(0));
            Assert.That(clock.Beat, Is.EqualTo(BandSectionBBar * def.BeatsPerBar).Within(1e-3));
        }

        [Test]
        public void VenueMusicLoops_AreLfsTrackedAndHaveALicenceRow()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            string attributes = File.ReadAllText(Path.Combine(root, ".gitattributes"));
            string ledger = File.ReadAllText(Path.Combine(root, "Assets/_Project/Audio/LICENSES.md"));
            foreach (var d in Defs())
            {
                string path = AssetDatabase.GetAssetPath(d.Loop);
                string ext = Path.GetExtension(path).ToLowerInvariant();
                Assert.That(attributes, Does.Match(@"(?m)^\*\" + ext + @"\s+.*lfs"), path + " is not routed through Git LFS");
                string rel = path.Replace("Assets/_Project/Audio/", "");
                Assert.That(ledger, Does.Contain("`" + rel + "`"), path + " has no row in LICENSES.md");
            }
        }
    }
}
