using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>The wharf's and the landing's set-piece art, as baked: every frame inside its sheet, every sheet
    /// free of the old outline colours on its silhouette, every record still under its own id, and the fish
    /// market's name where a walker can read it. The pixels themselves are held to the kit by
    /// <see cref="NmcSetPiecesIntakeTests"/> (wharf) and by <c>checks/bake-sheets.cjs --check</c> (both).</summary>
    public class NmcWharfLandingArtTests
    {
        const string Kit = "docs/art/rigs/nmc-set-pieces-kit/";
        const string WharfSheets = "Assets/_Project/Art/Sprites/NineMileCreek/SetPieces";
        const string LandingSheets = "Assets/_Project/Art/Sprites/NineMileCreek/Landing";
        const string Defs = "Assets/_Project/Data/SetPieces";
        const int Facings = 8;

        // The outline colours the look retired (ADR 0031): the shared rasteriser's, and this kit's own.
        static readonly Color32[] OutlineColours = { new Color32(0x1a, 0x1c, 0x22, 255), new Color32(0x10, 0x1d, 0x21, 255) };

        static readonly (string Key, string Id)[] Wharf =
        {
            ("officeTrailer", "structure.nmc_wharf_office"), ("wharfCrane", "structure.nmc_wharf_crane"),
            ("harbourLight", "structure.nmc_harbour_light"), ("restaurant", "structure.nmc_restaurant"),
            ("fishMarket", "structure.nmc_fish_market"), ("landingPad", "prop.nmc_crane_pad"),
        };
        // The landing owns three kinds; the bench is the Falls' record and stays as that scene left it.
        static readonly (string Key, string Id)[] Landing =
        {
            ("crossingBoard", "structure.nmc_crossing_board"), ("barStake", "prop.nmc_bar_stake"),
            ("lifeRingPost", "prop.nmc_life_ring"),
        };
        const string SharedBench = "bench";

        static string Abs(string p) => Path.Combine(RigCatalog.RepoRoot, p);
        static SetPieceSheetSlicer.Contract Contract(string folder, string file) =>
            JsonUtility.FromJson<SetPieceSheetSlicer.Contract>(File.ReadAllText(Abs(folder + "/" + file)));
        static SetPieceSheetSlicer.Contract LandingContract() => Contract(LandingSheets, "nmcLanding.contract.json");
        static SetPieceSheetSlicer.Contract WharfContract() => Contract(WharfSheets, "nmcSetPieces.contract.json");

        static IEnumerable<(string Folder, SetPieceSheetSlicer.Piece Sheet)> AllSheets() =>
            WharfContract().pieces.Select(p => (WharfSheets, p)).Concat(LandingContract().pieces.Select(p => (LandingSheets, p)));

        static Color32[] Pixels(string path, out int width, out int height)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(tex.LoadImage(File.ReadAllBytes(Abs(path))), Is.True, path);
                width = tex.width;
                height = tex.height;
                return tex.GetPixels32();
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        [Test]
        public void TheLandingBakesItsFourPiecesUnderTheirOwnIds()
        {
            var contract = LandingContract();
            Assert.That(contract.pieces.Select(p => p.key),
                Is.EqualTo(Landing.Select(p => p.Key).Concat(new[] { SharedBench })));
            Assert.That(contract.pieces.Select(p => p.id),
                Is.EqualTo(Landing.Select(p => p.Id).Concat(new[] { "prop.nmc_bench" })));
            Assert.That(contract.outline, Is.False);
            Assert.That(contract.facings, Is.EqualTo(Facings));
            foreach (var sheet in contract.pieces)
            {
                Assert.That(sheet.sheet, Is.EqualTo("SetPiece_nmc_" + sheet.key));
                Assert.That(sheet.cells, Is.EqualTo(Facings), sheet.key);
                Assert.That(File.Exists(Abs(Kit + "gameplay/" + sheet.key + ".gameplay.json")), Is.True, sheet.key + " has no sidecar");
            }
        }

        [Test]
        public void EveryFrameAndEverySlicedSpriteLiesInsideItsSheet()
        {
            foreach (var (folder, sheet) in AllSheets())
            {
                string path = folder + "/" + sheet.sheet + ".png";
                Pixels(path, out int width, out int height);
                Assert.That((width, height), Is.EqualTo((sheet.sheetW, sheet.sheetH)), path);
                Assert.That((sheet.cols * sheet.cellW, sheet.rows * sheet.cellH), Is.EqualTo((width, height)), path);
                Assert.That(sheet.frames.Count, Is.EqualTo(sheet.cells), path);
                foreach (var frame in sheet.frames)
                {
                    Assert.That(frame.pivotX, Is.InRange(0, sheet.cellW - 1), $"{sheet.key} cell {frame.cell} pivot x");
                    Assert.That(frame.pivotY, Is.InRange(0, sheet.cellH - 1), $"{sheet.key} cell {frame.cell} pivot y");
                    Assert.That(frame.opaque, Is.GreaterThan(0), $"{sheet.key} cell {frame.cell} draws nothing");
                }

                var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                Assert.That(sprites.Length, Is.EqualTo(sheet.cells), path + " is not sliced to its cells");
                foreach (var sprite in sprites)
                {
                    Rect r = sprite.rect;
                    Assert.That(r.xMin >= 0 && r.yMin >= 0 && r.xMax <= width && r.yMax <= height, Is.True, sprite.name);
                    Assert.That(((int)r.width, (int)r.height), Is.EqualTo((sheet.cellW, sheet.cellH)), sprite.name);
                }
            }
        }

        [Test]
        public void NoSheetCarriesAnOutlineColourOnItsSilhouette()
        {
            foreach (var (folder, sheet) in AllSheets())
            {
                string path = folder + "/" + sheet.sheet + ".png";
                var px = Pixels(path, out int w, out int h);
                int found = 0;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = px[y * w + x];
                        if (c.a == 0) continue;
                        bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1 ||
                                    px[y * w + x - 1].a == 0 || px[y * w + x + 1].a == 0 ||
                                    px[(y - 1) * w + x].a == 0 || px[(y + 1) * w + x].a == 0;
                        if (!edge) continue;
                        foreach (Color32 k in OutlineColours)
                            if (c.r == k.r && c.g == k.g && c.b == k.b) found++;
                    }
                Assert.That(found, Is.Zero, path + ": outline-coloured pixels on the silhouette edge");
            }
        }

        [Test]
        public void TheLandingsRecordsHoldEightFramesAndTheirWholeSidecar()
        {
            var contract = LandingContract();
            foreach (var pin in Landing)
            {
                string path = Defs + "/SetPiece_nmc_" + pin.Key + ".asset";
                var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(path);
                Assert.That(def, Is.Not.Null, path);
                Assert.That(def.Id, Is.EqualTo(pin.Id));
                Assert.That(def.RigKey, Is.EqualTo(pin.Key));
                Assert.That(def.SceneId, Is.EqualTo("keyscene.nmc_landing"));
                Assert.That(def.Frames.Length, Is.EqualTo(Facings), pin.Key);
                Assert.That(def.Frames.All(f => f.Sprite != null), Is.True, pin.Key + " has a frame with no sprite");

                var sheet = contract.pieces.Single(p => p.key == pin.Key);
                Assert.That((def.CellSize.x, def.CellSize.y), Is.EqualTo((sheet.cellW, sheet.cellH)), pin.Key);
                for (int i = 0; i < Facings; i++)
                {
                    var frame = sheet.frames[i];
                    Assert.That(def.Frames[i].Sprite.name, Is.EqualTo(sheet.sheet + "_" + i));
                    Assert.That(def.Frames[i].RigDir, Is.EqualTo(frame.rigDir), pin.Key + " frame " + i);
                    Assert.That((def.Frames[i].Pivot.x, def.Frames[i].Pivot.y), Is.EqualTo((frame.pivotX, frame.pivotY)), pin.Key + " frame " + i);
                    Assert.That((def.Frames[i].NativeSize.x, def.Frames[i].NativeSize.y), Is.EqualTo((frame.nativeW, frame.nativeH)), pin.Key + " frame " + i);
                }

                object sidecar = DeckSidecarJson.Parse(File.ReadAllText(Abs(Kit + "gameplay/" + pin.Key + ".gameplay.json")));
                Assert.That(DeckSidecarJson.Parse(def.GameplayJson), Is.EqualTo(sidecar), pin.Key + ": no sidecar field is dropped");
                Assert.That(DeckSidecarJson.String(DeckSidecarJson.Member(sidecar, "id")), Is.EqualTo(pin.Id));
            }
        }

        [Test]
        public void TheWharfsRecordsKeepTheirIdsAndFrames()
        {
            var contract = WharfContract();
            Assert.That(contract.pieces.Select(p => (p.key, p.id)), Is.EqualTo(Wharf.Select(p => (p.Key, p.Id))));
            foreach (var pin in Wharf)
            {
                var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(Defs + "/SetPiece_" + pin.Key + ".asset");
                Assert.That(def, Is.Not.Null, pin.Key);
                Assert.That(def.Id, Is.EqualTo(pin.Id));
                var sheet = contract.pieces.Single(p => p.key == pin.Key);
                for (int i = 0; i < Facings; i++)
                {
                    Assert.That(def.Frames[i].Sprite, Is.Not.Null, pin.Key + " frame " + i);
                    Assert.That((def.Frames[i].Pivot.x, def.Frames[i].Pivot.y),
                        Is.EqualTo((sheet.frames[i].pivotX, sheet.frames[i].pivotY)), pin.Key + " frame " + i);
                    Assert.That((def.Frames[i].NativeSize.x, def.Frames[i].NativeSize.y),
                        Is.EqualTo((sheet.frames[i].nativeW, sheet.frames[i].nativeH)), pin.Key + " frame " + i);
                }
            }
        }

        [Test]
        public void TheFishMarketsNameStandsOnTheEaveUnderItsLamps()
        {
            var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(Defs + "/SetPiece_fishMarket.asset");
            Assert.That(def, Is.Not.Null);
            var name = def.Words.Single(w => w.Id == "words.nmc_fish_market");
            Assert.That(name.Corners.Length, Is.EqualTo(4));
            // The front wall stands at y = 2.6 m and the eave overhangs it; a board on the wall was hidden under the roof.
            Assert.That(name.Corners.All(c => c.y > 2.9f), Is.True, "the name board is back under the eave");
            Assert.That(def.HasLight, Is.True);
            Assert.That(def.Light.Emitters, Does.Contain("lamp"));
            Assert.That(def.Light.Emitters, Does.Contain("win"));
            string rig = File.ReadAllText(Abs(Kit + "nmcSetPieces.js"));
            Assert.That(Regex.Matches(rig, @"'sign\.lens', \{ em: 'lamp' \}").Count, Is.EqualTo(2),
                "the office's and the market's signs each keep their pair of lit gooseneck lamps");
        }

        [Test]
        public void TheSharedBenchKeepsItsFramelessRecordUntilItsOwnSceneTakesTheSheet()
        {
            string text = File.ReadAllText(Abs(Defs + "/SetPiece_nmc_" + SharedBench + ".asset"));
            Assert.That(text, Does.Contain("  Id: prop.nmc_bench"));
            Assert.That(File.Exists(Abs(LandingSheets + "/SetPiece_nmc_" + SharedBench + ".png")), Is.True,
                "the bench's sheet is baked and waiting");
        }

        [Test]
        public void TheRestaurantsLitSignShipsAGlowSheetCutLikeItsDaySheet()
        {
            var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(Defs + "/SetPiece_restaurant.asset");
            Assert.That(def, Is.Not.Null);
            // The record names the sign, its glow sheet, the building's era and each lamp; nothing of it is painted light.
            // Contemporary, so its OPEN sign may be neon (the owner's ruling; LitSignEraRules keeps neon out of mid).
            Assert.That(def.GameplayJson, Does.Contain("\"era\":\"contemporary\""));
            Assert.That(def.GameplayJson, Does.Contain("\"id\":\"sign.nmc_restaurant_open\",\"glowSprite\":\"SetPiece_restaurant_glow\""));
            Assert.That(def.GameplayJson, Does.Contain("\"id\":\"lamp.restaurant_porch\""));
            Assert.That(def.GameplayJson, Does.Contain("\"id\":\"string.restaurant_deck_3\""));
            var day = AssetDatabase.LoadAllAssetsAtPath(WharfSheets + "/SetPiece_restaurant.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
            var glow = AssetDatabase.LoadAllAssetsAtPath(WharfSheets + "/SetPiece_restaurant_glow.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
            Assert.That(day.Length, Is.EqualTo(8));
            Assert.That(glow.Length, Is.EqualTo(day.Length));
            for (int i = 0; i < day.Length; i++)
            {
                Assert.That(glow[i].name, Is.EqualTo(day[i].name.Replace("SetPiece_restaurant_", "SetPiece_restaurant_glow_")));
                Assert.That(glow[i].rect, Is.EqualTo(day[i].rect), glow[i].name);
                Assert.That(glow[i].pivot, Is.EqualTo(day[i].pivot), glow[i].name);
            }
        }
    }
}
