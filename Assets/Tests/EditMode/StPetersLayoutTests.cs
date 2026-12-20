using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using HiddenHarbours.App.Editor;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// ⭐ ST PETERS AT ITS RULED SIZE — 760 × 520 m of scene around a ~240 × 140 m island, with the
    /// sandbar leaving the WEST end and the dock on the EAST (docs/design/scene-sizing-and-world-scale.md
    /// §5.1, §5.1a, §7 items 1 and 3; scene ruled 2026-07-23, island RE-RULED SMALLER 2026-07-30 —
    /// the owner: the 450 × 260 island felt too large, and he wants more open water around it; the
    /// linear span roughly halves, the area lands at ~29% of what it was, and the sea rectangle does
    /// not move).
    ///
    /// <para>These are the assertions that make the numbers a LAYOUT rather than a pile of constants:
    /// the island is the size it was ruled, it sits on the correct side of the scene, the bar runs the
    /// other way, and — the one that would have caught a live bug years before anyone saw it — the boat
    /// actually floats where the builder moors her.</para>
    ///
    /// <para><see cref="StPetersTerrainTests"/> is the sibling: it asserts the tide BEHAVIOUR (bar and
    /// channel inverse over the swing, the neap gap). This asserts the GEOMETRY those behaviours happen
    /// on.</para>
    /// </summary>
    public class StPetersLayoutTests
    {
        private TidalTerrain _terrain;
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TidalTerrain_LayoutTest");
            _terrain = _go.AddComponent<TidalTerrain>();
            StPetersBuilder.ConfigureTidalTerrain(_terrain);
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
            GameServices.Reset();
        }

        /// <summary>Water level at a given point in the swing, in metres above datum.</summary>
        private static float Water(float t) =>
            StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude * t;

        // =========================================================================================
        // 1. the ruled dimensions
        // =========================================================================================

        [Test]
        public void TheSceneIsTheRuled760x520_AndTheIslandTheReRuled240x140()
        {
            Assert.AreEqual(760f, StPetersBuilder.RegionWorldSize.x, 0.01f,
                "scene width (§5.1) — the 2026-07-30 island shrink did NOT touch the sea rectangle");
            Assert.AreEqual(520f, StPetersBuilder.RegionWorldSize.y, 0.01f, "scene height (§5.1)");

            Assert.AreEqual(240f, StPetersBuilder.IslandRadius * 2f, 0.01f,
                "island landmass along X — re-ruled 2026-07-30 (down from 450: the island felt too " +
                "large, and the owner wants more open water)");
            Assert.AreEqual(140f, StPetersBuilder.IslandRadiusY * 2f, 0.01f,
                "island landmass across Y — the re-ruled ~140 m");

            // The ruling was AREA-shaped: 'roughly 1/3 to 1/4 of the current area'. Hold the ratio
            // against the size it replaced so the numbers stay an implementation of the ruling.
            float areaRatio = (StPetersBuilder.IslandRadius * StPetersBuilder.IslandRadiusY)
                              / (225f * 130f);
            Assert.That(areaRatio, Is.InRange(0.25f, 1f / 3f),
                $"the island's area is {areaRatio:P0} of the pre-ruling 450 × 260 — the ruling asked " +
                "for roughly a third to a quarter");

            // The def the whole engine reads must carry it too (the #320 contract).
            var region = AssetDatabase().WorldSizeMeters;
            Assert.AreEqual(StPetersBuilder.RegionWorldSize.x, region.x, 0.01f,
                "the RegionDef must publish the builder's extent — the sea plane is scaled to it");
            Assert.AreEqual(StPetersBuilder.RegionWorldSize.y, region.y, 0.01f);

            Debug.Log($"[st-peters] {StPetersBuilder.RegionWorldSize.x} × " +
                      $"{StPetersBuilder.RegionWorldSize.y} m scene, " +
                      $"{StPetersBuilder.IslandRadius * 2f} × {StPetersBuilder.IslandRadiusY * 2f} m island, " +
                      $"seabed {AssetDatabase().SeabedTexels.x} × {AssetDatabase().SeabedTexels.y} texels " +
                      $"at {AssetDatabase().SeabedPixelsPerMetre} px/m, water bake " +
                      $"{StPetersBuilder.WaterHeightBakeResolution}² " +
                      $"({StPetersBuilder.RegionWorldSize.x / StPetersBuilder.WaterHeightBakeResolution:F2} m/texel).");
        }

        private static RegionDef AssetDatabase() =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<RegionDef>(
                "Assets/_Project/Data/Regions/StPeters.asset");

        /// <summary>
        /// Why <c>TidalTerrain</c> has a Y radius.
        ///
        /// <para>At the pre-2026-07-30 450 × 260 m size there were two reasons: the shape (an island is
        /// longer than it is wide), and the fit (a 450 m disc in a 520 m scene left no water off the long
        /// sides). The shrink to 240 × 140 retires the fit argument — a 240 m disc would float in this
        /// scene with 140 m to spare — so the SHAPE alone now carries the ellipse: the re-ruled 240 × 140
        /// is not a disc at any radius, and a circular island reads as a greybox marker, not a place.</para>
        /// </summary>
        [Test]
        public void TheIslandIsAnEllipse_BecauseTheRuledShapeIsNotADisc()
        {
            Assert.Less(StPetersBuilder.IslandRadiusY, StPetersBuilder.IslandRadius,
                "an island is longer than it is wide — and 240 × 140 is not a disc at any radius");

            // The re-ruled proportions: roughly 12:7, the same elongation family as the 450 × 260 it
            // replaced (~1.73:1 then, ~1.71:1 now) — the island shrank, it did not change character.
            float aspect = StPetersBuilder.IslandRadius / StPetersBuilder.IslandRadiusY;
            Assert.That(aspect, Is.InRange(1.4f, 2.2f),
                $"the island's aspect is {aspect:0.00}:1 — a real island's elongation, neither a disc " +
                "nor a sliver");

            float actualWaterPerSide =
                (StPetersBuilder.RegionWorldSize.y - StPetersBuilder.IslandRadiusY * 2f) * 0.5f;
            Assert.Greater(actualWaterPerSide, 3f * StPetersBuilder.IslandFalloff,
                "the ellipse must leave real water north and south — beach, then reef shelf, then sea; " +
                "and after 2026-07-30, MORE of it: open water around the island is what the owner asked " +
                "the shrink to buy");

            Debug.Log($"[st-peters] {StPetersBuilder.IslandRadius * 2f} × " +
                      $"{StPetersBuilder.IslandRadiusY * 2f} m ellipse (aspect {aspect:0.00}:1) leaves " +
                      $"{actualWaterPerSide} m of water per long side of the " +
                      $"{StPetersBuilder.RegionWorldSize.y} m scene.");
        }

        // =========================================================================================
        // 2. the flip: island EAST, bar WEST
        // =========================================================================================

        /// <summary>
        /// §5.1: *"The sandbar leaves the WEST end. This flips today's greybox, where the island sits at
        /// x = −40 and the bar runs east to x = +34."* Both halves of that sentence are asserted, because
        /// getting only one of them right would put the crossing on the wrong side of the island.
        /// </summary>
        [Test]
        public void TheIslandSitsEastOfCentre_AndTheSandbarLeavesTheWestEnd()
        {
            Assert.Greater(StPetersBuilder.IslandCenter.x, 0f,
                "the island must sit EAST of the scene centre (§5.1)");

            Assert.Less(StPetersBuilder.SandbarTo.x, StPetersBuilder.SandbarFrom.x,
                "the bar must run WEST — From is the island end, To is the crossing end");
            Assert.Less(StPetersBuilder.SandbarTo.x, StPetersBuilder.IslandCenter.x,
                "…away from the island, not across it");

            // The bar's island end must actually be ON the island, or the crossing starts in the sea.
            float dHead = TidalTerrain.IslandDistance(StPetersBuilder.SandbarFrom,
                                                      StPetersBuilder.IslandCenter,
                                                      StPetersBuilder.IslandRadius,
                                                      StPetersBuilder.IslandRadiusY);
            Assert.LessOrEqual(dHead, StPetersBuilder.IslandRadius,
                "the bar's head must sit on the island's land, so the two join");

            // …and the dock must be on the OPPOSITE end from the bar (§5.1a, ruled).
            Assert.Greater(StPetersBuilder.DockZonePos.x, StPetersBuilder.IslandCenter.x,
                "the dock is on the EAST end — the far side from the crossing (§5.1a)");

            Debug.Log($"[st-peters] island at x={StPetersBuilder.IslandCenter.x}, bar " +
                      $"{StPetersBuilder.SandbarFrom.x} → {StPetersBuilder.SandbarTo.x} (west), " +
                      $"dock at x={StPetersBuilder.DockZonePos.x} (east). Walk out the west, come home " +
                      "under power to the east.");
        }

        // =========================================================================================
        // 3. ⭐ the boat must actually float where she is moored
        // =========================================================================================

        /// <summary>
        /// ⭐ THE BERTH THAT NO LONGER SHUTS — the owner's ruling of 2026-08-19, which OVERTURNS half
        /// of §5.1a here.
        ///
        /// <para>§5.1a authored this dock with a gate: <i>"berth bed ≈ −1.0 m … dries near spring low,
        /// so the dock has its own gentle tide gate rather than being a permanent open door.
        /// Deliberate: even coming home under power should mean reading the tide."</i> The owner ruled
        /// the opposite for THIS dock, and gave the reason: it is the game's front door. A new game
        /// pilots the player in aboard a cape islander and lands them on these planks, and an arrival
        /// that grounds on its own doorstep at dead low water is not an opening.</para>
        ///
        /// <para><b>⚠ The gate did not disappear — it moved to the BEACH.</b> The slip at
        /// <see cref="StPetersBuilder.BerthTo"/> still bares by 1.20 m at spring low, so wading out to
        /// it still means reading the tide; what is always wet is the dredged pocket alongside the
        /// pier head. <see cref="StPetersEastBerthTests"/> holds both halves and derives the depths
        /// from the arrival hull's own def. This test holds the LAYOUT consequence: that the mooring
        /// is in that pocket, and not on the reef beside it or out on the harbour floor beyond it.</para>
        /// </summary>
        [Test]
        public void TheMooringLiesInTheDredgedPocket_AndFloatsHerAtEveryTide()
        {
            float bed = _terrain.ElevationAt(
                new Vector2(StPetersBuilder.DoryMooredPos.x, StPetersBuilder.DoryMooredPos.y));

            // In the pocket: at its dredged bed, not perched on the reef above it.
            Assert.LessOrEqual(bed, StPetersBuilder.ApproachBedElevation + 0.05f,
                $"the mooring sits at {bed:F2} m, ABOVE the dredged bed " +
                $"({StPetersBuilder.ApproachBedElevation:F2} m) — the cut has not reached it, so the " +
                "boat is parked on the reef instead of in the berth");

            // …and not BEYOND it either. The pocket is dredged to the harbour floor and stops; a
            // mooring deeper than that has fallen out the seaward end into open water, where nothing
            // can be stepped off onto.
            Assert.GreaterOrEqual(bed, StPetersBuilder.DeepHarbourElevation - 0.05f,
                "the mooring has fallen past the pocket into open water — the berth is supposed to " +
                "hold her against the pier, and a dock zone out on the harbour floor cannot be " +
                "stepped off");

            // The ruling itself: she floats at the WORST water this region has, not for a fraction
            // of the cycle. Asserted for the dory who lives here AND for the hull the opening arrives
            // on, because the dredge was cut for the deeper of the two.
            float springLow = Water(-1f);
            foreach ((string who, float draught) in new[]
                     { ("the dory", DoryDraughtMetres()),
                       ("the arrival cape islander", StPetersBuilder.ArrivalHullDraughtMetres) })
            {
                Assert.Greater(springLow - bed, draught,
                    $"{who} ({draught:F2} m) grounds at the mooring at spring low — there is " +
                    $"{springLow - bed:F2} m of water over a {bed:F2} m bed. The owner ruled this dock " +
                    "wet at EVERY state of tide; a berth that shuts twice a month is the thing that " +
                    "was ruled out.");

                Assert.AreEqual(1f, FractionOfCycleAfloat(bed, draught), 1e-4f,
                    $"{who} is afloat for only part of the cycle here — the ruling is 'always'");
            }

            // …and she must not be so far out that the arrival point misses the dock zone.
            float arrivalToDock = Vector2.Distance(
                new Vector2(StPetersBuilder.ArrivalPos.x, StPetersBuilder.ArrivalPos.y),
                new Vector2(StPetersBuilder.DockZonePos.x, StPetersBuilder.DockZonePos.y));
            Assert.LessOrEqual(arrivalToDock, StPetersBuilder.DockZoneRadius,
                "the sail-home arrival must land INSIDE the dock zone — ControlSwitcher.InDockZone() " +
                "is a pure distance test, so a metre too far and you can never step ashore (#52).");

            // The gate that MOVED, checked where it moved to — so this test cannot pass on a region
            // that simply drowned the whole coast.
            float slip = _terrain.ElevationAt(new Vector2(StPetersBuilder.BerthTo.x + 5f, 0f));
            Assert.Greater(slip, springLow,
                $"the beach slip sits at {slip:F2} m and no longer bares at spring low " +
                $"({springLow:F2} m) — the tide gate moved to the beach, it did not evaporate");

            Debug.Log($"[st-peters] berth bed {bed:F2} m; {springLow - bed:F2} m of water at spring low, " +
                      $"{Water(1f) - bed:F2} m at spring high — afloat at every tide. The beach slip " +
                      $"({slip:F2} m) still bares. Arrival is {arrivalToDock:F2} m from the dock zone " +
                      $"(radius {StPetersBuilder.DockZoneRadius}).");
        }

        /// <summary>
        /// Fraction of one semidiurnal cycle a hull of <paramref name="draught"/> floats over a bed at
        /// <paramref name="bed"/>. Closed form on the sine carrier, so it is the same number the doc's
        /// own "most of the cycle" arithmetic produces rather than a sampled approximation.
        /// </summary>
        private static float FractionOfCycleAfloat(float bed, float draught)
        {
            float need = bed + draught;                  // the water level at which she lifts
            float amp = StPetersBuilder.TideAmplitude;
            float rel = (need - StPetersBuilder.TideMean) / amp;
            if (rel <= -1f) return 1f;
            if (rel >= 1f) return 0f;
            return (Mathf.PI - 2f * Mathf.Asin(rel)) / (2f * Mathf.PI);
        }

        /// <summary>
        /// SABOTAGE, MEASURED. The old mooring is fed to the SAME check and must fail it — otherwise the
        /// test above is passing for a reason unrelated to depth, and the next person to move a mooring
        /// gets no warning either.
        /// </summary>
        [Test]
        public void Sabotage_TheOldGreyboxMooring_WasAgroundForMostOfTheTide()
        {
            // The greybox island: centre (−40, 0), radius 22, falloff 10, plateau +6, floor −4.
            const float oldRadius = 22f, oldFalloff = 10f;
            var oldCentre = new Vector2(-40f, 0f);
            var oldMooring = new Vector2(-40f, -26f);

            float d = TidalTerrain.IslandDistance(oldMooring, oldCentre, oldRadius, 0f);
            float u = Mathf.Clamp01((d - oldRadius) / oldFalloff);
            float bed = Mathf.Lerp(StPetersBuilder.IslandElevation, StPetersBuilder.DeepHarbourElevation,
                                   Mathf.SmoothStep(0f, 1f, u));

            float draught = DoryDraughtMetres();
            Assert.Greater(bed, Water(-1f) - draught,
                "SABOTAGE NOT DETECTED — the old mooring floats at spring low, so there was nothing " +
                "wrong with it and this guard is measuring the wrong thing.");

            float floatsAbove = bed + draught;
            float fractionOfSwing = Mathf.InverseLerp(Water(-1f), Water(1f), floatsAbove);
            Assert.Greater(fractionOfSwing, 0.5f,
                "the old mooring should have been unusable for MOST of the swing, not a sliver of it");

            Debug.Log($"[st-peters] SABOTAGE — old mooring: bed {bed:F2} m, so a {draught:F2} m dory " +
                      $"needed the tide above {floatsAbove:F2} m — the top {(1f - fractionOfSwing) * 100f:F0}% " +
                      $"of the swing. The berth it was replaced by floats her at every tide (2026-08-19).");
        }

        private static float DoryDraughtMetres()
        {
            var dory = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Boats.BoatHullDef>(
                "Assets/_Project/Data/Boats/Dory.asset");
            Assert.IsNotNull(dory, "the Dory hull def must exist — she is the boat being moored");
            Assert.Greater(dory.DraughtMeters, 0f, "a hull with no draught cannot be checked");
            return dory.DraughtMeters;
        }

        // =========================================================================================
        // 4. everything authored is inside the region
        // =========================================================================================

        /// <summary>
        /// At 160 × 120 m every authored point was comfortably inside the scene by accident. At
        /// 760 × 520 the numbers are big enough to get wrong, and a spawn or a passage outside the
        /// painted rectangle reads as "the world just ends" rather than as a bug.
        /// </summary>
        [Test]
        public void EveryAuthoredPoint_LiesInsideTheRegionRectangle()
        {
            Vector2 half = StPetersBuilder.RegionWorldSize * 0.5f;
            Vector2 c = StPetersBuilder.RegionWorldCenter;

            var points = new (string name, Vector2 p)[]
            {
                ("island centre", StPetersBuilder.IslandCenter),
                ("island west tip", StPetersBuilder.IslandCenter + Vector2.left * StPetersBuilder.IslandRadius),
                ("island east tip", StPetersBuilder.IslandCenter + Vector2.right * StPetersBuilder.IslandRadius),
                ("island north tip", StPetersBuilder.IslandCenter + Vector2.up * StPetersBuilder.IslandRadiusY),
                ("island south tip", StPetersBuilder.IslandCenter + Vector2.down * StPetersBuilder.IslandRadiusY),
                ("sandbar head", StPetersBuilder.SandbarFrom),
                ("sandbar tip", StPetersBuilder.SandbarTo),
                ("player spawn", StPetersBuilder.StartSpawnPos),
                ("crossing passage", StPetersBuilder.ToNineMileCreekPassagePos),
                ("dock zone", StPetersBuilder.DockZonePos),
                ("disembark", StPetersBuilder.DisembarkPos),
                ("arrival", StPetersBuilder.ArrivalPos),
            };

            foreach (var (name, p) in points)
            {
                Assert.That(p.x, Is.InRange(c.x - half.x, c.x + half.x), $"{name} x is outside the region");
                Assert.That(p.y, Is.InRange(c.y - half.y, c.y + half.y), $"{name} y is outside the region");
            }

            // The bar's far tip must clear the edge by enough that the passage band fits beyond it.
            float tipToEdge = StPetersBuilder.SandbarTo.x - (c.x - half.x);
            Assert.Greater(tipToEdge, 10f,
                "the bar must stop short of the scene edge — the crossing passage sits beyond its tip");

            Debug.Log($"[st-peters] all {points.Length} authored points inside " +
                      $"{StPetersBuilder.RegionWorldSize.x} × {StPetersBuilder.RegionWorldSize.y} m; " +
                      $"bar tip is {tipToEdge:F0} m from the west edge, passage at " +
                      $"{StPetersBuilder.ToNineMileCreekPassagePos.x}.");
        }

        // =========================================================================================
        // 5. the opening still works at the new scale
        // =========================================================================================

        [Test]
        public void TheOpeningStillReads_SpawnOnLand_WalkTheBaredBar_ReachThePassage()
        {
            float spawn = _terrain.ElevationAt(
                new Vector2(StPetersBuilder.StartSpawnPos.x, StPetersBuilder.StartSpawnPos.y));
            Assert.IsTrue(TidalExposure.IsExposed(Water(1f), spawn),
                "the player must spawn on ground that is dry even at spring high — you start at home");

            Vector2 barMid = Vector2.Lerp(StPetersBuilder.SandbarFrom, StPetersBuilder.SandbarTo, 0.5f);
            float bar = _terrain.ElevationAt(barMid);
            Assert.IsTrue(TidalExposure.IsExposed(Water(-1f), bar), "the bar bares at low water — you walk it");
            Assert.IsFalse(TidalExposure.IsExposed(Water(1f), bar), "…and floods at high water — the gate");

            float passage = _terrain.ElevationAt(
                new Vector2(StPetersBuilder.ToNineMileCreekPassagePos.x,
                            StPetersBuilder.ToNineMileCreekPassagePos.y));
            Assert.IsTrue(TidalExposure.IsExposed(Water(-1f), passage),
                "the crossing passage must be reachable ON FOOT at low water — that is the whole arc");

            Debug.Log($"[st-peters] opening: spawn {spawn:F2} m (dry always), bar mid {bar:F2} m " +
                      $"(bares low, floods high), passage {passage:F2} m (walkable at low water). " +
                      $"Bar is {Vector2.Distance(StPetersBuilder.SandbarFrom, StPetersBuilder.SandbarTo):F0} m " +
                      "long in this scene.");
        }

        [Test]
        public void TheClamFieldStaysAReasonableSize_AtTheNewScale()
        {
            var holes = StPetersBuilder.ScatterClamHoles(_terrain);

            Assert.Greater(holes.Count, 20,
                "the flats must carry a real clam field — the opening's whole economy is digging them");
            Assert.Less(holes.Count, 250,
                "…but every hole is a GameObject with a sprite, a collider and two components (rule 7). " +
                "If the bar grew, ClamScatterStep has to grow with it.");

            // Every hole must be on ground that actually bares and floods, or it is either permanently
            // under water or permanently dry — both of which read as a broken clam.
            float low = Water(-1f), high = Water(1f);
            foreach (Vector2 h in holes)
            {
                float e = _terrain.ElevationAt(h);
                Assert.IsTrue(TidalExposure.IsExposed(low, e), $"clam hole at {h} never bares");
                Assert.IsFalse(TidalExposure.IsExposed(high, e), $"clam hole at {h} never floods");
            }

            Debug.Log($"[st-peters] {holes.Count} clam holes over the bar's " +
                      $"{Vector2.Distance(StPetersBuilder.SandbarFrom, StPetersBuilder.SandbarTo):F0} m × " +
                      $"{StPetersBuilder.SandbarHalfWidth * 2f:F0} m footprint at a " +
                      $"{StPetersBuilder.ClamScatterStep} m grid — all intertidal.");
        }

        // =========================================================================================
        // 6. ⭐ the COMMITTED painted seabed must describe THIS island
        // =========================================================================================

        // =========================================================================================
        // 5b. ⭐ THE REEF RING AND THE ONE DOOR (§5.1a, ruled)
        // =========================================================================================

        /// <summary>
        /// The ring must be a ring — shallow all the way round, not just where somebody sampled it. Any
        /// gap in it and "reefs make landing hard for all but shallow draft" stops being true from one
        /// bearing, which is the kind of hole a player finds in a minute and a test never does unless it
        /// walks the whole circle.
        ///
        /// <para>⭐ <b>The ring has exactly TWO crossings, and that IS the region.</b> The berth cuts the
        /// east door for boats; the SANDBAR rides over the shelf on the west, because the walking path
        /// has to reach the island somehow. You leave home on foot to the west and come back under
        /// power to the east — the two ways through the reef are the two halves of the opening arc.
        /// (The bar was not in the first version of this test and it failed on it, which is the right
        /// way round: a ring that had no foot crossing would have been the real bug.)</para>
        /// </summary>
        [Test]
        public void TheReefShelfRingsTheWholeIsland_ExceptItsTwoCrossings()
        {
            Assert.Greater(StPetersBuilder.ReefShelfWidth, 0f, "the ring is ruled in (§5.1a)");

            // Sample the shelf band all the way round, on the ellipse's own metric.
            float shelfMid = StPetersBuilder.IslandRadius + StPetersBuilder.IslandFalloff
                           + StPetersBuilder.ReefShelfWidth * 0.5f;
            float aspect = StPetersBuilder.IslandRadiusY / StPetersBuilder.IslandRadius;

            int onShelf = 0, throughBerth = 0, overTheBar = 0, underCliff = 0, softBearings = 0;
            float shallowest = float.MinValue, deepest = float.MaxValue;
            for (int i = 0; i < 180; i++)
            {
                float a = i * Mathf.PI * 2f / 180f;
                var p = StPetersBuilder.IslandCenter +
                        new Vector2(Mathf.Cos(a) * shelfMid, Mathf.Sin(a) * shelfMid * aspect);
                float e = _terrain.ElevationAt(p);

                // ⭐ RE-DERIVED for the cliff coast (PR 2). A cliff has NO APRON — that is what makes it
                // a cliff — so the shelf ring is now interrupted by the cliff sectors as well as by its
                // two crossings, and the ring's absence there is the feature rather than a hole. The
                // skip is taken from the terrain's own classifier, so it moves with the plan instead of
                // being a widened bound: retune the sectors and this test follows them.
                bool cliff = CoastPlan.IsCliff(_terrain.CoastClassAt(p));
                if (!cliff) softBearings++;
                if (cliff)
                {
                    underCliff++;
                    Assert.Less(e, StPetersBuilder.ReefShelfOuterElevation,
                        $"the coast at {p} is classified cliff but the ground at shelf distance is " +
                        $"{e:F2} m — shallower than the reef's own outer lip. A cliff that keeps an " +
                        "apron is a slope with rock painted on it.");
                    continue;
                }

                // Inside the berth's carve the ground is the slip, not the reef — the boat door.
                if (DistanceToBerth(p) < StPetersBuilder.BerthHalfWidth) { throughBerth++; continue; }
                // The dredged lane south of the wharf (2026-12-19) widens that same boat door: the berths it serves
                // lie inside the ring, so it is the door, not a second way in.
                if (DistanceToLanePocket(p) < StPetersBuilder.LanePocketHalfWidth) { throughBerth++; continue; }

                // …and where the sandbar rides over the shelf, the ground is the walking path — the
                // foot door. Both are crossings BY DESIGN, not holes in the ring.
                if (DistanceToSandbar(p) < StPetersBuilder.SandbarHalfWidth) { overTheBar++; continue; }

                onShelf++;
                Assert.Less(e, 0f, $"the shelf at {p} is above datum — that is beach, not reef");
                Assert.Greater(e, StPetersBuilder.DeepHarbourElevation + 0.5f,
                    $"the shelf at {p} has fallen to the deep floor — the ring has a HOLE there, and a " +
                    "hull that cannot cross the reef anywhere else can simply come in on this bearing.");
                shallowest = Mathf.Max(shallowest, e);
                deepest = Mathf.Min(deepest, e);
            }

            // DERIVED from the plan, not from the old literal 140: the reef must survive on most of the
            // SOFT coast — the part that still has a soft coast. The crossings are allowed to eat some
            // of it, the cliffs are not counted against it, and a plan that turned the whole island to
            // rock would drive softBearings down and fail on the sanity bound below rather than by
            // quietly satisfying a widened number.
            Assert.Greater(softBearings, 60,
                $"only {softBearings}/180 bearings carry a soft coast — the cliff plan has eaten the " +
                "island's reef ring, and with it the shallow-draught gate the whole opening rests on");
            // MEASURED: 87 of 110 soft bearings carry reef; the two crossings take the other 21%. The
            // bound sits at 25% so a door that widened would trip it, and it is stated as a fraction of
            // the soft ring rather than as the old absolute 140 — which the cliff coast broke precisely
            // because it counted bearings that are no longer supposed to have a shelf at all.
            Assert.Greater(onShelf, softBearings * 0.75f,
                $"the reef survives on only {onShelf} of {softBearings} soft bearings — the crossings " +
                "are eating more of the ring than the two doors they are supposed to be");
            Assert.Greater(throughBerth, 0, "the berth must actually cut its door through the ring");
            Assert.Greater(overTheBar, 0, "…and the sandbar must actually reach the island over it");
            Assert.Greater(underCliff, 0,
                "no bearing came out under a cliff — the coast plan is not reaching this terrain, and " +
                "the skip above is silently doing nothing");

            Debug.Log($"[st-peters] reef ring: {onShelf}/180 bearings on the shelf between " +
                      $"{deepest:F2} and {shallowest:F2} m; {throughBerth} through the berth (the boat " +
                      $"door, east), {overTheBar} over the sandbar (the foot door, west).");
        }

        private static float DistanceToSandbar(Vector2 p)
        {
            Vector2 a = StPetersBuilder.SandbarFrom, b = StPetersBuilder.SandbarTo;
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + t * ab);
        }

        private static float DistanceToLanePocket(Vector2 p)
        {
            Vector2 a = StPetersBuilder.LanePocketFrom, b = StPetersBuilder.LanePocketTo;
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + t * ab);
        }

        private static float DistanceToBerth(Vector2 p)
        {
            Vector2 a = StPetersBuilder.BerthFrom, b = StPetersBuilder.BerthTo;
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + t * ab);
        }

        /// <summary>
        /// ⭐ The gate the ring exists to be, measured against the real hull ladder rather than asserted
        /// in prose. §5.1a: every skiff/punt-tier hull is ≤ 0.6 m, the first two WORKING hulls are
        /// 1.3–1.4 m, the dragger is 2.9 m — *"the island you start on becomes the island your big boat
        /// can never come home to."*
        ///
        /// <para><b>⚠ THE GATE MOVED OFF THE BERTH ON 2026-08-19, and this test moved with it.</b> It
        /// used to measure the ladder AT THE DOCK, which was a −1.0 m slip that bared twice a month.
        /// The owner then ruled the east dock wet at every tide, and no geometry can honour that and
        /// still gate the working hulls there: the region's tide range is 4.4 m and the whole gap
        /// between the arrival cape islander (1.40 m) and the lobster boat (1.30 m) is 0.10 m. Floating
        /// her at spring low floats every hull under her, necessarily.</para>
        ///
        /// <para><b>So the ladder is now measured where it still lives — the REEF RING</b>, which the
        /// ruling did not touch and which is the whole coast except one 16 m door. Every hull that
        /// wants the island anywhere but that door still meets §5.1a's apron, and the ordering there is
        /// exactly what it always was. <see cref="StPetersEastBerthTests"/> holds the door's own,
        /// different ladder (admission by BEAM through the cut, where the tanker is still barred at
        /// every state of tide).</para>
        /// </summary>
        [Test]
        public void TheReefRingStillGatesTheHullLadder_SkiffTierHomeWorkingHullsTideGated()
        {
            // The apron's OUTER edge — the shallowest thing a hull crossing the ring anywhere but the
            // door has to clear. Read from the region, never re-typed.
            float apron = StPetersBuilder.ReefShelfOuterElevation;

            var hulls = new[] { "Dory", "DoryOutboard", "Punt", "PuntUpgraded", "SportSkiff",
                                "SportSkiffTwin", "ConsoleSkiff", "LobsterBoat", "CapeIslander",
                                "SideDragger" };

            var report = new System.Text.StringBuilder(
                $"[st-peters] the reef apron at {apron:F2} m against the fleet:\n");
            float skiffTierWorst = 1f, workingHullBest = 0f;

            foreach (string name in hulls)
            {
                var hull = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Boats.BoatHullDef>(
                    $"Assets/_Project/Data/Boats/{name}.asset");
                if (hull == null) continue;

                float f = FractionOfCycleAfloat(apron, hull.DraughtMeters);
                bool skiffTier = hull.DraughtMeters <= 0.6f;
                if (skiffTier) skiffTierWorst = Mathf.Min(skiffTierWorst, f);
                else workingHullBest = Mathf.Max(workingHullBest, f);

                report.AppendLine($"  {name,-15} draught {hull.DraughtMeters:F2} m → over the apron " +
                                  $"{f,6:P1} of the cycle (needs the water above " +
                                  $"{apron + hull.DraughtMeters:F2} m)" +
                                  (skiffTier ? "   [skiff tier]" : "   [working hull]"));
            }

            Assert.Greater(skiffTierWorst, 0.5f,
                "every hull in the ≤ 0.6 m tier must cross the ring for most of the cycle — that tier " +
                "is the one you learn on, and the coast has to be reachable");
            Assert.Less(workingHullBest, skiffTierWorst,
                "a working hull must be gated HARDER than every skiff — otherwise the geography does " +
                "not separate the tier you learn on from the tier you graduate to, and the whole point " +
                "of §5.1a's 0.6 m cut is lost");

            Debug.Log(report.ToString());
        }

        /// <summary>
        /// SABOTAGE, MEASURED — and this one is a bug I actually shipped into the working tree before the
        /// tests caught it. <see cref="TidalTerrain.IslandProfile"/> composes four disjoint bands, and the
        /// tempting way to write it is a set of <c>Lerped</c> calls combined with <c>Mathf.Max</c>. That
        /// is wrong, because <c>Lerped</c> HOLDS its outer value for every distance past its own band: the
        /// beach term reads −1.0 m from its toe to the horizon, so <c>max</c> pins the ENTIRE seabed at
        /// the reef's inner depth and every hull in the game can cross anywhere.
        /// </summary>
        [Test]
        public void Sabotage_ComposingTheIslandBandsWithMax_FloodsTheWholeSeabedToShelfDepth()
        {
            float rx = StPetersBuilder.IslandRadius, fall = StPetersBuilder.IslandFalloff;
            float shelfEnd = rx + fall + StPetersBuilder.ReefShelfWidth;
            float wayOut = shelfEnd + 400f;      // open sea, far past the drop-off

            // What the shipped chain says out there…
            float correct = _terrain.IslandProfile(wayOut);
            Assert.AreEqual(StPetersBuilder.DeepHarbourElevation, correct, 0.01f,
                "far from the island the ground must be the deep floor");

            // …versus what a max() composition would have said. Each band's Lerped, evaluated out here:
            float beachTerm = StPetersBuilder.ReefShelfInnerElevation;   // Lerped holds its outer value
            float shelfTerm = StPetersBuilder.ReefShelfOuterElevation;   // …and so does the shelf's
            float dropTerm = StPetersBuilder.DeepHarbourElevation;
            float naive = Mathf.Max(beachTerm, Mathf.Max(shelfTerm, dropTerm));

            Assert.AreNotEqual(correct, naive,
                "SABOTAGE NOT DETECTED — if max() gave the same answer as the chain there would be no " +
                "reason to write the chain, and this test should go.");
            Assert.AreEqual(StPetersBuilder.ReefShelfInnerElevation, naive, 0.01f,
                "the naive composition should pin the open sea at the reef's INNER depth — that is the " +
                "failure mode, and it is worth stating exactly");

            float draught = DoryDraughtMetres();
            Assert.Greater(FractionOfCycleAfloat(naive, 2.9f), 0f,
                "…and the consequence: even a 2.9 m dragger would float over open sea it should never " +
                "reach, because the whole seabed had risen to the shelf");

            Debug.Log($"[st-peters] SABOTAGE — band composition: at {wayOut:F0} m from the centre the " +
                      $"chain gives {correct:F2} m (the floor); a max() of the three band terms gives " +
                      $"{naive:F2} m — the reef's inner depth, spread to the horizon. Dory draught " +
                      $"{draught:F2} m would then float everywhere, and so would the dragger.");
        }

        private static PaintedHeightMap Seabed() =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(
                "Assets/_Project/Data/Terrain/StPetersSeabed.asset");

        /// <summary>
        /// ⚠ The committed bake was DELETED with the 2026-07-30 island re-ruling: it was a machine bake
        /// of the old 450 × 260 m analytic island (confirmed not hand paint), and left in place the splat
        /// ground and the water would have rendered the old big island while gameplay used the new small
        /// one. The builder re-bakes automatically when the asset is missing (ADR 0028 wiring), so the
        /// owner's next "Build St Peters Scene" mints the new-coast bake; committing it re-arms these two
        /// guards. Until then they SKIP rather than fail — the guard's intent is "any committed bake must
        /// describe THIS island", not "a bake must exist while the coast is mid-re-ruling".
        /// </summary>
        private static PaintedHeightMap SeabedOrIgnore()
        {
            var map = Seabed();
            if (map == null)
                Assert.Ignore(
                    "no committed StPetersSeabed — deleted 2026-07-30 with the island re-ruling (it " +
                    "baked the old 450 × 260 island). Re-run Hidden Harbours ▸ Build St Peters Scene " +
                    "and commit the fresh bake to re-arm this guard.");
            return map;
        }

        /// <summary>
        /// ⭐ THE GUARD AGAINST THE DRIFT THAT ALREADY HAPPENED ONCE. The painted seabed is the shipped
        /// coast — <b>paint = sail</b> (ADR 0014), so the same map decides what the water draws AND where
        /// the player can wade. When the region grew to 760 × 520 m the committed map went on describing
        /// a 160 × 120 m world, and nothing said so: it decodes fine, it just describes somewhere else.
        ///
        /// <para>Checking the map's own rect against the <see cref="RegionDef"/> is the cheap half.
        /// Checking the TEXTURE's dimensions against the region's derived texel grid is the half that
        /// also catches Unity <b>silently downscaling</b> an oversized import — the failure mode where
        /// every count still matches and only a dimension assert notices.</para>
        /// </summary>
        [Test]
        public void TheCommittedSeabed_CoversTheRegion_AtTheRegionsOwnResolution()
        {
            var map = SeabedOrIgnore();
            var region = AssetDatabase();

            Assert.AreEqual(region.WorldCenter.x, map.WorldCenter.x, 0.01f, "seabed centre x vs the region");
            Assert.AreEqual(region.WorldCenter.y, map.WorldCenter.y, 0.01f, "seabed centre y vs the region");
            Assert.AreEqual(region.WorldSizeMeters.x, map.WorldSize.x, 0.01f,
                "the seabed must cover the WHOLE region — a smaller rect means the coast the player " +
                "sails is not the coast the region is");
            Assert.AreEqual(region.WorldSizeMeters.y, map.WorldSize.y, 0.01f);

            var tex = map.HeightTexture;
            Assert.IsNotNull(tex, "the seed must reference its external height PNG");
            Assert.IsTrue(tex.isReadable,
                "the height texture must be CPU-readable or the sim cannot decode it at all (ADR 0014)");

            Assert.AreEqual(region.SeabedTexels.x, tex.width,
                $"the committed PNG is {tex.width} px wide but the region derives " +
                $"{region.SeabedTexels.x} — either the bake is stale, or Unity DOWNSCALED an oversized " +
                "import and the only thing that would ever notice is this assert.");
            Assert.AreEqual(region.SeabedTexels.y, tex.height, "…and its height");

            Assert.LessOrEqual(Mathf.Max(tex.width, tex.height), RegionDef.MaxSeabedTexels,
                "over the cap the import is downscaled behind your back");

            // The encoding range must BRACKET the terrain, or the deepest water and the highest land are
            // both clipped to the same value and the coast flattens at its extremes.
            Assert.LessOrEqual(map.MinElevation, StPetersBuilder.DeepHarbourElevation,
                "R=0 must reach at least the deep-harbour floor");
            Assert.GreaterOrEqual(map.MaxElevation, StPetersBuilder.IslandElevation,
                "R=1 must reach at least the island plateau");

            float texelX = map.WorldSize.x / tex.width, texelY = map.WorldSize.y / tex.height;
            Assert.AreEqual(texelX, texelY, 0.01f,
                "the texels must be SQUARE — a stretched grid samples the two axes at different " +
                "densities, which is the bug #320 removed");

            Debug.Log($"[st-peters] committed seabed: {tex.width} × {tex.height} texels over " +
                      $"{map.WorldSize.x} × {map.WorldSize.y} m = {texelX:F2} m/texel, elevation " +
                      $"{map.MinElevation}..{map.MaxElevation} m, readable={tex.isReadable}, " +
                      $"{tex.width * tex.height * (tex.format == TextureFormat.R16 ? 2 : 1) / 1024} KiB {tex.format}.");
        }

        /// <summary>
        /// …and it must be THIS coast, not merely a correctly-sized map. Since terrain PR 5 B the committed
        /// seabed is St Peters' ground file imported (<c>ground.stp_island</c>: pass 9's base, the package's
        /// asks and the game's own; <see cref="StPetersGroundFileImportTests"/> pins every code), no longer a
        /// bake of the analytic terrain. The sim's decode of it (<see cref="PaintedHeightMap.Field"/>) is
        /// compared with that import at the points the bake was checked at — island, bar crest, channel bed,
        /// open floor, the mooring — to one R16 step. Where the analytic ground parts from it is reported, not
        /// judged: the sim sails the analytic ground until it switches to the painted one (T11).
        /// </summary>
        [Test]
        public void TheCommittedSeabed_DecodesToTheGroundFilesImport()
        {
            var map = SeabedOrIgnore();
            PaintedHeightField field = map.Field;
            Assert.IsNotNull(field, "the height texture must decode (readable + linear)");
            var import = StPetersTerrainPlan.Import(StPetersTerrainPlan.LoadPlan());
            Assert.IsNotNull(import, "St Peters' terrain plan names no ground file");

            // One R16 step over the encoded range, plus a hair for the float decode.
            double tolerance = (map.MaxElevation - (double)map.MinElevation) / 65535.0 + 1e-4;

            var probes = new (string what, Vector2 p)[]
            {
                ("island interior", StPetersBuilder.IslandCenter),
                ("bar crest", Vector2.Lerp(StPetersBuilder.SandbarFrom, StPetersBuilder.SandbarTo, 0.3f)),
                ("channel bed", Vector2.Lerp(StPetersBuilder.SandbarFrom, StPetersBuilder.SandbarTo,
                                             StPetersBuilder.ChannelAlong)),
                ("open floor N", new Vector2(0f, 230f)),
                ("open floor E", new Vector2(360f, 0f)),
                ("the mooring", new Vector2(StPetersBuilder.DockZonePos.x, StPetersBuilder.DockZonePos.y)),
            };

            var report = new System.Text.StringBuilder(
                "[st-peters] committed seabed vs its ground file's import (and the analytic coast, reported):\n");
            foreach (var (what, p) in probes)
            {
                double ground = import.Bilinear(import.E, p.x, p.y);
                float painted = field.ElevationAt(p);
                float analytic = _terrain.ElevationAtZones(p);
                report.AppendLine($"  {what,-16} {p}  import {ground,8:F4} m  painted {painted,8:F4} m " +
                                  $" Δ {System.Math.Abs(painted - ground):F5} m;  analytic {analytic,6:F2} m");
                Assert.AreEqual(ground, painted, tolerance,
                    $"{what}: the committed seabed disagrees with its ground file's import by more than one " +
                    "R16 step — the map is not this ground, so what the shader draws is not the island the " +
                    "file describes (write the maps again: Hidden Harbours ▸ World ▸ Terrain Plan…).");
            }

            Debug.Log(report + $"  tolerance {tolerance:F5} m (one R16 step over " +
                      $"{map.MaxElevation - map.MinElevation} m + the float decode).");
        }
    }
}
