using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The owner's ruling of 2026-12-05 (no dots of any kind on any art: no ordered dither, no speckle, no
    /// scattered single pixels), past the buildings and the fish (<see cref="BuildingFlatTonesTests"/>): the
    /// catch items, appliances, held tools, birds and vehicles. Each rig reads its own <c>FLAT_TONES</c>;
    /// <c>{flat:false}</c> (or <c>FLAT_TONES.on=false</c>) is the A/B and still draws the old picture, which
    /// <c>tools/flat-tones/*.cjs --check --no-flat</c> proves byte for byte against the committed sheets.
    /// </summary>
    public sealed class ArtFlatTonesTests
    {
        static IRigScriptHost Host(params string[] rigKeys)
        {
            IRigScriptHost host = RigScriptHostFactory.Create();
            foreach (string key in rigKeys) RigCatalog.Install(host, RigCatalog.Get(key));
            return host;
        }

        // ---- 1. catch items: crustaceanRig2.js, shellfishRig2.js, the coast kit's shells and crab ------------------

        /// <summary>The crustacean plate (the lobster and rock crab icons): the shell lands on its nearer ramp step,
        /// the crab's speckle and the lobster's mottle are whole marks, so fewer lone pixels and checker cells than the
        /// old arm, and coverage is the old arm's at every pixel.</summary>
        [TestCase("lobster", "3.4")]
        [TestCase("crab", "5.0")]
        public void CrustaceanPlate_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string kind, string scale)
        {
            using IRigScriptHost host = Host("crustacean2");
            Assert.That(host.EvaluateNumber("Crustacean2.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            int w = (int)host.EvaluateNumber("Crustacean2.PW"), h = (int)host.EvaluateNumber("Crustacean2.PH");
            byte[] flat = host.EvaluateBytes($"Crustacean2.renderPlate('{kind}',{scale})");
            byte[] old = host.EvaluateBytes($"Crustacean2.renderPlate('{kind}',{scale},{{flat:false}})");
            Assert.That(old, Is.Not.EqualTo(flat), $"{kind}: the A/B arm is the old picture");
            Assert.That(Isolated(flat, w, h), Is.LessThan(Isolated(old, w, h)), $"{kind}: fewer lone pixels than the old arm");
            Assert.That(Checkerboards(flat, w, h), Is.LessThanOrEqualTo(Checkerboards(old, w, h)), $"{kind}: no more checker cells");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i], Is.EqualTo(old[i]), $"{kind}: flat tones never move coverage");
        }

        /// <summary>The crustaceans in the world (the storage sheets' cells): never more lone pixels or checker cells
        /// than the old arm, and the same coverage, except the burrowing crab, whose sand edge was itself a dither and is
        /// now one clean line.</summary>
        [TestCase("lobster", "walk")]
        [TestCase("lobster", "held")]
        [TestCase("crab", "walk")]
        [TestCase("crab", "sidle")]
        public void CrustaceanWorldCells_DrawFlatByDefault_AndKeepTheCoverage(string kind, string pose)
        {
            using IRigScriptHost host = Host("crustacean2");
            int w = (int)host.EvaluateNumber("Crustacean2.W"), h = (int)host.EvaluateNumber("Crustacean2.H");
            int flatIso = 0, oldIso = 0, flatChk = 0, oldChk = 0;
            for (int dir = 0; dir < 8; dir++)
            {
                string opts = $"{{dir:{dir},pose:'{pose}',frame:0";
                byte[] flat = host.EvaluateBytes($"Crustacean2.render('{kind}',{opts}}})");
                byte[] old = host.EvaluateBytes($"Crustacean2.render('{kind}',{opts},flat:false}})");
                flatIso += Isolated(flat, w, h); oldIso += Isolated(old, w, h);
                flatChk += Checkerboards(flat, w, h); oldChk += Checkerboards(old, w, h);
                for (int i = 3; i < flat.Length; i += 4)
                    Assert.That(flat[i], Is.EqualTo(old[i]), $"{kind} {pose} dir {dir}: flat tones never move coverage");
            }
            Assert.That(flatIso, Is.LessThanOrEqualTo(oldIso), $"{kind} {pose}: {flatIso} lone pixels flat against {oldIso}");
            Assert.That(flatChk, Is.LessThanOrEqualTo(oldChk), $"{kind} {pose}: {flatChk} checker cells flat against {oldChk}");
        }

        /// <summary>The burrowing crab: the sand cuts it on one line, so no pixel at the cut is left standing alone in
        /// the air, and the old arm still dithers that edge.</summary>
        [Test]
        public void BurrowingCrab_SandEdgeIsOneLine_AndTheOldArmStillDithersIt()
        {
            using IRigScriptHost host = Host("crustacean2");
            int w = (int)host.EvaluateNumber("Crustacean2.W"), h = (int)host.EvaluateNumber("Crustacean2.H");
            int flatLoose = 0, oldLoose = 0;
            for (int dir = 0; dir < 8; dir++)
            {
                flatLoose += LooseCoverage(host.EvaluateBytes($"Crustacean2.render('crab',{{dir:{dir},pose:'burrow',frame:1}})"), w, h);
                oldLoose += LooseCoverage(host.EvaluateBytes($"Crustacean2.render('crab',{{dir:{dir},pose:'burrow',frame:1,flat:false}})"), w, h);
            }
            Assert.That(oldLoose, Is.GreaterThan(0), "the A/B arm still dithers the sand edge");
            Assert.That(flatLoose, Is.LessThan(oldLoose), $"the flat cut leaves fewer loose pixels ({flatLoose} against {oldLoose})");
        }

        /// <summary>The clam plate (the soft-shell clam icon, and the quahog's and surf clam's through the coast kit):
        /// the shell and siphon land on their nearer step, the quahog's lip is one unbroken step, coverage unchanged.</summary>
        [TestCase("Shellfish2.renderPlate('clam',9.6{0})", "Shellfish2.PW", "Shellfish2.PH")]
        [TestCase("CoastSpecies.shellIcon('quahog'{0}).rgba", "Shellfish2.PW", "Shellfish2.PH")]
        [TestCase("CoastSpecies.shellIcon('surfclam'{0}).rgba", "Shellfish2.PW", "Shellfish2.PH")]
        public void ClamPlates_DrawFlatByDefault_AndKeepTheOldPictureAsTheAB(string expr, string wExpr, string hExpr)
        {
            using IRigScriptHost host = Host("fish2");
            RigCatalog.InstallModule(host, RigCatalog.Get("shellfish2"));
            RigCatalog.InstallModule(host, RigCatalog.Get("coastSpecies"));
            Assert.That(host.EvaluateNumber("Shellfish2.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            int w = (int)host.EvaluateNumber(wExpr), h = (int)host.EvaluateNumber(hExpr);
            byte[] flat = host.EvaluateBytes(string.Format(expr, ""));
            host.Execute("Shellfish2.FLAT_TONES.on=false;");
            byte[] old = host.EvaluateBytes(string.Format(expr, ""));
            host.Execute("Shellfish2.FLAT_TONES.on=true;");
            Assert.That(old, Is.Not.EqualTo(flat), $"{expr}: the A/B arm is the old picture");
            int fc = Checkerboards(flat, w, h), oc = Checkerboards(old, w, h);
            Assert.That(oc, Is.GreaterThan(20), $"{expr}: the A/B arm still dithers");
            // what checker cells stay are where a growth line's stair meets a tone step, not a dither
            Assert.That(fc, Is.LessThan(oc), $"{expr}: {fc} checker cells flat against {oc} dithered");
            Assert.That(Isolated(flat, w, h), Is.LessThanOrEqualTo(1), $"{expr}: at most one lone pixel (the old arm had many)");
            Assert.That(Isolated(old, w, h), Is.GreaterThan(5), $"{expr}: the A/B arm still speckles");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i], Is.EqualTo(old[i]), $"{expr}: flat tones never move coverage");
        }

        /// <summary>A heap of shells (the clam hod's fill): the odd darkened pixel is gone, the shells and the coverage
        /// are the old arm's.</summary>
        [Test]
        public void ShellfishHeap_DropsTheDarkSpeckle_AndKeepsTheShells()
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.InstallModule(host, RigCatalog.Get("shellfish2"));
            const string mask = "(x,y)=>((x-12)*(x-12)+(y-8)*(y-8)*2.2)<90";
            byte[] flat = host.EvaluateBytes($"Shellfish2.heap('clam',24,16,4,{mask},{{}})");
            byte[] old = host.EvaluateBytes($"Shellfish2.heap('clam',24,16,4,{mask},{{flat:false}})");
            string dark = host.EvaluateString("Shellfish2.PAL.clam[0]");
            int Dark(byte[] p) { int n = 0; for (int i = 0; i < p.Length; i += 4) if (p[i + 3] != 0 && Hex(p, i) == dark) n++; return n; }
            Assert.That(Dark(old), Is.GreaterThan(0), "the A/B arm still speckles");
            Assert.That(Dark(flat), Is.LessThan(Dark(old)), "fewer darkest pixels in the flat heap");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i], Is.EqualTo(old[i]), "flat tones never move coverage");
        }

        // ---- 2. appliances: applianceIsoRig.js ---------------------------------------------------------------------

        /// <summary>The appliances (the washroom and kitchen pieces, the chest freezers, the outhouse): no pixel unlike
        /// all eight neighbours, no near-black keyline (its ring is a tone step, so coverage is the old arm's at every
        /// pixel), and never more checker cells than the old arm, which still dithers, speckles and keylines.</summary>
        [TestCase("toilet", "{}")]
        [TestCase("fridge", "{door:3}")]
        [TestCase("bath", "{fill:1,froth:1}")]
        [TestCase("chestFreezer", "{lid:1,heap:2}")]
        [TestCase("outhouse", "{leaf:1}")]
        public void ApplianceRig_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string piece, string opts)
        {
            using IRigScriptHost host = Host("appliance");
            Assert.That(host.EvaluateNumber("ApplianceIso.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            int w = (int)host.EvaluateNumber("ApplianceIso.W"), h = (int)host.EvaluateNumber("ApplianceIso.H");
            int flatChk = 0, oldChk = 0;
            for (int dir = 0; dir < 8; dir += 3)
            {
                byte[] flat = host.EvaluateBytes($"ApplianceIso.render('{piece}',{dir},{opts})");
                byte[] old = host.EvaluateBytes($"ApplianceIso.render('{piece}',{dir},Object.assign({opts},{{flat:false}}))");
                string what = $"{piece} {opts} dir {dir}";
                Assert.That(Isolated(old, w, h), Is.GreaterThan(20), $"{what}: the A/B arm still dithers");
                Assert.That(Isolated(flat, w, h), Is.EqualTo(0), $"{what}: no pixel unlike all eight of its neighbours");
                flatChk += Checkerboards(flat, w, h); oldChk += Checkerboards(old, w, h);
                Assert.That(Keyline(old, 0x1a, 0x1c, 0x22), Is.GreaterThan(0), $"{what}: the A/B arm still keylines");
                Assert.That(Keyline(flat, 0x1a, 0x1c, 0x22), Is.EqualTo(0), $"{what}: no near-black keyline; the ring is a tone step");
                for (int i = 3; i < flat.Length; i += 4)
                    Assert.That(flat[i] > 0, Is.EqualTo(old[i] > 0), $"{what}: flat tones never move the silhouette");
            }
            Assert.That(flatChk, Is.LessThan(oldChk), $"{piece}: {flatChk} checker cells flat against {oldChk} in the old arm");
        }

        // ---- 3. held tools: rodIsoRig.js, shovelIsoRig.js ----------------------------------------------------------

        /// <summary>The rods (posed in hand and lying on the ground) and the clam spade: fewer lone pixels than the old
        /// arm, no near-black keyline (the ring is one ramp step darker, so the silhouette is the old arm's), summed over
        /// the eight facings. The rods also lose checker cells; the spade had almost none to lose (its grain is lines).</summary>
        [TestCase("rod", "RodIso", "{tier:'coast',pitch:0.5,yaw:0.3,bend:0.2}", true)]
        [TestCase("rod", "RodIso", "{tier:'deep',pitch:0.5,yaw:0.3,bend:0.2}", true)]
        [TestCase("rod", "RodIso", "{tier:'cane',rest:'ground',frame:0}", true)]
        [TestCase("shovel", "ShovelIso", "{pitch:0.6,yaw:0.2}", false)]
        [TestCase("shovel", "ShovelIso", "{rest:'ground'}", false)]
        public void HeldToolRig_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string key, string rig, string opts, bool fewerChecks)
        {
            using IRigScriptHost host = Host(key);
            Assert.That(host.EvaluateNumber($"{rig}.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            int w = (int)host.EvaluateNumber($"{rig}.W"), h = (int)host.EvaluateNumber($"{rig}.H");
            int flatIso = 0, oldIso = 0, flatChk = 0, oldChk = 0, oldKey = 0;
            for (int dir = 0; dir < 8; dir++)
            {
                byte[] flat = host.EvaluateBytes($"{rig}.render({dir},{opts})");
                byte[] old = host.EvaluateBytes($"{rig}.render({dir},Object.assign({opts},{{flat:false}}))");
                string what = $"{rig} {opts} dir {dir}";
                flatIso += Isolated(flat, w, h); oldIso += Isolated(old, w, h);
                flatChk += Checkerboards(flat, w, h); oldChk += Checkerboards(old, w, h);
                oldKey += Keyline(old, 0x10, 0x1a, 0x19);
                Assert.That(Keyline(flat, 0x10, 0x1a, 0x19), Is.EqualTo(0), $"{what}: no near-black keyline; the ring is a tone step");
                for (int i = 3; i < flat.Length; i += 4)
                    Assert.That(flat[i] > 0, Is.EqualTo(old[i] > 0), $"{what}: flat tones never move the silhouette");
            }
            Assert.That(oldKey, Is.GreaterThan(0), $"{rig} {opts}: the A/B arm still keylines");
            Assert.That(flatIso, Is.LessThan(oldIso), $"{rig} {opts}: {flatIso} lone pixels flat against {oldIso}");
            if (fewerChecks)
                Assert.That(flatChk, Is.LessThan(oldChk), $"{rig} {opts}: {flatChk} checker cells flat against {oldChk}");
        }

        // ---- 4. birds: seagullIsoRig.js, cormorantIsoRig.js --------------------------------------------------------

        /// <summary>The herring gull and the cormorant (one painter): every facet on its nearer ramp step, small
        /// plumage patches take the tone that walls them, so fewer lone pixels and no more checker cells than the old
        /// arm, summed over the eight facings; coverage is the old arm's at every pixel; and the {outline:true} A/B
        /// ring is a tone step, never the near-black keyline the old arm draws. The cormorant has no catalog entry
        /// (no game side yet), so its rig file is run as it stands.</summary>
        [TestCase("SeagullIso", "docs/art/rigs/seagullIsoRig.js", "{anim:'stand',frame:0}")]
        [TestCase("SeagullIso", "docs/art/rigs/seagullIsoRig.js", "{anim:'fly',frame:2}")]
        [TestCase("SeagullIso", "docs/art/rigs/seagullIsoRig.js", "{anim:'perch',frame:1}")]
        [TestCase("CormorantIso", "docs/art/rigs/cormorantIsoRig.js", "{anim:'stand',frame:0}")]
        [TestCase("CormorantIso", "docs/art/rigs/cormorantIsoRig.js", "{anim:'dry',frame:1}")]
        [TestCase("CormorantIso", "docs/art/rigs/cormorantIsoRig.js", "{anim:'float',frame:0}")]
        public void BirdRig_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string rig, string rigPath, string opts)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            host.Execute(System.IO.File.ReadAllText(System.IO.Path.Combine(RigCatalog.RepoRoot, rigPath)));
            Assert.That(host.EvaluateNumber($"{rig}.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            int w = (int)host.EvaluateNumber($"{rig}.W"), h = (int)host.EvaluateNumber($"{rig}.H");
            int flatIso = 0, oldIso = 0, flatChk = 0, oldChk = 0, oldKey = 0;
            for (int dir = 0; dir < 8; dir++)
            {
                byte[] flat = host.EvaluateBytes($"{rig}.render({dir},{opts})");
                byte[] old = host.EvaluateBytes($"{rig}.render({dir},Object.assign({opts},{{flat:false}}))");
                string what = $"{rig} {opts} dir {dir}";
                flatIso += Isolated(flat, w, h); oldIso += Isolated(old, w, h);
                flatChk += Checkerboards(flat, w, h); oldChk += Checkerboards(old, w, h);
                for (int i = 3; i < flat.Length; i += 4)
                    Assert.That(flat[i], Is.EqualTo(old[i]), $"{what}: flat tones never move coverage");
                byte[] ringed = host.EvaluateBytes($"{rig}.render({dir},Object.assign({opts},{{outline:true}}))");
                oldKey += Keyline(host.EvaluateBytes($"{rig}.render({dir},Object.assign({opts},{{outline:true,flat:false}}))"), 0x10, 0x1a, 0x19);
                Assert.That(Keyline(ringed, 0x10, 0x1a, 0x19), Is.EqualTo(0), $"{what}: an asked-for ring is a tone step, not the keyline");
            }
            Assert.That(oldKey, Is.GreaterThan(0), $"{rig} {opts}: the A/B arm still keylines when asked");
            Assert.That(flatIso, Is.LessThan(oldIso), $"{rig} {opts}: {flatIso} lone pixels flat against {oldIso}");
            Assert.That(flatChk, Is.LessThanOrEqualTo(oldChk), $"{rig} {opts}: {flatChk} checker cells flat against {oldChk}");
        }

        // ---- 5. meshes drawn by the facet shader: the vehicles (VehicleMeshDef) and the held props -----------------

        /// <summary>The whole committed fleet: every road vehicle, the Otter and the four trailers. Seventeen meshes
        /// when the switch went on for all of them; the count is a floor so a removed mesh is noticed, not a ceiling.</summary>
        const int VehicleMeshFloor = 17;

        static string[] CommittedVehicleMeshes()
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:VehicleMeshDef", new[] { "Assets/_Project/Data" });
            var paths = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++) paths[i] = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            System.Array.Sort(paths, System.StringComparer.Ordinal);
            return paths;
        }

        /// <summary>The dots on a mesh come from the facet shader's ordered dither, weighted per ramp. A flat def
        /// packs the flat weight for every body ramp; the switch is off by default, and off the def packs the rig's
        /// own weights, as before. Flat tones change the threshold, never a ramp colour or offset.</summary>
        [TestCase(1f)]
        [TestCase(0.28f)]
        public void FlatVehicle_PacksTheFlatWeight_AndTheDefaultKeepsTheRigsOwn(float rigWeight)
        {
            var def = UnityEngine.ScriptableObject.CreateInstance<HiddenHarbours.Core.VehicleMeshDef>();
            try
            {
                var colors = new[] { new UnityEngine.Color32(1, 2, 3, 255), new UnityEngine.Color32(4, 5, 6, 255) };
                def.Ramps = new[]
                {
                    new HiddenHarbours.Core.HullMeshDef.Ramp { Colors = colors, Offset = 1, DitherWeight = rigWeight },
                    new HiddenHarbours.Core.HullMeshDef.Ramp { Colors = colors, Offset = 0, DitherWeight = 1f },
                };
                Assert.That(def.FlatTones, Is.False, "a def is unchanged until it is switched");
                var rig = HiddenHarbours.Art.IsoFacetVehiclePresentationService.ToSetup(def);
                Assert.That(rig.RampDitherWeights, Is.EqualTo(new[] { rigWeight, 1f }));
                def.FlatTones = true;
                var flat = HiddenHarbours.Art.IsoFacetVehiclePresentationService.ToSetup(def);
                Assert.That(flat.RampDitherWeights, Is.EqualTo(new[] { HiddenHarbours.Core.VehicleMeshDef.FlatToneDitherWeight,
                                                                       HiddenHarbours.Core.VehicleMeshDef.FlatToneDitherWeight }));
                Assert.That(flat.Ramps, Is.EqualTo(rig.Ramps), "flat tones change the threshold, never the ramp");
                Assert.That(flat.RampOffsets, Is.EqualTo(rig.RampOffsets));
            }
            finally { UnityEngine.Object.DestroyImmediate(def); }
        }

        /// <summary>A held prop built from a flat def packs the flat weight for every face ramp, and a tone build's
        /// DitherScale cannot bring the dither back; the same def switched off packs the rig's weights. Run on a copy of
        /// the committed cane rod so the mesh is a real one.</summary>
        [Test]
        public void FlatHeldProp_PacksTheFlatWeight_EvenUnderATone()
        {
            var committed = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.HeldPropMeshDef>(
                "Assets/_Project/Data/Characters/HeldProps/RodCaneHeldMesh.asset");
            Assert.That(committed, Is.Not.Null);
            var def = UnityEngine.Object.Instantiate(committed);
            var made = new System.Collections.Generic.List<UnityEngine.Object> { def };
            try
            {
                var tone = new HiddenHarbours.Art.IsoFacetHeldPropMesh.Options { Tone = true, ToneGain = 1f, DitherScale = 1f };
                def.FlatTones = false;
                Assert.That(HiddenHarbours.Art.IsoFacetHeldPropMesh.TryBuild(def, tone, out var rig, out string why), Is.True, why);
                made.Add(rig.Mesh);
                def.FlatTones = true;
                Assert.That(HiddenHarbours.Art.IsoFacetHeldPropMesh.TryBuild(def, tone, out var flat, out why), Is.True, why);
                made.Add(flat.Mesh);
                int faces = def.Ramps.Length;
                Assert.That(faces, Is.GreaterThan(0));
                for (int m = 0; m < faces; m++)
                {
                    Assert.That(rig.RampDitherWeights[m], Is.EqualTo(def.Ramps[m].DitherWeight), $"ramp {m}: off, the rig's weight");
                    Assert.That(flat.RampDitherWeights[m], Is.EqualTo(HiddenHarbours.Core.HeldPropMeshDef.FlatToneDitherWeight),
                                $"ramp {m}: flat, whatever the tone's DitherScale");
                }
                Assert.That(System.Linq.Enumerable.Take(rig.RampDitherWeights, faces), Has.Some.GreaterThan(0f),
                            "the A/B arm still carries a dither to remove");
            }
            finally { foreach (var o in made) if (o != null) UnityEngine.Object.DestroyImmediate(o); }
        }

        /// <summary>Weight 0 is the nearer-step rule in the reference rasteriser the shader is held to.</summary>
        [Test]
        public void FlatToneDitherWeight_IsTheNearerStepRule()
        {
            Assert.That(HiddenHarbours.Core.VehicleMeshDef.FlatToneDitherWeight, Is.EqualTo(HiddenHarbours.Core.HeldPropMeshDef.FlatToneDitherWeight));
            for (int i = 0; i < 16; i++)
                Assert.That(RigMeshReferenceRasterizer.DitherThreshold((i + 0.5) / 16.0, HiddenHarbours.Core.VehicleMeshDef.FlatToneDitherWeight),
                            Is.EqualTo(0.5));
        }

        /// <summary>Every committed vehicle mesh draws flat, and so does every fitting it bolts on (wheels, knuckles,
        /// doors, hoods, gates, liftgate and landing-gear states): a door is body paint, and a dithered door on a flat
        /// cab reads as a different truck. Found by type, so a vehicle added later without the switch fails here.</summary>
        [Test]
        public void EveryVehicleMeshAndEveryFitting_DrawsFlat()
        {
            string[] meshes = CommittedVehicleMeshes();
            Assert.That(meshes.Length, Is.GreaterThanOrEqualTo(VehicleMeshFloor), "the committed vehicle fleet was found");
            var notFlat = new System.Collections.Generic.List<string>();
            int fittings = 0;
            foreach (string path in meshes)
            {
                var v = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.VehicleMeshDef>(path);
                Assert.That(v, Is.Not.Null, path);
                if (!v.FlatTones) notFlat.Add(path);
                foreach (var f in v.Wheels)
                {
                    if (f.Prop != null) { fittings++; if (!f.Prop.FlatTones) notFlat.Add($"{path} {f.Slot} ({f.Prop.Id})"); }
                    if (f.StateProps == null) continue;
                    foreach (var s in f.StateProps)
                        if (s != null) { fittings++; if (!s.FlatTones) notFlat.Add($"{path} {f.Slot} state ({s.Id})"); }
                }
            }
            Assert.That(fittings, Is.GreaterThan(0));
            Assert.That(notFlat, Is.Empty, "every vehicle mesh and fitting draws in flat stepped tones (owner ruling " +
                                           "2026-12-05); a new vehicle must set FlatTones:\n" + string.Join("\n", notFlat));
        }

        /// <summary>Every committed held prop draws flat.</summary>
        [Test]
        public void EveryHeldProp_DrawsFlat()
        {
            string[] held = UnityEditor.AssetDatabase.FindAssets("t:HeldPropMeshDef", new[] { "Assets/_Project/Data" });
            Assert.That(held.Length, Is.GreaterThan(0));
            foreach (string guid in held)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                Assert.That(UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.HeldPropMeshDef>(path).FlatTones, Is.True,
                            $"{path} draws in flat stepped tones; a new held prop must set FlatTones");
            }
        }

        // ---- shared measures --------------------------------------------------------------------------------------

        static int Keyline(byte[] rgba, int r, int g, int b)
        {
            int n = 0;
            for (int i = 0; i < rgba.Length; i += 4)
                if (rgba[i + 3] != 0 && rgba[i] == r && rgba[i + 1] == g && rgba[i + 2] == b) n++;
            return n;
        }

        static string Hex(byte[] p, int i) => $"#{p[i]:x2}{p[i + 1]:x2}{p[i + 2]:x2}";

        /// <summary>Opaque pixels with no opaque 4-neighbour: a speck of coverage in the air.</summary>
        static int LooseCoverage(byte[] rgba, int w, int h)
        {
            int n = 0;
            bool Op(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && rgba[(y * w + x) * 4 + 3] != 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (Op(x, y) && !Op(x - 1, y) && !Op(x + 1, y) && !Op(x, y - 1) && !Op(x, y + 1)) n++;
            return n;
        }

        /// <summary>Opaque pixels whose colour differs from all eight (opaque) neighbours.</summary>
        internal static int Isolated(byte[] rgba, int w, int h)
        {
            int n = 0;
            uint At(int x, int y) { int i = (y * w + x) * 4; return rgba[i + 3] == 0 ? 0u : (uint)(rgba[i] | rgba[i + 1] << 8 | rgba[i + 2] << 16 | 0xFF000000); }
            for (int y = 1; y + 1 < h; y++)
                for (int x = 1; x + 1 < w; x++)
                {
                    uint c = At(x, y);
                    if (c == 0) continue;
                    bool alone = true;
                    for (int dy = -1; dy <= 1 && alone; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            uint o = At(x + dx, y + dy);
                            if (o == 0 || o == c) { alone = false; break; }
                        }
                    if (alone) n++;
                }
            return n;
        }

        /// <summary>2x2 cells of the form a b / b a with a != b, all opaque: the ordered dither's mark.</summary>
        internal static int Checkerboards(byte[] rgba, int w, int h)
        {
            int n = 0;
            uint At(int x, int y) { int i = (y * w + x) * 4; return rgba[i + 3] == 0 ? 0u : (uint)(rgba[i] | rgba[i + 1] << 8 | rgba[i + 2] << 16 | 0xFF000000); }
            for (int y = 0; y + 1 < h; y++)
                for (int x = 0; x + 1 < w; x++)
                {
                    uint a = At(x, y), b = At(x + 1, y), c = At(x, y + 1), d = At(x + 1, y + 1);
                    if (a != 0 && b != 0 && a == d && b == c && a != b) n++;
                }
            return n;
        }
    }
}
