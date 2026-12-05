using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The baked art of two Nine Mile Creek key scenes, the gas station and the weather face, read from the committed
    /// files: every sheet is the size its contract says, every frame sits inside its sheet with its pivot inside its
    /// cell, every frame has ink with a hard edge, no silhouette pixel is the retired outline colour, every piece has
    /// its gameplay sidecar, and the ids are the ones the key scene records carry.
    /// File reads and PNG decoding only: no rig host, no scene.
    /// </summary>
    public class NmcFuelStopAndWeatherFaceArtTests
    {
        const string FuelStopSheets = "Assets/_Project/Art/Sprites/NineMileCreek/FuelStop";
        const string FuelStopContract = FuelStopSheets + "/fuelStop.contract.json";
        const string FuelStopSidecars = "docs/art/rigs/fuel-stop/gameplay/";
        const string FuelStopRig = "docs/art/rigs/fuel-stop/fuelStopRig.js";
        const string FuelStopRecord = "Assets/_Project/Data/KeyScenes/KeyScene_nmc_fuel_stop.asset";
        const string WeatherFaceSheets = "Assets/_Project/Art/Sprites/NineMileCreek/WeatherFace";
        const string WeatherFaceContract = WeatherFaceSheets + "/nmcWeatherFace.contract.json";
        const string WeatherFaceToday = WeatherFaceSheets + "/nmcWeatherFace.today.json";
        const string WeatherFaceSidecars = "docs/art/rigs/nmc-weather-face/gameplay/";
        const string WeatherFaceRecord = "Assets/_Project/Data/KeyScenes/KeyScene_nmc_weather_face.asset";
        const string LfsPointerHead = "version https://git-lfs";
        const int Facings = 8, ImportSizeCap = 4096;

        /// <summary>The outline colour ADR 0031 retired; no silhouette edge may carry it.</summary>
        static readonly Color32 RetiredOutline = new Color32(0x1a, 0x1c, 0x22, 0xff);

        /// <summary>The weather face's set-piece rows: the record's row id and the kit kind drawn for it. Append-only.</summary>
        static readonly (string Id, string Key)[] WeatherFaceRows =
        {
            ("structure.nmc_gully_steps", "gullySteps"), ("prop.nmc_cove_rail", "guardRail"),
            ("prop.nmc_gully_sign", "signBoard"), ("prop.nmc_gully_lifering", "lifeRingPost"),
            ("prop.nmc_bluff_bench", "bench"),
        };

        /// <summary>The fuel stop kinds whose lettering or boards the look pass redrew.</summary>
        static readonly string[] RedrawnFuelStopKinds = { "store", "pylon", "truck", "iceBox" };

        static object Json(string path) => DeckSidecarJson.Parse(File.ReadAllText(path));
        static string Str(object owner, string key) => DeckSidecarJson.String(DeckSidecarJson.Member(owner, key));
        static int Int(object owner, string key) => Convert.ToInt32(DeckSidecarJson.Member(owner, key));
        static List<object> Items(object owner, string key) => DeckSidecarJson.AsArray(DeckSidecarJson.Member(owner, key));

        static string Sha256Lf(string path)
        {
            byte[] raw = File.ReadAllBytes(path);
            var lf = new List<byte>(raw.Length);
            for (int i = 0; i < raw.Length; i++)
                if (!(raw[i] == (byte)'\r' && i + 1 < raw.Length && raw[i + 1] == (byte)'\n')) lf.Add(raw[i]);
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(lf.ToArray()).Select(b => b.ToString("x2")));
        }

        /// <summary>The sheet's pixels, top row first. A checkout without the LFS objects cannot be judged.</summary>
        static Color32[] Pixels(string path, int width, int height)
        {
            byte[] bytes = File.ReadAllBytes(path);
            string head = System.Text.Encoding.ASCII.GetString(bytes, 0, Math.Min(bytes.Length, LfsPointerHead.Length));
            if (head == LfsPointerHead) Assert.Ignore(path + " is an LFS pointer in this checkout.");
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(texture.LoadImage(bytes), Is.True, path + " does not decode");
                Assert.That(texture.width, Is.EqualTo(width), path + " width");
                Assert.That(texture.height, Is.EqualTo(height), path + " height");
                Color32[] bottomUp = texture.GetPixels32();
                var topDown = new Color32[bottomUp.Length];
                for (int y = 0; y < height; y++)
                    Array.Copy(bottomUp, (height - 1 - y) * width, topDown, y * width, width);
                return topDown;
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        /// <summary>Checks one contract's sheets against the look rules and returns the pieces as (key, id).</summary>
        static List<(string Key, string Id)> CheckSheets(string folder, string contractPath)
        {
            object contract = Json(contractPath);
            Assert.That(Int(contract, "facings"), Is.EqualTo(Facings), contractPath);
            var pieces = new List<(string, string)>();
            foreach (object piece in Items(contract, "pieces"))
            {
                string key = Str(piece, "key"), where = contractPath + " " + key;
                int cellW = Int(piece, "cellW"), cellH = Int(piece, "cellH"), cols = Int(piece, "cols"), rows = Int(piece, "rows");
                int sheetW = Int(piece, "sheetW"), sheetH = Int(piece, "sheetH");
                Assert.That(sheetW, Is.EqualTo(cols * cellW), where + " sheet width");
                Assert.That(sheetH, Is.EqualTo(rows * cellH), where + " sheet height");
                Assert.That(sheetW, Is.LessThanOrEqualTo(ImportSizeCap), where);
                Assert.That(sheetH, Is.LessThanOrEqualTo(ImportSizeCap), where);
                Color32[] px = Pixels(folder + "/" + Str(piece, "sheet") + ".png", sheetW, sheetH);
                var frames = Items(piece, "frames");
                Assert.That(frames, Has.Count.EqualTo(Facings), where + " frames");
                foreach (object frame in frames)
                {
                    int cell = Int(frame, "cell"), x0 = cell % cols * cellW, y0 = cell / cols * cellH;
                    Assert.That(cell, Is.InRange(0, cols * rows - 1), where + " cell index");
                    Assert.That(x0 + cellW, Is.LessThanOrEqualTo(sheetW), where + " cell inside the sheet");
                    Assert.That(y0 + cellH, Is.LessThanOrEqualTo(sheetH), where + " cell inside the sheet");
                    Assert.That(Int(frame, "pivotX"), Is.InRange(0, cellW - 1), where + " pivot inside its cell");
                    Assert.That(Int(frame, "pivotY"), Is.InRange(0, cellH - 1), where + " pivot inside its cell");
                    int ink = 0;
                    for (int y = 0; y < cellH; y++)
                        for (int x = 0; x < cellW; x++)
                        {
                            Color32 c = px[(y0 + y) * sheetW + x0 + x];
                            if (c.a == 0) continue;
                            Assert.That(c.a, Is.EqualTo(255), $"{where} cell {cell}: a soft-edged pixel at {x},{y}");
                            ink++;
                            bool edge = x == 0 || y == 0 || x == cellW - 1 || y == cellH - 1 ||
                                        px[(y0 + y) * sheetW + x0 + x - 1].a == 0 || px[(y0 + y) * sheetW + x0 + x + 1].a == 0 ||
                                        px[(y0 + y - 1) * sheetW + x0 + x].a == 0 || px[(y0 + y + 1) * sheetW + x0 + x].a == 0;
                            if (edge && c.r == RetiredOutline.r && c.g == RetiredOutline.g && c.b == RetiredOutline.b)
                                Assert.Fail($"{where} cell {cell}: the retired outline colour on the silhouette at {x},{y}");
                        }
                    Assert.That(ink, Is.EqualTo(Int(frame, "opaque")), where + " cell " + cell + " ink count");
                    Assert.That(ink, Is.GreaterThan(0), where + " cell " + cell + " is empty");
                }
                pieces.Add((key, Str(piece, "id")));
            }
            return pieces;
        }

        [Test]
        public void TheFuelStopsSheets_HoldEveryFrameInsideItsSheet_HardEdged_WithNoOutline()
        {
            var pieces = CheckSheets(FuelStopSheets, FuelStopContract);
            Assert.That(pieces, Is.EqualTo(FuelStopKit.Pieces.Select(p => (p.Key, p.Value)).ToList()),
                "the fuel stop's kinds and their ids, in the kit's order");
        }

        [Test]
        public void EveryFuelStopKind_HasItsSidecar_DerivedFromTheRigAsItStands()
        {
            string rig = Sha256Lf(FuelStopRig);
            foreach (var piece in FuelStopKit.Pieces)
            {
                string path = FuelStopSidecars + piece.Key + ".gameplay.json";
                Assert.That(File.Exists(path), Is.True, path + " is missing");
                object sidecar = Json(path);
                Assert.That(Str(sidecar, "derivedFromRigSha256"), Is.EqualTo(rig), path + " was written from another rig");
                Assert.That(Str(DeckSidecarJson.Member(sidecar, "gameplay"), "id"), Is.EqualTo(piece.Value), path);
            }
            foreach (string kind in RedrawnFuelStopKinds)
                Assert.That(FuelStopKit.Pieces.Any(p => p.Key == kind), Is.True, kind + " is no longer a fuel stop kind");
        }

        [Test]
        public void TheStoresSign_CarriesItsGooseneckLamps_TheRuledName_AndNoPrice()
        {
            string rig = File.ReadAllText(FuelStopRig);
            Assert.That(rig, Does.Contain("const GOOSE = { at: ["), "the store sign's gooseneck lamps");
            Assert.That(rig, Does.Contain("tag: 'show.lamp'"), "the lamps are drawn on the store's show face");
            Assert.That(rig, Does.Contain("const NAME = 'CREEK SERVICE';"), "the station's ruled name");
            Assert.That(rig, Does.Contain("const BRAND = { store: NAME, canopy: NAME, pylon: NAME,"), "the name is on the three name boards");
            Assert.That(File.ReadAllText(FuelStopRecord), Does.Contain("Id: station.nmc_store"));
            Assert.That(rig, Does.Contain("const LETTER = 1;"), "sign letters are one art pixel per font pixel");
            Assert.That(rig, Does.Not.Contain("['REG', PRICE.reg]"), "the price board is blank");
            object store = Json(FuelStopSidecars + "store.gameplay.json"), pylon = Json(FuelStopSidecars + "pylon.gameplay.json");
            Assert.That(Items(store, "lamps"), Has.Count.GreaterThanOrEqualTo(4), "the store's sidecar records its sign lamps");
            Assert.That(Items(store, "blankBoards"), Is.Empty, "the store's name board is no longer blank");
            Assert.That(Items(pylon, "blankBoards").Select(b => Str(b, "id")),
                Is.EquivalentTo(new[] { "pylon.price" }), "the pylon's price board stays blank, its corners recorded");
        }

        [Test]
        public void TheWeatherFacesSheets_HoldEveryFrameInsideItsSheet_HardEdged_WithNoOutline()
        {
            var pieces = CheckSheets(WeatherFaceSheets, WeatherFaceContract);
            Assert.That(pieces, Is.EqualTo(WeatherFaceRows.Select(r => (r.Key, r.Id)).ToList()),
                "one sheet per set-piece row of the weather face, on the row's own id");
        }

        [Test]
        public void EveryWeatherFaceRow_IsInTheRecord_WithItsSidecar_AndItsFacingOnTheSheet()
        {
            string record = File.ReadAllText(WeatherFaceRecord).Replace("\r\n", "\n");
            object today = Json(WeatherFaceToday), contract = Json(WeatherFaceContract);
            var todayPieces = Items(today, "pieces");
            var sheets = Items(contract, "pieces");
            Assert.That(todayPieces, Has.Count.EqualTo(WeatherFaceRows.Length));
            for (int i = 0; i < WeatherFaceRows.Length; i++)
            {
                var row = WeatherFaceRows[i];
                int at = record.IndexOf("\n  - Id: " + row.Id + "\n", StringComparison.Ordinal);
                Assert.That(at, Is.GreaterThanOrEqualTo(0), row.Id + " is not a row of the weather face record");
                int next = record.IndexOf("\n  - Id: ", at + 1, StringComparison.Ordinal);
                string block = next < 0 ? record.Substring(at) : record.Substring(at, next - at);
                Assert.That(block, Does.Contain("\n    Piece: " + row.Key + "\n"), row.Id + " asks for another kind");
                Assert.That(Str(todayPieces[i], "id"), Is.EqualTo(row.Id));
                Assert.That(Str(todayPieces[i], "key"), Is.EqualTo(row.Key));
                string sidecar = WeatherFaceSidecars + row.Id + ".gameplay.json";
                Assert.That(File.Exists(sidecar), Is.True, sidecar + " is missing");
                Assert.That(Str(Json(sidecar), "key"), Is.EqualTo(row.Key), sidecar);
                int dir = int.Parse(block.Substring(block.IndexOf("\n    Dir: ", StringComparison.Ordinal) + 10).Split('\n')[0].Trim());
                Assert.That(Items(sheets[i], "frames").Any(f => Int(f, "rigDir") == dir), Is.True,
                    row.Id + ": the row's facing is not on its sheet");
            }
            Assert.That(Str(contract, "todaySha256Lf"), Is.EqualTo(Sha256Lf(WeatherFaceToday)), "the contract was baked from another today file");
        }
    }
}
