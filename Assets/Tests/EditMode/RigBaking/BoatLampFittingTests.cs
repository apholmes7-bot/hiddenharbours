using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// <b>Every boat light starts at a fitting bolted to her hull</b> (owner, 2026-12-15: "its one beam
    /// from between windows and not an actual mounted light"). For every hull in the fleet that
    /// declares lamps:
    /// <list type="bullet">
    /// <item>every lamp but the cabin glow has a fitting (searchlight, sidelight box, lantern) whose lens
    /// is ON the lamp's point;</item>
    /// <item>that fitting's post meets her hull mesh within the set's mount tolerance, so a lamp cannot
    /// float off the boat;</item>
    /// <item>the light itself (each glow, and the searchlight's beam) starts at that lens at all eight
    /// headings and under heel and trim, through the same helpers the game uses.</item>
    /// </list>
    /// The pre-fix beam (the lamp's x/y on the boat's flat plane, height dropped) fails the third check by
    /// metres; a lamp with no body fails the first.
    /// </summary>
    public class BoatLampFittingTests
    {
        static readonly string[] RedrawnKits = new[] { "hullmesh.cape_islander_iso" }
            .Concat(LobsterVariantFleet.All.Where(v => v.Redrawn).Select(v => v.MeshId)).ToArray();

        static readonly string[] RoofKits =
            RedrawnKits.Concat(new[] { "hullmesh.lobster_carrier_iso", "hullmesh.mussel_boat_iso" }).ToArray();

        /// <summary>A redrawn boat's mast goes up with her roof; her stern light stands on the taffrail and stays, body and all.</summary>
        [Test]
        public void WhereTheHullLightsStay_OnlyTheirOwnBodiesAreLeftBehind()
        {
            var set = Set();
            var stay = LampedHulls().Where(h => set.HullLightsStay(h.Id)).ToArray();
            CollectionAssert.AreEquivalent(RedrawnKits,
                stay.Select(h => h.Id));
            CollectionAssert.AreEquivalent(stay.Select(h => h.Id),
                BoatLampFittingBaker.FirstMountChoices().Where(c => c.HullLightsStay).Select(c => c.HullId));
            foreach (var hull in stay)
            {
                var stern = hull.Lamps.Single(l => l.Kind == HullLampKind.SternLight).RigLocalMetres;
                var onHull = HullLampFittings.StayingDefFor(hull, set);
                Assert.IsTrue(onHull != null && onHull.IsUsable(), hull.Id);
                Bounds b = onHull.Mesh.bounds;
                Assert.Less((b.ClosestPoint(stern) - stern).magnitude, .01f, hull.Id);
                Assert.Less(b.size.magnitude, 1f, hull.Id + ": something of the mast was left with the stern light");
            }
            Assert.IsNull(HullLampFittings.StayingDefFor(LampedHulls().Single(h => h.Id == "hullmesh.mussel_boat_iso"), set));
        }

        [Test]
        public void OnlyTheRoofMountedKitsLiftWithTheHouse()
        {
            var set = Set();
            CollectionAssert.AreEquivalent(RoofKits,
                LampedHulls().Where(h => set.LiftsWithRoof(h.Id)).Select(h => h.Id));
        }

        [Test]
        public void FreshMountChoicesLiftOnlyTheRoofKits()
        {
            var choices = BoatLampFittingBaker.FirstMountChoices();
            CollectionAssert.AreEquivalent(RoofKits,
                choices.Where(c => c.LiftWithRoof).Select(c => c.HullId));
        }

        const string BoatsFolder = "Assets/_Project/Data/Boats";

        [Test]
        public void MusselBoatLightsBothDrawnFloodsWithoutAddingAnotherFitting()
        {
            var set = Set();
            var hull = LampedHulls().Single(h => h.Id == "hullmesh.mussel_boat_iso");
            var heads = HullLampFittings.WorkLightsOf(set, hull.Id).OrderBy(h => h.LensMetres.x).ToArray();
            Assert.AreEqual(2, heads.Length);
            var shape = SidelightMountProbe.HullShape.Of(hull.Mesh);
            for (int i = 0; i < heads.Length; i++)
            {
                Assert.AreEqual(BoatLampFittingSet.WorkLightKind.RigFlood, heads[i].Kind);
                Vector3 p = heads[i].LensMetres;
                Assert.AreEqual(new Vector3(i == 0 ? -0.7f : 0.7f, 0.77f, 3.18f), p);
                Assert.LessOrEqual(LampMountGeometry.SegmentToMesh(p, p, shape.V, shape.T), RigBoxReachMetres);
            }
            Assert.IsEmpty(HullLampFittings.WorkPlacements(set, hull.Id));
            Assert.IsFalse(hull.Lamps.Any(l => l.Kind == HullLampKind.Spotlight));
            Assert.AreEqual(8, hull.Panes.Length);
        }

        [Test]
        public void CarrierLightsItsRoofLampsOnceAtTheirDrawnPositions()
        {
            var set = Set();
            var hull = LampedHulls().Single(h => h.Id == "hullmesh.lobster_carrier_iso");
            var heads = HullLampFittings.WorkLightsOf(set, hull.Id).OrderBy(h => h.LensMetres.x).ToArray();
            Assert.AreEqual(2, heads.Length);
            var shape = SidelightMountProbe.HullShape.Of(hull.Mesh);
            for (int i = 0; i < heads.Length; i++)
            {
                Assert.AreEqual(BoatLampFittingSet.WorkLightKind.RigFlood, heads[i].Kind);
                Vector3 p = heads[i].LensMetres;
                Assert.AreEqual(new Vector3(i == 0 ? -1.05f : 1.05f, -.06f, 3.7f), p);
                Assert.LessOrEqual(LampMountGeometry.SegmentToMesh(p, p, shape.V, shape.T), RigBoxReachMetres);
            }
            Assert.IsEmpty(HullLampFittings.WorkPlacements(set, hull.Id));
            var beam = hull.Lamps.Single(l => l.Kind == HullLampKind.Spotlight);
            var lens = HullLampFittings.LensRigMetres(beam);
            Assert.AreEqual(new Vector3(.95f, 2.45f, 4.01f), lens);
            Assert.LessOrEqual(LampMountGeometry.SegmentToMesh(lens, lens, shape.V, shape.T), .14f);
            Assert.IsFalse(HullLampFittings.Placements(set, hull).Any(p => p.Kind == HullLampKind.Spotlight));
            Assert.AreEqual(new Vector3(0, 1.4f, 3.44f), hull.Lamps.Single(l => l.Kind == HullLampKind.CabinGlow).RigLocalMetres);
        }

        static BoatLampFittingSet Set()
        {
            var set = AssetDatabase.LoadAssetAtPath<BoatLampFittingSet>(BoatLampFittingBaker.SetPath);
            Assert.IsNotNull(set, $"{BoatLampFittingBaker.SetPath} is missing: bake the boat lamp fittings.");
            return set;
        }

        static List<HullMeshDef> LampedHulls() =>
            AssetDatabase.FindAssets("t:HullMeshDef", new[] { BoatsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<HullMeshDef>)
                .Where(d => d != null && d.Lamps != null && d.Lamps.Length > 0)
                .OrderBy(d => d.Id, System.StringComparer.Ordinal)
                .ToList();

        [Test]
        public void TheFittingSet_IsShippedInResources_WithEveryFittingBakedFlat()
        {
            BoatLampFittingSet set = Set();
            Assert.AreSame(set, Resources.Load<BoatLampFittingSet>(BoatLampFittingSet.ResourcePath),
                "the game loads the fitting set from Resources; the baked one must be that one");
            foreach (var (name, f) in new[] { ("searchlight", set.Searchlight), ("port sidelight", set.SidelightPort),
                                              ("starboard sidelight", set.SidelightStarboard), ("lantern", set.Lantern) })
            {
                Assert.IsTrue(f.IsSet, $"the {name} fitting is not baked");
                Assert.IsTrue(f.Mesh.IsUsable(), $"the {name} fitting is not usable");
                Assert.IsTrue(f.Mesh.FlatTones, $"the {name} fitting must draw in flat tones (2026-12-04 ruling)");
                Assert.Greater(f.FootDepthMetres, 0f, $"the {name} fitting has no post depth");
                Assert.AreEqual(set.Searchlight.Mesh.Ramps.Length, f.Mesh.Ramps.Length,
                    $"the {name} fitting does not share the searchlight's material table, so they cannot merge");
            }
            Assert.IsNotNull(set.PostUnit, "the unit post a bracket is made from is not baked");
            Assert.IsTrue(set.PostUnit.FlatTones, "the bracket post must draw in flat tones");
            Assert.Greater(set.MountToleranceMetres, 0f);
            Assert.Greater(set.LightToleranceMetres, 0f);
        }

        /// <summary>The dory's all-round white stands right behind whoever has her tiller, so it is drawn smaller there.
        /// Every other lamp in the fleet takes the lamp look's size for its kind.</summary>
        [Test]
        public void OnlyTheDorysWhiteLight_HasASizeOfItsOwn()
        {
            BoatLampFittingSet set = Set();
            NavLampLook shared = BoatLampLook.Current.For(HullLampKind.Masthead);
            int sized = 0;
            foreach (HullMeshDef hull in LampedHulls())
                foreach (HullLamp lamp in hull.Lamps)
                {
                    Vector2 own = set.LampSizeFor(hull.Id, lamp.Kind);
                    if (hull.Id == "hullmesh.dory_iso" && lamp.Kind == HullLampKind.Masthead)
                    {
                        sized++;
                        Assert.AreEqual(new Vector2(0.1875f, 0.09375f), own, "six art pixels of glow, three of bright middle");
                        Assert.Less(own.x, shared.HaloRadiusMetres);
                    }
                    else Assert.AreEqual(Vector2.zero, own, $"{hull.Id} {lamp.Kind} must keep the fleet's size");
                }
            Assert.AreEqual(1, sized, "the dory's white light was not found");
            Assert.AreEqual(1, set.LampSizes.Length, "a size for a lamp nobody carries");
            Assert.AreEqual(0.3125f, shared.HaloRadiusMetres, 1e-6f, "the fleet's own size is left alone");
            Assert.AreEqual(0.09375f, shared.CoreRadiusMetres, 1e-6f);
        }

        [Test]
        public void TheFleetHasLampedHulls()
        {
            Assert.GreaterOrEqual(LampedHulls().Count, 31, "fewer lamped hulls than the anchor pins (31)");
        }

        [Test]
        public void EveryDeclaredLamp_HasAFitting_WithItsLensOnTheLampPoint()
        {
            BoatLampFittingSet set = Set();
            var bad = new List<string>();
            foreach (HullMeshDef hull in LampedHulls())
            {
                List<HullLampFittings.Placement> places = HullLampFittings.Placements(set, hull);
                for (int i = 0; i < hull.Lamps.Length; i++)
                {
                    HullLamp lamp = hull.Lamps[i];
                    if (BoatLampFittingSet.IsRoomLight(lamp.Kind)) continue;
                    // A sidelight whose own rig draws the box (the tanker's wing boxes) takes no fitting.
                    if (set.TryMount(hull.Id, i, out var rigBox) && rigBox.Mount == BoatLampFittingSet.SidelightMount.Rig) continue;
                    Vector3 lens = HullLampFittings.LensFor(set, hull.Id, i, lamp);
                    bool fitted = places.Any(p =>
                        Vector3.Distance(p.LensRigMetres, lens) <= set.LightToleranceMetres
                        && (p.Flush ? set.TryFlushFor(lamp.Kind, out var ff) && ff.Mesh == p.Fitting.Mesh
                                    : set.TryFor(lamp.Kind, out var f) && f.Mesh == p.Fitting.Mesh));
                    if (!fitted) bad.Add($"{hull.Id} row {i} {lamp.Kind} at {lamp.RigLocalMetres:F3}");
                }
                HullPropMeshDef merged = HullLampFittings.DefFor(hull, set);
                if (merged == null || !merged.IsUsable()) bad.Add($"{hull.Id}: no usable merged fitting mesh");
                else if (!merged.FlatTones) bad.Add($"{hull.Id}: merged fittings not flat-toned");
            }
            Assert.IsEmpty(bad, "lamps with no fitting at their point:\n" + string.Join("\n", bad));
        }

        /// <summary>
        /// The bracket a post is carried on with is DRAWN along the bracket the bake measured. The unit post
        /// hangs down her rig's z from its top; laid onto the bracket with the wrong "down", a straight-down
        /// drop came out lying fore-and-aft along her deck (the dory's lantern) and a level arm came out
        /// standing on end (the lifeboat's). Every bracket vertex must sit within the post's half-width of
        /// the foot-to-mount line, and the bar must reach the mount.
        /// </summary>
        [Test]
        public void EveryBracket_IsDrawnAlongItsMeasuredBracket()
        {
            BoatLampFittingSet set = Set();
            var bad = new List<string>();
            int brackets = 0;
            foreach (HullMeshDef hull in LampedHulls())
                foreach (HullLampFittings.Placement p in HullLampFittings.Placements(set, hull))
                {
                    if (p.Flush || p.BracketMetres == Vector3.zero) continue;
                    brackets++;
                    Mesh built = HullLampFittings.Build(new List<HullLampFittings.Placement> { p }, set.PostUnit, set.PostEmbedMetres);
                    int own = p.Fitting.Mesh.Mesh.vertexCount;
                    Vector3[] v = built.vertices;
                    Vector3 a = p.PostFootRigMetres, dir = p.BracketMetres.normalized;
                    float reach = p.BracketMetres.magnitude, side = p.Fitting.PostHalfWidthMetres * 1.5f + 0.005f, far = float.MinValue;
                    for (int i = own; i < v.Length; i++)
                    {
                        Vector3 d = v[i] - a;
                        float along = Vector3.Dot(d, dir);
                        far = Mathf.Max(far, along);
                        float off = (d - along * dir).magnitude;
                        if (off > side) { bad.Add($"{hull.Id} {p.Kind}: a bracket vertex stands {off:F3} m off its line"); break; }
                    }
                    if (far < reach - 0.005f) bad.Add($"{hull.Id} {p.Kind}: the bracket reaches {far:F3} m of {reach:F3} m");
                    Object.DestroyImmediate(built);
                }
            Assert.Greater(brackets, 0, "no fitting is carried on a bracket, so this check checks nothing");
            Assert.IsEmpty(bad, "brackets not drawn along their measured line:\n" + string.Join("\n", bad));
        }

        [Test]
        public void EveryFittingPost_MeetsItsHull()
        {
            BoatLampFittingSet set = Set();
            var bad = new List<string>();
            int checkedCount = 0;
            foreach (HullMeshDef hull in LampedHulls())
            {
                Assert.IsNotNull(hull.Mesh, $"{hull.Id} has no hull mesh");
                Vector3[] v = hull.Mesh.vertices;
                int[] t = hull.Mesh.triangles;
                foreach (HullLampFittings.Placement p in HullLampFittings.Placements(set, hull))
                {
                    if (p.Flush) continue;   // no post: EverySidelight_IsBoltedFlush asks what it touches
                    // The post runs from the lens straight down to its foot, and on along its bracket where
                    // the bake measured her hull stands clear of it: the far end must be ON her.
                    float d = p.BracketMetres == Vector3.zero
                        ? LampMountGeometry.SegmentToMesh(p.LensRigMetres, p.PostFootRigMetres, v, t)
                        : LampMountGeometry.SegmentToMesh(p.MountRigMetres, p.MountRigMetres, v, t);
                    if (p.BracketMetres.magnitude > set.MaxBracketMetres)
                        bad.Add($"{hull.Id} {p.Kind}: bracket {p.BracketMetres.magnitude:F3} m is longer than {set.MaxBracketMetres} m");
                    checkedCount++;
                    if (d > set.MountToleranceMetres)
                        bad.Add($"{hull.Id} {p.Kind}: post stands {d:F3} m off the hull (tolerance {set.MountToleranceMetres} m)");
                }
            }
            Assert.Greater(checkedCount, 0);
            Assert.IsEmpty(bad, "fittings floating off their hull:\n" + string.Join("\n", bad));
        }

        [Test]
        public void NoSearchlight_IsSeatedInsideHerRoof()
        {
            // A searchlight under her own roof slab is a lamp drawn inside the boat: the beam starts in
            // her and the body is never seen (the owner's 2026-12-15 picture). Its lens must stand above
            // her built top within the probe's seat reach. (Masthead and wing lights hang on the side of a
            // spar or screen that runs on above them, which is how they are mounted, so they are not
            // asked this.)
            BoatLampFittingSet set = Set();
            var bad = new List<string>();
            foreach (HullMeshDef hull in LampedHulls())
            {
                Vector3[] v = hull.Mesh.vertices;
                int[] t = hull.Mesh.triangles;
                foreach (HullLampFittings.Placement p in HullLampFittings.Placements(set, hull))
                {
                    if (p.Kind != HullLampKind.Spotlight) continue;
                    Vector3 lens = p.LensRigMetres;
                    if (LampMountGeometry.HullBelow(lens + Vector3.forward * BoatLampAnchorProbe.SearchlightSeatWindowMetres, v, t, out float top)
                        && top > lens.z + set.MountToleranceMetres)
                        bad.Add($"{hull.Id} row {p.Row} {p.Kind}: lens at z {lens.z:F3} is {top - lens.z:F3} m under her top surface (z {top:F3})");
                }
            }
            Assert.IsEmpty(bad, "fittings buried in their hull:\n" + string.Join("\n", bad));
        }

        static readonly float[] HeelsDeg = { 0f, 6f, -9f };
        static readonly float[] TrimsDeg = { 0f, 4f };

        [Test]
        public void EveryLight_StartsAtItsLens_AtEveryHeading_AndUnderHeelAndTrim()
        {
            BoatLampFittingSet set = Set();
            var bad = new List<string>();
            var root = new GameObject("root");
            var posed = new GameObject("posed");
            var beamGo = new GameObject("beam-carrier");
            try
            {
                posed.transform.SetParent(root.transform, false);
                foreach (HullMeshDef hull in LampedHulls())
                {
                    for (int dir = 0; dir < 8; dir++)
                    foreach (float heel in HeelsDeg)
                    foreach (float trim in TrimsDeg)
                    {
                        // The boat root turns with her heading; her posed child carries the rig's own
                        // projection, heel and trim (any rigid pose plus the hull's mirror will do: the
                        // claim is that glow, fitting and beam all go through THE SAME one).
                        float heading = dir * 45f;
                        root.transform.SetPositionAndRotation(new Vector3(12.3f, -4.5f, 0f), Quaternion.Euler(0, 0, -heading));
                        posed.transform.localPosition = new Vector3(0.1f, 0.35f, 0f);
                        posed.transform.localRotation = Quaternion.Euler(-50f + trim, heel, 0f);
                        posed.transform.localScale = new Vector3(1f, 1f, -1f);

                        foreach (HullLampFittings.Placement p in HullLampFittings.Placements(set, hull))
                        {
                            Vector3 lens = posed.transform.TransformPoint(p.LensRigMetres);
                            Vector3 glow = posed.transform.TransformPoint(
                                HullLampFittings.LensFor(set, hull.Id, p.Row, hull.Lamps[p.Row])); // as BoatLamps poses it
                            if (Vector2.Distance(lens, glow) > set.LightToleranceMetres)
                                bad.Add($"{hull.Id} {p.Kind} dir {dir}: glow {Vector2.Distance(lens, glow):F3} m off its lens");

                            if (p.Kind != HullLampKind.Spotlight) continue;
                            // The beam: the mount the service gives it, posed as BoatLamps poses it,
                            // restated in the root plane as BoatSpotlight draws it.
                            Vector3 mount = HullLampFittings.LensRigMetres(hull.Lamps[p.Row]);
                            Vector2 local = BoatSpotlight.LensOffsetInRoot(root.transform.worldToLocalMatrix,
                                                                           posed.transform.TransformPoint(mount));
                            Vector3 beamStart = root.transform.TransformPoint(local);
                            float off = Vector2.Distance(beamStart, lens);
                            if (off > set.LightToleranceMetres)
                                bad.Add($"{hull.Id} beam dir {dir} heel {heel} trim {trim}: starts {off:F3} m off its lens");
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(beamGo);
                Object.DestroyImmediate(root);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad.Take(40)));
        }

        /// <summary>
        /// <b>Every sidelight is bolted FLUSH on the structure its hull's choice names</b> (owner, 2026-12-15:
        /// "mounted right on the hull and not on little standoffs"; "some boats might have them on the sides of
        /// the mast head/roof rack"). For every lamped hull and every sidelight: it has a measured mount; it has
        /// no post and no bracket; the housing's back is ON a face of the named structure (her hull shell, her
        /// rigging, her house), and that face looks outboard to the light's own side; the lens stands outboard
        /// of the face it is bolted to; and nothing of her is between the lens and the sea on its own side, so
        /// the light is neither buried in her nor hidden by her from the side it shows to. A hull whose own rig
        /// draws the boxes (Rig) adds no fitting and its glow sits on her box.
        /// </summary>
        [Test]
        public void EveryDeckLight_HangsUnderItsRoof_LensDown_OverOpenDeck_WithNoPost()
        {
            BoatLampFittingSet set = Set();
            Assert.IsTrue(set.DeckLight.IsSet, "the deck light body is not baked");
            Assert.Greater(set.DeckLight.BackMetres, 0f, "the deck light has no back depth");
            var hulls = AssetDatabase.FindAssets("t:HullMeshDef", new[] { BoatsFolder })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<HullMeshDef>)
                .Where(d => d != null && !string.IsNullOrEmpty(d.Id)).ToDictionary(d => d.Id);
            var bad = new List<string>();
            int count = 0;
            foreach (BoatLampFittingSet.WorkLightChoice c in set.WorkLightChoices)
            {
                if (c.Kind != BoatLampFittingSet.WorkLightKind.DeckLight) continue;
                BoatLampFittingSet.WorkLight[] placed = set.WorkLights.Where(w => w.HullId == c.HullId && w.Kind == c.Kind).ToArray();
                if (placed.Length != 1) { bad.Add($"{c.HullId}: {placed.Length} deck lights measured, the table asks for one"); continue; }
                if (!hulls.TryGetValue(c.HullId, out HullMeshDef hull)) { bad.Add($"{c.HullId}: no such hull"); continue; }
                count++;
                BoatLampFittingSet.WorkLight w = placed[0];
                var shape = SidelightMountProbe.HullShape.Of(hull.Mesh);
                // Over the housing's top (centre and corners): her roof's underside everywhere, touching it
                // somewhere and never further than a fixing's gap anywhere.
                float top = w.LensMetres.z + set.DeckLight.BackMetres;
                Vector2 half = set.DeckLight.BackHalfSizeMetres;
                float nearest = float.MaxValue;
                for (int k = 0; k < 5; k++)
                {
                    Vector3 at = WorkLightProbe.TopPoint(k, w.LensMetres.y, half, top - 0.01f);
                    if (!LampMountGeometry.Raycast(at, Vector3.forward, shape.V, shape.T, null, 1f, out float up, out _, out Vector3 n)
                        || n.z > -WorkLightProbe.DownMin) { bad.Add($"{c.HullId}: no roof over the deck light at {at:F3}"); nearest = 0f; break; }
                    float gap = up - 0.01f;
                    if (gap > WorkLightProbe.MaxGapMetres + set.MountToleranceMetres) bad.Add($"{c.HullId}: {gap:F3} m of air over the deck light at {at:F3}");
                    nearest = Mathf.Min(nearest, gap);
                }
                if (nearest > set.MountToleranceMetres) bad.Add($"{c.HullId}: the deck light touches nothing ({nearest:F3} m below her roof)");
                if ((w.MountMetres - w.LensMetres - new Vector3(0f, 0f, set.DeckLight.BackMetres)).sqrMagnitude > 1e-6f)
                    bad.Add($"{c.HullId}: lens {w.LensMetres:F3} is not straight under its mount {w.MountMetres:F3}");
                List<HullLampFittings.Placement> work = HullLampFittings.WorkPlacements(set, hull.Id);
                if (work.Count != 1 || !work[0].Flush || work[0].Fitting.FootDepthMetres > 0f || work[0].BracketMetres != Vector3.zero)
                    bad.Add($"{c.HullId}: the deck light is not one post-less fitting ({work.Count} placed)");
            }
            Assert.Greater(count, 0, "no hull carries a deck light");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void EveryLantern_StandsOnItsPost_OnHerThwart()
        {
            BoatLampFittingSet set = Set();
            Assert.IsTrue(set.TryWorkFitting(BoatLampFittingSet.WorkLightKind.Lantern, out var fit), "the lantern body is not baked");
            BoatLampFittingSet.WorkLight[] lanterns = set.WorkLights.Where(w => w.Kind == BoatLampFittingSet.WorkLightKind.Lantern).ToArray();
            Assert.AreEqual(set.WorkLightChoices.Count(c => c.Kind == BoatLampFittingSet.WorkLightKind.Lantern), lanterns.Length,
                "every lantern the table asks for is measured onto her");
            Assert.Greater(lanterns.Length, 0, "no hull carries a lantern");
            foreach (BoatLampFittingSet.WorkLight w in lanterns)
            {
                HullMeshDef hull = AssetDatabase.FindAssets("t:HullMeshDef", new[] { BoatsFolder })
                    .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<HullMeshDef>)
                    .First(d => d != null && d.Id == w.HullId);
                var shape = SidelightMountProbe.HullShape.Of(hull.Mesh);
                // The post's foot is on her: straight down from the lens, her thwart's top one post-length below.
                Assert.IsTrue(LampMountGeometry.Raycast(w.LensMetres, Vector3.back, shape.V, shape.T, null, 1f, out float down, out _, out Vector3 n)
                              && n.z >= WorkLightProbe.DownMin, $"{w.HullId}: nothing under the lantern at {w.LensMetres:F3}");
                Assert.That(Mathf.Abs(down - fit.BackMetres), Is.LessThan(set.MountToleranceMetres),
                    $"{w.HullId}: the lantern's post foot is {down - fit.BackMetres:F3} m off her thwart");
                Assert.Greater(w.LensMetres.y, hull.Mesh.bounds.center.y, $"{w.HullId}: the lantern is not toward her bow");
                List<HullLampFittings.Placement> work = HullLampFittings.WorkPlacements(set, hull.Id);
                Assert.AreEqual(1, work.Count, $"{w.HullId}: the lantern is not one fitting");
                Assert.AreEqual(Vector3.zero, work[0].BracketMetres, $"{w.HullId}: the lantern has an extension post");
            }
        }

        /// <summary>
        /// The dory's lantern stands on her MIDDLE thwart: behind the rower's back and near enough that its light falls
        /// on him (on her bow thwart it lit nobody). Clear of him at the oars, of the fish tub between the thwarts, and
        /// of the rowing oars, whose looms pass inboard of the tholes well aft of it.
        /// </summary>
        [Test]
        public void TheDorysLantern_StandsBehindTheRower_InReachOfHim_ClearOfOarsAndCatch()
        {
            BoatLampFittingSet set = Set();
            BoatLampFittingSet.WorkLight w = set.WorkLights.Single(x => x.HullId == "hullmesh.dory_iso" && x.Kind == BoatLampFittingSet.WorkLightKind.Lantern);
            Assert.IsTrue(set.TryWorkFitting(BoatLampFittingSet.WorkLightKind.Lantern, out var fit));
            var her = AssetDatabase.LoadAssetAtPath<BoatVisualDef>("Assets/_Project/Data/Boats/Visuals/DoryIso.asset");
            var choice = set.WorkLightChoices.Single(c => c.HullId == w.HullId && c.Kind == w.Kind);
            WorkLightProbe.Result measured = WorkLightProbe.Lantern(SidelightMountProbe.HullShape.Of(her.HullMesh.Mesh),
                fit.BackMetres, fit.BackHalfSizeMetres.x, choice.StationShare);
            Assert.IsTrue(measured.Found, measured.Note);
            Assert.Less(Vector3.Distance(measured.Lens, w.LensMetres), 1e-3f, $"re-bake: the table says {w.LensMetres:F3}, her mesh says {measured.Lens:F3}");
            float half = Mathf.Max(fit.Mesh.Mesh.bounds.extents.x, fit.Mesh.Mesh.bounds.extents.y);
            float foot = w.LensMetres.y - half;
            const float LeanBack = 0.6f;     // how far toward the bow of his seat his back and head come at the end of a stroke
            const float TubForwardEnd = -0.14f + 0.35f;   // the rig's fish tub stands at -0.14, between the thwarts
            Assert.Greater(foot, her.Rowing.SeatLocalMeters.y + LeanBack, "the lantern is in the rower's back");
            Assert.Greater(foot, TubForwardEnd, "the lantern stands in the catch");
            Assert.Greater(foot, her.OarPortMesh.PivotLocalMeters.y + her.Rowing.LoomInboardMeters, "an oar's loom can swing into the lantern");
            Vector3 chest = her.Rowing.SeatLocalMeters + Vector3.forward * 0.5f;
            var look = Resources.Load<HiddenHarbours.Art.BoatLampGlowLook>(HiddenHarbours.Art.BoatLampGlowLook.ResourcePath);
            Assert.Less(Vector3.Distance(w.LensMetres, chest), look.ForWork(BoatLampFittingSet.WorkLightKind.Lantern, out _).ReachMetres,
                "the lantern's light does not reach the rower");
        }

        /// <summary>
        /// <b>Every pole flood stands on its own pole on her open working deck</b> (owner, 2026-12-15: every boat light
        /// from a real mounted fitting). For every hull the table gives one: it is measured; its head is straight over
        /// where its pole is stepped, at the set's height; that step is ON her deck (her mesh just under it, facing up);
        /// nothing of hers is in the pole's or the head's way; and it is drawn as one fitting whose pole is carried down
        /// to that step.
        /// </summary>
        [Test]
        public void EveryPoleFlood_StandsOnItsPole_OnHerOpenDeck()
        {
            BoatLampFittingSet set = Set();
            Assert.IsTrue(set.PoleFlood.IsSet, "the pole flood body is not baked");
            Assert.Greater(set.PoleFlood.FootDepthMetres, 0f, "the pole flood has no stub under its head");
            Assert.Greater(set.PoleFlood.PostHalfWidthMetres, 0f, "the pole flood's pole has no width");
            var hulls = AssetDatabase.FindAssets("t:HullMeshDef", new[] { BoatsFolder })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<HullMeshDef>)
                .Where(d => d != null && !string.IsNullOrEmpty(d.Id)).ToDictionary(d => d.Id);
            float headTop = set.PoleFlood.Mesh.Mesh.bounds.max.z;
            var bad = new List<string>();
            int count = 0;
            foreach (BoatLampFittingSet.WorkLightChoice c in set.WorkLightChoices)
            {
                if (c.Kind != BoatLampFittingSet.WorkLightKind.PoleFlood) continue;
                BoatLampFittingSet.WorkLight[] placed = set.WorkLights.Where(w => w.HullId == c.HullId && w.Kind == c.Kind).ToArray();
                if (placed.Length != 1) { bad.Add($"{c.HullId}: {placed.Length} pole floods measured, the table asks for one"); continue; }
                if (!hulls.TryGetValue(c.HullId, out HullMeshDef hull)) { bad.Add($"{c.HullId}: no such hull"); continue; }
                count++;
                BoatLampFittingSet.WorkLight w = placed[0];
                var shape = SidelightMountProbe.HullShape.Of(hull.Mesh);
                if ((w.LensMetres - w.MountMetres - new Vector3(0f, 0f, set.PoleFloodHeadMetres)).sqrMagnitude > 1e-6f)
                    bad.Add($"{c.HullId}: head {w.LensMetres:F3} is not {set.PoleFloodHeadMetres} m straight over its step {w.MountMetres:F3}");
                float probe = WorkLightProbe.ClearStartMetres;
                if (!LampMountGeometry.Raycast(w.MountMetres + new Vector3(0f, 0f, probe), Vector3.back, shape.V, shape.T, null,
                                               probe + set.MountToleranceMetres, out _, out _, out Vector3 n) || n.z < WorkLightProbe.DownMin)
                    bad.Add($"{c.HullId}: the pole is not stepped on her deck at {w.MountMetres:F3}");
                if (LampMountGeometry.Raycast(w.MountMetres + new Vector3(0f, 0f, probe), Vector3.forward, shape.V, shape.T, null,
                                              set.PoleFloodHeadMetres + headTop - probe, out float hit, out _, out _))
                    bad.Add($"{c.HullId}: something of hers stands {hit + probe:F2} m up the pole");
                HullLampFittings.Placement[] poles = HullLampFittings.WorkPlacements(set, hull.Id)
                    .Where(p => p.Work && !p.Flush).ToArray();
                if (poles.Length != 1) { bad.Add($"{c.HullId}: {poles.Length} pole fittings drawn"); continue; }
                if ((poles[0].MountRigMetres - w.MountMetres).magnitude > 1e-4f)
                    bad.Add($"{c.HullId}: the drawn pole ends at {poles[0].MountRigMetres:F3}, not at its step {w.MountMetres:F3}");
                if (poles[0].BracketMetres.z >= 0f || Mathf.Abs(poles[0].BracketMetres.x) + Mathf.Abs(poles[0].BracketMetres.y) > 1e-5f)
                    bad.Add($"{c.HullId}: the pole does not run straight down to her deck ({poles[0].BracketMetres:F3})");
            }
            Assert.Greater(count, 0, "no hull carries a pole flood");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
        [Test]
        public void EverySidelight_IsBoltedFlushOnTheStructureItsMountNames()
        {
            BoatLampFittingSet set = Set();
            Assert.IsTrue(set.FlushPort.IsSet && set.FlushStarboard.IsSet, "the flush sidelight bodies are not baked");
            Assert.Greater(set.FlushPort.BackMetres, 0f, "the flush housing has no back depth");
            var bad = new List<string>();
            int checkedCount = 0;
            foreach (HullMeshDef hull in LampedHulls())
            {
                SidelightMountProbe.HullShape shape = SidelightMountProbe.HullShape.Of(hull.Mesh);
                List<HullLampFittings.Placement> places = HullLampFittings.Placements(set, hull);
                for (int i = 0; i < hull.Lamps.Length; i++)
                {
                    HullLamp lamp = hull.Lamps[i];
                    if (!BoatLampFittingSet.IsSidelight(lamp.Kind)) continue;
                    string tag = $"{hull.Id} row {i} {lamp.Kind}";
                    if (!set.TryMount(hull.Id, i, out var m)) { bad.Add($"{tag}: no measured mount ({set.MountFor(hull.Id)} asked)"); continue; }
                    if (m.Mount != set.MountFor(hull.Id)) bad.Add($"{tag}: measured as {m.Mount} but her choice is {set.MountFor(hull.Id)}");
                    checkedCount++;
                    // Whoever draws the box, the light has a side it shines to, or it would show through her.
                    if ((lamp.Kind == HullLampKind.PortSidelight ? -1f : 1f) * m.NormalMetres.normalized.x < SidelightMountProbe.SideFacingMin)
                        bad.Add($"{tag}: shines {m.NormalMetres:F2}, not outboard to its own side");
                    if (m.Mount == BoatLampFittingSet.SidelightMount.Rig)
                    {
                        if (places.Any(p => p.Row == i)) bad.Add($"{tag}: her rig draws the box, yet a fitting was added (two sets)");
                        float own = LampMountGeometry.SegmentToMesh(lamp.RigLocalMetres, lamp.RigLocalMetres, shape.V, shape.T);
                        if (own > RigBoxReachMetres) bad.Add($"{tag}: Rig mount but nothing of her within {RigBoxReachMetres} m of the lamp ({own:F3} m)");
                        continue;
                    }
                    var place = places.Where(p => p.Row == i).ToList();
                    if (place.Count != 1) { bad.Add($"{tag}: {place.Count} fittings"); continue; }
                    HullLampFittings.Placement f = place[0];
                    if (!f.Flush || f.Fitting.FootDepthMetres > 0f || f.BracketMetres != Vector3.zero)
                    { bad.Add($"{tag}: stands on a post or bracket"); continue; }

                    float side = lamp.Kind == HullLampKind.PortSidelight ? -1f : 1f;
                    Vector3 n = m.NormalMetres.normalized;
                    if (side * n.x < SidelightMountProbe.SideFacingMin)
                        bad.Add($"{tag}: the face it is bolted to looks {n:F2}, not outboard to its own side");
                    if (side * m.LensMetres.x <= side * m.SurfaceMetres.x)
                        bad.Add($"{tag}: the lens is not outboard of the face it is bolted to");
                    if (side * m.LensMetres.x <= 0f) bad.Add($"{tag}: on the wrong side of her centreline");

                    // The back is ON the named structure.
                    float onIt = float.MaxValue;
                    for (int t = 0; t < shape.T.Length; t += 3)
                    {
                        if (!shape.Belongs(t, m.Mount)) continue;
                        float d = LampMountGeometry.PointToTriangle(m.SurfaceMetres, shape.V[shape.T[t]], shape.V[shape.T[t + 1]], shape.V[shape.T[t + 2]]);
                        if (d < onIt) onIt = d;
                    }
                    if (onIt > set.MountToleranceMetres)
                        bad.Add($"{tag}: its back stands {onIt:F3} m off her {m.Mount} (tolerance {set.MountToleranceMetres} m)");
                    BoatLampFittingSet.FlushFitting body = side < 0 ? set.FlushPort : set.FlushStarboard;
                    if (Vector3.Distance(m.LensMetres, m.SurfaceMetres + n * body.BackMetres) > set.LightToleranceMetres)
                        bad.Add($"{tag}: the lens is not the housing's depth out from its back");

                    // Not buried, not hidden from its own side: nothing of her outboard of the lens along its face.
                    if (LampMountGeometry.Raycast(m.LensMetres + n * 0.002f, n, shape.V, shape.T, null, HiddenReachMetres,
                                                  out float hit, out _, out _))
                        bad.Add($"{tag}: {hit:F3} m outboard of the lens, her own structure hides it");
                    if (LampMountGeometry.Raycast(m.LensMetres + new Vector3(0.002f * side, 0f, 0f), new Vector3(side, 0f, 0f),
                                                  shape.V, shape.T, null, HiddenReachMetres, out float hitX, out _, out _))
                        bad.Add($"{tag}: {hitX:F3} m out to her side, her own structure hides it");
                }
            }
            Assert.Greater(checkedCount, 0);
            Assert.IsEmpty(bad, "sidelights not bolted flush where their hull says:\n" + string.Join("\n", bad));
        }

        /// <summary>How near a Rig-mounted sidelight's point her own drawn box must be, metres.</summary>
        const float RigBoxReachMetres = 0.1f;

        /// <summary>How far out from a sidelight's lens nothing of her may stand, metres.</summary>
        const float HiddenReachMetres = 1.0f;

        [Test]
        public void TheBeam_TakesTheLampsFullPoint_NotItsShadowOnTheDeck()
        {
            var go = new GameObject("beam");
            try
            {
                var beam = go.AddComponent<BoatSpotlight>();
                var lens = new Vector3(0f, 2.913f, 2.865f);
                beam.MountOnHull(lens);
                Assert.IsTrue(beam.HullMounted);
                Assert.AreEqual(lens, beam.HullMountRigMetres, "the mount must keep the lamp's height");
                Assert.AreEqual(new Vector2(lens.x, lens.y), beam.MountOffsetMetres,
                    "the water is still lit from the point on her plane under the lamp");
                beam.UnmountFromHull();
                Assert.IsFalse(beam.HullMounted);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
