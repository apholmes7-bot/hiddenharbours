using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.UI;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The imported helm-instrument art, as data.</b> Every sheet under
    /// <c>Art/UI/Helm/Instruments</c> keeps the import lock and the band's Read/Write; every piece Def
    /// carries its art record's id and a frame table its sheets hold exactly; the shipped band layouts
    /// name the art each piece draws from (white card on the open skiffs, black in the wheelhouses), at
    /// the art's own widths; and the band draws that art on every console rig.
    /// </summary>
    public class HelmPieceArtImportTests
    {
        private const string ArtFolder = "Assets/_Project/Art/UI/Helm/Instruments";
        private const string PieceFolder = "Assets/_Project/Data/Boats/HelmPieces";
        private const string RecordFolder = "docs/art/helm-instruments/pieces";

        private static readonly ConsoleRigKind[] Rigs =
        {
            ConsoleRigKind.Console, ConsoleRigKind.Sport, ConsoleRigKind.Novi, ConsoleRigKind.Cape,
        };

        private static List<HelmPieceDef> Pieces()
        {
            var list = new List<HelmPieceDef>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(HelmPieceDef), new[] { PieceFolder }))
                list.Add(AssetDatabase.LoadAssetAtPath<HelmPieceDef>(AssetDatabase.GUIDToAssetPath(guid)));
            return list;
        }

        // The two tiller cards (their own cell sizes, drawn beside the band, not in it).
        private static readonly string[] Cards = { "helm_piece.dory_tiller", "helm_piece.punt_tiller" };

        // What only the tiller card draws, straight from the sheets.
        private static readonly HashSet<string> CardArt = new HashSet<string> { "DoryTiller", "PuntTiller", "PortableTank" };

        // The end cap and the paper chart are a housing only: a body and an overlay, nothing that moves.
        private static readonly HashSet<string> PartlessPieces = new HashSet<string> { "helm_piece.cap", "helm_piece.paper_chart" };

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        // ---- the sheets -------------------------------------------------------------------------------

        [Test]
        public void EveryInstrumentSheet_KeepsTheImportLock_AndOnlyTheStripsAreReadable()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder });
            Assert.AreEqual(134, guids.Length, "the sheets of all thirty pieces of the art set");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.IsNotNull(imp, path);
                Assert.AreEqual(TextureImporterType.Sprite, imp.textureType, path + ": Sprite (2D and UI)");
                Assert.AreEqual(32f, imp.spritePixelsPerUnit, path + ": PPU 32");
                Assert.AreEqual(FilterMode.Point, imp.filterMode, path + ": point filter");
                Assert.AreEqual(TextureImporterCompression.Uncompressed, imp.textureCompression, path + ": no compression");
                Assert.IsFalse(imp.mipmapEnabled, path + ": no mip maps");
                Assert.AreEqual(TextureImporterNPOTScale.None, imp.npotScale, path + ": never resampled");
                Assert.AreEqual(TextureWrapMode.Clamp, imp.wrapMode, path + ": clamp");
                Assert.AreEqual(!CardArt.Contains(Path.GetFileName(Path.GetDirectoryName(path))), imp.isReadable,
                    path + ": Read/Write where the strip copies its cells, off for the tiller card's own (it is held twice)");
                foreach (string platform in new[] { "Standalone", "iPhone", "Android" })
                {
                    TextureImporterPlatformSettings ps = imp.GetPlatformTextureSettings(platform);
                    if (ps.overridden)
                        Assert.AreEqual(TextureImporterCompression.Uncompressed, ps.textureCompression, $"{path}: {platform}");
                }
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.IsNotNull(tex, path);
                Assert.LessOrEqual(Mathf.Max(tex.width, tex.height), imp.maxTextureSize, path + ": never shrunk");
            }
        }

        // ---- the pieces -------------------------------------------------------------------------------

        [Test]
        public void EveryPiece_CarriesItsArtRecordsId_AndAFrameTableItsSheetsHoldExactly()
        {
            List<HelmPieceDef> pieces = Pieces();
            Assert.AreEqual(30, pieces.Count, "one Def per art record: the thirty pieces of the art set");
            var ids = new HashSet<string>();
            foreach (HelmPieceDef def in pieces)
            {
                Assert.IsTrue(ContentIdentityPolicy.IsWellFormed(def.Id), def.Id + ": a well-formed id");
                Assert.IsTrue(def.Id.StartsWith("helm_piece.", System.StringComparison.Ordinal), def.Id + ": its prefix");
                Assert.IsTrue(ids.Add(def.Id), def.Id + ": unique");
                string record = Path.Combine(ProjectRoot, RecordFolder, def.Id.Substring("helm_piece.".Length) + ".json");
                Assert.IsTrue(File.Exists(record), def.Id + ": its art record");
                StringAssert.Contains("\"id\": \"" + def.Id + "\"", File.ReadAllText(record), def.Id + ": the record's own id");

                // The tillers are cards of their own size; every other piece is a band piece, 144 tall.
                bool card = def.Size.y != HelmBandGeometry.H;
                if (card) CollectionAssert.Contains(Cards, def.Id, def.Id + ": only the tiller cards are not 144 tall");
                foreach (Texture2D sheet in new[] { def.Body, def.Overlay })
                {
                    Assert.IsNotNull(sheet, def.Id + ": body and overlay");
                    Assert.AreEqual(def.Size.x * HelmPieceDef.StateCells, sheet.width, $"{def.Id}/{sheet.name}: a cell per state");
                    Assert.AreEqual(def.Size.y, sheet.height, $"{def.Id}/{sheet.name}");
                }
                if (!PartlessPieces.Contains(def.Id)) Assert.IsNotEmpty(def.Parts, def.Id + ": a moving part");
                foreach (HelmPiecePart p in def.Parts)
                {
                    string at = $"{def.Id}/{p.Name}";
                    Assert.IsNotNull(p.Sheet, at);
                    Assert.AreEqual(p.SheetSizeNeeded.x, p.Sheet.width, at + ": the sheet is the frame table wide");
                    Assert.AreEqual(p.SheetSizeNeeded.y, p.Sheet.height, at + ": …and tall");
                    Assert.LessOrEqual(p.Frames, p.Columns * p.LinesPerState, at + ": every frame has a cell");
                    Assert.Greater(p.Frames, p.Columns * (p.LinesPerState - 1), at + ": no empty line");
                    bool stamped = p.AtEach != null && p.AtEach.Length > 0;
                    if (stamped) Assert.AreEqual(p.Frames, p.AtEach.Length, at + ": a place for every stamp");
                    for (int f = 0; f < p.Frames; f++)
                    {
                        Vector2Int o = p.AtFor(f);
                        // A scrolling strip (the sounder's echoes) is wider than the piece: the copy clips it to the screen.
                        bool strip = p.Cell.x > def.Size.x;
                        Assert.IsTrue(o.x >= 0 && o.y >= 0 && (strip || o.x + p.Cell.x <= def.Size.x), $"{at}: frame {f} across the piece");
                        // A stamp may ride below the band's edge (the wheel's king spoke past the hub): the copy clips it.
                        if (!stamped) Assert.LessOrEqual(o.y + p.Cell.y, def.Size.y, $"{at}: frame {f} inside the piece");
                    }
                    bool pivoted = p.PivotEach != null && p.PivotEach.Length > 0;
                    if (pivoted) Assert.AreEqual(p.Frames, p.PivotEach.Length, at + ": a pivot for every frame");
                }
                if (!card && def.Id != "helm_piece.portable_tank") Assert.IsTrue(HelmPieceBlit.TryPrepare(def, def.Size.x), def.Id + ": the band can draw it");
            }
        }

        [Test]
        public void TheArtsDrives_AreTheFrameCountsTheRecordsName()
        {
            var byId = new Dictionary<string, HelmPieceDef>();
            foreach (HelmPieceDef def in Pieces()) byId[def.Id] = def;
            HelmPieceDef wheel = byId["helm_piece.wheel"];
            Assert.AreEqual(24, wheel.Parts[wheel.PartIndex(HelmBandController.SpokesPart)].Frames, "spokes: 1.875 degrees over the 45 eight spokes repeat in");
            Assert.AreEqual(192, wheel.Parts[wheel.PartIndex(HelmBandController.KingPart)].Frames, "the king spoke: 1.875 degrees round the full turn");
            Assert.AreEqual(192, wheel.Parts[wheel.PartIndex(HelmBandController.KingPart)].AtEach.Length, "a place for every king stamp");
            foreach (string compass in new[] { "helm_piece.compass", "helm_piece.compass_white" })
                Assert.AreEqual(72, byId[compass].Parts[byId[compass].PartIndex(HelmBandController.CardPart)].Frames, compass + ": 5 degrees a frame");
            Assert.AreEqual(49, byId["helm_piece.tach"].Parts[0].Frames);
            Assert.AreEqual(25, byId["helm_piece.fuel"].Parts[byId["helm_piece.fuel"].PartIndex(HelmBandController.NeedlePart)].Frames);
            HelmPieceDef gear = byId["helm_piece.gear"];
            HelmPiecePart lit = gear.Parts[gear.PartIndex(HelmBandController.LitPart)];
            Assert.AreEqual(3, lit.Frames, "ahead, neutral, astern");
            CollectionAssert.AreEqual(new[] { 31, 62, 93 }, System.Array.ConvertAll(lit.AtEach, v => v.y), "the lamps' rows");
            Assert.AreEqual(HelmBandGeometry.GearW, gear.Size.x, "the drive piece's gear column");
        }

        // ---- the layouts ------------------------------------------------------------------------------

        private static HelmPieceDef ArtOf(HelmBandLayoutDef def, HelmBandPieceKind kind, out int width)
        {
            foreach (HelmBandSlot[] side in new[] { def.LeftOfWheel, def.RightOfWheel })
                foreach (HelmBandSlot s in side)
                    if (s.Kind == kind) { width = s.Width; return s.Art; }
            width = 0;
            return null;
        }

        [Test]
        public void TheShippedLayouts_NameTheArtEachPieceDrawsFrom_AtTheArtsWidth()
        {
            foreach (ConsoleRigKind rig in Rigs)
            {
                HelmBandLayoutDef def = HelmBandLayoutDef.ShippedFor(rig);
                Assert.IsNotNull(def, rig.ToString());
                bool wheelhouse = HelmDashGeometry.IsPilothouse(rig);
                string Id(HelmBandPieceKind k, out int w) { HelmPieceDef a = ArtOf(def, k, out w); return a != null ? a.Id : null; }

                Assert.AreEqual("helm_piece.tach", Id(HelmBandPieceKind.Tach, out int tw), rig + ": the tach");
                Assert.AreEqual("helm_piece.fuel", Id(HelmBandPieceKind.Fuel, out int fw), rig + ": the fuel gauge");
                Assert.AreEqual(wheelhouse ? "helm_piece.compass" : "helm_piece.compass_white", Id(HelmBandPieceKind.Compass, out int cw),
                    rig + ": the black card in a wheelhouse, the white card on an open boat");
                Assert.AreEqual("helm_piece.gear", Id(HelmBandPieceKind.Drive, out int dw), rig + ": the gear lamps");
                Assert.IsNotNull(def.WheelArt, rig + ": the wheel");
                Assert.AreEqual("helm_piece.wheel", def.WheelArt.Id);

                Assert.AreEqual(ArtOf(def, HelmBandPieceKind.Tach, out _).Size.x, tw, rig + ": the tach's slot is its art's width");
                Assert.AreEqual(ArtOf(def, HelmBandPieceKind.Fuel, out _).Size.x, fw, rig + ": the fuel's");
                Assert.AreEqual(ArtOf(def, HelmBandPieceKind.Compass, out _).Size.x, cw, rig + ": the compass's");
                Assert.AreEqual(HelmBandGeometry.DriveW, dw, rig + ": the drive keeps the lever window and the gear column");
                Assert.AreEqual(HelmBandGeometry.WheelW, def.WheelArt.Size.x, rig + ": the wheel");

                Assert.AreEqual("helm_piece.cap", Id(HelmBandPieceKind.Cap, out int capW), rig + ": the end caps");
                foreach (HelmBandSlot[] side in new[] { def.LeftOfWheel, def.RightOfWheel })
                    foreach (HelmBandSlot s in side)
                        if (s.Kind == HelmBandPieceKind.Cap) Assert.IsNotNull(s.Art, rig + ": both end caps draw the art");
                Assert.AreEqual(HelmBandGeometry.CapW, capW, rig + ": the cap's slot is its art's width");
                Assert.AreEqual("helm_piece.switches", Id(HelmBandPieceKind.Switches, out int sw), rig + ": the switch bank");
                Assert.AreEqual(ArtOf(def, HelmBandPieceKind.Switches, out _).Size.x, sw, rig + ": the switches' slot is its art's width");
                Assert.AreEqual(8, def.SwitchBank.Length, rig + ": a name for each of the bank's eight sockets");
                Assert.AreEqual(HelmBandController.AnchorSwitch, def.SwitchBank[0], rig + ": the live anchor rocker in the first socket");

                // Still rig-drawn until their hosts land (listed in the hand-back).
                Assert.IsNull(ArtOf(def, HelmBandPieceKind.SounderPlate, out _), rig + ": the sounder's screen waits for its host");
                Assert.IsNull(ArtOf(def, HelmBandPieceKind.RadarPlate, out _), rig + ": the radar's screen waits for its host");
                Assert.IsNull(ArtOf(def, HelmBandPieceKind.GpsPlate, out _), rig + ": the plotter's screen waits for its host");
            }
        }

        [Test]
        public void TheBand_DrawsTheNamedArt_OnEveryConsoleRig()
        {
            foreach (ConsoleRigKind rig in Rigs)
            {
                var ctl = new HelmBandController();
                try
                {
                    ctl.Layout(rig, 1920, 1080);
                    int named = 0;
                    for (int i = 0; i < ctl.PieceCount; i++)
                    {
                        if (ctl.Piece(i).Art == null) { Assert.IsFalse(ctl.ArtShown(i), $"{rig}, piece {i}: no art named"); continue; }
                        named++;
                        Assert.IsTrue(ctl.ArtShown(i), $"{rig}, piece {i} ({ctl.Piece(i).Kind}): draws its art");
                    }
                    Assert.AreEqual(8, named, rig + ": both caps, the switches, the tach, the wheel, the compass, the fuel gauge and the gear column");
                }
                finally
                {
                    ctl.ReleaseTextures();
                }
            }
        }
    }
}
