using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// The footsteps: where a drawn walk plants a foot (and that the rigs agree), the tracker that publishes
    /// those plants, the ground a foot is heard on, how a step is voiced, and the steps themselves as content.
    /// </summary>
    public class FootstepAudioTests
    {
        private const string Rig12 = "docs/art/rigs/character/rig12/gameplay";

        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        // ---- where a foot lands -------------------------------------------------------------------

        [TestCase(0, true)]
        [TestCase(3, true)]
        [TestCase(5, false)]
        [TestCase(8, false)]
        public void SkipLandsTwiceOnEachFoot(int frame, bool expected)
        {
            Assert.IsTrue(FootPlants.PlantCrossed("skip", frame - 1, frame, 10, out bool left));
            Assert.AreEqual(expected, left);
        }

        [TestCase("hungryWalk", true)]
        [TestCase("wornWalk", true)]
        [TestCase("schoolWalk", true)]
        [TestCase("displayCarryWalk", true)]
        [TestCase("crewCarryWalk", true)]
        [TestCase("crewCarryBack", true)]
        [TestCase("skip", true)]
        [TestCase("chaseRun", true)]
        [TestCase("chaseFlee", true)]
        [TestCase("carryBucketWalk", true)]
        [TestCase("carryParcelWalk", true)]
        [TestCase("carryCrateWalk", true)]
        [TestCase("twoHandWalk", true)]
        [TestCase("walk", true)]
        [TestCase("run", true)]
        [TestCase("walk_buckets", true)]
        [TestCase("run_buckets", true)]
        [TestCase("walk+tray", true)]
        [TestCase("walkCarry", true)]
        [TestCase("walkStooped", true)]
        [TestCase("idle", false)]
        [TestCase("balance", false)]
        [TestCase("helm_walk", false)]
        [TestCase("walkway", false)]
        [TestCase("runs", false)]
        [TestCase(null, false)]
        public void StepClips_AreTheWalksAndRuns(string key, bool steps)
            => Assert.AreEqual(steps, FootPlants.IsStepClip(key), key);

        [Test]
        public void PlantFrames_LeftOnZero_RightHalfway()
        {
            Assert.IsTrue(FootPlants.IsPlantFrame(0, 8, out bool l0)); Assert.IsTrue(l0);
            Assert.IsTrue(FootPlants.IsPlantFrame(4, 8, out bool l4)); Assert.IsFalse(l4);
            Assert.IsTrue(FootPlants.IsPlantFrame(3, 6, out bool l3)); Assert.IsFalse(l3);
            for (int f = 1; f < 8; f++) if (f != 4) Assert.IsFalse(FootPlants.IsPlantFrame(f, 8, out _), $"frame {f}");
        }

        /// <summary>The rule above is read off the rigs: every rig 12 character's walk and run lands the left
        /// foot on frame 0 and the right on frame n/2 (a foot lands where its contact turns on).</summary>
        [TestCase(Rig12)]
        [TestCase("docs/art/rigs/character/rig13/gameplay")]
        public void RigContacts_LandWhereThePlantFramesSay(string kit)
        {
            string dir = Path.Combine(ProjectRoot, kit);
            Assert.IsTrue(Directory.Exists(dir), dir);
            string[] files = Directory.GetFiles(dir, "*.gameplay.json");
            Assert.IsNotEmpty(files);
            foreach (string file in files)
            {
                string json = File.ReadAllText(file);
                int clips = json.IndexOf("\"clips\":{", StringComparison.Ordinal);
                Assert.GreaterOrEqual(clips, 0, file);
                foreach (string clip in new[] { "walk", "run" })
                {
                    int at = json.IndexOf("\"" + clip + "\":{", clips, StringComparison.Ordinal);
                    Assert.GreaterOrEqual(at, 0, $"{file}: no {clip}");
                    int pins = json.IndexOf("\"pins\":[", at, StringComparison.Ordinal);
                    int next = json.IndexOf("\"pins\":[", pins + 8, StringComparison.Ordinal);
                    string block = next > pins ? json.Substring(pins, next - pins) : json.Substring(pins);
                    var c = Regex.Matches(block, "\"contact\":\\{\"L\":(true|false),\"R\":(true|false)\\}");
                    int n = c.Count;
                    Assert.That(n, Is.EqualTo(clip == "walk" ? 8 : 6), $"{Path.GetFileName(file)} {clip}: frames");
                    for (int f = 0; f < n; f++)
                    {
                        int p = (f + n - 1) % n;
                        bool lNow = c[f].Groups[1].Value == "true", lWas = c[p].Groups[1].Value == "true";
                        bool rNow = c[f].Groups[2].Value == "true", rWas = c[p].Groups[2].Value == "true";
                        bool landsL = lNow && !lWas, landsR = rNow && !rWas;
                        bool plant = FootPlants.IsPlantFrame(f, n, out bool left);
                        Assert.AreEqual(landsL || landsR, plant, $"{Path.GetFileName(file)} {clip} frame {f}");
                        if (plant) Assert.AreEqual(landsL, left, $"{Path.GetFileName(file)} {clip} frame {f}: which foot");
                    }
                }
            }
        }

        [Test]
        public void PlantCrossed_WrapsAndHitchesToOneStep()
        {
            Assert.IsTrue(FootPlants.PlantCrossed(7, 0, 8, out bool l)); Assert.IsTrue(l);
            Assert.IsTrue(FootPlants.PlantCrossed(3, 4, 8, out l)); Assert.IsFalse(l);
            Assert.IsFalse(FootPlants.PlantCrossed(1, 3, 8, out _));
            // A hitch that skips past both plants is ONE step: the last one crossed.
            Assert.IsTrue(FootPlants.PlantCrossed(3, 1, 8, out l)); Assert.IsTrue(l);
        }

        [Test]
        public void Tracker_TwoStepsACycle_Alternating_AndForgetsOnIdle()
        {
            var heard = new List<FootPlanted>();
            Action<FootPlanted> h = e => heard.Add(e);
            EventBus.Subscribe(h);
            try
            {
                var t = new FootPlantTracker();
                Assert.IsFalse(t.Step("walk", 2, 8, Vector2.zero, FootfallSource.Player, false, 1), "mid-stride: wait");
                for (int k = 3; k < 3 + 16; k++) t.Step("walk", k % 8, 8, Vector2.zero, FootfallSource.Player, false, 1);
                Assert.AreEqual(4, heard.Count, "two cycles, two feet each");
                for (int i = 1; i < heard.Count; i++) Assert.AreNotEqual(heard[i - 1].Left, heard[i].Left, "feet alternate");
                Assert.IsTrue(heard.All(e => e.Source == FootfallSource.Player && !e.Running));

                t.Step("idle", 0, 6, Vector2.zero, FootfallSource.Player, false, 1);
                heard.Clear();
                Assert.IsTrue(t.Step("run", 0, 6, Vector2.one, FootfallSource.Villager, true, 2), "a run begun on a plant");
                Assert.IsTrue(heard[0].Running && heard[0].Aboard && heard[0].Left);
                Assert.IsFalse(t.Step("run", 0, 6, Vector2.one, FootfallSource.Villager, true, 2), "a held frame is no step");
            }
            finally { EventBus.Unsubscribe(h); }
        }

        // ---- the ground under a foot --------------------------------------------------------------

        private static FootstepTuning Shipped()
        {
            var set = Resources.Load<AudioClipSetDef>("AudioClipSet");
            Assert.IsNotNull(set);
            Assert.IsNotNull(set.Footsteps);
            return set.Footsteps;
        }

        [Test]
        public void Ground_DeckFloorWaterWalkwayZoneUnpainted_InThatOrder()
        {
            FootstepTuning t = Shipped();
            var g = new FootGround { Zone = "grass", WaterDepth = float.NegativeInfinity };
            Assert.AreEqual("grass", FootstepVoicing.SurfaceFor(in g, t));
            g.OnWalkway = true;
            Assert.AreEqual("boat_deck", FootstepVoicing.SurfaceFor(in g, t), "a wharf's planks over the zone");
            g.WaterDepth = 0.1f;
            Assert.AreEqual("shallow_water", FootstepVoicing.SurfaceFor(in g, t), "water over the feet");
            g.WaterDepth = t.WadeDepthMetres + 0.05f;
            Assert.AreEqual("wading", FootstepVoicing.SurfaceFor(in g, t), "deeper: a leg pushed through the water");
            g.WaterDepth = 0.1f;
            g.Indoors = true;
            Assert.AreEqual("boat_deck", FootstepVoicing.SurfaceFor(in g, t), "indoors: the floor");
            g.Aboard = true;
            Assert.AreEqual("boat_deck", FootstepVoicing.SurfaceFor(in g, t));
            var road = new FootGround { WaterDepth = -1f };
            Assert.AreEqual("gravel", FootstepVoicing.SurfaceFor(in road, t), "unpainted ground (roads, yards)");
            foreach (string beach in new[] { "sand", "ripple", "foreshore" })
            {
                var sand = new FootGround { Zone = beach, WaterDepth = -1f };
                Assert.AreEqual("sand", FootstepVoicing.SurfaceFor(in sand, t), $"the beach ({beach}) has its own steps");
            }
        }

        /// <summary>Every zone the terrain plan paints is listed, so none is silent by omission, and every ground a
        /// zone or a fixed case names has its steps.</summary>
        [Test]
        public void EveryPaintedZone_IsMapped_AndEveryNamedGroundHasSteps()
        {
            FootstepTuning t = Shipped();
            Assert.AreEqual(t.SurfaceForZone("grass"), t.SurfaceForZone("woodsfloor"));
            Assert.AreEqual(t.SurfaceForZone("grass"), t.SurfaceForZone("heath"));
            Assert.AreEqual(t.SurfaceForZone("dirt"), t.SurfaceForZone("tilled"));
            foreach (string zone in TerrainPlanZones.Names)
                Assert.IsTrue(t.Zones.Any(z => z.Zone == zone), $"zone '{zone}' is not in Footsteps.Zones");
            var named = t.Zones.Select(z => z.Surface).Where(s => !string.IsNullOrEmpty(s))
                .Concat(new[] { t.DeckSurface, t.WalkwaySurface, t.FloorSurface, t.WaterSurface, t.UnpaintedSurface })
                .Distinct();
            foreach (string s in named)
                Assert.GreaterOrEqual(t.IndexOf(s), 0, $"ground '{s}' has no steps");
            string[] silent = t.Zones.Where(z => string.IsNullOrEmpty(z.Surface)).Select(z => z.Zone).OrderBy(z => z).ToArray();
            CollectionAssert.IsEmpty(silent, "every painted zone has a ground now (the beach has its sand steps)");
            Assert.GreaterOrEqual(t.IndexOf(t.WadeSurface), 0, "wading has its steps");
            Assert.That(t.WadeDepthMetres, Is.GreaterThan(t.SplashDepthMetres), "ankle splashes first, then wading");
        }

        // ---- voicing ------------------------------------------------------------------------------

        [Test]
        public void Takes_NeverRepeat_AndAreDeterministic()
        {
            int last = -1;
            var seen = new HashSet<int>();
            for (int step = 1; step <= 200; step++)
            {
                int k = FootstepVoicing.PickTake(59, step, 5, last);
                Assert.AreNotEqual(last, k, $"step {step}");
                Assert.AreEqual(k, FootstepVoicing.PickTake(59, step, 5, last));
                seen.Add(k);
                last = k;
            }
            Assert.AreEqual(5, seen.Count, "every take is used");
        }

        [Test]
        public void Villagers_QuieterThanThePlayer_FadedSpacedAndOnScreenOnly()
        {
            FootstepTuning t = Shipped();
            var ground = new FootGround { Zone = "grass", WaterDepth = -1f };
            var v = new FootstepVoicing();
            var me = new FootPlanted(Vector2.zero, true, false, false, FootfallSource.Player, 1);
            Assert.IsTrue(v.TryVoice(in me, in ground, false, 0d, Vector2.zero, t, out FootstepVoice pv), "the player's own feet, always");
            Assert.AreEqual(0f, pv.Pan);

            var near = new FootPlanted(new Vector2(1f, 0f), true, false, false, FootfallSource.Villager, 2);
            Assert.IsFalse(v.TryVoice(in near, in ground, false, 1d, Vector2.zero, t, out _), "off screen: not heard");
            Assert.IsTrue(v.TryVoice(in near, in ground, true, 1d, Vector2.zero, t, out FootstepVoice nv));
            Assert.Less(nv.Gain, pv.Gain * 0.6f, "a villager close by is well under the player");
            Assert.IsFalse(v.TryVoice(in near, in ground, true, 1d + t.VillagerMinSpacingSeconds * 0.5, Vector2.zero, t, out _),
                           "spaced: a crowd is a few feet, not a clatter");

            var far = new FootPlanted(new Vector2(t.VillagerEarshotMetres + 1f, 0f), true, false, false, FootfallSource.Villager, 3);
            Assert.IsFalse(v.TryVoice(in far, in ground, true, 5d, Vector2.zero, t, out _), "beyond earshot");
            var mid = new FootPlanted(new Vector2((t.VillagerFullMetres + t.VillagerEarshotMetres) * 0.5f, 0f), true, false, false,
                                      FootfallSource.Villager, 3);
            Assert.IsTrue(v.TryVoice(in mid, in ground, true, 6d, Vector2.zero, t, out FootstepVoice mv));
            Assert.Less(mv.Gain, t.VillagerGain * (1f + t.GainJitter) * 0.6f, "faded with distance");
            Assert.Greater(mv.Pan, 0f, "to the right of the listener, panned right");
        }

        [Test]
        public void RunsAreHeavier_AndLevelsAreTheShippedOnes()
        {
            FootstepTuning t = Shipped();
            Assert.That(t.PlayerGain, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.5f), "clearly but softly");
            Assert.That(t.VillagerGain, Is.GreaterThan(0f).And.LessThan(t.PlayerGain * 0.5f));
            Assert.GreaterOrEqual(t.RunGain, 1f);
            Assert.That(t.VillagerEarshotMetres, Is.GreaterThan(t.VillagerFullMetres));
        }

        [Test]
        public void TheTwoFeet_Differ_AndNoStrideIsMetronomic()
        {
            FootstepTuning t = Shipped();
            var ground = new FootGround { Zone = "dirt", WaterDepth = -1f };
            var left = new FootPlanted(Vector2.zero, true, false, false, FootfallSource.Player, 1);
            var right = new FootPlanted(Vector2.zero, false, false, false, FootfallSource.Player, 1);
            Assert.IsTrue(new FootstepVoicing().TryVoice(in left, in ground, true, 0d, Vector2.zero, t, out FootstepVoice l));
            Assert.IsTrue(new FootstepVoicing().TryVoice(in right, in ground, true, 0d, Vector2.zero, t, out FootstepVoice r));
            Assert.Greater(t.LeftRightPitch, 0f);
            Assert.AreEqual(2f * t.LeftRightPitch, r.Pitch - l.Pitch, 1e-5f, "the same step count: only the foot differs");
            Assert.AreEqual(1f - t.LeftRightGain, l.Gain / r.Gain, 1e-4f);

            var v = new FootstepVoicing();
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < 64; i++)
            {
                var e = new FootPlanted(Vector2.zero, (i & 1) == 0, false, false, FootfallSource.Player, 1);
                Assert.IsTrue(v.TryVoice(in e, in ground, true, i, Vector2.zero, t, out FootstepVoice s));
                Assert.That(s.Delay, Is.InRange(0f, t.TimingJitterSeconds));
                lo = Mathf.Min(lo, s.Delay); hi = Mathf.Max(hi, s.Delay);
            }
            Assert.Greater(hi - lo, t.TimingJitterSeconds * 0.5f, "the start moves step to step");
            Assert.Less(t.TimingJitterSeconds, 0.1f * 0.5f, "well inside one drawn frame of the walk: it still lands with the foot");
        }

        // ---- the steps as content -----------------------------------------------------------------

        [Test]
        public void EveryGround_HasThreeToTenMonoSteps_ShortAndLicensed()
        {
            FootstepTuning t = Shipped();
            string ledger = File.ReadAllText(Path.Combine(ProjectRoot, "Assets/_Project/Audio/LICENSES.md"));
            string attributes = File.ReadAllText(Path.Combine(ProjectRoot, ".gitattributes"));
            StringAssert.Contains("*.wav", attributes);
            long bytes = 0;
            foreach (FootstepSurfaceSet s in t.Surfaces)
            {
                // Three is the least that never repeats in a pattern the ear catches (shallow water has three: its rasping step was cut).
                Assert.That(s.Steps.Length, Is.InRange(3, 10), $"{s.Surface}: takes");
                foreach (AudioClip c in s.Steps)
                {
                    Assert.IsNotNull(c, $"{s.Surface}: an empty take");
                    Assert.AreEqual(1, c.channels, c.name);
                    Assert.AreEqual(44100, c.frequency, c.name);
                    // A wading step is a leg pushed through the water, slower than a footfall: it may run to 0.8 s.
                    Assert.LessOrEqual(c.length, s.Surface == t.WadeSurface ? 0.8f : 0.5f, $"{c.name}: one step, not two");
                    string path = AssetDatabase.GetAssetPath(c);
                    StringAssert.EndsWith(".wav", path);
                    StringAssert.Contains(Path.GetFileName(path), ledger, $"{path} has no ledger row");
                    var info = new FileInfo(Path.Combine(ProjectRoot, path));
                    Assert.Greater(info.Length, 4096, $"{path}: an LFS pointer, not audio");
                    bytes += info.Length;
                    var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                    Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, importer.defaultSampleSettings.loadType, path);
                }
            }
            Assert.LessOrEqual(bytes, 2L * 1024 * 1024, "the footsteps stay small");
        }

        /// <summary>
        /// Every take is levelled on what is heard over the sea bed and the music: its loudest 50 ms between
        /// 200 Hz and 5 kHz. Levelled on the full band, a set that is mostly low thud (the planks were) passes at
        /// the same number and is still masked.
        /// </summary>
        [Test]
        public void TheSteps_WereCutToOneLoudness_WhereTheyAreHeard()
        {
            FootstepTuning t = Shipped();
            foreach (FootstepSurfaceSet s in t.Surfaces)
            foreach (AudioClip c in s.Steps)
            {
                var data = new float[c.samples];
                Assert.IsTrue(c.GetData(data, 0), c.name);
                Biquad(data, c.frequency, 200.0, highPass: true);
                Biquad(data, c.frequency, 5000.0, highPass: false);
                int w = c.frequency / 20;
                double best = 0, sum = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    sum += data[i] * data[i];
                    if (i >= w) sum -= data[i - w] * data[i - w];
                    if (i >= w - 1) best = Math.Max(best, sum / w);
                }
                double db = 10 * Math.Log10(Math.Max(best, 1e-12));
                Assert.That(db, Is.InRange(-22.0, -18.0), $"{c.name}: loudest 50 ms in 200 Hz-5 kHz at {db:F1} dBFS");
            }
        }

        // RBJ second-order high- or low-pass (Q 0.7071), in place.
        private static void Biquad(float[] x, int fs, double f0, bool highPass)
        {
            double w = 2 * Math.PI * f0 / fs, c = Math.Cos(w), al = Math.Sin(w) / (2 * 0.7071);
            double b0 = highPass ? (1 + c) / 2 : (1 - c) / 2, b1 = highPass ? -(1 + c) : 1 - c, b2 = b0;
            double a0 = 1 + al, a1 = -2 * c, a2 = 1 - al;
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double v = x[i];
                double o = (b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                x2 = x1; x1 = v; y2 = y1; y1 = o;
                x[i] = (float)o;
            }
        }
    }
}
