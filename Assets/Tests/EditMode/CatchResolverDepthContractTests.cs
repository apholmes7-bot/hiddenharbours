using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    public class CatchResolverDepthContractTests
    {
        private readonly List<Object> _made = new();

        private sealed class Roll : System.Random
        {
            private readonly double _value;
            public int Draws { get; private set; }
            public Roll(double value) : base(0) => _value = value;
            public override double NextDouble() { Draws++; return _value; }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in _made) Object.DestroyImmediate(item);
            _made.Clear();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LegacyOverload_UsesDefaultSettings_AndHonoursDepthWhenPresent(bool hasDepth)
        {
            var first = Fish("fish.inshore", FishDepthBand.Inshore);
            var second = Fish("fish.midwater", FishDepthBand.Midwater);
            var pool = new[] { first, second };
            var settings = DepthDropSettings.Default;
            var depthContext = new CatchContext("region.fixture", 0f, 12f, Season.HighSummer,
                Gear.Handline, (settings.ShallowsMaxMeters + settings.InshoreMaxMeters) * 0.5f,
                settings.DeepMaxMeters);
            var flatContext = new CatchContext("region.fixture", 0f, 12f, Season.HighSummer, Gear.Handline);
            float firstWeight = CatchResolver.EffectiveWeight(first, depthContext, settings);
            float secondWeight = CatchResolver.EffectiveWeight(second, depthContext, settings);
            Assert.Greater(firstWeight, secondWeight);
            // Between the flat boundary (1/2) and the depth-weighted boundary: distinguishes
            // forwarding the context from silently stripping depth, without pinning tuning values.
            double draw = (0.5d + firstWeight / (double)(firstWeight + secondWeight)) * 0.5d;
            var legacy = new Roll(draw);
            var explicitSettings = new Roll(draw);
            var context = hasDepth ? depthContext : flatContext;
            var expected = hasDepth ? first : second;

            Assert.AreSame(expected, CatchResolver.Resolve(pool, context, legacy));
            Assert.AreSame(expected, CatchResolver.Resolve(pool, context, settings, explicitSettings));
            Assert.AreEqual(1, legacy.Draws);
            Assert.AreEqual(1, explicitSettings.Draws);
        }

        private FishSpeciesDef Fish(string id, FishDepthBand bands)
        {
            var fish = ScriptableObject.CreateInstance<FishSpeciesDef>();
            _made.Add(fish);
            fish.Id = id;
            fish.RegionIds = new[] { "region.fixture" };
            fish.AllowedGear = Gear.Handline;
            fish.Seasons = SeasonMask.AllYear;
            fish.MinTide = -1f;
            fish.MaxTide = 1f;
            fish.StartHour = 0f;
            fish.EndHour = 24f;
            fish.SpawnWeight = 1f;
            fish.DepthBands = bands;
            fish.BehaviorFlags = FishFlags.None;
            return fish;
        }
    }
}
