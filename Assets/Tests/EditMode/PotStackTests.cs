using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>Pots stack, and a deck is packed with stacks.</b> The rig's stacking contacts (floor on crown, the step
    /// between them), the stack def carrying the rig's facts, the merged stack mesh (one mesh, hidden faces gone,
    /// rigged tops, the far block) and the deck packer on every potting hull (inside her outline, clear of every
    /// reserve, the same answer twice, loaded far-first and set near-first).
    /// </summary>
    public class PotStackTests
    {
        private const string StowageFolder = "Assets/_Project/Data/Boats/DeckGear/PotStowage";

        // ---- the rig --------------------------------------------------------------------------------------

        [Test]
        public void TheRigStacksFloorOnCrown()
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            InstallPotRig(host);
            const string g = DeckGearMeshFleet.PotGlobalName;
            double h = host.EvaluateNumber($"{g}.DIMS.h"), b = host.EvaluateNumber($"{g}.DIMS.base");
            double step = host.EvaluateNumber($"{g}.STACK.step_m");
            Assert.AreEqual(h - b, step, 1e-9, "the pot above stands with its floor on the crown below");
            Assert.AreEqual(h, host.EvaluateNumber($"{g}.STACK.contact.top"), 1e-9);
            Assert.AreEqual(b, host.EvaluateNumber($"{g}.STACK.contact.floor"), 1e-9);
            Assert.AreEqual(0.44, step, 1e-9, "the step the stack plates were asked for");
            foreach (string wet in new[] { "false", "true" })
            {
                Assert.AreEqual(h, Extent(host, $"{g}.faces({wet})", "Math.max", 2), 1e-6, "the crown lath's top is the pot's top");
                Assert.AreEqual(0.0, Extent(host, $"{g}.faces({wet})", "Math.min", 2), 1e-6, "the runners stand on the ground");
            }
            Assert.AreEqual(h, Extent(host, $"{g}.rigFaces()", "Math.min", 2), 1e-6, "the warp and buoy lie on the crown");
            Assert.AreEqual(0.0, Extent(host, $"{g}.lodFaces()", "Math.min", 2), 1e-6);
            Assert.AreEqual(h, Extent(host, $"{g}.lodFaces()", "Math.max", 2), 1e-6, "one far tier is a low pot, its crown at h");
        }

        [Test]
        public void EveryStackPieceSharesThePotsMaterialOrder()
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            InstallPotRig(host);
            const string g = DeckGearMeshFleet.PotGlobalName;
            string dry = host.EvaluateString($"Object.keys({g}.mats(false)).join(',')");
            Assert.AreEqual(dry, host.EvaluateString($"Object.keys({g}.mats(true)).join(',')"), "wet keeps the order");
            StringAssert.EndsWith("ROPE,BUOY", dry, "new materials are appended, never inserted");
            foreach (string call in new[] { "faces(false)", "faces(true)", "rigFaces()", "lodFaces()" })
                Assert.AreEqual(0, host.EvaluateNumber($"{g}.{call}.filter(function(f){{return !{g}.mats(false)[f.mat];}}).length"),
                                $"{call}: every face names a material in mats()");
        }

        // ---- the stack def --------------------------------------------------------------------------------

        [Test]
        public void TheStackDefCarriesTheRigsFactsAndTheTuning()
        {
            PotStackDef def = LoadStackDef();
            using IRigScriptHost host = RigScriptHostFactory.Create();
            InstallPotRig(host);
            const string g = DeckGearMeshFleet.PotGlobalName;
            Assert.AreEqual(host.EvaluateNumber($"{g}.STACK.step_m"), def.StepMeters, 1e-5);
            Assert.AreEqual(host.EvaluateNumber($"{g}.DIMS.h"), def.HeightMeters, 1e-5);
            Assert.AreEqual(5, def.MaxTiersDeck);
            Assert.AreEqual(2, def.MaxTiersWashboard);
            Assert.AreEqual(5, def.MaxTiersOn(DeckStackSurface.Deck));
            Assert.AreEqual(2, def.MaxTiersOn(DeckStackSurface.Washboard));
            // The stack carries no mass: its trap does (one authored number per trap).
            var trap = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Fishing.TrapDef>("Assets/_Project/Data/Traps/LobsterTrap.asset");
            Assert.AreEqual(def.TrapDefId, trap.Id, "the stack names the trap it is made of");
            Assert.AreEqual(32f, trap.MassKg);
            Assert.IsTrue(trap.MassIsAssumption, "the pot's mass is an assumption until it is ruled");
            Assert.IsTrue(def.HasMeshes(), "bake the deck gear: the stack def is missing a mesh");
            Bounds b = def.PotMesh.Mesh.bounds;
            Assert.AreEqual(b.size.x, def.FootprintMeters.x, 0.002f, "the plan is the baked pot's own");
            Assert.AreEqual(b.size.y, def.FootprintMeters.y, 0.002f);
            Assert.AreEqual(def.PotMesh.Ramps.Length, def.RiggingMesh.Ramps.Length, "one ramp table for the whole stack");
            Assert.AreEqual(def.PotMesh.Ramps.Length, def.FarTierMesh.Ramps.Length);
        }

        // ---- the merged mesh ------------------------------------------------------------------------------

        [Test]
        public void OnePotStandingAloneLosesOnlyItsUnderside()
        {
            PotStackDef def = LoadStackDef();
            var cols = new List<PotColumn> { Column(Vector2.zero, false, def) };
            Mesh m = PotStackMeshBuilder.BuildNear(def, cols, new[] { 1 }, wet: false, rigged: false, out PotStackMeshStats s);
            try
            {
                int source = def.PotMesh.Mesh.triangles.Length / 3;
                Assert.AreEqual(source, s.TrianglesUnculled);
                Assert.Less(s.Triangles, source, "its underside is gone");
                Assert.Greater(s.Triangles, 0.75f * source, "and nothing else");
                Assert.AreEqual(1, s.Pots);
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void ABlockIsOneMeshWithItsHiddenFacesGone()
        {
            PotStackDef def = LoadStackDef();
            var cols = Block(3, 2, def, along: false);
            int[] tiers = Enumerable.Repeat(5, cols.Count).ToArray();
            Mesh m = PotStackMeshBuilder.BuildNear(def, cols, tiers, wet: false, rigged: true, out PotStackMeshStats s);
            try
            {
                Assert.AreEqual(30, s.Pots);
                Assert.AreEqual(6, s.Columns);
                Assert.AreEqual(1, m.subMeshCount, "one mesh, one draw");
                Assert.Less(s.Triangles, 0.75f * s.TrianglesUnculled, "the faces neighbours and upper tiers hide are dropped");
                Assert.AreEqual(s.Vertices, m.vertexCount);
                Assert.AreEqual(s.Vertices > 65000, m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32);
                Debug.Log($"[pot-stacks] 3x2x5 near rigged: {s.Triangles} tris of {s.TrianglesUnculled} unculled, {s.Vertices} verts");
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void ATierWithAPotOnItLosesItsCrown()
        {
            PotStackDef def = LoadStackDef();
            var cols = new List<PotColumn> { Column(Vector2.zero, false, def) };
            Mesh one = PotStackMeshBuilder.BuildNear(def, cols, new[] { 1 }, false, false, out PotStackMeshStats s1);
            Mesh two = PotStackMeshBuilder.BuildNear(def, cols, new[] { 2 }, false, false, out PotStackMeshStats s2);
            try
            {
                Assert.Less(s2.Triangles, 2 * s1.Triangles, "the lower pot's crown is inside the upper pot's floor");
                Assert.AreEqual(def.HeightMeters + def.StepMeters, two.bounds.max.z, 0.01f, "the second pot stands one step up");
            }
            finally { Object.DestroyImmediate(one); Object.DestroyImmediate(two); }
        }

        [Test]
        public void RiggingRidesOnlyTheTopPot()
        {
            PotStackDef def = LoadStackDef();
            var cols = new List<PotColumn> { Column(Vector2.zero, true, def) };
            Mesh bare = PotStackMeshBuilder.BuildNear(def, cols, new[] { 3 }, false, false, out PotStackMeshStats a);
            Mesh rigged = PotStackMeshBuilder.BuildNear(def, cols, new[] { 3 }, false, true, out PotStackMeshStats b);
            try
            {
                int rig = def.RiggingMesh.Mesh.triangles.Length / 3;
                Assert.Greater(b.Triangles, a.Triangles);
                Assert.LessOrEqual(b.Triangles - a.Triangles, rig, "one set of rigging, on the top pot");
                Assert.Greater(rigged.bounds.max.z, def.HeightMeters + 2 * def.StepMeters + 0.05f, "it lies on the top pot");
            }
            finally { Object.DestroyImmediate(bare); Object.DestroyImmediate(rigged); }
        }

        [Test]
        public void TheFarBlockIsAFewTrianglesPerTier()
        {
            PotStackDef def = LoadStackDef();
            Mesh src = def.FarTierMesh.Mesh;
            int tier = src.triangles.Length / 3;
            Assert.AreEqual(66, tier, "runners, six laths and five gaps round the arc, and a D at each end");
            // What a tier under another loses: the faces that look at the sky across its crown.
            int[] t = src.triangles;
            Vector3[] n = src.normals;
            int up = 0;
            for (int i = 0; i < t.Length; i += 3) if (n[t[i]].z > 0.7f) up++;
            Assert.AreEqual(10, up, "two crown laths and three gaps");
            var cols = new List<PotColumn> { Column(Vector2.zero, false, def) };
            Mesh m = PotStackMeshBuilder.BuildFar(def, cols, new[] { 5 }, out PotStackMeshStats s);
            try
            {
                Assert.AreEqual(4 * (tier - up) + tier, s.Triangles, "every tier but the top loses its crown");
                Assert.AreEqual(4 * def.StepMeters + def.HeightMeters, m.bounds.max.z, 1e-4f, "the far stack is as tall as the near one");
            }
            finally { Object.DestroyImmediate(m); }
            var block = Block(3, 2, def, along: false);
            Mesh far = PotStackMeshBuilder.BuildFar(def, block, Enumerable.Repeat(5, block.Count).ToArray(), out PotStackMeshStats f);
            try
            {
                Assert.Less(f.Triangles, 6 * (4 * (tier - up) + tier), "ends and flanks pressed against a neighbour are dropped");
                Debug.Log($"[pot-stacks] 3x2x5 far: {f.Triangles} tris");
            }
            finally { Object.DestroyImmediate(far); }
        }

        [Test]
        public void TheRuntimeDefDrawsWithThePotsShadingAndAWideEnoughCell()
        {
            PotStackDef def = LoadStackDef();
            var cols = Block(2, 2, def, along: true);
            Mesh m = PotStackMeshBuilder.BuildNear(def, cols, new[] { 5, 5, 5, 5 }, false, true, out _);
            HullPropMeshDef rt = PotStackMeshBuilder.CreateRuntimeDef(def.PotMesh, m, "hullprop.pot_stack_test");
            try
            {
                Assert.IsTrue(rt.IsUsable());
                Assert.IsTrue(rt.StandsOnDeck);
                Assert.AreEqual(def.PotMesh.FlatTones, rt.FlatTones);
                Assert.AreSame(def.PotMesh.Ramps, rt.Ramps);
                float reach = m.vertices.Max(v => new Vector2(v.x, v.y).magnitude + Mathf.Max(0f, v.z));
                Assert.GreaterOrEqual(rt.CellW / 2f, reach * rt.PxPerMetre, "the composite window covers the whole load");
            }
            finally { Object.DestroyImmediate(rt); Object.DestroyImmediate(m); }
        }

        // ---- the deck packer ------------------------------------------------------------------------------

        [Test]
        public void EveryPottingHullHasOneStowage()
        {
            var decks = AssetDatabase.FindAssets("t:BoatDeckDef", new[] { "Assets/_Project/Data/Boats/Decks" })
                .Select(gd => AssetDatabase.LoadAssetAtPath<BoatDeckDef>(AssetDatabase.GUIDToAssetPath(gd)))
                .Where(d => d != null && (d.name.StartsWith("LobsterInshore") || d.name.StartsWith("LobsterStandard") ||
                                          d.name.StartsWith("LobsterOffshore") || d.name == "CapeIslanderIso" || d.name == "PuntIso")).ToList();
            Assert.AreEqual(20, decks.Count, "eighteen lobster boats, the Cape Islander and the Punt");
            List<DeckPotStowageDef> stowages = LoadStowages();
            foreach (BoatDeckDef d in decks)
                Assert.AreEqual(1, stowages.Count(s => s.Deck == d), $"{d.name}: one stowage");
        }

        /// <summary>The editor reads a file that names a field twice without a word and keeps one of them.</summary>
        [Test]
        public void NoStowageFileListsAFieldTwice()
        {
            string[] files = Directory.GetFiles(StowageFolder, "*.asset");
            Assert.GreaterOrEqual(files.Length, 20);
            foreach (string file in files)
            {
                string[] twice = File.ReadLines(file)
                    .Select(l => System.Text.RegularExpressions.Regex.Match(l, @"^  (\w+):")).Where(m => m.Success)
                    .GroupBy(m => m.Groups[1].Value).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
                Assert.IsEmpty(twice, $"{file} lists {string.Join(", ", twice)} twice");
            }
        }

        [Test]
        public void EveryStackStandsInsideItsDeckAndClearOfTheReserves()
        {
            PotStackDef pot = LoadStackDef();
            int railStacks = 0;
            foreach (DeckPotStowageDef s in LoadStowages())
            {
                List<PotColumn> cols = DeckPotPacker.Pack(s.Deck, s, pot);
                Assert.Greater(cols.Count(c => c.Surface == DeckStackSurface.Deck), 0, $"{s.Id}: no stack fits");
                DeckArea area = s.Deck.Areas.First(a => a.Id == s.AreaIds[0]);
                Vector2[] sole = s.SoleOutlineMeters != null && s.SoleOutlineMeters.Length > 2 ? s.SoleOutlineMeters : area.Outline;
                for (int i = 0; i < cols.Count; i++)
                {
                    Rect r = cols[i].PlanRect;
                    bool rail = cols[i].Surface == DeckStackSurface.Washboard;
                    if (rail)
                    {
                        railStacks++;
                        Assert.IsTrue(cols[i].AlongHull, $"{s.Id} column {i}: a rail stack lies along the rail");
                        Assert.AreEqual(2, cols[i].MaxTiers, $"{s.Id} column {i}: two high on a washboard");
                        DeckArea board = s.Deck.Areas.First(a => a.Kind == DeckAreaKind.Washboard && a.Id.Contains(r.center.x > 0f ? "starboard" : "port"));
                        int bi = System.Array.IndexOf(s.Deck.Areas, board);
                        Assert.GreaterOrEqual(cols[i].BaseLocalMeters.z, s.Deck.HeightAt(bi, r.center) - 1e-4f, $"{s.Id} column {i} sinks into the board");
                    }
                    else if (cols[i].OnLid)
                    {
                        DeckCasing under = s.Deck.Casings.Single(b => s.LidCasingIds.Contains(b.Id) && b.PlanRect.Overlaps(r));
                        Assert.IsTrue(under.PlanRect.Contains(r.min) && under.PlanRect.Contains(r.max), $"{s.Id} column {i} hangs over the lid");
                        Assert.AreEqual(under.TopMeters, cols[i].BaseLocalMeters.z, 1e-4f, $"{s.Id} column {i} stands on the lid");
                        float top = under.TopMeters + (cols[i].MaxTiers - 1) * pot.StepMeters;
                        float beside = s.Deck.HeightAt(System.Array.IndexOf(s.Deck.Areas, area), r.center) + (pot.MaxTiersDeck - 1) * pot.StepMeters;
                        Assert.AreEqual(beside, top, 0.5f * pot.StepMeters, $"{s.Id} column {i}: as high as the stacks beside it");
                    }
                    else
                    {
                        foreach (DeckCasing casing in s.Deck.Casings)
                            Assert.IsFalse(casing.PlanRect.Overlaps(r), $"{s.Id} column {i} stands through her {casing.Id}");
                        Assert.AreEqual(s.Deck.name == "PuntIso", cols[i].AlongHull, $"{s.Id} column {i}: only the narrow Punt loads lengthwise");
                        Assert.IsTrue(DeckPotPacker.Fits(r, sole, null), $"{s.Id} column {i} leaves the deck");
                        float e = s.EdgeInsetMeters;
                        Assert.IsTrue(DeckPotPacker.Fits(new Rect(r.x - e, r.y - e, r.width + 2f * e, r.height + 2f * e), sole, null),
                                      $"{s.Id} column {i} stands on the line of the bulwarks or the transom");
                        Assert.AreEqual(s.Deck.HeightAt(System.Array.IndexOf(s.Deck.Areas, area), r.center), cols[i].BaseLocalMeters.z, 1e-4f,
                                        $"{s.Id} column {i} stands on the sole");
                        Assert.AreEqual(5, cols[i].MaxTiers);
                    }
                    foreach (PotStowageReserve q in s.Reserves)
                    {
                        if (rail && q.DeckOnly) continue;
                        Rect rq = Rect.MinMaxRect(q.Min.x, q.Min.y, q.Max.x, q.Max.y);
                        bool overlaps = r.xMin < rq.xMax - 1e-3f && r.xMax > rq.xMin + 1e-3f && r.yMin < rq.yMax - 1e-3f && r.yMax > rq.yMin + 1e-3f;
                        Assert.IsFalse(overlaps, $"{s.Id} column {i} stands in the {q.Kind} reserve");
                    }
                    for (int j = i + 1; j < cols.Count; j++)
                        Assert.IsFalse(r.Overlaps(cols[j].PlanRect), $"{s.Id} columns {i} and {j} overlap");
                }
            }
            Assert.Greater(railStacks, 0, "some washboard takes stacks");
        }

        /// <summary>The Cape's load as ruled: 7 deck stacks around the engine casing, 3 on the rails, one of 4 on the lid.</summary>
        [Test]
        public void TheCapeCarriesFortyFive_WithOneStackOnTheEngineLid()
        {
            DeckPotStowageDef s = LoadStowages().Single(x => x.Deck.name == "CapeIslanderIso");
            DeckCasing engine = s.Deck.Casings.Single(b => b.Kind == "engine");
            Assert.Greater(engine.TopMeters, 0.72f, "her engine casing is measured from her own drawing");
            List<PotColumn> cols = DeckPotPacker.Pack(s.Deck, s, LoadStackDef());
            Assert.AreEqual(7, cols.Count(c => c.Surface == DeckStackSurface.Deck && !c.OnLid));
            Assert.AreEqual(3, cols.Count(c => c.Surface == DeckStackSurface.Washboard));
            Assert.AreEqual(4, cols.Single(c => c.OnLid).MaxTiers);
            Assert.AreEqual(45, DeckPotPacker.Capacity(cols));
        }

        /// <summary>The engine's lid stays free until every other place is full, and is the first to be cleared.</summary>
        [Test]
        public void TheLidIsLoadedLast_AndClearedFirst()
        {
            PotStackDef pot = LoadStackDef();
            int lids = 0;
            foreach (DeckPotStowageDef s in LoadStowages())
            {
                List<PotColumn> cols = DeckPotPacker.Pack(s.Deck, s, pot);
                int onLid = cols.Where(c => c.OnLid).Sum(c => c.MaxTiers), beside = DeckPotPacker.Capacity(cols) - onLid;
                if (onLid > 0) lids++;
                for (int aboard = 0; aboard <= beside + onLid; aboard++)
                {
                    int[] tiers = DeckPotPacker.Fill(cols, s.HaulerLocalMeters, aboard);
                    Assert.AreEqual(aboard, tiers.Sum(), $"{s.Id}: every pot aboard stands somewhere");
                    Assert.AreEqual(Mathf.Max(0, aboard - beside), Enumerable.Range(0, cols.Count).Where(i => cols[i].OnLid).Sum(i => tiers[i]),
                                    $"{s.Id}: {aboard} aboard");
                }
            }
            Assert.AreEqual(1, lids, "only the Cape has a casing with a lid that takes pots");
        }

        [Test]
        public void ThePackerGivesTheSameAnswerTwice()
        {
            PotStackDef pot = LoadStackDef();
            foreach (DeckPotStowageDef s in LoadStowages())
            {
                List<PotColumn> a = DeckPotPacker.Pack(s.Deck, s, pot), b = DeckPotPacker.Pack(s.Deck, s, pot);
                Assert.AreEqual(a.Count, b.Count, s.Id);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(a[i].BaseLocalMeters, b[i].BaseLocalMeters, $"{s.Id} column {i}");
                    Assert.AreEqual(a[i].AlongHull, b[i].AlongHull, $"{s.Id} column {i}");
                }
            }
        }

        /// <summary>The cockpit aft of the house after the reserves, five high, round ends out, plus two-high rail stacks. Smaller than the whole-deck estimate
        /// (which counted the house floor and the foredeck); the ranges are the class's, wide enough for its three
        /// regional builds.</summary>
        [TestCase("PuntIso", 5, 5)]
        [TestCase("Inshore", 20, 35)]
        [TestCase("Standard", 40, 80)]
        [TestCase("Offshore", 80, 130)]
        [TestCase("CapeIslander", 45, 45)]
        public void EachClassCarriesAPlausibleLoad(string cls, int min, int max)
        {
            PotStackDef pot = LoadStackDef();
            var rows = LoadStowages().Where(s => s.Deck.name.Contains(cls)).ToList();
            Assert.Greater(rows.Count, 0, cls);
            foreach (DeckPotStowageDef s in rows)
            {
                List<PotColumn> cols = DeckPotPacker.Pack(s.Deck, s, pot);
                int cap = DeckPotPacker.Capacity(cols);
                int rail = cols.Count(c => c.Surface == DeckStackSurface.Washboard);
                Debug.Log($"[pot-stacks] {s.Deck.name}: {cap} pots ({cols.Count - rail} deck stacks, {rail} washboard stacks)");
                Assert.That(cap, Is.InRange(min, max), $"{s.Deck.name}");
            }
        }

        [Test]
        public void ADeckIsSetFromTheRailsIn_SoTheLastStacksStandInboard()
        {
            PotStackDef pot = LoadStackDef();
            foreach (DeckPotStowageDef s in LoadStowages())
            {
                List<PotColumn> cols = DeckPotPacker.Pack(s.Deck, s, pot);
                int cap = DeckPotPacker.Capacity(cols);
                int[] full = DeckPotPacker.Fill(cols, s.HaulerLocalMeters, cap + 7);
                Assert.AreEqual(cap, full.Sum(), $"{s.Id}: a deck holds no more than its stacks");
                Assert.AreEqual(0, DeckPotPacker.Fill(cols, s.HaulerLocalMeters, 0).Sum());
                List<int> deck = Enumerable.Range(0, cols.Count).Where(i => cols[i].Surface != DeckStackSurface.Washboard && !cols[i].OnLid).ToList();
                Vector2 middle = deck.Aggregate(Vector2.zero, (m, i) => m + (Vector2)cols[i].BaseLocalMeters) / deck.Count;
                float From(int i) => ((Vector2)cols[i].BaseLocalMeters - middle).magnitude;
                foreach (int left in new[] { cap / 2, 5, 2 })
                {
                    int[] some = DeckPotPacker.Fill(cols, s.HaulerLocalMeters, left);
                    Assert.AreEqual(left, some.Sum());
                    for (int i = 0; i < cols.Count; i++)
                    {
                        if (some[i] == 0) continue;
                        if (cols[i].Surface == DeckStackSurface.Washboard || cols[i].OnLid)
                            Assert.IsTrue(deck.All(k => some[k] == cols[k].MaxTiers), $"{s.Id}: a rail stack outlasts a deck stack");
                        else
                            foreach (int k in deck)
                                if (some[k] == 0)
                                    Assert.LessOrEqual(From(i), From(k) + 1e-3f, $"{s.Id} with {left} aboard: column {i} outlasts the more inboard {k}");
                    }
                }
            }
        }
        // ---- helpers --------------------------------------------------------------------------------------

        private static PotStackDef LoadStackDef()
        {
            var def = AssetDatabase.LoadAssetAtPath<PotStackDef>(DeckGearMeshBaker.PotStackPath);
            Assert.IsNotNull(def, "bake the deck gear: no pot stack def");
            return def;
        }

        private static List<DeckPotStowageDef> LoadStowages() =>
            AssetDatabase.FindAssets("t:DeckPotStowageDef", new[] { StowageFolder })
                .Select(gd => AssetDatabase.LoadAssetAtPath<DeckPotStowageDef>(AssetDatabase.GUIDToAssetPath(gd)))
                .Where(s => s != null).ToList();

        private static PotColumn Column(Vector2 at, bool along, PotStackDef def) => new PotColumn
        {
            BaseLocalMeters = new Vector3(at.x, at.y, 0f),
            AlongHull = along,
            MaxTiers = 5,
            Surface = DeckStackSurface.Deck,
            HalfExtentsMeters = 0.5f * (along ? new Vector2(def.FootprintMeters.y, def.FootprintMeters.x) : def.FootprintMeters),
        };

        private static List<PotColumn> Block(int nx, int ny, PotStackDef def, bool along)
        {
            var cols = new List<PotColumn>();
            Vector2 plan = along ? new Vector2(def.FootprintMeters.y, def.FootprintMeters.x) : def.FootprintMeters;
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                    cols.Add(Column(new Vector2(i * (plan.x + 0.04f), j * (plan.y + 0.04f)), along, def));
            return cols;
        }

        private static double Extent(IRigScriptHost host, string faces, string fn, int axis) =>
            host.EvaluateNumber($"{fn}.apply(null,{faces}.map(function(f){{return {fn}.apply(null,f.v.map(function(v){{return v[{axis}];}}));}}))");

        private static void InstallPotRig(IRigScriptHost host)
        {
            RigCatalog.InstallModule(host, RigCatalog.Get(DeckGearMeshFleet.TurntableKey));
            host.Execute(File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, DeckGearMeshFleet.PotRigPath)));
        }
    }
}
