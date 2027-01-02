using System.Collections.Generic;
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
    /// A region's outdoor theme (St Peters village): which mix fits the hour, the one playhead, the change of
    /// mix on the next bar line, the hand-over to a venue, and the content gate on every
    /// <see cref="RegionThemeDef"/>. The player is driven through fake voices: CI has no sound device, so what
    /// is checked is what the voices are told (which clip, from which frame, at which audio-clock time).
    /// </summary>
    public class RegionThemeTests
    {
        // ---- a timeline shaped like the delivered theme -------------------------------------------------
        private const int Rate = 48000;
        private const int Loop = 6063158;
        private const float Sunrise = 5.5f;
        private const float Sunset = 21.5f;

        // The composer's 40 bar lines (Cue-points.json), copied so the arithmetic tests do not need the asset.
        private static readonly int[] Bars =
        {
            0, 151579, 303158, 454737, 606316, 757895, 909474, 1061053, 1212632, 1364211,
            1515789, 1667368, 1818947, 1970526, 2122105, 2273684, 2425263, 2576842, 2728421, 2880000,
            3031579, 3183158, 3334737, 3486316, 3637895, 3789474, 3941053, 4092632, 4244211, 4395789,
            4547368, 4698947, 4850526, 5002105, 5153684, 5305263, 5456842, 5608421, 5760000, 5911579,
        };

        private static RegionThemeDef TestDef(float crossfade = 0.04f)
        {
            var def = ScriptableObject.CreateInstance<RegionThemeDef>();
            def.Id = "music.test_theme";
            def.RegionId = "region.test";
            def.SampleRate = Rate;
            def.LoopFrames = Loop;
            def.Bpm = 76f;
            def.BeatsPerBar = 4;
            def.BarStartFrames = (int[])Bars.Clone();
            def.DawnFromSunriseMinutes = 0f;
            def.DayFromSunriseMinutes = 120f;
            def.DuskFromSunsetMinutes = -90f;
            def.NightFromSunsetMinutes = 30f;
            def.FadeInSeconds = 4f;
            def.FadeOutSeconds = 5f;
            def.CrossfadeSeconds = crossfade;
            def.ScheduleLeadSeconds = 0.25f;
            def.Dawn = AudioClip.Create("dawn", 16, 2, Rate, false);
            def.Day = AudioClip.Create("day", 16, 2, Rate, false);
            def.Dusk = AudioClip.Create("dusk", 16, 2, Rate, false);
            def.Night = AudioClip.Create("night", 16, 2, Rate, false);
            return def;
        }

        private static void Destroy(RegionThemeDef def)
        {
            Object.DestroyImmediate(def.Dawn);
            Object.DestroyImmediate(def.Day);
            Object.DestroyImmediate(def.Dusk);
            Object.DestroyImmediate(def.Night);
            Object.DestroyImmediate(def);
        }

        // ---- which mix fits the hour --------------------------------------------------------------------
        // With sunrise 05:30 and sunset 21:30: dawn 05:30, day 07:30, dusk 20:00, night 22:00.

        [TestCase(5.5f, ThemeState.Dawn)]
        [TestCase(6.0f, ThemeState.Dawn)]
        [TestCase(7.49f, ThemeState.Dawn)]
        [TestCase(7.5f, ThemeState.Day)]
        [TestCase(12f, ThemeState.Day)]
        [TestCase(19.99f, ThemeState.Day)]
        [TestCase(20f, ThemeState.Dusk)]
        [TestCase(21.99f, ThemeState.Dusk)]
        [TestCase(22f, ThemeState.Night)]
        [TestCase(23.99f, ThemeState.Night)]
        [TestCase(0f, ThemeState.Night)]
        [TestCase(3f, ThemeState.Night)]
        [TestCase(5.49f, ThemeState.Night)]
        [TestCase(24f, ThemeState.Night)]
        public void StateAt_FollowsTheSkysHours_AndItsBoundaries(float hour, ThemeState expected)
        {
            var def = TestDef();
            try { Assert.That(RegionThemeLogic.StateAt(hour, Sunrise, Sunset, def), Is.EqualTo(expected)); }
            finally { Destroy(def); }
        }

        [Test]
        public void StateAt_MovesWithTheSky_WhenSunriseAndSunsetMove()
        {
            var def = TestDef();
            try
            {
                // A later sunrise: 06:30 is still night at a 07:00 first light, dawn at 07:00, day at 09:00.
                Assert.That(RegionThemeLogic.StateAt(6.5f, 7f, Sunset, def), Is.EqualTo(ThemeState.Night));
                Assert.That(RegionThemeLogic.StateAt(7f, 7f, Sunset, def), Is.EqualTo(ThemeState.Dawn));
                Assert.That(RegionThemeLogic.StateAt(9f, 7f, Sunset, def), Is.EqualTo(ThemeState.Day));
                // An offset that crosses midnight: night from 23:30 + 60 min = 00:30.
                def.NightFromSunsetMinutes = 60f;
                Assert.That(RegionThemeLogic.StateAt(0.25f, Sunrise, 23.5f, def), Is.EqualTo(ThemeState.Dusk));
                Assert.That(RegionThemeLogic.StateAt(0.5f, Sunrise, 23.5f, def), Is.EqualTo(ThemeState.Night));
            }
            finally { Destroy(def); }
        }

        [Test]
        public void StateAt_IsDeterministic()
        {
            var def = TestDef();
            try
            {
                var first = new List<ThemeState>();
                var second = new List<ThemeState>();
                for (int m = 0; m < 24 * 60; m++) first.Add(RegionThemeLogic.StateAt(m / 60f, Sunrise, Sunset, def));
                for (int m = 0; m < 24 * 60; m++) second.Add(RegionThemeLogic.StateAt(m / 60f, Sunrise, Sunset, def));
                Assert.That(second, Is.EqualTo(first));
                Assert.That(first.Distinct().Count(), Is.EqualTo(4), "a day runs through all four mixes");
            }
            finally { Destroy(def); }
        }

        // ---- the one playhead and the next bar line -----------------------------------------------------

        [Test]
        public void Playhead_IsTheAudioClockInFrames_WrappedIntoTheLoop()
        {
            Assert.That(RegionThemeLogic.AbsoluteFrame(0.0, Rate), Is.EqualTo(0));
            Assert.That(RegionThemeLogic.AbsoluteFrame(1.0, Rate), Is.EqualTo(48000));
            Assert.That(RegionThemeLogic.LoopFrame(Loop, Loop), Is.EqualTo(0), "the loop's end is its top");
            Assert.That(RegionThemeLogic.LoopFrame(Loop + 5, Loop), Is.EqualTo(5));
            Assert.That(RegionThemeLogic.LoopFrame(-1, Loop), Is.EqualTo(Loop - 1));
            // A frame's time reads back as that frame, for every bar line over many passes (no float drift).
            for (long pass = 0; pass < 1000; pass += 37)
                foreach (int bar in Bars)
                {
                    long abs = pass * Loop + bar;
                    Assert.That(RegionThemeLogic.AbsoluteFrame(RegionThemeLogic.DspAtFrame(abs, Rate), Rate), Is.EqualTo(abs));
                }
        }

        [Test]
        public void NextBar_IsTheNextBarLineFromTheCueList()
        {
            // Mid bar 3 (0-based 2): the next bar line is bar 4's frame.
            long d = RegionThemeLogic.FramesToNextBar(400000, Bars, Loop, 0, out int i);
            Assert.That(i, Is.EqualTo(3));
            Assert.That(d, Is.EqualTo(454737 - 400000));
            // Exactly on a bar line with no lead: that bar line.
            Assert.That(RegionThemeLogic.FramesToNextBar(1212632, Bars, Loop, 0, out i), Is.EqualTo(0));
            Assert.That(i, Is.EqualTo(8));
            // With a lead, a bar line closer than the lead waits for the one after.
            Assert.That(RegionThemeLogic.FramesToNextBar(1212632 - 100, Bars, Loop, 12000, out i), Is.EqualTo(100 + (1364211 - 1212632)));
            Assert.That(i, Is.EqualTo(9));
        }

        [Test]
        public void NextBar_WrapsPastTheLoopsEnd_ToBarOne()
        {
            long d = RegionThemeLogic.FramesToNextBar(6000000, Bars, Loop, 0, out int i);
            Assert.That(i, Is.EqualTo(0), "after the last bar line the next is the top of the next pass");
            Assert.That(d, Is.EqualTo(Loop - 6000000));
            // In the last bar, inside the lead of the top: bar 2 of the next pass.
            d = RegionThemeLogic.FramesToNextBar(Loop - 100, Bars, Loop, 12000, out i);
            Assert.That(i, Is.EqualTo(1));
            Assert.That(d, Is.EqualTo(100 + 151579));
            // In absolute frames the wrap lands on the next pass's bar line.
            long abs = 7L * Loop + 6000000;
            long at = RegionThemeLogic.NextBarAbsolute(abs, Bars, Loop, 0, out i);
            Assert.That(at, Is.EqualTo(8L * Loop));
            Assert.That(RegionThemeLogic.LoopFrame(at, Loop), Is.EqualTo(0));
        }

        [Test]
        public void EqualPowerCrossfade_KeepsThePowerConstant()
        {
            for (float x = 0f; x <= 1f; x += 0.05f)
            {
                float a = RegionThemeLogic.EqualPowerIn(x), b = RegionThemeLogic.EqualPowerOut(x);
                Assert.That(a * a + b * b, Is.EqualTo(1f).Within(1e-5f));
            }
            Assert.That(RegionThemeLogic.EqualPowerIn(0f), Is.EqualTo(0f));
            Assert.That(RegionThemeLogic.EqualPowerOut(1f), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(RegionThemeLogic.SwitchProgress(9.99, 10.0, 0.04f), Is.EqualTo(0f), "silent before its bar line");
            Assert.That(RegionThemeLogic.SwitchProgress(10.02, 10.0, 0.04f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(RegionThemeLogic.SwitchProgress(10.0, 10.0, 0f), Is.EqualTo(1f), "no crossfade is a cut on the bar line");
        }

        // ---- when it is heard ---------------------------------------------------------------------------

        [Test]
        public void Wanted_InItsRegion_UntilUnderWayOnTheWater()
        {
            Assert.That(RegionThemeLogic.Wanted("region.st_peters", "region.st_peters", false, 0f, 40f), Is.True, "on foot in the village");
            Assert.That(RegionThemeLogic.Wanted("region.st_peters", "region.st_peters", true, 10f, 40f), Is.True, "aboard at the wharf");
            Assert.That(RegionThemeLogic.Wanted("region.st_peters", "region.st_peters", true, 40f, 40f), Is.False, "under way, away from the wharf");
            Assert.That(RegionThemeLogic.Wanted("region.nine_mile_creek", "region.st_peters", false, 0f, 40f), Is.False, "another region");
            Assert.That(RegionThemeLogic.Wanted(null, "region.st_peters", false, 0f, 40f), Is.False, "no region reported");
            Assert.That(RegionThemeLogic.Wanted("region.st_peters", "", false, 0f, 40f), Is.False, "a def without a region");
        }

        [Test]
        public void AVenuesMusic_TakesOver_AndIndoorsIsQuieter()
        {
            Assert.That(RegionThemeLogic.Audible(1f, 1f, 0f), Is.EqualTo(1f));
            Assert.That(RegionThemeLogic.Audible(1f, 1f, 1f), Is.EqualTo(0f), "in the barroom on a music night: not heard");
            Assert.That(RegionThemeLogic.Audible(1f, 1f, 0.45f), Is.EqualTo(0.55f).Within(1e-6f), "by the tavern walls: shared");
            Assert.That(RegionThemeLogic.Placement(1f, 0.35f), Is.EqualTo(0.35f).Within(1e-6f));
            Assert.That(RegionThemeLogic.Placement(0f, 0.35f), Is.EqualTo(1f));
            Assert.That(RegionThemeLogic.ShouldStart(true, false, 1f), Is.False, "nothing starts under a venue that has it all");
            Assert.That(RegionThemeLogic.ShouldStop(true, true, 1f, 1f), Is.True, "the voices stop; the playhead runs on");
            Assert.That(RegionThemeLogic.ShouldStop(false, true, 0.1f, 0f), Is.False, "still fading out");
            Assert.That(RegionThemeLogic.ShouldStop(false, true, 0f, 0f), Is.True);
        }

        // ---- the player, through fake voices ------------------------------------------------------------

        private sealed class FakeVoice : IThemeVoice
        {
            public AudioClip Clip { get; set; }
            public int TimeSamples { get; set; }
            public float Volume { get; set; }
            public bool Scheduled;
            public double StartDsp = double.NaN, EndDsp = double.NaN;
            public int Starts, Stops;
            public readonly List<string> Log = new List<string>();
            public void PlayScheduled(double dsp) { Scheduled = true; StartDsp = dsp; Starts++; Log.Add($"play {Clip?.name} @{TimeSamples} t={dsp:R}"); }
            public void SetScheduledEndTime(double dsp) { EndDsp = dsp; Log.Add($"end t={dsp:R}"); }
            public void Stop() { if (Scheduled) Stops++; Scheduled = false; Log.Add("stop"); }
            public VoiceStart StartedOnTime(double dspNow) => dspNow < StartDsp ? VoiceStart.Waiting : VoiceStart.OnTime;
        }

        private static RegionThemeFrame Frame(double dsp, float hour, bool wanted = true, float venueYield = 0f, float dt = 1f / 60f)
            => new RegionThemeFrame
            {
                Wanted = wanted, Indoors = false, VenueYield = venueYield, Hour = hour,
                SunriseHour = Sunrise, SunsetHour = Sunset, DspNow = dsp, DeltaSeconds = dt, MusicBus = 1f,
            };

        /// <summary>Runs frames at 60 a second from <paramref name="from"/> to <paramref name="to"/>.</summary>
        private static double Run(RegionThemePlayer p, double from, double to, float hour, bool wanted = true, float venueYield = 0f)
        {
            double t = from;
            for (; t < to; t += 1.0 / 60.0) p.Tick(Frame(t, hour, wanted, venueYield));
            return t;
        }

        [Test]
        public void Start_EntersAtTheRunningPosition_NotTheTop()
        {
            var def = TestDef();
            var a = new FakeVoice(); var b = new FakeVoice();
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                double t0 = 1000.123;   // the audio clock has been running a while
                p.Tick(Frame(t0, 12f));
                Assert.That(p.Playing, Is.True);
                Assert.That(a.Starts, Is.EqualTo(1));
                Assert.That(a.Clip, Is.SameAs(def.Day), "noon is the day mix");
                long startAbs = RegionThemeLogic.AbsoluteFrame(a.StartDsp, Rate);
                Assert.That(a.TimeSamples, Is.EqualTo(RegionThemeLogic.LoopFrame(startAbs, Loop)),
                    "the voice starts at the playhead's frame for the moment it starts");
                Assert.That(a.StartDsp, Is.GreaterThan(t0).And.LessThanOrEqualTo(t0 + def.ScheduleLeadSeconds + 1e-9));
                Assert.That(a.TimeSamples, Is.Not.EqualTo(0));
                Assert.That(b.Starts, Is.EqualTo(0));
                Assert.That(p.Fade, Is.LessThan(1f), "it fades in");
            }
            finally { Destroy(def); }
        }

        [Test]
        public void ChangeOfHour_LandsOnTheNextBarLine_AtTheSamePosition_WithOneStart()
        {
            var def = TestDef();
            var a = new FakeVoice(); var b = new FakeVoice();
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                double t = Run(p, 500.0, 510.0, 19.9f);   // late day
                Assert.That(p.State, Is.EqualTo(ThemeState.Day));
                Assert.That(a.Starts, Is.EqualTo(1));

                // The hour turns to dusk.
                p.Tick(Frame(t, 20.0f));
                Assert.That(p.Switching, Is.True);
                Assert.That(p.PendingState, Is.EqualTo(ThemeState.Dusk));
                Assert.That(b.Clip, Is.SameAs(def.Dusk));
                Assert.That(b.Starts, Is.EqualTo(1));
                Assert.That(Bars, Does.Contain(b.TimeSamples), "the new mix starts on a bar line from the cue list");
                long switchAbs = RegionThemeLogic.AbsoluteFrame(b.StartDsp, Rate);
                Assert.That(RegionThemeLogic.LoopFrame(switchAbs, Loop), Is.EqualTo(b.TimeSamples),
                    "it starts at the same position the old mix reaches at that moment");
                Assert.That(b.StartDsp - t, Is.GreaterThanOrEqualTo(def.ScheduleLeadSeconds - 1.0 / Rate)
                                                 .And.LessThanOrEqualTo(def.ScheduleLeadSeconds + 151579.0 / Rate + 1.0 / Rate),
                    "the next bar line after the lead, within one bar");
                Assert.That(b.Volume, Is.EqualTo(0f), "silent until its bar line");
                Assert.That(a.Volume, Is.GreaterThan(0f), "the old mix plays on to the bar line: no gap");

                // Through the bar line and the crossfade.
                t = Run(p, t + 1.0 / 60.0, b.StartDsp + def.CrossfadeSeconds + 0.05, 20.0f);
                Assert.That(p.Switching, Is.False);
                Assert.That(p.State, Is.EqualTo(ThemeState.Dusk));
                Assert.That(p.ActiveVoice, Is.EqualTo(1));
                Assert.That(a.Scheduled, Is.False, "the old voice stopped after the crossfade");
                Assert.That(a.Starts, Is.EqualTo(1), "the old voice was never restarted");
                Assert.That(b.Starts, Is.EqualTo(1), "no double start");
                Assert.That(b.Volume, Is.GreaterThan(0f));
            }
            finally { Destroy(def); }
        }

        [Test]
        public void ChangeOfHour_WithNoCrossfade_IsASampleAccurateCut()
        {
            var def = TestDef(crossfade: 0f);
            var a = new FakeVoice(); var b = new FakeVoice();
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                double t = Run(p, 50.0, 60.0, 21.9f);
                p.Tick(Frame(t, 22.0f));
                Assert.That(b.Clip, Is.SameAs(def.Night));
                Assert.That(a.EndDsp, Is.EqualTo(b.StartDsp), "the old mix ends on the very sample the new one starts");
                Assert.That(b.Volume, Is.GreaterThan(0f), "a cut is heard from its first sample");
            }
            finally { Destroy(def); }
        }

        [Test]
        public void Wrap_ASwitchScheduledInTheLastBar_LandsOnTheTopOfTheNextPass()
        {
            var def = TestDef();
            var a = new FakeVoice(); var b = new FakeVoice();
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                // Start so that a few seconds later the playhead is in the loop's last bar.
                double inLastBar = RegionThemeLogic.DspAtFrame(3L * Loop + 6000000, Rate);
                double t = Run(p, inLastBar - 5.0, inLastBar, 7.0f);   // dawn
                p.Tick(Frame(t, 7.5f));                                 // day begins
                Assert.That(b.TimeSamples, Is.EqualTo(0), "the next bar line is the top of the next pass");
                Assert.That(RegionThemeLogic.AbsoluteFrame(b.StartDsp, Rate), Is.EqualTo(4L * Loop));
            }
            finally { Destroy(def); }
        }

        [Test]
        public void TheTavernTakesOver_AndLeavingReturnsToTheRunningPosition()
        {
            var def = TestDef();
            var a = new FakeVoice(); var b = new FakeVoice();
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                double t = Run(p, 200.0, 210.0, 12f);
                Assert.That(p.Audible, Is.GreaterThan(0f));

                p.Tick(Frame(t, 12f, venueYield: 1f));   // in the barroom on a music night
                Assert.That(p.Playing, Is.False, "the theme's voices stop: not heard under the waltz");
                Assert.That(a.Scheduled, Is.False);

                t = Run(p, t + 1.0 / 60.0, t + 95.0, 12f, venueYield: 1f);   // a while in the tavern
                Assert.That(p.Playing, Is.False);

                p.Tick(Frame(t, 12f));                     // out of the door
                Assert.That(p.Playing, Is.True);
                var voice = p.ActiveVoice == 0 ? a : b;
                long abs = RegionThemeLogic.AbsoluteFrame(voice.StartDsp, Rate);
                Assert.That(voice.TimeSamples, Is.EqualTo(RegionThemeLogic.LoopFrame(abs, Loop)),
                    "back at the position the music has reached, not where it stopped and not the top");
                Assert.That(p.Fade, Is.LessThan(0.1f), "it fades back in");
            }
            finally { Destroy(def); }
        }

        [Test]
        public void UnderWay_FadesOutOverItsTime_ThenStops()
        {
            var def = TestDef();
            var a = new FakeVoice(); var b = new FakeVoice();
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                double t = Run(p, 10.0, 20.0, 12f);
                Assert.That(p.Fade, Is.EqualTo(1f));
                t = Run(p, t, t + def.FadeOutSeconds * 0.5, 12f, wanted: false);
                Assert.That(p.Playing, Is.True, "still fading");
                Assert.That(p.Fade, Is.EqualTo(0.5f).Within(0.02f));
                Run(p, t, t + def.FadeOutSeconds * 0.6, 12f, wanted: false);
                Assert.That(p.Playing, Is.False);
                Assert.That(a.Scheduled || b.Scheduled, Is.False);
            }
            finally { Destroy(def); }
        }

        [Test]
        public void ThePlayer_IsDeterministic()
        {
            string RunOnce()
            {
                var def = TestDef();
                var a = new FakeVoice(); var b = new FakeVoice();
                try
                {
                    var p = new RegionThemePlayer(def, a, b);
                    double t = Run(p, 321.0, 330.0, 19.95f);
                    t = Run(p, t, t + 8.0, 20.5f);
                    t = Run(p, t, t + 8.0, 22.5f, venueYield: 0.5f);
                    Run(p, t, t + 8.0, 22.5f, wanted: false);
                    return string.Join("\n", a.Log) + "\n--\n" + string.Join("\n", b.Log);
                }
                finally { Destroy(def); }
            }
            Assert.That(RunOnce(), Is.EqualTo(RunOnce()));
        }

        // ---- content: every region theme def -----------------------------------------------------------

        private static RegionThemeDef[] Defs()
        {
            var defs = Resources.LoadAll<RegionThemeDef>(AudioDirector.RegionMusicFolder);
            Assert.That(defs, Is.Not.Empty, "no RegionThemeDef under Resources/" + AudioDirector.RegionMusicFolder);
            return defs;
        }

        [Test]
        public void RegionThemeDefs_HaveStableIdsAndSaneTunables()
        {
            var defs = Defs();
            Assert.That(defs.Select(d => d.Id).Distinct().Count(), Is.EqualTo(defs.Length), "ids are unique");
            foreach (var d in defs)
            {
                Assert.That(d.Id, Does.Match(@"^music\.[a-z0-9]+(_[a-z0-9]+)*$"), d.name);
                Assert.That(d.RegionId, Does.Match(@"^region\.[a-z0-9]+(_[a-z0-9]+)*$"), d.Id);
                Assert.That(d.Volume, Is.GreaterThan(0f), d.Id + " would be silent");
                Assert.That(d.FadeInSeconds, Is.GreaterThan(0f), d.Id + ": never a hard start");
                Assert.That(d.FadeOutSeconds, Is.GreaterThan(0f), d.Id + ": never a hard stop");
                Assert.That(d.CrossfadeSeconds, Is.LessThan(0.1f), d.Id + ": a change is a bar-line switch, tens of ms at most");
                Assert.That(d.ScheduleLeadSeconds, Is.GreaterThan(0f), d.Id);
                Assert.That(d.BarStartFrames, Is.Not.Empty, d.Id);
                Assert.That(d.BarStartFrames[0], Is.EqualTo(0), d.Id + ": the loop's top is bar 1");
                Assert.That(d.BarStartFrames, Is.Ordered.Ascending, d.Id);
                Assert.That(d.BarStartFrames.Distinct().Count(), Is.EqualTo(d.BarStartFrames.Length), d.Id);
                Assert.That(d.BarStartFrames.Last(), Is.LessThan(d.LoopFrames), d.Id);
                // The four starts are in the day's order (dawn, day, dusk, night) with the defaults' sky.
                float rise = DaylightHours.DefaultSunriseHour, set = DaylightHours.DefaultSunsetHour;
                Assert.That(RegionThemeLogic.StateAt(RegionThemeLogic.StartHour(rise, d.DawnFromSunriseMinutes), rise, set, d), Is.EqualTo(ThemeState.Dawn), d.Id);
                Assert.That(RegionThemeLogic.StateAt(RegionThemeLogic.StartHour(rise, d.DayFromSunriseMinutes), rise, set, d), Is.EqualTo(ThemeState.Day), d.Id);
                Assert.That(RegionThemeLogic.StateAt(RegionThemeLogic.StartHour(set, d.DuskFromSunsetMinutes), rise, set, d), Is.EqualTo(ThemeState.Dusk), d.Id);
                Assert.That(RegionThemeLogic.StateAt(RegionThemeLogic.StartHour(set, d.NightFromSunsetMinutes), rise, set, d), Is.EqualTo(ThemeState.Night), d.Id);
            }
        }

        [Test]
        public void RegionThemeMixes_AreAllTheDefsLength_AndImportedToStream()
        {
            foreach (var d in Defs())
            {
                var clips = new[] { d.Dawn, d.Day, d.Dusk, d.Night };
                Assert.That(clips, Has.None.Null, d.Id + " is missing a mix");
                foreach (var c in clips)
                {
                    Assert.That(c.samples, Is.EqualTo(d.LoopFrames), $"{d.Id}/{c.name}: the import neither padded nor trimmed the loop");
                    Assert.That(c.frequency, Is.EqualTo(d.SampleRate), $"{d.Id}/{c.name}");
                    Assert.That(c.channels, Is.EqualTo(2), $"{d.Id}/{c.name}: stereo");

                    string path = AssetDatabase.GetAssetPath(c);
                    var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                    Assert.That(importer, Is.Not.Null, path);
                    var s = importer.defaultSampleSettings;
                    Assert.That(s.loadType, Is.EqualTo(AudioClipLoadType.Streaming), path);
                    Assert.That(s.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis), path + ": Vorbis loops gaplessly, MP3 pads");
                    Assert.That(s.sampleRateSetting, Is.EqualTo(AudioSampleRateSetting.PreserveSampleRate), path);
                    Assert.That(importer.forceToMono, Is.False, path + ": stereo");
                    var normalize = new SerializedObject(importer).FindProperty("m_Normalize");
                    Assert.That(normalize, Is.Not.Null, path + ": the importer's normalise flag moved");
                    Assert.That(normalize.boolValue, Is.False, path + ": not normalised, the masters' relative loudness is kept");
                }
                Assert.That(clips.Select(c => c.samples).Distinct().Count(), Is.EqualTo(1), d.Id + ": all four mixes are the same length");
            }
        }

        [Test]
        public void RegionThemeMixes_AreLfsTrackedAndHaveALicenceRow()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            string attributes = File.ReadAllText(Path.Combine(root, ".gitattributes"));
            string ledger = File.ReadAllText(Path.Combine(root, "Assets/_Project/Audio/LICENSES.md"));
            foreach (var d in Defs())
                foreach (var c in new[] { d.Dawn, d.Day, d.Dusk, d.Night })
                {
                    string path = AssetDatabase.GetAssetPath(c);
                    string ext = Path.GetExtension(path).ToLowerInvariant();
                    Assert.That(attributes, Does.Match(@"(?m)^\*\" + ext + @"\s+.*lfs"), path + " is not routed through Git LFS");
                    Assert.That(ledger, Does.Contain("`" + path.Replace("Assets/_Project/Audio/", "") + "`"), path + " has no row in LICENSES.md");
                }
        }

        // ---- the St Peters village theme ----------------------------------------------------------------
        // Pinned to the delivered master: 6,063,158 frames of 48 kHz stereo, 40 bars of 4/4 at 76 bpm.

        private const string StPetersId = "music.st_peters_village";
        private const string CueSheetPath = "Assets/_Project/Audio/Music/RegionThemes/StPetersVillage/st_peters_village.cue-points.json";

        [System.Serializable]
        private sealed class CueSheet
        {
            public int end_frame_exclusive;
            public int sample_rate;
            public float bpm;
            public int bars;
            public int[] bar_start_frames;
        }

        [Test]
        public void StPetersVillage_IsTheDeliveredTimeline_AndPlaysInStPeters()
        {
            var def = Defs().FirstOrDefault(d => d.Id == StPetersId);
            Assert.That(def, Is.Not.Null, "no RegionThemeDef with id " + StPetersId);
            Assert.That(def.RegionId, Is.EqualTo("region.st_peters"));
            Assert.That(def.LoopFrames, Is.EqualTo(Loop));
            Assert.That(def.SampleRate, Is.EqualTo(Rate));
            Assert.That(def.Bpm, Is.EqualTo(76f));
            Assert.That(def.BeatsPerBar, Is.EqualTo(4));
            Assert.That(def.BarStartFrames, Is.EqualTo(Bars), "the bar lines are the cue sheet's");

            string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, CueSheetPath);
            var cue = JsonUtility.FromJson<CueSheet>(File.ReadAllText(full));
            Assert.That(def.BarStartFrames, Is.EqualTo(cue.bar_start_frames), "the def holds the cue sheet beside the mixes");
            Assert.That(cue.bars, Is.EqualTo(def.BarStartFrames.Length));
            Assert.That(cue.end_frame_exclusive, Is.EqualTo(def.LoopFrames));
            Assert.That(cue.sample_rate, Is.EqualTo(def.SampleRate));
        }

        [Test]
        public void StPetersVillage_DoesNotShareAFolderWithTheVenueMusic()
        {
            Assert.That(Resources.LoadAll<VenueMusicDef>(AudioDirector.RegionMusicFolder), Is.Empty);
            Assert.That(Resources.LoadAll<RegionThemeDef>(AudioDirector.VenueMusicFolder), Is.Empty);
        }
    }
}
