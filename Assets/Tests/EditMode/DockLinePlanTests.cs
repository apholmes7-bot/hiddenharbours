using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Which fitting goes to which cleat on the dock, and how one person gets round her to put them on.</summary>
    public class DockLinePlanTests
    {
        private sealed class Ashore : IMooringCleat
        {
            public string Id => $"at{WorldPosition.x}";
            public CleatSide Side => CleatSide.Shore;
            public Vector2 WorldPosition { get; set; }
            public float ElevationMeters => 5.35f;
        }

        // St Peters' wharf and the skipper's berth at it: bow west, the dock to starboard.
        private static readonly float[] WharfX = { 185f, 194f, 203f, 209f, 212f, 215.35f, 224.35f, 230.35f, 233.35f };
        private static readonly Vector2 Berth = new Vector2(232.35f, -0.267f);
        private const float Heading = -90f, CapeLength = 12.9f;
        private readonly List<DockLine> _lines = new List<DockLine>();

        private static List<IMooringCleat> Wharf()
        {
            var all = new List<IMooringCleat>();
            foreach (float x in WharfX) all.Add(new Ashore { WorldPosition = new Vector2(x, 3.03f) });
            return all;
        }

        private static BoatDeckDef Cape()
            => AssetDatabase.LoadAssetAtPath<BoatDeckDef>("Assets/_Project/Data/Boats/Decks/CapeIslanderIso.asset");

        private static Vector2[] Fittings(BoatDeckDef deck)
        {
            var at = new Vector2[deck.Cleats.Length];
            for (int i = 0; i < at.Length; i++) at[i] = deck.Cleats[i].PositionMeters;
            return at;
        }

        [Test]
        public void TheCapeAtStPeters_BowPostForward_SternCleatOnTheDockSide_AndTheyDoNotCross()
        {
            BoatDeckDef deck = Cape();
            DockLinePlan.Choose(Fittings(deck), CapeLength, Berth, Heading, 1f, Wharf(), DockLineSettings.Default, _lines);
            Assert.AreEqual(2, _lines.Count);
            Assert.AreEqual("bow_1", deck.Cleats[_lines[0].Fitting].Id);
            Assert.AreEqual("stern_star", deck.Cleats[_lines[1].Fitting].Id, "the fitting on the dock's side");
            Assert.AreEqual(224.35f, _lines[0].Ashore.WorldPosition.x, 0.01f);
            Assert.AreNotSame(_lines[0].Ashore, _lines[1].Ashore, "two cleats, not one");
            Assert.Greater(_lines[1].Ashore.WorldPosition.x, _lines[0].Ashore.WorldPosition.x);
        }

        [Test]
        public void LyingTheOtherWay_TheOtherSternCleatIsUsed()
        {
            BoatDeckDef deck = Cape();
            DockLinePlan.Choose(Fittings(deck), CapeLength, Berth, 90f, -1f, Wharf(), DockLineSettings.Default, _lines);
            Assert.AreEqual(2, _lines.Count);
            Assert.AreEqual("stern_port", deck.Cleats[_lines[1].Fitting].Id);
        }

        [Test]
        public void OneFitting_OneLine_AndNoCleatInReach_None()
        {
            DockLinePlan.Choose(new[] { new Vector2(0f, 2f) }, 5f, Berth, Heading, 1f, Wharf(), DockLineSettings.Default, _lines);
            Assert.AreEqual(1, _lines.Count);
            DockLinePlan.Choose(new[] { new Vector2(0f, 2f) }, 5f, Berth + Vector2.down * 40f, Heading, 1f, Wharf(),
                                DockLineSettings.Default, _lines);
            Assert.AreEqual(0, _lines.Count);
        }

        [Test]
        public void TheBiggest_AlsoHaveASpring()
        {
            var fittings = new[] { new Vector2(2f, 9f), new Vector2(2.5f, 0f), new Vector2(2f, -9f) };
            DockLinePlan.Choose(fittings, 22f, new Vector2(210f, -0.3f), Heading, 1f, Wharf(), DockLineSettings.Default, _lines);
            Assert.AreEqual(3, _lines.Count);
            Assert.AreEqual(DockLineKind.Spring, _lines[2].Kind);
        }

        [Test]
        public void EveryMeasuredDeck_AlongsideAWharf_HasALineFromEachEndItHasAFittingAt()
        {
            int decks = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:BoatDeckDef", new[] { "Assets/_Project/Data" }))
            {
                var deck = AssetDatabase.LoadAssetAtPath<BoatDeckDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (deck.Cleats == null || deck.Cleats.Length == 0) continue;
                decks++;
                Vector2[] at = Fittings(deck);
                float low = float.MaxValue, high = float.MinValue;
                foreach (Vector2 f in at) { low = Mathf.Min(low, f.y); high = Mathf.Max(high, f.y); }
                float length = high - low;
                // A wharf longer than any of them, a cleat every five metres, a metre off her side.
                float side = 0f;
                foreach (Vector2 f in at) side = Mathf.Max(side, Mathf.Abs(f.x));
                var wharf = new List<IMooringCleat>();
                for (float y = -60f; y <= 60f; y += 5f) wharf.Add(new Ashore { WorldPosition = new Vector2(side + 1f, y) });
                DockLinePlan.Choose(at, length, Vector2.zero, 0f, 1f, wharf, DockLineSettings.Default, _lines);
                Assert.GreaterOrEqual(_lines.Count, at.Length > 1 && length > 1f ? 2 : 1, AssetDatabase.GetAssetPath(deck));
            }
            Assert.Greater(decks, 5, "no measured decks were looked at");
        }

        [Test]
        public void TheSkipperWalksTheWashboard_ThrowsTwice_InsideFifteenSeconds()
        {
            BoatDeckDef deck = Cape();
            Vector2[] fittings = Fittings(deck);
            DockLinePlan.Choose(fittings, CapeLength, Berth, Heading, 1f, Wharf(), DockLineSettings.Default, _lines);
            var jobs = new RopeWork.Job[_lines.Count];
            for (int i = 0; i < jobs.Length; i++)
                jobs[i] = new RopeWork.Job(fittings[_lines[i].Fitting],
                                           DockLinePlan.ToLocal(_lines[i].Ashore.WorldPosition, Berth, Heading));
            var work = new RopeWork(deck, new Vector3(0f, 1.35f, 0.74f), jobs, DockLineSettings.Default);

            int caught = 0;
            bool onTheWashboard = false;
            float furthestStep = 0f;
            Vector3 was = work.Stand;
            for (int i = 0; i < 60 * 60 && work.Now != RopeWork.Beat.Done; i++)
            {
                bool lands = work.Tick(1f / 60f);
                furthestStep = Mathf.Max(furthestStep, Vector2.Distance(was, work.Stand));
                was = work.Stand;
                if (work.Now == RopeWork.Beat.Walking && Mathf.Abs(work.Stand.y) < 2f && work.Stand.z > 1.3f)
                    onTheWashboard = true;
                if (work.Now == RopeWork.Beat.Throwing)
                    Assert.Less(Vector2.Distance(work.Stand, fittings[_lines[work.Line].Fitting]), 1.5f,
                                "he throws from beside the fitting the line is on");
                if (lands) caught++;
            }
            Assert.AreEqual(RopeWork.Beat.Done, work.Now);
            Assert.AreEqual(2, caught);
            Assert.IsTrue(onTheWashboard, "he never stood on the washboard amidships");
            Assert.Less(furthestStep, 0.2f, "he walks, he never jumps");
            Debug.Log($"[dock lines] the cape's two lines take {work.TotalSeconds:F1} s");
            Assert.LessOrEqual(work.TotalSeconds, 15f);
        }
    }
}
