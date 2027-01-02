using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>A boat on more than one line: one and she swings, two and she lies still, at every tide.</summary>
    public class SeveralDockLinesPlayTests
    {
        private sealed class Sea : IEnvironmentService
        {
            public Vector2 Wind;
            public float Level;
            public int WorldSeed => 7;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(Wind, Vector2.zero, Level, SeaState.Calm, 1f, 0f);
            public float TideHeightAt(double t) => Level;
            public float WaterLevelAt(double t) => Level;
        }

        private sealed class Cleat : IMooringCleat
        {
            public Transform Boat;
            public Vector2 At;
            public Sea Water;
            public float Height;
            public string Id { get; set; }
            public CleatSide Side => Boat != null || Id.StartsWith("boat") ? CleatSide.Boat : CleatSide.Shore;
            public Vector2 WorldPosition => Boat != null ? (Vector2)Boat.position + At : At;
            public float ElevationMeters => Water != null ? Water.Level + Height : Height;
        }

        private const float High = 2.2f, Low = -2.2f;
        private readonly List<Object> _made = new List<Object>();
        private Sea _sea;
        private BoatMooring _mooring;
        private Transform _boat;
        private Cleat _bow, _stern, _west, _east;
        private float _timeScale;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            MooringCleats.Clear();
            _timeScale = Time.timeScale;
            _sea = new Sea { Level = High };
            GameServices.Environment = _sea;

            var go = new GameObject("Boat");
            _made.Add(go);
            var boat = go.AddComponent<BoatController>();
            var hull = ScriptableObject.CreateInstance<BoatHullDef>();
            _made.Add(hull);
            hull.Id = "boat.dock_lines_test";
            hull.MassKg = 400f;
            hull.ForwardDrag = 60f;
            hull.LateralDrag = 200f;
            hull.WindExposure = 30f;
            hull.DraughtMeters = 0.35f;
            boat.SetHull(hull);
            boat.enabled = false;
            _boat = go.transform;
            _mooring = go.GetComponent<BoatMooring>();
            _bow = new Cleat { Id = "boat.bow", Boat = _boat, At = new Vector2(-4f, 0f), Water = _sea, Height = 0.6f };
            _stern = new Cleat { Id = "boat.stern", Boat = _boat, At = new Vector2(4f, 0f), Water = _sea, Height = 0.6f };
            _west = new Cleat { Id = "wharf.west", At = new Vector2(-6f, 3f), Height = 5.35f };
            _east = new Cleat { Id = "wharf.east", At = new Vector2(6f, 3f), Height = 5.35f };
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _timeScale;
            foreach (Object o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            MooringCleats.Clear();
            EventBus.Clear<MooringLineChanged>();
            GameServices.Reset();
        }

        private void TieBoth()
        {
            Assert.IsTrue(_mooring.AddLine(_bow, _west, 6f));
            Assert.IsTrue(_mooring.AddLine(_stern, _east, 6f));
            _mooring.LieAt(_boat.position);
            _mooring.EaseForTheTide(Low);
        }

        private static IEnumerator Run(float seconds)
        {
            Time.timeScale = 8f;
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator OnOneLineSheSwings_OnTwoSheLiesStill_ThroughAWholeFall()
        {
            _sea.Wind = new Vector2(8f, -6f);
            Assert.IsTrue(_mooring.MakeFast(_bow, _west, 9f));
            yield return Run(30f);
            Assert.Greater(((Vector2)_boat.position).magnitude, 1f, "on her one line the wind never moved her");

            _mooring.CastOff();
            _boat.position = Vector3.zero;
            _boat.GetComponent<Rigidbody2D>().position = Vector2.zero;
            _boat.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            TieBoth();
            Assert.AreEqual(2, _mooring.LineCount);
            Assert.IsTrue(_mooring.LiesStill);
            for (int i = 0; i <= 10; i++)
            {
                _sea.Level = Mathf.Lerp(High, Low, i / 10f);
                yield return Run(4f);
                Assert.Less(((Vector2)_boat.position).magnitude, 0.5f, $"she left her place at {_sea.Level:F1} m");
            }
            Assert.AreEqual(2, _mooring.LineCount, "the falling tide took a line off her");
            Assert.Less(_mooring.LineLoad01(0), 1.01f);
            Assert.Less(_mooring.LineLoad01(1), 1.01f);
        }

        [UnityTest]
        public IEnumerator HauledInOnHerLines_SheGoesToHerPlace_AndNeverAtARun()
        {
            Assert.IsTrue(_mooring.AddLine(_bow, _west, 8f));
            Assert.IsTrue(_mooring.AddLine(_stern, _east, 8f));
            _boat.GetComponent<Rigidbody2D>().rotation = 12f;
            _mooring.LieAt(new Vector2(0f, 1f), 0f);
            _mooring.EaseForTheTide(Low);
            float was = _boat.position.y, fastest = 0f;
            for (int i = 0; i < 400; i++)
            {
                yield return new WaitForFixedUpdate();
                float y = _boat.GetComponent<Rigidbody2D>().position.y;
                fastest = Mathf.Max(fastest, (y - was) / Time.fixedDeltaTime);
                was = y;
            }
            Assert.Greater(was, 0.7f, "the lines never brought her in");
            Assert.Less(fastest, 1f, "she was snatched in");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(_boat.GetComponent<Rigidbody2D>().rotation, 0f)), 1f,
                        "two lines left her lying crooked");
            Assert.AreEqual(2, _mooring.LineCount);
        }

        [Test]
        public void LettingOneGo_LeavesTheOther_AndCastingOffLetsGoOfAll()
        {
            TieBoth();
            Assert.IsTrue(_mooring.LetGo(_bow));
            Assert.AreEqual(1, _mooring.LineCount);
            Assert.IsTrue(_mooring.IsMadeFast);
            Assert.AreSame(_stern, _mooring.LineBoatCleat(0), "the stern line holds her now");
            Assert.IsFalse(_mooring.LiesStill);

            Assert.IsTrue(_mooring.AddLine(_bow, _west, 6f));
            Assert.AreEqual(2, _mooring.LineCount);
            Assert.IsTrue(_mooring.CastOff());
            Assert.AreEqual(0, _mooring.LineCount);
            Assert.IsFalse(_mooring.IsMadeFast, "a line was left on her, and she could not leave");
        }

        [Test]
        public void TheSameLineTwice_AndALineBetweenTwoShoreCleats_AreRefused()
        {
            TieBoth();
            Assert.IsFalse(_mooring.AddLine(_bow, _west, 6f));
            Assert.IsFalse(_mooring.AddLine(_west, _east, 6f));
            Assert.AreEqual(2, _mooring.LineCount);
        }
    }
}
