using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The painted title page without a canvas: the data that says which hour it shows and how it moves,
    /// the pictures it asks for, and where everything stands at each window size.
    /// </summary>
    public class TitlePageTests
    {
        private const string Art = "Assets/_Project/Art/UI/Resources/Title";
        private const string Kit = "docs/art/rigs/ui/menu-kit-1";
        private const string NoGame = ShellStrings.NoGameYet;

        private static readonly Vector2Int[] Windows =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440),
            new Vector2Int(3440, 1440), new Vector2Int(844, 390), new Vector2Int(1024, 768),
            new Vector2Int(1366, 768), new Vector2Int(1600, 900), new Vector2Int(1920, 1200), new Vector2Int(3840, 2160), new Vector2Int(640, 360),
        };

        private static TitlePictureDef Shipped()
        {
            var def = TitlePictureDef.Load();
            Assert.IsNotNull(def, "the shipped title picture loads by its runtime key");
            return def;
        }

        // ---- the hour's data ------------------------------------------------------------------------

        [Test]
        public void TheShippedPicture_IsDawn_AndIsSound()
        {
            TitlePictureDef def = Shipped();
            Assert.IsNull(def.ValidationError(), def.ValidationError());
            Assert.AreEqual("Dawn", def.Hour);
            CollectionAssert.AreEqual(new[] { "sea", "far", "point", "near" }, def.Layers.Select(l => l.Name).ToArray(),
                "back to front");
            Assert.Greater(def.DriftPixelsPerSecond, 0f, "the picture moves");
        }

        [Test]
        public void OnlyTheHourShown_IsInTheGame()
        {
            string[] hours = AssetDatabase.GetSubFolders(Art).Select(Path.GetFileName).Where(f => f != "Paper").ToArray();
            CollectionAssert.AreEqual(new[] { Shipped().Hour }, hours, "a second hour is 14.6 MiB nobody sees");
        }

        [Test]
        public void EveryLayer_IsOneSize_WithTheSpareEdgeItSlidesIn()
        {
            TitlePictureDef def = Shipped();
            for (int i = 0; i < def.Layers.Length; i++)
            {
                var sprite = Resources.Load<Sprite>(def.LayerKey(i));
                Assert.IsNotNull(sprite, def.LayerKey(i));
                Assert.AreEqual(new Vector2(1296f, 736f), sprite.rect.size, def.LayerKey(i));
            }
        }

        [Test]
        public void EveryPicture_KeepsTheImportSettingsOfTheKit()
        {
            JToken parts = JObject.Parse(File.ReadAllText(Kit + "/parts/parts.json"))["parts"];
            string[] paths = AssetDatabase.FindAssets("t:Texture2D", new[] { Art }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.AreEqual(17, paths.Length);
            foreach (string path in paths)
            {
                var import = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterType.Sprite, import.textureType, path);
                Assert.AreEqual(32f, import.spritePixelsPerUnit, path);
                Assert.AreEqual(FilterMode.Point, import.filterMode, path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, import.textureCompression, path);
                Assert.IsFalse(import.mipmapEnabled, path);
                Assert.IsFalse(import.isReadable, path + ": a readable picture is held twice");
                var settings = new TextureImporterSettings();
                import.ReadTextureSettings(settings);
                Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, path);

                float border = (float?)parts[Path.GetFileNameWithoutExtension(path)]?["border"] ?? 0f;
                Assert.AreEqual(Vector4.one * border, import.spriteBorder, path);
            }
        }

        // ---- the drift ------------------------------------------------------------------------------------

        [Test]
        public void TheDrift_ReachesItsFullSlideAndNoFurther_AndNeverSkipsAPixel()
        {
            TitlePictureDef def = Shipped();
            float swing = def.SwingSeconds();
            Assert.Greater(swing, 20f, "slow");
            foreach (TitlePictureDef.Layer layer in def.Layers)
            {
                int least = 0, most = 0, last = 0;
                for (float s = 0f; s <= swing; s += 1f / 60f)
                {
                    int at = TitlePictureDef.SlideAt(layer.SlidePixels, swing, s);
                    Assert.LessOrEqual(Mathf.Abs(at - last), 1, layer.Name + " steps one picture pixel at a time");
                    last = at; least = Mathf.Min(least, at); most = Mathf.Max(most, at);
                }
                int far = Mathf.Abs(layer.SlidePixels);
                Assert.AreEqual(-far, least, layer.Name);
                Assert.AreEqual(far, most, layer.Name);
                Assert.LessOrEqual(far, 8, layer.Name);
            }
        }

        [Test]
        public void ADriftOfNothing_StandsStill()
        {
            var def = ScriptableObject.CreateInstance<TitlePictureDef>();
            try
            {
                def.Layers = new[] { new TitlePictureDef.Layer { Name = "near", SlidePixels = 8 } };
                def.DriftPixelsPerSecond = 0f;
                Assert.AreEqual(0f, def.SwingSeconds());
                for (float s = 0f; s < 60f; s += 0.5f)
                    Assert.AreEqual(0, TitlePictureDef.SlideAt(8, def.SwingSeconds(), s));
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void ALayerThatWouldUncoverItsEdge_IsRefused()
        {
            TitlePictureDef def = Object.Instantiate(Shipped());
            try
            {
                def.Layers = def.Layers.ToArray();
                def.Layers[3].SlidePixels = def.SpareEdge + 1;
                StringAssert.Contains("near", def.ValidationError());
            }
            finally { Object.DestroyImmediate(def); }
        }

        // ---- the page -----------------------------------------------------------------------------------------

        [TestCase(1280, 720, 3, 1)]
        [TestCase(1920, 1080, 4, 2)]
        [TestCase(2560, 1440, 6, 2)]
        [TestCase(3440, 1440, 6, 3)]
        [TestCase(844, 390, 2, 1)]
        [TestCase(1024, 768, 2, 2)]
        public void PaperLettersAndPicture_AreEnlargedByWholeNumbers(int w, int h, int letters, int picture)
        {
            var at = new TitleLayout(w, h);
            Assert.AreEqual(letters, at.Letter, "letters");
            Assert.AreEqual(letters, at.Paper, "paper");
            Assert.AreEqual(picture, Window(at).Scale, "picture");
        }

        private static TitleLayout.PictureWindow Window(TitleLayout at)
        {
            TitlePictureDef def = Shipped();
            return at.Window(1296, 736, def);
        }

        [Test]
        public void ThePicture_CoversEveryWindow_WithItsSpareEdgeLeftOver()
        {
            foreach (Vector2Int size in Windows)
            {
                TitleLayout.PictureWindow window = Window(new TitleLayout(size.x, size.y));
                Assert.GreaterOrEqual(window.Shown.width * window.Scale, size.x, size.ToString());
                Assert.GreaterOrEqual(window.Shown.height * window.Scale, size.y, size.ToString());
                Assert.GreaterOrEqual(window.Shown.xMin, 8, size.ToString());
                Assert.GreaterOrEqual(window.Shown.yMin, 8, size.ToString());
                Assert.LessOrEqual(window.Shown.xMax, 1296 - 8, size.ToString());
                Assert.LessOrEqual(window.Shown.yMax, 736 - 8, size.ToString());
            }
        }

        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(3440, 1440)]
        [TestCase(844, 390)]
        public void ThePage_StandsWhereTheKitMeasuredIt(int w, int h)
        {
            var at = new TitleLayout(w, h);
            JToken screens = JObject.Parse(File.ReadAllText(Kit + "/layout.json"))["screens"];
            JToken title = screens["title"]["sizes"][w + "x" + h], again = screens["again"]["sizes"][w + "x" + h];

            RectInt mark = Rect(title, "wordmark");
            Assert.AreEqual(mark.position, at.Wordmark, "wordmark");
            if (!at.Small) Assert.AreEqual(Rect(title, "rule").position, at.Wave, "wave");
            string[] rows = { "continue", "newGame", "settings", "quit" };
            for (int i = 0; i < rows.Length; i++) Assert.AreEqual(Rect(title, rows[i]), at.Row(i), rows[i]);
            Assert.AreEqual(Rect(title, "continue.detail").x, at.Tag(at.Row(0), "Day 5   $312").x + 5 * at.Letter, "tag");
            Assert.AreEqual(Rect(title, "hint.key0"), at.Key(at.MarginX, KeyNames.UpDown), "key");
            Assert.AreEqual(Rect(title, "build").x, at.StampX("v0.1.0   build 4f9c2a1"), "stamp");

            JToken window = title["window"];
            Assert.AreEqual(new RectInt((int)window["x"], (int)window["y"], (int)window["w"], (int)window["h"]), Window(at).Shown);

            TitleLayout.CardRects card = at.Card(ShellStrings.ConfirmNewGameBody);
            RectInt page = Rect(again, "page");
            Assert.AreEqual(page.position, card.Card.position, "card");
            Assert.AreEqual(page.width, card.Card.width, "card");
            Assert.That(card.Card.height - page.height, Is.InRange(0, at.Paper - 1), "the card is whole paper pixels");
            Assert.AreEqual(Rect(again, "keep"), card.Keep, "keep");
            Assert.AreEqual(Rect(again, "overwrite"), card.Overwrite, "overwrite");
        }

        private static RectInt Rect(JToken page, string name)
        {
            JToken item = page["items"].Single(i => (string)i["name"] == name);
            return new RectInt((int)item["x"], (int)item["y"], (int)item["w"], (int)item["h"]);
        }

        [Test]
        public void NothingLeavesThePage_OrStandsOnAnotherThing()
        {
            // The longest corner line a build can say, and a purse nobody has filled yet.
            string stamp = ShellStrings.BuildStamp("1.0", "4f9c2a1", development: false);
            foreach (Vector2Int size in Windows)
            {
                var at = new TitleLayout(size.x, size.y);
                var page = new RectInt(0, 0, size.x, size.y);
                int t = at.Letter;
                foreach (string words in new[] { ShellStrings.SavedGameSummary(4, 312), ShellStrings.SavedGameSummary(119, 98765), NoGame })
                {
                    var things = new List<(string Name, RectInt At)>
                    {
                        ("wordmark", new RectInt(at.Wordmark, at.Small ? new Vector2Int(138, 54) * at.Paper : new Vector2Int(184, 72) * at.Paper)),
                        ("tag", at.Tag(at.Row(0), words)),
                        ("foot", new RectInt(0, at.BarTop, at.W, at.BarHeight)),
                    };
                    for (int i = 0; i < 4; i++) things.Add(("row " + i, at.Row(i)));
                    AssertApart(things, page, size + " " + words);
                }

                RectInt first = at.Key(at.MarginX, KeyNames.ArrowsEither);
                int x = first.xMax + 13 * t + TitleLayout.WordsWidth(ShellStrings.HintChoose, t);
                int hintsEnd = at.Key(x, KeyNames.ConfirmEither).xMax + 4 * t + TitleLayout.WordsWidth(ShellStrings.HintPick, t);
                Assert.Less(hintsEnd, at.StampX(stamp), size + ": the keys and the version share the foot");

                TitleLayout.CardRects card = at.Card(ShellStrings.ConfirmNewGameBody);
                AssertApart(new List<(string, RectInt)> { ("title", card.Title), ("body", card.Body), ("saved", card.Saved),
                    ("keep", card.Keep), ("overwrite", card.Overwrite) }, card.Card, size + " card");
                Assert.Greater(card.Tape.y, 0, size + ": the tape");
                Assert.LessOrEqual(card.Card.yMax, at.BarTop, size + ": the card clears the foot");
                Assert.LessOrEqual(card.Card.xMax, size.x, size + ": the card");
            }
        }

        private static void AssertApart(List<(string Name, RectInt At)> things, RectInt within, string where)
        {
            for (int i = 0; i < things.Count; i++)
            {
                RectInt a = things[i].At;
                Assert.IsTrue(a.xMin >= within.xMin && a.yMin >= within.yMin && a.xMax <= within.xMax && a.yMax <= within.yMax,
                    $"{where}: {things[i].Name} {a} leaves {within}");
                for (int j = i + 1; j < things.Count; j++)
                    Assert.IsFalse(a.Overlaps(things[j].At), $"{where}: {things[i].Name} {a} on {things[j].Name} {things[j].At}");
            }
        }

        /// <summary>Counted on the painting itself, with the front layer slid to its worst place.</summary>
        [Test]
        public void TheMooredBoat_StandsNearlyWhole_OrIsNotThereAtAll()
        {
            TitlePictureDef def = Shipped();
            int slide = Mathf.Abs(def.Layers[def.Layers.Length - 1].SlidePixels);
            var near = new Texture2D(2, 2);
            try
            {
                near.LoadImage(File.ReadAllBytes(Art + "/" + def.Hour + "/near.png"));
                Color32[] pixels = near.GetPixels32();
                bool Hers(int x, int y) => x >= 860 && y >= 520 && pixels[(near.height - 1 - y) * near.width + x].a > 250;
                int all = 0;
                for (int y = 0; y < near.height; y++) for (int x = 0; x < near.width; x++)
                    if (Hers(x, y)) { all++; Assert.GreaterOrEqual(y, def.BoatTop, "she starts there"); }
                Assert.Greater(all, 20000, "the boat is found");

                // And two odd windows: one tall enough for her but not wide enough, one only just enough.
                foreach (Vector2Int size in Windows.Concat(new[] { new Vector2Int(800, 700), new Vector2Int(1074, 700) }))
                {
                    var at = new TitleLayout(size.x, size.y);
                    TitleLayout.PictureWindow window = Window(at);
                    RectInt shown = window.Shown;
                    if (size == new Vector2Int(1280, 720) || size == new Vector2Int(2560, 1440))
                        Assert.IsTrue(window.Boat, size + ": there is room for her");
                    int drawnTo = window.Boat ? near.height : def.BoatTop, line = shown.yMin + at.BarTop / window.Scale;
                    foreach (int slid in new[] { -slide, slide })
                    {
                        int over = 0, under = 0;
                        for (int y = shown.yMin; y < Mathf.Min(shown.yMax, drawnTo); y++)
                            for (int x = Mathf.Max(0, shown.xMin - slid); x < Mathf.Min(near.width, shown.xMax - slid); x++)
                                if (Hers(x, y)) { if (y < line) over++; else under++; }
                        float share = over / (float)all;
                        TestContext.WriteLine($"[boat] {size.x}x{size.y} slid {slid}: {share:P0} over the line, drawn {window.Boat}");
                        if (over == 0) Assert.AreEqual(0, under, size + ": nor behind the foot bar");
                        else Assert.GreaterOrEqual(share, 0.75f, size.ToString());
                    }
                }
            }
            finally { Object.DestroyImmediate(near); }
        }

        [Test]
        public void TheTitleAndItsTag_StayOffTheLighthouse()
        {
            // The light's tower starts at 727 picture pixels.
            foreach (Vector2Int size in Windows)
            {
                var at = new TitleLayout(size.x, size.y);
                if (size.x < 800) continue;   // smaller than any phone we lay out for: the first-launch tag touches the light
                TitleLayout.PictureWindow window = Window(at);
                int tower = (727 - window.Shown.x) * window.Scale;
                Assert.LessOrEqual(at.Tag(at.Row(0), NoGame).xMax, tower, size + ": the tag");
                Assert.LessOrEqual(at.Wordmark.x + (at.Small ? 138 : 184) * at.Paper, tower, size + ": the title");
            }
        }

        [Test]
        public void TheOneTitle_IsTheGamesOwn_AndTheWorkingNameIsNowhereInTheShellsWords()
        {
            var words = typeof(ShellStrings).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue());
            foreach (string word in words)
                Assert.That(word.ToLowerInvariant(), Does.Not.Contain("hidden harbour"));
        }
    }
}