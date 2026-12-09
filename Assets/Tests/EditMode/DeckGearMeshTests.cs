using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Tools.RigBaking;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The deck gear stands on a mesh hull as part of her, not as a picture laid over her.</b>
    ///
    /// <para>The pot boats' crates were an eight-facing sheet cut by the deck split at their middle (only the lid
    /// survived), and the pot at the hauler one front-on picture. These hold the pieces that make them meshes:
    /// the footprint corner a picture crate publishes as its depth, the fleet rows and their ids, the crate rig's
    /// mesh contract, the trap rig's in-memory reconstruction, the pot days' footprint against the rig, and the
    /// deck flag reaching the facet renderer.</para>
    /// </summary>
    public class DeckGearMeshTests
    {
        static readonly Regex HullPropId = new Regex(@"\Ahullprop\.[a-z0-9]+(_[a-z0-9]+)*\z");

        // ---- the footprint corner ---------------------------------------------------------------------

        [Test]
        public void AZeroFootprintIsTheCentre()
        {
            var c = new Vector3(0.3f, -1.2f, 0.4f);
            foreach (float h in new[] { 0f, 45f, 133f, 270f, 311f })
                Assert.AreEqual(c, DeckFootprintMath.NearestCorner(c, Vector2.zero, h));
        }

        [Test]
        public void TheCornerIsTheLowestOnThePlanAtEveryHeading()
        {
            var c = new Vector3(0.2f, -0.8f, 0.35f);
            var fp = new Vector2(0.72f, 0.56f);
            for (float h = 0f; h < 360f; h += 7.5f)
            {
                Vector3 got = DeckFootprintMath.NearestCorner(c, fp, h);
                Assert.AreEqual(c.z, got.z, "the corner keeps the crate's height");
                float best = float.MaxValue;
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sy in new[] { -1f, 1f })
                        best = Mathf.Min(best, DeckFootprintMath.PlanDepth(
                            new Vector2(c.x + sx * fp.x * 0.5f, c.y + sy * fp.y * 0.5f), h));
                Assert.AreEqual(best, DeckFootprintMath.PlanDepth(new Vector2(got.x, got.y), h), 1e-5f,
                    $"at heading {h} the published corner is not the one nearest the camera");
                Assert.LessOrEqual(DeckFootprintMath.PlanDepth(new Vector2(got.x, got.y), h),
                                   DeckFootprintMath.PlanDepth(new Vector2(c.x, c.y), h) + 1e-6f,
                    "the corner is never behind the middle");
            }
        }

        [Test]
        public void BowNorthPublishesTheSternCorner()
        {
            // Bow north: the camera looks north, so the stern edge (lower y) is nearest it.
            Vector3 got = DeckFootprintMath.NearestCorner(Vector3.zero, new Vector2(0.72f, 0.56f), 0f);
            Assert.AreEqual(-0.28f, got.y, 1e-6f);
            Assert.AreEqual(0f, got.x, 1e-6f, "square to the camera, either side edge is as near; the middle of it is kept");
        }

        [Test]
        public void ThePictureCrateUsesTheFootprintCorner()
        {
            var sole = new Vector3(0.5f, -1f, 0.3f);
            Assert.AreEqual(DeckFootprintMath.NearestCorner(sole, new Vector2(0.72f, 0.56f), 311f),
                            NpcPotDeck.CrateDepthPoint(sole, new Vector2(0.72f, 0.56f), 311f));
            Assert.AreEqual(sole, NpcPotDeck.CrateDepthPoint(sole, Vector2.zero, 311f));
        }

        // ---- the fleet ---------------------------------------------------------------------------------

        [Test]
        public void TheFleetRowsAreWellFormedAndApartFromTheBoatFittings()
        {
            var all = DeckGearMeshFleet.All;
            Assert.AreEqual(5, all.Count, "the crate, the pot dry and wet, and the two stack pieces");
            Assert.AreEqual(all.Count, all.Select(p => p.Key).Distinct().Count(), "keys are unique");
            Assert.AreEqual(all.Count, all.Select(p => p.PropId).Distinct().Count(), "ids are unique");
            Assert.AreEqual(all.Count, all.Select(p => p.AssetPath).Distinct().Count(), "assets are unique");
            foreach (FleetProp p in all)
            {
                StringAssert.IsMatch(HullPropId.ToString(), p.PropId, $"{p.Key}: ids are hullprop.snake_case");
                StringAssert.StartsWith(DeckGearMeshFleet.PropFolder + "/", p.AssetPath);
                StringAssert.EndsWith(".asset", p.AssetPath);
                Assert.IsTrue(File.Exists(Path.Combine(RigCatalog.RepoRoot, p.ScriptPath)), $"{p.Key}: {p.ScriptPath}");
                Assert.IsEmpty(p.WornBy, $"{p.Key}: deck gear is worn through the pot-day and trap Defs");
                CollectionAssert.Contains(p.Extraction.PrerequisiteRigKeys, DeckGearMeshFleet.TurntableKey);
                Assert.IsFalse(HullPropFleet.All.Any(b => b.Key == p.Key || b.PropId == p.PropId || b.AssetPath == p.AssetPath),
                    $"{p.Key} must stay out of HullPropFleet.All (its tests pin that table)");
            }
            Assert.AreEqual("hullprop.deck_crate", DeckGearMeshFleet.Crate.PropId);
            Assert.AreEqual("hullprop.lobster_pot_wood", DeckGearMeshFleet.PotDry.PropId);
            Assert.AreEqual("hullprop.lobster_pot_wood_wet", DeckGearMeshFleet.PotWet.PropId);
            Assert.AreEqual("hullprop.lobster_pot_rigging", DeckGearMeshFleet.PotRigging.PropId);
            Assert.AreEqual("hullprop.lobster_pot_far_tier", DeckGearMeshFleet.PotFarTier.PropId);
        }

        // ---- the rigs ----------------------------------------------------------------------------------

        [Test]
        public void TheCrateRigExportsTheWholeMeshContract()
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            DeckCrateSheetBaker.Install(host);
            const string g = DeckCrateSheetBaker.GlobalName;
            foreach (string sym in new[] { "MATS", "GAIN", "BIAS", "LN", "BAYER", "KEY", "PX", "defaultElev", "pivot" })
                Assert.IsTrue(host.EvaluateBool($"typeof {g}.{sym} !== 'undefined'"), $"DeckCrate.{sym} is exported");
            Assert.Greater(host.EvaluateNumber($"{g}.faces().length"), 0);
            Assert.AreEqual(0, host.EvaluateNumber($"{g}.faces().filter(function(f){{return !{g}.MATS[f.mat];}}).length"),
                "every face names a material in MATS");
            Assert.AreEqual(host.EvaluateNumber($"{g}.cx"), host.EvaluateNumber($"{g}.pivot.x"));
            Assert.AreEqual(host.EvaluateNumber($"{g}.cy"), host.EvaluateNumber($"{g}.pivot.y"));
            Assert.AreEqual(host.EvaluateNumber($"{g}.PX_PER_M"), host.EvaluateNumber($"{g}.PX"));
            Assert.AreEqual(host.EvaluateNumber($"{g}.DIMS.length"), host.EvaluateNumber($"{g}.footprint()[0]"));
            Assert.AreEqual(host.EvaluateNumber($"{g}.DIMS.width"), host.EvaluateNumber($"{g}.footprint()[1]"));
        }

        [Test]
        public void EveryRowExtracts()
        {
            foreach (FleetProp p in DeckGearMeshFleet.All)
            {
                using IRigScriptHost host = RigScriptHostFactory.Create();
                RigMeshData data = RigMeshExtractor.ExtractFrom(host, p.ScriptPath, p.GlobalName, p.Extraction);
                Assert.Greater(data.Faces.Count, 0, $"{p.Key}: no faces");
                Assert.Greater(data.Materials.Count, 0, $"{p.Key}: no materials");
                Assert.AreEqual(32, data.PxPerMetre, $"{p.Key}: the project's pixel lock");
            }
        }

        [Test]
        public void ThePotRigExportsTheWholeMeshContract()
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            InstallPotRig(host);
            const string g = DeckGearMeshFleet.PotGlobalName;
            foreach (string sym in new[] { "GAIN", "BIAS", "LN", "BAYER", "KEY", "PX", "defaultElev", "pivot" })
                Assert.IsTrue(host.EvaluateBool($"typeof {g}.{sym} !== 'undefined'"), $"DeckPot.{sym} is exported");
            foreach (string wet in new[] { "false", "true" })
            {
                Assert.Greater(host.EvaluateNumber($"{g}.faces({wet}).length"), 0);
                Assert.AreEqual(0, host.EvaluateNumber(
                    $"{g}.faces({wet}).filter(function(f){{return !{g}.mats({wet})[f.mat];}}).length"),
                    "every face names a material in mats()");
            }
            Assert.AreEqual(host.EvaluateNumber($"{g}.DIMS.l"), host.EvaluateNumber($"{g}.footprint()[0]"));
            Assert.AreEqual(host.EvaluateNumber($"{g}.DIMS.w"), host.EvaluateNumber($"{g}.footprint()[1]"));
        }

        [Test]
        public void ThePotIsTrueSizeAndItsMembersAreAtLeastTwoPixels()
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            InstallPotRig(host);
            const string g = DeckGearMeshFleet.PotGlobalName;
            double length = host.EvaluateNumber($"{g}.DIMS.l"), px = host.EvaluateNumber($"{g}.PX");
            Assert.That(length, Is.InRange(0.9, 1.2), "a traditional wooden pot is 0.9 to 1.2 m long");
            // A member under two pixels across merges with its neighbour at game zoom (the 2026-12-08 plates).
            Assert.GreaterOrEqual(2 * host.EvaluateNumber($"{g}.DIMS.lath") * px, 2.0, "a lath is at least two pixels wide");
            Assert.GreaterOrEqual(2 * host.EvaluateNumber($"{g}.DIMS.bow") * px, 2.0, "a bow is at least two pixels wide");
        }

        private static void InstallPotRig(IRigScriptHost host)
        {
            RigCatalog.InstallModule(host, RigCatalog.Get(DeckGearMeshFleet.TurntableKey));
            host.Execute(File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, DeckGearMeshFleet.PotRigPath)));
        }

        // ---- where the pot is landed ------------------------------------------------------------------

        [Test]
        public void ThePotIsLandedInTheMiddleOfTheWashboardAtItsHeight()
        {
            var deck = ScriptableObject.CreateInstance<BoatDeckDef>();
            try
            {
                deck.Areas = new[]
                {
                    DeckArea.From("sole", DeckAreaKind.Deck, new[]
                        { new Vector3(-1f, -3f, 0.5f), new Vector3(1f, -3f, 0.5f), new Vector3(1f, 2f, 0.5f), new Vector3(-1f, 2f, 0.5f) }),
                    DeckArea.From("washboard_starboard", DeckAreaKind.Washboard, new[]
                        { new Vector3(1.2f, -3f, 1.2f), new Vector3(1.6f, -3f, 1.2f), new Vector3(1.6f, 2f, 1.2f), new Vector3(1.2f, 2f, 1.2f) }),
                    DeckArea.From("washboard_port", DeckAreaKind.Washboard, new[]
                        { new Vector3(-1.6f, -3f, 1.1f), new Vector3(-1.2f, -3f, 1.1f), new Vector3(-1.2f, 2f, 1.1f), new Vector3(-1.6f, 2f, 1.1f) }),
                };
                Vector3 star = NpcPotDeck.PotRestPoint(deck, new Vector2(0.9f, -1.5f), 0f);
                Assert.AreEqual(1.4f, star.x, 1e-4f, "the middle of the starboard strip");
                Assert.AreEqual(-1.5f, star.y, 1e-4f, "at the station asked");
                Assert.AreEqual(1.2f, star.z, 1e-4f, "at the washboard's own height");
                Assert.AreEqual(1.1f, NpcPotDeck.PotRestPoint(deck, new Vector2(-0.9f, 0f), 0f).z, 1e-4f, "port lands on port");
                Vector3 offEnd = NpcPotDeck.PotRestPoint(deck, new Vector2(0.9f, 5f), 0f);
                Assert.AreEqual(1.6f - 0.56f, NpcPotDeck.PotRestPoint(deck, new Vector2(0.9f, -1.5f), 0.56f).x, 1e-4f,
                    "a pot laid across the rail stands with its outer end flush with the rail's outer edge");
                Assert.AreEqual(-(1.6f - 0.56f), NpcPotDeck.PotRestPoint(deck, new Vector2(-0.9f, 0f), 0.56f).x, 1e-4f, "and to port");
                Assert.AreEqual(0.5f, offEnd.z, 1e-4f, "no washboard there: on the sole");
            }
            finally { UnityEngine.Object.DestroyImmediate(deck); }
        }

        [Test]
        public void EveryLobsterDeckLandsThePotOnItsOwnRail()
        {
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:BoatDeckDef", new[] { "Assets/_Project/Data/Boats/Decks" }))
            {
                var deck = AssetDatabase.LoadAssetAtPath<BoatDeckDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (deck == null || !deck.name.StartsWith("Lobster") || !deck.HasWashboards()) continue;
                n++;
                var station = new Vector2(1.3f, -1.55f);
                Assert.IsTrue(NpcPotDeck.TryWashboardMiddle(deck, station, out Vector3 rail), $"{deck.name}: no starboard washboard at {station}");
                int hint = 0;
                deck.ClampToWalkable(station, ref hint, out float sole);
                Assert.Greater(rail.z, sole + 0.2f, $"{deck.name}: the rail stands above the sole");
                Assert.Greater(rail.x, 0.9f, $"{deck.name}: the rail is outboard");
            }
            Assert.Greater(n, 0, "no lobster deck with washboards");
        }

        // ---- the data ----------------------------------------------------------------------------------

        [Test]
        public void CrateStowingPotDaysCarryTheRigFootprint()
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            DeckCrateSheetBaker.Install(host);
            var rig = new Vector2((float)host.EvaluateNumber("DeckCrate.footprint()[0]"),
                                  (float)host.EvaluateNumber("DeckCrate.footprint()[1]"));
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:NpcPotDayDef"))
            {
                var day = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (day == null || !day.StowAsCrates) continue;
                n++;
                Assert.AreEqual(rig.x, day.DeckCrateFootprintMeters.x, 1e-5f, day.name);
                Assert.AreEqual(rig.y, day.DeckCrateFootprintMeters.y, 1e-5f, day.name);
                if (day.DeckCrateMesh != null)
                {
                    Assert.AreEqual(DeckGearMeshFleet.Crate.PropId, day.DeckCrateMesh.Id, day.name);
                    Assert.IsTrue(day.DeckCrateMesh.FlatTones && day.DeckCrateMesh.StandsOnDeck, day.name);
                }
            }
            Assert.Greater(n, 0, "no pot day stows as crates");
        }

        [Test]
        public void AnyAssignedPotMeshIsTheBakedDeckGear()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:TrapDef"))
            {
                var trap = AssetDatabase.LoadAssetAtPath<TrapDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (trap == null) continue;
                foreach (HullPropMeshDef m in new[] { trap.PotMesh, trap.PotMeshWet })
                {
                    if (m == null) continue;
                    Assert.AreEqual(DeckGearMeshBaker.LobsterTrapId, trap.Id, $"{trap.name}: only the bow-top pot is baked");
                    Assert.IsTrue(m.FlatTones && m.StandsOnDeck, $"{trap.name}: {m.Id}");
                }
            }
        }

        // ---- the renderer ------------------------------------------------------------------------------

        [Test]
        public void TheDeckFlagReachesTheFacetRenderer()
        {
            var def = ScriptableObject.CreateInstance<HullPropMeshDef>();
            try
            {
                def.Ramps = Array.Empty<HullMeshDef.Ramp>();
                Assert.IsFalse(IsoFacetHullPresentationService.ToPropSetup(def).StandsOnDeck, "off by default: oars and engines");
                def.StandsOnDeck = true;
                Assert.IsTrue(IsoFacetHullPresentationService.ToPropSetup(def).StandsOnDeck);
            }
            finally { UnityEngine.Object.DestroyImmediate(def); }
        }
    }
}
