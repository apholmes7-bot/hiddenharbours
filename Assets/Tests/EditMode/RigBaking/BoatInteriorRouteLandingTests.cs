using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// <b>A placed route end must stand on the floor it names, or the route is refused — loudly, per
    /// link.</b> The reader places a companionway from its opening and a ladder leg from its base;
    /// <see cref="BoatInteriorRouteLanding"/> asks whether each end is somewhere she can stand, in plan
    /// AND in height. Floors here are built the way the importer builds them — levels as the reader
    /// makes them, deck areas through <see cref="DeckArea.From"/>, the one builder — so no test pins a
    /// bake the pipeline does not perform.
    ///
    /// <para>The bar is this file's own: 0.1 m, written here. A guard never asks the code for its
    /// tolerance.</para>
    /// </summary>
    public sealed class BoatInteriorRouteLandingTests
    {
        const float Tolerance = 0.1f;

        [Test]
        public void OnlyTheCarriersStairsAndTheCapesStepOverrideTheHullReach()
        {
            var overrides = new System.Collections.Generic.List<string>();
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:BoatInteriorDef"))
            {
                var def = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatInteriorDef>(
                    UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                foreach (var route in def.Routes ?? System.Array.Empty<BoatInteriorRoute>())
                {
                    if (route.FromReach.Equals(default(BoatInteriorRoute.EndReach))
                        && route.ToReach.Equals(default(BoatInteriorRoute.EndReach))) continue;
                    Assert.Greater(route.FromReach.RadiusMetres, def.RouteEndReach);
                    Assert.Greater(route.ToReach.RadiusMetres, def.RouteEndReach);
                    overrides.Add(def.Id + " " + route.Id);
                }
            }
            CollectionAssert.AreEquivalent(new[] { "interior.lobster_carrier_iso companion",
                                                   "interior.cape_islander_iso companionway" }, overrides);
        }

        /// <summary>The Cape's bow cabin has a floor hardly deeper than a step. The foot of its step must take her across
        /// its whole width, and come alive again from the far edge of that floor straight ahead: or she who goes down and
        /// turns about is held below.</summary>
        [Test]
        public void TheCapesStepTakesHerBackUp_WhenSheTurnsAboutOnTheBowCabinsFloor()
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatInteriorDef>(
                "Assets/_Project/Data/Boats/Interiors/CapeIslanderIso.asset");
            BoatInteriorRoute step = System.Array.Find(def.Routes, r => r.Id == "companionway");
            var (centre, radius) = step.CatchAt(false, def);
            var cuddy = System.Array.Find(def.Levels, l => l.Id == "cuddy_sole");
            float back = float.PositiveInfinity, front = float.NegativeInfinity;
            foreach (Vector2 p in cuddy.Outline) { back = Mathf.Min(back, p.y); front = Mathf.Max(front, p.y); }
            foreach (float aside in new[] { -0.069f, 0f, 0.07f, 0.2f })
                Assert.LessOrEqual(Vector2.Distance(new Vector2(step.ToPoint.x + aside, back), centre), radius, $"{aside} m aside of the step");
            Assert.Greater(Vector2.Distance(new Vector2(step.ToPoint.x, front), centre), radius + def.RouteEndReach, "straight ahead of the step");
            foreach (string id in new[] { "bunk", "bunk_starboard" })
                Assert.Greater(Vector2.Distance(System.Array.Find(def.Anchors, a => a.Id == id).ReachPoint, centre), radius + def.RouteEndReach, id);
        }

        /// <summary>The foot of the carrier's stairs has two bounds, and little room between them. It must span
        /// her cuddy's floor from the bunk side to the hull, or a player walks past it. And both bunks' stands
        /// must lie outside the distance at which the stair comes alive again (its reach and the hull's), or
        /// she would have to leave a bunk before she could go up.</summary>
        [Test]
        public void TheCarriersFootSpansHerCuddy_AndBothBunksStandClearOfIt()
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatInteriorDef>(
                "Assets/_Project/Data/Boats/Interiors/LobsterCarrierIso.asset");
            var (centre, radius) = System.Array.Find(def.Routes, r => r.Id == "companion").CatchAt(false, def);
            var cuddy = System.Array.Find(def.Levels, l => l.Id == "below");
            int floor = 0;
            for (float x = 0.9f; x < 1.4f; x += 0.001f)
            {
                var at = new Vector2(x, centre.y);
                if (!BoatCabinWalkMath.IsStandable(cuddy, at)) continue;
                floor++;
                Assert.LessOrEqual(Vector2.Distance(at, centre), radius, $"she passes the foot at x {x:0.000}");
            }
            Assert.Greater(floor, 100, "the cuddy is a quarter of a metre wide at the foot");
            foreach (string id in new[] { "berth_aft", "berth_v" })
            {
                Vector2 stand = System.Array.Find(def.Anchors, a => a.Id == id).ReachPoint;
                Assert.Greater(Vector2.Distance(stand, centre), radius + def.RouteEndReach, id);
            }
        }

        static BoatInteriorLevel Level(string id, float x0, float x1, float y0, float y1, float z) =>
            new BoatInteriorLevel
            {
                Id = id,
                SoleZMeters = z,
                Outline = new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) },
            };

        static DeckArea Flat(string id, float x0, float x1, float y0, float y1, float z) =>
            DeckArea.From(id, DeckAreaKind.Deck, new[]
            {
                new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z),
            });

        static BoatInteriorRoute Placed(string id, string from, Vector3 fromPoint, string to, Vector3 toPoint) =>
            new BoatInteriorRoute
            {
                Id = id,
                FromLevel = from,
                ToLevel = to,
                FromPoint = fromPoint,
                ToPoint = toPoint,
                Placed = true,
            };

        // A house sole over a cuddy, the reader fixture's two levels.
        static BoatInteriorLevel[] HouseAndCuddy() => new[]
        {
            Level("house_sole", -1.2f, 1.2f, 0.6f, 2.4f, 1.1f),
            Level("cuddy_sole", -0.9f, 0.9f, 2.5f, 3.6f, 0.4f),
        };

        [Test]
        public void AStairWhoseEndsStandOnTheirFloors_Lands()
        {
            BoatInteriorRoute stair = Placed("house_to_cuddy", "house_sole", new Vector3(-0.1f, 1.9f, 1.1f),
                                             "cuddy_sole", new Vector3(-0.1f, 2.7f, 0.4f));

            var refused = BoatInteriorRouteLanding.Land("interior.test", new[] { stair }, HouseAndCuddy(), null, Tolerance);

            Assert.IsEmpty(refused, string.Join(" | ", refused));
            Assert.IsTrue(stair.Placed, stair.NotPlacedBecause);
            Assert.IsEmpty(stair.NotPlacedBecause);
        }

        [Test]
        public void AnEndHalfAMetreOffItsFloorInHeight_IsRefusedWithTheMetres()
        {
            BoatInteriorRoute stair = Placed("house_to_cuddy", "house_sole", new Vector3(-0.1f, 1.9f, 1.1f),
                                             "cuddy_sole", new Vector3(-0.1f, 2.7f, 0.9f));

            var refused = BoatInteriorRouteLanding.Land("interior.test", new[] { stair }, HouseAndCuddy(), null, Tolerance);

            Assert.AreEqual(1, refused.Count, string.Join(" | ", refused));
            Assert.IsFalse(stair.Placed);
            StringAssert.Contains("its to end", stair.NotPlacedBecause);
            StringAssert.Contains("'cuddy_sole'", stair.NotPlacedBecause);
            StringAssert.Contains("+0.50 m in height", stair.NotPlacedBecause);
            StringAssert.Contains("house_to_cuddy", refused[0]);
            StringAssert.Contains("interior.test", refused[0]);
        }

        /// <summary>
        /// <b>The 53's flybridge ladder (Phase A, A1).</b> Its head names <c>bridge_sole</c> at the
        /// right height, but in plan it stands half a metre aft of that deck — over the aft deck, 0.2 m
        /// lower. The old law checked height alone and passed it; a walk that trusted it would stand her
        /// in the air. The refusal must name the deck, the metres, and what is really under her.
        /// </summary>
        [Test]
        public void ALadderHeadThatNamesOneDeckButStandsOverAnother_IsRefusedNamingBoth()
        {
            DeckArea[] decks =
            {
                Flat("mezzanine", -2f, 2f, -7f, -4f, 1.78f),
                Flat("aft_deck", -2f, 2f, -6.5f, -4.8f, 4.66f),
                Flat("bridge_sole", -1.5f, 1.5f, -4.8f, -1f, 4.86f),
            };
            BoatInteriorRoute ladder = Placed("flybridge_ladder", "mezzanine", new Vector3(1.3f, -5.3f, 1.78f),
                                              "bridge_sole", new Vector3(1.3f, -5.3f, 4.86f));

            var refused = BoatInteriorRouteLanding.Land("interior.sf_conv", new[] { ladder },
                                                        new BoatInteriorLevel[0], decks, Tolerance);

            Assert.AreEqual(1, refused.Count, string.Join(" | ", refused));
            Assert.IsFalse(ladder.Placed);
            string why = ladder.NotPlacedBecause;
            StringAssert.DoesNotContain("its from end", why, "the foot stands on the mezzanine: " + why);
            StringAssert.Contains("its to end", why);
            StringAssert.Contains("'bridge_sole' by 0.50 m in plan", why);
            StringAssert.Contains("'aft_deck' at 4.66 m", why);
        }

        [Test]
        public void AnEndNamingAFloorHerHullDoesNotHave_IsRefused()
        {
            BoatInteriorRoute withNoDeckDef = Placed("boat_deck_ladder", "house_sole", new Vector3(0f, 1f, 1.1f),
                                                     "boat_deck", new Vector3(0f, 1f, 3.5f));
            BoatInteriorRoute withADeckDef = Placed("boat_deck_ladder", "house_sole", new Vector3(0f, 1f, 1.1f),
                                                    "boat_deck", new Vector3(0f, 1f, 3.5f));

            BoatInteriorRouteLanding.Land("interior.test", new[] { withNoDeckDef }, HouseAndCuddy(), null, Tolerance);
            BoatInteriorRouteLanding.Land("interior.test", new[] { withADeckDef }, HouseAndCuddy(),
                                          new[] { Flat("aft_deck", -1f, 1f, -2f, 0f, 1.5f) }, Tolerance);

            Assert.IsFalse(withNoDeckDef.Placed);
            StringAssert.Contains("no deck def", withNoDeckDef.NotPlacedBecause);
            Assert.IsFalse(withADeckDef.Placed);
            StringAssert.Contains("neither a level of this interior nor a deck area", withADeckDef.NotPlacedBecause);
        }

        [Test]
        public void ARouteTheReaderLeftUnplaced_KeepsTheReadersReasonAndIsNotReported()
        {
            var bulkhead = new BoatInteriorRoute
            {
                Id = "cuddy_companionway",
                FromLevel = "house_sole",
                ToLevel = "cuddy_sole",
                Placed = false,
                NotPlacedBecause = "its opening names a bulkhead line (at_y), not a hole with a run to walk",
            };

            var refused = BoatInteriorRouteLanding.Land("interior.test", new[] { bulkhead }, HouseAndCuddy(), null, Tolerance);

            Assert.IsEmpty(refused);
            Assert.IsFalse(bulkhead.Placed);
            StringAssert.Contains("at_y", bulkhead.NotPlacedBecause);
        }

        [Test]
        public void AnUnsetWalkTunable_ReadsAsItsDefault_AndAnOwnerValueStands()
        {
            var def = ScriptableObject.CreateInstance<BoatInteriorDef>();
            try
            {
                def.FloorToleranceMetres = 0f;
                def.RouteEndReachMetres = -1f;
                Assert.Greater(def.FloorTolerance, 0f, "an absent tolerance must never read as zero");
                Assert.Greater(def.RouteEndReach, 0f, "an absent reach must never read as zero");

                def.FloorToleranceMetres = 0.25f;
                def.RouteEndReachMetres = 0.6f;
                Assert.AreEqual(0.25f, def.FloorTolerance, 1e-6f);
                Assert.AreEqual(0.6f, def.RouteEndReach, 1e-6f);
            }
            finally
            {
                Object.DestroyImmediate(def);
            }
        }
    }
}
