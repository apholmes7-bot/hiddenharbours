using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The wharf extension and the moved berths.</b> The island lobster boat lies at the landing's ladder berth; the
    /// arrival berth is on the extension at its own ladder; the dredged lane keeps both boats afloat at the lowest
    /// spring water, on the painted ground the game reads and on the in-code seabed; a boat slept aboard at the old
    /// arrival berth reads as lying at the new one, with no change to the save.
    /// </summary>
    public class StPetersWharfExtensionTests
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        private const string MovedBerthPath = "Assets/_Project/Data/Resources/MovedBerths/MovedBerth_StPetersLandingSouth.asset";
        private static readonly int[] Seeds = { 0, 1, 4242, 12345 };
        private const float SampleStepMetres = 0.5f;
        private const float HarbourRadiusMeters = 40f;
        private const float SpringLow = StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude;

        private NpcPotDayDef _def;
        private BoatOwnerDef _owner;
        private GameConfig _config;
        private GameObject _go;
        private ITidalTerrain _painted, _inCode;

        [SetUp]
        public void SetUp()
        {
            _def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(StPetersLayerRefresh.MoniqueDayPath);
            _owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(StPetersLayerRefresh.MoniqueOwnerPath);
            _config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(_def); Assert.IsNotNull(_owner); Assert.IsNotNull(_config);
            var seabed = AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(StPetersTerrainPlan.SeabedPath);
            Assert.IsNotNull(seabed != null ? seabed.Field : null, StPetersTerrainPlan.SeabedPath + " did not load");
            _painted = new StPetersLayerRefresh.PlanGround(seabed.Field);
            _go = new GameObject("StPeters_ExtensionTest");
            var t = _go.AddComponent<TidalTerrain>();
            StPetersBuilder.ConfigureTidalTerrain(t);
            _inCode = t;
            MovedBerths.Override(null);
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
            MovedBerths.Override(null);
            GameServices.Reset();
        }

        private HullFootprint HerAtBerth() => HullFootprint.FromHeading(_def.BerthPosition, _def.BerthHeadingDegrees,
            _owner.Boat.LengthMeters, HullPresence.HalfBeamOf(_owner.Boat));

        private static HullFootprint HisAtBerth() => HullFootprint.FromHeading(StPetersBuilder.DockZonePos, 90f,
            StPetersBuilder.ArrivalHullLengthMetres, StPetersBuilder.ArrivalHullHalfBeamMetres);

        /// <summary>The highest bed under a hull outline (sampled every half metre, edges included).</summary>
        private static float HighestBedUnder(ITidalTerrain ground, in HullFootprint hull, out Vector2 at)
        {
            float top = float.MinValue; at = hull.Center;
            int nl = Mathf.CeilToInt(hull.HalfLength * 2f / SampleStepMetres), nb = Mathf.CeilToInt(hull.HalfBeam * 2f / SampleStepMetres);
            for (int i = 0; i <= nl; i++)
            for (int j = 0; j <= nb; j++)
            {
                Vector2 p = hull.Center + hull.BowDirection * (-hull.HalfLength + hull.HalfLength * 2f * i / nl)
                                        + hull.StarboardDirection * (-hull.HalfBeam + hull.HalfBeam * 2f * j / nb);
                float z = ground.ElevationAt(p);
                if (z > top) { top = z; at = p; }
            }
            return top;
        }

        [Test]
        public void TheArrivalBerth_IsAtTheExtensionsLadder_AndClearOfHerBerth()
        {
            Vector2 ladder = StPetersWharf.PlayerLadderPosition();
            Rect extension = StPetersWharf.ExtensionFootprint();
            Assert.That(StPetersBuilder.DockZonePos.x, Is.EqualTo(ladder.x).Within(1e-4f), "the arrival berth is abreast of the player's ladder");
            Assert.That(ladder.x, Is.InRange(extension.xMin, extension.xMax), "the player's ladder is on the extension");
            Assert.That(Mathf.Abs(ladder.y - extension.yMin), Is.LessThan(1e-3f), "on its south face");
            Assert.That(extension.xMin, Is.EqualTo(StPetersWharf.DeckFootprint().xMax).Within(1e-4f), "the extension runs on from the head");
            float gap = HerAtBerth().SignedGapTo(HisAtBerth());
            TestContext.WriteLine($"her berth to his: {gap:0.00} m; ladder {ladder}; extension {extension}");
            Assert.That(gap, Is.GreaterThan(1f), "the two berths do not touch");
        }

        [Test]
        public void SheAndHe_AreAfloat_AtTheLowestSpringWater_OnBothSeabeds()
        {
            foreach (var (name, ground) in new[] { ("painted", _painted), ("in code", _inCode) })
            {
                float his = HighestBedUnder(ground, HisAtBerth(), out Vector2 hisAt);
                float hers = HighestBedUnder(ground, HerAtBerth(), out Vector2 hersAt);
                float hisKeel = SpringLow - StPetersBuilder.ArrivalHullDraughtMetres - his;
                float herKeel = SpringLow - _def.DraughtMeters - hers;
                TestContext.WriteLine($"{name}: his under-keel {hisKeel:0.00} m (bed {his:0.00} at {hisAt}); " +
                                      $"hers {herKeel:0.00} m (bed {hers:0.00} at {hersAt})");
                Assert.That(hisKeel, Is.GreaterThanOrEqualTo(StPetersBuilder.BerthUnderKeelClearance - 1e-3f), $"{name}: he floats at his berth");
                Assert.That(herKeel, Is.GreaterThanOrEqualTo(_def.KeelClearanceMeters - 1e-3f), $"{name}: she floats at her berth");
            }
        }

        [Test]
        public void HerHarbourMoves_StayAfloat_AtTheLowestSpringWater()
        {
            float least = float.MaxValue; string where = "";
            int samples = 0;
            for (int s = 0; s < Seeds.Length; s++)
            for (int day = 0, found = 0; day < _config.DaysPerSeason * 4 && found < 3; day++)
            {
                if (!NpcPotDay.FishesOn(_def, day, _config.DaysPerSeason, _config.StartDayOfYear)) continue;
                found++;
                NpcPotDay d = NpcPotDay.Build(_def, Seeds[s], day, _config.SecondsPerDay, _config.DaysPerSeason, _config.StartDayOfYear);
                if (!d.Fishing) continue;
                for (double t = d.ActiveFromSeconds; t <= d.ActiveUntilSeconds; t += 1.0)
                {
                    NpcPotBoatPose p = d.PoseAt(t);
                    if ((p.Position - _def.BerthPosition).magnitude > HarbourRadiusMeters) continue;
                    samples++;
                    var hull = HullFootprint.FromHeading(p.Position, p.HeadingDegrees, _owner.Boat.LengthMeters, HullPresence.HalfBeamOf(_owner.Boat));
                    float keel = SpringLow - _def.DraughtMeters - HighestBedUnder(_painted, hull, out Vector2 at);
                    if (keel < least) { least = keel; where = $"seed {Seeds[s]} day {day} t {t:0} ({p.Stage}) at {p.Position} bed peak {at}"; }
                }
            }
            TestContext.WriteLine($"{samples} harbour samples; least under-keel at spring low on the painted ground {least:0.00} m ({where})");
            Assert.That(samples, Is.GreaterThan(500));
            Assert.That(least, Is.GreaterThanOrEqualTo(_def.KeelClearanceMeters - 1e-3f), where);
        }

        [Test]
        public void TheLanePocket_OnlyDeepens_AndStaysOffTheSlipAndTheDorysPocket()
        {
            Rect lane = StPetersBuilder.LanePocketRectangle;
            Rect dory = new Rect(StPetersBuilder.NorthPocketFrom.x, StPetersBuilder.DoryMooredPos.y - 3f,
                                 StPetersBuilder.NorthPocketTo.x - StPetersBuilder.NorthPocketFrom.x, 6f);
            TestContext.WriteLine($"lane pocket {lane}; flat {StPetersBuilder.LanePocketBedElevation} m to half-width " +
                                  $"{StPetersBuilder.LanePocketThalwegHalfWidth} m, shoulder to {StPetersBuilder.LanePocketHalfWidth} m");
            Assert.That(lane.Overlaps(dory), Is.False, "the lane does not reach the dory's pocket");
            Assert.That(lane.yMax, Is.LessThan(StPetersWharf.MooringFaceY), "the lane lies off the wharf's south face");
            for (float x = lane.xMin; x <= lane.xMax; x += 1f)
            for (float y = lane.yMin; y <= lane.yMax; y += 1f)
            {
                var p = new Vector2(x, y);
                float carved = ((TidalTerrain)_inCode).LanePocketElevation(p, 5f);
                Assert.That(carved, Is.LessThanOrEqualTo(5f + 1e-4f), $"the carve only lowers ({p})");
            }
        }

        [Test]
        public void ABoatSleptAboardAtTheOldBerth_ReadsAsLyingAtTheNewOne()
        {
            var move = AssetDatabase.LoadAssetAtPath<MovedBerthDef>(MovedBerthPath);
            Assert.IsNotNull(move, MovedBerthPath);
            HullFootprint her = HerAtBerth();
            float x0 = Mathf.Min(her.Corner(0).x, her.Corner(2).x), x1 = Mathf.Max(her.Corner(0).x, her.Corner(2).x);
            float y0 = Mathf.Min(her.Corner(0).y, her.Corner(2).y), y1 = Mathf.Max(her.Corner(0).y, her.Corner(2).y);
            Assert.That(move.Area.xMin, Is.EqualTo(x0).Within(1e-3f)); Assert.That(move.Area.xMax, Is.EqualTo(x1).Within(1e-3f));
            Assert.That(move.Area.yMin, Is.EqualTo(y0).Within(1e-3f)); Assert.That(move.Area.yMax, Is.EqualTo(y1).Within(1e-3f));

            Vector2 newBerth = StPetersBuilder.DockZonePos;
            Vector2 oldBerth = newBerth - move.Offset;
            Assert.That(move.Area.Contains(oldBerth), Is.True, "the old arrival berth lies inside her berth");
            Assert.That(move.Area.Contains(newBerth), Is.False);

            MovedBerths.Override(new[] { move });
            var anchor = new RestAnchor(move.RegionId, oldBerth + new Vector2(1f, 0.5f), 0);
            var aboard = new SleepPlace(anchor, "bed.bunk", 100d, true, StPetersBuilder.ArrivalHullId, move.RegionId, oldBerth, 270f);
            SleepPlace read = MovedBerths.Apply(aboard);
            Assert.That((read.BoatPosition - newBerth).magnitude, Is.LessThan(1e-3f), "the boat reads at the new berth");
            Assert.That((read.Anchor.Position - (newBerth + new Vector2(1f, 0.5f))).magnitude, Is.LessThan(1e-3f), "the player aboard with her");
            Assert.That(read.BoatRotationDegrees, Is.EqualTo(270f));
            Assert.That(read.WokeAtSeconds, Is.EqualTo(100d));

            var elsewhere = new SleepPlace(anchor, "bed.bunk", 100d, true, StPetersBuilder.ArrivalHullId, move.RegionId, newBerth, 270f);
            Assert.That(MovedBerths.Apply(elsewhere).BoatPosition, Is.EqualTo(newBerth), "a boat already at the new berth stays");
            var otherRegion = new SleepPlace(new RestAnchor("region.nine_mile_creek", oldBerth, 0), "bed.bunk", 100d, true,
                                             StPetersBuilder.ArrivalHullId, "region.nine_mile_creek", oldBerth, 270f);
            Assert.That(MovedBerths.Apply(otherRegion).BoatPosition, Is.EqualTo(oldBerth), "another region is untouched");
            var ashore = new SleepPlace(new RestAnchor(move.RegionId, oldBerth, 0), "bed.ginny", 100d);
            Assert.That(MovedBerths.Apply(ashore).Anchor.Position, Is.EqualTo(oldBerth), "a bed ashore is untouched");

            // Through the save's own read: fields untouched, place moved.
            var save = new SaveData { RestRegion = move.RegionId, RestPosX = anchor.Position.x, RestPosY = anchor.Position.y,
                                      RestBedId = "bed.bunk", RestAboard = true, RestBoatHullId = StPetersBuilder.ArrivalHullId,
                                      RestBoatRegion = move.RegionId, RestBoatPosX = oldBerth.x, RestBoatPosY = oldBerth.y, RestBoatRotation = 270f };
            SleepPlace fromSave = RestLocker.Place(save);
            Assert.That((fromSave.BoatPosition - newBerth).magnitude, Is.LessThan(1e-3f));
            Assert.That(save.RestBoatPosX, Is.EqualTo(oldBerth.x), "the save itself is not rewritten");
        }

        [Test]
        public void TheShippedMoves_LoadFromResources()
        {
            MovedBerths.Override(null);
            var moved = MovedBerths.Apply(new SleepPlace(new RestAnchor("region.st_peters", Vector2.zero, 0), "bed.bunk", 0d, true,
                StPetersBuilder.ArrivalHullId, "region.st_peters", (Vector2)StPetersBuilder.DockZonePos - new Vector2(21.35f, 0f), 0f));
            Assert.That((moved.BoatPosition - (Vector2)StPetersBuilder.DockZonePos).magnitude, Is.LessThan(1e-3f));
        }
    }
}
