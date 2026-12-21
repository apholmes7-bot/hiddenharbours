using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class WaveSwellHullTests
    {
        sealed class Clock : IGameClock
        {
            public double Seconds;
            public double TotalSeconds => Seconds;
            public GameTime Now => new GameTime(Seconds);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float HourOfDay => 12f;
            public float DayFraction => 0.5f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        sealed class Weather : IEnvironmentService, IWaveWindSource
        {
            public int WorldSeed => 12345;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double time) => 0f;
            public WaveWindSample WaveWindAt(double time) => new WaveWindSample(Vector2.zero, 0f);
        }

        // Records the common seam driven by both player and moored hulls, without a renderer.
        sealed class Hull : IBoatHullPresenter
        {
            public bool Continuous;
            public float Heave, Phase = DeckRideMath.LevelPhaseDegrees, Roll, Pitch, Scale;
            public BoatHullVariant Variant => Continuous ? BoatHullVariant.Mesh : BoatHullVariant.Sprite;
            public float DrawnHeadingDegrees() => 0f;
            public int FacingCellIndex => 0;
            public int FacingCount => 16;
            public bool FacingsAreCounterClockwise => true;
            public float BakeElevationDegrees => 40f;
            public float WakeSternOffsetMeters => 0f;
            public float WatertightHalfBeamMeters => 1f;
            public float DesignWaterlineMeters => 0f;
            public bool HasRockGrid => true;
            public int RockFrame { get; set; } = -1;
            public bool SupportsContinuousRock => Continuous;
            public void SetRockPhaseDegrees(float phaseDegrees) { Phase = phaseDegrees; }
            public float VisualTiltDegrees { get; set; }
            public void SetDisplacedHeaveMeters(float heaveMeters) { Heave = heaveMeters; }
            public float DrawnRideMeters { get; private set; }
            public float AppliedRollDegrees => Roll;
            public float AppliedPitchDegrees => Pitch;
            public float AppliedHeaveMeters => Heave;
            public void SetDrawnRideMeters(float rideMeters) { DrawnRideMeters = rideMeters; }
            public void SetStormRock(float amplitudeScale, float extraRollDegrees, float extraPitchDegrees)
            { Scale = amplitudeScale; Roll = extraRollDegrees; Pitch = extraPitchDegrees; }
            public void SetDeckOccupant(Vector3 rigLocalMeters, bool active) { }
            public float DeckOccluderId => 0f;
            public IDeckOccupantSlots DeckOccupants => NoDeckOccupantSlots.Instance;
            public Transform Visual => null;
            public IBoatHullAnchors Anchors => null;
        }

        struct Frame
        {
            public int RockFrame;
            public float Phase, Heave, Roll, Pitch, Scale, Tilt;
            public Vector3 Position, Size;
            public Vector2 Force;
            public float Torque;
        }

        Frame[] Sail(string regionName, Vector2 position, bool continuous, bool swell,
                     GameConfig source = null, bool harbourTakenOut = false, int count = 150)
        {
            GameServices.Reset();
            var config = ScriptableObject.CreateInstance<GameConfig>();
            var root = new GameObject("Swell hull guard");
            var visual = new GameObject("Hull visual");
            visual.transform.SetParent(root.transform, false);
            root.transform.position = position;
            try
            {
                config.WaveField = source != null ? source.WaveField : WaveSwellTests.Field();
                config.WaveFetch = source != null ? source.WaveFetch : default;
                var clock = new Clock();
                var weather = new Weather();
                var region = AssetDatabase.LoadAssetAtPath<RegionDef>(
                    "Assets/_Project/Data/Regions/" + regionName + ".asset");
                var climate = AssetDatabase.LoadAssetAtPath<SwellClimateDef>(
                    "Assets/_Project/Data/Swell/HomeBaySwell.asset");
                Assert.IsNotNull(region); Assert.IsNotNull(climate);
                GameServices.Config = config; GameServices.Clock = clock; GameServices.Environment = weather;
                GameServices.CurrentRegionId = region.Id;
                var shelter = region.SwellShelter;
                if (harbourTakenOut) { shelter.Harbour = Vector4.zero; shelter.HarbourSwellShare = 0f; shelter.HarbourFeatherMeters = 0f; }
                if (swell) GameServices.RegisterSwellClimate(region.Id, climate, shelter);
                DisplacedSea.Publish(this, new DisplacedSeaState(1f, 0.6f));
                var hull = new Hull { Continuous = continuous };
                var motion = root.AddComponent<BoatWaveMotion>();
                motion.Configure(visual.transform, hull);
                var animator = new WaveFieldAnimator();
                var settings = config.WaveField;
                var policy = SeakeepingSettings.Default;
                var response = new SeakeepingResponse(1f, 0f);
                var frames = new Frame[count];
                for (int i = 0; i < frames.Length; i++)
                {
                    clock.Seconds = 900.0 + i / 30.0;
                    var trains = animator.Tick(clock.Seconds, weather, in settings);
                    SharedWaveField.Publish(this, in trains);
                    motion.Tick();
                    var water = WaveMath.Sample(position, 0.0, in trains, GameServices.FetchAt(position));
                    var sea = SeakeepingForcesMath.Resolve(in water, Vector2.up, 1f, 0f, in response, in policy);
                    frames[i] = new Frame { RockFrame = hull.RockFrame, Phase = motion.RockPhaseDegrees,
                        Heave = hull.Heave, Roll = hull.Roll, Pitch = hull.Pitch, Scale = hull.Scale,
                        Tilt = hull.VisualTiltDegrees, Position = visual.transform.localPosition,
                        Size = visual.transform.localScale, Force = sea.Force, Torque = sea.Torque };
                }
                return frames;
            }
            finally
            {
                Object.DestroyImmediate(root); Object.DestroyImmediate(config);
                SharedWaveField.Clear(this); DisplacedSea.Clear(this); GameServices.Reset();
            }
        }

        [TestCase("StPeters", 0f, 140f, true)]
        [TestCase("StPeters", 0f, 140f, false)]
        [TestCase("NineMileCreek", 132f, 80f, true)]
        [TestCase("NineMileCreek", 132f, 80f, false)]
        [TestCase("NineMileCreek", 80f, 30f, true)]
        [TestCase("NineMileCreek", 80f, 30f, false)]
        public void ShelteredGlass_HomeBaySwellOnAndOff_DrawExactlyTheSameLevelHull(
            string region, float x, float y, bool continuous)
        {
            var off = Sail(region, new Vector2(x, y), continuous, false);
            var on = Sail(region, new Vector2(x, y), continuous, true);
            for (int i = 0; i < on.Length; i++)
            {
                Assert.AreEqual(-1, on[i].RockFrame, "sheltered hull must hold its level frame");
                Assert.AreEqual(DeckRideMath.LevelPhaseDegrees, on[i].Phase, "shelter must gate canned rock");
                Assert.AreEqual(0f, on[i].Heave);
                Assert.AreEqual(0f, on[i].Roll); Assert.AreEqual(0f, on[i].Pitch);
                Assert.AreEqual(off[i], on[i], "swell hidden by the water must not move a hull or change seakeeping");
            }
        }

        const string GameConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        const string MoniquePath = "Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset";

        static (float heave, float scale) PeakToPeak(Frame[] frames, int skip)
        {
            float lo = float.MaxValue, hi = float.MinValue, scale = 0f;
            for (int i = skip; i < frames.Length; i++)
            {
                lo = Mathf.Min(lo, frames[i].Heave); hi = Mathf.Max(hi, frames[i].Heave);
                scale = Mathf.Max(scale, frames[i].Scale);
            }
            return (hi - lo, scale);
        }

        /// <summary>
        /// The island lobster boat at her St Peters berth in a flat calm (no wind; the ocean swell alone), on the
        /// game's own wave field (director, 2026-12-20: roughly 0.08-0.12 m peak to peak, roll and pitch reduced to
        /// match). This seam harness draws no hull of its own, so its heave runs lower than the game's (the game's
        /// probe measured 0.30-0.43 m open and 0.08-0.115 m sheltered, Zz_AlongsideBob_Probe); what it locks is the
        /// rule that puts the game in that band: the swell reaches her berth, her heave keeps the harbour's share of
        /// the open sea's, and her rig's rock keeps exactly that share.
        /// </summary>
        [Test]
        public void StPetersLobsterBerth_InAFlatCalm_KeepsTheHarboursShareOfTheRide()
        {
            var real = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath);
            var pot = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Fishing.NpcPotDayDef>(MoniquePath);
            var region = AssetDatabase.LoadAssetAtPath<RegionDef>("Assets/_Project/Data/Regions/StPeters.asset");
            Assert.IsNotNull(real, GameConfigPath); Assert.IsNotNull(pot, MoniquePath); Assert.IsNotNull(region);
            const int frames = 30 * 24, skip = 30 * 4;
            var before = PeakToPeak(Sail("StPeters", pot.BerthPosition, true, true, real, harbourTakenOut: true, count: frames), skip);
            var after = PeakToPeak(Sail("StPeters", pot.BerthPosition, true, true, real, count: frames), skip);
            string seen = $"heave p-p before {before.heave:0.000} m after {after.heave:0.000} m; rock scale before {before.scale:0.000} after {after.scale:0.000}";
            TestContext.WriteLine(seen);
            float share = region.SwellShelter.HarbourSwellShare;
            Assert.That(before.heave, Is.GreaterThan(0.15f), "the ocean swell reaches her berth when the harbour is taken out: " + seen);
            Assert.That(after.heave / before.heave, Is.InRange(share - 0.05f, share + 0.05f), "her ride keeps the harbour's share: " + seen);
            Assert.AreEqual(region.SwellShelter.HarbourSwellShare * before.scale, after.scale, 1e-4f, "her rig's rock keeps the harbour's share: " + seen);
        }

        [TestCase("StPeters", 300f, -180f, true)]
        [TestCase("StPeters", 300f, -180f, false)]
        [TestCase("NineMileCreek", 150f, -40f, true)]
        [TestCase("NineMileCreek", 150f, -40f, false)]
        public void ExposedWater_HomeBaySwell_StillMovesTheHull(
            string region, float x, float y, bool continuous)
        {
            var off = Sail(region, new Vector2(x, y), continuous, false);
            var on = Sail(region, new Vector2(x, y), continuous, true);
            int moving = 0;
            for (int i = 0; i < on.Length; i++)
                if (!on[i].Equals(off[i])) moving++;
            Assert.Greater(moving, on.Length / 2, "the exposed control must ride the ocean swell");
        }
    }
}
