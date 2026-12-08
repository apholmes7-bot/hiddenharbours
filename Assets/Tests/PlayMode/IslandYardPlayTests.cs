using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The island yard in the running scene.</b> The first case loads St Peters and checks the three pieces
    /// stand where their site Defs say, and that the hens come out by day inside the run and are all in at
    /// night. The second is an explicitly requested GPU evidence run (<c>-islandYardPlates &lt;folder&gt;</c>):
    /// each piece in the game camera at native size and at 4x by day with the player beside it, and one wide
    /// plate with the cottages, the store and the wharf. Nothing is asserted about pictures.
    /// </summary>
    public class IslandYardPlayTests
    {
        const float GameLensSize = 7.03125f;
        const int WideReferenceHeight = 3000;
        const float DayHour = 11f;
        static readonly Vector2 WideCentre = new Vector2(131f, 14f);

        static readonly (string Name, Vector2 At, Vector2 Player)[] Pieces =
        {
            ("henhouse", new Vector2(82f, 15f), new Vector2(84.6f, 14.3f)),
            ("fuel_shed", new Vector2(180.5f, 4.2f), new Vector2(182.3f, 3.0f)),
            ("kitchen_garden", new Vector2(83.6f, 18.64f), new Vector2(80.9f, 18.2f)),
        };

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _loaded;
        CameraFollow _pinnedFollow;
        Behaviour _pinnedLens;
        int _previousRefX, _previousRefY;
        object _previousCrop;
        bool _previousLensEnabled;

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        IEnumerator LoadIsland(string plateDir)
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "never the real save");
            _loaded = true;
            _previousSave = GameServices.Save;
            var save = new PlateSave();
            GameServices.Save = save;
            _stage = new WharfNightStage("StPeters", plateDir);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            GameServices.Save = save;
        }

        HiddenHarbours.Environment.GameClock Clock()
        {
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock);
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            return clock;
        }

        static double AtHour(HiddenHarbours.Environment.GameClock clock, float hour) =>
            (clock.DayIndex + 1) * (double)clock.Config.SecondsPerDay + hour / 24.0 * clock.Config.SecondsPerDay;

        static Transform Yard()
        {
            GameObject root = GameObject.Find(StPetersIslandYardRoot);
            Assert.IsNotNull(root, "the scene carries the island yard root");
            return root.transform;
        }

        const string StPetersIslandYardRoot = "StPetersIslandYard";

        [UnityTest, Timeout(600000)]
        public IEnumerator TheIslandLoads_WithTheYard_AndTheHensKeepTheirHours()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return LoadIsland("IslandYard");
            var clock = Clock();
            Transform yard = Yard();
            foreach (var p in Pieces)
            {
                Transform t = yard.Find(p.Name);
                Assert.IsNotNull(t, p.Name);
                Assert.AreEqual(p.At.x, t.position.x, 1e-3f, p.Name);
                Assert.AreEqual(p.At.y, t.position.y, 1e-3f, p.Name);
            }
            var run = yard.GetComponentInChildren<HenRun>();
            Assert.IsNotNull(run, "the hen yard runs its flock");
            var garden = yard.GetComponentInChildren<GardenBed>();
            Assert.IsNotNull(garden);
            Assert.AreEqual(FarmStage.Sprouting, garden.Stage);
            Assert.AreSame(garden.Bed.ShownSprite, garden.GetComponent<SpriteRenderer>().sprite, "the bed shows its stage");

            yield return Settle(clock, AtHour(clock, 12f));
            run.DrawNow();
            Assert.AreEqual(run.Flock.Hens.Length, run.HenCount, "one pooled renderer per hen");
            Rect walk = run.Flock.Walkable;
            Vector2 centre = run.transform.position;
            for (int i = 0; i < run.HenCount; i++)
            {
                Assert.IsTrue(run.PoseOf(i).Visible, "hen " + i + " is out at noon");
                SpriteRenderer sr = run.RendererOf(i);
                Assert.IsTrue(sr.enabled && sr.sprite != null);
                Vector2 local = (Vector2)sr.transform.position - centre;
                Assert.IsTrue(local.x >= walk.xMin - 1e-3f && local.x <= walk.xMax + 1e-3f
                              && local.y >= walk.yMin - 1e-3f && local.y <= walk.yMax + 1e-3f, $"hen {i} at {local}");
                Assert.AreEqual(HenRun.OrderFor(sr.transform.position.y), sr.sortingOrder);
            }

            yield return Settle(clock, AtHour(clock, 23.5f));
            run.DrawNow();
            for (int i = 0; i < run.HenCount; i++)
                Assert.IsFalse(run.RendererOf(i).enabled, "hen " + i + " is in at night");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator IslandYard_Plates()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-islandYardPlates");
            if (at < 0 || at + 1 >= args.Length)
                Assert.Ignore("Island yard plates are an explicitly requested GPU evidence run.");
            string output = args[at + 1];
            Directory.CreateDirectory(output);

            yield return LoadIsland("IslandYardPlates");
            var clock = Clock();
            Transform yard = Yard();
            var walk = Object.FindAnyObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk);
            var body = walk.GetComponent<Rigidbody2D>();
            var run = yard.GetComponentInChildren<HenRun>();

            yield return _stage.FrameOn(Pieces[0].At);
            _pinnedFollow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(_pinnedFollow);
            _pinnedFollow.enabled = false;
            _pinnedLens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_pinnedLens);
            _previousRefX = ReadLens<int>("refResolutionX");
            _previousRefY = ReadLens<int>("refResolutionY");
            _previousCrop = ReadLens<object>("cropFrame");
            _previousLensEnabled = _pinnedLens.enabled;
            WriteLens("cropFrame", System.Enum.Parse(_previousCrop.GetType(), "Letterbox"));
            _pinnedLens.enabled = true;
            int native = Mathf.RoundToInt(GameLensSize * 2f * ReadLens<int>("assetsPPU"));
            float cameraZ = _stage.Camera.transform.position.z;

            var index = new StringBuilder();
            index.AppendLine($"worldSeed={GameServices.Environment?.WorldSeed} nativeReferenceHeight={native} plate={_stage.Width}x{_stage.Height}");
            yield return Settle(clock, AtHour(clock, DayHour));

            foreach (var p in Pieces)
            {
                Transform piece = yard.Find(p.Name);
                Assert.IsNotNull(piece, p.Name);
                Place(walk, body, p.Player);
                for (int i = 0; i < 3; i++) yield return null;
                if (run != null) run.DrawNow();
                yield return Lens(native, p.At, cameraZ);
                Write(output, p.Name + "-day-native", _stage.Capture());
                yield return Lens(native / 4, p.At, cameraZ);
                Write(output, p.Name + "-day-4x", _stage.Capture());
                index.AppendLine($"{p.Name}: at {p.At} hour={clock.HourOfDay:0.00} player={(Vector2)walk.transform.position} " +
                                 $"playerOrder={walk.GetComponentInChildren<SpriteRenderer>()?.sortingOrder} {Overlaps(piece, walk.transform.root)}");
                foreach (SpriteRenderer sr in piece.GetComponentsInChildren<SpriteRenderer>())
                    index.AppendLine($"  {sr.name} order={sr.sortingOrder} enabled={sr.enabled} sprite={(sr.sprite != null ? sr.sprite.name : "none")} at {(Vector2)sr.transform.position}");
            }

            Place(walk, body, Pieces[0].Player);
            for (int i = 0; i < 3; i++) yield return null;
            yield return Lens(WideReferenceHeight, WideCentre, cameraZ);
            Write(output, "wide-cottages-store-wharf-day", _stage.Capture());
            index.AppendLine($"wide: centre={WideCentre} referenceHeight={WideReferenceHeight}");

            File.WriteAllText(Path.Combine(output, "index.txt"), index.ToString());
            Debug.Log("[IslandYardPlates] " + index);
        }

        /// <summary>The solid colliders in the scene that overlap the piece's own footprint.</summary>
        static string Overlaps(Transform piece, Transform player)
        {
            Physics2D.SyncTransforms();
            var hits = new HashSet<string>();
            var found = new List<Collider2D>();
            var filter = new ContactFilter2D { useTriggers = false };
            foreach (Collider2D own in piece.GetComponentsInChildren<Collider2D>())
            {
                found.Clear();
                own.Overlap(filter, found);
                foreach (Collider2D c in found)
                    if (c != null && !c.transform.IsChildOf(piece) && c.transform.root != player) hits.Add(c.name);
            }
            return "overlapping solid colliders: " + (hits.Count == 0 ? "none" : string.Join(", ", hits)) +
                   "; meadow plants inside its drawn footprint: " + PlantsIn(piece);
        }

        /// <summary>Authored plant-field plants whose roots stand inside the piece's drawn sprites (below each
        /// sprite's top quarter, where a plant would draw over it).</summary>
        static int PlantsIn(Transform piece)
        {
            var rects = new List<Rect>();
            foreach (SpriteRenderer sr in piece.GetComponentsInChildren<SpriteRenderer>())
            {
                if (sr.sprite == null || sr.name.StartsWith("hen ") || sr.name.StartsWith("SpriteShadow")) continue;
                Bounds b = sr.bounds;
                rects.Add(Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.min.y + b.size.y * 0.75f));
            }
            int n = 0;
            foreach (var field in Object.FindObjectsByType<PlantField>(FindObjectsSortMode.None))
                if (field.Definition != null)
                    foreach (var row in field.Definition.Authored)
                        if (row != null && rects.Exists(r => r.Contains(row.At))) n++;
            return n;
        }

        static void Place(PlayerWalkController walk, Rigidbody2D body, Vector2 at)
        {
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            walk.transform.position = new Vector3(at.x, at.y, walk.transform.position.z);
        }

        /// <summary>Seek, let the world wear the hour, then stop it (the BeachLife plates' recipe).</summary>
        static IEnumerator Settle(HiddenHarbours.Environment.GameClock clock, double seconds)
        {
            Time.timeScale = 1f;
            clock.SeekTo(seconds);
            yield return null;
            yield return null;
            yield return new WaitForSeconds(1f);
            Time.timeScale = 0f;
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(cycle, null);
            FoliageSnowBridge.PublishFromClock();
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
            for (int i = 0; i < 4; i++) yield return null;
        }

        IEnumerator Lens(int referenceHeight, Vector2 at, float z)
        {
            WriteLens("refResolutionY", referenceHeight);
            WriteLens("refResolutionX", Mathf.RoundToInt(referenceHeight * _stage.Camera.aspect));
            _stage.Camera.transform.position = new Vector3(at.x, at.y, z);
            for (int i = 0; i < 4; i++) yield return null;
        }

        void Write(string folder, string name, byte[] rgba)
        {
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(rgba);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        T ReadLens<T>(string property) => (T)_pinnedLens.GetType().GetProperty(property).GetValue(_pinnedLens);
        void WriteLens(string property, object value) => _pinnedLens.GetType().GetProperty(property).SetValue(_pinnedLens, value);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_loaded) yield break;
            if (_pinnedLens != null)
            {
                WriteLens("refResolutionX", _previousRefX);
                WriteLens("refResolutionY", _previousRefY);
                WriteLens("cropFrame", _previousCrop);
                _pinnedLens.enabled = _previousLensEnabled;
                _pinnedLens = null;
            }
            if (_pinnedFollow != null) _pinnedFollow.enabled = true;
            _pinnedFollow = null;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _loaded = false;
            yield return null;
        }
    }
}
