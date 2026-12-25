using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>A photograph taken before it is known what can be seen in it: it is in the written file when the game is
    /// left or put away at once, and it is judged and softened as things were at the press. A bare scene: an animal of
    /// one colour, a wall and a chequered ground.</summary>
    public class PhotoPressedEarlyPlayTests
    {
        const string Fox = "wildlife.red_fox", Heard = "test.photo_heard";

        sealed class Herd : IWildlifePresence, IWildlifePictures
        {
            public Renderer[] Pictures;
            public int Count => 1;
            public int CopySightings(WildlifeSighting[] into)
            {
                into[0] = new WildlifeSighting(Fox, Pictures[0].transform.position, WildlifePose.Resting, 5);
                return 1;
            }
            public int CopyPictures(string subjectId, int key, Renderer[] into, int count)
            {
                if (key != 5 || subjectId != Fox) return count;
                foreach (Renderer r in Pictures) if (count < into.Length) into[count++] = r;
                return count;
            }
        }

        readonly List<Object> _made = new List<Object>();
        Scene _scene;
        string _path;
        SaveService _service;
        PlayerPhotoCamera _photo;
        HeldCameraIntents _held;
        SpriteRenderer _fox, _wall;
        Action<PhotoTaken> _hears;
        int _heard;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            WildlifePresences.Reset();
            _scene = SceneManager.CreateScene("PhotoPressedEarly" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(_scene);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene other = SceneManager.GetSceneAt(i);
                if (other != _scene && other.isLoaded && !other.name.StartsWith("InitTestScene")) yield return SceneManager.UnloadSceneAsync(other);
            }

            string run = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.That(run, Is.Not.Null.And.Not.Empty, "the runner's save redirect is armed");
            _path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(run)), "photo-early-" + Guid.NewGuid().ToString("N") + ".json");
            var host = Made(new GameObject("SaveService"));
            host.SetActive(false);
            _service = host.AddComponent<SaveService>();
            _service.Open(_path);
            GameServices.Save = _service;

            var view = Made(new GameObject("Main Camera")) .AddComponent<Camera>();
            view.tag = "MainCamera";
            view.orthographic = true;
            view.orthographicSize = 8f;
            view.transform.position = new Vector3(0f, 9f, -10f);
            var target = new RenderTexture(640, 360, 24);
            _made.Add(target);
            view.targetTexture = target;   // or nothing is drawn here, and no answer comes

            Box("ground", new Vector2(0f, 9f), new Vector2(24f, 18f), -10, default, true);
            _fox = Box("fox", new Vector2(0f, 9f), new Vector2(1f, 1f), 1, new Color32(230, 120, 40, 255));
            // Over the edge of him, so that it takes a look to know that he is seen.
            _wall = Box("wall", new Vector2(2.4f, 9f), new Vector2(4f, 4f), 5, new Color32(90, 80, 70, 255));
            Show(_fox);

            InteractActorProbe.Set(new InteractActor(Vector2.zero, Vector2.up, InteractContext.OnFoot));
            if (PlayerPhotoCamera.Instance == null) PlayerPhotoCamera.Install();
            _photo = PlayerPhotoCamera.Instance;
            _held = new HeldCameraIntents();
            _photo.Configure(PhotoCameraDef.Load(), _held);
            _heard = 0;
            _hears = _ => { _heard++; _service.SetFlag(Heard, true); };   // saves again, inside the save
            EventBus.Subscribe(_hears);
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            EventBus.Unsubscribe(_hears);
            if (_photo != null) Object.DestroyImmediate(_photo.gameObject);
            InteractActorProbe.Clear();
            WildlifePresences.Reset();
            PhotoFocus.Clear();
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            GameServices.Reset();
            ShellFlow.Reset();
            foreach (string f in new[] { _path, _path + ".tmp", _path + ".bak" }) if (File.Exists(f)) File.Delete(f);
            yield return null;
        }

        GameObject Made(GameObject go) { _made.Add(go); return go; }

        SpriteRenderer Box(string name, Vector2 at, Vector2 size, int order, Color32 colour, bool chequered = false)
        {
            int w = Mathf.RoundToInt(size.x * 32f), h = Mathf.RoundToInt(size.y * 32f);
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++)
                px[i] = !chequered ? colour : ((i % w / 6 + i / w / 6) & 1) == 0 ? new Color32(30, 60, 40, 255) : new Color32(150, 170, 120, 255);
            picture.SetPixels32(px);
            picture.Apply();
            _made.Add(picture);
            var sprite = Sprite.Create(picture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            _made.Add(sprite);
            var material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            _made.Add(material);
            var r = Made(new GameObject(name)).AddComponent<SpriteRenderer>();
            r.transform.position = at;
            r.sprite = sprite;
            r.sharedMaterial = material;
            r.sortingOrder = order;
            return r;
        }

        static void Show(params Renderer[] pictures)
        {
            WildlifePresences.Reset();
            WildlifePresences.Register(new Herd { Pictures = pictures });
        }

        IEnumerator Press()
        {
            _held.PressRaise();
            yield return null;
            _held.Release();
            Assert.IsTrue(_photo.Model.IsUp, "the camera is up");
            Assert.IsTrue(_photo.Model.FrameFor(Vector2.zero).Contains(_fox.transform.position), $"{_photo.Model.FrameFor(Vector2.zero)} holds him");
            _held.PressShutter();
            yield return null;
            _held.Release();
        }

        static void NeedsACard()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("nothing is drawn here");
        }

        void Call(string message, params object[] with) =>
            typeof(SaveService).GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_service, with);

        [UnityTest]
        public IEnumerator LeftOrPutAwayAtOnce_ThePhotographIsInTheFile([Values(true, false)] bool quit)
        {
            yield return Press();
            bool card = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (card) Assert.IsTrue(_photo.Model.IsLooking, "taken, and not yet named");
            Assert.IsNull(SaveStore.Read(_path)?.Photos?.FirstOrDefault(p => card), "not written yet");

            if (quit) Call("OnApplicationQuit"); else Call("OnApplicationPause", true);

            SaveData file = SaveStore.Read(_path);
            Assert.AreEqual(1, file.Photos.Count, "the photograph is in the file");
            Assert.AreEqual(Fox, file.Photos[0].Subjects[0].SubjectId);
            if (card) Assert.IsTrue(PhotoThumbnail.IsValid(file.Photos[0].Thumbnail), "with its print");
            Assert.IsTrue(file.OnboardingFlags.Any(f => f.Key == Heard && f.Value), "and what was set on hearing of it");
            Assert.AreEqual(1, _heard, "heard of once, though that saved again");

            // The camera goes after the save: nothing is left to do, and nothing is written any more.
            File.Delete(_path);
            _photo.enabled = false;
            Assert.IsFalse(File.Exists(_path), "no late save");
            Assert.AreEqual(1, _heard);
            Assert.AreEqual(1, _service.Current.Photos.Count);
        }

        IEnumerator Named()
        {
            for (int i = 0; i < 300 && _photo.Model.IsLooking; i++) yield return null;
            Assert.IsFalse(_photo.Model.IsLooking);
        }

        [UnityTest]
        public IEnumerator WhatWasSeenAtThePressCounts_WhereverItRunsAfterwards([Values(true, false)] bool open)
        {
            NeedsACard();
            _fox.transform.position = new Vector3(open ? 0f : 2.4f, 9f, 0f);
            yield return Press();
            Assert.IsTrue(_photo.Model.IsLooking, "taken, and not yet named");
            _fox.transform.position = new Vector3(open ? 2.4f : -2f, 9f, 0f);
            yield return Named();
            Assert.AreEqual(open, _photo.Model.LastKept != null, open ? "in the open at the press" : "behind the wall at the press");
        }

        [UnityTest]
        public IEnumerator AWakeThatIsSwitchedOffShowsNothing([Values(true, false)] bool on)
        {
            NeedsACard();
            _fox.transform.position = new Vector3(2.4f, 9f, 0f);
            SpriteRenderer wake = Box("wake", new Vector2(-2f, 9f), Vector2.one, 1, Color.white);
            wake.enabled = on;
            Show(_fox, wake);
            yield return Press();
            yield return Named();
            Assert.AreEqual(on, _photo.Model.LastKept != null);
        }

        [UnityTest]
        public IEnumerator TheEarlyPrintIsSoft_AndTheAnimalSharp()
        {
            NeedsACard();
            _wall.transform.position = new Vector3(4f, 9f, 0f);
            _wall.transform.localScale = new Vector3(1.8f, 1f, 1f);
            yield return Press();
            Assert.IsTrue(_photo.Model.IsLooking, "taken, and not yet named");
            Assert.Less(PhotoFocus.Amount, 0.5f, "the view itself does not jump");
            yield return Named();
            for (int i = 0; i < 60 && string.IsNullOrEmpty(_service.Current.Photos[0].Thumbnail); i++) yield return null;
            Color32[] px = PhotoThumbnail.Decode(_service.Current.Photos[0].Thumbnail, out int w, out int h);
            int rough = 0, fox = 0;
            for (int y = 1; y < 12; y++)
                for (int x = 1; x < w / 3; x++) rough = Mathf.Max(rough, Mathf.Abs(px[y * w + x].g - px[y * w + x - 1].g));
            foreach (Color32 c in px) if (c.r > 150 && c.b < 90) fox++;
            Debug.Log($"[early print] largest step in the ground {rough} of 255, the animal {fox} pixels of {w}x{h}");
            Assert.Less(rough, 45, "the chequers (110 apart) have run together");
            Assert.Greater(fox, 500, "and he is there in his own colour");
        }

        [UnityTest]
        public IEnumerator WhenTheCameraGoesItsTargetsGo()
        {
            NeedsACard();
            yield return Press();
            yield return Named();
            int Targets() => Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => t.name == "HH Photo Seen");
            Assert.Greater(Targets(), 0);
            Object.Destroy(_photo.gameObject);
            yield return null;
            yield return null;
            Assert.AreEqual(0, Targets());
        }
    }
}