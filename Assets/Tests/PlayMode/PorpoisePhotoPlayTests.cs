using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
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
    public class PorpoisePhotoPlayTests
    {
        class Album : ISaveService
        {
            readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
            public SaveData Current { get; set; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => _flags.TryGetValue(key, out bool value) && value;
            public void SetFlag(string key, bool value) => _flags[key] = value;
            public void Save() { }
        }

        static readonly Vector2 Watch = new Vector2(245, -66);
        const string Subject = "wildlife.harbour_porpoise";
        readonly WildlifeSighting[] _seen = new WildlifeSighting[6];
        readonly Album _save = new Album();
        Camera _camera;
        RenderTexture _target;
        SeaMammalHost _host;
        Rigidbody2D _boat;
        ControlSwitcher _controls;
        IGameClock _clock;
        string _output;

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
        }

        static IEnumerator Settle()
        {
            for (int i = 0; i < 3; i++) yield return null;
        }

        IEnumerator Island()
        {
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            _output = System.Environment.GetEnvironmentVariable("HH_PORPOISE");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) _output = null;
            if (!string.IsNullOrEmpty(_output)) Directory.CreateDirectory(_output);
            _save.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            _save.SetFlag("st_peters.first_week", true);
            _save.Current.WorldSeed = 12345;
            _save.Current.OwnedBoats ??= new List<string>();
            _save.Current.RepairedBoats ??= new List<string>();
            _save.Current.OwnedBoats.Add("boat.dory");
            _save.Current.RepairedBoats.Add("boat.dory");
            GameServices.Save = _save;
            yield return SceneSettle.Load("StPeters", LoadSceneMode.Single);
            yield return Settle();
            GameServices.Save = _save;
            EventBus.Publish(new GameLoaded());
            ShellFlow.ContinueGame();
            yield return Settle();
            HiddenHarbours.UI.TitleScreen.CloseIfOpen();
            foreach (var o in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) o.enabled = false;
            GameServices.OpeningCinematicRunning = false;
            InteractionGate.Reset();
            _camera = Camera.main;
            _camera.GetComponent<CameraFollow>().enabled = false;
            if (_camera.TryGetComponent(out PixelPerfectCamera ppc)) ppc.enabled = false;
            if (!string.IsNullOrEmpty(_output))
            {
                _target = new RenderTexture(640, 360, 24);
                _target.Create();
                _camera.targetTexture = _target;
            }
            _camera.aspect = 16f / 9;
            _camera.orthographicSize = 5.625f;
            _camera.transform.position = new Vector3(Watch.x, Watch.y, -10);
            _clock = GameServices.Clock;
            _clock.IsPaused = true;
            _clock.SeekTo(750);
            Assert.AreEqual(12345, GameServices.Environment.WorldSeed);
            _host = Resources.FindObjectsOfTypeAll<SeaMammalHost>().Single();
            _controls = Object.FindFirstObjectByType<ControlSwitcher>();
            var boat = Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None)
                .First(b => b.Hull != null && b.Hull.Id == "boat.dory");
            _boat = boat.GetComponent<Rigidbody2D>();
            boat.GetComponent<BoatMooring>()?.Stow();
            _boat.constraints = RigidbodyConstraints2D.FreezeAll;
            Move(_boat, Watch);
            var player = GameServices.PlayerTransform.GetComponent<Rigidbody2D>();
            Move(player, Watch + Vector2.down);
            Assert.IsTrue(TimedBoarding.Interact(_controls), "boards the launched dory");
            Assert.AreEqual(ControlMode.OnDeck, _controls.Mode);
            yield return Settle();
        }

        static void Move(Rigidbody2D body, Vector2 at)
        {
            body.transform.position = new Vector3(at.x, at.y, body.transform.position.z);
            body.position = at;
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }

        bool FindRoll(out Vector2 back)
        {
            double hour = GameServices.Config.SecondsPerDay / 24d;
            for (double t = 6 * hour; t < 20 * hour; t += .125)
            {
                _clock.SeekTo(t);
                var sea = GameServices.Environment;
                float y = Watch.y + TidalRide.ScreenRise(sea.WaterLevelAt(t), 0);
                _camera.transform.position = new Vector3(Watch.x, y, -10);
                _host.Refresh(_camera);
                int n = _host.CopySightings(_seen);
                for (int i = 0; i < n; i++)
                {
                    if (!_seen[i].Visible) continue;
                    back = _seen[i].WorldPosition;
                    if (Mathf.Abs(back.x - Watch.x) < 9.75f && Mathf.Abs(back.y - y) < 5.5f)
                        return true;
                }
            }
            back = default;
            return false;
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator StandingInTheDoryKeepsTheRollThroughReload()
        {
            yield return Island();
            Assert.IsTrue(FindRoll(out var back), "a scheduled roll in the wide deck view");
            yield return Settle();
            Assert.AreEqual(InteractContext.OnDeck, InteractActorProbe.Current.Context);
            Assert.Less(Vector2.Distance(_boat.position, Watch), .1f);
            var def = PhotoCameraDef.Load();
            if (PlayerPhotoCamera.Instance == null) PlayerPhotoCamera.Install();
            var camera = PlayerPhotoCamera.Instance;
            var keys = new HeldCameraIntents();
            camera.Configure(def, keys);
            keys.PressRaise();
            yield return null;
            keys.Release();
            yield return null;
            Assert.IsTrue(camera.Model.IsUp);
            var offset = back - camera.Model.FrameFor(InteractActorProbe.Current.Position).center;
            camera.Model.Steer(offset.normalized, offset.magnitude / def.AimSpeedMetresPerSecond);
            yield return Settle();
            if (_target != null) yield return PorpoiseWaterlinePlayTests.Grab(_target, Path.Combine(_output, "deck.png"));
            keys.PressShutter();
            yield return null;
            keys.Release();
            yield return null;
            Assert.IsNotNull(camera.Model.LastKept, "the shutter kept the back in the frame");
            keys.PressRaise();
            yield return null;
            keys.Release();
            yield return null;
            string path = Path.Combine("Temp", "Swimmer-" + System.Guid.NewGuid() + ".json");
            try
            {
                SaveStore.Write(_save.Current, path);
                _save.Current = SaveStore.Read(path);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
            var kept = _save.Current.Photos.Single();
            Assert.AreEqual(Subject, kept.Subjects[0].SubjectId);
            string words = NotebookPhotoPage.Caption(def, kept);
            StringAssert.Contains("harbour porpoise", words);
            Debug.Log("[porpoise] " + words);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            Assert.IsTrue(PhotoThumbnail.IsValid(kept.Thumbnail));
            var rows = NotebookPhotoPage.Entries(_save.Current, SavePlayerKeys.Local, def, GameServices.Config.SecondsPerDay);
            var book = NotebookPresenter.Instance;
            book.ScreenPixelsOverride = new Vector2Int(1920, 1080);
            book.WirePhotos(() => rows);
            book.Open();
            yield return null;
            book.SelectTab(book.TabIndexOf(NotebookContent.TabPhotos));
            yield return Settle();
            Assert.IsTrue(book.GetComponentsInChildren<UnityEngine.UI.Image>().Any(i =>
                i.name == NotebookPresenter.PolaroidPicturePieceName && i.sprite != null));
            if (_target != null)
                yield return ZzPhotoAlbumPolaroidPlatePlayTests.Plate(_camera, null, Path.Combine(_output, "album"));
        }
    }
}
