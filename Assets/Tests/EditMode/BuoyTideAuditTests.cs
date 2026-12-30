using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Known-defect witnesses, not an approved new look. The explicit acceptance cases are
    /// intentionally red until a separately reviewed tide integration lands. Defect witnesses are also
    /// explicit: the normal suite must not require the shipped omission to remain unfixed.</summary>
    public sealed class BuoyTideAuditTests
    {
        sealed class HeldClock : IGameClock
        {
            public double TotalSeconds => 300d;
            public GameTime Now => default;
            public Season Season => default;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 6f;
            public float DayFraction => 0.25f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; }
        }

        sealed class HeldSea : IEnvironmentService
        {
            public float Level;
            public int Samples;
            public readonly List<float> WaterLevelsRead = new();
            public int WorldSeed => 17;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample()
            {
                Samples++;
                return new EnvironmentSample(Vector2.zero, Vector2.zero, Level, default, 1f, 0f);
            }
            public float TideHeightAt(double seconds) => Level;
            public float WaterLevelAt(double seconds)
            {
                Assert.That(seconds, Is.EqualTo(300d));
                WaterLevelsRead.Add(Level);
                return Level;
            }
        }

        static readonly MethodInfo Tick = typeof(BuoyWaveVisual).GetMethod("LateUpdate",
            BindingFlags.Instance | BindingFlags.NonPublic);

        static float ObserveRise(bool eastCardinal)
        {
            IGameClock priorClock = GameServices.Clock;
            IEnvironmentService priorSea = GameServices.Environment;
            GameConfig priorConfig = GameServices.Config;
            ITidalTerrain priorTerrain = GameServices.TidalTerrain;
            string priorRegion = GameServices.CurrentRegionId;
            var root = new GameObject("tide audit buoy");
            try
            {
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var renderer = visual.AddComponent<SpriteRenderer>();
                var buoy = root.AddComponent<BuoyWaveVisual>();
                buoy.Configure(renderer, visual.transform);
                if (eastCardinal)
                {
                    var defs = NavMarkPlacer.LoadDefsByMarkType(StPetersNavMarks.DefFolder);
                    Assert.That(defs.ContainsKey("CardinalE"), Is.True);
                    var mark = root.AddComponent<NavBuoyVisual>();
                    mark.Configure(defs["CardinalE"], "s12", 0);
                    Assert.That(mark.Def.Id, Is.EqualTo("buoy.cardinal_east"));
                    Assert.That(root.GetComponents<BuoyWaveVisual>().Length, Is.EqualTo(1));
                }
                else buoy.ConfigureRide(0.8f, 0.1f, 0.4f);

                var sea = new HeldSea { Level = -1f };
                GameServices.Clock = new HeldClock();
                GameServices.Environment = sea;
                GameServices.Config = null;
                GameServices.TidalTerrain = null;
                GameServices.CurrentRegionId = null; // no inherited swell climate in this glass-sea probe
                buoy.ApplyWaveHeight(0f, 0f); // initialize the MPB without running Awake or minting a material
                Assert.That(Tick, Is.Not.Null);
                Tick.Invoke(buoy, null);
                float low = visual.transform.position.y;
                sea.Level = 3f; // only mean water changes; wave inputs, position and hour stay fixed
                Tick.Invoke(buoy, null);
                float rise = visual.transform.position.y - low;
                Assert.That(sea.Samples, Is.EqualTo(4), "each live tick samples the sea and the shared fetch wind");
                CollectionAssert.AreEqual(new[] { -1f, 3f }, sea.WaterLevelsRead.Distinct().ToArray(),
                    "fetch sees both tide levels, but that is not a vertical tide translation");
                Assert.That(root.transform.position, Is.EqualTo(Vector3.zero), "the mooring plan stays put");
                return rise;
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameServices.Clock = priorClock;
                GameServices.Environment = priorSea;
                GameServices.Config = priorConfig;
                GameServices.TidalTerrain = priorTerrain;
                GameServices.CurrentRegionId = priorRegion;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        [Explicit("Defect witness only: zero tide rise is not the wanted contract. See docs/design/buoy-tide-proposal.md; use the acceptance case when the tide ride is integrated.")]
        public void ShippedTick_DoesNotLiftTheBuoy_WhenTheTideChanges(bool eastCardinal)
        {
            float rise = ObserveRise(eastCardinal);
            Assert.That(rise, Is.EqualTo(0f));
            Assert.That(TidalRide.ScreenRise(3f, -1f), Is.GreaterThan(3f),
                "the existing tide contract requires a nonzero rise for this four-metre flood");
        }

        [TestCase(false)]
        [TestCase(true)]
        [Explicit("Known shipped omission: enable only to reproduce the tide acceptance failure. See the tide proposal.")]
        public void Acceptance_FourMetresOfFloodMustLiftTheBuoy(bool eastCardinal)
        {
            float rise = ObserveRise(eastCardinal);
            Assert.That(rise, Is.EqualTo(TidalRide.ScreenRise(3f, -1f)).Within(1e-5f));
        }
    }
}
