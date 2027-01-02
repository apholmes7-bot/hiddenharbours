using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The same movement throws the same line on every screen, and at 60 pictures a second the throw it
    /// always was: the old store of 128 frames is kept here to compare against.</summary>
    public class TossMemoryTests
    {
        private const int OldFrames = 128;
        private static readonly FlickCastSettings S = FlickCastSettings.Default;

        /// <summary>Where the pointer is at each moment (x, y, seconds), straight between them.</summary>
        public readonly struct Pull
        {
            public readonly string Name; public readonly bool Flies; private readonly Vector3[] _at;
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

        private static readonly Pull Calm = new("a calm one of two seconds", true, P(-0.2f, 0f, 0f), P(-4f, 0f, 0.5f), P(2.5f, 0f, 2f));

        private static readonly Pull[] Pulls =
        {
            new("a brisk flick", true, P(-0.2f, 0f, 0f), P(-4f, 0.4f, 0.4f), P(2.5f, -0.2f, 0.7f)),
            Calm,
            new("held back a while, then swept", true, P(-0.2f, 0f, 0f), P(-3f, -1f, 0.6f), P(-3f, -1f, 6f), P(2f, 0.5f, 6.5f)),
            new("swept, then held out in front", true, P(-0.2f, 0f, 0f), P(-3f, 0f, 0.5f), P(2f, 0f, 0.8f), P(2f, 0f, 1.9f)),
            new("held out in front past remembering", false, P(-0.2f, 0f, 0f), P(-3f, 0f, 0.5f), P(2f, 0f, 0.8f), P(2f, 0f, 5f)),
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
            return MooringController.Resolve(memory, Vector2.zero, S);
        }

        private static FlickCastResult Before(List<FlickSample> all)
        {
            FlickSample[] last = all.GetRange(Math.Max(0, all.Count - OldFrames), Math.Min(OldFrames, all.Count)).ToArray();
            return FlickCastMath.Evaluate(last, last.Length, Vector2.zero, S, S.MaxCastDistanceMetres);
        }

        private static void Same(FlickCastResult was, FlickCastResult now, string what)
        {
            Assert.AreEqual(was.IsCast, now.IsCast, what);
            Assert.AreEqual(was.DistanceMetres, now.DistanceMetres, 0f, what);
            Assert.AreEqual(was.Direction, now.Direction, what);
            Assert.AreEqual(was.LandingPoint, now.LandingPoint, what);
            Assert.AreEqual(was.Snap01, now.Snap01, 0f, what);
        }

        [Test]
        public void AtSixty_EveryThrowIsTheOneItWas([ValueSource(nameof(Pulls))] Pull pull)
        {
            List<FlickSample> all = Recorded(pull, 60f);
            Same(Before(all), Now(all), pull.Name);
        }

        /// <summary>Let go at every frame of the movement, so the edge of the memory falls everywhere in it.</summary>
        [Test]
        public void AtSixty_LetGoAtAnyMoment_TheThrowIsTheOneItWas()
        {
            foreach (Pull pull in Pulls)
            {
                List<FlickSample> all = Recorded(pull, 60f);
                for (int n = 1; n <= all.Count; n++)
                {
                    List<FlickSample> sofar = all.GetRange(0, n);
                    Same(Before(sofar), Now(sofar), $"{pull.Name}, {n} frames");
                }
            }
        }

        [Test]
        public void OnEveryScreen_TheSameMovementIsTheSameThrow([ValueSource(nameof(Pulls))] Pull pull,
                                                               [Values(30f, 60f, 144f, 240f)] float hz)
        {
            FlickCastResult at60 = Now(Recorded(pull, 60f)), here = Now(Recorded(pull, hz));
            TestContext.WriteLine($"{pull.Name} at {hz}: {here.IsCast} {here.DistanceMetres:0.00} m, at 60 {at60.DistanceMetres:0.00} m");
            Assert.AreEqual(pull.Flies, here.IsCast);
            Assert.AreEqual(at60.DistanceMetres, here.DistanceMetres, 0.15f);
            Assert.Less(Vector2.Distance(at60.LandingPoint, here.LandingPoint), 0.2f);
        }

        /// <summary>What was wrong: on a fast screen the old store threw the calm movement somewhere else, or nowhere.</summary>
        [Test]
        public void TheOldStore_ForgotACalmWindBack_OnAFastScreen([Values(144f, 240f)] float hz)
        {
            List<FlickSample> all = Recorded(Calm, hz);
            Assert.Greater(Vector2.Distance(Before(all).LandingPoint, Now(all).LandingPoint), 1f);
        }

        private sealed class Cleat : IMooringCleat
        {
            public string Id { get; set; }
            public CleatSide Side { get; set; }
            public Vector2 WorldPosition { get; set; }
            public float ElevationMeters => 1f;
        }

        /// <summary>Through the rope itself. With the 128 frames the wind-back was forgotten at 144 and above, and
        /// the line stayed in his hand without a word.</summary>
        [Test]
        public void ACalmThrow_MakesHerFast_OnEveryScreen([Values(30f, 60f, 144f, 240f)] float hz)
        {
            MooringCleats.Clear();
            CastActionClaim.Reset();
            var boat = new GameObject("Boat");
            var player = new GameObject("Player");
            try
            {
                boat.AddComponent<Rigidbody2D>();
                var mooring = boat.AddComponent<BoatMooring>();
                var rope = player.AddComponent<MooringController>();
                rope.Configure(mooring, player.transform);
                rope.OnControlModeChanged(new ControlModeChanged(ControlMode.OnFoot));
                MooringCleats.Register(new Cleat { Id = "bollard", Side = CleatSide.Shore, WorldPosition = new Vector2(0.5f, 0f) });
                MooringCleats.Register(new Cleat { Id = "bow", Side = CleatSide.Boat, WorldPosition = Now(Recorded(Calm, 60f)).LandingPoint });

                int frames = Mathf.RoundToInt(Calm.End * hz);
                for (int i = 0; i <= frames; i++) rope.Tick(1f / hz, true, Calm.Where(i / hz), true, false, false);
                rope.Tick(1f / hz, false, Calm.Where(Calm.End), true, false, false);

                Assert.IsTrue(mooring.IsMadeFast, "the line never left his hand");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(boat);
                UnityEngine.Object.DestroyImmediate(player);
                MooringCleats.Clear();
                CastActionClaim.Reset();
            }
        }
    }
}
