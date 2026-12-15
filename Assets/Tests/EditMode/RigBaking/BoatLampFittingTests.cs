using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;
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
        const string BoatsFolder = "Assets/_Project/Data/Boats";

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
                    bool fitted = places.Any(p =>
                        Vector3.Distance(p.LensRigMetres, lamp.RigLocalMetres) <= set.LightToleranceMetres
                        && set.TryFor(lamp.Kind, out var f) && f.Mesh == p.Fitting.Mesh);
                    if (!fitted) bad.Add($"{hull.Id} row {i} {lamp.Kind} at {lamp.RigLocalMetres:F3}");
                }
                HullPropMeshDef merged = HullLampFittings.DefFor(hull, set);
                if (merged == null || !merged.IsUsable()) bad.Add($"{hull.Id}: no usable merged fitting mesh");
                else if (!merged.FlatTones) bad.Add($"{hull.Id}: merged fittings not flat-toned");
            }
            Assert.IsEmpty(bad, "lamps with no fitting at their point:\n" + string.Join("\n", bad));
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
                            Vector3 glow = posed.transform.TransformPoint(hull.Lamps[p.Row].RigLocalMetres); // as BoatLamps poses it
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
