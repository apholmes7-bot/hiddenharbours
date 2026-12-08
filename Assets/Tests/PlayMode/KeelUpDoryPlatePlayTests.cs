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
    /// <b>The keel-up dory where her site Def stands her, before the scene carries her.</b> An explicitly requested
    /// GPU evidence run (environment <c>HH_KEEL_UP_DORY_PLATES</c> = an output folder; skipped otherwise): St Peters
    /// loads as it is committed, the prefab is stood in memory at the site (the scene file is never written), the
    /// player stands beside her, and the game camera captures her at native size and at 4x by day, and once wide
    /// with the cottage. The index names the solid colliders her footprint overlaps and the meadow plants inside
    /// her drawn rectangle. Nothing is asserted about pictures.
    /// </summary>
    public class KeelUpDoryPlatePlayTests
    {
        const string EnvOutput = "HH_KEEL_UP_DORY_PLATES";
        const float GameLensSize = 7.03125f;
        const int WideReferenceHeight = 900;
        const float DayHour = 12f;
        /// <summary>Where the player stands, from her pivot: off her stern end and a little toward the camera.</summary>
        static readonly Vector2 PlayerFromDory = new Vector2(3.0f, -0.6f);
        static readonly Vector2 WideCentre = new Vector2(161f, -31f);

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _loaded;
        CameraFollow _pinnedFollow;
        Behaviour _pinnedLens;
        int _previousRefX, _previousRefY;
        object _previousCrop;
        bool _previousLensEnabled;
        GameObject _dory;

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator KeelUpDory_Plates()
        {
            string output = System.Environment.GetEnvironmentVariable(EnvOutput);
            if (string.IsNullOrEmpty(output)) Assert.Ignore($"opt-in plate: set {EnvOutput} to an output folder");
            WharfNightStage.RequireAGraphicsDevice();
#if UNITY_EDITOR
            var site = UnityEditor.AssetDatabase.LoadAssetAtPath<IslandYardSiteDef>(App.Editor.StPetersKeelUpDoryBuilder.SitePath);
#else
            IslandYardSiteDef site = null;
            Assert.Ignore("needs the editor's asset database");
#endif
            Assert.IsNotNull(site, "the keel-up dory's site Def");
            Assert.IsNotNull(site.Prefab, "its prefab");
            Directory.CreateDirectory(output);

            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "never the real save");
            _loaded = true;
            _previousSave = GameServices.Save;
            var save = new PlateSave();
            GameServices.Save = save;
            _stage = new WharfNightStage("StPeters", "KeelUpDoryPlates");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            GameServices.Save = save;

            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock);
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;

            _dory = Object.Instantiate(site.Prefab, new Vector3(site.Position.x, site.Position.y, 0f), Quaternion.identity);
            _dory.name = site.ObjectName;

            var walk = Object.FindAnyObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk);
            var body = walk.GetComponent<Rigidbody2D>();

            yield return _stage.FrameOn(site.Position);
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

            yield return Settle(clock, (clock.DayIndex + 1) * (double)clock.Config.SecondsPerDay + DayHour / 24.0 * clock.Config.SecondsPerDay);
            Vector2 playerAt = site.Position + PlayerFromDory;
            Place(walk, body, playerAt);
            for (int i = 0; i < 3; i++) yield return null;

            var index = new StringBuilder();
            index.AppendLine($"worldSeed={GameServices.Environment?.WorldSeed} nativeReferenceHeight={native} plate={_stage.Width}x{_stage.Height} hour={clock.HourOfDay:0.00}");
            yield return Lens(native, site.Position, cameraZ);
            Write(output, "dory-noon-native", _stage.Capture());
            yield return Lens(native / 4, site.Position + PlayerFromDory * 0.5f, cameraZ);
            Write(output, "dory-noon-4x", _stage.Capture());
            yield return Lens(WideReferenceHeight, WideCentre, cameraZ);
            Write(output, "dory-noon-wide-cottage", _stage.Capture());

            var sr = _dory.GetComponent<SpriteRenderer>();
            index.AppendLine($"{site.Id} '{site.ObjectName}' at {site.Position} prefab order={sr.sortingOrder} sprite={sr.sprite?.name} " +
                             $"bounds={sr.bounds.min}..{sr.bounds.max}");
            index.AppendLine($"player at {(Vector2)walk.transform.position} order={walk.GetComponentInChildren<SpriteRenderer>()?.sortingOrder}");
            index.AppendLine(Overlaps(_dory.transform, walk.transform.root));
            File.WriteAllText(Path.Combine(output, "index.txt"), index.ToString());
            Debug.Log("[KeelUpDoryPlates] " + index);
        }

        /// <summary>The solid colliders the footprint overlaps, the renderers whose drawn box it touches, and the
        /// meadow plants rooted inside her drawn rectangle.</summary>
        static string Overlaps(Transform piece, Transform player)
        {
            Physics2D.SyncTransforms();
            var hits = new SortedSet<string>();
            var found = new List<Collider2D>();
            var filter = new ContactFilter2D { useTriggers = false };
            foreach (Collider2D own in piece.GetComponentsInChildren<Collider2D>())
            {
                found.Clear();
                own.Overlap(filter, found);
                foreach (Collider2D c in found)
                    if (c != null && !c.transform.IsChildOf(piece) && c.transform.root != player) hits.Add(NameOf(c.transform));
            }
            var triggers = new SortedSet<string>();
            var trig = new ContactFilter2D { useTriggers = true };
            foreach (Collider2D own in piece.GetComponentsInChildren<Collider2D>())
            {
                found.Clear();
                own.Overlap(trig, found);
                foreach (Collider2D c in found)
                    if (c != null && c.isTrigger && !c.transform.IsChildOf(piece) && c.transform.root != player) triggers.Add(NameOf(c.transform));
            }
            Bounds mine = piece.GetComponent<SpriteRenderer>().bounds;
            var drawn = new SortedSet<string>();
            foreach (SpriteRenderer other in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (other == null || !other.enabled || other.sprite == null || other.transform.IsChildOf(piece) || other.transform.root == player) continue;
                Bounds b = other.bounds;
                if (b.size.x > 40f || b.size.y > 40f) continue;   // ground sheets and the sea, not things
                if (b.Intersects(mine)) drawn.Add($"{NameOf(other.transform)} (order {other.sortingOrder})");
            }
            int plants = 0;
            Rect rect = Rect.MinMaxRect(mine.min.x, mine.min.y, mine.max.x, mine.min.y + mine.size.y * 0.75f);
            foreach (var field in Object.FindObjectsByType<PlantField>(FindObjectsSortMode.None))
                if (field.Definition != null)
                    foreach (var row in field.Definition.Authored)
                        if (row != null && rect.Contains(row.At)) plants++;
            return "overlapping solid colliders: " + (hits.Count == 0 ? "none" : string.Join(", ", hits)) +
                   "\noverlapping triggers: " + (triggers.Count == 0 ? "none" : string.Join(", ", triggers)) +
                   "\nsprites whose drawn box touches hers: " + (drawn.Count == 0 ? "none" : string.Join(", ", drawn)) +
                   "\nmeadow plants inside her drawn footprint: " + plants;
        }

        static string NameOf(Transform t)
        {
            var parts = new List<string>();
            for (; t != null && parts.Count < 4; t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }

        static void Place(PlayerWalkController walk, Rigidbody2D body, Vector2 at)
        {
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            walk.transform.position = new Vector3(at.x, at.y, walk.transform.position.z);
        }

        /// <summary>Seek, let the world wear the hour, then stop it (the island yard plates' recipe).</summary>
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
            File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        T ReadLens<T>(string property) => (T)_pinnedLens.GetType().GetProperty(property).GetValue(_pinnedLens);
        void WriteLens(string property, object value) => _pinnedLens.GetType().GetProperty(property).SetValue(_pinnedLens, value);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_loaded) yield break;
            if (_dory != null) Object.Destroy(_dory);
            _dory = null;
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
