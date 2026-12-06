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
        [TestCase("vehiclemesh.sedan_4door")]
        [TestCase("vehiclemesh.family_van")]
        [TestCase("vehiclemesh.suv_4door")]
        [TestCase("vehiclemesh.compact_tractor")]
        [TestCase("vehiclemesh.forklift")]
        public void BakedTables_AreWhatTheRigResolvesNow(string meshId)
        {
            var schemes = VehiclePaintSchemeBaker.LoadAll().Where(s => s.VehicleMeshId == meshId).ToList();
            Assert.That(schemes, Is.Not.Empty, meshId);
            using var rig = new VehiclePaintSchemeBaker.RigPaintReader(VehiclePaintSchemeBaker.FleetFor(meshId));
            foreach (var s in schemes)
                Assert.That(VehiclePaintSchemeBaker.SameTable(
                                rig.ReadTable(s.RigPaint, s.RigTrim, s.RigWeather, s.RigPaintRamp), s.Ramps),
                            Is.True, $"{s.Id}: re-bake it (VehiclePaintSchemeBaker)");
        }

        [Test]
        public void TheBaker_RefusesAPaintTheRigDoesNotHave_AndATrimItDoesNotRead()
        {
            using var rig = new VehiclePaintSchemeBaker.RigPaintReader(VehiclePaintSchemeBaker.FleetFor("vehiclemesh.dually_3500"));
            Assert.Throws<System.InvalidOperationException>(() => rig.ReadTable("neonPink", null, null));
            Assert.Throws<System.InvalidOperationException>(() => rig.ReadTable("white", "chrome", null));
            Assert.Throws<System.InvalidOperationException>(() => rig.ReadTable("red", null, null, new[] { "#112233" }),
                                                             "a lent ramp must be as long as the rig's own");
            Assert.Throws<System.InvalidOperationException>(
                () => rig.ReadTable("red", null, null, new[] { "#1", "#2", "#3", "#4", "#5", "#6" }), "#rrggbb only");
        }

        /// <summary>The owner's colour calls, held as data: every "Shingle Grey" is a true COOL grey (blue at least
        /// red, and barely saturated), every "Faded Red" a sun-faded red (red leading, hue near pure red rather than
        /// brown, saturation under the rig's own red). Measured on the scheme's lent ramp, the body paint the rig shades from.</summary>
        [Test]
        public void ShingleGreyIsACoolGrey_AndFadedRedIsASunFadedBrick()
        {
            var all = VehiclePaintSchemeBaker.LoadAll();
            var greys = all.Where(s => s.Label == "Shingle Grey").ToList();
            var reds = all.Where(s => s.Label == "Faded Red").ToList();
            Assert.That(greys, Is.Not.Empty);
            Assert.That(reds, Is.Not.Empty);
            foreach (var s in greys.Concat(reds))
                Assert.That(s.RigPaintRamp, Has.Length.EqualTo(6), $"{s.Id}: carries its own body ramp");

            foreach (var s in greys)
                foreach (string hex in s.RigPaintRamp)
                {
                    Assert.That(ColorUtility.TryParseHtmlString(hex, out Color c), Is.True, hex);
                    Color.RGBToHSV(c, out _, out float sat, out _);
                    Assert.That(c.b, Is.GreaterThanOrEqualTo(c.r), $"{s.Id} {hex}: a cool grey leans blue, not warm");
                    Assert.That(sat, Is.LessThan(0.15f), $"{s.Id} {hex}: a grey, not a colour");
                }

            foreach (var s in reds)
                foreach (string hex in s.RigPaintRamp)
                {
                    Assert.That(ColorUtility.TryParseHtmlString(hex, out Color c), Is.True, hex);
                    Color.RGBToHSV(c, out float hue, out float sat, out _);
                    Assert.That(c.r, Is.GreaterThan(c.g).And.GreaterThan(c.b), $"{s.Id} {hex}: still a red");
                    // Owner call 2026-12-05: the brick read too brown (hue 9.5-15 deg). A sun-faded RED sits
                    // within 9 deg of pure red, and keeps enough colour not to slide into a brown-grey.
                    Assert.That(hue < 0.025f || hue > 0.95f, Is.True, $"{s.Id} {hex}: a faded red, not brown, orange or pink");
                    Assert.That(sat, Is.LessThan(0.55f), $"{s.Id} {hex}: sun-faded, not fresh paint");
                    Assert.That(sat, Is.GreaterThan(0.38f), $"{s.Id} {hex}: still reads red, not a brown-grey");
                }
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
            var savedEnv = GameServices.Environment;
            var recorder = new RecordingPresentation();
            VehicleMeshPresentation.Service = recorder;
            GameServices.Environment = new SeedEnv(4242);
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

                Assert.That(parked.AwaitingWorldSeed, Is.False);
                var expected = ParkedVehicle.ResolvePaint(dually, null, "", new Vector2(31.2f, -8.4f), 4242);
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
                GameServices.Environment = savedEnv;
            }
        }

        /// <summary>
        /// Dressed before the world exists, she makes no pick and is drawn by nothing; when the seed arrives she
        /// is picked once, from the REAL seed, and shown. She never wears a seed-0 guess first. A named scheme
        /// needs no seed and is shown at once.
        /// </summary>
        [Test]
        public void BeforeTheWorldExists_SheWaitsHidden_ThenIsPickedOnceFromTheRealSeed()
        {
            var saved = VehicleMeshPresentation.Service;
            var savedEnv = GameServices.Environment;
            var recorder = new RecordingPresentation();
            VehicleMeshPresentation.Service = recorder;
            GameServices.Environment = null;
            var go = new GameObject("paint-test-early-dually");
            try
            {
                var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>(VehicleFolder + "/Dually3500.asset");
                var at = new Vector2(12.3f, 4.5f);
                go.transform.position = at;

                // A seed whose pick differs from seed 0's, so a guess would be visible as the wrong colour.
                var guess = ParkedVehicle.ResolvePaint(dually, null, "", at, 0);
                int seed = Enumerable.Range(1, 64).First(s => ParkedVehicle.ResolvePaint(dually, null, "", at, s) != guess);
                var real = ParkedVehicle.ResolvePaint(dually, null, "", at, seed);

                // Her visual child exists with a renderer, so hiding is observable without the Art service.
                var visual = new GameObject(VehicleSkinner.VisualChildName);
                visual.transform.SetParent(go.transform, false);
                var body = visual.AddComponent<MeshRenderer>();

                var parked = go.AddComponent<ParkedVehicle>();
                parked.Configure(dually, drivable: false);
                recorder.BodyPaints.Clear();
                recorder.FittingPaints.Clear();
                parked.Skin();

                Assert.That(ParkedVehicle.NeedsWorldSeed(dually, null), Is.True);
                Assert.That(parked.AwaitingWorldSeed, Is.True, "no world: she must wait");
                Assert.That(parked.Paint, Is.Null, "no pick before the seed exists");
                Assert.That(recorder.BodyPaints.Concat(recorder.FittingPaints), Is.All.Null, "no scheme handed out early");
                Assert.That(body.forceRenderingOff, Is.True, "dressed but drawn by nothing while she waits");

                GameServices.Environment = new SeedEnv(seed);
                recorder.BodyPaints.Clear();
                recorder.FittingPaints.Clear();
                parked.Skin();   // what her wait does when the seed arrives

                Assert.That(parked.AwaitingWorldSeed, Is.False);
                Assert.That(parked.Paint, Is.SameAs(real), "picked from the real seed");
                Assert.That(parked.Paint, Is.Not.SameAs(guess));
                Assert.That(recorder.BodyPaints, Is.All.SameAs(real));
                Assert.That(recorder.FittingPaints, Is.All.SameAs(real));
                Assert.That(body.forceRenderingOff, Is.False, "shown once she is picked");

                // A named scheme needs no seed: shown at once even with no world.
                GameServices.Environment = null;
                var named = dually.PaintSchemes[dually.PaintSchemes.Length - 1];
                parked.ConfigurePaint(named);
                parked.Skin();
                Assert.That(ParkedVehicle.NeedsWorldSeed(dually, named), Is.False);
                Assert.That(parked.AwaitingWorldSeed, Is.False);
                Assert.That(parked.Paint, Is.SameAs(named));
                Assert.That(body.forceRenderingOff, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
                VehicleMeshPresentation.Service = saved;
                GameServices.Environment = savedEnv;
            }
        }

        // ---- the row rule (owner 2026-12-05): a row does not repeat its neighbour's colour -------------------

        static readonly Vector2[] DuallyRow =
            Enumerable.Range(0, 5).Select(i => new Vector2(-9f + i * 4.5f, 3.2f)).ToArray();   // the engine plate's row

        static IEnumerable<int[]> Permutations(int n)
        {
            var a = Enumerable.Range(0, n).ToArray();
            yield return (int[])a.Clone();
            var c = new int[n];
            for (int i = 0; i < n;)
            {
                if (c[i] < i)
                {
                    int j = i % 2 == 0 ? 0 : c[i];
                    (a[j], a[i]) = (a[i], a[j]);
                    yield return (int[])a.Clone();
                    c[i]++; i = 0;
                }
                else { c[i] = 0; i++; }
            }
        }

        /// <summary>Five Duallys in a row, over 64 seeds: no two neighbours wear one scheme, the same seed gives
        /// the same row every time, and every one of the 120 orders the row could be listed (woken) in gives that
        /// same row.</summary>
        [Test]
        public void FiveDuallysInARow_NeverShowTwoEqualNeighbours_AndTheRowDoesNotDependOnWakeOrder()
        {
            var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>(VehicleFolder + "/Dually3500.asset");
            int count = dually.PaintSchemes.Length;
            Assert.That(count, Is.GreaterThanOrEqualTo(3), "two neighbours each side need three schemes to avoid");
            float radius = GameConfig.DefaultVehiclePaintNeighbourRadiusMeters;
            Assert.That(radius, Is.GreaterThan(4.5f).And.LessThan(9f), "the next bay is in reach, the one after is not");
            string[] keys = DuallyRow.Select(at => VehiclePaintPick.PlacementKey(dually.Id, at)).ToArray();
            var perms = Permutations(5).ToList();
            Assert.That(perms, Has.Count.EqualTo(120));

            int collidedDefaults = 0;
            for (int seed = 1; seed <= 64; seed++)
            {
                var placements = Enumerable.Range(0, 5)
                    .Select(i => new VehiclePaintPick.RowPlacement(keys[i], DuallyRow[i])).ToArray();
                int[] row = VehiclePaintPick.IndicesInRow(seed, placements, count, radius);
                for (int i = 1; i < 5; i++)
                    Assert.That(row[i], Is.Not.EqualTo(row[i - 1]), $"seed {seed}: bays {i - 1} and {i} share a colour");
                Assert.That(VehiclePaintPick.IndicesInRow(seed, placements, count, radius), Is.EqualTo(row),
                    $"seed {seed}: the same seed must give the same row");
                foreach (int[] p in perms)
                {
                    int[] shuffled = VehiclePaintPick.IndicesInRow(seed, p.Select(i => placements[i]).ToArray(), count, radius);
                    for (int k = 0; k < 5; k++)
                        Assert.That(shuffled[k], Is.EqualTo(row[p[k]]),
                            $"seed {seed}, order {string.Join(",", p)}: the row depends on the order it woke in");
                }
                for (int i = 1; i < 5; i++)
                    if (VehiclePaintPick.Index(seed, keys[i], count) == VehiclePaintPick.Index(seed, keys[i - 1], count))
                        collidedDefaults++;
            }
            Assert.That(collidedDefaults, Is.GreaterThan(0), "no seed repeated a neighbour's default: the rule went untested");
        }

        /// <summary>The step is the NEXT scheme in her list, a settled (named or earlier) neighbour is never moved,
        /// a neighbour beyond the radius does not count, and a radius of 0 turns the rule off.</summary>
        [Test]
        public void TheLaterPlacementTakesTheNextScheme_ASettledOneNeverMoves()
        {
            const int count = 5;
            for (int seed = 1; seed <= 64; seed++)
            {
                var a = new VehiclePaintPick.RowPlacement("k.a", new Vector2(0f, 0f));
                int pa = VehiclePaintPick.Index(seed, "k.a", count);
                // b stands 4 m away and is settled on a's pick; a is free: it must step to the next scheme.
                var b = new VehiclePaintPick.RowPlacement("k.b", new Vector2(4f, 0f), pa);
                int[] r = VehiclePaintPick.IndicesInRow(seed, new[] { a, b }, count, 8f);
                Assert.That(r[1], Is.EqualTo(pa), "a settled placement keeps its scheme");
                Assert.That(r[0], Is.EqualTo((pa + 1) % count), "the free one takes the next scheme in the list");

                var far = new VehiclePaintPick.RowPlacement("k.b", new Vector2(9f, 0f), pa);
                Assert.That(VehiclePaintPick.IndicesInRow(seed, new[] { a, far }, count, 8f)[0], Is.EqualTo(pa),
                            "beyond the radius a neighbour does not count");
                Assert.That(VehiclePaintPick.IndicesInRow(seed, new[] { a, b }, count, 0f)[0], Is.EqualTo(pa),
                            "radius 0: the rule is off");
            }
        }

        /// <summary>Real parked vehicles: five Duallys dressed left to right, and then five dressed right to left
        /// in the same spots, wear the same row, with no two neighbours alike and the row the pure rule gives; a
        /// sixth with a NAMED scheme in the middle of a row keeps it.</summary>
        [Test]
        public void ParkedDuallys_WearTheSameRowWhicheverWokeFirst_AndANamedOneKeepsItsScheme()
        {
            var saved = VehicleMeshPresentation.Service;
            var savedEnv = GameServices.Environment;
            VehicleMeshPresentation.Service = new RecordingPresentation();
            const int seed = 4242;
            GameServices.Environment = new SeedEnv(seed);
            var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>(VehicleFolder + "/Dually3500.asset");
            var made = new List<GameObject>();
            try
            {
                VehiclePaintSchemeDef[] Dress(IEnumerable<int> order)
                {
                    var byBay = new ParkedVehicle[5];
                    foreach (int i in order)
                    {
                        var go = new GameObject($"row-dually-{i}");
                        made.Add(go);
                        go.transform.position = DuallyRow[i];
                        var p = go.AddComponent<ParkedVehicle>();
                        p.Configure(dually, drivable: false);
                        p.Skin();
                        byBay[i] = p;
                    }
                    var paints = byBay.Select(p => p.Paint).ToArray();
                    foreach (var go in made) Object.DestroyImmediate(go);
                    made.Clear();
                    return paints;
                }

                var forward = Dress(new[] { 0, 1, 2, 3, 4 });
                var backward = Dress(new[] { 4, 3, 2, 1, 0 });
                var shuffled = Dress(new[] { 2, 0, 4, 1, 3 });
                Assert.That(backward, Is.EqualTo(forward), "dressed right to left, the row changed");
                Assert.That(shuffled, Is.EqualTo(forward), "dressed out of order, the row changed");
                for (int i = 1; i < 5; i++) Assert.That(forward[i], Is.Not.SameAs(forward[i - 1]), $"bays {i - 1} and {i}");
                int[] pure = VehiclePaintPick.IndicesInRow(seed,
                    DuallyRow.Select(at => new VehiclePaintPick.RowPlacement(VehiclePaintPick.PlacementKey(dually.Id, at), at)).ToArray(),
                    dually.PaintSchemes.Length, ParkedVehicle.NeighbourRadiusMeters);
                Assert.That(forward, Is.EqualTo(pure.Select(i => dually.PaintSchemes[i]).ToArray()));

                // A named scheme is never changed, even when it equals a neighbour's pick.
                var named = forward[1];
                var go2 = new GameObject("row-dually-named");
                made.Add(go2);
                go2.transform.position = DuallyRow[1] + new Vector2(0f, 1f);
                var left = new GameObject("row-dually-left"); made.Add(left);
                left.transform.position = DuallyRow[1];
                var pl = left.AddComponent<ParkedVehicle>();
                pl.Configure(dually, drivable: false);
                pl.Skin();
                var pn = go2.AddComponent<ParkedVehicle>();
                pn.Configure(dually, drivable: false);
                pn.ConfigurePaint(pl.Paint);
                pn.Skin();
                Assert.That(pn.Paint, Is.SameAs(pl.Paint), "a named scheme is kept as named");
                Assert.That(named, Is.Not.Null);
            }
            finally
            {
                foreach (var go in made) if (go != null) Object.DestroyImmediate(go);
                VehicleMeshPresentation.Service = saved;
                GameServices.Environment = savedEnv;
            }
        }

        sealed class SeedEnv : IEnvironmentService
        {
            public SeedEnv(int seed) { WorldSeed = seed; }
            public int WorldSeed { get; }
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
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
