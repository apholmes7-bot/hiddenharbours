using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App;
using HiddenHarbours.Fishing;
using HiddenHarbours.Tools.RigBaking;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The pot boats' deck crate: the sheet is its rig's, drawn in the hulls' three-quarter view, and every pot
    /// day that stows as crates draws it at her heading.</b>
    ///
    /// <para><c>deckCrateRig.js</c> draws the crate on the fleet turntable (lid and near side showing, eight facings,
    /// flat stepped tones, no outline) and the sheet is committed as <c>DeckCrate.png</c>. These hold the PNG to the
    /// rig byte for byte, the importer to the project's pixel lock and the rig's pivot, the colours to the rig's own
    /// ramps (no keyline, no in-between dither tones), and the pot days to the sheet.</para>
    /// </summary>
    public class DeckCrateArtTests
    {
        const string SheetPath = DeckCrateSheetBaker.SheetPath;
        /// <summary>The turntable's retired keyline colour (isoSolid.js paint(): <c>o.key || '#101a19'</c>).</summary>
        const string KeylineHex = "#101a19";

        static IRigScriptHost _host;

        [OneTimeSetUp]
        public void Boot()
        {
            _host = RigScriptHostFactory.Create();
            DeckCrateSheetBaker.Install(_host);
        }

        [OneTimeTearDown]
        public void Down()
        {
            _host?.Dispose();
            _host = null;
        }

        static Color32[] CommittedSheet(out int w, out int h)
        {
            byte[] png = File.ReadAllBytes(Path.Combine(RigCatalog.RepoRoot, SheetPath));
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            try
            {
                Assert.IsTrue(tex.LoadImage(png, false), "DeckCrate.png does not decode (an LFS pointer?)");
                w = tex.width; h = tex.height;
                return tex.GetPixels32();
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        static string ToHex(Color32 c) => $"#{c.r:x2}{c.g:x2}{c.b:x2}";

        [Test]
        public void TheCommittedSheetIsExactlyWhatTheRigRenders()
        {
            Color32[] rig = DeckCrateSheetBaker.RenderSheet(_host, out int rw, out int rh);
            Color32[] png = CommittedSheet(out int pw, out int ph);
            Assert.AreEqual(rw, pw, "sheet width");
            Assert.AreEqual(rh, ph, "sheet height");
            int bad = 0, first = -1;
            for (int i = 0; i < rig.Length; i++)
            {
                Color32 a = rig[i], b = png[i];
                if (a.a == 0 && b.a == 0) continue;
                if (a.r != b.r || a.g != b.g || a.b != b.b || a.a != b.a) { bad++; if (first < 0) first = i; }
            }
            Assert.AreEqual(0, bad,
                $"{bad} pixels differ between deckCrateRig.js and DeckCrate.png (first at x {first % rw}, y {first / rw}): " +
                "re-bake with Hidden Harbours/Art/Bake Deck Crate");
        }

        [Test]
        public void EveryFacingShowsTheCrateWithBinaryAlphaAndOnlyTheRigsOwnTones()
        {
            Color32[] png = CommittedSheet(out int w, out int h);
            int facings = DeckCrateSheetBaker.Facings(_host), cell = DeckCrateSheetBaker.CellWidth(_host);
            Assert.AreEqual(cell * facings, w);
            Assert.IsTrue(png.All(p => p.a == 0 || p.a == 255), "pixel art: every pixel is fully on or off");

            var ramps = new HashSet<string>();
            foreach (string k in _host.EvaluateString("Object.keys(DeckCrate.RAMPS).join(',')").Split(','))
                foreach (string hex in _host.EvaluateString($"DeckCrate.RAMPS.{k}.join(',')").Split(','))
                    ramps.Add(hex.ToLowerInvariant());
            var used = new HashSet<string>(png.Where(p => p.a != 0).Select(ToHex));
            CollectionAssert.IsEmpty(used.Where(u => !ramps.Contains(u)).ToArray(), "off-palette pixels in DeckCrate.png");
            CollectionAssert.DoesNotContain(used, KeylineHex, "no outline: the retired keyline colour is never drawn");

            for (int f = 0; f < facings; f++)
            {
                int ink = 0;
                for (int y = 0; y < h; y++)
                    for (int x = f * cell; x < (f + 1) * cell; x++)
                        if (png[y * w + x].a != 0) ink++;
                Assert.Greater(ink, 200, $"facing {f} is nearly empty");
            }
        }

        [Test]
        public void TheImporterCutsEightCellsAtTrueScaleWithTheRigsGroundPivot()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(SheetPath);
            Assert.IsNotNull(importer, SheetPath);
            Assert.AreEqual(FilterMode.Point, importer.filterMode, "point filter");
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, "no compression");
            Assert.IsFalse(importer.mipmapEnabled, "no mipmaps");

            int facings = DeckCrateSheetBaker.Facings(_host);
            int cellW = DeckCrateSheetBaker.CellWidth(_host), cellH = DeckCrateSheetBaker.CellHeight(_host);
            Vector2 pivot = DeckCrateSheetBaker.PivotFromTopLeft(_host);
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            Assert.AreEqual(facings, sprites.Length, "one sprite per facing");
            for (int f = 0; f < facings; f++)
            {
                Sprite s = sprites.FirstOrDefault(x => x.name == DeckCrateSheetBaker.SpriteName(f));
                Assert.IsNotNull(s, DeckCrateSheetBaker.SpriteName(f));
                Assert.AreEqual(32f, s.pixelsPerUnit, 0.01f, "PPU 32 = true scale");
                Assert.AreEqual(f * cellW, s.rect.x, 0.01f, $"facing {f} is cell {f}");
                Assert.AreEqual(cellW, s.rect.width, 0.01f);
                Assert.AreEqual(cellH, s.rect.height, 0.01f);
                Assert.AreEqual(pivot.x, s.pivot.x, 0.51f, $"facing {f}: pivot under the crate's centre");
                Assert.AreEqual(cellH - pivot.y, s.pivot.y, 0.51f, $"facing {f}: pivot on the ground row");
            }
        }

        [Test]
        public void EveryPotDayThatStowsAsCratesDrawsTheDeckCrate()
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            int facings = DeckCrateSheetBaker.Facings(_host);
            string[] guids = AssetDatabase.FindAssets("t:NpcPotDayDef");
            Assert.IsNotEmpty(guids, "no pot-day defs found");
            int crated = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(path);
                if (def == null || !def.StowAsCrates) continue;
                crated++;
                Assert.AreEqual(facings, def.DeckCrateFacings.Length, $"{path}: one deck crate per facing");
                for (int f = 0; f < facings; f++)
                {
                    Assert.IsNotNull(def.DeckCrateFacings[f], $"{path}: facing {f}");
                    Assert.AreEqual(DeckCrateSheetBaker.SpriteName(f), def.DeckCrateFacings[f].name, $"{path}: facing {f} in order");
                    Assert.IsTrue(sprites.Contains(def.DeckCrateFacings[f]), $"{path}: facing {f} is cut from {SheetPath}");
                }
                Assert.AreEqual(DeckCrateSheetBaker.SpriteName(0), def.LandingCrateSprite != null ? def.LandingCrateSprite.name : null,
                                $"{path}: the crate she carries ashore is the same crate");
            }
            Assert.Greater(crated, 0, "no pot day stows its catch as crates");
        }

        [Test]
        public void TheCrateOnDeckTurnsWithHerDrawnHeading()
        {
            var def = ScriptableObject.CreateInstance<NpcPotDayDef>();
            try
            {
                var cells = new Sprite[8];
                var tex = new Texture2D(8, 1);
                for (int i = 0; i < cells.Length; i++)
                    cells[i] = Sprite.Create(tex, new Rect(i, 0, 1, 1), Vector2.zero, 32f);
                def.DeckCrateFacings = cells;
                Assert.AreSame(cells[0], NpcPotDeck.CrateFacing(def, 0f), "bow north");
                Assert.AreSame(cells[0], NpcPotDeck.CrateFacing(def, 350f), "nearest facing");
                Assert.AreSame(cells[1], NpcPotDeck.CrateFacing(def, 45f));
                Assert.AreSame(cells[2], NpcPotDeck.CrateFacing(def, 92f), "bow east");
                Assert.AreSame(cells[4], NpcPotDeck.CrateFacing(def, 180f), "bow south");
                Assert.AreSame(cells[6], NpcPotDeck.CrateFacing(def, -90f), "bow west, either way round");

                var landing = cells[3];
                def.DeckCrateFacings = new Sprite[0];
                def.LandingCrateSprite = landing;
                Assert.AreSame(landing, NpcPotDeck.CrateFacing(def, 123f), "no deck sheet: the landing crate at every heading");
                foreach (Sprite s in cells) UnityEngine.Object.DestroyImmediate(s);
                UnityEngine.Object.DestroyImmediate(tex);
            }
            finally { UnityEngine.Object.DestroyImmediate(def); }
        }
    }
}
