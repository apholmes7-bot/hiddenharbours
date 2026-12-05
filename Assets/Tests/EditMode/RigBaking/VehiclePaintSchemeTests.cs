using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// Vehicle paint schemes as data: the committed schemes are valid against their own mesh and every fitting,
    /// each model carries three to five, the presentation service paints from a scheme without touching
    /// anything else, and the default pick is deterministic from (world seed, stable key).
    /// </summary>
    public sealed class VehiclePaintSchemeTests
    {
        const string VehicleFolder = "Assets/_Project/Data/Vehicles";
        const int MinSchemes = 3, MaxSchemes = 5;

        static List<VehicleDef> CommittedVehicles() =>
            AssetDatabase.FindAssets("t:VehicleDef", new[] { VehicleFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<VehicleDef>(AssetDatabase.GUIDToAssetPath(g)))
                .OrderBy(v => v.Id, System.StringComparer.Ordinal).ToList();

        static IEnumerable<HullPropMeshDef> Fittings(VehicleMeshDef mesh)
        {
            foreach (var f in mesh.Wheels)
            {
                if (f.Prop != null) yield return f.Prop;
                if (f.StateProps != null) foreach (var s in f.StateProps) if (s != null) yield return s;
            }
        }

        // ---- the data ------------------------------------------------------------------------------------------

        [Test]
        public void EveryVehicle_HasThreeToFiveSchemes_BakedForHerOwnMeshAndEveryFitting()
        {
            var vehicles = CommittedVehicles();
            Assert.That(vehicles.Count, Is.GreaterThanOrEqualTo(13), "the committed vehicle defs were found");
            var problems = new List<string>();
            foreach (var v in vehicles)
            {
                Assert.That(v.Mesh, Is.Not.Null, v.Id);
                int n = v.PaintSchemes?.Length ?? 0;
                if (n < MinSchemes || n > MaxSchemes) problems.Add($"{v.Id}: {n} schemes, want {MinSchemes}-{MaxSchemes}");
                if (v.PaintSchemes == null) continue;
                var tables = new List<HullMeshDef.Ramp[]>();
                foreach (var s in v.PaintSchemes)
                {
                    if (s == null) { problems.Add($"{v.Id}: a null scheme"); continue; }
                    string why = s.ExplainUnusableFor(v.Mesh);
                    if (why.Length > 0) problems.Add($"{v.Id}: {why}");
                    foreach (var fit in Fittings(v.Mesh))
                        if (!s.IsUsableFor(fit)) problems.Add($"{v.Id}: {s.Id} does not fit {fit.Id}");
                    if (string.IsNullOrWhiteSpace(s.Label)) problems.Add($"{s.Id}: no label");
                    if (s.SourceRigPath != v.Mesh.SourceRigPath) problems.Add($"{s.Id}: baked from '{s.SourceRigPath}', mesh from '{v.Mesh.SourceRigPath}'");
                    string tail = v.Mesh.Id.Substring("vehiclemesh.".Length);
                    if (!s.Id.StartsWith("vehiclepaint." + tail + "_")) problems.Add($"{s.Id}: id does not name its model '{tail}'");
                    if (tables.Any(t => VehiclePaintSchemeBaker.SameTable(t, s.Ramps))) problems.Add($"{v.Id}: {s.Id} repeats another scheme's table");
                    tables.Add(s.Ramps);
                }
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        /// <summary>Every scheme asset is worn by exactly one model, one per file, and nothing in the folder is
        /// left unwired (an orphan would be a paint no truck can ever wear).</summary>
        [Test]
        public void EveryScheme_IsWiredToExactlyOneModel()
        {
            var worn = new Dictionary<VehiclePaintSchemeDef, int>();
            foreach (var v in CommittedVehicles())
                foreach (var s in v.PaintSchemes ?? new VehiclePaintSchemeDef[0])
                    if (s != null) worn[s] = worn.TryGetValue(s, out int c) ? c + 1 : 1;
            var all = VehiclePaintSchemeBaker.LoadAll();
            Assert.That(all.Count, Is.GreaterThan(0));
            foreach (var s in all)
            {
                string path = AssetDatabase.GetAssetPath(s);
                Assert.That(worn.TryGetValue(s, out int c) ? c : 0, Is.EqualTo(1), $"{path} ({s.Id}) is worn by exactly one model");
                Assert.That(AssetDatabase.LoadAllAssetsAtPath(path).OfType<VehiclePaintSchemeDef>().Count(), Is.EqualTo(1), path);
            }
        }

        /// <summary>The A/B control: each model's FIRST scheme is the paint she shipped in, so the shipped look
        /// is still one of the picks and the baker's path reproduces the mesh bake's table exactly.</summary>
        [Test]
        public void EachModelsFirstScheme_IsHerShippedPaint()
        {
            foreach (var v in CommittedVehicles())
            {
                Assume.That(v.PaintSchemes, Is.Not.Null.And.Not.Empty, v.Id);
                Assert.That(VehiclePaintSchemeBaker.SameTable(v.PaintSchemes[0].Ramps, v.Mesh.Ramps), Is.True,
                            $"{v.Id}: {v.PaintSchemes[0].Id} reproduces the committed mesh ramps");
            }
        }

        /// <summary>Every scheme names a paint the rig really has, and its baked table is what the rig resolves
        /// for that paint today (the table is baked, never typed). One model per rig family keeps it quick.</summary>
        [TestCase("vehiclemesh.dually_3500")]
        [TestCase("vehiclemesh.utility_quad")]
        [TestCase("vehiclemesh.modern_2500")]
        [TestCase("vehiclemesh.hightop_van")]
        public void BakedTables_AreWhatTheRigResolvesNow(string meshId)
        {
            var schemes = VehiclePaintSchemeBaker.LoadAll().Where(s => s.VehicleMeshId == meshId).ToList();
            Assert.That(schemes, Is.Not.Empty, meshId);
            using var rig = new VehiclePaintSchemeBaker.RigPaintReader(VehiclePaintSchemeBaker.FleetFor(meshId));
            foreach (var s in schemes)
                Assert.That(VehiclePaintSchemeBaker.SameTable(rig.ReadTable(s.RigPaint, s.RigTrim, s.RigWeather), s.Ramps),
                            Is.True, $"{s.Id}: re-bake it (VehiclePaintSchemeBaker)");
        }

        [Test]
        public void TheBaker_RefusesAPaintTheRigDoesNotHave_AndATrimItDoesNotRead()
        {
            using var rig = new VehiclePaintSchemeBaker.RigPaintReader(VehiclePaintSchemeBaker.FleetFor("vehiclemesh.dually_3500"));
            Assert.Throws<System.InvalidOperationException>(() => rig.ReadTable("neonPink", null, null));
            Assert.Throws<System.InvalidOperationException>(() => rig.ReadTable("white", "chrome", null));
        }

        // ---- the draw ------------------------------------------------------------------------------------------

        static VehicleMeshDef Dually() =>
            AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(VehicleFolder + "/Meshes/Dually3500VehicleMesh.asset");

        static VehiclePaintSchemeDef Scheme(VehicleMeshDef mesh, string id, Color32 c, int offset)
        {
            var s = ScriptableObject.CreateInstance<VehiclePaintSchemeDef>();
            s.Id = id;
            s.VehicleMeshId = mesh.Id;
            s.Ramps = mesh.Ramps.Select(_ => new HullMeshDef.Ramp { Colors = new[] { c, c }, Offset = offset, DitherWeight = 1f }).ToArray();
            return s;
        }

        [Test]
        public void ASchemeRepaintsTheRampsOnly_AndFlatTonesHoldUnderIt()
        {
            var mesh = Dually();
            var s = Scheme(mesh, "vehiclepaint.test_red", new Color32(200, 10, 10, 255), 1);
            try
            {
                var own = IsoFacetVehiclePresentationService.ToSetup(mesh);
                var none = IsoFacetVehiclePresentationService.ToSetup(mesh, null);
                var painted = IsoFacetVehiclePresentationService.ToSetup(mesh, s);
                Assert.That(none.Ramps, Is.EqualTo(own.Ramps), "no scheme is the def's own ramps");
                Assert.That(none.RampDitherWeights, Is.EqualTo(own.RampDitherWeights));
                for (int m = 0; m < mesh.Ramps.Length; m++)
                {
                    Assert.That(painted.Ramps[m], Is.EqualTo(s.Ramps[m].Colors), $"ramp {m} from the scheme");
                    Assert.That(painted.RampOffsets[m], Is.EqualTo(1));
                    Assert.That(painted.RampDitherWeights[m], Is.EqualTo(VehicleMeshDef.FlatToneDitherWeight), "flat under any paint");
                }
                Assert.That(painted.Mesh, Is.SameAs(own.Mesh), "one mesh for every paint");
                Assert.That(painted.LightN, Is.EqualTo(own.LightN));
                Assert.That(painted.Keyline, Is.EqualTo(own.Keyline));
                Assert.That(painted.PivotPx, Is.EqualTo(own.PivotPx));

                var fit = Fittings(mesh).First();
                var fitOwn = IsoFacetHullPresentationService.ToPropSetup(fit);
                var fitPainted = IsoFacetVehiclePresentationService.ToPropSetup(fit, s);
                Assert.That(fitPainted.Ramps[0], Is.EqualTo(s.Ramps[0].Colors), "a fitting wears her body's paint");
                Assert.That(fitPainted.Mesh, Is.SameAs(fitOwn.Mesh));
                Assert.That(IsoFacetVehiclePresentationService.ToPropSetup(fit, null).Ramps, Is.EqualTo(fitOwn.Ramps));
            }
            finally { Object.DestroyImmediate(s); }
        }

        [Test]
        public void AMismatchedScheme_IsRefused_AndTheDefsOwnRampsDraw()
        {
            var mesh = Dually();
            var shortTable = Scheme(mesh, "vehiclepaint.test_short", new Color32(1, 2, 3, 255), 0);
            var otherMesh = Scheme(mesh, "vehiclepaint.test_other", new Color32(1, 2, 3, 255), 0);
            try
            {
                shortTable.Ramps = shortTable.Ramps.Take(shortTable.Ramps.Length - 1).ToArray();
                otherMesh.VehicleMeshId = "vehiclemesh.modern_350";
                var own = IsoFacetVehiclePresentationService.ToSetup(mesh);
                Assert.That(shortTable.IsUsableFor(mesh), Is.False);
                Assert.That(otherMesh.IsUsableFor(mesh), Is.False);
                Assert.That(IsoFacetVehiclePresentationService.ToSetup(mesh, shortTable).Ramps, Is.EqualTo(own.Ramps));
                Assert.That(IsoFacetVehiclePresentationService.ToSetup(mesh, otherMesh).Ramps, Is.EqualTo(own.Ramps));
            }
            finally { Object.DestroyImmediate(shortTable); Object.DestroyImmediate(otherMesh); }
        }

        // ---- the pick ------------------------------------------------------------------------------------------

        /// <summary>Pinned values: the hash is part of what colour a parked truck is, so a change to it is a
        /// visible change and must be made on purpose. Computed independently (FNV-1a + murmur3 finaliser).</summary>
        [TestCase(0, "", 2872998923u)]
        [TestCase(0, "vehicle.dually_3500@123,-51", 1002548801u)]
        [TestCase(12345, "vehicle.dually_3500@123,-51", 2875012956u)]
        [TestCase(-7, "parked.nmc_truck_park_1", 3336275917u)]
        public void TheHash_IsPinned(int seed, string key, uint expected) =>
            Assert.That(VehiclePaintPick.Hash(seed, key), Is.EqualTo(expected));

        [Test]
        public void ThePlacementKey_IsTheModelAndTheSpotToTheDecimetre() =>
            Assert.That(VehiclePaintPick.PlacementKey("vehicle.dually_3500", new Vector2(12.34f, -5.06f)),
                        Is.EqualTo("vehicle.dually_3500@123,-51"));

        [Test]
        public void ThePick_IsDeterministic_InRange_AndSpreads()
        {
            Assert.That(VehiclePaintPick.Index(1, "k", 0), Is.EqualTo(-1), "nothing to pick from");
            var hits = new int[4];
            int seedChanged = 0;
            for (int i = 0; i < 400; i++)
            {
                string key = VehiclePaintPick.PlacementKey("vehicle.modern_350", new Vector2(i * 6.5f, 3f));
                int a = VehiclePaintPick.Index(42, key, 4);
                Assert.That(VehiclePaintPick.Index(42, key, 4), Is.EqualTo(a), "same world, same truck, same paint");
                Assert.That(a, Is.InRange(0, 3));
                hits[a]++;
                if (VehiclePaintPick.Index(43, key, 4) != a) seedChanged++;
            }
            foreach (int h in hits) Assert.That(h, Is.GreaterThan(60), "a row of one model is not all one colour: " + string.Join(",", hits));
            Assert.That(seedChanged, Is.GreaterThan(200), "another world deals the paint again");
        }

        [Test]
        public void ResolvePaint_NamedWins_ElseAPickFromTheModel_ElseHerOwnColours()
        {
            var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>(VehicleFolder + "/Dually3500.asset");
            Assert.That(dually.PaintSchemes, Is.Not.Empty);
            var named = dually.PaintSchemes[dually.PaintSchemes.Length - 1];
            Assert.That(ParkedVehicle.ResolvePaint(dually, named, "", Vector2.zero, 7), Is.SameAs(named));

            var at = new Vector2(10f, 4f);
            var picked = ParkedVehicle.ResolvePaint(dually, null, "", at, 7);
            int expected = VehiclePaintPick.Index(7, VehiclePaintPick.PlacementKey(dually.Id, at), dually.PaintSchemes.Length);
            Assert.That(picked, Is.SameAs(dually.PaintSchemes[expected]));
            Assert.That(ParkedVehicle.ResolvePaint(dually, null, "", at, 7), Is.SameAs(picked));

            string key = "parked.test_key";
            Assert.That(ParkedVehicle.ResolvePaint(dually, null, key, at, 7),
                        Is.SameAs(dually.PaintSchemes[VehiclePaintPick.Index(7, key, dually.PaintSchemes.Length)]),
                        "a placement's own key, when it has one, decides");

            var bare = ScriptableObject.CreateInstance<VehicleDef>();
            try { Assert.That(ParkedVehicle.ResolvePaint(bare, null, "", at, 7), Is.Null, "no schemes: her own colours"); }
            finally { Object.DestroyImmediate(bare); }
        }

        /// <summary>A parked vehicle hands her picked paint to the presentation service for the body and every
        /// fitting, and keeps it when she is moved and re-dressed (driving does not repaint her).</summary>
        [Test]
        public void AParkedVehicle_IsDressedInHerPick_AndKeepsItWhenMoved()
        {
            var saved = VehicleMeshPresentation.Service;
            var recorder = new RecordingPresentation();
            VehicleMeshPresentation.Service = recorder;
            var go = new GameObject("paint-test-dually");
            try
            {
                var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>(VehicleFolder + "/Dually3500.asset");
                go.transform.position = new Vector3(31.2f, -8.4f, 0f);
                // EditMode fires no OnEnable on a plain MonoBehaviour, so the fixture makes the call OnEnable makes.
                var parked = go.AddComponent<ParkedVehicle>();
                parked.Configure(dually, drivable: false);
                recorder.BodyPaints.Clear();
                recorder.FittingPaints.Clear();
                parked.Skin();

                int seed = GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0;
                var expected = ParkedVehicle.ResolvePaint(dually, null, "", new Vector2(31.2f, -8.4f), seed);
                Assert.That(expected, Is.Not.Null);
                Assert.That(parked.Paint, Is.SameAs(expected));
                Assert.That(recorder.BodyPaints, Is.Not.Empty);
                Assert.That(recorder.BodyPaints.Last(), Is.SameAs(expected), "the body is drawn in her pick");
                Assert.That(recorder.FittingPaints, Has.Count.EqualTo(Fittings(dually.Mesh).Count()));
                Assert.That(recorder.FittingPaints, Is.All.SameAs(expected), "every fitting in the same paint");

                go.transform.position = new Vector3(-200f, 90f, 0f);
                parked.Skin();
                Assert.That(recorder.BodyPaints.Last(), Is.SameAs(expected), "re-dressed where she now stands");
                Assert.That(parked.Paint, Is.SameAs(expected), "moved and re-dressed, she keeps her colour");
            }
            finally
            {
                Object.DestroyImmediate(go);
                VehicleMeshPresentation.Service = saved;
            }
        }

        sealed class RecordingRenderer : IHullMeshRenderer
        {
            public float HeadingDirUnits { get; set; }
            public float RollDegrees { get; set; }
            public float PitchDegrees { get; set; }
            public float HeavePixels { get; set; }
            public float RidePixels { get; set; }
            public bool IsConfigured => true;
            public void SetSorting(int sortingLayerId, int sortingOrder) { }
            public void SetDeckOccupant(Vector3 rigLocalMeters, bool active) { }
            public float DeckOccluderId => 0f;
            public IDeckOccupantSlots DeckOccupants => NoDeckOccupantSlots.Instance;
        }

        sealed class RecordingPresentation : IVehicleMeshPresentationService
        {
            public readonly List<VehiclePaintSchemeDef> BodyPaints = new();
            public readonly List<VehiclePaintSchemeDef> FittingPaints = new();
            readonly RecordingRenderer _renderer = new();

            public IHullMeshRenderer Install(GameObject host, VehicleMeshDef def) { BodyPaints.Add(null); return _renderer; }
            public IHullMeshRenderer Install(GameObject host, VehicleMeshDef def, VehiclePaintSchemeDef scheme)
            { BodyPaints.Add(scheme); return _renderer; }
            public IHullPropRenderer AttachWheel(GameObject host, HullPropMeshDef def, string slot) { FittingPaints.Add(null); return null; }
            public IHullPropRenderer AttachWheel(GameObject host, HullPropMeshDef def, string slot, VehiclePaintSchemeDef scheme)
            { FittingPaints.Add(scheme); return null; }
            public void Remove(GameObject host) { }
        }
    }
}
