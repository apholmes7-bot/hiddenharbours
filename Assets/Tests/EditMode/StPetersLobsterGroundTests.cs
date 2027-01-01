using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>ST PETERS HAS LOBSTER GROUND</b> (owner, 2026-12-04: "Deepen seabed"). The painted seabed bottomed out at −4 m, so at
    /// a spring low every St Peters water was 1.8 m deep and no lobster pot (3 m at the least) could be set. The game's ask
    /// <c>ground.stp_east_deep</c> lets the open floor east and south-east of the island fall away into a shelf, mostly 5 to 8 m
    /// deep with a few holes and rises, never under 12 m. This fixture pins:
    /// <list type="number">
    /// <item>the shelf holds a dozen pots or more, legal at the spring low, in the named lobster ground east of the island, and
    /// 20,000 m² or more in all; most of it is mid-depth, the holes are few, and it falls gently; the fisher's pot line off the
    /// south ground is legal;</item>
    /// <item>the first week's ground did not move: the harbour, the slip, the approach, the pocket, the beaches, the flats and the
    /// crossing read what they read on main, and the ask only ever lowered cells that stood at or under the old floor;</item>
    /// <item>every seam keeps the 4 m floor: nothing moved near the region's edges or the east door;</item>
    /// <item>the ask is a pure function of the ground: the same twice, never raising, never touching the shore, the held circle,
    /// the fairway or anything outside its window, its sector or its offshore limit, its distances exact.</item>
    /// </list>
    /// </summary>
    public class StPetersLobsterGroundTests
    {
        const string AskId = "ground.stp_east_deep";
        const string LobsterTrapPath = "Assets/_Project/Data/Traps/LobsterTrap.asset";

        /// <summary>The lobster ground east of the island, the pots' water: x west, y south, width, height (world metres).</summary>
        public static readonly Rect LobsterGround = new Rect(260f, -150f, 90f, 300f);

        /// <summary>A pot's room on the ground: no two pots of the count closer than this (m).</summary>
        const float PotSpacingMetres = 15f;

        /// <summary>The owner's floor for the ground: at least a dozen pots.</summary>
        const int MinimumPots = 12;

        /// <summary>How near a region edge or the east door no cell may move (m): the seams keep the 4 m floor.</summary>
        const float SeamMarginMetres = 15f;

        /// <summary>A re-encode of the same metres at the new range rounds within half a code of either range (m).</summary>
        const float SameGround = 1e-3f;

        /// <summary>The owner's floor for the whole shelf's pot-legal water at the spring low (m²).</summary>
        const int MinimumLegalSquareMetres = 20000;

        /// <summary>Mid-depth: a bed no deeper than this (m), 5 to 8 m of water at mean tide. Most of the lobster ground is.</summary>
        const float MidBedDeepest = -8f;
        const float MidShare = 0.6f;

        /// <summary>A hole: a bed deeper than this (m). The shelf has a few, never a floor of them.</summary>
        const float HoleBed = -9f;
        const float HoleShare = 0.1f;

        /// <summary>
        /// The deepened floor's slope (m per m): its median where the bed crosses the pot depth (within
        /// <see cref="PotDepthBand"/>), and its 99th percentile over every deepened cell. A shelf, not a wall: the 3.6 m
        /// step this ask replaced read 0.17 and 1.3, and drew a pale line along its rim at the spring low.
        /// </summary>
        const double GentleRimSlope = 0.12;
        const double GentleSlope99 = 1.0;
        const double PotDepthBand = 0.25;

        /// <summary>
        /// An island fisher's string of pots off the south ground (StpLandryMoniquePotDay): the first, the step south, the
        /// count, and how far each day's set may lie further along the string.
        /// </summary>
        static readonly Vector2 FisherFirstPot = new Vector2(261f, -42f);
        const float FisherPotStepMetres = 14f;
        const int FisherPots = 6;
        const float FisherDailyShiftMetres = 3f;

        // Main's ground before the deep (e963395d), read from the committed R16 map at texel centres outside Unity.
        static readonly (string Name, float X, float Y, float Elevation)[] MainGround =
        {
            ("berth slip", 200.25f, 0.25f, -2.769757f),
            ("berth slip mid", 215.25f, 0.25f, -4.000000f),
            ("berth seaward", 230.25f, -0.25f, -4.000000f),
            ("approach cut", 245.25f, 0.25f, -4.000000f),
            ("approach mouth", 254.75f, 0.25f, -4.000000f),
            // The dory's pocket moved with the wharf head to the extension (2026-12-19); its old site went back to
            // the ground without it (-1.02 m there now).
            ("pocket north of the wharf head", 234.25f, 8.25f, -4.000000f),
            ("east door", 364.25f, 40.25f, -4.000000f),
            ("west door", -356.25f, 150.25f, -4.000000f),
            ("crossing bar", -200.25f, 0.25f, 0.878981f),
            ("bar flank", -150.25f, 25.25f, -3.808835f),
            ("flats sill east gap", 63.75f, -77.75f, -1.988006f),
            ("flats sill west gap", -51.75f, -28.75f, -2.449195f),
            ("shore south 1", 59.75f, -130.25f, -3.848142f),
            ("shore south 4", 19.75f, -110.25f, -1.898161f),
            ("shore south 7", 79.75f, -110.25f, -1.310994f),
            ("shore south 10", 139.75f, -110.25f, -1.940887f),
            ("shore south 12", 179.75f, -110.25f, -3.878904f),
            ("shore south 16", 19.75f, -90.25f, -0.839551f),
            ("shore south 19", 79.75f, -90.25f, -0.895216f),
            ("shore south 22", 139.75f, -90.25f, -0.975540f),
            ("shore south 25", 199.75f, -90.25f, -3.878904f),
            ("shore south 29", -0.25f, -70.25f, 0.372137f),
            ("shore south 32", 59.75f, -70.25f, 1.505943f),
            ("shore south 35", 139.75f, -70.25f, -0.504829f),
            ("shore south 38", 199.75f, -70.25f, -1.813199f),
            ("shore west 41", -40.25f, -50.25f, -0.387884f),
            ("shore east 44", 199.75f, -50.25f, -2.073213f),
            ("shore west 47", -60.25f, -30.25f, -1.023636f),
            ("shore east 49", 179.75f, -30.25f, 1.575769f),
            ("shore west 50", -100.25f, -10.25f, -0.439643f),
            ("shore east 53", 199.75f, -10.25f, -1.927703f),
            // Dredged with the lane south of the wharf (2026-12-19, "we can change seabed as needed"): was -2.858137 m.
            ("shore east 55", 239.75f, -10.25f, -4.000000f),
            ("shore west 56", -100.25f, 9.75f, -0.327337f),
            ("shore east 60", 219.75f, 9.75f, -1.195758f),
            ("shore east 61", 239.75f, 9.75f, -1.973846f),
            ("shore west 64", -60.25f, 29.75f, -0.514351f),
            ("shore east 67", 239.75f, 29.75f, -3.164050f),
            ("shore west 70", -60.25f, 49.75f, -1.020951f),
            ("shore east 72", 219.75f, 49.75f, -1.723354f),
            ("shore north 76", -40.25f, 69.75f, -0.884474f),
            ("shore north 79", 19.75f, 69.75f, 2.656840f),
            ("shore north 82", 99.75f, 69.75f, 0.139467f),
            ("shore north 85", 159.75f, 69.75f, -1.186725f),
            ("shore north 88", 219.75f, 69.75f, -0.822461f),
            ("shore north 89", 239.75f, 69.75f, -2.334203f),
            ("shore north 94", -20.25f, 89.75f, -0.369329f),
            ("shore north 97", 39.75f, 89.75f, -0.853956f),
            ("shore north 100", 99.75f, 89.75f, -0.579782f),
            ("shore north 103", 159.75f, 89.75f, -1.845914f),
            ("shore north 105", 239.75f, 89.75f, -2.909407f),
            ("shore north 109", -20.25f, 109.75f, -0.748974f),
            ("shore north 112", 39.75f, 109.75f, -1.359091f),
            ("shore north 115", 99.75f, 109.75f, -2.029023f),
            ("shore north 118", 159.75f, 109.75f, -1.875456f),
            ("shore north 120", 199.75f, 109.75f, -3.786374f),
            ("shore north 124", -0.25f, 129.75f, -2.519997f),
            ("shore north 127", 59.75f, 129.75f, -3.201160f),
            ("shore north 130", 119.75f, 129.75f, -2.195041f),
            ("shore north 133", 179.75f, 129.75f, -3.186023f),
            ("shore north 136", 19.75f, 149.75f, -3.510979f),
            ("shore north 139", 79.75f, 149.75f, -3.655512f),
        };

        private PaintedHeightMap _map;
        private float _springLow, _minSoak;

        [OneTimeSetUp]
        public void Load()
        {
            _map = StPetersTerrainPlan.LoadSeabed();
            Assert.IsNotNull(_map.Field, "the seabed map does not decode");
            _springLow = StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude;
            var trap = AssetDatabase.LoadAssetAtPath<TrapDef>(LobsterTrapPath);
            Assert.IsNotNull(trap, "no lobster trap at " + LobsterTrapPath);
            _minSoak = trap.MinSoakDepthMeters;
        }

        bool PotLegalAtSpringLow(Vector2 p) => TrapPlacement.IsDeepEnough(_springLow - _map.Field.ElevationAt(p), _minSoak);

        // ---- 1: the lobster ground -----------------------------------------------------------------------------------------

        [Test]
        public void TheLobsterGround_HoldsADozenPots_LegalAtTheSpringLow()
        {
            Assert.AreEqual(3f, _minSoak, "the lobster pot's minimum depth is the owner's 3 m and is never lowered for the ground");
            var pots = new List<Vector2>();
            int legalSquareMetres = 0;
            for (float y = LobsterGround.yMin + 0.5f; y < LobsterGround.yMax; y += 1f)
            for (float x = LobsterGround.xMin + 0.5f; x < LobsterGround.xMax; x += 1f)
            {
                var p = new Vector2(x, y);
                if (!PotLegalAtSpringLow(p)) continue;
                legalSquareMetres++;
                if (pots.All(q => (q - p).sqrMagnitude >= PotSpacingMetres * PotSpacingMetres)) pots.Add(p);
            }
            TestContext.WriteLine($"lobster ground {LobsterGround}: {legalSquareMetres} m² pot-legal at the spring low ({_springLow} m), " +
                                  $"{pots.Count} pots {PotSpacingMetres} m apart; the first at {pots.FirstOrDefault()}");
            Assert.GreaterOrEqual(pots.Count, MinimumPots,
                $"the lobster ground holds {pots.Count} pots {PotSpacingMetres} m apart with {_minSoak} m of water at the spring low");
        }

        [Test]
        public void TheShelf_IsMostlyMidDepth_WithAFewHoles_AndNoDeeperThanItsFloor()
        {
            var ask = Ask();
            int legal = 0, mid = 0, moved = 0, holes = 0;
            float deepest = float.PositiveInfinity;
            for (float y = ask.WindowMin.y + 0.5f; y < ask.WindowMax.y; y += 1f)
            for (float x = ask.WindowMin.x + 0.5f; x < ask.WindowMax.x; x += 1f)
            {
                var p = new Vector2(x, y);
                float bed = _map.Field.ElevationAt(p);
                deepest = Mathf.Min(deepest, bed);
                if (bed < StPetersBuilder.DeepHarbourElevation - SameGround) moved++;
                if (bed < HoleBed) holes++;
                if (!PotLegalAtSpringLow(p)) continue;
                legal++;
                if (bed >= MidBedDeepest) mid++;
            }
            TestContext.WriteLine($"{AskId}: {moved} m² deepened, {legal} m² pot-legal at the spring low, {mid} of them on a bed no deeper than " +
                                  $"{MidBedDeepest} m, {holes} m² deeper than {HoleBed} m; the deepest {deepest:0.00} m");
            Assert.GreaterOrEqual(legal, MinimumLegalSquareMetres, "the shelf's pot-legal water at the spring low");
            Assert.GreaterOrEqual(mid, MidShare * legal, $"most of the lobster ground is mid-depth (a bed no deeper than {MidBedDeepest} m)");
            Assert.Greater(holes, 0, $"the shelf has a few holes deeper than {HoleBed} m");
            Assert.LessOrEqual(holes, HoleShare * moved, "the holes are a few, not a floor");
            Assert.GreaterOrEqual(deepest, ask.DeepFloor - SameGround, "the shelf never goes under its floor");
            Assert.LessOrEqual(_map.MinElevation, ask.DeepFloor, "the map's range reaches the shelf's floor");
        }

        [Test]
        public void TheShelf_FallsGently()
        {
            var plan = StPetersTerrainPlan.LoadPlan();
            var imp = StPetersTerrainPlan.Import(plan);
            var rec = imp.Asks.Single(a => a.Id == AskId);
            var g = imp.Grid;
            double potBed = _springLow - _minSoak;
            var slopes = new List<double>();
            var rim = new List<double>();
            foreach (int i in rec.Changed)
            {
                int r = i / g.W, c = i % g.W;
                if (r == 0 || c == 0 || r == g.H - 1 || c == g.W - 1) continue;
                double sx = (imp.E[i + 1] - imp.E[i - 1]) / (2 * g.Mpp), sy = (imp.E[i + g.W] - imp.E[i - g.W]) / (2 * g.Mpp);
                double slope = Math.Sqrt(sx * sx + sy * sy);
                slopes.Add(slope);
                if (Math.Abs(imp.E[i] - potBed) < PotDepthBand) rim.Add(slope);
            }
            slopes.Sort();
            rim.Sort();
            Assert.IsNotEmpty(rim, "the shelf crosses the pot depth somewhere");
            double p99 = slopes[(int)(0.99 * (slopes.Count - 1))], rimMedian = rim[rim.Count / 2];
            TestContext.WriteLine($"{AskId}: slope over {slopes.Count} deepened cells, median {slopes[slopes.Count / 2]:0.000}, 99th percentile {p99:0.000}, " +
                                  $"steepest {slopes[slopes.Count - 1]:0.000}; median {rimMedian:0.000} over {rim.Count} cells where the bed crosses {potBed:0.00} m");
            Assert.LessOrEqual(rimMedian, GentleRimSlope, "the shelf falls gently through the pot depth: no rim where pot ground begins");
            Assert.LessOrEqual(p99, GentleSlope99, "the shelf falls gently: no wall anywhere it deepened");
        }

        [Test]
        public void TheSouthGround_ReachesTheFisherPotLine()
        {
            for (int k = 0; k < FisherPots; k++)
            for (float shift = 0f; shift <= FisherDailyShiftMetres; shift += 0.5f)
            {
                var p = FisherFirstPot + new Vector2(0f, -(k * FisherPotStepMetres + shift));
                Assert.IsTrue(PotLegalAtSpringLow(p), $"pot {k} at {p} has {_springLow - _map.Field.ElevationAt(p):0.00} m of water at the spring low");
            }
        }

        // ---- 2: the first week's ground stands as it was -------------------------------------------------------------------

        [Test]
        public void TheHarbour_TheBeaches_TheFlats_AndTheCrossing_ReadWhatTheyReadOnMain()
        {
            var off = new List<string>();
            foreach (var (name, x, y, was) in MainGround)
            {
                float now = _map.Field.ElevationAt(new Vector2(x, y));
                if (Mathf.Abs(now - was) > SameGround) off.Add($"{name} ({x}, {y}): {was:0.000} m on main, {now:0.000} m now");
            }
            Assert.IsEmpty(off, "the deep moved ground the first week stands on:\n  " + string.Join("\n  ", off));
        }

        [Test]
        public void TheAsk_OnlyEverLoweredTheOpenFloor()
        {
            var plan = StPetersTerrainPlan.LoadPlan();
            var imp = StPetersTerrainPlan.Import(plan);
            var rec = imp.Asks.Single(a => a.Id == AskId);
            var ask = Ask();
            Assert.Greater(rec.Changed.Length, 0, "the deep changed nothing");
            int raised = 0, wasShore = 0;
            for (int j = 0; j < rec.Changed.Length; j++)
            {
                if (rec.Before[j] > ask.Level) wasShore++;
                if (imp.E[rec.Changed[j]] >= rec.Before[j]) raised++;
            }
            TestContext.WriteLine($"{AskId}: {rec.Changed.Length} cells lowered, by up to {rec.MaxCut:0.00} m; {rec.Held} held in the circle");
            Assert.AreEqual(0, wasShore, "the deep lowered ground that stood above the old floor (a shore, a flat, the harbour's banks)");
            Assert.AreEqual(0, raised, "the deep raised ground");
        }

        // ---- 3: the seams --------------------------------------------------------------------------------------------------

        [Test]
        public void EverySeam_KeepsTheFourMetreFloor()
        {
            var plan = StPetersTerrainPlan.LoadPlan();
            var imp = StPetersTerrainPlan.Import(plan);
            var rec = imp.Asks.Single(a => a.Id == AskId);
            var g = imp.Grid;
            double x0 = g.X0, x1 = g.X0 + g.W * g.Mpp, y1 = g.Y1, y0 = g.Y1 - g.H * g.Mpp;
            var door = (Vector2)StPetersBuilder.ToEastWaterPassagePos;
            double edgeKeep = plan.Keep.EdgeBuffer + plan.Keep.EdgeFeather;
            Assert.GreaterOrEqual(edgeKeep, SeamMarginMetres, "the plan's edge keep is at least the seam margin");
            int nearEdge = 0, nearDoor = 0;
            foreach (int i in rec.Changed)
            {
                double x = g.XG(i % g.W), y = g.YG(i / g.W);
                if (x - x0 < edgeKeep || x1 - x < edgeKeep || y - y0 < edgeKeep || y1 - y < edgeKeep) nearEdge++;
                if (Vector2.Distance(new Vector2((float)x, (float)y), door) < SeamMarginMetres) nearDoor++;
            }
            Assert.AreEqual(0, nearEdge, $"the deep moved {nearEdge} cells within {edgeKeep} m of the region's edge (the plan's edge keep)");
            Assert.AreEqual(0, nearDoor, $"the deep moved {nearDoor} cells within {SeamMarginMetres} m of the east door");
            foreach (var p in new[] { (Vector2)StPetersBuilder.ToEastWaterPassagePos, (Vector2)StPetersBuilder.ToWestWaterPassagePos })
                Assert.AreEqual(StPetersBuilder.DeepHarbourElevation, _map.Field.ElevationAt(p), SameGround, $"the door at {p} stands on the 4 m floor");
        }

        [Test]
        public void TheEntranceFairway_IsHeld_AsWideAsTheArrivalRouteKeeps()
        {
            var plan = StPetersTerrainPlan.LoadPlan();
            var ask = Ask();
            var entrance = StPetersNavMarks.Entrance;
            // The deep holds the fairway the ground was shaped round: the entrance as it ran to the landing's head before
            // the arrival berth moved onto the wharf extension. Moving the hold with the entrance would release the shelf
            // over the old route and shoal it by metres, so the hold stays on it, and the moved entrance's own legs are
            // proved deep on the painted ground below.
            Vector2[] heldFairway = { new Vector2(340f, 40f), new Vector2(262f, 26f), new Vector2(255f, 0f), new Vector2(211f, -0.26654786f) };
            Assert.AreEqual(heldFairway.Length, ask.Line.Length, "the deep holds the ground's fairway");
            for (int j = 0; j < ask.Line.Length; j++)
                Assert.AreEqual(0f, Vector2.Distance(heldFairway[j], ask.Line[j]), 1e-4f, $"the held fairway's point {j}");
            Assert.AreEqual(heldFairway[0], entrance.Waypoints[0], "the entrance starts where the held fairway does");
            var seabed = UnityEditor.AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(StPetersTerrainPlan.SeabedPath);
            float floor = StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude
                          - StPetersBuilder.ArrivalHullDraughtMetres - StPetersBuilder.BerthUnderKeelClearance;
            float shoalest = float.MinValue; Vector2 shoalAt = default;
            for (int j = 0; j + 1 < entrance.Waypoints.Length; j++)
            {
                Vector2 a = entrance.Waypoints[j], b = entrance.Waypoints[j + 1];
                int n = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.5f);
                for (int k = 0; k <= n; k++)
                {
                    Vector2 p = Vector2.Lerp(a, b, k / (float)n);
                    float z = seabed.Field.ElevationAt(p);
                    if (z > shoalest) { shoalest = z; shoalAt = p; }
                }
            }
            TestContext.WriteLine($"the entrance's shoalest bed {shoalest:0.00} m at {shoalAt}; the arrival hull needs {floor:0.00} m");
            Assert.That(shoalest, Is.LessThanOrEqualTo(floor + 1e-3f), $"the moved entrance runs in water deep enough at {shoalAt}");
            float keep = entrance.HalfWidthMetres + plan.Keep.EntranceExtra + plan.Keep.EntranceFeather;
            Assert.GreaterOrEqual(ask.DeepHoldHalfWidth, keep, "the deep holds the whole arrival route the plan keeps");

            var imp = StPetersTerrainPlan.Import(plan);
            var rec = imp.Asks.Single(a => a.Id == AskId);
            var line = ask.Line.Select(p => new PlanPoint(p.x, p.y)).ToArray();
            int inside = 0;
            foreach (int i in rec.Changed)
                if (GroundFileImport.DistanceToPolyline(line, imp.Grid.XG(i % imp.Grid.W), imp.Grid.YG(i / imp.Grid.W)) <= keep) inside++;
            Assert.AreEqual(0, inside, $"the deep moved {inside} cells inside the arrival route ({keep} m of the entrance)");
        }

        // ---- 4: the rule, on made-up ground --------------------------------------------------------------------------------

        [Test]
        public void TheRule_HoldsItsFairway()
        {
            var ask = DeepAsk();
            ask.Line = new[] { new PlanPoint(30, 10), new PlanPoint(60, 50) };
            ask.DeepHoldHalfWidth = 4;
            var a = Import(Island, ask);
            var g = a.Grid;
            int lowered = 0;
            for (int i = 0; i < g.Count; i++)
            {
                double x = g.XG(i % g.W), y = g.YG(i / g.W);
                if (GroundFileImport.DistanceToPolyline(ask.Line, x, y) <= 4) Assert.AreEqual(a.Base[i], a.E[i], $"the fairway moved at ({x}, {y})");
                if (a.E[i] < a.Base[i]) lowered++;
            }
            Assert.Greater(lowered, 0, "the deep lowered nothing beside its fairway");
            Assert.AreEqual(5.0, GroundFileImport.DistanceToPolyline(new[] { new PlanPoint(0, 0), new PlanPoint(10, 0) }, 13, 4), 1e-12, "past a segment's end the distance is to the end");
            Assert.AreEqual(3.0, GroundFileImport.DistanceToPolyline(new[] { new PlanPoint(0, 0), new PlanPoint(10, 0) }, 6, -3), 1e-12, "beside a segment the distance is square to it");
        }

        static GroundFileImport.Ask DeepAsk() => new GroundFileImport.Ask
        {
            Id = "ground.test_deep", Source = GroundAskSource.Game, Kind = GroundAskKind.OffshoreDeep,
            WinX0 = 2, WinY0 = 2, WinX1 = 78, WinY1 = 58, Level = -3.99, CentreX = 70, CentreY = 30, Reach = 5,
            DeepFloor = -12, DeepShelf = 9, DeepFrom = 4, DeepEFold = 3, DeepOnset = 2, DeepWander = 2, DeepWanderLambda = 15, Seed = 77,
            DeepReliefAmp = 0.5, DeepReliefLambda = 20, DeepHoldWander = 2, DeepHoldLambda = 10,
            DeepBankMin = 0.5, DeepBankMax = 1, DeepBankLambda = 10, DeepBankRamp = 1, DeepEdgeIn = 1, DeepEdgeBank = 2, DeepEdgeLambda = 10, DeepEdgeRamp = 1, DeepBlend = 0.5,
        };

        static GroundFileImport.Result Import(Func<int, int, double> ground, GroundFileImport.Ask ask)
        {
            const int W = 80, H = 60;
            var codes = new ushort[W * H];
            for (int r = 0; r < H; r++) for (int c = 0; c < W; c++)
                codes[r * W + c] = (ushort)Math.Round((ground(r, c) + 13.0) / 25.0 * 65535.0);
            var b = new GroundFileImport.BaseMap { Width = W, Height = H, Lo = -13, Hi = 12, X0 = 0, Y0 = 0, X1 = W, Y1 = H, Codes = codes };
            b.PixelsSha256 = GroundFileImport.Sha256BigEndian(codes);
            return GroundFileImport.Run(b, new List<GroundFileImport.Ask> { ask }, -2.2, -13f, 12f);
        }

        // An island in the west third, a flat sea floor at -4 m elsewhere.
        static double Island(int r, int c) => c < 20 ? 2.0 : -4.0;

        [Test]
        public void TheRule_IsPure_NeverRaises_AndKeepsTheShoreTheCircleAndTheWindow()
        {
            var a = Import(Island, DeepAsk());
            var b = Import(Island, DeepAsk());
            Assert.AreEqual(a.CodesSha256, b.CodesSha256, "two imports of the same ground and ask differ");
            CollectionAssert.AreEqual(a.E, b.E, "two imports of the same ground and ask differ");

            var g = a.Grid;
            int lowered = 0;
            for (int i = 0; i < g.Count; i++)
            {
                int r = i / g.W, c = i % g.W;
                double x = g.XG(c), y = g.YG(r), before = a.Base[i];
                Assert.LessOrEqual(a.E[i], before, $"raised at ({x}, {y})");
                if (before > -3.99) Assert.AreEqual(before, a.E[i], $"the shore moved at ({x}, {y})");
                if (Math.Sqrt((x - 70) * (x - 70) + (y - 30) * (y - 30)) <= 5) Assert.AreEqual(before, a.E[i], $"the held circle moved at ({x}, {y})");
                if (x <= 2 || x >= 78 || y <= 2 || y >= 58) Assert.AreEqual(before, a.E[i], $"outside the window moved at ({x}, {y})");
                Assert.GreaterOrEqual(a.E[i], -12.0, $"below the floor at ({x}, {y})");
                if (a.E[i] < before) lowered++;
            }
            Assert.Greater(lowered, 0, "the deep lowered nothing");
            Assert.AreEqual(lowered, a.Asks[0].Cells, "the record counts the cells it lowered");
            Assert.LessOrEqual(a.E[g.RowOf(30) * g.W + g.ColOf(45)], -11.9, "far from the shore and the edges the floor is reached");
        }

        [Test]
        public void TheRule_KeepsToItsSectorAndItsOffshoreLimit()
        {
            var ask = DeepAsk();
            ask.DeepSectorX = 30; ask.DeepSectorY = 30; ask.DeepSectorBearing = 0; ask.DeepSectorNone = 0; ask.DeepSectorFull = 0.5;
            ask.DeepOuterReach = 30; ask.DeepOuterFade = 5;
            var a = Import(Island, ask);
            var g = a.Grid;
            int lowered = 0;
            for (int i = 0; i < g.Count; i++)
            {
                double x = g.XG(i % g.W), y = g.YG(i / g.W);
                if (x <= 30) Assert.AreEqual(a.Base[i], a.E[i], $"behind the sector's bearing moved at ({x}, {y})");
                if (x - 19.5 >= 30) Assert.AreEqual(a.Base[i], a.E[i], $"past the offshore limit moved at ({x}, {y})");
                if (a.E[i] < a.Base[i]) lowered++;
            }
            Assert.Greater(lowered, 0, "the deep lowered nothing inside its sector and limit");
        }

        [Test]
        public void TheDistanceToTheShore_IsExact()
        {
            var g = new TerrainPlanGrid(23, 17, 0.5, -3.0, 4.0);
            var e = new double[g.Count];
            var rng = new System.Random(5);
            for (int i = 0; i < e.Length; i++) e[i] = rng.NextDouble() < 0.06 ? 1.0 : -4.0;
            var d = GroundFileImport.DistanceToShore(e, g, -3.99);
            for (int i = 0; i < e.Length; i++)
            {
                double best = double.PositiveInfinity;
                for (int j = 0; j < e.Length; j++)
                {
                    if (!(e[j] > -3.99)) continue;
                    double dx = (i % g.W - j % g.W) * g.Mpp, dy = (i / g.W - j / g.W) * g.Mpp;
                    best = Math.Min(best, Math.Sqrt(dx * dx + dy * dy));
                }
                Assert.AreEqual(best, d[i], 1e-9, $"cell {i}");
            }
            var none = GroundFileImport.DistanceToShore(new double[g.Count].Select(_ => -4.0).ToArray(), g, -3.99);
            Assert.IsTrue(none.All(double.IsPositiveInfinity), "a sea with no shore is infinitely far from it");
        }

        [Test]
        public void TheRule_RefusesAFloorAboveItsLevel()
        {
            var ask = DeepAsk();
            ask.DeepFloor = -2;
            var ex = Assert.Throws<InvalidDataException>(() => Import(Island, ask));
            StringAssert.Contains("floor must lie under its level", ex.Message);
        }

        static GroundAskDef Ask()
        {
            var plan = StPetersTerrainPlan.LoadPlan();
            var d = plan.Ground.Asks.SingleOrDefault(a => a != null && a.Id == AskId);
            Assert.IsNotNull(d, AskId + " is not on the ground file");
            Assert.AreEqual(GroundAskKind.OffshoreDeep, d.Kind);
            return d;
        }
    }
}
