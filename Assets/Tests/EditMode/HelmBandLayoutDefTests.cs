using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.UI;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The helm band's layout is data</b> (<see cref="HelmBandLayoutDef"/>). The band's pieces used to
    /// be two C# tables in <c>HelmBandGeometry</c>, one for the skiffs and one for the pilothouses; the
    /// "old" numbers below are those tables' output, captured before they were deleted, and a layout
    /// authored with the old widths still reproduces them exactly. The shipped layouts then took the
    /// imported instrument art's widths (tach 112, fuel 88, the sounder, radar and plotter housings
    /// 112/112/120), pinned below as the current tables. The cut offsets stay the dash rig's
    /// (<see cref="HelmBandGeometry.CropOf"/>) and are pinned here too.
    /// </summary>
    public class HelmBandLayoutDefTests
    {
        private const string HelmsFolder = "Assets/_Project/Data/Boats/Helms";

        private static readonly ConsoleRigKind[] Rigs =
        {
            ConsoleRigKind.Console, ConsoleRigKind.Sport, ConsoleRigKind.Novi, ConsoleRigKind.Cape,
        };

        private readonly struct Want
        {
            public readonly HelmBandPieceKind Kind;
            public readonly HelmBandSide Side;
            public readonly int W, CropX, CropY;

            public Want(HelmBandPieceKind kind, HelmBandSide side, int w, int cropX = 0, int cropY = 0)
            {
                Kind = kind; Side = side; W = w; CropX = cropX; CropY = cropY;
            }
        }

        // The old Skiff table (console and sport), as it evaluated: 382 left of the wheel, 376 right.
        private static readonly Want[] OldSkiff =
        {
            new Want(HelmBandPieceKind.Cap, HelmBandSide.Left, 16),
            new Want(HelmBandPieceKind.Switches, HelmBandSide.Left, 134, 30, 288),
            new Want(HelmBandPieceKind.Tach, HelmBandSide.Left, 128, 40, 76),
            new Want(HelmBandPieceKind.SounderPlate, HelmBandSide.Left, 104),
            new Want(HelmBandPieceKind.Wheel, HelmBandSide.Centre, 256),
            new Want(HelmBandPieceKind.Compass, HelmBandSide.Right, 112),
            new Want(HelmBandPieceKind.Fuel, HelmBandSide.Right, 128, 432, 76),
            new Want(HelmBandPieceKind.Drive, HelmBandSide.Right, 120),
            new Want(HelmBandPieceKind.Cap, HelmBandSide.Right, 16),
        };

        // The old Pilot table (Novi and Cape), as it evaluated: 494 left of the wheel, 468 right.
        private static readonly Want[] OldPilot =
        {
            new Want(HelmBandPieceKind.Cap, HelmBandSide.Left, 16),
            new Want(HelmBandPieceKind.Switches, HelmBandSide.Left, 154, 34, 286),
            new Want(HelmBandPieceKind.Tach, HelmBandSide.Left, 116, 34, 142),
            new Want(HelmBandPieceKind.SounderPlate, HelmBandSide.Left, 104),
            new Want(HelmBandPieceKind.RadarPlate, HelmBandSide.Left, 104),
            new Want(HelmBandPieceKind.Wheel, HelmBandSide.Centre, 256),
            new Want(HelmBandPieceKind.Compass, HelmBandSide.Right, 112),
            new Want(HelmBandPieceKind.GpsPlate, HelmBandSide.Right, 104),
            new Want(HelmBandPieceKind.Fuel, HelmBandSide.Right, 116, 450, 142),
            new Want(HelmBandPieceKind.Drive, HelmBandSide.Right, 120),
            new Want(HelmBandPieceKind.Cap, HelmBandSide.Right, 16),
        };

        private static Want[] OldTable(ConsoleRigKind rig) => HelmDashGeometry.IsPilothouse(rig) ? OldPilot : OldSkiff;

        // The shipped skiff band at the art's widths: 374 left of the wheel, 336 right. The tach and fuel
        // cuts (the fallback when their art cannot be read) stay centred on the dash's gauges.
        private static readonly Want[] Skiff =
        {
            new Want(HelmBandPieceKind.Cap, HelmBandSide.Left, 16),
            new Want(HelmBandPieceKind.Switches, HelmBandSide.Left, 134, 30, 288),
            new Want(HelmBandPieceKind.Tach, HelmBandSide.Left, 112, 48, 76),
            new Want(HelmBandPieceKind.SounderPlate, HelmBandSide.Left, 112),
            new Want(HelmBandPieceKind.Wheel, HelmBandSide.Centre, 256),
            new Want(HelmBandPieceKind.Compass, HelmBandSide.Right, 112),
            new Want(HelmBandPieceKind.Fuel, HelmBandSide.Right, 88, 452, 76),
            new Want(HelmBandPieceKind.Drive, HelmBandSide.Right, 120),
            new Want(HelmBandPieceKind.Cap, HelmBandSide.Right, 16),
        };

        // The shipped pilothouse band at the art's widths: 506 left of the wheel, 456 right.
        private static readonly Want[] Pilot =
        {
            new Want(HelmBandPieceKind.Cap, HelmBandSide.Left, 16),
            new Want(HelmBandPieceKind.Switches, HelmBandSide.Left, 154, 34, 286),
            new Want(HelmBandPieceKind.Tach, HelmBandSide.Left, 112, 36, 142),
            new Want(HelmBandPieceKind.SounderPlate, HelmBandSide.Left, 112),
            new Want(HelmBandPieceKind.RadarPlate, HelmBandSide.Left, 112),
            new Want(HelmBandPieceKind.Wheel, HelmBandSide.Centre, 256),
            new Want(HelmBandPieceKind.Compass, HelmBandSide.Right, 112),
            new Want(HelmBandPieceKind.GpsPlate, HelmBandSide.Right, 120),
            new Want(HelmBandPieceKind.Fuel, HelmBandSide.Right, 88, 464, 142),
            new Want(HelmBandPieceKind.Drive, HelmBandSide.Right, 120),
            new Want(HelmBandPieceKind.Cap, HelmBandSide.Right, 16),
        };

        private static Want[] Table(ConsoleRigKind rig) => HelmDashGeometry.IsPilothouse(rig) ? Pilot : Skiff;

        // A layout authored with a table's own widths (no art), so the old tables can still be built.
        private HelmBandLayoutDef LayoutOf(Want[] table)
        {
            var left = new List<HelmBandSlot>();
            var right = new List<HelmBandSlot>();
            foreach (Want w in table)
            {
                if (w.Kind == HelmBandPieceKind.Wheel) continue;
                (w.Side == HelmBandSide.Left ? left : right).Add(new HelmBandSlot(w.Kind, w.W));
            }
            return Layout("helm_band.test_old", left.ToArray(), right.ToArray());
        }

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void DestroyMade()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private static void AssertBandIs(Want[] want, HelmBand band, string who)
        {
            Assert.AreEqual(want.Length, band.Count, who + ": the piece count");
            for (int i = 0; i < want.Length; i++)
            {
                HelmBandPiece p = band[i];
                string at = $"{who}, piece {i} ({want[i].Kind})";
                Assert.AreEqual(want[i].Kind, p.Kind, at + ": kind");
                Assert.AreEqual(want[i].Side, p.Side, at + ": side");
                Assert.AreEqual(want[i].W, p.W, at + ": width");
                Assert.AreEqual(want[i].CropX, p.CropX, at + ": cut x");
                Assert.AreEqual(want[i].CropY, p.CropY, at + ": cut y");
            }
        }

        private static List<HelmConsoleDef> Helms()
        {
            var helms = new List<HelmConsoleDef>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(HelmConsoleDef), new[] { HelmsFolder }))
                helms.Add(AssetDatabase.LoadAssetAtPath<HelmConsoleDef>(AssetDatabase.GUIDToAssetPath(guid)));
            return helms;
        }

        private HelmBandLayoutDef Layout(string id, HelmBandSlot[] left, HelmBandSlot[] right)
        {
            var def = ScriptableObject.CreateInstance<HelmBandLayoutDef>();
            def.Id = id;
            def.LeftOfWheel = left;
            def.RightOfWheel = right;
            _made.Add(def);
            return def;
        }

        // ---- the tables -------------------------------------------------------------------------------

        [Test]
        public void ALayoutAtTheOldWidths_StillReproducesTheOldTables_ForEveryRig()
        {
            foreach (ConsoleRigKind rig in Rigs)
            {
                HelmBand band = HelmBandGeometry.Build(rig, LayoutOf(OldTable(rig)));
                AssertBandIs(OldTable(rig), band, rig + " (old widths)");
                Assert.AreEqual(HelmDashGeometry.IsPilothouse(rig) ? 494 : 382, band.SideW(HelmBandSide.Left), rig + ": left");
                Assert.AreEqual(HelmDashGeometry.IsPilothouse(rig) ? 468 : 376, band.SideW(HelmBandSide.Right), rig + ": right");
            }
        }

        [Test]
        public void TheShippedLayouts_AreTheArtWidthTables_ForEveryRig()
        {
            foreach (ConsoleRigKind rig in Rigs)
            {
                AssertBandIs(Table(rig), HelmBandGeometry.For(rig), rig + " (rig fallback)");
                Assert.AreEqual(HelmDashGeometry.IsPilothouse(rig) ? 506 : 374, HelmBandGeometry.SideW(rig, HelmBandSide.Left), rig + ": left");
                Assert.AreEqual(HelmDashGeometry.IsPilothouse(rig) ? 456 : 336, HelmBandGeometry.SideW(rig, HelmBandSide.Right), rig + ": right");
            }
        }

        [Test]
        public void TheHousings_TakeTheirArtsWidths_112_112_120()
        {
            foreach (ConsoleRigKind rig in Rigs)
            {
                HelmBand band = HelmBandGeometry.For(rig);
                Assert.AreEqual(112, band[band.IndexOf(HelmBandPieceKind.SounderPlate)].W, rig + ": the sounder");
                int r = band.IndexOf(HelmBandPieceKind.RadarPlate), g = band.IndexOf(HelmBandPieceKind.GpsPlate);
                if (r >= 0) Assert.AreEqual(112, band[r].W, rig + ": the radar");
                if (g >= 0) Assert.AreEqual(120, band[g].W, rig + ": the plotter");
                Assert.AreEqual(HelmDashGeometry.IsPilothouse(rig), r >= 0 && g >= 0, rig + ": the pilothouses carry both");
            }
        }

        [Test]
        public void EveryHelmAsset_NamesItsLayout_AndTheBandItDrawsIsTheShippedTable()
        {
            List<HelmConsoleDef> helms = Helms();
            Assert.AreEqual(4, helms.Count, "the four console helms");
            var rigsSeen = new HashSet<ConsoleRigKind>();
            foreach (HelmConsoleDef helm in helms)
            {
                Assert.IsNotNull(helm.BandLayout, helm.Id + ": names a band layout");
                Assert.AreSame(HelmBandLayoutDef.ShippedFor(helm.Rig), helm.BandLayout,
                    helm.Id + ": names the shipped layout for its rig, so the fallback and the asset agree");
                rigsSeen.Add(helm.Rig);

                // Through the real fit path: the console's layout rides the fit to the band.
                HelmFit fit = BoatEquipment.EffectiveFit(helm, new List<string>());
                Assert.AreSame(helm.BandLayout, fit.BandLayout, helm.Id + ": the fit carries the layout");
                AssertBandIs(Table(helm.Rig), HelmBandGeometry.Build(fit.Rig, fit.BandLayout), helm.Id);

                var ctl = new HelmBandController();
                ctl.Layout(fit.Rig, fit.BandLayout, 1920, 1080);
                AssertBandIs(Table(helm.Rig), ctl.Band, helm.Id + " (controller)");
            }
            CollectionAssert.AreEquivalent(Rigs, rigsSeen, "one helm per console rig");
        }

        [Test]
        public void TheScreenLayout_IsUnchanged_ForEveryRig()
        {
            // Rects for a resolved band equal the rig-keyed ones, and the wheel stays centred.
            foreach (ConsoleRigKind rig in Rigs)
            {
                HelmBand band = HelmBandGeometry.Build(rig, HelmBandLayoutDef.ShippedFor(rig));
                for (int i = 0; i < band.Count; i++)
                    Assert.AreEqual(HelmBandLayout.PieceRect(rig, i, 1920, 1080), HelmBandLayout.PieceRect(band, i, 1920, 1080),
                        $"{rig}, piece {i}");
                Rect wheel = HelmBandLayout.PieceRect(band, band.WheelIndex, 1920, 1080);
                Assert.AreEqual(new Rect(832f, 0f, 256f, 144f), wheel, rig + ": the wheel");
            }
        }

        // ---- the data's own rules ---------------------------------------------------------------------

        [Test]
        public void EveryShippedLayout_FitsTheBand_WithAUniqueId()
        {
            HelmBandLayoutDef[] shipped = HelmBandLayoutDef.Shipped;
            Assert.AreEqual(2, shipped.Length, "the skiff band and the pilothouse band");
            var ids = new HashSet<string>();
            var rigOwner = new Dictionary<ConsoleRigKind, string>();
            foreach (HelmBandLayoutDef def in shipped)
            {
                Assert.IsTrue(ContentIdentityPolicy.IsWellFormed(def.Id), def.Id + ": a well-formed id");
                Assert.IsTrue(def.Id.StartsWith("helm_band.", System.StringComparison.Ordinal), def.Id + ": its prefix");
                Assert.IsTrue(ids.Add(def.Id), def.Id + ": unique");
                Assert.LessOrEqual(HelmBandLayoutDef.SideWidth(def.LeftOfWheel), HelmBandGeometry.SideMaxW, def.Id + ": the left side fits its 512");
                Assert.LessOrEqual(HelmBandLayoutDef.SideWidth(def.RightOfWheel), HelmBandGeometry.SideMaxW, def.Id + ": the right side fits its 512");
                Assert.LessOrEqual(def.LeftOfWheel.Length + 1 + def.RightOfWheel.Length, HelmBandGeometry.MaxPieces, def.Id + ": the piece buffers");
                Assert.IsNotEmpty(def.DefaultForRigs, def.Id + ": the default band for some rig");
                foreach (ConsoleRigKind rig in def.DefaultForRigs)
                {
                    Assert.IsTrue(HelmBandGeometry.CanDraw(rig, def), $"{def.Id}: drawable on {rig}");
                    Assert.IsFalse(rigOwner.ContainsKey(rig), $"{rig}: the default of {def.Id} and of another layout");
                    rigOwner[rig] = def.Id;
                }
            }
            CollectionAssert.AreEquivalent(Rigs, rigOwner.Keys, "every console rig has exactly one default band");
            Assert.IsNull(HelmBandLayoutDef.ShippedFor(ConsoleRigKind.None), "no band for a hull with no console");
        }

        [Test]
        public void TheEnum_IsAppendOnly()
        {
            // Serialized in the layout assets: these values never move.
            Assert.AreEqual(0, (int)HelmBandPieceKind.Cap);
            Assert.AreEqual(1, (int)HelmBandPieceKind.Switches);
            Assert.AreEqual(2, (int)HelmBandPieceKind.Tach);
            Assert.AreEqual(3, (int)HelmBandPieceKind.SounderPlate);
            Assert.AreEqual(4, (int)HelmBandPieceKind.RadarPlate);
            Assert.AreEqual(5, (int)HelmBandPieceKind.Wheel);
            Assert.AreEqual(6, (int)HelmBandPieceKind.Compass);
            Assert.AreEqual(7, (int)HelmBandPieceKind.GpsPlate);
            Assert.AreEqual(8, (int)HelmBandPieceKind.Fuel);
            Assert.AreEqual(9, (int)HelmBandPieceKind.Drive);
            Assert.AreEqual(10, (int)HelmBandPieceKind.WindDial);
            Assert.AreEqual(11, (int)HelmBandPieceKind.WindSpeed);
            Assert.AreEqual(12, (int)HelmBandPieceKind.SpeedLog);
        }

        // ---- the data drives the band, and a bad layout falls back --------------------------------------

        [Test]
        public void AnAuthoredLayout_IsWhatTheBandDraws()
        {
            // The skiff band with its sounder moved right of the drive and the tach widened: the gauge
            // cut recentres on the gauge, and nothing else is named in code.
            HelmBandLayoutDef def = Layout("helm_band.test_moved",
                new[] { new HelmBandSlot(HelmBandPieceKind.Cap, 16), new HelmBandSlot(HelmBandPieceKind.Switches, 134),
                        new HelmBandSlot(HelmBandPieceKind.Tach, 140) },
                new[] { new HelmBandSlot(HelmBandPieceKind.Compass, 112), new HelmBandSlot(HelmBandPieceKind.Fuel, 128),
                        new HelmBandSlot(HelmBandPieceKind.Drive, 120), new HelmBandSlot(HelmBandPieceKind.SounderPlate, 104),
                        new HelmBandSlot(HelmBandPieceKind.Cap, 16) });
            HelmBand band = HelmBandGeometry.Build(ConsoleRigKind.Console, def);
            Assert.AreSame(def, band.Layout);
            Assert.AreEqual(9, band.Count);
            Assert.AreEqual(3, band.WheelIndex, "three slots left of the wheel");
            Assert.AreEqual(HelmBandSide.Right, band[band.IndexOf(HelmBandPieceKind.SounderPlate)].Side);
            HelmBandPiece tach = band[band.IndexOf(HelmBandPieceKind.Tach)];
            Assert.AreEqual(HelmDashGeometry.RpmCx - 70, tach.CropX, "a wider tach stays centred on its gauge");

            var ctl = new HelmBandController();
            ctl.Layout(ConsoleRigKind.Console, def, 1920, 1080);
            Assert.AreSame(def, ctl.Band.Layout, "the controller lays out the helm's layout");
            Assert.AreEqual(9, ctl.PieceCount);
            ctl.Layout(ConsoleRigKind.Console, null, 1920, 1080);
            AssertBandIs(Skiff, ctl.Band, "back to the rig's shipped layout");
        }

        [Test]
        public void ALayoutTheBandCannotDraw_FallsBackToTheRigsShippedLayout()
        {
            var tooWide = Layout("helm_band.test_wide",
                new[] { new HelmBandSlot(HelmBandPieceKind.Cap, 16), new HelmBandSlot(HelmBandPieceKind.SounderPlate, 600) },
                new[] { new HelmBandSlot(HelmBandPieceKind.Cap, 16) });
            var wheelListed = Layout("helm_band.test_wheel",
                new[] { new HelmBandSlot(HelmBandPieceKind.Wheel, 256) }, new HelmBandSlot[0]);
            var narrowDrive = Layout("helm_band.test_drive",
                new HelmBandSlot[0], new[] { new HelmBandSlot(HelmBandPieceKind.Drive, 60) });
            var offTheDash = Layout("helm_band.test_cut",
                new HelmBandSlot[0], new[] { new HelmBandSlot(HelmBandPieceKind.Fuel, 400) });
            var tooMany = Layout("helm_band.test_many", new HelmBandSlot[6], new HelmBandSlot[6]);
            for (int i = 0; i < 6; i++)
            {
                tooMany.LeftOfWheel[i] = new HelmBandSlot(HelmBandPieceKind.Cap, 8);
                tooMany.RightOfWheel[i] = new HelmBandSlot(HelmBandPieceKind.Cap, 8);
            }

            foreach (HelmBandLayoutDef bad in new[] { tooWide, wheelListed, narrowDrive, offTheDash, tooMany })
            {
                Assert.IsFalse(HelmBandGeometry.CanDraw(ConsoleRigKind.Console, bad), bad.Id + ": refused");
                AssertBandIs(Skiff, HelmBandGeometry.Build(ConsoleRigKind.Console, bad), bad.Id + " falls back");
            }
            AssertBandIs(Pilot, HelmBandGeometry.Build(ConsoleRigKind.Cape, null), "no layout named: the rig's");
            Assert.AreEqual(0, HelmBandGeometry.Build(ConsoleRigKind.None, HelmBandLayoutDef.ShippedFor(ConsoleRigKind.Novi)).Count,
                "no console, no band, whatever is named");
        }
    }
}
