#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The notebook, seen</b>: the book held up over St Peters with a new save and with a full one, every
    /// spread of every tab at 1280 x 720, and the stubs and one animal's page at the other sizes. Writes plates
    /// only when <c>NOTEBOOK_PAGES_EVIDENCE</c> names a folder; ignored without one and with no graphics device.
    /// It opens the book as the game does and asks nothing that the book has not always had, so the same plates
    /// can be taken of an older book.
    /// </summary>
    public class ZzNotebookPagesPlatePlayTests
    {
        private sealed class MemorySave : ISaveService
        {
            private readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool LoadedExistingSave => false;
            public bool GetFlag(string key) => _flags.TryGetValue(key, out bool value) && value;
            public void SetFlag(string key, bool value) => _flags[key] = value;
            public void Save() { }
        }

        /// <summary>The scene's environment with the water held low, while the seals are photographed.</summary>
        private sealed class HeldWater : IEnvironmentService
        {
            private readonly IEnvironmentService _inner;
            public HeldWater(IEnvironmentService inner) => _inner = inner;
            public int WorldSeed => _inner.WorldSeed;
            public TideProfile ActiveTideProfile { get => _inner.ActiveTideProfile; set => _inner.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
            {
                EnvironmentSample s = _inner.Sample();
                return new EnvironmentSample(s.WindVector, s.CurrentVector, LowWater, s.SeaState, s.Visibility, s.SeaState01);
            }
            public float TideHeightAt(double seconds) => LowWater;
            public float WaterLevelAt(double seconds) => LowWater;
        }

        private const float LowWater = -2f;

        private static readonly (string Id, string Name, int Count, int LetGo, float Kg)[] Landed =
        {
            ("fish.mackerel", "Mackerel", 41, 0, 0.62f), ("fish.atlantic_cod", "Atlantic Cod", 12, 1, 9.4f),
            ("fish.soft_shell_clam", "Soft-shell Clam", 218, 9, 0.09f), ("fish.lobster", "American Lobster", 23, 6, 1.1f),
            ("fish.winter_flounder", "Winter Flounder", 7, 0, 1.3f), ("fish.haddock", "Haddock", 3, 0, 2.7f),
            ("fish.pollock", "Pollock", 9, 0, 4.2f), ("fish.striped_bass", "Striped Bass", 2, 1, 8.8f),
            ("fish.atlantic_herring", "Atlantic Herring", 60, 0, 0.24f), ("fish.rainbow_smelt", "Rainbow Smelt", 30, 0, 0.04f),
            ("fish.atlantic_tomcod", "Atlantic Tomcod", 5, 0, 0.3f), ("fish.cunner", "Cunner", 11, 0, 0.2f),
            ("fish.northern_quahog", "Northern Quahog", 44, 0, 0.12f), ("fish.atlantic_surf_clam", "Atlantic Surf Clam", 6, 0, 0.3f),
            ("fish.blue_mussel", "Blue Mussel", 150, 0, 0.03f), ("fish.american_oyster", "American Oyster", 18, 0, 0.11f),
            ("fish.sea_scallop", "Sea Scallop", 4, 0, 0.21f), ("fish.rock_crab", "Rock Crab", 15, 2, 0.32f),
            ("fish.green_crab", "Green Crab", 33, 0, 0.07f),
        };

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            NotebookPresenter book = NotebookPresenter.Instance;
            if (book != null)
            {
                book.Close();
                book.ScreenPixelsOverride = null;
            }
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            yield return null;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ANewSave() => Shoot("new", full: false);

        [UnityTest, Timeout(900000)]
        public IEnumerator AFullSave() => Shoot("full", full: true);

        private static IEnumerator Shoot(string name, bool full)
        {
            string evidence = System.Environment.GetEnvironmentVariable("NOTEBOOK_PAGES_EVIDENCE");
            if (string.IsNullOrEmpty(evidence)) Assert.Ignore("Set NOTEBOOK_PAGES_EVIDENCE to a folder to take the plates.");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("The plates need a graphics device.");
            Directory.CreateDirectory(evidence);

            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            var save = new MemorySave();
            save.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            if (full) Fill(save.Current);
            if (full) save.SetFlag("read_logbook", true);   // one step ticked, the rest open
            GameServices.Save = save;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            yield return null;
            yield return null;
            ShellFlow.ContinueGame();
            yield return new WaitForSecondsRealtime(1f);

            Camera main = Camera.main;
            Assert.IsNotNull(main);
            if (full) yield return Photograph(save.Current);

            NotebookPresenter book = NotebookPresenter.Instance;
            Assert.IsNotNull(book, "the book self-installs");
            book.ScreenPixelsOverride = new Vector2Int(1280, 720);
            book.Open();
            yield return null;
            Debug.Log($"[notebook plates] {name}: " + string.Join(" ", book.Tabs.Select(t => t.Label)));
            for (int tab = 0; tab < book.Tabs.Count; tab++)
            {
                book.SelectTab(tab);
                for (int spread = 1; ; spread++)
                {
                    yield return Plate(main, book, new Vector2Int(1280, 720), 1,
                                       Path.Combine(evidence, $"{name}-1280x720-{tab}-{book.Tabs[tab].Label}-{spread:00}.png"));
                    if (!book.HasNextSpread) break;
                    book.TurnPage(1);
                }
            }

            // 304 x 120 gives the smallest book there is, 16 letters by 6 lines; shown four times larger, it is
            // the page a screen of 1216 x 480 would show with the letters as large as they go.
            foreach ((Vector2Int size, int enlarge, string note) in new[]
                     {
                         (new Vector2Int(1920, 1080), 1, ""), (new Vector2Int(3440, 1440), 1, ""),
                         (new Vector2Int(844, 390), 1, ""), (new Vector2Int(304, 120), 4, "-largest-letters"),
                     })
            {
                book.Close();
                book.ScreenPixelsOverride = size;
                book.Open();
                foreach (string key in new[] { NotebookContent.TabQuests, "tab.water", NotebookContent.TabCaught, "tab.seen", NotebookContent.TabPhotos })
                {
                    int tab = book.TabIndexOf(key);
                    if (tab < 0) continue;
                    book.SelectTab(tab);
                    string file = $"{name}-{size.x}x{size.y}{note}-{book.Tabs[book.TabIndex].Label}";
                    yield return Plate(main, book, size, enlarge, Path.Combine(evidence, file + ".png"));
                    if (key != NotebookContent.TabCaught && key != "tab.seen" || !book.HasNextSpread) continue;
                    book.TurnPage(book.Spreads.Count);
                    yield return Plate(main, book, size, enlarge, Path.Combine(evidence, file + "-animal.png"));
                }
            }
            book.Close();
            yield return null;
        }

        private static void Fill(SaveData save)
        {
            save.CaughtSpecies = Landed.Select(l => new CaughtSpeciesDto
            {
                SpeciesId = l.Id, DisplayName = l.Name, Count = l.Count, ReleasedCount = l.LetGo, RecordWeightKg = l.Kg,
            }).ToList();
            save.OwnedGear = new List<string> { "gear.shovel", "gear.bucket", "gear.rod", "gear.mussel_sack" };
            save.OwnedBoats = new List<string> { "boat.dory" };
            save.PotStock = new List<PotStock> { new PotStock { TrapDefId = "trap.lobster", Count = 4 } };
            save.PlayerNotes = new List<PlayerNoteDto> { new PlayerNoteDto { Text = "Ask about the mooring." } };
            save.Money = 1240;

        }

        /// <summary>Ten real pictures of the seals on the Whelps at low water, scored by the camera itself, as the
        /// album plate takes them, over ten days.</summary>
        private static IEnumerator Photograph(SaveData save)
        {
            var host = Object.FindAnyObjectByType<SealHaulout>();
            Assert.IsNotNull(host, "St Peters holds the Whelps' seals");
            IEnvironmentService sea = GameServices.Environment;
            GameServices.Environment = new HeldWater(sea);
            double until = Time.realtimeSinceStartupAsDouble + 20d;
            do { yield return null; }
            while (Time.realtimeSinceStartupAsDouble < until && Mathf.Abs(Shader.GetGlobalVector("_HHSeaLevelWorld").x - LowWater) > .01f);
            host.Haulout = host.Haulout;
            yield return new WaitForSecondsRealtime(1.5f);

            PhotoCameraDef def = PhotoCameraDef.Load();
            var sightings = new WildlifeSighting[64];
            int seen = host.CopySightings(sightings);
            List<Vector2> lying = sightings.Take(seen).Where(s => s.Visible).Select(s => (Vector2)s.WorldPosition).ToList();
            Assert.GreaterOrEqual(lying.Count, 2, "seals lie out on the Whelps at low water");
            var results = new PhotoSubjectResult[def.MaxSubjectsPerPhoto];
            for (int i = 0; i < 10; i++)
            {
                Rect frame = PhotoScoring.FrameAt(def, lying[i % lying.Count] + new Vector2(i % 5 - 2f, i % 3 - 1f));
                int kinds = PhotoScoring.Evaluate(def, new Vector2(165.8f, -39.2f), frame, sightings, seen, results);
                PhotoAlbumRows.Add(save, SavePlayerKeys.Local, GameServices.SecondsPerDay * (i * 2 + 0.33d), "region.st_peters",
                                   results, kinds, def.AlbumCapacity, PhotoThumbnailCapture.Take(def, frame));
            }
            GameServices.Environment = sea;
            yield return new WaitForSecondsRealtime(2f);
        }

        /// <summary>
        /// The page as the player sees it: the world's own camera, and over it the overlay canvases shot twice by a
        /// camera of their own, over black and over white, and laid on the way the screen lays them (the album
        /// plate's way).
        /// </summary>
        internal static IEnumerator Plate(Camera camera, NotebookPresenter book, Vector2Int size, int enlarge, string path)
        {
            for (int i = 0; i < 3; i++) yield return null;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture target = RenderTexture.GetTemporary(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            RenderTexture uiTarget = RenderTexture.GetTemporary(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            int uiLayer = LayerMask.NameToLayer("UI");
            var uiGo = new GameObject("NotebookPlateUiCamera");
            uiGo.transform.position = new Vector3(0f, 0f, -5000f);
            var ui = uiGo.AddComponent<Camera>();
            ui.enabled = false;
            ui.orthographic = true;
            ui.cullingMask = 1 << uiLayer;
            ui.clearFlags = CameraClearFlags.SolidColor;
            ui.targetTexture = uiTarget;
            ui.GetUniversalAdditionalCameraData().renderPostProcessing = false;

            var layers = new List<(GameObject Go, int Layer)>();
            Canvas canvas = book.GetComponentInChildren<Canvas>();
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                layers.Add((t.gameObject, t.gameObject.layer));
                t.gameObject.layer = uiLayer;
            }
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = ui;
            canvas.planeDistance = 1f;
            camera.targetTexture = target;

            // The first picture into a target of another shape changes the camera's view, and the cloud shade over the
            // world is still the last view's size in that one frame: let the view stand before taking it.
            const int ViewSettles = 3;
            int settled = 0;
            bool captured = false;
            Color32[] world = null;
            void Rendered(ScriptableRenderContext context, Camera rendered)
            {
                if (rendered != camera || captured || ++settled < ViewSettles) return;
                captured = true;
                world = Read(target);
            }
            RenderPipelineManager.endCameraRendering += Rendered;
            try
            {
                double deadline = Time.realtimeSinceStartupAsDouble + 10d;
                while (!captured && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                Assert.IsNotNull(world, "the world camera did not render");
                Canvas.ForceUpdateCanvases();
                ui.backgroundColor = Color.black;
                ui.Render();
                Color32[] black = Read(uiTarget);
                ui.backgroundColor = Color.white;
                ui.Render();
                Color32[] white = Read(uiTarget);

                int k = enlarge;
                var image = new Texture2D(size.x * k, size.y * k, TextureFormat.RGB24, false);
                var px = new Color32[image.width * image.height];
                bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                for (int y = 0; y < image.height; y++)
                    for (int x = 0; x < image.width; x++)
                    {
                        int i = y / k * size.x + x / k;
                        px[y * image.width + x] = new Color32(Lay(black[i].r, white[i].r, world[i].r, linear),
                                                              Lay(black[i].g, white[i].g, world[i].g, linear),
                                                              Lay(black[i].b, white[i].b, world[i].b, linear), 255);
                    }
                image.SetPixels32(px);
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.Destroy(image);
            }
            finally
            {
                RenderPipelineManager.endCameraRendering -= Rendered;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                foreach ((GameObject go, int layer) in layers) if (go != null) go.layer = layer;
                camera.targetTexture = previousTarget;
                ui.targetTexture = null;
                Object.Destroy(uiGo);
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(uiTarget);
            }
        }

        private static Color32[] Read(RenderTexture source)
        {
            RenderTexture previous = RenderTexture.active;
            var read = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            RenderTexture.active = source;
            read.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            Color32[] px = read.GetPixels32();
            RenderTexture.active = previous;
            Object.Destroy(read);
            return px;
        }

        private static byte Lay(byte overBlack, byte overWhite, byte world, bool linear)
        {
            if (overBlack == overWhite) return overBlack;
            float f = overBlack / 255f, w = overWhite / 255f, s = world / 255f;
            if (linear)
            {
                f = Mathf.GammaToLinearSpace(f);
                w = Mathf.GammaToLinearSpace(w);
                s = Mathf.GammaToLinearSpace(s);
            }
            float c = Mathf.Clamp01(f + (w - f) * s);
            return (byte)Mathf.RoundToInt((linear ? Mathf.LinearToGammaSpace(c) : c) * 255f);
        }
    }
}
#endif
