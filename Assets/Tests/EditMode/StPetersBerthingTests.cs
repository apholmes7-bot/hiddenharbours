using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The island lobster boat comes onto her berth as a skipper brings her in.</b> Over every harbour move of
    /// her working day (coming home, casting off, between berth and mooring): her heading changes only while she has
    /// way on and never faster than her speed over her turning radius allows; she sheds her way into the berth and
    /// stops on its heading; her track never jumps; and her whole outline keeps a stated margin off the wharf deck,
    /// the dory at the wharf and the arrival berth, at rest and under way. Pure: her day is read off the plan.
    /// </summary>
    public class StPetersBerthingTests
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        private static readonly int[] Seeds = { 0, 1, 4242, 987654321, 12345 };

        /// <summary>Clear water she keeps off the dory while she moves.</summary>
        private const float UnderWayMarginMeters = 0.5f;
        /// <summary>Clear water she keeps off the wharf deck: she lies alongside its south face on her fenders, so the
        /// least gap at rest and under way is the fender gap the arrival berth keeps too.</summary>
        private const float DeckMarginMeters = StPetersBuilder.AlongsideFenderGapMetres;
        /// <summary>Clear water she keeps off the arrival berth (the cape islander moored at the extension's ladder):
        /// her lanes pass south of him in and out, a good two metres off a moored boat.</summary>
        private const float ArrivalBerthMarginMeters = 2f;
        /// <summary>Metres from the berth inside which a pose counts as a harbour move.</summary>
        private const float HarbourRadiusMeters = 30f;
        private const double Step = 0.05;

        private NpcPotDayDef _def;
        private BoatOwnerDef _owner;
        private GameConfig _config;
        private float _length, _halfBeam;

        [SetUp]
        public void SetUp()
        {
            _def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(StPetersLayerRefresh.MoniqueDayPath);
            _owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(StPetersLayerRefresh.MoniqueOwnerPath);
            _config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(_def); Assert.IsNotNull(_owner); Assert.IsNotNull(_config);
            _length = _owner.Boat.LengthMeters;
            _halfBeam = HullPresence.HalfBeamOf(_owner.Boat);
            FishSpeciesRegistry.Reset();
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(FishSpeciesDef)}", new[] { FishFolder }))
            {
                var fish = AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (fish != null) FishSpeciesRegistry.Register(fish);
            }
        }

        [TearDown]
        public void TearDown() => FishSpeciesRegistry.Reset();

        private const string FishFolder = "Assets/_Project/Data/Fish";

        private NpcPotDay Build(int seed, int day) =>
            NpcPotDay.Build(_def, seed, day, _config.SecondsPerDay, _config.DaysPerSeason, _config.StartDayOfYear);

        private HullFootprint Her(in NpcPotBoatPose p) => HullFootprint.FromHeading(p.Position, p.HeadingDegrees, _length, _halfBeam);

        private static HullFootprint Deck()
        {
            Rect deck = StPetersWharf.WholeFootprint();
            return HullFootprint.FromHeading(deck.center, 90f, deck.width, deck.height * 0.5f);
        }

        private static HullFootprint Dory() => HullFootprint.FromHeading(StPetersBuilder.DoryMooredPos,
            StPetersBuilder.DoryMooredHeadingDegrees, StPetersBuilder.DoryLengthMetres, StPetersBuilder.DoryHalfBeamMetres);

        private static HullFootprint ArrivalBerth() => HullFootprint.FromHeading(StPetersBuilder.DockZonePos, 90f,
            StPetersBuilder.ArrivalHullLengthMetres, StPetersBuilder.ArrivalHullHalfBeamMetres);

        private IEnumerable<int> WorkingDays()
        {
            int found = 0;
            for (int day = 0; day < _config.DaysPerSeason * 4 && found < 4; day++)
            {
                if (!NpcPotDay.FishesOn(_def, day, _config.DaysPerSeason, _config.StartDayOfYear)) continue;
                found++;
                yield return day;
            }
            yield return 1114;   // the recorded harbour shot's day
        }

        [Test]
        public void SheIsHelmed_AndLiesOnTheWharfsLine_StemToTheHead()
        {
            Assert.That(_def.HelmsAlongside, Is.True);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(_def.BerthHeadingDegrees, 270f)), Is.LessThan(0.01f),
                        "bow west: she lies on the line of the wharf's faces, stem to its head");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(_def.MooringHeadingDegrees, _def.BerthHeadingDegrees)), Is.LessThan(0.01f),
                        "her mooring lies on her berth's line and heading, so she drops back onto it and runs in off it");
        }

        [Test]
        public void AtRest_SheIsClearOfTheWharf_TheDory_AndTheArrivalBerth()
        {
            var rest = new NpcPotBoatPose(_def.BerthPosition, _def.BerthHeadingDegrees, NpcPotBoatStage.AtBerth, -1, 0f);
            HullFootprint her = Her(rest), dory = Dory();
            float deck = her.SignedGapTo(Deck()), toDory = her.SignedGapTo(dory), arrival = her.SignedGapTo(ArrivalBerth());
            TestContext.WriteLine($"at her berth: {her}; to the deck {deck:0.00} m, to the dory {toDory:0.00} m, " +
                                  $"to the arrival berth {arrival:0.00} m");
            Assert.That(deck, Is.EqualTo(DeckMarginMeters).Within(0.01f), "alongside the wharf's south face on her fenders");
            Assert.That(toDory, Is.GreaterThanOrEqualTo(UnderWayMarginMeters), "clear of the dory");
            Assert.That(arrival, Is.GreaterThanOrEqualTo(ArrivalBerthMarginMeters), "clear of the arrival berth");
            Assert.That(her.SignedGapTo(HullFootprint.FromHeading(_def.MooringPosition, _def.MooringHeadingDegrees, _length, _halfBeam)),
                        Is.GreaterThan(0f), "her berth and her mooring do not overlap");
        }

        [Test]
        public void InHarbour_SheTurnsOnlyWithWayOn_AndKeepsClearOfEverythingAtTheWharf()
        {
            float maxDegPerMeter = Mathf.Rad2Deg / _def.TurningRadiusMeters;
            HullFootprint deck = Deck(), dory = Dory(), arrival = ArrivalBerth();
            float leastDeck = float.MaxValue, leastDory = float.MaxValue, leastArrival = float.MaxValue, fastestTurn = 0f;
            int samples = 0;
            string leastArrivalAt = "";
            foreach (int seed in Seeds)
            foreach (int day in WorkingDays())
            {
                NpcPotDay d = Build(seed, day);
                if (!d.Fishing) continue;
                NpcPotBoatPose was = d.PoseAt(d.ActiveFromSeconds);
                float wasSpeed = 0f;
                for (double t = d.ActiveFromSeconds + Step; t <= d.ActiveUntilSeconds; t += Step)
                {
                    NpcPotBoatPose p = d.PoseAt(t);
                    float speed = d.VelocityAt(t).magnitude;
                    bool harbour = (p.Position - _def.BerthPosition).magnitude < HarbourRadiusMeters
                                   && (was.Position - _def.BerthPosition).magnitude < HarbourRadiusMeters;
                    if (harbour)
                    {
                        samples++;
                        string where = $"seed {seed} day {day} t {t:0.00} ({p.Stage})";
                        float moved = (p.Position - was.Position).magnitude;
                        float top = Mathf.Max(speed, wasSpeed);
                        Assert.That(moved, Is.LessThanOrEqualTo(top * (float)Step + 1e-3f), $"{where}: she jumped {moved:0.000} m");
                        float turned = Mathf.Abs(Mathf.DeltaAngle(was.HeadingDegrees, p.HeadingDegrees));
                        Assert.That(turned, Is.LessThanOrEqualTo(maxDegPerMeter * moved + 0.05f),
                                    $"{where}: turned {turned:0.00} deg over {moved:0.000} m (a pivot)");
                        if (moved > 1e-4f) fastestTurn = Mathf.Max(fastestTurn, turned / (float)Step);
                        HullFootprint her = Her(p);
                        leastDeck = Mathf.Min(leastDeck, her.SignedGapTo(deck));
                        leastDory = Mathf.Min(leastDory, her.SignedGapTo(dory));
                        float a = her.SignedGapTo(arrival);
                        if (a < leastArrival) { leastArrival = a; leastArrivalAt = $"{where} at {p.Position} heading {p.HeadingDegrees:0}"; }
                    }
                    was = p;
                    wasSpeed = speed;
                }
            }
            TestContext.WriteLine($"{samples} harbour samples: least clear water to the deck {leastDeck:0.00} m, the dory " +
                                  $"{leastDory:0.00} m, the arrival berth {leastArrival:0.00} m ({leastArrivalAt}); fastest turn {fastestTurn:0.0} deg/s");
            Assert.That(samples, Is.GreaterThan(1000));
            Assert.That(leastDeck, Is.GreaterThanOrEqualTo(DeckMarginMeters - 1e-3f), "she keeps off the wharf deck");
            Assert.That(leastDory, Is.GreaterThanOrEqualTo(UnderWayMarginMeters), "she keeps off the dory");
            Assert.That(leastArrival, Is.GreaterThanOrEqualTo(ArrivalBerthMarginMeters), "she keeps off the arrival berth");
        }

        [Test]
        public void ComingHome_SheShedsHerWay_AndStopsAtTheBerthOnItsHeading()
        {
            foreach (int seed in Seeds)
            foreach (int day in WorkingDays())
            {
                NpcPotDay d = Build(seed, day);
                if (!d.Fishing) continue;
                foreach (double home in d.TripReturnSeconds)
                {
                    double fast = home - _def.MakeFastSeconds;   // she is stopped at the berth from here
                    string where = $"seed {seed} day {day} home {home:0.0}";
                    NpcPotBoatPose atBerth = d.PoseAt(fast + 0.01);
                    Assert.That((atBerth.Position - _def.BerthPosition).magnitude, Is.LessThan(0.01f), where);
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(atBerth.HeadingDegrees, _def.BerthHeadingDegrees)), Is.LessThan(0.1f), where);
                    Assert.That(d.VelocityAt(fast + 0.01).magnitude, Is.LessThan(1e-3f), $"{where}: stopped once fast");

                    // She comes in on a line angled in toward the face, sheds her way to stop with her stem at her
                    // berth's stem, and swings her stern in about it: her stem holds its point, her middle never
                    // goes faster than her astern speed, and she turns one way only.
                    Assert.That(_def.AlongsideApproachDegrees, Is.GreaterThan(0f), "she comes alongside under way, angled in");
                    Vector2 pivot = NpcPotDay.SwingPivot(_def);
                    NpcPotDay.SwingStart(_def, out Vector2 swingFrom, out float approach);
                    double t = fast - Step;
                    float lastTurn = 0f;
                    // The swing turns her from its first instant: it is over (going back) where she is on her approach heading.
                    for (; t > fast - 60.0 && Mathf.Abs(Mathf.DeltaAngle(d.PoseAt(t).HeadingDegrees, approach)) > 1e-3f; t -= Step)
                    {
                        NpcPotBoatPose s = d.PoseAt(t);
                        Vector2 stem = s.Position + NpcPotDay.Along(s.HeadingDegrees) * _def.AlongsideSwingPivotMeters;
                        Assert.That((stem - pivot).magnitude, Is.LessThan(0.02f), $"{where} t {t:0.00}: her stem left its point in the swing");
                        Assert.That(d.VelocityAt(t).magnitude, Is.LessThanOrEqualTo(_def.AsternSpeed + 1e-3f),
                                    $"{where} t {t:0.00}: swinging in faster than her astern speed");
                        float turn = Mathf.DeltaAngle(_def.BerthHeadingDegrees, s.HeadingDegrees);
                        Assert.That(turn, Is.GreaterThanOrEqualTo(lastTurn - 1e-3f), $"{where} t {t:0.00}: she swung back");
                        lastTurn = turn;
                    }
                    Assert.That((d.PoseAt(t).Position - swingFrom).magnitude, Is.LessThan(0.02f), $"{where}: she stopped at her stem's point");
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(d.PoseAt(t).HeadingDegrees, approach)), Is.LessThan(0.5f), $"{where}: angled in, heading {d.PoseAt(t).HeadingDegrees:0.00} vs {approach:0.00}");

                    // Back along her approach: speed never rises toward the berth over the distance she sheds it in,
                    // and over her straight run she is on her approach line.
                    // (Measured along her track: a path in from her mooring can pass near the berth while it turns.)
                    float last = 0f, along = 0f;
                    Vector2 prev = d.PoseAt(t).Position;
                    for (; t > fast - 60.0; t -= Step)
                    {
                        NpcPotBoatPose p = d.PoseAt(t);
                        along += (p.Position - prev).magnitude;
                        prev = p.Position;
                        if (along > _def.ShedWayMeters - 0.05f) break;
                        float v = d.VelocityAt(t).magnitude;
                        Assert.That(v, Is.GreaterThanOrEqualTo(last - 1e-4f), $"{where} t {t:0.00}: she speeds up toward the berth");
                        last = v;
                        if (along < _def.AlongsideRunMeters - 0.05f)
                            // 0.2: the last sample can be the swing's first centimetre, 0.13 deg round the stem.
                            Assert.That(Mathf.Abs(Mathf.DeltaAngle(p.HeadingDegrees, approach)), Is.LessThan(0.2f),
                                        $"{where} t {t:0.00}: off her approach line on her straight run, heading {p.HeadingDegrees:0.00} vs {approach:0.00}");
                    }
                    Assert.That(last, Is.GreaterThan(0.5f * _def.HarbourSpeed), $"{where}: she came in with way on");
                }
            }
        }

        /// <summary>Fault B (the trailer's take): stopped off the face, she slid 1.5 m sideways into her berth on
        /// a held heading. Coming home in the harbour now, every sideways movement of her middle is her turning about her stem:
        /// it never exceeds her turn rate times the pivot, so she never crabs.</summary>
        [Test]
        public void ComingHome_SheNeverSlidesSideways()
        {
            const float SlideToleranceMetresPerSecond = 0.02f;
            float worst = 0f;
            string worstAt = "";
            foreach (int seed in Seeds)
            foreach (int day in WorkingDays())
            {
                NpcPotDay d = Build(seed, day);
                if (!d.Fishing) continue;
                foreach (double home in d.TripReturnSeconds)
                {
                    double fast = home - _def.MakeFastSeconds;
                    for (double t = fast - 120.0; t < fast; t += Step)
                    {
                        NpcPotBoatPose a = d.PoseAt(t), b = d.PoseAt(t + Step);
                        // In the harbour. (Out on her passage a waypoint's corner is still turned while she runs the
                        // new leg, a separate, older crab: see Cursor.Move.)
                        if ((a.Position - _def.BerthPosition).magnitude > HarbourRadiusMeters) continue;
                        Vector2 v = (b.Position - a.Position) / (float)Step;
                        float sideways = Mathf.Abs(Vector2.Dot(v, NpcPotDay.Starboard(a.HeadingDegrees)));
                        float turning = Mathf.Abs(Mathf.DeltaAngle(a.HeadingDegrees, b.HeadingDegrees)) * Mathf.Deg2Rad / (float)Step;
                        float slide = sideways - turning * _def.AlongsideSwingPivotMeters;
                        if (slide > worst) { worst = slide; worstAt = $"seed {seed} day {day} t {t:0.00} (fast {fast:0.00}, {a.Stage}) at {a.Position} heading {a.HeadingDegrees:0.0} to {b.HeadingDegrees:0.0}, sideways {sideways:0.000} m/s"; }
                    }
                }
            }
            TestContext.WriteLine($"worst sideways slide coming home {worst:0.000} m/s at {worstAt}");
            Assert.That(worst, Is.LessThan(SlideToleranceMetresPerSecond), $"she slid sideways {worst:0.000} m/s at {worstAt}");
        }

        [Test]
        public void HerWake_IsFedWhileSheMoves()
        {
            NpcPotDay d = Build(12345, 1114);
            double home = d.TripReturnSeconds[d.TripReturnSeconds.Length - 1] - _def.MakeFastSeconds;
            for (double t = home - 10.0; t < home - 0.5; t += 0.5)
            {
                Vector2 v = d.VelocityAt(t);
                Vector2 dp = (d.PoseAt(t + 0.01).Position - d.PoseAt(t - 0.01).Position) / 0.02f;
                // She stops once to square up off the face before closing it, so a moment of the last ten seconds is
                // rightly still; wherever she moves, the wake is fed her motion.
                if (dp.magnitude > 0.05f)
                    Assert.That(v.magnitude, Is.GreaterThan(0.05f), $"t {t}: no velocity for her wake while she moves");
                Assert.That((v - dp).magnitude, Is.LessThan(0.05f), $"t {t}: the wake's velocity {v} is not her motion {dp}");
            }
        }
    }
}
