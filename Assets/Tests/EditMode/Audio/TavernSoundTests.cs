using System;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// The tavern heard: the audio clock stays the band's timing authority over many loops (live reads quantised
    /// to the mixer's buffers, and a fixed-rate capture), the phrase never restarts as the player walks in and
    /// out, the walls open over the def's release, the room sits at its trim, and the outdoor beds duck under a
    /// roof. A test cannot listen: these are the measurable halves.
    /// </summary>
    public class TavernSoundTests
    {
        // The delivered band loop (its readme): 2,094,545 frames at 48 kHz, 16 bars of 3/4 at 66 bpm.
        private const int Rate = 48000;
        private const long LoopFrames = 2094545;
        private const float Bpm = 66f;
        private const int BeatsPerBar = 3;
        private const int LoopBeats = 48;
        private const double CycleBeats = 6.0;        // the band's two-bar animation cycle
        private const int Loops = 25;                 // at least twenty loops, as asked
        private const int MixerBufferSamples = 1024;  // the mixer reports its position once per buffer
        private const double ExactWithin = 1e-6;      // beats: the clock is exact to the sample it is handed

        private static LoopClock Started()
        {
            var clock = new LoopClock("music.test", "venue.test", Bpm, BeatsPerBar, LoopBeats);
            clock.Restart(LoopFrames, Rate);
            return clock;
        }

        /// <summary>The shorter way round between two phases on a circle of 1.</summary>
        private static double PhaseGap(double a, double b)
        {
            double d = Math.Abs(a - b);
            return Math.Min(d, 1.0 - d);
        }

        // ---- the audio clock is the timing authority --------------------------------------------------------

        [Test]
        public void TheClock_Over25LoopsOfALiveSource_IsTheSamplesBeat_WithNoDrift()
        {
            var clock = Started();
            var rng = new System.Random(20261215);
            double wallSamples = 0;
            long target = Loops * LoopFrames + LoopFrames / 3;
            long played = 0;
            double worstBeat = 0, worstPhase = 0;
            int frames = 0;
            while (played < target)
            {
                // A frame of 5 to 45 ms; the mixer has rendered whole buffers by then.
                wallSamples += (0.005 + rng.NextDouble() * 0.04) * Rate;
                played = (long)Math.Floor(wallSamples / MixerBufferSamples) * MixerBufferSamples;
                clock.Read(played % LoopFrames);
                frames++;

                double exactBeats = (double)played / LoopFrames * LoopBeats;
                worstBeat = Math.Max(worstBeat, Math.Abs(clock.BeatsSinceStart - exactBeats));
                worstPhase = Math.Max(worstPhase, PhaseGap(clock.PhaseOver(CycleBeats), MusicClockMath.Phase(exactBeats, CycleBeats)));
            }
            TestContext.WriteLine($"[Tavern sound] live: {frames} frames over {(double)played / LoopFrames:F2} loops; " +
                                  $"worst beat error {worstBeat:E2}, worst six-beat phase error {worstPhase:E2}");
            Assert.That(clock.Passes, Is.EqualTo(played / LoopFrames), "every pass counted, none twice");
            Assert.That(worstBeat, Is.LessThan(ExactWithin), "the beat is the sample position's, after every loop");
            Assert.That(worstPhase, Is.LessThan(ExactWithin), "the band's two-bar phase is the sample position's");
        }

        [Test]
        public void EveryLoopsFirstSample_IsTheDownbeat_AndTheStartOfABandCycle_For25Loops()
        {
            var clock = Started();
            for (int k = 1; k <= Loops; k++)
            {
                clock.Read(LoopFrames / 2);   // halfway through the pass
                clock.Read(LoopFrames - 1);   // its last sample
                clock.Read(0);                // the top again
                Assert.That(clock.Passes, Is.EqualTo(k));
                Assert.That(clock.Beat, Is.EqualTo(0.0), "loop " + k + ": frame zero is beat zero");
                Assert.That(clock.Bar, Is.EqualTo(0));
                Assert.That(clock.BeatInBar, Is.EqualTo(0), "a downbeat");
                Assert.That(clock.PhaseOver(CycleBeats), Is.EqualTo(0.0), "the start of a two-bar cycle");
                Assert.That(clock.BeatsSinceStart, Is.EqualTo((double)k * LoopBeats), "no rounding carried over");
            }
        }

        [Test]
        public void ARoundedAccumulator_WouldDrift_WhereTheClockDoesNot()
        {
            // What the clock replaces: each bar rounded to whole 60 fps frames and added up.
            const double fps = 60.0;
            double barSeconds = MusicClockMath.SecondsPerBeat(Bpm) * BeatsPerBar;
            double roundedBar = Math.Round(barSeconds * fps) / fps;
            int bars = Loops * LoopBeats / BeatsPerBar;
            double driftBeats = Math.Abs(roundedBar - barSeconds) * bars / MusicClockMath.SecondsPerBeat(Bpm);
            TestContext.WriteLine($"[Tavern sound] a bar rounded to {roundedBar * fps:F0} frames drifts {driftBeats:F3} beats over {bars} bars");
            Assert.That(driftBeats, Is.GreaterThan(1.0), "rounding each bar loses more than a beat over 25 loops");

            var clock = Started();
            for (int k = 0; k < Loops; k++) { clock.Read(LoopFrames * 3 / 4); clock.Read(0); }
            Assert.That(clock.BeatsSinceStart, Is.EqualTo(Loops * (double)LoopBeats), "the clock loses nothing");
        }

        [Test]
        public void TheClock_UnderA30fpsCapture_Over25Loops_FollowsTheFramesExactly()
        {
            var clock = Started();
            const float step = 1f / 30f;
            long frames = (long)Math.Ceiling(Loops * (double)LoopFrames / (step * (double)Rate)) + 7;
            double worst = 0;
            for (long n = 1; n <= frames; n++)
            {
                clock.Advance(step);
                double exactBeats = n * (double)step * Rate / LoopFrames * LoopBeats;
                worst = Math.Max(worst, Math.Abs(clock.BeatsSinceStart - exactBeats));
            }
            TestContext.WriteLine($"[Tavern sound] capture: {frames} frames, {clock.Passes} passes, worst beat error {worst:E2}");
            Assert.That(clock.Passes, Is.EqualTo(Loops));
            Assert.That(worst, Is.LessThan(1e-4), "in step with the captured frames after 25 loops (well under one sample)");
        }

        // ---- the venue's playback: never restarted, walls open over the release ----------------------------

        private sealed class TestVenue : IMusicVenue
        {
            public string VenueId { get; set; }
            public bool MusicWanted { get; set; }
            public bool ListenerInside { get; set; }
            public Vector2 Position { get; set; }
        }

        private static VenueMusicDef TavernWaltzCopy()
        {
            VenueMusicDef def = null;
            foreach (var d in Resources.LoadAll<VenueMusicDef>(AudioDirector.VenueMusicFolder))
                if (d.Id == "music.tavern_waltz") def = d;
            Assert.That(def, Is.Not.Null, "music.tavern_waltz");
            Assert.That(def.Loop, Is.Not.Null);
            return Object.Instantiate(def);   // never write the asset
        }

        [Test]
        public void WalkingInAndOut_NeverRestartsThePhrase_AndTheWallsOpenOverTheRelease()
        {
            var def = TavernWaltzCopy();
            var go = new GameObject("[test venue music]");
            try
            {
                var src = go.AddComponent<AudioSource>();
                var filter = go.AddComponent<AudioLowPassFilter>();
                var player = new VenueMusicPlayer(def, src, filter);
                var venue = new TestVenue { VenueId = def.VenueId, MusicWanted = true, Position = Vector2.zero };
                const float step = 1f / 60f;   // a captured frame, so the clock is deterministic here
                double beatStep = step * (double)def.Loop.frequency / def.Loop.samples * def.LoopBeats;
                Vector2 wall = new Vector2(def.OutsideFullMetres * 0.5f, 0f);
                Vector2 room = Vector2.zero;
                double last = double.NegativeInfinity;
                int frames = 0;

                void Tick(Vector2 at, bool inside)
                {
                    venue.ListenerInside = inside;
                    player.Tick(venue, at, step, step, 1f);
                    double now = player.Clock.BeatsSinceStart;
                    if (frames > 0)
                        Assert.That(now - last, Is.EqualTo(beatStep).Within(1e-6),
                            "frame " + frames + ": the phrase moves on by one frame, never back to the top");
                    last = now;
                    frames++;
                }

                // Settle outside by the wall, faded in.
                int fadeFrames = Mathf.CeilToInt(def.FadeInSeconds / step) + 1;
                for (int i = 0; i < fadeFrames; i++) Tick(wall, false);
                Assert.That(player.Started, Is.True);
                Assert.That(player.Inside, Is.EqualTo(0f));
                Assert.That(filter.enabled, Is.True);
                Assert.That(filter.cutoffFrequency, Is.EqualTo(def.OutsideCutoffHz).Within(0.5f), "muffled at the wall");
                float wallVolume = src.volume;
                Assert.That(src.panStereo, Is.LessThan(0f), "outside, the band is heard toward the building (to the listener's left)");
                Assert.That(src.panStereo, Is.EqualTo(VenueMusicLogic.Pan(wall, Vector2.zero, 0f, def.OutsidePanWidth, def.PanNearMetres)).Within(1e-5f));
                Assert.That(wallVolume, Is.EqualTo(def.Volume * def.OutsideGain).Within(1e-4f), "the outside level at the wall");

                int releaseFrames = Mathf.CeilToInt(def.InsideBlendSeconds / step);
                for (int pass = 0; pass < 10; pass++)
                {
                    // In: halfway through the release the walls are half open, after it fully.
                    for (int i = 0; i < releaseFrames / 2; i++) Tick(room, true);
                    Assert.That(player.Inside, Is.EqualTo((releaseFrames / 2) * step / def.InsideBlendSeconds).Within(1e-4f));
                    for (int i = releaseFrames / 2; i <= releaseFrames; i++) Tick(room, true);
                    Assert.That(player.Inside, Is.EqualTo(1f), "open within " + def.InsideBlendSeconds + " s (and a frame)");
                    Assert.That(src.volume, Is.EqualTo(def.Volume * VenueMusicLogic.RoomGain(def)).Within(1e-4f), "the room's level");
                    Assert.That(src.panStereo, Is.EqualTo(0f), "in the room: centred");
                    // Out again.
                    for (int i = 0; i <= releaseFrames; i++) Tick(wall, false);
                    Assert.That(player.Inside, Is.EqualTo(0f));
                    Assert.That(filter.cutoffFrequency, Is.EqualTo(def.OutsideCutoffHz).Within(0.5f));
                    Assert.That(src.volume, Is.EqualTo(wallVolume).Within(1e-4f));
                }
                Assert.That(player.Started, Is.True, "still the one playback");
                TestContext.WriteLine($"[Tavern sound] walked in and out 10 times over {frames} frames: {player.Clock.BeatsSinceStart:F3} beats, " +
                                      $"never restarted; wall cutoff {def.OutsideCutoffHz} Hz, release {def.InsideBlendSeconds} s, " +
                                      $"room trim {def.InsideTrimDb} dB, wall volume {wallVolume:F3}");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(def);
            }
        }

        [Test]
        public void OutsideThePanPointsAtTheBuilding_NarrowsCloseBy_AndCentresInTheRoom()
        {
            Vector2 venue = Vector2.zero;
            Assert.That(VenueMusicLogic.Pan(new Vector2(20f, 0f), venue, 0f, 0.6f, 4f), Is.EqualTo(-0.6f).Within(1e-6f),
                "the tavern straight to the left: panned left by the width");
            Assert.That(VenueMusicLogic.Pan(new Vector2(-20f, 0f), venue, 0f, 0.6f, 4f), Is.EqualTo(0.6f).Within(1e-6f), "and to the right");
            Assert.That(VenueMusicLogic.Pan(new Vector2(0f, 20f), venue, 0f, 0.6f, 4f), Is.EqualTo(0f).Within(1e-6f),
                "straight above or below on screen: centred");
            Assert.That(VenueMusicLogic.Pan(new Vector2(1f, 0f), venue, 0f, 0.6f, 4f), Is.EqualTo(-0.15f).Within(1e-6f),
                "a metre from the centre: narrowed by the near distance");
            Assert.That(VenueMusicLogic.Pan(new Vector2(20f, 0f), venue, 1f, 0.6f, 4f), Is.EqualTo(0f), "in the room: centred");
            Assert.That(VenueMusicLogic.Pan(new Vector2(20f, 0f), venue, 0.5f, 0.6f, 4f), Is.EqualTo(-0.3f).Within(1e-6f),
                "crossing the threshold: half way to centre");
            Assert.That(VenueMusicLogic.Pan(new Vector2(20f, 0f), venue, 0f, 0f, 4f), Is.EqualTo(0f), "a width of 0 is no placing");
        }

        [Test]
        public void UnderAConversation_TheBandDipsByTheDefsDepth_AndComesBack()
        {
            var def = TavernWaltzCopy();
            var go = new GameObject("[test venue music]");
            try
            {
                var src = go.AddComponent<AudioSource>();
                var player = new VenueMusicPlayer(def, src, go.AddComponent<AudioLowPassFilter>());
                var venue = new TestVenue { VenueId = def.VenueId, MusicWanted = true, ListenerInside = true, Position = Vector2.zero };
                const float step = 1f / 60f;
                int settle = Mathf.CeilToInt(Mathf.Max(def.FadeInSeconds, def.InsideBlendSeconds) / step) + 1;
                for (int i = 0; i < settle; i++) player.Tick(venue, Vector2.zero, step, step, 1f, float.NaN, false);
                float open = src.volume;
                int attack = Mathf.CeilToInt(def.TalkDuckAttackSeconds / step) + 1;
                for (int i = 0; i < attack; i++) player.Tick(venue, Vector2.zero, step, step, 1f, float.NaN, true);
                Assert.That(player.Talk, Is.EqualTo(1f));
                Assert.That(20f * Mathf.Log10(src.volume / open), Is.EqualTo(def.TalkDuckDb).Within(0.01f), "dipped by the def's depth");
                int release = Mathf.CeilToInt(def.TalkDuckReleaseSeconds / step) + 1;
                for (int i = 0; i < release / 2; i++) player.Tick(venue, Vector2.zero, step, step, 1f, float.NaN, false);
                Assert.That(src.volume, Is.GreaterThan(open * VenueMusicLogic.DbToGain(def.TalkDuckDb)).And.LessThan(open), "coming back over the release");
                for (int i = release / 2; i < release; i++) player.Tick(venue, Vector2.zero, step, step, 1f, float.NaN, false);
                Assert.That(src.volume, Is.EqualTo(open).Within(1e-5f), "back after the release");
                Assert.That(player.Started, Is.True, "the dip never stops or restarts the loop");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(def);
            }
        }

        [Test]
        public void TheRoom_IsItsTrimBelowTheDefsLevel_AndOutsideIsUntouchedByIt()
        {
            var def = ScriptableObject.CreateInstance<VenueMusicDef>();
            try
            {
                def.InsideTrimDb = -3.5f;
                def.OutsideGain = 0.45f;
                Assert.That(20f * Mathf.Log10(VenueMusicLogic.RoomTrim(1f, def)), Is.EqualTo(-3.5f).Within(1e-4f));
                Assert.That(VenueMusicLogic.RoomTrim(0f, def), Is.EqualTo(1f), "outside: no room trim");
                Assert.That(VenueMusicLogic.Placement(1f, 0f, def), Is.EqualTo(1f),
                    "the venue is still fully present in the room: the song bus yields all the way");
                def.InsideTrimDb = 0f;
                Assert.That(VenueMusicLogic.RoomTrim(1f, def), Is.EqualTo(1f), "0 dB is the def's level");
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void VenueMusicDefs_RoomTrimIsACut_AndOutsideIsNotLouderThanTheRoom()
        {
            foreach (var d in Resources.LoadAll<VenueMusicDef>(AudioDirector.VenueMusicFolder))
            {
                Assert.That(d.InsideTrimDb, Is.LessThanOrEqualTo(0f), d.Id);
                Assert.That(d.OutsideGain, Is.LessThanOrEqualTo(VenueMusicLogic.RoomGain(d)), d.Id + ": outside is not louder than the room");
                Assert.That(d.InsideBlendSeconds, Is.GreaterThan(0f), d.Id);
                Assert.That(d.TalkDuckDb, Is.LessThanOrEqualTo(0f), d.Id + ": a conversation dips the band, never lifts it");
                Assert.That(d.OutsidePanWidth, Is.InRange(0f, 1f), d.Id);
                Assert.That(d.PanNearMetres, Is.GreaterThan(0f), d.Id);
                TestContext.WriteLine($"[Tavern sound] {d.Id}: volume {d.Volume}, room trim {d.InsideTrimDb} dB, outside gain {d.OutsideGain}, " +
                                      $"wall cutoff {d.OutsideCutoffHz} Hz, release {d.InsideBlendSeconds} s");
            }
        }

        [Test]
        public void TheBandLoop_ImportsCompressedAndStreamed_AndItsBuiltSizeIsLogged()
        {
            VenueMusicDef def = null;
            foreach (var d in Resources.LoadAll<VenueMusicDef>(AudioDirector.VenueMusicFolder))
                if (d.Id == "music.tavern_waltz") def = d;
            Assert.That(def, Is.Not.Null);
            string path = UnityEditor.AssetDatabase.GetAssetPath(def.Loop);
            var importer = (UnityEditor.AudioImporter)UnityEditor.AssetImporter.GetAtPath(path);
            var s = importer.defaultSampleSettings;
            Assert.That(s.loadType, Is.EqualTo(AudioClipLoadType.Streaming));
            Assert.That(s.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis));
            Assert.That(def.Loop.samples, Is.EqualTo(LoopFrames), "the import keeps every frame: the loop stays seamless in length");
            // The editor's own "imported size" (internal): what the build carries for this clip.
            var getSize = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AudioUtil")?
                .GetMethod("GetSoundSize", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            object size = getSize?.Invoke(null, new object[] { def.Loop });
            long source = new System.IO.FileInfo(path).Length;
            // And the import's artifact files on disk (the compressed stream the build copies).
            long artifactBytes = 0;
            var guid = UnityEditor.AssetDatabase.GUIDFromAssetPath(path);
            var id = UnityEditor.Experimental.AssetDatabaseExperimental.ProduceArtifact(new UnityEditor.Experimental.ArtifactKey(guid));
            if (UnityEditor.Experimental.AssetDatabaseExperimental.GetArtifactPaths(id, out string[] artifacts))
                foreach (string a in artifacts)
                {
                    long bytes = System.IO.File.Exists(a) ? new System.IO.FileInfo(a).Length : 0;
                    artifactBytes += bytes;
                    TestContext.WriteLine($"[Tavern sound] artifact {System.IO.Path.GetFileName(a)}: {bytes} bytes");
                }
            TestContext.WriteLine($"[Tavern sound] {path}: source {source} bytes; artifacts {artifactBytes} bytes; AudioUtil size {size ?? "unknown"} " +
                                  $"(Vorbis quality {s.quality}, {s.loadType}, {def.Loop.frequency} Hz, {def.Loop.channels} ch)");
        }

        // ---- the outdoor beds under a roof -------------------------------------------------------------------

        [Test]
        public void UnderARoof_TheOutdoorBedsDuck_OverTheBlend_AndComeBack()
        {
            const float gain = 0.35f, blend = 0.35f, step = 0.05f;
            Assert.That(AudioDirectorLogic.UnderRoofGain(0f, gain), Is.EqualTo(1f), "outdoors: untouched");
            Assert.That(AudioDirectorLogic.UnderRoofGain(1f, gain), Is.EqualTo(gain), "indoors: the set's level");
            float indoors = 0f;
            int steps = 0;
            while (indoors < 1f) { indoors = VenueMusicLogic.StepInside(indoors, true, step, blend); steps++; }
            Assert.That(steps * step, Is.EqualTo(blend).Within(step), "ducked within the blend");
            while (indoors > 0f) indoors = VenueMusicLogic.StepInside(indoors, false, step, blend);
            Assert.That(AudioDirectorLogic.UnderRoofGain(indoors, gain), Is.EqualTo(1f), "back outdoors: back to full");
            Assert.That(AudioDirectorLogic.UnderRoofGain(1f, 1f), Is.EqualTo(1f), "a gain of 1 is no duck");
        }

        [Test]
        public void TheClipSet_CarriesSaneUnderRoofTunables_AndTheOverlayKeepsThePublicOnes()
        {
            var set = Resources.Load<AudioClipSetDef>(AudioClipSets.PublicSetName);
            Assert.That(set, Is.Not.Null);
            Assert.That(set.IndoorsAmbienceGain, Is.InRange(0f, 1f));
            Assert.That(set.IndoorsAmbienceBlendSeconds, Is.GreaterThan(0f));

            var privateSet = ScriptableObject.CreateInstance<AudioClipSetDef>();
            privateSet.IndoorsAmbienceGain = 1f;
            privateSet.IndoorsAmbienceBlendSeconds = 9f;
            var merged = AudioClipSets.Overlay(set, privateSet, out _);
            try
            {
                Assert.That(merged.IndoorsAmbienceGain, Is.EqualTo(set.IndoorsAmbienceGain), "the public set's tunable is played");
                Assert.That(merged.IndoorsAmbienceBlendSeconds, Is.EqualTo(set.IndoorsAmbienceBlendSeconds));
            }
            finally
            {
                Object.DestroyImmediate(privateSet);
                if (merged != set) Object.DestroyImmediate(merged);
            }
        }
    }
}
