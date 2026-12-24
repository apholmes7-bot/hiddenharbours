using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;
using UnityEngine.TestTools.Constraints;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The painted title page as it runs: laid out at every window size, sliding in whole pixels, choosing
    /// by mouse and by key, and giving its pictures' memory back when play begins.
    /// </summary>
    public class TitlePagePlayTests
    {
        private const string PlateFolder = "HH_TITLE_PLATES";

        private sealed class MemorySave : ISaveService
        {
            public SaveData Current { get; private set; }
            public bool LoadedExistingSave { get; private set; }
            public MemorySave(bool existing)
            {
                Current = SaveMigration.NewGame();
                LoadedExistingSave = existing;
                if (existing) { Current.DayIndex = 4; Current.Money = 312; }
            }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
            public void BeginNewGame() { Current = SaveMigration.NewGame(); LoadedExistingSave = false; }
        }

        private static bool HasGraphics => SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;

        private Camera _camera;
        private RenderTexture _screen;

        [SetUp]
        public void SetUp()
        {
            SettingsSheet.CloseIfOpen();
            TitleScreen.CloseIfOpen();
            GameServices.Reset();
            ShellFlow.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            SettingsSheet.CloseIfOpen();
            TitleScreen.CloseIfOpen();
            if (_camera != null) Object.Destroy(_camera.gameObject);
            if (_screen != null) { _screen.Release(); Object.Destroy(_screen); }
            GameServices.Reset();
            ShellFlow.Reset();
        }

        private static IEnumerator OpenTitle(bool existing)
        {
            GameServices.Save = new MemorySave(existing);
            ShellFlow.EnterTitle();
            yield return null;
            Assert.IsTrue(TitleScreen.IsOpen);
        }

        private static Canvas Page(string name)
            => Object.FindObjectsByType<Canvas>().Single(c => c.name == name && c.gameObject.activeInHierarchy);

        private static TitleLine Line(string name)
            => Object.FindObjectsByType<TitleLine>().Single(l => l.name == name && l.gameObject.activeInHierarchy);

        /// <summary>Put the page on a screen of this size: the overlay canvases drawn through a camera
        /// whose target is that many pixels.</summary>
        private IEnumerator OnAScreenOf(int w, int h)
        {
            if (_camera == null)
            {
                _camera = new GameObject("TitleTestCamera", typeof(Camera)).GetComponent<Camera>();
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = Color.magenta;   // anything the painting leaves bare shouts
                _camera.orthographic = true;
                _camera.depth = 100f;
                _camera.transform.position = new Vector3(0f, 5000f, -10f);
            }
            // Without a graphics device the target keeps its size but cannot be made, and Unity logs that.
            // Where things stand does not depend on it, so the measuring goes on.
            if (!HasGraphics) LogAssert.ignoreFailingMessages = true;
            var old = _screen;
            _screen = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            if (HasGraphics) _screen.Create();
            _camera.targetTexture = _screen;
            if (old != null) { old.Release(); Object.Destroy(old); }
            foreach (string name in new[] { "TitlePicture_Canvas", "TitleScreen_Canvas" })
            {
                Canvas canvas = Page(name);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _camera;
                canvas.planeDistance = 5f;
            }
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(new Vector2(w, h), Page("TitleScreen_Canvas").pixelRect.size, "the page is on that screen");
        }

        private static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440),
            new Vector2Int(3440, 1440), new Vector2Int(844, 390), new Vector2Int(1024, 768),
            new Vector2Int(1366, 768), new Vector2Int(1600, 900), new Vector2Int(1920, 1200),
        };

        // ---- the page on every screen -------------------------------------------------------------------

        [UnityTest]
        public IEnumerator EverySize_IsLaidOutAgain_InWholePixels_WithItsWordsOnThePage()
        {
            foreach (bool existing in new[] { true, false })
            {
                TitleScreen.CloseIfOpen();
                yield return OpenTitle(existing);
                foreach (Vector2Int size in Sizes)
                {
                    yield return OnAScreenOf(size.x, size.y);
                    CheckThePage(size);
                    if (!existing) continue;
                    Line("NewGame").onClick.Invoke();
                    yield return null;
                    CheckThePage(size);
                    Text body = Object.FindObjectsByType<Text>().Single(t => t.text == ShellStrings.ConfirmNewGameBody);
                    Assert.LessOrEqual(body.preferredHeight, body.rectTransform.rect.height, size + ": the warning fits");
                    Line("KeepGame").onClick.Invoke();
                    yield return null;
                }
            }
        }

        private static void CheckThePage(Vector2Int size)
        {
            Canvas page = Page("TitleScreen_Canvas");
            var layout = new TitleLayout(size.x, size.y);
            var face = PaperUi.DefaultFont();
            foreach (Text text in page.GetComponentsInChildren<Text>())
            {
                if (!text.enabled) continue;
                Assert.AreSame(face, text.font, text.text);
                Assert.AreEqual(0, text.fontSize % HarbourType.GlyphHeight, text.text + ": letters are whole");
                Assert.That(text.text.ToLowerInvariant(), Does.Not.Contain("hidden harbour"));
                if (text.horizontalOverflow == HorizontalWrapMode.Overflow)
                    Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width + 2 * layout.Letter,
                        size + ": '" + text.text + "' runs out of its place");
            }
            foreach (Graphic graphic in page.GetComponentsInChildren<Graphic>())
            {
                RectTransform rt = graphic.rectTransform;
                Assert.AreEqual(Vector3.one, rt.localScale, graphic.name);
                Vector2 at = rt.anchoredPosition;
                Assert.AreEqual(new Vector2(Mathf.Round(at.x), Mathf.Round(at.y)), at, graphic.name + " stands on whole pixels");
            }
            Text stamp = page.GetComponentsInChildren<Text>().Single(t => t.name == "BuildStamp");
            Assert.AreEqual(BuildInfo.StampLine, stamp.text, "the version line is the game's own");
            Assert.IsTrue(stamp.enabled);
        }

        // ---- the drift -------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator ThePicture_SlidesInWholePicturePixels_AndCostsNoMemory()
        {
            yield return OpenTitle(existing: true);
            yield return OnAScreenOf(1920, 1080);

            var harbour = Object.FindObjectsByType<TitleHarbour>().Single();
            RectTransform[] layers = harbour.GetComponentsInChildren<Image>().Select(i => i.rectTransform).ToArray();
            Assert.AreEqual(4, layers.Length);
            const int scale = 2;
            var lo = new float[4]; var hi = new float[4];
            for (int i = 0; i < 4; i++) { lo[i] = float.MaxValue; hi[i] = float.MinValue; }

            for (int step = 0; step < 1200; step++)
            {
                harbour.Drift(0.05f);
                for (int i = 0; i < 4; i++)
                {
                    float x = layers[i].anchoredPosition.x;
                    Assert.AreEqual(0f, x % scale, layers[i].name + " stands between two picture pixels");
                    lo[i] = Mathf.Min(lo[i], x); hi[i] = Mathf.Max(hi[i], x);
                }
            }
            TitlePictureDef def = TitlePictureDef.Load();
            for (int i = 0; i < 4; i++)
                Assert.AreEqual(2 * Mathf.Abs(def.Layers[i].SlidePixels) * scale, hi[i] - lo[i], layers[i].name);

            Assert.That(() => { for (int i = 0; i < 100; i++) harbour.Drift(0.05f); }, Is.Not.AllocatingGCMemory());
        }

        // ---- memory --------------------------------------------------------------------------------------------

        private static Texture2D[] TitlePictures()
        {
            var names = new HashSet<string> { "sea", "far", "point", "near", "title_words_4", "title_words_3",
                "title_wave_4", "paper_slip", "paper_slipPressed", "paper_tag", "paper_key", "paper_card",
                "paper_warn", "paper_warnIdle", "mark_point", "mark_cross", "tape_36" };
            return Resources.FindObjectsOfTypeAll<Texture2D>().Where(t => names.Contains(t.name)).ToArray();
        }

        [UnityTest]
        public IEnumerator WhenPlayBegins_EveryPictureIsLetGo_AndTheTitleCanComeBack()
        {
            yield return OpenTitle(existing: true);
            Line("NewGame").onClick.Invoke();    // the card's parts too
            yield return null;
            Texture2D[] held = TitlePictures();
            foreach (string layer in new[] { "sea", "far", "point", "near" })
                Assert.AreEqual(1, held.Count(t => t.name == layer), layer + " is in memory while the title is up");
            long bytes = held.Sum(t => Profiler.GetRuntimeMemorySizeLong(t));

            ShellFlow.ContinueGame();
            Assert.IsFalse(TitleScreen.IsOpen);
            Assert.IsEmpty(TitlePictures().Select(t => t.name), "let go at once, not at the next scene change");
            yield return null;
            yield return null;
            Assert.IsEmpty(TitlePictures().Select(t => t.name), "and nothing brings them back");
            TestContext.WriteLine($"[title] {held.Length} pictures, {bytes / 1048576f:0.0} MiB, all let go when play began");

            yield return OpenTitle(existing: true);
            foreach (Image image in Page("TitlePicture_Canvas").GetComponentsInChildren<Image>())
                Assert.IsTrue(image.sprite != null && image.sprite.texture != null, image.name + " is back");
        }

        [UnityTest]
        public IEnumerator ClosingAndOpeningInOneFrame_LeavesTheNewPageItsPictures()
        {
            yield return OpenTitle(existing: false);
            TitleScreen.CloseIfOpen();
            TitleScreen.Open();
            yield return null;
            yield return null;
            Image[] images = Page("TitlePicture_Canvas").GetComponentsInChildren<Image>();
            Assert.AreEqual(4, images.Length);
            foreach (Image image in images) Assert.IsTrue(image.sprite != null && image.sprite.texture != null, image.name);
        }

        // ---- choosing ----------------------------------------------------------------------------------------------

        private static string Chosen() => EventSystem.current.currentSelectedGameObject != null
            ? EventSystem.current.currentSelectedGameObject.name : null;

        private static PointerEventData Pointer() => new PointerEventData(EventSystem.current);

        [UnityTest]
        public IEnumerator TheSlip_FollowsTheChoice_ByKeyAndByMouse()
        {
            yield return OpenTitle(existing: true);
            Assert.AreEqual("Continue", Chosen());

            ExecuteEvents.Execute(Line("Continue").gameObject,
                new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Down }, ExecuteEvents.moveHandler);
            Assert.AreEqual("NewGame", Chosen(), "down walks the lines");
            AssertOneSlip("NewGame");

            ExecuteEvents.Execute(Line("Settings").gameObject, Pointer(), ExecuteEvents.pointerEnterHandler);
            Assert.AreEqual("NewGame", Chosen(), "a mouse that only lies there chooses nothing");
            ExecuteEvents.Execute(Line("Settings").gameObject, Pointer(), ExecuteEvents.pointerMoveHandler);
            Assert.AreEqual("Settings", Chosen(), "a mouse that moves there does");
            AssertOneSlip("Settings");

            yield return null;
            EventSystem.current.SetSelectedGameObject(null);   // a click on the open water
            yield return null;
            Assert.AreEqual("Settings", Chosen(), "the page is never without a choice");
            AssertOneSlip("Settings");
        }

        private static void AssertOneSlip(string name)
        {
            string[] slips = Object.FindObjectsByType<TitleLine>().Where(l => l.gameObject.activeInHierarchy
                && l.GetComponent<Image>().sprite != null).Select(l => l.name).ToArray();
            CollectionAssert.AreEqual(new[] { name }, slips);
            string[] marks = Object.FindObjectsByType<TitleLine>().Where(l => l.gameObject.activeInHierarchy
                && l.transform.Find("Mark").GetComponent<Image>().enabled).Select(l => l.name).ToArray();
            CollectionAssert.AreEqual(new[] { name }, marks);
        }

        [UnityTest]
        public IEnumerator TheMouseOverTheDangerousLine_NeverTakesTheChoiceFromTheSafeOne()
        {
            yield return OpenTitle(existing: true);
            Line("NewGame").onClick.Invoke();
            yield return null;
            ExecuteEvents.Execute(Line("Overwrite").gameObject, Pointer(), ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(Line("Overwrite").gameObject, Pointer(), ExecuteEvents.pointerMoveHandler);
            Assert.AreEqual("KeepGame", Chosen());
        }

        [UnityTest]
        public IEnumerator AWindowThatChangesSize_KeepsTheQuestionAndTheChoice()
        {
            yield return OpenTitle(existing: true);
            Line("NewGame").onClick.Invoke();
            yield return null;
            Line("Overwrite").Select();
            yield return null;
            yield return OnAScreenOf(844, 390);
            Assert.AreEqual("Overwrite", Chosen());
            Assert.IsTrue(Line("KeepGame").isActiveAndEnabled, "still asking");
        }

        [UnityTest]
        public IEnumerator Settings_OpensOverThePainting_AndComesBackToItsLine()
        {
            yield return OpenTitle(existing: true);
            Line("Settings").onClick.Invoke();
            yield return null;
            Assert.IsTrue(SettingsSheet.IsOpen);
            Assert.IsFalse(Object.FindObjectsByType<TitleLine>().Any(l => l.gameObject.activeInHierarchy), "the page is put away");
            Assert.AreEqual(4, Page("TitlePicture_Canvas").GetComponentsInChildren<Image>().Length, "the painting is not");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Back").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Settings", Chosen());
        }

        // ---- pictures from the running game ---------------------------------------------------------------------

        /// <summary>Set HH_TITLE_PLATES to a folder to photograph the title as the island boots to it.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator Plates_OfTheBootedGame_AtEverySize()
        {
            string folder = System.Environment.GetEnvironmentVariable(PlateFolder);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("Set " + PlateFolder + " to a folder.");
            if (!HasGraphics) Assert.Ignore("Pictures need a graphics device.");
            if (SaveStore.DefaultPath == SaveStore.ActivePath) Assert.Ignore("Requires an isolated HH_TEST_RUN_SAVE.");
            Directory.CreateDirectory(folder);
            LogAssert.ignoreFailingMessages = true;
            Scene clean = SceneManager.CreateScene("TitlePlatesClean");
            yield return SceneSettle.Load("StPeters", LoadSceneMode.Single);
            Assert.IsTrue(ShellFlow.AtTitle, "the island boots to its title");
            Assert.IsTrue(TitleScreen.IsOpen);
            ISaveService real = GameServices.Save;
            try
            {
                foreach (bool existing in new[] { true, false })
                {
                    GameServices.Save = new MemorySave(existing);
                    TitleScreen.CloseIfOpen();
                    TitleScreen.Open();
                    yield return null;
                    foreach (Vector2Int size in Sizes)
                    {
                        string at = size.x + "x" + size.y;
                        yield return OnAScreenOf(size.x, size.y);
                        yield return Photograph(folder, (existing ? "title-saved-" : "title-new-") + at);
                        if (!existing) continue;
                        Line("NewGame").onClick.Invoke();
                        yield return Photograph(folder, "again-" + at);
                        if (size == Sizes[0])
                        {
                            Line("Overwrite").Select();
                            yield return Photograph(folder, "again-overwrite-chosen-" + at);
                        }
                        Line("KeepGame").onClick.Invoke();
                        yield return null;
                        Line("Continue").Select();
                    }
                }
                yield return OnAScreenOf(1280, 720);
                var harbour = Object.FindObjectsByType<TitleHarbour>().Single();
                float swing = TitlePictureDef.Load().SwingSeconds();
                harbour.Drift(swing * 0.25f);
                yield return Photograph(folder, "drift-one-way-1280x720");
                harbour.Drift(swing * 0.5f);
                yield return Photograph(folder, "drift-other-way-1280x720");
            }
            finally { GameServices.Save = real; }
            TitleScreen.CloseIfOpen();
            SceneManager.CreateScene("TitlePlatesAfter");
            yield return SceneManager.UnloadSceneAsync("StPeters");
        }

        /// <summary>Set HH_TITLE_FILM to a folder for sixty seconds of the drift, thirty pictures a second.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator Film_OfTheDrift()
        {
            string folder = System.Environment.GetEnvironmentVariable("HH_TITLE_FILM");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("Set HH_TITLE_FILM to a folder.");
            if (!HasGraphics) Assert.Ignore("Pictures need a graphics device.");
            Directory.CreateDirectory(folder);
            yield return OpenTitle(existing: true);
            yield return OnAScreenOf(1280, 720);
            var harbour = Object.FindObjectsByType<TitleHarbour>().Single();
            harbour.enabled = false;    // the film's clock moves it, not this machine's
            var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            for (int frame = 0; frame < 1800; frame++)
            {
                harbour.Drift(1f / 30f);
                yield return null;
                RenderTexture before = RenderTexture.active;
                RenderTexture.active = _screen;
                pixels.ReadPixels(new Rect(0f, 0f, 1280f, 720f), 0, 0);
                RenderTexture.active = before;
                File.WriteAllBytes(Path.Combine(folder, $"f{frame:0000}.png"), pixels.EncodeToPNG());
            }
            Object.Destroy(pixels);
        }

        private IEnumerator Photograph(string folder, string name)
        {
            for (int i = 0; i < 3; i++) yield return null;
            RenderTexture before = RenderTexture.active;
            var pixels = new Texture2D(_screen.width, _screen.height, TextureFormat.RGB24, false);
            RenderTexture.active = _screen;
            pixels.ReadPixels(new Rect(0f, 0f, _screen.width, _screen.height), 0, 0);
            RenderTexture.active = before;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
            Object.Destroy(pixels);
        }
    }
}