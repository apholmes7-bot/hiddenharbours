#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>He walks up to a bird on the real island, lifts the camera and presses. The album holds the bird and
    /// the book has its page. With HH_BIRD_PHOTOS set to a folder, also the pictures.</summary>
    public class BirdPhotographPlayTests
    {
        private sealed class Album : ISaveService
        {
            private readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => _flags.TryGetValue(key, out bool value) && value;
            public void SetFlag(string key, bool value) => _flags[key] = value;
            public void Save() { }
        }

        private readonly WildlifeSighting[] _scratch = new WildlifeSighting[64], _seen = new WildlifeSighting[64];
        private Album _save;
        private Camera _camera;
        private RenderTexture _target;
        private IGameClock _clock;
        private CoastalFlock _flock;
        private CoastalBirdLibrary _library;
        private string _output;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            var photo = PlayerPhotoCamera.Instance;
            if (photo != null)
            {
                photo.enabled = false;
                photo.enabled = true;
                photo.Configure(PhotoCameraDef.Load(), null);
            }
            var book = NotebookPresenter.Instance;
            if (book != null)
            {
                book.Close();
                book.WirePhotos(null);
                book.ScreenPixelsOverride = null;
            }
            if (_camera != null) _camera.targetTexture = null;
            if (_target != null) Object.DestroyImmediate(_target);
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            InteractionGate.Reset();
            ShellFlow.Reset();
            yield return null;

            // The island goes too: left loaded, its walls and boats stand in the next test's world.
            Scene island = SceneManager.GetSceneByName("StPeters");
            if (!island.IsValid() || !island.isLoaded) yield break;
            Scene clean = SceneManager.GetSceneByName(CleanupSceneName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(CleanupSceneName);
            SceneManager.SetActiveScene(clean);
            yield return SceneSettle.Unload(island);
        }

        private const string CleanupSceneName = "AfterBirdPhotographs";

        private static IEnumerator Settle(int frames = 4)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        private IEnumerator Island()
        {
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            _output = System.Environment.GetEnvironmentVariable("HH_BIRD_PHOTOS");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) _output = null;
            if (!string.IsNullOrEmpty(_output)) Directory.CreateDirectory(_output);
            _save = new Album();
            _save.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            _save.Current.WorldSeed = 12345;
            GameServices.Save = _save;
            yield return SceneSettle.Load("StPeters", LoadSceneMode.Single);
            yield return Settle();
            GameServices.Save = _save;
            EventBus.Publish(new GameLoaded());
            ShellFlow.ContinueGame();
            yield return Settle();
            HiddenHarbours.UI.TitleScreen.CloseIfOpen();
            foreach (var o in Object.FindObjectsByType<ArrivalOpening>()) o.enabled = false;
            GameServices.OpeningCinematicRunning = false;
            InteractionGate.Reset();
            _camera = Camera.main;
            _camera.GetComponent<CameraFollow>().enabled = false;
            if (_camera.TryGetComponent(out PixelPerfectCamera ppc)) ppc.enabled = false;
            if (!string.IsNullOrEmpty(_output))
            {
                _target = new RenderTexture(1280, 720, 24);
                _target.Create();
                _camera.targetTexture = _target;
            }
            _camera.aspect = 16f / 9;
            _camera.orthographicSize = 5.625f;
            _clock = GameServices.Clock;
            _clock.IsPaused = true;
            _library = Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary");
            _flock = Resources.FindObjectsOfTypeAll<CoastalFlock>().Single(f => f.gameObject.scene.IsValid());
            if (PlayerPhotoCamera.Instance == null) PlayerPhotoCamera.Install();
        }

        /// <summary>When and where the island's own calendar next has this bird doing this, by daylight.</summary>
        private bool Next(string species, System.Func<BirdPose, bool> wanted, out double at, out Vector2 where)
        {
            BirdPlaceDef place = _library.Places.First(p => p.Species.Id == species);
            BirdSite[] sites = _library.Places.Where(p => p.Species == place.Species).Select(p => p.Site).ToArray();
            var habits = new BirdHabits(GameServices.Environment.WorldSeed, place.Species.Profile, sites, place.Site, 0, _flock);
            double hour = GameServices.Config.SecondsPerDay / 24d;
            for (int day = 0; day < 28; day++)
                for (double t = (day * 24 + 7) * hour; t < (day * 24 + 18) * hour; t += .25)
                {
                    BirdPose pose = habits.Schedule(t);
                    if (!pose.Here || pose.Hidden || !wanted(pose)) continue;
                    at = t + .1;
                    where = new Vector2((float)pose.X, (float)pose.Y);
                    return true;
                }
            at = 0;
            where = default;
            return false;
        }

        private IEnumerator Look(double at, Vector2 where, Vector2 stand)
        {
            var body = GameServices.PlayerTransform.GetComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezeAll;
            body.transform.position = new Vector3(stand.x, stand.y, body.transform.position.z);
            body.position = stand;
            Physics2D.SyncTransforms();
            _camera.transform.position = new Vector3(where.x, where.y, -10);
            yield return Settle();
            _clock.SeekTo(at);
            yield return Settle();
        }

        private bool Drawn(string subject, Vector2 near, out WildlifeSighting best)
        {
            int n = WildlifePresences.CopyInFrame(new Rect(near.x - 9, near.y - 5, 18, 10), _scratch, _seen);
            best = _seen.Take(n).Where(s => s.SubjectId == subject)
                        .OrderByDescending(s => PhotoCameraDef.Load().QualityOf(s))
                        .ThenBy(s => Vector2.Distance(s.WorldPosition, near)).FirstOrDefault();
            if (best.SubjectId != subject) return false;
            Assert.Greater(WildlifePresences.CopyPictures(subject, best.Key, new Renderer[8], 0), 0, $"{subject} gives the camera its pictures");
            return true;
        }

        /// <summary>Lift, aim, press, lower, as a player does.</summary>
        private IEnumerator Take(Vector2 aim, string name)
        {
            PhotoCameraDef def = PhotoCameraDef.Load();
            var camera = PlayerPhotoCamera.Instance;
            var keys = new HeldCameraIntents();
            camera.Configure(def, keys);
            keys.PressRaise();
            yield return null;
            keys.Release();
            yield return null;
            Assert.IsTrue(camera.Model.IsUp, "the camera answers on foot");
            Vector2 offset = aim - camera.Model.FrameFor(InteractActorProbe.Current.Position).center;
            camera.Model.Steer(offset.normalized, offset.magnitude / def.AimSpeedMetresPerSecond);
            yield return null;
            if (_target != null)
            {
                double until = Time.realtimeSinceStartupAsDouble + 3d;
                while (PhotoFocus.Amount < 1f && Time.realtimeSinceStartupAsDouble < until) yield return null;
                Assert.AreEqual(1f, PhotoFocus.Amount, $"{name}: in focus, so it can be seen");
                yield return PorpoiseWaterlinePlayTests.Grab(_target, Path.Combine(_output, name + "-view.png"));
            }
            keys.PressShutter();
            yield return null;
            keys.Release();
            yield return null;
            for (int i = 0; i < 200 && camera.Model.IsLooking; i++) yield return null;
            Assert.IsNotNull(camera.Model.LastKept, $"{name}: the camera says nothing was there");
            Debug.Log($"[bird photograph] {name}: " + string.Join(", ", camera.Model.LastKept.Subjects
                .Select(s => $"{s.Count} {s.SubjectId} pose {s.Pose} score {s.Score}")));
            if (_target != null)
            {
                Rect print = PhotoThumbnailCapture.AlbumFrame(def, camera.Model.FrameFor(InteractActorProbe.Current.Position), camera.Model.LastResults[0]);
                string soft = PhotoThumbnailCapture.Take(def, print);
                PhotoSoftBackgroundDef look = PhotoSoftBackgroundDef.Load();
                PhotoSoftLook before = look.Look;
                look.Look = PhotoSoftLook.Off;
                string plain;
                try { plain = PhotoThumbnailCapture.Take(def, print); }
                finally { look.Look = before; }
                Print(soft, name + "-print-C.png");
                Print(plain, name + "-print-A.png");
                yield return ZzPhotoSoftBackgroundPlatePlayTests.Dump(def, camera.Model.FrameFor(InteractActorProbe.Current.Position), camera.Model.LastResults[0].WorldPosition, Path.Combine(_output, name));
            }
            keys.PressRaise();
            yield return null;
            keys.Release();
            yield return new WaitForSecondsRealtime(def.ShutterCooldownSeconds + .1f);
        }

        private void Print(string kept, string file)
        {
            Color32[] px = PhotoThumbnail.Decode(kept, out int w, out int h);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(_output, file), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>The seals, the fox and the hares; the birds are asked where they are photographed.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheAnimalsOfTheLandGiveTheCameraTheirPictures()
        {
            yield return Island();
            var wanted = new HashSet<string> { "wildlife.grey_seal", "wildlife.red_fox", "wildlife.snowshoe_hare" };
            var one = new Renderer[8];
            for (int day = 0; day < 28 && wanted.Count > 0; day++)
                foreach (double hour in new[] { 8d, 13d, 18d })
                {
                    _clock.SeekTo((day + hour / 24) * GameServices.SecondsPerDay);
                    yield return Settle(2);
                    int n = WildlifePresences.CopyInFrame(new Rect(-1000, -1000, 2000, 2000), _scratch, _seen);
                    foreach (WildlifeSighting s in _seen.Take(n))
                    {
                        if (!PhotoCameraDef.Load().Knows(s.SubjectId)) continue;
                        int p = WildlifePresences.CopyPictures(s.SubjectId, s.Key, one, 0);
                        Assert.IsTrue(one.Take(p).Any(r => r.enabled && r.gameObject.activeInHierarchy), $"{s.SubjectId} at {s.WorldPosition} gives no picture");
                        wanted.Remove(s.SubjectId);
                    }
                }
            CollectionAssert.IsEmpty(wanted, "never seen in 28 days");
        }

        private int Score(string subject) => _save.Current.Photos.SelectMany(p => p.Subjects)
            .Where(s => s.SubjectId == subject).Select(s => s.Score).DefaultIfEmpty(-1).Max();

        [UnityTest, Timeout(600000)]
        public IEnumerator HePhotographsTheBirdsOfTheIsland_AndTheirPagesOpen()
        {
            yield return Island();
            int good = PhotoCameraDef.Load().GoodScore;
            WildlifeSighting bird;

            const string heron = "bird.great_blue_heron";
            Assert.IsTrue(Next(heron, p => p.State == "strike" && p.Frame == 3, out double at, out Vector2 where), "a heron that strikes");
            yield return Look(at, where, where + new Vector2(-12f, -5f));   // nearer and it looks up from its fish
            Assert.IsTrue(Drawn(heron, where, out bird), "the heron is reported where it is drawn");
            Assert.AreEqual("moment.heron_strike", bird.MomentId);
            yield return Take(bird.WorldPosition, "heron");
            Assert.GreaterOrEqual(Score(heron), good, "a heron at its fish, thirteen metres off, is a good picture");

            const string crow = "bird.american_crow";
            Assert.IsTrue(Next(crow, p => p.State == "carry" && p.Z > 1.5, out at, out where), "a crow with a shell");
            yield return Look(at, where, where + new Vector2(-6.5f, -2f));
            Assert.IsTrue(Drawn(crow, where + Vector2.up * 2, out bird), "the crow is reported");
            yield return Take(bird.WorldPosition, "crow");
            Assert.GreaterOrEqual(Score(crow), good);

            const string eider = "bird.common_eider";
            Assert.IsTrue(Next(eider, p => p.State.StartsWith("float"), out at, out where), "a raft of eiders");
            yield return Look(at, where, where + new Vector2(-10f, -4f));
            Assert.IsTrue(Drawn(eider, where, out bird), "the raft is reported");
            yield return Take(bird.WorldPosition, "eider");
            Assert.GreaterOrEqual(Score(eider), good);

            const string eagle = "bird.bald_eagle";
            var profile = _library.Eagle.Profile;
            int seed = GameServices.Environment.WorldSeed;
            double secondsPerHour = GameServices.Config.SecondsPerDay / 24d;
            BirdPose over = default;
            for (int d = 0; d < 28 && !over.Here; d++)
                for (double t = d * 24 * secondsPerHour; t < (d + 1) * 24 * secondsPerHour && !over.Here; t += .25)
                {
                    BirdPose p = _library.Pass.At(profile, seed, _flock.Day(t), t / secondsPerHour % 24, secondsPerHour);
                    if (!p.Here || p.State != "glide" || Mathf.Abs((float)p.X - 40) > 20) continue;
                    over = p;
                    at = t;
                }
            Assert.IsTrue(over.Here, "an eagle goes over");
            where = new Vector2((float)over.X, (float)over.Y);
            yield return Look(at, where + Vector2.up * 2, where + new Vector2(0, -3));
            Assert.IsTrue(Drawn(eagle, where + Vector2.up * 4, out bird), "the eagle is reported where it is drawn, not on the ground");
            Assert.Greater(bird.WorldPosition.y, where.y + 2);
            yield return Take(bird.WorldPosition, "eagle");
            Assert.GreaterOrEqual(Score(eagle), good);

            string gull = GullConfig.Default.SpeciesId;
            bool found = false;
            foreach (BirdHauntDef haunt in Resources.Load<BirdHauntLibrary>("BirdHauntLibrary").Haunts
                         .Where(h => h.RegionId == "region.st_peters")
                         .OrderByDescending(h => h.Kind == BirdHauntKind.Beach))   // in the open, for the picture
            {
                for (int h = 8; h < 17 && !found; h++)
                {
                    where = haunt.Centre;
                    yield return Look((24 + h) * secondsPerHour, where, where + new Vector2(-6f, -3f));
                    _clock.IsPaused = false;
                    yield return Settle(20);
                    _clock.IsPaused = true;
                    found = Drawn(gull, where, out bird) && bird.Pose == WildlifePose.Resting;
                }
                if (found) break;
            }
            Assert.IsTrue(found, "a gull on its feet is reported");
            yield return Take(bird.WorldPosition, "gull");
            Assert.Greater(Score(gull), 0);

            var opened = NotebookFieldGuide.Sightings(_save.Current, SavePlayerKeys.Local, PhotoCameraDef.Load(),
                GameServices.Config.SecondsPerDay, NotebookPageSource.Game().Animals).Select(m => m.SubjectId).ToArray();
            foreach (string id in new[] { heron, crow, eider, eagle }) CollectionAssert.Contains(opened, id);
            if (_target == null) yield break;
            yield return Plates("album", NotebookContent.TabPhotos);
        }

        /// <summary>The page of each, as the game draws it, at the screen most play on, at a phone's and at a large one's.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator EveryNewPageAsTheGameDrawsIt()
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("HH_BIRD_PHOTOS")) ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Pictures, with HH_BIRD_PHOTOS and a graphics device");
            yield return Island();
            int i = 0;
            foreach (string id in new[] { "wildlife.red_fox", "wildlife.snowshoe_hare", "bird.great_blue_heron", "bird.bald_eagle",
                         "bird.common_eider", "bird.herring_gull", "bird.american_crow" })
                _save.Current.Photos.Add(new PhotoRecordDto
                {
                    PlayerKey = SavePlayerKeys.Local, Number = ++i, GameTimeSeconds = 1800d * i + 500 + 90 * i, RegionId = "region.st_peters",
                    Score = 90, Subjects = { new PhotoSubjectDto { SubjectId = id, Count = 1, Score = 90 } },
                });
            yield return Plates("page", NotebookContent.TabSeen);
        }

        private IEnumerator Plates(string name, string tab)
        {
            var book = NotebookPresenter.Instance;
            foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(844, 390), new Vector2Int(3440, 1440), new Vector2Int(304, 120) })
            {
                book.Close();
                book.ScreenPixelsOverride = size;
                book.Open();
                yield return null;
                book.SelectTab(book.TabIndexOf(tab));
                for (int spread = 1; ; spread++)
                {
                    yield return Settle();
                    yield return ZzNotebookPagesPlatePlayTests.Plate(_camera, book, size, size.x < 400 ? 4 : 1,
                        Path.Combine(_output, $"{name}-{size.x}x{size.y}-{spread:00}.png"));
                    if (!book.HasNextSpread) break;
                    book.TurnPage(1);
                }
            }
            book.Close();
        }
    }
}
#endif
