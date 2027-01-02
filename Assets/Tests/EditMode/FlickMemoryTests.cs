using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The same pull throws the same cast on every screen, and at 60 pictures a second the cast it always
    /// threw: the old store of 256 frames is kept here to compare against, sample for sample.</summary>
    public class FlickMemoryTests
    {
        private static readonly FlickCastSettings S = FlickCastSettings.Default;

        /// <summary>A pull as a hand makes it: where the pointer is at each moment, straight between them.</summary>
        public readonly struct Pull
        {
            public readonly string Name; public readonly bool Flies; private readonly Vector3[] _at;   // x, y, seconds
            public Pull(string name, bool flies, params Vector3[] at) { Name = name; Flies = flies; _at = at; }
            public float End => _at[_at.Length - 1].z;
            public Vector2 Where(float t)
            {
                for (int i = 1; i < _at.Length; i++)
                    if (t <= _at[i].z) return Vector2.Lerp(_at[i - 1], _at[i], Mathf.InverseLerp(_at[i - 1].z, _at[i].z, t));
                return _at[_at.Length - 1];
            }
            public override string ToString() => Name;
        }

        private static Vector3 P(float x, float y, float t) => new Vector3(x, y, t);

        private static readonly Pull[] Pulls =
        {
            new("a brisk flick", true, P(-0.2f, 0f, 0f), P(-3f, 0.4f, 0.5f), P(1.5f, -0.2f, 0.8f)),
            new("a short limp one", true, P(-0.1f, 0f, 0f), P(-0.9f, 0f, 0.4f), P(0.6f, 0f, 1.4f)),
            new("a careful pull of three seconds", true, P(-0.2f, 0f, 0f), P(-3.5f, 0f, 1f), P(1f, 0f, 4f)),
            new("held back a while, then swept", true, P(-0.2f, 0f, 0f), P(-2.5f, -1f, 0.6f), P(-2.5f, -1f, 9f), P(1f, 0.5f, 9.4f)),
            new("swept, then held out in front", true, P(-0.2f, 0f, 0f), P(-3f, 0f, 0.5f), P(1f, 0f, 0.8f), P(1f, 0f, 3.8f)),
            new("held out in front past remembering", false, P(-0.2f, 0f, 0f), P(-3f, 0f, 0.5f), P(1f, 0f, 0.8f), P(1f, 0f, 8f)),
        };

        private static List<FlickSample> Recorded(Pull pull, float hz)
        {
            var all = new List<FlickSample>();
            float clock = 0f, dt = 1f / hz;
            int frames = Mathf.RoundToInt(pull.End * hz);
            for (int i = 0; i <= frames; i++)
            {
                if (i > 0) clock += dt;
                all.Add(new FlickSample(pull.Where(i * dt), clock));
            }
            return all;
        }

        private static FlickCastResult Now(List<FlickSample> all)
        {
            var memory = new FlickMemory();
            foreach (FlickSample s in all) memory.Add(s);
            return FlickCastMath.Evaluate(memory.InOrder(), memory.Count, Vector2.zero, in S, 12f);
        }

        private static FlickCastResult Before(List<FlickSample> all)
        {
            FlickSample[] last = all.GetRange(Math.Max(0, all.Count - 256), Math.Min(256, all.Count)).ToArray();
            return FlickCastMath.Evaluate(last, last.Length, Vector2.zero, in S, 12f);
        }

        [Test]
        public void AtSixty_EveryCastIsTheOneItWas([ValueSource(nameof(Pulls))] Pull pull)
        {
            List<FlickSample> all = Recorded(pull, 60f);
            FlickCastResult was = Before(all), now = Now(all);
            Assert.AreEqual(was.IsCast, now.IsCast);
            Assert.AreEqual(was.DistanceMetres, now.DistanceMetres, 0f);
            Assert.AreEqual(was.Direction, now.Direction);
            Assert.AreEqual(was.Range01, now.Range01, 0f);
            Assert.AreEqual(was.Snap01, now.Snap01, 0f);
        }

        /// <summary>Real frames are never even. Anything shorter than the memory still comes out the same.</summary>
        [Test]
        public void AtAnUnevenSixty_EveryCastIsTheOneItWas()
        {
            var rng = new System.Random(7);
            foreach (Pull pull in Pulls)
            {
                if (pull.End > 4f) continue;
                var all = new List<FlickSample>();
                for (float t = 0f; t < pull.End; t += (float)(0.0147 + rng.NextDouble() * 0.004)) all.Add(new FlickSample(pull.Where(t), t));
                all.Add(new FlickSample(pull.Where(pull.End), all[all.Count - 1].Time + 1f / 60f));
                FlickCastResult was = Before(all), now = Now(all);
                Assert.AreEqual(was.DistanceMetres, now.DistanceMetres, 0f, pull.Name);
                Assert.AreEqual(was.Direction, now.Direction, pull.Name);
            }
        }

        [Test]
        public void OnEveryScreen_TheSamePullIsTheSameCast([ValueSource(nameof(Pulls))] Pull pull,
                                                           [Values(30f, 60f, 144f, 200f, 240f, 1000f)] float hz)
        {
            FlickCastResult at60 = Now(Recorded(pull, 60f)), here = Now(Recorded(pull, hz));
            TestContext.WriteLine($"{pull.Name} at {hz}: {here.IsCast} {here.DistanceMetres:0.00} m, at 60 {at60.DistanceMetres:0.00} m");
            Assert.AreEqual(pull.Flies, here.IsCast);
            Assert.AreEqual(at60.DistanceMetres, here.DistanceMetres, 0.15f);
            Assert.Less(Vector2.Angle(at60.Direction, here.Direction), 1.5f);
        }

        /// <summary>Through the rod itself. With the 256 frames the line never left at 144 and above.</summary>
        [Test]
        public void ACarefulPull_Flies_OnEveryScreen([Values(30f, 60f, 144f, 240f)] float hz)
        {
            var go = new GameObject("Fisher");
            var fish = ScriptableObject.CreateInstance<FishSpeciesDef>();
            try
            {
                GameServices.Reset();
                fish.Id = "fish.cod";
                var rod = go.AddComponent<FishingController>();
                rod.Configure(new Room(), new[] { fish }, "region.coddle_cove", Gear.Handline, 7);
                Pull pull = Pulls[2];
                int frames = Mathf.RoundToInt(pull.End * hz);
                for (int i = 0; i <= frames; i++) rod.Tick(1f / hz, true, pull.Where(i / hz), true);
                rod.Tick(1f / hz, false, pull.Where(pull.End), true);
                Assert.AreEqual(FishingPhase.Cast, rod.Phase, "the line is out");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(fish);
                GameServices.Reset();
            }
        }

        private sealed class Room : IHold
        {
            private readonly List<CatchItem> _items = new();
            public int CapacityUnits => 6;
            public int UsedUnits => _items.Count;
            public IReadOnlyList<CatchItem> Items => _items;
            public bool TryAdd(CatchItem item) { _items.Add(item); return true; }
            public void Clear() => _items.Clear();
        }
    }
}
