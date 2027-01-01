#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The film and the numbers for how plants give way, in the real St Peters with real keys. It writes only where
    /// HH_PLANTS_OUTPUT names a folder. It reads nothing newer than the field itself, so the same file films the
    /// game as it was before.
    /// </summary>
    public class ZzPlantGiveFilm
    {
        static readonly string Output = System.Environment.GetEnvironmentVariable("HH_PLANTS_OUTPUT");
        WharfNightStage _stage;
        Keyboard _keyboard;
        InputSettings _original, _temporary;
        ControlSwitcher _switcher;
        PlantField _field;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureFramerate = 0; Time.timeScale = 1f;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_original != null) InputSystem.settings = _original;
            if (_temporary != null) Object.Destroy(_temporary);
            HudScreen.Reset();
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        IEnumerator Open()
        {
            if (string.IsNullOrEmpty(Output) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("needs HH_PLANTS_OUTPUT and a graphics device");
            Directory.CreateDirectory(Output);
            _stage = new WharfNightStage("StPeters", "PlantGive");
            yield return _stage.Load();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            GameServices.OpeningCinematicRunning = false;
            ShellFlow.Reset(); TitleScreen.CloseIfOpen(); InteractionGate.Reset();
            GameServices.Clock.IsPaused = GameServices.Clock.IsHeld = false;
            GameServices.Clock.TimeScale = 0;
            _original = InputSystem.settings;
            _temporary = Object.Instantiate(_original);
            _temporary.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _temporary.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _temporary;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(_keyboard);
            _switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            GameServices.Clock.SeekTo((P1Summer() + 0.5) * GameServices.Config.SecondsPerDay);
            yield return Frames(60);
            _field = Object.FindFirstObjectByType<PlantField>();
            _field.RefreshAppearance();
        }

        static int P1Summer() => HiddenHarbours.Tests.Support.PlateCalendar.ElapsedDay(GameServices.Config, Season.HighSummer, 5);
        static IEnumerator Frames(int n) { while (n-- > 0) yield return null; }
        void Hold(params Key[] held) { _keyboard.MakeCurrent(); InputSystem.QueueStateEvent(_keyboard, new KeyboardState(held)); }
        IEnumerator Keys(int frames, params Key[] held) { Hold(held); yield return Frames(frames); }

        List<Vector2> Of(string key, bool patch) => _field.Placements()
            .Where(p => p.species.SpeciesKey == key && (p.group != null && p.group.Role == PlantRole.Patch) == patch && (patch || p.stage == 0))
            .Select(p => p.root).ToList();

        /// <summary>The place where a run east goes through most of these and meets nothing solid.</summary>
        static Vector2 Run(List<Vector2> roots, float before, float after, float rise, List<Vector2> dull, List<Vector2> bushes, float clear, bool open = false)
        {
            Vector2 best = Vector2.zero; float bestScore = float.MinValue;
            var filter = new ContactFilter2D { useTriggers = false };
            var hits = new List<RaycastHit2D>();
            foreach (var root in roots)
            {
                Vector2 line = root + Vector2.up * rise, from = line + Vector2.left * before;
                if (Trees().Any(t => t.x > from.x - 2f && t.x < line.x + after + 2f && Mathf.Abs(t.y - line.y) < 2f)) continue;
                if (Physics2D.CircleCast(from, 0.9f, Vector2.right, filter, hits, before + after) > 0) continue;
                if (Physics2D.OverlapCircle(line + Vector2.down * 2.5f, 2f, filter, new List<Collider2D>()) > 0) continue;
                if (bushes.Any(b => b.x > from.x - 1.5f && b.x < line.x + after + 1.5f && Mathf.Abs(b.y + .3f - line.y) < clear)) continue;
                float score = roots.Count(r => Mathf.Abs(r.y + rise - line.y) < 0.5f && r.x > from.x && r.x < line.x + after * 0.6f);
                score -= 0.4f * dull.Count(r => r.x > from.x - 1 && r.x < line.x + after && r.y < line.y && r.y > line.y - 3f);
                if (open) score -= 1.5f * Trees().Count(t => t.x > from.x - 3f && t.x < line.x + after + 3f && t.y < line.y && t.y > line.y - 9f);
                if (score > bestScore) { bestScore = score; best = line; }
            }
            Assert.That(bestScore, Is.GreaterThan(float.MinValue), "no open run");
            return best;
        }

        static List<Vector2> s_trees;
        static List<Vector2> Trees() => s_trees ??= Object.FindObjectsByType<TreeTrunkAnchor>(FindObjectsSortMode.InstanceID).Select(t => (Vector2)t.transform.position).OrderBy(t => t.x).ToList();

        /// <summary>A tree with open ground west of it and as few plants as may be.</summary>
        static Vector2 LoneTree(List<Vector2> bushes)
        {
            var filter = new ContactFilter2D { useTriggers = false }; var hits = new List<RaycastHit2D>();
            return Trees().Where(t => Physics2D.CircleCast(t + Vector2.left * 8f, 1.1f, Vector2.right, filter, hits, 6.3f) == 0 &&
                    Physics2D.CircleCast(t + new Vector2(-8f, .7f), 1.1f, Vector2.right, filter, hits, 6.3f) == 0 && t.y > 5f &&
                    !Trees().Any(o => o != t && o.x > t.x - 9f && o.x < t.x + 4f && o.y > t.y - 5f && o.y < t.y + 2f))
                .OrderBy(t => 10 * Physics2D.OverlapAreaAll(t + new Vector2(-13f, -11f), t + new Vector2(8f, 5f)).Count(c => !c.isTrigger && c.bounds.size.x > 2.5f)
                    + 3 * Trees().Count(o => o != t && Mathf.Abs(o.x - t.x + 3f) < 7f && o.y < t.y && o.y > t.y - 10f) + bushes.Count(b => b.x > t.x - 9f && b.x < t.x + 1f && Mathf.Abs(b.y - t.y) < 2f)).First();
        }

        void Put(Transform who, Vector2 at, float compass)
        {
            var body = who.GetComponent<Rigidbody2D>();
            who.SetPositionAndRotation(new Vector3(at.x, at.y, who.position.z), Quaternion.Euler(0, 0, -compass));
            if (body != null) { body.position = at; body.rotation = -compass; body.linearVelocity = Vector2.zero; body.angularVelocity = 0; }
            Physics2D.SyncTransforms();
        }

        IEnumerator GetOn(string name)
        {
            var machine = GameObject.Find(name).GetComponent<VehicleController>();
            var door = machine.GetComponent<VehicleDoor>();
            for (int i = 0; i < 30 && _switcher.Mode != ControlMode.Driving; i++)
            {
                Put(GameServices.PlayerTransform, door.DoorWorldPosition, 0);
                yield return Keys(3); yield return Keys(3, Key.E); yield return Keys(8);
            }
            Assert.AreEqual(ControlMode.Driving, _switcher.Mode, name);
            _machine = machine;
        }
        VehicleController _machine;

        IEnumerator GetOff()
        {
            yield return Keys(80, Key.Space); yield return Keys(3, Key.E); yield return Keys(6);
            Assert.AreEqual(ControlMode.OnFoot, _switcher.Mode);
            _machine = null;
        }

        IEnumerator Shoot(string name, Vector2 at, float before, int frames, params Key[] held)
        {
            bool riding = _machine != null;
            if (riding) { yield return Keys(80, Key.Space); Put(_machine.transform, at + Vector2.left * before, 90); yield return Keys(60, Key.Space); }
            else { Put(GameServices.PlayerTransform, at + Vector2.left * before, 0); yield return Keys(60); }
            Hold();
            string folder = Path.Combine(Output, name); Directory.CreateDirectory(folder);
            Camera camera = Camera.main; var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            HudScreen.Override(new Vector2Int(1280, 720));
            camera.targetTexture = target; Time.captureFramerate = 25;
            yield return Frames(12);
            try
            {
                for (int i = 0; i < frames; i++)
                {
                    Hold(i < 6 ? new Key[0] : held);
                    yield return null;
                    RenderTexture.active = target; image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(folder, $"{i:0000}.jpg"), image.EncodeToJPG(93));
                }
            }
            finally
            {
                camera.targetTexture = null; Time.captureFramerate = 50; Hold();
                Object.Destroy(target); Object.Destroy(image);
            }
            Vector2 end = riding ? _machine.transform.position : GameServices.PlayerTransform.position;
            foreach (var c in Physics2D.OverlapCircleAll(end, 1.2f))
                if (!c.isTrigger) Log($"  near the end: {c.name} {c.GetType().Name} {c.bounds.min} to {c.bounds.max}");
            Log($"{name}: from {at + Vector2.left * before} to {(riding ? _machine.transform.position : GameServices.PlayerTransform.position)}");
        }

        static void Log(string text) { Debug.Log("[PlantFilm] " + text); File.AppendAllText(Path.Combine(Output, "log.txt"), text + "\n"); }

        [UnityTest, Timeout(1500000)]
        public IEnumerator Film()
        {
            yield return Open();
            Time.captureFramerate = 50;
            s_trees = null;
            var bushes = new[] { "WildRose", "Raspberry", "Bayberry", "BeakedHazelnut", "PussyWillow", "RedElderberry", "RedOsierDogwood", "Serviceberry", "SpeckledAlder", "StaghornSumac", "WildRaisin", "WinterberryHolly" }.SelectMany(k => Of(k, true).Concat(Of(k, false))).ToList();
            Vector2 lupins = Run(Of("Lupin", true), 5f, 6f, .3f, bushes, bushes, .9f), ferns = Run(Of("OstrichFern", true).Concat(Of("Bracken", true)).ToList(), 6f, 8f, .3f, bushes, bushes, .9f, true);
            // Straight through the middle of a rose bush.
            Vector2 rose = Run(Of("WildRose", true), 6f, 5f, .35f, new List<Vector2>(), new List<Vector2>(), 0f);
            Vector2 tree = LoneTree(bushes);
            yield return Shoot("1-walk-lupins", lupins, 4f, 90, Key.D);
            yield return Shoot("2-run-lupins", lupins, 5f, 65, Key.D, Key.LeftShift);
            yield return Shoot("3-walk-rose", rose, 3f, 95, Key.D);
            yield return Shoot("4-run-rose", rose, 4f, 65, Key.D, Key.LeftShift);
            yield return Shoot("8-walk-tree", tree + Vector2.up * .1f, 2f, 80, Key.D);
            yield return GetOn(StPetersMachines.QuadName);
            yield return Shoot("5-quad-ferns", ferns, 6f, 75, Key.W);
            yield return Shoot("6-quad-rose", rose, 6f, 80, Key.W);
            yield return Shoot("7-quad-tree", tree, 7f, 110, Key.W);
            yield return GetOff();
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator Numbers()
        {
            yield return Open();
            foreach (var row in _field.Placements().GroupBy(p => (p.species.SpeciesKey, p.group != null ? p.group.Role.ToString() : "single")).OrderByDescending(g => g.Count()))
                Log($"count {row.Key.SpeciesKey} {row.Key.Item2} {row.Count()}");
            Log($"plants {_field.PlantCount} chunks {_field.ChunkCount}");
            var off = typeof(PlantField).Assembly.GetType("HiddenHarbours.Art.PlantGiveRunner")?.GetProperty("Off");
            Vector2 lupins = Run(Of("Lupin", true), 5f, 6f, .3f, new List<Vector2>(), new List<Vector2>(), 0f);
            foreach (var (name, at) in new[] { ("heath", lupins), ("village", new Vector2(6f, 24f)) })
            {
                Put(GameServices.PlayerTransform, at, 0);
                yield return Frames(120);
                for (int round = 0; round < 8; round++)
                {
                    bool without = round % 2 == 1; off?.SetValue(null, without);
                    yield return Frames(30);
                    yield return Measure($"{name} {(off == null ? "as it was" : without ? "off" : "on")}", at);
                }
                off?.SetValue(null, false);
                yield return Pictures(name, off);
            }
        }

        /// <summary>The heath alone, many pictures; and the same still moment with and without the plants near drawn apart.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator Heath()
        {
            yield return Open();
            var off = typeof(PlantField).Assembly.GetType("HiddenHarbours.Art.PlantGiveRunner")?.GetProperty("Off");
            Vector2 lupins = Run(Of("Lupin", true), 5f, 6f, .3f, new List<Vector2>(), new List<Vector2>(), 0f);
            Put(GameServices.PlayerTransform, lupins, 0);
            yield return Frames(120);
            yield return Pictures("heath", off, 200);
            if (off == null) yield break;
            Put(GameServices.PlayerTransform, lupins + Vector2.left * 5f, 0);
            yield return Frames(300);
            Time.timeScale = 0f;
            foreach (bool without in new[] { false, true, false })
            {
                off.SetValue(null, without); yield return Frames(4);
                Still(without ? "still-off" : "still-on");
            }
            Time.timeScale = 1f;
        }

        /// <summary>Two of the scene's own hazelnuts and a meadowsweet, in the shade and in the open: at rest with and without the lean
        /// (the same still moment), and while he goes through.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator SceneBushesPicture()
        {
            yield return Open();
            PlantGiveDef give = _field.Give; string[] kinds = give.SceneBushes;
            var trees = _field.Trunks.Select(c => (Vector2)c.transform.position).ToList();
            float Shade(SpriteRenderer b) => trees.Count(t => ((Vector2)b.transform.position - t).magnitude < 6f);
            var nuts = _field.SceneBushes.Where(b => b.name.StartsWith("BeakedHazelnut_")).OrderBy(Shade).ToList();
            // In the shade, but with no crown hanging before it.
            var shaded = nuts.Last(b => !trees.Any(t => Mathf.Abs(t.x - b.transform.position.x) < 2.5f && t.y < b.transform.position.y && b.transform.position.y - t.y < 7f));
            var shots = new (string name, Vector2 at)[] { ("open", nuts[0].transform.position), ("shade", shaded.transform.position),
                ("meadowsweet", _field.SceneBushes.First(b => b.name.StartsWith("Meadowsweet_")).transform.position) };
            try
            {
                foreach (var (name, at) in shots)
                {
                    Put(GameServices.PlayerTransform, at + new Vector2(-1.5f, -.1f), 0); yield return Frames(400);
                    Time.timeScale = 0f; yield return Frames(3); Still(name + "-rest-with");
                    give.SceneBushes = new string[0]; _field.Rebuild(); yield return Frames(4); Still(name + "-rest-before");
                    give.SceneBushes = kinds; _field.Rebuild(); Time.timeScale = 1f; yield return Frames(20);
                    Hold(Key.D);
                    for (int i = 0; i < 12; i++) { yield return new WaitForSeconds(.1f); Still(name + "-through-" + i.ToString("00")); }
                    Hold(); yield return Frames(30);
                }
            }
            finally { Time.timeScale = 1f; give.SceneBushes = kinds; }
        }

        void Still(string name)
        {
            Camera camera = Camera.main; var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null; camera.targetTexture = null;
            string path = Path.Combine(Output, name + ".png"); if (File.Exists(path)) path = Path.Combine(Output, name + "-again.png");
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.Destroy(target); Object.Destroy(image);
        }

        // The whole cost of a picture, drawing card included: render and read one pixel back, over and over.
        IEnumerator Pictures(string name, System.Reflection.PropertyInfo off, int rounds = 40)
        {
            Camera camera = Camera.main; var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            var took = new[] { new List<double>(), new List<double>() };
            for (int i = 0; i < rounds; i++)
            {
                int without = off != null && i % 2 == 1 ? 1 : 0; off?.SetValue(null, without == 1);
                for (int k = 0; k < 6; k++) { Hold(k < 3 ? Key.D : Key.A); yield return null; }
                for (int k = 0; k < 12; k++)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    camera.Render(); RenderTexture.active = target; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null;
                    if (k > 1) took[without].Add(watch.Elapsed.TotalMilliseconds);
                }
            }
            off?.SetValue(null, false); Hold(); camera.targetTexture = null;
            Object.Destroy(target); Object.Destroy(pixel);
            for (int w = 0; w < 2; w++)
                if (took[w].Count > 0) { took[w].Sort(); Log($"{name} picture {(off == null ? "as it was" : w == 1 ? "off" : "on")}: {took[w][took[w].Count / 4]:0.000}/{took[w][took[w].Count / 2]:0.000} ms (quarter/middle)"); }
        }

        IEnumerator Measure(string name, Vector2 at)
        {
            var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 400);
            var render = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread", 400);
            var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 400);
            var give = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "PlantGive", 400);
            var gpu = new List<double>(); var timing = new FrameTiming[1];
            // Pacing to and fro through the patch, so the work is done and not only stood in.
            for (int i = 0; i < 360; i++)
            {
                Hold(i / 60 % 2 == 0 ? Key.D : Key.A);
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) gpu.Add(timing[0].gpuFrameTime);
            }
            Hold();
            string Mid(ProfilerRecorder r, double unit)
            {
                if (!r.Valid || r.Count == 0) return "-";
                var v = new List<ProfilerRecorderSample>(); r.CopyTo(v); var s = v.Select(x => x.Value / unit).OrderBy(x => x).ToList();
                return $"{s[s.Count / 2]:0.000}/{s[(int)(s.Count * .95)]:0.000}";
            }
            gpu.Sort();
            Log($"{name}: main {Mid(main, 1e6)} render {Mid(render, 1e6)} gpu {(gpu.Count > 0 ? gpu[gpu.Count / 2].ToString("0.000") : "-")} give {Mid(give, 1e6)} ms (middle/95 %), draws {Mid(draws, 1)}");
            main.Dispose(); render.Dispose(); draws.Dispose(); give.Dispose();
        }
    }
}
#endif
