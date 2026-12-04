using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Where a pot's splash goes: on the water beside the hull at the hauler, never out at the buoy, on the deck or
    /// over the hand, and on the sheet's pixel grid. The player's haul, the NPC pot boats' haul and set, and the
    /// short the NPC hand puts back all ask the one Core rule (<see cref="WaterBreak.BesideTheHauler"/>), which is
    /// built on the rod's <see cref="WaterBreak.HeldOut"/>.
    /// </summary>
    public sealed class HaulSplashPlacementTests
    {
        private const string AnglerSplashPath = "Assets/_Project/Art/Fishing/AnglerSplash.png";
        private const string PlayerRodLookPath = "Assets/_Project/Data/Resources/Fishing/PlayerRodLook.asset";
        private const float Eps = 1e-4f;

        // How far apart two bearings are, as the gap between their unit vectors: Vector2.Angle's acos reads a
        // few hundredths of a degree on float noise alone, so it cannot hold a bearing to "the same".
        private static float BearingGap(Vector2 a, Vector2 b) => (a.normalized - b.normalized).magnitude;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        // ---- the rule ---------------------------------------------------------------------------------

        [Test]
        public void BesideTheHauler_IsTheBreakOutDistanceTowardTheGear_NotOutAtTheBuoy()
        {
            Vector2 hauler = new Vector2(3f, -2f), buoy = hauler + new Vector2(3f, 2f);
            Vector2 at = WaterBreak.BesideTheHauler(hauler, buoy - hauler, 1.2f);
            Assert.That((at - hauler).magnitude, Is.EqualTo(1.2f).Within(Eps), "exactly the break-out distance out");
            Assert.That(BearingGap(at - hauler, buoy - hauler), Is.LessThan(Eps), "along the rope to the buoy");
            Assert.That((at - buoy).magnitude, Is.GreaterThan(2f), "beside the hull, not out at the buoy");
        }

        [Test]
        public void BesideTheHauler_ABuoyCloserThanTheBreakOut_IsStillHeldOutOfHisFeet()
        {
            Vector2 hauler = Vector2.zero, buoy = new Vector2(0.3f, -0.1f);
            Vector2 at = WaterBreak.BesideTheHauler(hauler, buoy - hauler, 1.2f);
            Assert.That(at.magnitude, Is.EqualTo(1.2f).Within(Eps), "never in under him on the deck");
            Assert.That(BearingGap(at, buoy), Is.LessThan(Eps));
        }

        [Test]
        public void BesideTheHauler_NoBearingOrNoDistance_IsHisOwnPoint()
        {
            Vector2 hauler = new Vector2(-4f, 7f);
            Assert.AreEqual(hauler, WaterBreak.BesideTheHauler(hauler, Vector2.zero, 1.2f));
            Assert.AreEqual(hauler, WaterBreak.BesideTheHauler(hauler, Vector2.right, 0f));
            Assert.AreEqual(hauler, WaterBreak.BesideTheHauler(hauler, Vector2.right, -1f));
        }

        [Test]
        public void BesideTheHauler_IsPure_TheSameInputGivesTheSameBits()
        {
            for (int i = 0; i < 64; i++)
            {
                float a = i * 0.37f;
                var hauler = new Vector2(Mathf.Sin(a) * 50f, Mathf.Cos(a * 1.3f) * 50f);
                var toward = new Vector2(Mathf.Cos(a * 2.1f), Mathf.Sin(a * 0.7f)) * (0.05f + i * 0.1f);
                Vector2 first = WaterBreak.BesideTheHauler(hauler, toward, 0.9f);
                Vector2 again = WaterBreak.BesideTheHauler(hauler, toward, 0.9f);
                Assert.AreEqual(first.x, again.x);
                Assert.AreEqual(first.y, again.y);
            }
        }

        [Test]
        public void TheRodsHeldOut_IsTheCoreOne()
        {
            var offsets = new[] { new Vector2(0.4f, 0.2f), new Vector2(3f, 1f), Vector2.zero, new Vector2(-0.1f, 1.5f) };
            foreach (Vector2 o in offsets)
                Assert.AreEqual(WaterBreak.HeldOut(o, 2f), RodPresenterMath.HeldOut(o, 2f), o.ToString());
            Assert.AreEqual(WaterBreak.SnapToArtGrid(new Vector2(1.013f, -2.71f), 32f),
                            RodPresenterMath.SnapToArtGrid(new Vector2(1.013f, -2.71f), 32f));
        }

        [Test]
        public void TheSplashPoint_SnapsToWholeArtPixels()
        {
            Vector2 at = WaterBreak.SnapToArtGrid(new Vector2(12.3456f, -7.891f), 32f);
            Assert.That(at.x * 32f, Is.EqualTo(Mathf.Round(at.x * 32f)).Within(1e-3f));
            Assert.That(at.y * 32f, Is.EqualTo(Mathf.Round(at.y * 32f)).Within(1e-3f));
            Assert.That((at - new Vector2(12.3456f, -7.891f)).magnitude, Is.LessThanOrEqualTo(0.5f / 32f * 1.4143f));
        }

        // ---- the NPC pot boats --------------------------------------------------------------------------

        [Test]
        public void NpcBreakPoint_IsOutboardOfHerRail_AtTheRailsStation_ForEveryHeading()
        {
            foreach (NpcPotDayDef def in ShippedPotDays())
            {
                Assert.Greater(def.HaulBreakOutMeters, 0f, $"{def.Id}: the pot breaks the water out from the rail");
                for (float heading = 0f; heading < 360f; heading += 15f)
                {
                    Vector2 centre = new Vector2(10f, -20f);
                    Vector2 starboard = NpcPotDay.Starboard(heading), along = NpcPotDay.Along(heading);
                    Vector2 rail = centre + starboard * def.HaulerLocalMeters.x + along * def.HaulerLocalMeters.y;
                    Vector2 at = NpcPotBoats.HaulBreakPoint(def, rail, heading);

                    float across = Vector2.Dot(at - centre, starboard), fore = Vector2.Dot(at - centre, along);
                    // Never on her deck: further out from her centreline than the rail the rope comes aboard at.
                    Assert.That(across, Is.EqualTo(def.HaulerLocalMeters.x + def.HaulBreakOutMeters).Within(Eps),
                                $"{def.Id} @ {heading}: out to starboard of the rail by the break-out");
                    Assert.That(Mathf.Abs(across), Is.GreaterThan(Mathf.Abs(def.HaulerLocalMeters.x)),
                                $"{def.Id} @ {heading}: outboard of the rail, off her deck");
                    Assert.That(fore, Is.EqualTo(def.HaulerLocalMeters.y).Within(Eps),
                                $"{def.Id} @ {heading}: beside the hauler, not fore or aft of him");
                    // Between her rail and the pot she lies to: beside her, not out at the gear.
                    Assert.That(across, Is.LessThan(def.LayAlongsideMeters), $"{def.Id}: inside the lay-alongside");
                }
            }
        }

        [Test]
        public void NpcBreakPoint_ReturnsAShortToTheSameSide_AsTheHaulBreaks()
        {
            foreach (NpcPotDayDef def in ShippedPotDays())
            {
                Assert.Greater(def.ReturnOverTheSideMeters, 0f, $"{def.Id}: a short goes back over the side, not on the deck");
                float heading = 37f;
                Vector2 rail = NpcPotDay.Starboard(heading) * def.HaulerLocalMeters.x + NpcPotDay.Along(heading) * def.HaulerLocalMeters.y;
                Vector2 haul = NpcPotBoats.HaulBreakPoint(def, rail, heading);
                Vector2 back = WaterBreak.BesideTheHauler(rail, NpcPotDay.Starboard(heading), def.ReturnOverTheSideMeters);
                Assert.Greater(Vector2.Dot(haul - rail, NpcPotDay.Starboard(heading)), 0f);
                Assert.Greater(Vector2.Dot(back - rail, NpcPotDay.Starboard(heading)), 0f);
            }
        }

        // ---- the player's haul -----------------------------------------------------------------------------

        [Test]
        public void PlayerHaulBreak_IsOutFromTheHaulersFeet_TowardTheBuoy()
        {
            var boat = Make("Dory");
            boat.transform.position = new Vector3(5f, 5f, 0f);
            var player = Make("Player");
            player.transform.position = new Vector3(5.3f, 4.8f, 0f);
            var haul = boat.AddComponent<TrapHaulController>();
            haul.Configure(null, boat.transform, null, "region.st_peters");
            Vector2 buoy = new Vector2(8.5f, 4.8f);   // 3.2 m off his side, inside the 4 m reach

            // No rope anchor wired: from the rail (the boat).
            Vector2 fromRail = haul.HaulBreakPoint(buoy);
            Assert.That((fromRail - (Vector2)boat.transform.position).magnitude, Is.EqualTo(BreakOut(haul)).Within(Eps));

            // Wired to the deck-walking fisher: from his feet.
            typeof(TrapHaulController).GetField("_ropeAnchor", BindingFlags.Instance | BindingFlags.NonPublic)
                                      .SetValue(haul, player.transform);
            Vector2 at = haul.HaulBreakPoint(buoy);
            Vector2 feet = player.transform.position;
            Assert.That((at - feet).magnitude, Is.EqualTo(BreakOut(haul)).Within(Eps), "the break-out from his feet");
            Assert.That(BearingGap(at - feet, buoy - feet), Is.LessThan(Eps), "toward the buoy");
            Assert.That((at - buoy).magnitude, Is.GreaterThan(1f), "beside the hull, not at the buoy");
            Assert.That(BreakOut(haul), Is.GreaterThan(0f), "the shipped default puts it off his feet");
        }

        // ---- the tide carries her picture -----------------------------------------------------------------

        [Test]
        public void OnHerDrawnWater_MovesThePointUpTheScreenByHerPictureRise_Only()
        {
            Vector2 plan = new Vector2(4f, -3f);
            Assert.AreEqual(plan, WaterBreak.OnHerDrawnWater(plan, 0f));
            Vector2 ebb = WaterBreak.OnHerDrawnWater(plan, -2.5f);
            Assert.AreEqual(plan.x, ebb.x, "never sideways");
            Assert.That(ebb.y, Is.EqualTo(plan.y - 2.5f).Within(Eps), "down the screen on the ebb, with her hull");
        }

        [Test]
        public void PictureRiseOf_ReadsTheRideOnHerOrAParent_AndIsZeroWithNone()
        {
            var boat = Make("Hull");
            var child = Make("Rail");
            child.transform.SetParent(boat.transform, false);
            Assert.AreEqual(0f, WaterBreak.PictureRiseOf(child.transform), "nothing carries her: plan");
            Assert.AreEqual(0f, WaterBreak.PictureRiseOf(null));
            boat.AddComponent<RideStub>().Rise = -1.75f;
            Assert.AreEqual(-1.75f, WaterBreak.PictureRiseOf(child.transform), "the ride on her hull");
            Assert.AreEqual(-1.75f, WaterBreak.PictureRiseOf(boat.transform));
        }

        [Test]
        public void PlayerHaulBreak_AtLowWater_IsBesideHerDrawnHull_NotWhereSheWouldLieAtTheBakedTide()
        {
            var boat = Make("Dory");
            boat.transform.position = new Vector3(5f, 5f, 0f);
            boat.AddComponent<RideStub>().Rise = -4f;
            var haul = boat.AddComponent<TrapHaulController>();
            haul.Configure(null, boat.transform, null, "region.st_peters");
            Vector2 buoy = new Vector2(8.5f, 5f);
            Vector2 at = haul.HaulBreakPoint(buoy);
            Vector2 plan = WaterBreak.BesideTheHauler(boat.transform.position, buoy - (Vector2)boat.transform.position,
                                                      BreakOut(haul));
            Assert.That((at - (plan + Vector2.down * 4f)).magnitude, Is.LessThan(Eps),
                        "carried down the screen with the hull she is hauled beside");
        }

        [Test]
        public void NpcDrawnBreakPoint_WithNoMeasuredHull_IsThePlanPointCarriedByHerRide()
        {
            var boat = Make("Hull");
            boat.AddComponent<RideStub>().Rise = -1.2f;
            foreach (NpcPotDayDef def in ShippedPotDays())
            {
                Vector2 rail = new Vector2(1f, 2f);
                Vector2 plan = NpcPotBoats.HaulBreakPoint(def, rail, 80f);
                Vector2 low = NpcPotBoats.DrawnBreakPoint(def, rail, 80f, boat.transform);
                Assert.That((low - (plan + Vector2.down * 1.2f)).magnitude, Is.LessThan(Eps), def.Id);
            }
        }

        // ---- clear of her hull ------------------------------------------------------------------------------

        [Test]
        public void ClearOfHull_APointOnHerDeck_GoesOutAlongTheRope_ToHerSidePlusTheClearance()
        {
            // A 4.4 m dory lying east-west (bow east), half-beam 0.9; the hauler mid-deck, the buoy off her bow quarter.
            var hull = HullFootprint.FromHeading(new Vector2(10f, 10f), 90f, 4.4f, 0.9f);
            Vector2 onDeck = new Vector2(10.5f, 10.4f), rope = new Vector2(0.9f, 0.4f);
            Assert.IsTrue(hull.Contains(onDeck));
            Vector2 at = WaterBreak.ClearOfHull(onDeck, rope, hull, 0.2f);
            Assert.That(hull.DistanceTo(at), Is.EqualTo(0.2f).Within(Eps), "just clear of her outline");
            Assert.That(BearingGap(at - onDeck, rope), Is.LessThan(Eps), "along the rope, not some other way");
        }

        [Test]
        public void ClearOfHull_APointAlreadyClear_IsUnchanged_AndNoBearingGoesStraightOut()
        {
            var hull = HullFootprint.FromHeading(Vector2.zero, 30f, 12f, 2.2f);
            Vector2 clear = hull.Center + hull.StarboardDirection * 3f;
            Assert.AreEqual(clear, WaterBreak.ClearOfHull(clear, Vector2.zero, hull, 0.2f));
            Vector2 inside = hull.Center + hull.StarboardDirection * 1f;
            Vector2 at = WaterBreak.ClearOfHull(inside, Vector2.zero, hull, 0.2f);
            Assert.That(hull.DistanceTo(at), Is.EqualTo(0.2f).Within(Eps));
            Assert.Greater(Vector2.Dot(at - hull.Center, hull.StarboardDirection), 0f, "out the side it was nearer");
            Vector2 centre = WaterBreak.ClearOfHull(hull.Center, Vector2.zero, hull, 0.2f);
            Assert.That(hull.DistanceTo(centre), Is.EqualTo(0.2f).Within(Eps), "from her centre: out to starboard");
        }

        [Test]
        public void ToHerPicture_SquashesNorthSouthAboutHerCentre_ThenRides_AndKeepsAClearPointClear()
        {
            var hull = HullFootprint.FromHeading(new Vector2(2f, 3f), 0f, 6f, 1f);
            Vector2 plan = new Vector2(3.4f, 5f);
            Vector2 drawn = WaterBreak.ToHerPicture(plan, hull, 0.75f, -2f);
            Assert.That(drawn.x, Is.EqualTo(3.4f).Within(Eps));
            Assert.That(drawn.y, Is.EqualTo(3f + 2f * 0.75f - 2f).Within(Eps));
            // Her drawn outline is the same mapping of her plan one, so a point off her side stays off it.
            Vector2 corner = WaterBreak.ToHerPicture(hull.Corner(0), hull, 0.75f, -2f);
            Assert.Greater(drawn.x, corner.x, "still outboard of her drawn side");
        }

        [Test]
        public void OnTheWaterBeside_AMeasuredHull_IsClearOfHerAndDrawnWithHerPicture()
        {
            var boat = Make("Hull");
            boat.transform.position = new Vector3(10f, 10f, 0f);
            boat.transform.rotation = Quaternion.Euler(0f, 0f, -90f);   // bow east
            var presence = boat.AddComponent<PresenceStub>();
            presence.Length = 4.4f; presence.HalfBeam = 0.9f; presence.Foreshorten = 0.8f; presence.Rise = -3f;
            Vector2 plan = new Vector2(10.5f, 10.4f), rope = new Vector2(0.9f, 0.4f);
            Vector2 at = WaterBreak.OnTheWaterBeside(boat.transform, plan, rope, 0.2f);
            HullFootprint outline = presence.Footprint;
            Vector2 expected = WaterBreak.ToHerPicture(WaterBreak.ClearOfHull(plan, rope, outline, 0.2f), outline, 0.8f, -3f);
            Assert.That((at - expected).magnitude, Is.LessThan(Eps));
            Assert.Less(at.y, 10f - 2f, "drawn down the screen with her at low water");
        }

        private sealed class RideStub : MonoBehaviour, IHullTideRide
        {
            public float Rise;
            public float WaterlineNow() => 0f;
            public float ScreenRiseNow() => Rise;
        }

        private sealed class PresenceStub : MonoBehaviour, IHullPresence
        {
            public float Length, HalfBeam, Foreshorten = 1f, Rise;
            public HullFootprint Footprint =>
                HullFootprint.FromBowDirection(transform.position, transform.up, Length, HalfBeam);
            public float PictureForeshortenY => Foreshorten;
            public float PictureRise => Rise;
        }

        // ---- the art -------------------------------------------------------------------------------------

        [Test]
        public void ShippedPots_SplashWithTheWatersSheet_AtTheRodsRate()
        {
            var look = AssetDatabase.LoadAssetAtPath<PlayerRodLookDef>(PlayerRodLookPath);
            Assert.IsNotNull(look, PlayerRodLookPath);
            foreach (string guid in AssetDatabase.FindAssets("t:TrapDef", new[] { "Assets/_Project/Data/Traps" }))
            {
                var trap = AssetDatabase.LoadAssetAtPath<TrapDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (trap == null) continue;
                Assert.Greater(trap.SplashBurstFrames.Length, 0, trap.Id);
                foreach (Sprite s in trap.SplashBurstFrames)
                    Assert.AreEqual(AnglerSplashPath, AssetDatabase.GetAssetPath(s),
                                    $"{trap.Id}: the water's splash, not the old dark-outlined burst");
                Assert.AreEqual(look.SplashFps, trap.SplashBurstFps, $"{trap.Id}: the rod splash's rate");
            }
        }

        // ---- helpers ---------------------------------------------------------------------------------------

        private static float BreakOut(TrapHaulController haul)
            => (float)typeof(TrapHaulController).GetField("_haulBreakOutM", BindingFlags.Instance | BindingFlags.NonPublic)
                                                .GetValue(haul);

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        private static IEnumerable<NpcPotDayDef> ShippedPotDays()
        {
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:NpcPotDayDef", new[] { "Assets/_Project/Data" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def == null) continue;
                n++;
                yield return def;
            }
            Assert.Greater(n, 0, "no shipped NPC pot days found");
        }
    }
}
