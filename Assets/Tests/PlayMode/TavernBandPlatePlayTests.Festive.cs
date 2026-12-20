using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using System.IO;
using System.Reflection;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class TavernBandPlatePlayTests
    {
        // Hold the night, lens, weather and scene constant. Alternate complete frames,
        // including camera rendering. Exclude the switch itself and five settle frames.
        IEnumerator MeasureStreet(string output)
        {
            var driver = Object.FindFirstObjectByType<FestiveLights>();
            Assert.IsNotNull(driver);
            var roots = new List<GameObject>();
            foreach (var group in Object.FindObjectsByType<UnityEngine.Rendering.SortingGroup>())
                if (group.name.StartsWith("Midwinter ", StringComparison.Ordinal) && group.gameObject.activeInHierarchy)
                    roots.Add(group.gameObject);
            Assert.Greater(roots.Count, 5);
            var sample = (Action)Delegate.CreateDelegate(typeof(Action), driver, typeof(FestiveLights).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic));
            for (int i = 0; i < 16; ++i) sample();

            var timer = new System.Diagnostics.Stopwatch();
            timer.Start();

            const int repeats = 1024;
            for (int i = 0; i < repeats; ++i) sample();

            timer.Stop();
            var stats = new StringBuilder();
            stats.AppendLine($"updates={repeats} msPerUpdate={timer.Elapsed.TotalMilliseconds / repeats:F6}");
            const int blocks = 16, frames = 36;
            var off = new List<double>();
            var on = new List<double>();
            var times = new double[frames];
            for (int block = 0; block < blocks; ++block)
            {
                bool active = block % 2 != 0;
                driver.enabled = active;
                foreach (var root in roots) root.SetActive(active);
                for (int i = 0; i < 5; ++i) yield return null;
                for (int i = 0; i < frames; ++i)
                {
                    timer.Restart();
                    yield return null;
                    times[i] = timer.Elapsed.TotalMilliseconds;
                }
                (active ? on : off).AddRange(times);
                Array.Sort(times);
                stats.AppendLine($"block={block} enabled={active} n={frames} medianMs={times[frames/2]:F4}");
            }
            off.Sort();
            on.Sort();
            int mid = on.Count/2;
            stats.AppendLine($"off={off[mid]:F4} on={on[mid]:F4} deltaMs={on[mid]-off[mid]:F4}");
            File.WriteAllText(Path.Combine(output, "cost.txt"), stats.ToString());
            Assert.That(() => { GC.KeepAlive(new object[64]); }, Is.AllocatingGCMemory(), "GC.Alloc control");
            Assert.That(() => { for (int i = 0; i < repeats; ++i) sample(); },
                Is.Not.AllocatingGCMemory(), "steady festive updates");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator FestiveStreet()
        {
            string output = System.Environment.GetEnvironmentVariable("HH_FESTIVE_PLATES");
            if (string.IsNullOrEmpty(output)) Assert.Ignore("Opt-in festive camera run");
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "FestiveStreet", 540);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock);
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            _previousMusic = MusicClocks.Current;
            MusicClocks.Current = Elsewhere;

            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
            Vector2 ground = tavern.transform.position;
            Time.timeScale = 1f;
            yield return _stage.FrameOn(ground);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow);
            follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;

            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand inside");
            var body = player.GetComponent<Rigidbody2D>();
            var report = new StringBuilder();
            _lens.enabled = false;
            var cam = _stage.Camera;

            var outside = new Vector2(60, 30);
            double day = HiddenHarbours.Tests.Support.PlateCalendar.ElapsedDay(clock.Config, Season.HardWinter, 14);

            IEnumerator View(string label, Vector2 centre, Vector2 feet, float hour, int scale)
            {
                if (body != null) body.position = feet;
                player.position = feet;
                cam.orthographicSize = 270f / scale;
                cam.transform.position = new Vector3(centre.x, centre.y, cam.transform.position.z);
                clock.SeekTo((day + hour / 24d) * clock.Config.SecondsPerDay);
                Time.timeScale = 1;
                yield return new WaitForSecondsRealtime(1.5f);
                MusicClocks.Current = Elsewhere;
                Time.timeScale = 0;
                TickLight();
                for (int i = 0; i < 5; i++) yield return null;
                if (System.Environment.GetEnvironmentVariable("HH_FESTIVE_TIMING_ONLY") == "1") yield break;
                var tex = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                tex.LoadRawTextureData(_stage.Capture());
                if (scale > 32) AssertFigurePixelTargetApplied(label);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(output, label + "-after.png"), tex.EncodeToPNG());
                if (label == "street-evening" || label == "village" || label == "late")
                {
                    var hidden = new List<GameObject>();
                    foreach (var g in Object.FindObjectsByType<UnityEngine.Rendering.SortingGroup>())
                        if (g.name.StartsWith("Midwinter ", StringComparison.Ordinal))
                            hidden.Add(g.gameObject);
                    var lightRig = Object.FindFirstObjectByType<FestiveLights>();
                    lightRig.enabled = false;
                    foreach (var g in hidden) g.SetActive(false);
                    for (int i = 0; i < 4; i++) yield return null;
                    tex.LoadRawTextureData(_stage.Capture());
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(output, label + "-before.png"), tex.EncodeToPNG());
                    foreach (var g in hidden) g.SetActive(true);
                    lightRig.enabled = true;
                }
                Object.DestroyImmediate(tex);
                report.AppendLine($"{label} {cam.transform.position:F3} {cam.orthographicSize} {cam.aspect} player {player.position:F3}");
                if (label.StartsWith("tree-"))
                {
                    var fir = tavern.transform.Find("Midwinter tree");
                    Assert.IsTrue(fir && fir.gameObject.activeInHierarchy);
                    int order = fir.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder;
                    int walker = FestiveLights.FootOrder(player.position.y);
                    Assert.That(label == "tree-front" ? walker > order : walker < order);
                }
                File.WriteAllText(Path.Combine(output, "after.txt"), report.ToString());
            }

            // Start view: at the same held instant the summer driver must be a pixel no-op.
            var driver = Object.FindFirstObjectByType<FestiveLights>();
            Assert.IsNotNull(driver);
            clock.SeekTo(clock.Config.StartHour * clock.Config.SecondsPerDay / 24d);
            Time.timeScale = 0;
            cam.transform.position = new Vector3(player.position.x, player.position.y, cam.transform.position.z);
            for (int i = 0; i < 5; ++i) yield return null;
            Assert.IsFalse(GameServices.Festive);
            Assert.IsNull(tavern.transform.Find("Midwinter shell"));
            driver.enabled = false;
            var bare = _stage.Capture();
            driver.enabled = true;
            var summer = _stage.Capture();
            bool summerSame = System.Linq.Enumerable.SequenceEqual(bare, summer);

            if (System.Environment.GetEnvironmentVariable("HH_FESTIVE_TIMING_ONLY") == "1")
            {
                yield return View("timing", ground + Vector2.up, outside, 22, 32);
                yield return MeasureStreet(output);
                Assert.IsTrue(summerSame, "Summer start pixels changed");
                yield break;
            }
            yield return View("band", ground + Vector2.up, ground + PlayerStands, 22, 32);
            yield return View("street-dusk", ground + Vector2.up, outside, 20.4f, 32);
            yield return View("street-day", ground + Vector2.up, outside, 13, 32);
            yield return View("tree-front", ground + Vector2.up, ground + new Vector2(-1.5f,-2.64f), 22, 32);
            yield return View("tree-behind", ground + Vector2.up, ground + new Vector2(-1.5f,-1.85f), 22, 32);
            yield return View("village", new Vector2(4,23), outside, 21.6f, 10);
            yield return View("green", new Vector2(3, 6), outside, 13, 32);
            foreach (string key in new[] {"generalStore","redSaltbox","whiteFarmhouse","harbourGable","sageCottage","creamSaltbox","whiteGable","basil_house"})
            {
                var b = GameObject.Find(key)?.GetComponent<BuildingInterior>();
                if (!b) continue;
                Vector2 at = b.transform.position;
                yield return View(key, at + Vector2.up, outside, 21.5f, 32);
                var foot = Vector2.Lerp(b.Footprint.Centre, b.DoorWorld, .45f);
                if (key == "generalStore" || key == "redSaltbox" || key == "sageCottage" || key == "whiteFarmhouse")
                    yield return View(key + "-room", at + Vector2.up, foot, 16, 32);
            }
            var boat = GameObject.Find("Moored_owner.landry_monique");
            if (boat)
            {
                yield return View("mooring", (Vector2)boat.transform.position + Vector2.up, outside, 22, 64);
            }
            yield return View("wharf", new Vector2(214,-7), outside, 22, 20);
            yield return View("late", ground + Vector2.up, outside, 1, 32);
            Assert.IsFalse(tavern.transform.Find("Midwinter shell/Festive Emit Decal").GetComponent<SpriteRenderer>().enabled);
            yield return View("street-evening", ground + Vector2.up, outside, 21.5f, 32);
            yield return View("street-night", ground + Vector2.up, outside, 22, 32);
            Assert.IsTrue(tavern.transform.Find("Midwinter shell/Festive Emit Decal").GetComponent<SpriteRenderer>().enabled);
            yield return MeasureStreet(output);
            Assert.IsTrue(summerSame, "Summer start pixels changed");
        }
    }
}
