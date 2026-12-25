using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The nineteen lobster boats: a dash each and no two alike, a line in the paint the hull wears, and the
    /// things on the ledge that belong to the owner, not to the hull.</summary>
    public class HelmLobsterDashesTests
    {
        private const int Boats = 19;
        private static readonly string[] Neighbours =
        {
            "owner.arsenault_leo", "owner.campbell_hughie", "owner.doiron_yvette", "owner.macdonald_ross",
        };

        private readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            HelmDashLibrary.ResetIndex();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            GameServices.Reset();
        }

        private static List<(BoatHullDef hull, HelmDashDef dash, HelmDashStrip strip)> Lobsters()
        {
            var all = HelmOwnDashTests.Hulls().Where(h => h.Id.StartsWith("boat.lobster_", System.StringComparison.Ordinal))
                .Select(h => (h, HelmDashLibrary.Load(h.Id), HelmDashLibrary.Load(h.Id).StripFor(h.Id))).ToList();
            Assert.AreEqual(Boats, all.Count, "the lobster boats");
            return all;
        }

        private static IEnumerable<HelmDashSlot> Slots(HelmDashStrip s) => s.LeftOfWheel.Concat(s.RightOfWheel).Where(p => p.Kind != HelmBandPieceKind.Cap);

        [Test]
        public void EachLobsterBoat_HasADashNoOtherHas()
        {
            var all = Lobsters();
            Assert.AreEqual(Boats, all.Select(a => a.dash.Id).Distinct().Count(), "a dash each");
            Assert.AreEqual(Boats, all.Select(a => AssetDatabase.GetAssetPath(a.strip.Panel.Sheet)).Distinct().Count(), "a panel each");
            foreach (var a in all)
            {
                CollectionAssert.AreEqual(new[] { a.hull.Id }, a.dash.HullIds, a.hull.Id + ": hers alone");
                foreach (var b in all)
                {
                    if (a.hull == b.hull) continue;
                    // Her panel is always her own; besides it no other boat may share the wheel, the lever and the order.
                    bool same = a.dash.Wheel == b.dash.Wheel && Lever(a.strip) == Lever(b.strip)
                                && Slots(a.strip).Select(s => s.Kind).SequenceEqual(Slots(b.strip).Select(s => s.Kind));
                    Assert.IsFalse(same, $"{a.hull.Id} and {b.hull.Id}: wheel, lever and order are all the same");
                }
            }
        }

        private static string Lever(HelmDashStrip s)
        {
            HelmDashSlot drive = Slots(s).Single(p => p.Kind == HelmBandPieceKind.Drive);
            return (drive.Piece != null ? drive.Piece.Id : "") + s.LeftOfWheel.Any(p => p.Kind == HelmBandPieceKind.Drive);
        }

        [Test]
        public void InshoreBoats_CarryFewerDials_AndOffshoreBoatsTheFullerSet()
        {
            foreach (var a in Lobsters())
            {
                bool revs = Slots(a.strip).Any(s => s.Kind == HelmBandPieceKind.Tach), log = Slots(a.strip).Any(s => s.Kind == HelmBandPieceKind.SpeedLog);
                if (a.hull.Id.Contains("inshore")) Assert.IsFalse(revs || log, a.hull.Id + ": a small boat, the few dials she needs");
                if (a.hull.Id.Contains("offshore")) Assert.IsTrue(revs && log, a.hull.Id + ": revs and speed");
            }
        }

        [Test]
        public void TheHullsLine_TakesThePaintSheWears_AndARepaintedBoatFollows()
        {
            var cube = new GameObject("PaintOnly");
            _made.Add(cube);
            var driver = cube.AddComponent<MeshHullDriver>();
            foreach (var a in Lobsters())
            {
                Assert.IsTrue(a.strip.HullLine.IsSet, a.hull.Id + ": a line in the hull's colour");
                HullMeshDef mesh = a.hull.Visual.HullMesh;
                driver.Wears(mesh, null);
                Assert.IsTrue(driver.TryPaint(a.strip.HullLineRamp, out Color32 stripe), a.hull.Id);
                Assert.IsFalse(Mathf.Max(stripe.r, stripe.g, stripe.b) - Mathf.Min(stripe.r, stripe.g, stripe.b) < 24,
                               $"{a.hull.Id}: a stripe's colour, not the white or the steel beside it ({stripe})");
                int jobs = 0;
                foreach (HullPaintSchemeDef scheme in AssetDatabase.FindAssets("t:HullPaintSchemeDef")
                             .Select(g => AssetDatabase.LoadAssetAtPath<HullPaintSchemeDef>(AssetDatabase.GUIDToAssetPath(g))).Where(s => s.IsUsableFor(mesh)))
                {
                    driver.Wears(mesh, scheme);
                    Assert.IsTrue(driver.TryPaint(a.strip.HullLineRamp, out Color32 now), scheme.Id);
                    if (!now.Equals(stripe)) jobs++;
                }
                if (a.hull.Id == "boat.lobster_boat") Assert.Greater(jobs, 5, "she can be repainted, and the line shows it");
            }
        }

        [Test]
        public void TheLineIsRepainted_WhenTheHullIs_AndTheLedgeShowsItsOwnersThingsOnHisBoatAlone()
        {
            var a = Lobsters().Single(x => x.hull.Id == "boat.lobster_standard_hardtop_northumberland");
            var root = new GameObject("LobsterStrip", typeof(RectTransform), typeof(Canvas));
            _made.Add(root);
            var strip = new HelmOwnStrip(root.transform);
            strip.Bind(a.dash, a.hull.Id);
            _made.Add(strip.Layout);
            HelmFit fit = BoatEquipment.EffectiveFit(a.hull, new string[0]).WithBandLayout(strip.Layout);
            var band = new HelmBandController();
            band.Layout(fit.Rig, strip.Layout, 1920, 1080);
            var seat = new Seat { HullId = a.hull.Id, Fit = fit };

            strip.Draw(band, in fit, 1920, 1080, false, seat);
            Assert.AreEqual(0, strip.HullLine.Count, "nobody can say what she is painted: no line, never a guessed one");
            Assert.AreSame(a.strip.LedgeFor("").Sheet, strip.Ledge.mainTexture, "the player's boat: the plain things");
            seat.Paint = new Color32(188, 84, 70, 255);
            strip.Draw(band, in fit, 1920, 1080, false, seat);
            Assert.AreEqual(1, strip.HullLine.Count);
            Assert.AreEqual((Color)seat.Paint.Value, strip.HullLine.color);
            seat.Paint = new Color32(60, 110, 80, 255);
            strip.Draw(band, in fit, 1920, 1080, false, seat);
            Assert.AreEqual((Color)seat.Paint.Value, strip.HullLine.color, "painted again: the line follows");
            int builds = strip.Builds;
            strip.Draw(band, in fit, 1920, 1080, false, seat);
            Assert.AreEqual(builds, strip.Builds, "and a steady frame builds nothing");
            seat.OwnerId = "owner.arsenault_leo";
            strip.Draw(band, in fit, 1920, 1080, false, seat);
            Assert.AreSame(a.strip.LedgeFor(seat.OwnerId).Sheet, strip.Ledge.mainTexture, "his boat: his things");
            seat.OwnerId = "owner.somebody_else";
            strip.Draw(band, in fit, 1920, 1080, false, seat);
            Assert.AreSame(a.strip.LedgeFor("").Sheet, strip.Ledge.mainTexture, "the same hull in other hands: the plain things");
            band.ReleaseTextures();
        }

        [Test]
        public void TheOwnersThings_AreTheFourNeighbours_EachOnHisOwnHull()
        {
            var owned = new SortedDictionary<string, string>(System.StringComparer.Ordinal);
            foreach (var a in Lobsters())
            {
                Assert.AreEqual(1, a.strip.Ledges.Count(l => string.IsNullOrEmpty(l.OwnerId)), a.hull.Id + ": one plain ledge");
                foreach (HelmDashLedge l in a.strip.Ledges.Where(l => !string.IsNullOrEmpty(l.OwnerId))) owned.Add(l.OwnerId, a.hull.Id);
            }
            CollectionAssert.AreEqual(Neighbours, owned.Keys);
            var known = AssetDatabase.FindAssets("t:BoatOwnerDef").Select(g => AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            foreach (string id in Neighbours) Assert.IsTrue(known.Any(o => o.Id == id), id);
        }

        private sealed class Seat : IHelmInstruments
        {
            public Color32? Paint;
            public string OwnerId { get; set; } = "";
            public string HullId { get; set; }
            public HelmFit Fit { get; set; }
            public bool TryReadHullPaint(int ramp, out Color32 colour) { colour = Paint ?? default; return Paint.HasValue; }
            public bool TryReadDepth(out float metres) { metres = 0f; return false; }
            public bool TryReadPosition(out Vector2 at) { at = default; return false; }
            public SounderPrefs SounderPrefs => SounderPrefs.FromDefaults(DepthSounderSettings.Default);
            public void SetSounderPrefs(in SounderPrefs prefs) { }
        }
    }
}
