using System.Collections.Generic;
using System.Globalization;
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
    /// The rest of the score: the place tunes (which mix by the hour, where they are heard), the bar-line
    /// arithmetic in 4/4, 6/8 and 3/4, the sea theme's gains and hysteresis, which tune leads and how one hands
    /// over to the next, the stingers' rules, the tavern band's hours, and the content gate on every
    /// <see cref="ScoreThemeDef"/> and the <see cref="StingerSetDef"/>. The players are driven through fake
    /// voices: CI has no sound device.
    /// </summary>
    public class ScoreThemeTests
    {
        private const int Rate = 48000;
        private const float Sunrise = 5.5f;
        private const float Sunset = 21.5f;

        // ---- the delivered timelines (Cue-points.json), copied so the arithmetic needs no asset -----------
        private const int SixteenBarLoop = 2425263;                 // home, store (4/4), the sea (32 bars of 6/8)
        private const int TwentyFourBarLoop = 3637895;             // light station, title loop (4/4)
        private const int WaltzLoop = 2094545;                      // the tavern band (16 bars of 3/4 at 66)

        private static readonly int[] FourFour16 =
        {
            0, 151579, 303158, 454737, 606316, 757895, 909474, 1061053, 1212632, 1364211,
            1515789, 1667368, 1818947, 1970526, 2122105, 2273684,
        };

        private static readonly int[] SixEight32 =
        {
            0, 75789, 151579, 227368, 303158, 378947, 454737, 530526, 606316, 682105, 757895, 833684,
            909474, 985263, 1061053, 1136842, 1212632, 1288421, 1364211, 1440000, 1515789, 1591579, 1667368,
            1743158, 1818947, 1894737, 1970526, 2046316, 2122105, 2197895, 2273684, 2349474,
        };

        /// <summary>16 bars of 3/4 at 66 over the waltz loop, each bar on its nearest frame.</summary>
        private static int[] ThreeFour16()
        {
            var bars = new int[16];
            for (int i = 0; i < 16; i++) bars[i] = (int)System.Math.Round(i * (double)WaltzLoop / 16.0);
            return bars;
        }

        // ---- places: which mix by the hour ---------------------------------------------------------------
        // With sunrise 05:30 and sunset 21:30 and the village's night (sunset + 30 to sunrise): night 22:00 to 05:30.

        [TestCase(12f, 0)]
        [TestCase(21.99f, 0)]
        [TestCase(22f, 1)]
        [TestCase(23.5f, 1)]
        [TestCase(0f, 1)]
        [TestCase(5.49f, 1)]
        [TestCase(5.5f, 0)]
        [TestCase(18f, 0)]
        public void PlaceState_TheAlternateMixIsLateAtNight(float hour, int expected)
        {
            Assert.That(ScoreThemeLogic.PlaceState(PlaceMixRule.AlternateAtNight, hour, Sunrise, Sunset, 30f, 0f),
                        Is.EqualTo(expected));
            Assert.That(ScoreThemeLogic.PlaceState(PlaceMixRule.MainOnly, hour, Sunrise, Sunset, 30f, 0f), Is.EqualTo(0),
                        "a place with one mix keeps it all day");
        }

        [Test]
        public void PlaceState_WithNoAlternateMix_KeepsTheMainOne()
        {
            var def = PlaceDef(PlaceMixRule.AlternateAtNight, withAlternate: false);
            try { Assert.That(ScoreThemeLogic.PlaceState(def, 23f, Sunrise, Sunset), Is.EqualTo(0)); }
            finally { Destroy(def); }
        }

        [TestCase(12f)]
        [TestCase(23.5f)]
        [TestCase(3f)]
        public void PlaceState_WhileTalking_IsTheQuietMix_AtAnyHour(float hour)
        {
            Assert.That(ScoreThemeLogic.PlaceState(PlaceMixRule.AlternateWhileTalking, hour, Sunrise, Sunset, 30f, 0f, talking: true),
                        Is.EqualTo(1));
            Assert.That(ScoreThemeLogic.PlaceState(PlaceMixRule.AlternateWhileTalking, hour, Sunrise, Sunset, 30f, 0f, talking: false),
                        Is.EqualTo(0));
            Assert.That(ScoreThemeLogic.PlaceState(PlaceMixRule.AlternateWhileTalking, hour, Sunrise, Sunset, 30f, 0f),
                        Is.EqualTo(0), "by the clock alone: no conversation");
            Assert.That(ScoreThemeLogic.PlaceState(PlaceMixRule.MainOnly, hour, Sunrise, Sunset, 30f, 0f, talking: true),
                        Is.EqualTo(0), "a talk never turns a one-mix place");
            Assert.That(ScoreThemeLogic.PlaceState(PlaceMixRule.AlternateAtNight, hour, Sunrise, Sunset, 30f, 0f, talking: true),
                        Is.EqualTo(ScoreThemeLogic.PlaceState(PlaceMixRule.AlternateAtNight, hour, Sunrise, Sunset, 30f, 0f)),
                        "a night place ignores talk");
        }

        [Test]
        public void PlaceState_WhileTalking_WithNoQuietMix_KeepsTheMainOne()
        {
            var quiet = PlaceDef(PlaceMixRule.AlternateWhileTalking);
            var lone = PlaceDef(PlaceMixRule.AlternateWhileTalking, withAlternate: false);
            try
            {
                Assert.That(ScoreThemeLogic.PlaceState(quiet, 12f, Sunrise, Sunset, talking: true), Is.EqualTo(1));
                Assert.That(ScoreThemeLogic.PlaceState(quiet, 12f, Sunrise, Sunset, talking: false), Is.EqualTo(0));
                Assert.That(ScoreThemeLogic.PlaceState(lone, 12f, Sunrise, Sunset, talking: true), Is.EqualTo(0));
            }
            finally { Destroy(quiet); Destroy(lone); }
        }

        [Test]
        public void ConversationCount_CountsOpenings_AndNeverGoesBelowZero()
        {
            int n = ScoreThemeLogic.ConversationCount(0, opened: false);
            Assert.That(n, Is.EqualTo(0), "a close with no open is ignored");
            n = ScoreThemeLogic.ConversationCount(n, opened: true);
            n = ScoreThemeLogic.ConversationCount(n, opened: true);
            Assert.That(n, Is.EqualTo(2));
            n = ScoreThemeLogic.ConversationCount(n, opened: false);
            Assert.That(n, Is.EqualTo(1), "one still up: still talking");
            n = ScoreThemeLogic.ConversationCount(n, opened: false);
            n = ScoreThemeLogic.ConversationCount(n, opened: false);
            Assert.That(n, Is.EqualTo(0));
        }

        [Test]
        public void TheStore_TurnsToItsQuietMixOnTheNextBar_AndBackWhenTheTalkCloses()
        {
            var def = PlaceDef(PlaceMixRule.AlternateWhileTalking);
            var a = new FakeVoice(); var b = new FakeVoice();
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                double t = 100.0;
                int State(bool talking) => ScoreThemeLogic.PlaceState(def, 12f, Sunrise, Sunset, talking);
                for (; t < 110.0; t += 1.0 / 60.0) p.Tick(Frame(def, t, true, State(false)));
                Assert.That(p.StateIndex, Is.EqualTo(0), "the open mix");

                p.Tick(Frame(def, t, true, State(true)));   // a conversation comes up
                Assert.That(p.Switching, Is.True);
                Assert.That(b.Clip, Is.SameAs(def.Mixes[1]), "the quiet mix is loaded");
                Assert.That(FourFour16, Does.Contain(b.TimeSamples), "on a bar line");
                double end = b.StartDsp + def.CrossfadeSeconds + 0.1;
                for (t += 1.0 / 60.0; t < end; t += 1.0 / 60.0) p.Tick(Frame(def, t, true, State(true)));
                Assert.That(p.StateIndex, Is.EqualTo(1), "quiet while talking");

                p.Tick(Frame(def, t, true, State(false)));   // the talk closes
                Assert.That(p.Switching, Is.True);
                Assert.That(a.Clip, Is.SameAs(def.Mixes[0]), "the open mix is loaded back");
                end = a.StartDsp + def.CrossfadeSeconds + 0.1;
                for (t += 1.0 / 60.0; t < end; t += 1.0 / 60.0) p.Tick(Frame(def, t, true, State(false)));
                Assert.That(p.StateIndex, Is.EqualTo(0), "open again");
                Assert.That(p.Playing, Is.True, "the tune never stopped");
            }
            finally { Destroy(def); }
        }

        [Test]
        public void TheGeneralStore_CarriesItsQuietMix_ForTalk()
        {
            var store = Def("music.general_store");
            Assert.That(store.MixRule, Is.EqualTo(PlaceMixRule.AlternateWhileTalking));
            Assert.That(store.Mixes.Length, Is.EqualTo(2), "open, quiet");
            Assert.That(AssetDatabase.GetAssetPath(store.Mixes[0]), Does.EndWith("Store/store_open.wav"));
            Assert.That(AssetDatabase.GetAssetPath(store.Mixes[1]), Does.EndWith("Store/store_quiet.wav"));
        }

        [Test]
        public void TheDoneStinger_IsOnTheSet()
        {
            var set = Resources.LoadAll<StingerSetDef>(AudioDirector.ScoreMusicFolder).FirstOrDefault();
            Assert.That(set, Is.Not.Null);
            Assert.That(set.ClipFor(StingerMoment.Done), Is.Not.Null, "QuestStepCompleted plays it");
        }

        [Test]
        public void PlaceWanted_AshoreInsideTheAreas_AndUnderARoofWhenIndoorsOnly()
        {
            var areas = new[] { Rect.MinMaxRect(0f, 0f, 10f, 10f) };
            var inside = new Vector2(5f, 5f);
            Assert.That(ScoreThemeLogic.PlaceWanted("region.a", "region.a", areas, true, false, true, inside), Is.True);
            Assert.That(ScoreThemeLogic.PlaceWanted("region.a", "region.a", areas, true, false, false, inside), Is.False, "outdoors, an indoor place is not heard");
            Assert.That(ScoreThemeLogic.PlaceWanted("region.a", "region.a", areas, false, false, false, inside), Is.True, "an outdoor place is");
            Assert.That(ScoreThemeLogic.PlaceWanted("region.a", "region.a", areas, false, true, false, inside), Is.False, "never aboard");
            Assert.That(ScoreThemeLogic.PlaceWanted("region.a", "region.a", areas, true, false, true, new Vector2(11f, 5f)), Is.False, "under another roof");
            Assert.That(ScoreThemeLogic.PlaceWanted("region.b", "region.a", areas, true, false, true, inside), Is.False, "another region");
            Assert.That(ScoreThemeLogic.PlaceWanted(null, "region.a", areas, true, false, true, inside), Is.False);
        }

        // ---- the bar-line switch in 4/4, 6/8 and 3/4 ----------------------------------------------------

        private static IEnumerable<TestCaseData> Meters()
        {
            yield return new TestCaseData("4/4", FourFour16, SixteenBarLoop).SetName("BarLine_4_4");
            yield return new TestCaseData("6/8", SixEight32, SixteenBarLoop).SetName("BarLine_6_8");
            yield return new TestCaseData("3/4", ThreeFour16(), WaltzLoop).SetName("BarLine_3_4");
        }

        [TestCaseSource(nameof(Meters))]
        public void NextBar_IsACueBar_AtLeastTheLeadAhead_AndWithinOneBar(string meter, int[] bars, int loop)
        {
            long lead = RegionThemeLogic.AbsoluteFrame(0.25, Rate);
            long bar = bars[1] - bars[0];
            for (long abs = 7L * loop - 3 * bar; abs < 7L * loop + 3 * bar; abs += 4999)
            {
                long next = RegionThemeLogic.NextBarAbsolute(abs, bars, loop, lead, out int index);
                long loopFrame = RegionThemeLogic.LoopFrame(next, loop);
                Assert.That(bars, Does.Contain((int)loopFrame), meter + ": lands on a cue bar");
                Assert.That(bars[index], Is.EqualTo((int)loopFrame), meter);
                Assert.That(next - abs, Is.GreaterThanOrEqualTo(lead), meter + ": at least the lead ahead");
                Assert.That(next - abs, Is.LessThanOrEqualTo(lead + bar + 1), meter + ": within one bar after the lead");
            }
        }

        [TestCaseSource(nameof(Meters))]
        public void NextBar_InTheLastBar_WrapsToTheTopOfTheNextPass(string meter, int[] bars, int loop)
        {
            long lead = RegionThemeLogic.AbsoluteFrame(0.25, Rate);
            long inLastBar = 3L * loop + bars[bars.Length - 1] + (loop - bars[bars.Length - 1]) / 2;
            if (loop - RegionThemeLogic.LoopFrame(inLastBar, loop) < lead) inLastBar -= lead;   // keep the top ahead of the lead
            long next = RegionThemeLogic.NextBarAbsolute(inLastBar, bars, loop, lead, out int index);
            Assert.That(next, Is.EqualTo(4L * loop), meter);
            Assert.That(index, Is.EqualTo(0), meter);
        }

        [Test]
        public void TheScoresBars_ShareTheVillagePulse()
        {
            // 76 to the minute in 4/4 is 151,579 frames a bar; a 6/8 bar at dotted-quarter 76 is half that, so every
            // 4/4 bar line is also a 6/8 bar line and a hand-over between them lands on both.
            for (int i = 0; i < FourFour16.Length; i++) Assert.That(SixEight32[2 * i], Is.EqualTo(FourFour16[i]));
        }

        // ---- the sea --------------------------------------------------------------------------------------

        [Test]
        public void SeaBand_HasHysteresis()
        {
            const float breezeFrom = 0.30f, calmBelow = 0.22f, roughFrom = 0.62f, breezeBelow = 0.52f;
            int Band(float s, int cur) => ScoreThemeLogic.SeaBand(s, cur, breezeFrom, calmBelow, roughFrom, breezeBelow);
            Assert.That(Band(0.1f, -1), Is.EqualTo(ScoreThemeLogic.Calm), "first reading");
            Assert.That(Band(0.7f, -1), Is.EqualTo(ScoreThemeLogic.Rough), "first reading, straight to rough");
            Assert.That(Band(0.29f, ScoreThemeLogic.Calm), Is.EqualTo(ScoreThemeLogic.Calm));
            Assert.That(Band(0.30f, ScoreThemeLogic.Calm), Is.EqualTo(ScoreThemeLogic.Breeze));
            Assert.That(Band(0.25f, ScoreThemeLogic.Breeze), Is.EqualTo(ScoreThemeLogic.Breeze), "between the thresholds it stays");
            Assert.That(Band(0.21f, ScoreThemeLogic.Breeze), Is.EqualTo(ScoreThemeLogic.Calm));
            Assert.That(Band(0.62f, ScoreThemeLogic.Breeze), Is.EqualTo(ScoreThemeLogic.Rough));
            Assert.That(Band(0.55f, ScoreThemeLogic.Rough), Is.EqualTo(ScoreThemeLogic.Rough), "between the thresholds it stays");
            Assert.That(Band(0.51f, ScoreThemeLogic.Rough), Is.EqualTo(ScoreThemeLogic.Breeze));
            Assert.That(Band(0.1f, ScoreThemeLogic.Rough), Is.EqualTo(ScoreThemeLogic.Calm), "a sudden calm");
            Assert.That(Band(0.7f, ScoreThemeLogic.Calm), Is.EqualTo(ScoreThemeLogic.Rough), "a sudden blow");

            // A sea wobbling on a threshold does not flicker the mix.
            int band = ScoreThemeLogic.Calm, changes = 0;
            for (int i = 0; i < 1000; i++)
            {
                float s = 0.30f + 0.03f * Mathf.Sin(i * 0.7f);   // 0.27..0.33, inside the breeze band's hysteresis
                int next = Band(s, band);
                if (next != band) changes++;
                band = next;
            }
            Assert.That(changes, Is.EqualTo(1), "one change into breeze, then it holds");
        }

        [Test]
        public void SeaGains_AlwaysSumToOne_AndReachTheTarget()
        {
            var g = new float[3];
            ScoreThemeLogic.SetGains(g, ScoreThemeLogic.Calm);
            Assert.That(g.Sum(), Is.EqualTo(1f).Within(1e-5f));
            int[] targets = { 1, 1, 2, 2, 2, 0, 1, 2, 0, 0, 1 };
            foreach (int target in targets)
                for (int step = 0; step < 40; step++)
                {
                    ScoreThemeLogic.StepGains(g, target, 1f / 60f, 3f);
                    Assert.That(g.Sum(), Is.EqualTo(1f).Within(1e-5f), "complementary gains");
                    Assert.That(g.All(x => x >= 0f && x <= 1f), Is.True);
                }
            for (int step = 0; step < 3 * 60 + 1; step++) ScoreThemeLogic.StepGains(g, ScoreThemeLogic.Rough, 1f / 60f, 3f);
            Assert.That(g[ScoreThemeLogic.Rough], Is.EqualTo(1f).Within(1e-5f), "the blend completes within its time");
            Assert.That(g[ScoreThemeLogic.Calm] + g[ScoreThemeLogic.Breeze], Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void AtSea_UnderWayOrInOpenWater()
        {
            var open = new[] { "region.east_water" };
            Assert.That(ScoreThemeLogic.AtSea(true, 40f, 40f, "region.st_peters", open), Is.True, "under way");
            Assert.That(ScoreThemeLogic.AtSea(true, 10f, 40f, "region.st_peters", open), Is.False, "at the wharf");
            Assert.That(ScoreThemeLogic.AtSea(false, 0f, 40f, "region.east_water", open), Is.True, "open water");
            Assert.That(ScoreThemeLogic.AtSea(false, 0f, 40f, "region.st_peters", open), Is.False, "ashore");
        }

        // ---- who leads and how one hands over ----------------------------------------------------------------

        [Test]
        public void OneTuneAtATime_TitleThenPlaceThenSeaThenVillage()
        {
            Assert.That(ScoreThemeLogic.PickLead(true, true, true, true, true), Is.EqualTo(MusicLead.Title));
            Assert.That(ScoreThemeLogic.PickLead(true, false, true, true, true), Is.EqualTo(MusicLead.None), "the title screen hears nothing else");
            Assert.That(ScoreThemeLogic.PickLead(false, true, true, true, true), Is.EqualTo(MusicLead.Place));
            Assert.That(ScoreThemeLogic.PickLead(false, true, false, true, true), Is.EqualTo(MusicLead.Sea));
            Assert.That(ScoreThemeLogic.PickLead(false, true, false, false, true), Is.EqualTo(MusicLead.Village));
            Assert.That(ScoreThemeLogic.PickLead(false, true, false, false, false), Is.EqualTo(MusicLead.None));

            Assert.That(ScoreThemeLogic.OnBar(MusicLead.Village, MusicLead.Place), Is.True);
            Assert.That(ScoreThemeLogic.AtFull(MusicLead.Village, MusicLead.Place), Is.True, "a doorway: full at the bar, short release");
            Assert.That(ScoreThemeLogic.AtFull(MusicLead.Place, MusicLead.Village), Is.True);
            Assert.That(ScoreThemeLogic.OnBar(MusicLead.Village, MusicLead.Sea), Is.True);
            Assert.That(ScoreThemeLogic.AtFull(MusicLead.Village, MusicLead.Sea), Is.False, "village and sea keep their own fades");
            Assert.That(ScoreThemeLogic.OnBar(MusicLead.Title, MusicLead.Village), Is.False, "the title fades out cleanly");
            Assert.That(ScoreThemeLogic.OnBar(MusicLead.None, MusicLead.Village), Is.False);
        }

        // ---- stingers -------------------------------------------------------------------------------------

        [Test]
        public void Stingers_CoolDown_BigCatch_HomeOncePerTrip_WeatherTurns()
        {
            Assert.That(ScoreThemeLogic.StingerDue(10.0, double.NegativeInfinity, 3f), Is.True, "the first");
            Assert.That(ScoreThemeLogic.StingerDue(12.0, 10.0, 3f), Is.False, "within the gap");
            Assert.That(ScoreThemeLogic.StingerDue(13.0, 10.0, 3f), Is.True);

            Assert.That(ScoreThemeLogic.BigCatch(9.0f, 1f, 10f, 0.85f), Is.True, "near the top of the range");
            Assert.That(ScoreThemeLogic.BigCatch(5.0f, 1f, 10f, 0.85f), Is.False, "an ordinary fish");
            Assert.That(ScoreThemeLogic.BigCatch(5.0f, 1f, 1f, 0.85f), Is.False, "no range");

            const string home = "region.st_peters";
            Assert.That(ScoreThemeLogic.HomeDue(home, home, 45 * 60, 30f, true), Is.True, "a real trip, home");
            Assert.That(ScoreThemeLogic.HomeDue(home, home, 10 * 60, 30f, true), Is.False, "too short");
            Assert.That(ScoreThemeLogic.HomeDue(home, home, 45 * 60, 30f, false), Is.False, "never left the wharf");
            Assert.That(ScoreThemeLogic.HomeDue("region.nine_mile_creek", home, 45 * 60, 30f, true), Is.False, "ashore elsewhere");

            Assert.That(ScoreThemeLogic.WeatherTurned(-1, 2), Is.False, "the first reading is not a turn");
            Assert.That(ScoreThemeLogic.WeatherTurned(0, 1), Is.True);
            Assert.That(ScoreThemeLogic.WeatherTurned(1, 2), Is.True);
            Assert.That(ScoreThemeLogic.WeatherTurned(2, 1), Is.False, "easing is not a turn");
        }

        // ---- the tavern band's hours ----------------------------------------------------------------------

        [Test]
        public void VenueHours_PlayOnlyInsideTheWindow_AndWithoutAClockAsBefore()
        {
            Assert.That(VenueMusicLogic.InHours(21.5f, 21.5f, 23f), Is.True);
            Assert.That(VenueMusicLogic.InHours(22.9f, 21.5f, 23f), Is.True);
            Assert.That(VenueMusicLogic.InHours(23f, 21.5f, 23f), Is.False);
            Assert.That(VenueMusicLogic.InHours(21.4f, 21.5f, 23f), Is.False);
            Assert.That(VenueMusicLogic.InHours(0.5f, 23f, 1f), Is.True, "over midnight");
            var def = ScriptableObject.CreateInstance<VenueMusicDef>();
            try
            {
                def.PlaysOnlyInHours = false;
                Assert.That(VenueMusicLogic.PlaysAt(def, 20f), Is.True);
                def.PlaysOnlyInHours = true;
                Assert.That(VenueMusicLogic.PlaysAt(def, 20f), Is.False);
                Assert.That(VenueMusicLogic.PlaysAt(def, 22f), Is.True);
                Assert.That(VenueMusicLogic.PlaysAt(def, float.NaN), Is.True, "no clock: as before");
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void TheTavernLoop_PlaysInTheBandsHours_FromTheRoutines()
        {
            var def = Resources.LoadAll<VenueMusicDef>(AudioDirector.VenueMusicFolder).FirstOrDefault(d => d.Id == "music.tavern_waltz");
            Assert.That(def, Is.Not.Null);
            Assert.That(def.PlaysOnlyInHours, Is.True, "the band recording plays while the band is on the stage");

            // Every routine block that sends a villager to the tavern stage starts at the band's hour, and the
            // block after it (going home) at the hour the band stops.
            string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Assets/_Project/Data/Routines");
            int blocks = 0;
            foreach (string file in Directory.GetFiles(root, "*.asset", SearchOption.AllDirectories))
            {
                string[] lines = File.ReadAllLines(file);
                float last = float.NaN;
                bool onStage = false;
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.StartsWith("- StartHour:"))
                    {
                        float h = float.Parse(line.Substring("- StartHour:".Length).Trim(), CultureInfo.InvariantCulture);
                        if (onStage)
                        {
                            Assert.That(h, Is.EqualTo(def.PlaysUntilHour), Path.GetFileName(file) + ": the band stops");
                            onStage = false;
                        }
                        last = h;
                    }
                    else if (line == "StationId: station.st_peters.tavern_stage")
                    {
                        Assert.That(last, Is.EqualTo(def.PlaysFromHour), Path.GetFileName(file) + ": the band strikes up");
                        onStage = true;
                        blocks++;
                    }
                }
            }
            Assert.That(blocks, Is.GreaterThanOrEqualTo(4), "the four players' stage blocks");
        }

        // ---- the players, through fake voices -------------------------------------------------------------

        private sealed class FakeVoice : IThemeVoice
        {
            public AudioClip Clip { get; set; }
            public int TimeSamples { get; set; }
            public float Volume { get; set; }
            public bool Scheduled;
            public double StartDsp = double.NaN, EndDsp = double.NaN;
            public int Starts;
            public void PlayScheduled(double dsp) { Scheduled = true; StartDsp = dsp; Starts++; }
            public void SetScheduledEndTime(double dsp) { EndDsp = dsp; }
            public void Stop() { Scheduled = false; }
            /// <summary>How many of the coming starts are missed.</summary>
            public int Misses;
            public VoiceStart StartedOnTime(double dspNow)
            {
                if (dspNow < StartDsp) return VoiceStart.Waiting;
                if (Misses <= 0) return VoiceStart.OnTime;
                Misses--;
                return VoiceStart.Late;
            }
        }

        private static ScoreThemeDef PlaceDef(PlaceMixRule rule, bool withAlternate = true)
        {
            var def = ScriptableObject.CreateInstance<ScoreThemeDef>();
            def.Id = "music.test_place";
            def.Role = ScoreRole.Place;
            def.SampleRate = Rate;
            def.LoopFrames = SixteenBarLoop;
            def.BarStartFrames = (int[])FourFour16.Clone();
            def.MixRule = rule;
            def.FadeInSeconds = 1f;
            def.FadeOutSeconds = 2f;
            def.CrossfadeSeconds = 0.04f;
            def.ScheduleLeadSeconds = 0.25f;
            def.HandOverReleaseSeconds = 0.15f;
            def.Mixes = withAlternate
                ? new[] { AudioClip.Create("main", 16, 2, Rate, false), AudioClip.Create("alt", 16, 2, Rate, false) }
                : new[] { AudioClip.Create("main", 16, 2, Rate, false) };
            return def;
        }

        private static ScoreThemeDef SeaDef()
        {
            var def = ScriptableObject.CreateInstance<ScoreThemeDef>();
            def.Id = "music.test_sea";
            def.Role = ScoreRole.Sea;
            def.SampleRate = Rate;
            def.LoopFrames = SixteenBarLoop;
            def.BarStartFrames = (int[])SixEight32.Clone();
            def.FadeInSeconds = 4f;
            def.FadeOutSeconds = 5f;
            def.ScheduleLeadSeconds = 0.25f;
            def.BlendSeconds = 3f;
            def.Mixes = new[]
            {
                AudioClip.Create("calm", 16, 2, Rate, false), AudioClip.Create("breeze", 16, 2, Rate, false),
                AudioClip.Create("rough", 16, 2, Rate, false),
            };
            return def;
        }

        private static void Destroy(ScoreThemeDef def)
        {
            foreach (var c in def.Mixes) Object.DestroyImmediate(c);
            Object.DestroyImmediate(def);
        }

        private static ThemeFrame Frame(ScoreThemeDef def, double dsp, bool wanted, int state, ThemeHandOver handOver = default)
            => new ThemeFrame { Wanted = wanted, State = state, DspNow = dsp, DeltaSeconds = 1f / 60f, MusicBus = 1f,
                                Volume = 1f, HandOver = handOver };

        [Test]
        public void APlaceTune_TakingOver_StartsOnItsBarLineAtFull_AndTheOutgoingReleasesFromThere()
        {
            var placeDef = PlaceDef(PlaceMixRule.MainOnly);
            var villageDef = PlaceDef(PlaceMixRule.MainOnly);   // the tune giving way: any theme on the same pulse
            var a = new FakeVoice(); var b = new FakeVoice(); var c = new FakeVoice(); var d = new FakeVoice();
            try
            {
                var village = new RegionThemePlayer(villageDef, c, d);
                var place = new RegionThemePlayer(placeDef, a, b);
                double t = 400.0;
                for (; t < 410.0; t += 1.0 / 60.0) village.Tick(Frame(villageDef, t, true, 0));
                Assert.That(village.Fade, Is.EqualTo(1f));

                // Through the door: the place tune is scheduled on its next bar line, at full level.
                place.Tick(Frame(placeDef, t, true, 0, new ThemeHandOver { EnterAtBar = true, EnterAtFull = true }));
                Assert.That(a.Starts, Is.EqualTo(1));
                Assert.That(FourFour16, Does.Contain(a.TimeSamples), "it starts on a bar line from its cue list");
                Assert.That(RegionThemeLogic.LoopFrame(RegionThemeLogic.AbsoluteFrame(a.StartDsp, Rate), SixteenBarLoop),
                            Is.EqualTo(a.TimeSamples), "at the shared clock's position");
                Assert.That(place.Fade, Is.EqualTo(1f), "at full from its first sample");
                double bar = place.EntryDsp;

                // The village holds to that bar line, then releases over 0.15 s.
                var giveWay = new ThemeHandOver { HoldUntilDsp = bar, ReleaseSeconds = placeDef.HandOverReleaseSeconds };
                for (t += 1.0 / 60.0; t < bar; t += 1.0 / 60.0)
                {
                    village.Tick(Frame(villageDef, t, false, 0, giveWay));
                    place.Tick(Frame(placeDef, t, true, 0));
                    Assert.That(village.Fade, Is.EqualTo(1f), "no gap before the bar line");
                }
                for (int i = 0; i < 12; i++, t += 1.0 / 60.0) village.Tick(Frame(villageDef, t, false, 0, giveWay));
                Assert.That(village.Playing, Is.False, "released within 0.2 s of the bar line");
                Assert.That(c.Starts, Is.EqualTo(1), "never restarted");
            }
            finally { Destroy(placeDef); Destroy(villageDef); }
        }

        [Test]
        public void APlaceTune_ChangingMix_SwitchesAtTheNextBar_WithoutRestarting()
        {
            var def = PlaceDef(PlaceMixRule.AlternateAtNight);
            var a = new FakeVoice(); var b = new FakeVoice();
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                double t = 100.0;
                for (; t < 110.0; t += 1.0 / 60.0) p.Tick(Frame(def, t, true, 0));
                p.Tick(Frame(def, t, true, 1));   // the hour turns late
                Assert.That(p.Switching, Is.True);
                Assert.That(b.Clip, Is.SameAs(def.Mixes[1]));
                Assert.That(FourFour16, Does.Contain(b.TimeSamples));
                double end = b.StartDsp + def.CrossfadeSeconds + 0.1;
                for (t += 1.0 / 60.0; t < end; t += 1.0 / 60.0) p.Tick(Frame(def, t, true, 1));
                Assert.That(p.StateIndex, Is.EqualTo(1));
                Assert.That(a.Starts, Is.EqualTo(1), "the old mix was never restarted");
                Assert.That(b.Starts, Is.EqualTo(1), "no double start");
                Assert.That(a.Scheduled, Is.False);
            }
            finally { Destroy(def); }
        }

        [Test]
        public void TheSea_CrossesMixesOnOneClock_GainsSummingToOne()
        {
            var def = SeaDef();
            var v = new[] { new FakeVoice(), new FakeVoice(), new FakeVoice() };
            try
            {
                var p = new SeaThemePlayer(def, v.Cast<IThemeVoice>().ToArray());
                double t = 50.0;
                SeaThemeFrame F(float sea) => new SeaThemeFrame { Wanted = true, SeaState01 = sea, DspNow = t, DeltaSeconds = 1f / 60f, MusicBus = 1f };
                for (; t < 60.0; t += 1.0 / 60.0) p.Tick(F(0.1f));
                Assert.That(p.Band, Is.EqualTo(ScoreThemeLogic.Calm));
                Assert.That(v[0].Starts, Is.EqualTo(1));
                Assert.That(v[1].Starts + v[2].Starts, Is.EqualTo(0), "one stream in a steady sea");

                // The wind gets up.
                for (double end = t + 5.0; t < end; t += 1.0 / 60.0)
                {
                    p.Tick(F(0.4f));
                    Assert.That(p.Gain(0) + p.Gain(1) + p.Gain(2), Is.EqualTo(1f).Within(1e-4f), "complementary gains");
                }
                Assert.That(p.Band, Is.EqualTo(ScoreThemeLogic.Breeze));
                Assert.That(v[1].Starts, Is.EqualTo(1), "breeze joined once");
                long abs = RegionThemeLogic.AbsoluteFrame(v[1].StartDsp, Rate);
                Assert.That(v[1].TimeSamples, Is.EqualTo(RegionThemeLogic.LoopFrame(abs, SixteenBarLoop)),
                            "at the same position of the one playhead");
                Assert.That(p.Gain(1), Is.EqualTo(1f).Within(1e-4f), "the blend finished within its time");
                Assert.That(p.VoiceOn(0), Is.False, "calm's stream stopped once silent");
                Assert.That(v[0].Starts, Is.EqualTo(1), "and was never restarted");
            }
            finally { Destroy(def); }
        }

        private static ThemeFrame PlaceFrame(double t, bool wanted, int state, ThemeHandOver handOver = default, float dt = 1f / 60f)
            => new ThemeFrame { Wanted = wanted, State = state, DspNow = t, DeltaSeconds = dt, MusicBus = 1f, Volume = 1f, HandOver = handOver };

        [Test]
        public void AMissedStart_IsScheduledAgain_AtThePlayheadsPlace_PastTheLongFrame()
        {
            var def = PlaceDef(PlaceMixRule.AlternateAtNight);
            var a = new FakeVoice { Misses = 1 }; var b = new FakeVoice();
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                p.Tick(PlaceFrame(100.0, true, 0));
                double missed = p.EntryDsp;
                p.Tick(PlaceFrame(100.6, true, 0, dt: 0.6f));   // the frame outran the lead
                Assert.That(a.Starts, Is.EqualTo(2));
                Assert.That(p.EntryDsp, Is.GreaterThan(missed).And.GreaterThan(100.6 + 0.6), "past another frame as long");
                Assert.That(a.TimeSamples, Is.EqualTo(RegionThemeLogic.LoopFrame(RegionThemeLogic.AbsoluteFrame(a.StartDsp, Rate), def.LoopFrames)));
                Assert.That(p.Fade, Is.EqualTo(0f), "the fade in begins again with it");
                for (double t = 100.7; t < 104.0; t += 1.0 / 60.0) p.Tick(PlaceFrame(t, true, 0));
                Assert.That(a.Starts, Is.EqualTo(2), "once is enough");
                Assert.That(p.Fade, Is.EqualTo(1f));
            }
            finally { Destroy(def); }
        }

        [Test]
        public void AMissedChangeOfMix_WaitsForALaterBar_AndTheOldMixPlaysOn()
        {
            var def = PlaceDef(PlaceMixRule.AlternateAtNight);
            var a = new FakeVoice(); var b = new FakeVoice { Misses = 1 };
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                double t = 100.0;
                for (; t < 105.0; t += 1.0 / 60.0) p.Tick(PlaceFrame(t, true, 0));
                p.Tick(PlaceFrame(t, true, 1));
                double missed = p.SwitchDsp;
                t = missed + 0.1;
                p.Tick(PlaceFrame(t, true, 1, dt: 0.6f));
                Assert.That(p.SwitchDsp, Is.GreaterThan(t));
                Assert.That(def.BarStartFrames, Does.Contain(b.TimeSamples), "on a bar line again");
                Assert.That(b.Volume, Is.EqualTo(0f), "the late one is never heard");
                for (; t < p.SwitchDsp - 0.02; t += 1.0 / 60.0)
                {
                    p.Tick(PlaceFrame(t, true, 1));
                    Assert.That(a.Scheduled && a.Volume > 0.99f, Is.True, "no gap");
                }
                for (double end = t + 0.5; t < end; t += 1.0 / 60.0) p.Tick(PlaceFrame(t, true, 1));
                Assert.That(p.StateIndex, Is.EqualTo(1));
                Assert.That(a.Starts, Is.EqualTo(1));
                Assert.That(b.Starts, Is.EqualTo(2));
            }
            finally { Destroy(def); }
        }

        [Test]
        public void AMissedCut_BringsTheNewMixInAgain_AsTheOldOneHasEnded()
        {
            var def = PlaceDef(PlaceMixRule.AlternateAtNight);
            def.CrossfadeSeconds = 0f;
            var a = new FakeVoice(); var b = new FakeVoice { Misses = 1 };
            try
            {
                var p = new RegionThemePlayer(def, a, b);
                double t = 100.0;
                for (; t < 105.0; t += 1.0 / 60.0) p.Tick(PlaceFrame(t, true, 0));
                p.Tick(PlaceFrame(t, true, 1));
                t = p.SwitchDsp + 0.1;
                p.Tick(PlaceFrame(t, true, 1));
                Assert.That(p.StateIndex, Is.EqualTo(1));
                Assert.That(p.ActiveVoice, Is.EqualTo(1));
                Assert.That(a.Scheduled, Is.False);
                Assert.That(b.StartDsp, Is.EqualTo(p.EntryDsp).And.GreaterThan(t));
                Assert.That(b.Volume, Is.GreaterThan(0.99f));
            }
            finally { Destroy(def); }
        }

        [Test]
        public void AStartTheDeviceHadInTime_IsNotCalledMissed_ForAPositionReadALittleBehind()
        {
            const double buffer = 1024.0 / 48000.0;
            // A hand-over on a slow machine: a buffer and a half past the bar line, the position still on its first sample.
            Assert.That(RegionThemeLogic.JudgeStart(0.0325, true, false, 0.0325, true, buffer), Is.EqualTo(VoiceStart.Waiting));
            Assert.That(RegionThemeLogic.JudgeStart(0.0325, true, false, 0.0325, false, buffer), Is.EqualTo(VoiceStart.Late),
                "after a frame that outran the lead the same reading is a miss");
            Assert.That(RegionThemeLogic.JudgeStart(0.1, true, true, 2 * buffer, true, buffer), Is.EqualTo(VoiceStart.OnTime));
            Assert.That(RegionThemeLogic.JudgeStart(0.6, true, true, 0.35, false, buffer), Is.EqualTo(VoiceStart.Late));
            Assert.That(RegionThemeLogic.JudgeStart(0.6, true, true, 0.35, true, buffer), Is.EqualTo(VoiceStart.Late), "a clip slow to load");
            Assert.That(RegionThemeLogic.JudgeStart(0.1, false, false, 0.0, true, buffer), Is.EqualTo(VoiceStart.Late), "or not loaded yet");
            Assert.That(RegionThemeLogic.JudgeStart(-0.1, true, false, -0.1, false, buffer), Is.EqualTo(VoiceStart.Waiting));
        }

        [Test]
        public void TheSea_MissingItsStartAgainAndAgain_IsScheduledEachTime([Values(2, 3)] int misses)
        {
            var def = SeaDef();
            var v = new[] { new FakeVoice { Misses = misses }, new FakeVoice(), new FakeVoice() };
            try
            {
                var p = new SeaThemePlayer(def, v.Cast<IThemeVoice>().ToArray());
                double t = 10.0;
                for (int i = 0; i <= misses; i++)
                {
                    p.Tick(new SeaThemeFrame { Wanted = true, SeaState01 = 0.05f, DspNow = t, DeltaSeconds = 0.6f, MusicBus = 1f });
                    Assert.That(v[0].Starts, Is.EqualTo(i + 1));
                    Assert.That(v[0].StartDsp, Is.EqualTo(p.EntryDsp).And.GreaterThan(t));
                    t = p.EntryDsp + 0.1;
                }
                p.Tick(new SeaThemeFrame { Wanted = true, SeaState01 = 0.05f, DspNow = t, DeltaSeconds = 0.6f, MusicBus = 1f });
                Assert.That(v[0].Starts, Is.EqualTo(misses + 1));
                Assert.That(v[0].Volume, Is.GreaterThan(0f));
            }
            finally { Destroy(def); }
        }

        [Test]
        public void AMissedHandOver_WaitsForALaterBar_AndTheTuneGivingWayHoldsToIt([Values(1, 2, 3)] int misses)
        {
            var def = PlaceDef(PlaceMixRule.AlternateAtNight);
            var old = new FakeVoice(); var fresh = new FakeVoice { Misses = misses };
            try
            {
                var outgoing = new RegionThemePlayer(def, old, new FakeVoice());
                var incoming = new RegionThemePlayer(def, fresh, new FakeVoice());
                double t = 100.0, hold = 0;
                for (; t < 105.0; t += 1.0 / 60.0) outgoing.Tick(PlaceFrame(t, true, 0));

                void Both(float dt, ThemeHandOver enter)
                {
                    bool was = incoming.Playing;
                    incoming.Tick(PlaceFrame(t, true, 0, enter, dt));
                    hold = ScoreThemeLogic.HandOverHold(hold, !was, was, incoming.Playing, incoming.EntryDsp);
                    outgoing.Tick(PlaceFrame(t, false, 0, new ThemeHandOver { HoldUntilDsp = hold, ReleaseSeconds = 0.15f }, dt));
                }
                Both(1f / 60f, new ThemeHandOver { EnterAtBar = true, EnterAtFull = true });
                for (int i = 0; i < misses; i++)
                {
                    t = hold + 0.1;
                    Both(0.6f, default);
                    Assert.That(hold, Is.GreaterThan(t), "the hold moves with the bar line");
                    Assert.That(def.BarStartFrames, Does.Contain(fresh.TimeSamples));
                    Assert.That(old.Scheduled && old.Volume > 0.99f, Is.True, "no gap");
                }
                for (; t < hold - 0.02; t += 1.0 / 60.0)
                {
                    Both(1f / 60f, default);
                    Assert.That(old.Scheduled && old.Volume > 0.99f, Is.True, "no gap");
                }
                Assert.That(fresh.Volume, Is.GreaterThan(0.99f), "heard at full from its first sample");
                for (double end = t + 0.5; t < end; t += 1.0 / 60.0) Both(1f / 60f, default);
                Assert.That(outgoing.Playing, Is.False);
                Assert.That(fresh.Starts, Is.EqualTo(misses + 1));
            }
            finally { Destroy(def); }
        }

        [Test]
        public void TheSea_MissingAStart_SchedulesItAgain_AndCrossesOnlyOnceItSounds()
        {
            var def = SeaDef();
            var v = new[] { new FakeVoice { Misses = 1 }, new FakeVoice(), new FakeVoice { Misses = 1 } };
            try
            {
                var p = new SeaThemePlayer(def, v.Cast<IThemeVoice>().ToArray());
                void Tick(double at, float sea, float dt = 1f / 60f)
                    => p.Tick(new SeaThemeFrame { Wanted = true, SeaState01 = sea, DspNow = at, DeltaSeconds = dt, MusicBus = 1f });
                Tick(10.0, 0.05f);
                Tick(10.6, 0.05f, 0.6f);
                Assert.That(v[0].Starts, Is.EqualTo(2));
                Assert.That(p.EntryDsp, Is.EqualTo(v[0].StartDsp).And.GreaterThan(10.6));
                Assert.That(p.Fade, Is.EqualTo(0f));
                double t = 10.7;
                for (; t < 30.0; t += 1.0 / 60.0) Tick(t, 0.05f);

                Tick(t, 0.95f);
                t += 0.6;
                Tick(t, 0.95f, 0.6f);
                Assert.That(v[2].Starts, Is.EqualTo(2));
                Assert.That(v[2].StartDsp, Is.GreaterThan(t));
                Assert.That(p.Gain(0), Is.EqualTo(1f), "the calm mix plays on alone until then");
                Assert.That(v[0].Starts, Is.EqualTo(2));
                for (double end = t + def.BlendSeconds + 2.0; t < end; t += 1.0 / 60.0)
                {
                    Tick(t, 0.95f);
                    Assert.That(p.Gain(0) + p.Gain(1) + p.Gain(2), Is.EqualTo(1f).Within(1e-4f));
                }
                Assert.That(p.Gain(2), Is.EqualTo(1f).Within(1e-4f));
            }
            finally { Destroy(def); }
        }

        [Test]
        public void TheSea_IsDeterministic()
        {
            string RunOnce()
            {
                var def = SeaDef();
                var v = new[] { new FakeVoice(), new FakeVoice(), new FakeVoice() };
                try
                {
                    var p = new SeaThemePlayer(def, v.Cast<IThemeVoice>().ToArray());
                    var log = new System.Text.StringBuilder();
                    double t = 10.0;
                    for (int i = 0; i < 2000; i++, t += 1.0 / 60.0)
                    {
                        p.Tick(new SeaThemeFrame { Wanted = true, SeaState01 = 0.5f + 0.45f * Mathf.Sin(i * 0.01f),
                                                   DspNow = t, DeltaSeconds = 1f / 60f, MusicBus = 1f });
                        log.Append(p.Band).Append(p.Gain(0).ToString("R")).Append(p.Gain(2).ToString("R"));
                    }
                    return log.ToString();
                }
                finally { Destroy(def); }
            }
            Assert.That(RunOnce(), Is.EqualTo(RunOnce()));
        }

        // ---- content --------------------------------------------------------------------------------------

        private static ScoreThemeDef[] Defs()
        {
            var defs = Resources.LoadAll<ScoreThemeDef>(AudioDirector.ScoreMusicFolder);
            Assert.That(defs, Is.Not.Empty, "no ScoreThemeDef under Resources/" + AudioDirector.ScoreMusicFolder);
            return defs;
        }

        private static ScoreThemeDef Def(string id)
        {
            var def = Defs().FirstOrDefault(d => d.Id == id);
            Assert.That(def, Is.Not.Null, "no ScoreThemeDef with id " + id);
            return def;
        }

        [System.Serializable]
        private sealed class CueSheet
        {
            public int sample_rate;
            public int bars;
            public int loop_end_exclusive;
            public int[] bar_start_frames;
        }

        private static CueSheet Cue(string assetPath)
        {
            string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
            return JsonUtility.FromJson<CueSheet>(File.ReadAllText(full));
        }

        [Test]
        public void ScoreDefs_HaveStableIds_AndTheDeliveredTimelines()
        {
            var defs = Defs();
            Assert.That(defs.Select(d => d.Id).Distinct().Count(), Is.EqualTo(defs.Length), "ids are unique");
            foreach (var d in defs)
            {
                Assert.That(d.Id, Does.Match(@"^music\.[a-z0-9]+(_[a-z0-9]+)*$"), d.name);
                Assert.That(d.Volume, Is.GreaterThan(0f), d.Id);
                Assert.That(d.BarStartFrames[0], Is.EqualTo(0), d.Id);
                Assert.That(d.BarStartFrames, Is.Ordered.Ascending, d.Id);
                Assert.That(d.BarStartFrames.Last(), Is.LessThan(d.LoopFrames), d.Id);
                Assert.That(d.SampleRate, Is.EqualTo(Rate), d.Id);
            }

            var expected = new (string id, ScoreRole role, int loop, int bars, string cue)[]
            {
                ("music.title", ScoreRole.Title, TwentyFourBarLoop, 24, "Title/title.cue-points.json"),
                ("music.home", ScoreRole.Place, SixteenBarLoop, 16, "Home/home.cue-points.json"),
                ("music.light_station", ScoreRole.Place, TwentyFourBarLoop, 24, "LightStation/light_station.cue-points.json"),
                ("music.general_store", ScoreRole.Place, SixteenBarLoop, 16, "Store/store.cue-points.json"),
                ("music.sea", ScoreRole.Sea, SixteenBarLoop, 32, "Sea/sea.cue-points.json"),
            };
            foreach (var e in expected)
            {
                var d = Def(e.id);
                Assert.That(d.Role, Is.EqualTo(e.role), e.id);
                Assert.That(d.LoopFrames, Is.EqualTo(e.loop), e.id + ": the delivered loop length");
                Assert.That(d.BarStartFrames.Length, Is.EqualTo(e.bars), e.id);
                var cue = Cue("Assets/_Project/Audio/Music/Score/" + e.cue);
                Assert.That(d.BarStartFrames, Is.EqualTo(cue.bar_start_frames.Take(e.bars).ToArray()), e.id + ": the cue sheet's bar lines");
            }
            Assert.That(Def("music.sea").BeatsPerBar, Is.EqualTo(6), "6/8");
            Assert.That(Def("music.sea").BarStartFrames, Is.EqualTo(SixEight32));
        }

        [Test]
        public void ScoreMixes_AreTheirDefsLength_AndImportedToStream()
        {
            foreach (var d in Defs())
            {
                Assert.That(d.Mixes, Is.Not.Empty, d.Id);
                Assert.That(d.Mixes, Has.None.Null, d.Id);
                foreach (var c in d.Mixes)
                {
                    Assert.That(c.samples, Is.EqualTo(d.LoopFrames), $"{d.Id}/{c.name}: the import neither padded nor trimmed the loop");
                    Assert.That(c.frequency, Is.EqualTo(d.SampleRate), $"{d.Id}/{c.name}");
                    Assert.That(c.channels, Is.EqualTo(2), $"{d.Id}/{c.name}");
                    AssertImport(c, AudioClipLoadType.Streaming);
                }
            }
            Assert.That(Def("music.sea").Mixes.Length, Is.EqualTo(3), "calm, breeze, rough");
            Assert.That(Def("music.home").Mixes.Length, Is.EqualTo(2), "evening, night");
            Assert.That(Def("music.light_station").Mixes.Length, Is.EqualTo(2), "day, night");
        }

        private static void AssertImport(AudioClip c, AudioClipLoadType load)
        {
            string path = AssetDatabase.GetAssetPath(c);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            Assert.That(importer, Is.Not.Null, path);
            var s = importer.defaultSampleSettings;
            Assert.That(s.loadType, Is.EqualTo(load), path);
            Assert.That(s.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis), path);
            Assert.That(s.sampleRateSetting, Is.EqualTo(AudioSampleRateSetting.PreserveSampleRate), path);
            Assert.That(importer.forceToMono, Is.False, path);
            var normalize = new SerializedObject(importer).FindProperty("m_Normalize");
            Assert.That(normalize, Is.Not.Null, path);
            Assert.That(normalize.boolValue, Is.False, path + ": not normalised");
        }

        [Test]
        public void ThePlaces_ShareTheVillagesNight_AndTheSeaItsUnderWay()
        {
            var village = Resources.LoadAll<RegionThemeDef>(AudioDirector.RegionMusicFolder).First(d => d.Id == "music.st_peters_village");
            foreach (var d in Defs().Where(d => d.Role == ScoreRole.Place))
            {
                Assert.That(d.RegionId, Is.EqualTo("region.st_peters"), d.Id);
                Assert.That(d.Areas, Is.Not.Empty, d.Id);
                Assert.That(d.HandOverReleaseSeconds, Is.EqualTo(0.15f).Within(1e-6f), d.Id + ": the delivery's 150 ms release");
                if (d.MixRule == PlaceMixRule.AlternateAtNight)
                {
                    Assert.That(d.AlternateFromSunsetMinutes, Is.EqualTo(village.NightFromSunsetMinutes), d.Id + ": night starts with the village's");
                    Assert.That(d.AlternateUntilSunriseMinutes, Is.EqualTo(village.DawnFromSunriseMinutes), d.Id + ": and ends at its dawn");
                }
            }
            // No two places overlap: one tune at a time.
            var places = Defs().Where(d => d.Role == ScoreRole.Place).ToArray();
            for (int i = 0; i < places.Length; i++)
                for (int j = i + 1; j < places.Length; j++)
                    foreach (var r in places[i].Areas)
                        foreach (var s in places[j].Areas)
                            Assert.That(r.Overlaps(s), Is.False, places[i].Id + " and " + places[j].Id);
            var sea = Def("music.sea");
            Assert.That(sea.UnderWayMetres, Is.EqualTo(village.UnderWayMetres), "the sea takes over where the village fades");
            Assert.That(sea.CalmBelowSeaState, Is.LessThan(sea.BreezeFromSeaState), "hysteresis");
            Assert.That(sea.BreezeBelowSeaState, Is.LessThan(sea.RoughFromSeaState), "hysteresis");
            Assert.That(sea.BreezeFromSeaState, Is.LessThan(sea.RoughFromSeaState));
            Assert.That(sea.BlendSeconds, Is.InRange(2f, 4f), "the brief's 2 to 4 s");
        }

        [Test]
        public void TheStingers_AreTheSixDeliveredCues_ImportedToMemory()
        {
            var sets = Resources.LoadAll<StingerSetDef>(AudioDirector.ScoreMusicFolder);
            Assert.That(sets.Length, Is.EqualTo(1));
            var s = sets[0];
            Assert.That(s.Id, Is.EqualTo("music.stingers"));
            var expected = new Dictionary<StingerMoment, int>
            {
                { StingerMoment.NewDay, 224640 }, { StingerMoment.Sleep, 236160 }, { StingerMoment.Home, 144000 },
                { StingerMoment.BigCatch, 144000 }, { StingerMoment.WeatherTurns, 184320 }, { StingerMoment.Done, 88320 },
            };
            foreach (var kv in expected)
            {
                var clip = s.ClipFor(kv.Key);
                Assert.That(clip, Is.Not.Null, kv.Key.ToString());
                Assert.That(clip.samples, Is.EqualTo(kv.Value), kv.Key + ": the delivered length");
                AssertImport(clip, AudioClipLoadType.CompressedInMemory);
            }
            Assert.That(s.HomeMinDistanceMetres, Is.GreaterThan(0f));
            Assert.That(s.HomeMinTripGameMinutes, Is.GreaterThan(0f));
            Assert.That(s.WeatherCooldownSeconds, Is.GreaterThan(0f));
        }

        [Test]
        public void ScoreFiles_AreLfsTrackedAndHaveALicenceRow()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            string attributes = File.ReadAllText(Path.Combine(root, ".gitattributes"));
            string ledger = File.ReadAllText(Path.Combine(root, "Assets/_Project/Audio/LICENSES.md"));
            Assert.That(attributes, Does.Match(@"(?m)^\*\.wav\s+.*lfs"));
            foreach (string file in Directory.GetFiles(Path.Combine(root, "Assets/_Project/Audio/Music/Score"), "*.wav", SearchOption.AllDirectories))
            {
                string rel = file.Substring(Path.Combine(root, "Assets/_Project/Audio/").Length).Replace('\\', '/');
                Assert.That(ledger, Does.Contain("`" + rel + "`"), rel + " has no row in LICENSES.md");
            }
        }

        [Test]
        public void ScoreDefs_DoNotShareAFolderWithTheOtherMusic()
        {
            Assert.That(Resources.LoadAll<ScoreThemeDef>(AudioDirector.RegionMusicFolder), Is.Empty);
            Assert.That(Resources.LoadAll<ScoreThemeDef>(AudioDirector.VenueMusicFolder), Is.Empty);
            Assert.That(Resources.LoadAll<RegionThemeDef>(AudioDirector.ScoreMusicFolder), Is.Empty);
        }
    }
}
