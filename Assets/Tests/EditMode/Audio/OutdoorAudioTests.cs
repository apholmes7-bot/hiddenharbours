using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>The outdoor places and the songbirds: where each is heard, at most two place loops at once, the
    /// brook told from a pond, the songbirds' day, weather, place and seeded silences, and the shipped tuning.</summary>
    public class OutdoorAudioTests
    {
        /// <summary>A coast in strips along x: the sea west of <see cref="WaterEdge"/>, rocky ground in
        /// [RockFrom, RockTo), a deck in [DeckFrom, DeckTo) over the sea, a brook along x = BrookX.</summary>
        internal sealed class StripCoast : IShoreGround
        {
            public float WaterEdge = 0f;
            public float RockFrom = float.PositiveInfinity, RockTo = float.PositiveInfinity;
            public float DeckFrom = float.PositiveInfinity, DeckTo = float.PositiveInfinity;
            public float BrookX = float.PositiveInfinity;
            public bool Wet(Vector2 p) => p.x < WaterEdge;
            public bool Decked(Vector2 p) => p.x >= DeckFrom && p.x < DeckTo;
            public bool Rocky(Vector2 p) => p.x >= RockFrom && p.x < RockTo;
            public bool Running(Vector2 p) => Mathf.Abs(p.x - BrookX) < 1f;
        }

        private sealed class Yard : IHenYard
        {
            public Vector2 Position { get; set; }
            public int HensOut { get; set; }
            public int HenCount { get; set; } = 4;
        }

        private static OutdoorAudioTuning T => OutdoorAudioTuning.Default;

        private static ShoreReading Survey(IShoreGround g, Vector2 at)
            => OutdoorAudioLogic.Survey(g, at, T.RingMetres, T.Rays, T.CreekRingMetres, T.CreekRays);

        [TearDown]
        public void Clean() => HenYards.Clear();

        // ---- the survey ------------------------------------------------------------------------

        [Test]
        public void Survey_OnASandBeach_FindsTheSoftShoreAtItsDistance_AndNoRock()
        {
            var g = new StripCoast();
            ShoreReading r = Survey(g, new Vector2(10f, 0f));
            Assert.That(r.Sand, Is.InRange(7f, 11f), "the waterline 10 m west, read between the rings either side");
            Assert.That(float.IsPositiveInfinity(r.Rock), "no rocky shore here");
            Assert.That(r.Water, Is.InRange(10f, 16f), "the first ring over the sea");
            Assert.That(float.IsPositiveInfinity(r.Dock) && float.IsPositiveInfinity(r.Creek));

            ShoreReading inland = Survey(g, new Vector2(200f, 0f));
            Assert.That(float.IsPositiveInfinity(inland.Shore), "200 m inland: no shore in reach");
        }

        [Test]
        public void Survey_OnALedge_FindsTheRockyShore()
        {
            var g = new StripCoast { RockFrom = -5f, RockTo = 6f };
            ShoreReading r = Survey(g, new Vector2(8f, 0f));
            Assert.That(r.Rock, Is.InRange(5f, 9f));
            Assert.That(float.IsPositiveInfinity(r.Sand), "the same waterline is not also a sand shore");
        }

        [Test]
        public void Survey_OnAWharf_FindsTheDeckOverTheSea_AndTheBrookOnlyWhereItRuns()
        {
            var g = new StripCoast { DeckFrom = -20f, DeckTo = 0f };
            ShoreReading onDeck = Survey(g, new Vector2(-5f, 0f));
            Assert.AreEqual(0f, onDeck.Dock, "standing on the deck over the water");
            Assert.AreEqual(0f, onDeck.Water);
            ShoreReading ashore = Survey(g, new Vector2(3f, 0f));
            Assert.That(ashore.Dock, Is.InRange(3f, 5f), "the deck's first ring over the sea");

            var brook = new StripCoast { WaterEdge = -1000f, BrookX = 50f };
            Assert.That(Survey(brook, new Vector2(46f, 0f)).Creek, Is.InRange(3f, 5f));
            Assert.That(float.IsPositiveInfinity(Survey(brook, new Vector2(0f, 0f)).Creek), "50 m away: out of its rings");
        }

        [Test]
        public void Running_TellsABrookFromAPondAndFromTheSea()
        {
            const float none = StillWaterLevels.None;
            // A brook: 0.2 m deep, falling 0.1 m over the 4 m across the point.
            Assert.IsTrue(OutdoorAudioLogic.Running(2f, 1.8f, 0f, 1.95f, 2.05f, none, none, 2f, 0.02f, 0.004f));
            // A pond: the same depth, flat.
            Assert.IsFalse(OutdoorAudioLogic.Running(2f, 1.8f, 0f, 2f, 2f, 2f, 2f, 2f, 0.02f, 0.004f));
            // Dry: the still level is under the ground.
            Assert.IsFalse(OutdoorAudioLogic.Running(1.7f, 1.8f, 0f, 1.6f, 1.8f, none, none, 2f, 0.02f, 0.004f));
            // Under the tide: the sea, not fresh water.
            Assert.IsFalse(OutdoorAudioLogic.Running(2f, 1.8f, 2.5f, 1.95f, 2.05f, none, none, 2f, 0.02f, 0.004f));
            // A narrow brook with only one wet neighbour still reads its fall.
            Assert.IsTrue(OutdoorAudioLogic.Running(2f, 1.8f, 0f, 1.9f, none, none, none, 2f, 0.02f, 0.004f));
        }

        // ---- the levels ------------------------------------------------------------------------

        [Test]
        public void PlaceTarget_FadesWithDistance_AndFollowsTheSeaThePlayerSees()
        {
            OutdoorAudioTuning t = T;
            PlaceLoopTuning sand = t.For(PlaceLoop.SandWash);
            float atWater = OutdoorAudioLogic.PlaceTarget(sand, 2f, 0.5f, 0f, t);
            float back = OutdoorAudioLogic.PlaceTarget(sand, 15f, 0.5f, 0f, t);
            float gone = OutdoorAudioLogic.PlaceTarget(sand, sand.EarshotMetres + 1f, 0.5f, 0f, t);
            Assert.That(atWater, Is.GreaterThan(back).And.GreaterThan(0f));
            Assert.That(back, Is.GreaterThan(0f));
            Assert.AreEqual(0f, gone, "beyond earshot: silent");

            float calm = OutdoorAudioLogic.PlaceTarget(sand, 2f, 0f, 0f, t);
            Assert.That(calm, Is.LessThanOrEqualTo(sand.Gain * sand.CalmLevel + 1e-5f), "a flat calm barely breaks");
            Assert.That(calm, Is.LessThan(atWater * 0.3f));
            float blow = OutdoorAudioLogic.PlaceTarget(sand, 2f, 1f, 0f, t);
            Assert.That(blow, Is.LessThan(atWater), "in a blow the wash gives way: the rough-sea bed leads");

            float tell = OutdoorAudioLogic.PlaceTarget(sand, 2f, 0.5f, 1f, t);
            Assert.That(tell, Is.EqualTo(atWater * t.UnderTellFloor).Within(1e-5f), "never masks the wind tell");

            PlaceLoopTuning creek = t.For(PlaceLoop.Creek);
            Assert.AreEqual(OutdoorAudioLogic.PlaceTarget(creek, 2f, 0f, 0f, t), OutdoorAudioLogic.PlaceTarget(creek, 2f, 0.9f, 0f, t),
                            "the brook does not follow the sea");
        }

        [Test]
        public void FarSurf_IsHeardBackFromTheShore_AndHandsOverAtTheWater()
        {
            OutdoorAudioTuning t = T;
            PlaceLoopTuning surf = t.For(PlaceLoop.FarSurf);
            Assert.AreEqual(0f, OutdoorAudioLogic.PlaceTarget(surf, 2f, 0.5f, 0f, t), "at the water the wash leads");
            Assert.That(OutdoorAudioLogic.PlaceTarget(surf, 30f, 0.5f, 0f, t), Is.GreaterThan(0f));
            Assert.AreEqual(0f, OutdoorAudioLogic.PlaceTarget(surf, surf.EarshotMetres + 1f, 0.5f, 0f, t));
        }

        // ---- at most two at once ---------------------------------------------------------------

        [Test]
        public void Mixer_NeverSoundsMoreThanTwo_AndEasesEveryChange()
        {
            OutdoorAudioTuning t = T;
            var m = new PlaceLoopMixer();
            var targets = new float[OutdoorAudioLogic.PlaceCount];
            const float dt = 1f / 60f;
            float maxStep = dt / t.PlaceEaseSeconds + 1e-5f;
            var last = new float[OutdoorAudioLogic.PlaceCount];

            void Run(float seconds)
            {
                for (float s = 0f; s < seconds; s += dt)
                {
                    m.Step(targets, t.MaxPlaceLoops, dt, t.PlaceEaseSeconds, t.HoldBias);
                    Assert.That(m.Sounding, Is.LessThanOrEqualTo(2));
                    for (int k = 0; k < last.Length; k++)
                    {
                        float now = m.LevelFor((PlaceLoop)k);
                        Assert.That(Mathf.Abs(now - last[k]), Is.LessThanOrEqualTo(maxStep), $"{(PlaceLoop)k} jumped");
                        last[k] = now;
                    }
                }
            }

            targets[(int)PlaceLoop.SandWash] = 0.4f;
            targets[(int)PlaceLoop.FarSurf] = 0.2f;
            Run(t.PlaceEaseSeconds * 0.5f);
            Assert.That(m.LevelFor(PlaceLoop.SandWash), Is.EqualTo(0.2f).Within(0.01f), "halfway there at half the ease, whatever the level");
            Assert.That(m.LevelFor(PlaceLoop.FarSurf), Is.EqualTo(0.1f).Within(0.01f));
            Run(t.PlaceEaseSeconds * 0.5f + 0.5f);
            Assert.That(m.LevelFor(PlaceLoop.SandWash), Is.EqualTo(0.4f).Within(1e-4f));
            Assert.That(m.LevelFor(PlaceLoop.FarSurf), Is.EqualTo(0.2f).Within(1e-4f));

            // A third, louder place: it waits until one of the two has eased out.
            targets[(int)PlaceLoop.DockLapping] = 0.5f;
            m.Step(targets, t.MaxPlaceLoops, dt, t.PlaceEaseSeconds, t.HoldBias);
            Assert.AreEqual(0f, m.LevelFor(PlaceLoop.DockLapping), "no third voice while two still sound");
            last[(int)PlaceLoop.SandWash] = m.LevelFor(PlaceLoop.SandWash);
            last[(int)PlaceLoop.FarSurf] = m.LevelFor(PlaceLoop.FarSurf);
            Run(t.PlaceEaseSeconds * 0.5f);
            Assert.That(m.LevelFor(PlaceLoop.FarSurf), Is.EqualTo(0.1f).Within(0.01f), "leaving takes the whole ease from its own level");
            Run(t.PlaceEaseSeconds * 1.5f + 1f);
            Assert.That(m.LevelFor(PlaceLoop.DockLapping), Is.EqualTo(0.5f).Within(1e-4f), "it took the freed voice");
            Assert.That(m.LevelFor(PlaceLoop.SandWash), Is.EqualTo(0.4f).Within(1e-4f), "the louder of the two kept");
            Assert.AreEqual(0f, m.LevelFor(PlaceLoop.FarSurf), "the quietest eased away");

            Array.Clear(targets, 0, targets.Length);
            Run(t.PlaceEaseSeconds + 0.5f);
            Assert.AreEqual(0, m.Sounding, "inland: nothing");
        }

        [Test]
        public void SurveyAndMixer_AllocateNothing()
        {
            var g = new StripCoast { RockFrom = -5f, RockTo = 3f, DeckFrom = -30f, DeckTo = -20f, BrookX = 18f };
            OutdoorAudioTuning t = T;
            var m = new PlaceLoopMixer();
            var targets = new float[OutdoorAudioLogic.PlaceCount];
            float[] rings = t.RingMetres, creekRings = t.CreekRingMetres;
            OutdoorAudioLogic.Survey(g, new Vector2(5f, 0f), rings, t.Rays, creekRings, t.CreekRays);   // warm up
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++)
            {
                ShoreReading r = OutdoorAudioLogic.Survey(g, new Vector2(5f + i * 0.1f, 0f), rings, t.Rays, creekRings, t.CreekRays);
                for (int k = 0; k < targets.Length; k++)
                    targets[k] = OutdoorAudioLogic.PlaceTarget(t.For((PlaceLoop)k), OutdoorAudioLogic.DistanceFor((PlaceLoop)k, in r, 10f), 0.3f, 0f, t);
                m.Step(targets, 2, 0.016f, 3f, 1.25f);
            }
            Assert.AreEqual(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        // ---- hens ------------------------------------------------------------------------------

        [Test]
        public void HenYards_TheNearestRunWithHensOut_AndNoneWhenTheyRoost()
        {
            var near = new Yard { Position = new Vector2(10f, 0f), HensOut = 2 };
            var far = new Yard { Position = new Vector2(50f, 0f), HensOut = 4 };
            HenYards.Register(near);
            HenYards.Register(far);
            Assert.IsTrue(HenYards.TryNearestWithHensOut(Vector2.zero, out float d, out float share));
            Assert.AreEqual(10f, d, 1e-4f);
            Assert.AreEqual(0.5f, share, 1e-4f);
            near.HensOut = 0;
            far.HensOut = 0;
            Assert.IsFalse(HenYards.TryNearestWithHensOut(Vector2.zero, out _, out _), "night: all roosting");
            Assert.That(typeof(IHenYard).IsAssignableFrom(typeof(HenRun)), "the World's run is what joins");
        }

        // ---- songbirds -------------------------------------------------------------------------

        [Test]
        public void Songbirds_ByDayInFairWeatherOnLand_QuietOtherwise()
        {
            SongbirdTuning s = T.Songbirds;
            Assert.AreEqual(0f, OutdoorAudioLogic.Day01(2f, 5.5f, 21.5f, s), "night");
            Assert.AreEqual(1f, OutdoorAudioLogic.Day01(9f, 5.5f, 21.5f, s), "morning");
            Assert.AreEqual(0f, OutdoorAudioLogic.Day01(23f, 5.5f, 21.5f, s), "after dark");
            Assert.AreEqual(1f, OutdoorAudioLogic.Fair01(0f, 3f, s));
            Assert.AreEqual(0f, OutdoorAudioLogic.Fair01(0.6f, 3f, s), "rain");
            Assert.AreEqual(0f, OutdoorAudioLogic.Fair01(0f, 12f, s), "a strong wind");
            Assert.AreEqual(0f, OutdoorAudioLogic.Land01(true, 100f, s), "aboard");
            Assert.AreEqual(0f, OutdoorAudioLogic.Land01(false, 5f, s), "by the water");
            Assert.AreEqual(1f, OutdoorAudioLogic.Land01(false, float.PositiveInfinity, s), "inland");
            Assert.That(OutdoorAudioLogic.UnderGulls(5, s), Is.LessThan(0.5f), "the gulls lead where they are");
        }

        /// <summary>The eight phrases' lengths as cut (seconds).</summary>
        private static readonly float[] PhraseLengths = { 4.3f, 3.16f, 2.92f, 2.94f, 2.71f, 2.66f, 2.64f, 3.31f };

        [Test]
        public void Songbirds_OnePhraseAtATime_SixToTwentySecondsApart_NeverTheSameTwice_Seeded()
        {
            SongbirdTuning s = T.Songbirds;
            var starts = new List<double>();
            var takes = new List<int>();
            var rests = new HashSet<int>();
            long lastSlot = long.MinValue;
            double lastEnd = double.NaN;
            int longRests = 0;
            const double Hour = 3600d;
            for (double t = 0; t < Hour; t += 0.05)
            {
                bool on = OutdoorAudioLogic.PhraseAt(t, 7, s, PhraseLengths, out long slot, out int take, out double start);
                bool again = OutdoorAudioLogic.PhraseAt(t, 7, s, PhraseLengths, out long slot2, out int take2, out double start2);
                Assert.IsTrue(on == again && slot == slot2 && take == take2 && start == start2, "the same seed and clock: the same");
                if (!on || slot == lastSlot) continue;
                lastSlot = slot;
                if (!double.IsNaN(lastEnd))
                {
                    double rest = start - lastEnd;
                    Assert.That(rest, Is.GreaterThanOrEqualTo(s.MinGapSeconds - 0.06), $"a rest of {rest:F1} s");
                    if (rest > 20.0) longRests++;
                    rests.Add((int)Math.Round(rest));
                }
                if (takes.Count > 0) Assert.AreNotEqual(takes[takes.Count - 1], take, "never the same phrase twice running");
                starts.Add(start);
                takes.Add(take);
                lastEnd = start + PhraseLengths[take];
            }
            double mean = (starts[starts.Count - 1] - starts[0]) / (starts.Count - 1);
            Debug.Log($"[Outdoor test] songbird phrases: {starts.Count} in an hour, one every {mean:F1} s on average, " +
                      $"{longRests} longer rests over 20 s, {rests.Count} different rest lengths, takes used {new HashSet<int>(takes).Count}");
            Assert.That(mean, Is.InRange(10.0, 15.0), "a phrase every 10-15 s on average on a fair morning");
            Assert.That(longRests, Is.GreaterThan(0), "a longer rest now and then");
            Assert.That(longRests, Is.LessThan(starts.Count / 4), "...but only now and then");
            Assert.That(rests.Count, Is.GreaterThan(8), "the silences are uneven");
            Assert.AreEqual(PhraseLengths.Length, new HashSet<int>(takes).Count, "every phrase is heard");

            int differ = 0;
            for (double t = 0; t < 600; t += 0.5)
                if (OutdoorAudioLogic.PhraseAt(t, 7, s, PhraseLengths, out _, out _, out _) !=
                    OutdoorAudioLogic.PhraseAt(t, 8, s, PhraseLengths, out _, out _, out _)) differ++;
            Assert.That(differ, Is.GreaterThan(50), "another world, another schedule");
            Assert.IsFalse(OutdoorAudioLogic.PhraseAt(5d, 7, s, new float[0], out _, out _, out _), "no phrases: silent");
        }

        // ---- the shipped tuning ----------------------------------------------------------------

        [Test]
        public void ShippedSet_HasEveryPlaceRow_AndTheOutdoorClips()
        {
            var set = Resources.Load<AudioClipSetDef>("AudioClipSet");
            Assert.IsNotNull(set);
            OutdoorAudioTuning t = set.Outdoor;
            Assert.IsNotNull(t);
            for (int k = 0; k < OutdoorAudioLogic.PlaceCount; k++)
                Assert.IsNotNull(t.For((PlaceLoop)k), $"{(PlaceLoop)k} has a tuning row");
            Assert.AreEqual(2, t.MaxPlaceLoops, "at most two place loops at once");
            Assert.That(t.PlaceEaseSeconds, Is.GreaterThanOrEqualTo(1f), "never a hard switch");
            Assert.AreEqual("shore_sand", set.ShoreSand.name);
            Assert.AreEqual("shore_rocks", set.ShoreRocks.name);
            Assert.AreEqual("surf_far", set.SurfFar.name);
            Assert.AreEqual("dock_lapping", set.DockLapping.name);
            Assert.AreEqual("creek", set.Creek.name);
            Assert.AreEqual("hens", set.Hens.name);
            Assert.AreEqual(8, t.Songbirds.Phrases.Length, "eight songbird phrases");
            for (int i = 0; i < t.Songbirds.Phrases.Length; i++)
                Assert.AreEqual("songbird_" + (i + 1), t.Songbirds.Phrases[i].name);
            Assert.That(t.PlaceEaseSeconds, Is.InRange(4.5f, 6f), "a place loop leaves over about 5 s");
            Assert.That(t.For(PlaceLoop.DockLapping).Gain, Is.LessThan(t.For(PlaceLoop.RockWash).Gain * 0.7f),
                        "the dock sits about 4 dB under the shore washes");
        }
    }
}
