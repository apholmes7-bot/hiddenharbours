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
            public int Key = 5;
            public int Count => 1;
            public int CopySightings(WildlifeSighting[] into)
            {
                into[0] = new WildlifeSighting(Fox, Pictures[0].transform.position, WildlifePose.Resting, Key);
                return 1;
            }
            public int CopyPictures(string subjectId, int key, Renderer[] into, int count)
            {
                if (key != Key || subjectId != Fox) return count;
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
        Action<PhotoShutterClicked> _click;
        int _heard, _clicks, _late;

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
            // Or nothing is drawn here, and no answer comes. Without a graphics device a camera with a target takes the
            // editor down in its first frame, before a case can skip itself.
            if (HasACard)
            {
                var target = new RenderTexture(640, 360, 24);
                _made.Add(target);
                view.targetTexture = target;
            }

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
            _heard = _clicks = _late = 0;
            _click = _ => _clicks++;
            EventBus.Subscribe(_click);
            _hears = e => { _heard++; if (!e.Clicked) _late++; _service.SetFlag(Heard, true); };   // saves again, inside the save
            EventBus.Subscribe(_hears);
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            EventBus.Unsubscribe(_hears);
            EventBus.Unsubscribe(_click);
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

        static bool HasACard => SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

        static void NeedsACard()
        {
            if (!HasACard) Assert.Ignore("Needs a graphics device.");
        }

        void Call(string message, params object[] with) =>
            typeof(SaveService).GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_service, with);

        [UnityTest]
        public IEnumerator LeftOrPutAwayAtOnce_ThePhotographIsInTheFile([Values(true, false)] bool quit)
        {
            yield return Press();
            bool card = HasACard;
            if (card) Assert.IsTrue(_photo.Model.IsLooking, "taken, and not yet named");
            Assert.IsNull(SaveStore.Read(_path)?.Photos?.FirstOrDefault(p => card), "not written yet");

            if (quit) Call("OnApplicationQuit"); else Call("OnApplicationPause", true);

            SaveData file = SaveStore.Read(_path);
            Assert.AreEqual(1, file.Photos.Count, "the photograph is in the file");
            Assert.AreEqual(Fox, file.Photos[0].Subjects[0].SubjectId);
            if (card) Assert.IsTrue(PhotoThumbnail.IsValid(file.Photos[0].Thumbnail), "with its print");
            else Assert.IsTrue(string.IsNullOrEmpty(file.Photos[0].Thumbnail), "kept without a print");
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

        static int Rough(Color32[] px, int w, int fromX, int toX, int fromY, int toY)
        {
            int rough = 0;
            for (int y = fromY; y < toY; y++)
                for (int x = fromX; x < toX; x++) rough = Mathf.Max(rough, Mathf.Abs(px[y * w + x].g - px[y * w + x - 1].g));
            return rough;
        }

        IEnumerator Printed()
        {
            for (int i = 0; i < 300 && string.IsNullOrEmpty(_service.Current.Photos[0].Thumbnail); i++) yield return null;
        }

        [UnityTest]
        public IEnumerator APressWhileTheSoftnessComesIn_KeepsAWhollySoftPrint()
        {
            NeedsACard();
            _held.PressRaise();
            yield return null;
            _held.Release();
            for (int i = 0; i < 600 && PhotoFocus.Amount <= 0f; i++) yield return null;
            _held.PressShutter();
            yield return null;
            _held.Release();
            Assert.IsFalse(_photo.Model.IsLooking, "known already");
            Assert.IsNotNull(_photo.Model.LastKept);
            Assert.That(PhotoFocus.Amount, Is.GreaterThan(0f).And.LessThan(0.7f), "the view is on its way");
            yield return Printed();
            Color32[] px = PhotoThumbnail.Decode(_service.Current.Photos[0].Thumbnail, out int w, out int _);
            Assert.Less(Rough(px, w, 1, w / 3, 1, 12), 45, "the chequers (110 apart) have run together");
            Assert.AreEqual(0, _clicks);
            Assert.AreEqual(1, _late, "heard with its name, as ever");
        }

        [UnityTest]
        public IEnumerator ASaveWhileTheCardAnswers_JudgesAsItWasAtThePress([Values(true, false)] bool open, [Values(true, false)] bool drawn)
        {
            NeedsACard();
            _fox.transform.position = new Vector3(open ? 0f : 2.4f, 9f, 0f);
            yield return Press();
            _fox.transform.position = new Vector3(open ? 2.4f : -2f, 9f, 0f);
            FieldInfo waiting = typeof(PhotoSeen).GetField("_waiting", BindingFlags.Static | BindingFlags.NonPublic);
            for (int i = 0; i < 300 && !(bool)waiting.GetValue(null); i++) yield return null;
            Assert.IsTrue((bool)waiting.GetValue(null), "the card is asked");
            if (drawn) yield return null;
            Call("OnApplicationQuit");
            Assert.AreEqual(open ? 1 : 0, SaveStore.Read(_path).Photos?.Count ?? 0, open ? "in the open at the press" : "behind the wall at the press");
            Assert.IsFalse(_photo.Model.IsLooking);
        }

        [UnityTest]
        public IEnumerator AWakeThatStopsAfterThePressShowsNothing_UnlessAllIsGone([Values(true, false)] bool all)
        {
            NeedsACard();
            _fox.transform.position = new Vector3(2.4f, 9f, 0f);
            SpriteRenderer wake = Box("wake", new Vector2(2.4f, 8.5f), Vector2.one, 1, Color.white);
            Show(_fox, wake);
            yield return Press();
            Assert.IsTrue(_photo.Model.IsLooking, "taken, and not yet named");
            wake.enabled = false;
            if (all) _fox.enabled = false;
            yield return Named();
            Assert.AreEqual(all, _photo.Model.LastKept != null, "behind the wall; only when nothing is left to look at is it believed");
        }

        [UnityTest]
        public IEnumerator AnAnimalFoundHiddenLeavesNoSharpPatch([Values(true, false)] bool hidden)
        {
            NeedsACard();
            Object.DestroyImmediate(_wall.gameObject);
            _wall = Box("chequered wall", new Vector2(2.4f, 9f), new Vector2(4f, 4f), 5, default, true);
            SpriteRenderer second = Box("second", new Vector2(1f, 9f), new Vector2(0.9f, 0.9f), hidden ? 1 : 6, new Color32(230, 120, 40, 255));
            WildlifePresences.Register(new Herd { Pictures = new Renderer[] { second }, Key = 6 });
            yield return Press();
            Assert.IsTrue(_photo.Model.IsLooking, "taken, and not yet named");
            yield return Named();
            Assert.AreEqual(hidden ? 1 : 2, _service.Current.Photos[0].Subjects[0].Count);
            yield return Printed();
            Color32[] px = PhotoThumbnail.Decode(_service.Current.Photos[0].Thumbnail, out int w, out int _);
            // Where the second is: by the first, which is in the middle of the print or beside it.
            Rect print = PhotoThumbnailCapture.AlbumFrame(PhotoCameraDef.Load(), _photo.Model.PressedFrame, _photo.Model.LastResults[0]);
            int X(float at) => Mathf.RoundToInt((at - print.xMin) * 32f);
            int Y(float at) => Mathf.RoundToInt((at - print.yMin) * 32f);
            int rough = Rough(px, w, X(0.7f), Mathf.Min(w, X(1.3f)), Y(8.7f), Y(9.3f)), own = 0;
            for (int y = Y(8.7f); y < Y(9.3f); y++) for (int x = X(0.7f); x < Mathf.Min(w, X(1.3f)); x++) if (px[y * w + x].r > 150 && px[y * w + x].b < 90) own++;
            Debug.Log($"[early hidden] hidden {hidden}: largest step where the second is {rough}, of its own colour {own}");
            if (hidden) Assert.Less(rough, 45, "the wall before it is soft like the rest");
            else Assert.Greater(own, 300, "seen, it is sharp and in its own colour");
        }

        [UnityTest]
        public IEnumerator TheShutterIsHeardAtThePress_Once_AndNotWhenRefused()
        {
            NeedsACard();
            yield return Press();
            Assert.IsTrue(_photo.Model.IsLooking, "taken, and not yet named");
            Assert.AreEqual(1, _clicks, "at the press");
            _held.PressShutter();   // too soon: refused
            yield return null;
            _held.Release();
            yield return Named();
            Assert.AreEqual(1, _clicks);
            Assert.AreEqual(1, _heard);
            Assert.AreEqual(0, _late, "and not again with the name");

            // An album that is full refuses as well.
            PhotoCameraDef full = Object.Instantiate(PhotoCameraDef.Load());
            _made.Add(full);
            full.AlbumCapacity = 1;
            _photo.Configure(full, _held);
            PhotoSeen.Release();
            yield return Press();
            Assert.IsTrue(_photo.Model.IsLooking);
            yield return Named();
            Assert.AreEqual(1, _clicks);
            Assert.AreEqual(1, _heard);
        }

        // Chequered in his own colours, so that it shows whether he is sharp.
        SpriteRenderer Second(float x, int key)
        {
            SpriteRenderer second = Box("second", new Vector2(x, 9f), Vector2.one, 6, default, true);
            WildlifePresences.Register(new Herd { Pictures = new Renderer[] { second }, Key = key });
            return second;
        }

        [UnityTest]
        public IEnumerator OneThatHasJustComeIsSharpInThePrint()
        {
            NeedsACard();
            _held.PressRaise();
            yield return null;
            _held.Release();
            for (int i = 0; i < 6000 && !PhotoFocus.IsWhole; i++) yield return null;
            Assert.IsTrue(PhotoFocus.IsWhole, "all is in focus");
            SpriteRenderer second = Second(-1f, 6);
            for (int i = 0; i < 6000 && !PhotoFocus.Holds(Fox, 6); i++) yield return null;
            Assert.IsTrue(PhotoFocus.Holds(Fox, 6));
            Assert.AreEqual(1f, PhotoFocus.Amount, "the rest is soft already");
            Assert.IsFalse(PhotoFocus.IsWhole, "and the new one not yet sharp");
            _held.PressShutter();
            yield return null;
            _held.Release();
            Assert.IsFalse(_photo.Model.IsLooking, "known already");
            Assert.AreEqual(2, _service.Current.Photos[0].Subjects[0].Count);
            yield return Printed();
            Color32[] px = PhotoThumbnail.Decode(_service.Current.Photos[0].Thumbnail, out int w, out int _);
            Rect print = PhotoThumbnailCapture.AlbumFrame(PhotoCameraDef.Load(), _photo.Model.FrameFor(Vector2.zero), _photo.Model.LastResults[0]);
            int x = Mathf.RoundToInt((second.transform.position.x - print.center.x) * 32f) + w / 2;
            int rough = Rough(px, w, Mathf.Max(1, x - 12), Mathf.Min(w, x + 12), 14, 34);
            Debug.Log($"[early come] largest step in the one just come {rough}");
            Assert.Greater(rough, 90, "as sharp as he is (110 apart)");
        }

        [UnityTest]
        public IEnumerator OneCutByTheEdgeIsSharpInAnEarlyPrintToo([Values(true, false)] bool near)
        {
            NeedsACard();
            Rect frame = PhotoScoring.FrameAt(PhotoCameraDef.Load(), new Vector2(0f, 9f));
            // The first by the edge with room for the second, whose middle is outside; or farther out than the view keeps.
            _fox.transform.position = new Vector3(frame.xMin + 1f, 9f, 0f);
            _wall.transform.position = new Vector3(frame.xMin + 3.4f, 9f, 0f);
            Second(frame.xMin - 0.2f, 6);
            if (!near) PhotoSoftBackgroundDef.Load().EdgeMetres = 0f;
            float keep = PhotoSoftBackgroundDef.Load().KeepMarginMetres;
            if (!near) PhotoSoftBackgroundDef.Load().KeepMarginMetres = 0f;
            try
            {
                yield return Press();
                Assert.IsTrue(_photo.Model.IsLooking, "taken, and not yet named");
                yield return Named();
                Assert.AreEqual(1, _service.Current.Photos[0].Subjects[0].Count, "it is not counted");
                yield return Printed();
            }
            finally
            {
                PhotoSoftBackgroundDef.Load().EdgeMetres = 1.5f;
                PhotoSoftBackgroundDef.Load().KeepMarginMetres = keep;
            }
            Color32[] px = PhotoThumbnail.Decode(_service.Current.Photos[0].Thumbnail, out int w, out int _);
            int rough = Rough(px, w, 1, 9, 14, 34);
            Debug.Log($"[early edge] near {near}: largest step in the one at the edge {rough}");
            if (near) Assert.Greater(rough, 90, "sharp, as in the view");
            else Assert.Less(rough, 45, "ground like the rest");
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