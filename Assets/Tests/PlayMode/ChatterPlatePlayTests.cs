#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class ChatterPlatePlayTests
    {
        WharfNightStage _stage;
        ISaveService _save;
        IGameClock _clock;
        ChatterDirector _director;
        string _output;
        int _ticks;

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TableAtDuskAndCoastalExchanges()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-chatterPlates");
            if (at >= 0 && at + 1 < args.Length) _output = args[at + 1];
            if (SaveStore.DefaultPath == SaveStore.ActivePath) Assert.Ignore("Requires an isolated HH_TEST_RUN_SAVE.");
            _save = GameServices.Save;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage("StPeters", "Chatter");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>()) opening.enabled = false;
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            _clock = GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            Time.timeScale = 1;
            Vector2 ground = GameObject.Find("tavern").transform.position;
            yield return _stage.FrameOn(ground);
            Object.FindAnyObjectByType<CameraFollow>().enabled = false;
            // Same 450 art-pixel game lens as the tavern life plates.
            var lens = _stage.Camera.GetComponent("PixelPerfectCamera");
            const int height = 450;
            lens.GetType().GetProperty("refResolutionY").SetValue(lens, height);
            lens.GetType().GetProperty("refResolutionX").SetValue(lens, Mathf.RoundToInt(height * _stage.Camera.aspect));
            var directors = Resources.FindObjectsOfTypeAll<ChatterDirector>();
            Assert.AreEqual(1, directors.Length);
            _director = directors[0];
            if (_output != null)
            {
                Canvas words = _director.GetComponentInChildren<Canvas>(true);   // into the plate's camera, for the plate only
                words.renderMode = RenderMode.ScreenSpaceCamera;
                words.worldCamera = _stage.Camera;
            }
            EventBus.Subscribe<DialogueTypewriterTick>(Tick);
            var keeper = Find("marguerite_leblanc");
            yield return Take("tavern", 20.95, keeper, Find("eileen_doiron"), "band_tonight",
                ground + new Vector2(2.2f, -2.3f));
            // A second actor leaving the same NPC cannot release the first actor's gate.
            var speakerId = keeper.Routine.Npc.Id;
            EventBus.Publish(new DialogueOpened(speakerId, "first"));
            EventBus.Publish(new DialogueOpened(speakerId, "second"));
            EventBus.Publish(new DialogueClosed(speakerId, "second"));
            _director.Pin(keeper, Find("eileen_doiron"), "chatter.band_tonight", _clock.TotalSeconds);
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.IsNull(_director.Speaker);
            EventBus.Publish(new DialogueClosed(speakerId, "first"));
            _director.Unpin();
            if (_output == null) yield break;

            // There is no second shopper at closing. Lend Junior a customer stop
            // on an in-memory copy for the camera only. No scene or asset edits.
            var customer = Find("junior_poirier");
            var copy = _stage.Track(Object.Instantiate(customer.Routine));
            copy.WeeklyDays = Array.Empty<RoutineWeeklyDay>();
            copy.Entries = new[]
            {
                new RoutineEntry { StartHour = 6, StationId = "station.st_peters.store_customer_a", Activity = RoutineActivity.Errand },
                new RoutineEntry { StartHour = 19, StationId = "station.st_peters.store_customer_b", Activity = RoutineActivity.Errand }
            };
            customer.Configure(copy, Object.FindAnyObjectByType<RoutineStations>(), customer.Lanes,
                customer.GetComponent<SpriteRenderer>());
            yield return Take("store", 17.57, customer, keeper, "closing", new Vector2(5.5f, 27.8f));
            yield return Take("wharf", 11, Find("rene_chiasson"), Find("theresa_gillis"), "catch",
                new Vector2(188.5f, 5.2f));

            // Exercise the ordinary draw without a pin, then interrupt it mid-line.
            var settings = Resources.Load<ChatterSettings>("ChatterSettings");
            float density = settings.Density;
            try
            {
                settings.Density = 1;
                double next = (Math.Floor(_clock.TotalSeconds / settings.Period) + 1) * settings.Period;
                _clock.SeekTo(next + 0.5);
                for (int i = 0; i < 3; i++) yield return null;
                string speaker = _director.Speaker;
                Assert.IsNotNull(speaker, "no spontaneous wharf exchange");
                EventBus.Publish(new DialogueOpened(speaker));
                Assert.IsNull(_director.Speaker);
                EventBus.Publish(new DialogueClosed(speaker));
                _clock.SeekTo(next + settings.LineSeconds + settings.BeatSeconds + 0.5);
                for (int i = 0; i < 3; i++) yield return null;
                Assert.IsNull(_director.Speaker, "interrupted exchange resumed on the answer");
            }
            finally { settings.Density = density; }
        }

        static VillagerRoutine Find(string name)
        {
            foreach (var v in Object.FindObjectsByType<VillagerRoutine>())
                if (v.Routine != null && v.Routine.Id == "routine." + name) return v;
            throw new AssertionException("No villager " + name);
        }

        void Tick(DialogueTypewriterTick e)
        {
            if (e.Source == DialogueTickSource.Overheard && e.WorldPosition.HasValue) _ticks++;
        }

        IEnumerator Take(string scene, double hour, VillagerRoutine a, VillagerRoutine b, string topic, Vector2 inside)
        {
            double start = (1 + hour / 24) * GameServices.SecondsPerDay;
            var player = GameServices.PlayerTransform;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = inside;
            player.position = inside;
            _director.enabled = false;
            Time.timeScale = 1;
            _clock.SeekTo(start);
            yield return new WaitForSecondsRealtime(1);
            var cam = _stage.Camera;
            Vector3 centre = (a.transform.position + b.transform.position) / 2 + Vector3.up;
            cam.transform.position = new Vector3(centre.x, centre.y, cam.transform.position.z);
            yield return new WaitForSecondsRealtime(1);
            Time.timeScale = 0;
            Debug.Log($"[Chatter] {scene} {a.name} {a.transform.position} {a.Pose.Activity} walk={a.Pose.Walking} " +
                $"{b.name} {b.transform.position} {b.Pose.Activity} walk={b.Pose.Walking} camera={cam.orthographicSize} ready={GameServices.Ready}");
            for (int k = 0; k < 3; k++) yield return null;
            if (_output != null) Save(scene, "before");

            _director.enabled = true;
            _director.Pin(a, b, "chatter." + topic, start);
            _ticks = 0;
            for (int k = 0; k < 60; k++)
            {
                if (_output == null && k != 10 && k != 23 && k != 35 && k != 50) continue;
                _clock.SeekTo(start + k / 10d);
                for (int frame = 0; frame < 3; frame++) yield return null;
                if (_output != null) Save(scene, k.ToString("D3"));
                if (k == 10) Assert.AreEqual(a.Routine.Npc.Id, _director.Speaker, scene + " opening");
                if (k == 35) Assert.AreEqual(b.Routine.Npc.Id, _director.Speaker, scene + " answer");
                if (k == 23 || k == 50) Assert.IsNull(_director.Speaker);
            }
            Assert.AreEqual(2, _ticks, scene + " ticks");
            _director.Unpin();
        }

        void Save(string scene, string frame)
        {
            Directory.CreateDirectory(_output);
            var tex = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(_stage.Capture());
            tex.Apply();
            File.WriteAllBytes(Path.Combine(_output, scene + "-" + frame + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_stage == null) yield break;
            EventBus.Unsubscribe<DialogueTypewriterTick>(Tick);
            if (_director != null) { _director.Unpin(); _director.enabled = true; }
            yield return _stage.TearDown();
            Time.timeScale = 1;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _save;
            yield return null;
        }
    }
}
#endif
