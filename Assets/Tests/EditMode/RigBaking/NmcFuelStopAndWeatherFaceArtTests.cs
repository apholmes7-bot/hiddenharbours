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

        /// <summary>The lit signs of the fuel stop, by piece: each one bakes a glow sheet and is recorded in the piece's sidecar.</summary>
        static readonly (string Key, string[] Signs)[] LitSigns =
        {
            ("store", new[] { "store.open", "store.sign" }), ("canopy", new[] { "canopy.pumps", "canopy.fascia" }),
            ("truck", new[] { "truck.pumps", "truck.fascia" }), ("pylon", new[] { "pylon.name", "pylon.open" }),
            ("iceBox", new[] { "iceBox.ice" }),
        };
        static readonly string[] SignSchedules = { "night", "always", "openingHours" };
        static readonly string[] LampKinds = { "incandescent", "led", "fluorescent", "sodium" };

        static Color32 Hex(string hex)
        {
            Assert.That(hex, Does.Match("^#[0-9a-f]{6}$"), "a colour is a lower-case hex triple");
            return new Color32(Convert.ToByte(hex.Substring(1, 2), 16), Convert.ToByte(hex.Substring(3, 2), 16),
                Convert.ToByte(hex.Substring(5, 2), 16), 0xff);
        }

        [Test]
        public void EveryLitSign_HasAGlowSheetOnItsDaySheetsCells_FlatInItsOwnColours_AndIsRecorded()
        {
            object contract = Json(FuelStopContract);
            foreach (object piece in Items(contract, "pieces"))
            {
                string key = Str(piece, "key");
                var signs = Items(Json(FuelStopSidecars + key + ".gameplay.json"), "litSigns");
                var glow = Items(piece, "glow");
                string[] expected = LitSigns.Where(l => l.Key == key).SelectMany(l => l.Signs).ToArray();
                Assert.That(signs.Select(q => Str(q, "id")), Is.EquivalentTo(expected), key + ": the lit signs its sidecar records");
                Assert.That(glow.Select(g => Str(g, "sign")), Is.EqualTo(signs.Select(q => Str(q, "id"))), key + ": one glow sheet per recorded sign");
                if (signs.Count == 0) continue;
                int width = Int(piece, "sheetW"), height = Int(piece, "sheetH");
                Color32[] day = Pixels(FuelStopSheets + "/" + Str(piece, "sheet") + ".png", width, height);
                for (int k = 0; k < signs.Count; k++)
                {
                    string sheet = Str(glow[k], "sheet");
                    Assert.That(Str(signs[k], "glowSprite"), Is.EqualTo(sheet), "the sidecar names the glow sheet");
                    Assert.That(sheet, Does.StartWith(Str(piece, "sheet") + "_glow_"), "a glow sheet is named for its day sheet");
                    Assert.That(File.Exists(FuelStopSheets + "/" + sheet + ".png.meta"), Is.True, sheet + " has its import settings");
                    Assert.That(SignSchedules, Does.Contain(Str(signs[k], "on")), sheet + ": when the sign burns");
                    object cast = DeckSidecarJson.Member(signs[k], "castLight");
                    Hex(Str(cast, "colour"));
                    Assert.That(Convert.ToDouble(DeckSidecarJson.Member(cast, "radiusMetres")), Is.GreaterThan(0), sheet + ": cast light radius");
                    Assert.That(Convert.ToDouble(DeckSidecarJson.Member(cast, "strength")), Is.InRange(0.01, 1.0), sheet + ": cast light strength");
                    var own = Items(signs[k], "colours").Select(c => Hex(DeckSidecarJson.String(c))).ToList();
                    Assert.That(own, Is.Not.Empty, sheet + ": the sign's own colours");
                    // same sheet, same cells: the glow lies only on the day picture, hard-edged, in the sign's own colours
                    Color32[] lit = Pixels(FuelStopSheets + "/" + sheet + ".png", width, height);
                    int count = 0;
                    for (int i = 0; i < lit.Length; i++)
                    {
                        if (lit[i].a == 0) continue;
                        count++;
                        if (lit[i].a != 0xff) Assert.Fail(sheet + ": a soft glow pixel (no halo, no falloff)");
                        if (day[i].a != 0xff) Assert.Fail(sheet + ": glow off the day picture");
                        if (!own.Any(c => c.r == lit[i].r && c.g == lit[i].g && c.b == lit[i].b))
                            Assert.Fail(sheet + ": a glow pixel that is not one of the sign's colours");
                    }
                    Assert.That(count, Is.EqualTo(Items(glow[k], "litPixels").Sum(n => Convert.ToInt32(n))), sheet + ": lit pixels");
                    Assert.That(count, Is.GreaterThan(0), sheet + " is empty");
                }
            }
        }

        [Test]
        public void EveryLamp_CarriesItsKindAndColour_TheCanopyLightsAreLed_AndLitSignLettersAreTube()
        {
            foreach (string file in Directory.GetFiles(FuelStopSidecars, "*.gameplay.json"))
            {
                Assert.That(Str(Json(file), "era"), Is.EqualTo("contemporary"), file + ": the station is contemporary, so its neon and LED stand");
                foreach (object lamp in Items(Json(file), "lamps"))
                {
                    Assert.That(LampKinds, Does.Contain(Str(lamp, "kind")), file + ": a lamp's kind");
                    Hex(Str(lamp, "colour"));
                }
            }
            var canopy = Items(Json(FuelStopSidecars + "canopy.gameplay.json"), "lamps");
            Assert.That(canopy, Is.Not.Empty, "the canopy's under-lights are recorded as lamps");
            Assert.That(canopy.Select(l => Str(l, "kind")).Distinct(), Is.EqualTo(new[] { "led" }), "the canopy's under-lights are LED");
            Assert.That(Items(Json(FuelStopSidecars + "lampPole.gameplay.json"), "lamps").Select(l => Str(l, "kind")),
                Is.EqualTo(new[] { "sodium" }), "the lot light is a sodium lamp");
            string rig = File.ReadAllText(FuelStopRig);
            Assert.That(rig, Does.Contain("const TUBE = { w: 9, h: 13, gap: 2 };"), "lit sign letters are tube, one pixel a stroke");
            Assert.That(rig, Does.Contain("tex: tubeTex(l2, 0, z2)"), "the goods line is lit tube");
            Assert.That(rig, Does.Contain("const GLOW_STEP = 3;"), "the glow picture is one flat step of the sign's own colour");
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
