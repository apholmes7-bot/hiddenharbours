using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using SwimPose = HiddenHarbours.Player.SwimPose;

namespace HiddenHarbours.Tests.PlayMode
{
    public class LandAnimalPlateTests
    {
        WharfNightStage _stage;
        GameClock _clock;
        LandAnimalHost _host;
        PlayerWalkController _player;
        Behaviour _lens;
        string _root;
        LandSpeciesDef _fox;
        bool _original;
        int _oldSeed;
        ISaveService _previous;

        IEnumerator Open(string variable)
        {
            WharfNightStage.RequireAGraphicsDevice();
            _root = System.Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrEmpty(_root)) Assert.Ignore("Set " + variable + " for the island plates.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath);
            _previous = GameServices.Save;
            GameServices.Save = new LandAnimalIslandTests.ArrivedSave();
            _stage = new WharfNightStage("StPeters", "LandAnimals", 1080);
            yield return _stage.Load();
            GameServices.Save = new LandAnimalIslandTests.ArrivedSave();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>()) opening.enabled = false;
            _clock = Object.FindAnyObjectByType<GameClock>();
            GameServices.Clock = _clock;
            GameServices.Config = _clock.Config;
            _clock.IsPaused = true;
            _clock.IsHeld = false;
            _host = Object.FindAnyObjectByType<LandAnimalHost>();
            Assert.IsNotNull(_host);
            _player = Object.FindAnyObjectByType<PlayerWalkController>();
            Assert.IsNotNull(_player);
            _player.enabled = true;
            _fox = Resources.Load<LandAnimalLibrary>("LandAnimals").Places[0].Species;
            _original = _fox.LeaveAfterPathAlert;
            _oldSeed = GameServices.Environment.WorldSeed;
            _clock.SeekTo(600);
            var camera = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            camera.aspect = 16f / 9;
            yield return _stage.FrameOn(new Vector2(60, 47.83f));
            Object.FindAnyObjectByType<CameraFollow>().enabled = false;
            _lens = (Behaviour)_stage.Camera.GetComponent("PixelPerfectCamera");
            _lens.enabled = true;
            if (_player.TryGetComponent<IsoCharacterSprite>(out var skin)) skin.HoldSpeed(0);
        }

        // The plants and the snow change with the calendar's own events, and a seek raises none.
        IEnumerator Settle(int seed, double t, Vector2 at)
        {
            typeof(EnvironmentService).GetField("_worldSeed", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(GameServices.Environment, seed);
            _clock.SeekTo(t);
            TreeSeasonBridge.ApplyAll();
            FoliageSnowBridge.PublishFromClock();
            // He comes from the sea of Elsewhere and only learns in moving time that he stands on land again.
            _player.transform.position = at;
            Time.timeScale = 1;
            for (int i = 0; i < 60; i++) yield return null;
            Time.timeScale = 0;
            for (int i = 0; i < 3; i++) yield return null;
        }

        // How much of a standing animal the plants leave to be seen, in tenths, every half metre.
        [UnityTest, Timeout(1800000)]
        public IEnumerator SightLines()
        {
            yield return Open("LAND_COVER");
            Directory.CreateDirectory(_root);
            _host.enabled = false;
            _lens.enabled = false;
            _player.transform.position = new Vector3(200, 190);
            yield return Settle(6, 600, Elsewhere);
            var library = Resources.Load<LandAnimalLibrary>("LandAnimals");
            var hare = library.Places[1].Species;
            Sprite fox = _fox.Cells[2 * _fox.Habits.columns], feed = hare.Cells[2 * hare.Habits.columns + hare.Habits.Clip("feed").firstColumn],
                upright = hare.Cells[2 * hare.Habits.columns + hare.Habits.Clip("upright").firstColumn];
            const int side = 384, near = 48;
            var cam = _stage.Camera;
            var plate = cam.targetTexture;
            var target = new RenderTexture(side, side, 24, RenderTextureFormat.ARGB32);
            var read = new Texture2D(near * 2, near * 2, TextureFormat.RGBA32, false);
            var probe = _stage.Track(new GameObject("Sight line")).AddComponent<SpriteRenderer>();
            Color32[] Shot(int x, int y)
            {
                cam.Render();
                RenderTexture.active = target;
                read.ReadPixels(new Rect(x - near, y - near, near * 2, near * 2), 0, 0);
                RenderTexture.active = null;
                return read.GetPixels32();
            }
            static int Differ(Color32[] a, Color32[] b)
            {
                int n = 0;
                for (int i = 0; i < a.Length; i++)
                    if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b) n++;
                return n;
            }
            foreach (var (name, sprite, area) in new[]
            {
                ("fox", fox, new Rect(28, 45, 60, 27)), ("den-west", library.DenBySeason[1], new Rect(31, 67, 6, 5)),
                ("den-east", library.DenBySeason[1], new Rect(71, 65, 9, 7)),
                ("north-feed", feed, new Rect(92, 12, 26, 34)), ("north-upright", upright, new Rect(92, 12, 26, 34)),
                ("east-feed", feed, new Rect(93, -52, 30, 13)), ("south-feed", feed, new Rect(17, -45, 29, 27))
            })
            {
                int columns = (int)(area.width * 2), rows = (int)(area.height * 2);
                var seen = new char[rows, columns];
                cam.targetTexture = target;
                cam.aspect = 1;
                cam.orthographicSize = side / 64f;
                probe.sprite = sprite;
                const int tile = 16;
                for (int top = 0; top < rows; top += tile)
                for (int left = 0; left < columns; left += tile)
                {
                    var centre = area.min + new Vector2(left + tile / 2, top + tile / 2) / 2;
                    cam.transform.position = new Vector3(centre.x, centre.y, cam.transform.position.z);
                    for (int i = 0; i < 2; i++) yield return null;
                    for (int y = top; y < Math.Min(rows, top + tile); y++)
                    for (int x = left; x < Math.Min(columns, left + tile); x++)
                    {
                        Vector2 at = area.min + new Vector2(x, y) / 2;
                        int px = side / 2 + (int)((at.x - centre.x) * 32), py = side / 2 + 12 + (int)((at.y - centre.y) * 32);
                        probe.enabled = false;
                        var empty = Shot(px, py);
                        probe.enabled = true;
                        probe.transform.position = at;
                        probe.sortingOrder = SortingBands.DecorCeiling + 1;
                        int whole = Differ(empty, Shot(px, py));
                        probe.sortingOrder = Mathf.RoundToInt(SortingBands.DecorBase - at.y * SortingBands.OrdersPerMetre);
                        int part = Differ(empty, Shot(px, py));
                        seen[y, x] = (char)('0' + Math.Min(9, whole == 0 ? 0 : part * 10 / whole));
                    }
                }
                probe.enabled = false;
                var text = new System.Text.StringBuilder($"{name} x from {area.xMin} y down from {area.yMin + (rows - 1) / 2f}\n");
                for (int y = rows - 1; y >= 0; y--)
                {
                    text.Append($"{area.yMin + y / 2f,6:F1} ");
                    for (int x = 0; x < columns; x++) text.Append(seen[y, x]);
                    text.Append('\n');
                }
                File.WriteAllText(Path.Combine(_root, name + ".txt"), text.ToString());
                if (!name.EndsWith("upright") && !name.StartsWith("den"))
                {
                    int w = (int)(area.width * 32), h = (int)(area.height * 32);
                    var wide = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                    cam.targetTexture = wide;
                    cam.aspect = area.width / area.height;
                    cam.orthographicSize = area.height / 2;
                    cam.transform.position = new Vector3(area.center.x, area.center.y, cam.transform.position.z);
                    for (int i = 0; i < 4; i++) yield return null;
                    cam.Render();
                    RenderTexture.active = wide;
                    var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
                    picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(_root, name + ".png"), picture.EncodeToPNG());
                    Object.DestroyImmediate(picture);
                    cam.targetTexture = target;
                    Object.DestroyImmediate(wide);
                }
            }
            cam.targetTexture = plate;
            Object.DestroyImmediate(read);
            Object.DestroyImmediate(target);
        }

        static readonly Vector2 Elsewhere = new(200, 190);

        [UnityTest, Timeout(1800000)]
        public IEnumerator BarrenAndWoods()
        {
            yield return Open("LAND_PROOF");
            Directory.CreateDirectory(Path.Combine(_root, "stills"));
            File.WriteAllText(Path.Combine(_root, "shots.txt"), "seed " + _oldSeed + "\n");
            var barren = LandAnimalIslandTests.PathOf("BarrenPath");
            var missing = new System.Collections.Generic.List<string>();
            var still = new[] { "stand", "listen", "sit", "alert" };
            foreach (var (name, hour, states) in new[]
            {
                ("Barren-0800", 8, still), ("Barren-0900", 9, still),
                ("Barren-1800", 18, new[] { "trot", "walk" }), ("Barren-2030", 20.5, new[] { "pounce" })
            })
            {
                var shot = Find(0, 2, hour, 0, states, barren, 8.5f, 8, 4.6f);
                if (shot.t < 0) { missing.Add(name); continue; }
                yield return Settle(_oldSeed, shot.t, shot.stand);
                foreach (bool wide in new[] { false, true })
                    yield return Pair(name + (wide ? "-wide" : ""), shot.t, shot.stand, shot.stand, wide);
            }
            foreach (var (name, hour) in new[] { ("Pounce", 8.0), ("Pounce-dusk", 18.5) })
            {
                var pounce = Find(0, 2, hour, 0, new[] { "pounce" }, barren, 8.5f, 8, 4.6f);
                if (pounce.t < 0) { missing.Add(name); continue; }
                yield return Settle(_oldSeed, pounce.t, pounce.stand);
                for (int i = 0; i < 12; i++)
                    yield return Pair(name + "-" + i.ToString("D2"), pounce.t - .4 + i * .1, pounce.stand, pounce.stand, false);
            }

            var walk = LandAnimalIslandTests.PathOf("GinnysWoodshedWalk");
            var sitting = new[] { "upright", "feed", "stand", "alert", "wash", "hop" };
            foreach (var (name, hour, far) in new[] { ("Ginny-walk", 17.9, 8f), ("Ginny-walk-wide", 7.7, 16f) })
            {
                var ginny = Find(2, 4, hour, 0, new[] { "upright", "feed" }, walk, far, 14, 7);
                // Without the wheel out, the woodshed walk may never show one: shots.txt says so.
                if (ginny.t < 0) { if (far > 8) missing.Add(name); continue; }
                yield return Settle(_oldSeed, ginny.t, ginny.stand);
                yield return Pair(name, ginny.t, ginny.stand, ginny.stand, far > 8);
            }
            double winter = Snow();
            foreach (var (name, first) in new[] { ("North-wood", 2), ("East-wood", 4) })
            foreach (bool snow in new[] { false, true })
            {
                var hare = Find(first, first + 2, 7.7, snow ? (int)winter : 0, sitting, null, 0, 0, 0);
                if (hare.t < 0) { missing.Add(name); continue; }
                yield return Settle(_oldSeed, hare.t, hare.stand);
                yield return Pair(name + (snow ? "-winter" : ""), hare.t, hare.stand, hare.stand + Vector2.up * 3, false);
            }
            foreach (bool snow in new[] { false, true })
            {
                double t = ((snow ? winter : 0) + 8 / 24.0) * GameServices.SecondsPerDay;
                yield return Settle(_oldSeed, t, Elsewhere);
                var mouths = Resources.Load<LandAnimalLibrary>("LandAnimals").Places[0].Mouths;
                for (int i = 0; i < mouths.Length; i++)
                    yield return Pair((i == 0 ? "West" : "East") + "-den-" + (snow ? "winter" : "summer"), t, Elsewhere, mouths[i], false);
            }
            yield return Timing(barren);
            if (System.Environment.GetEnvironmentVariable("LAND_STILLS_ONLY") == "1") yield break;
            // The walk on which the two rules part: the kit sends him off, ours lets him stay.
            var route = barren;
            var pass = Rehearse(route, "path");
            if (!pass.found) pass = Rehearse(route = Enumerable.Reverse(barren).ToArray(), "path");
            if (!pass.found) missing.Add("the two rules apart");
            else
            {
                yield return Settle(_oldSeed, pass.t, Route("path", route, pass.from, pass.fox, 0));
                yield return Film("kit", pass, route, true);
                yield return Film("path", pass, route, true);
            }
            var stay = Rehearse(barren, "stop");
            if (!stay.found) missing.Add("the hunt");
            else
            {
                yield return Settle(_oldSeed, stay.t, Route("stop", barren, stay.from, stay.fox, 0));
                yield return Film("stop", stay, barren, false);
                yield return Film("approach", stay, barren, true);
            }
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }

        double Snow()
        {
            for (int day = 0; day < 4 * GameServices.DaysPerSeason; day++)
            {
                _clock.SeekTo((day + .5) * GameServices.SecondsPerDay);
                var snow = GameServices.SnowToday;
                if (_clock.Season == Season.HardWinter && snow.Cover > .6f && !snow.Thaw) return day;
            }
            Assert.Fail("no snow all winter");
            return 0;
        }

        void Restart()
        {
            _host.enabled = false;
            _host.enabled = true;
        }

        // The first time after this hour, on the island's own seed, that one of these animals does one
        // of these things, and the spot on the path to see it from. Without a path: seven metres south.
        (double t, Vector2 stand, int who) Find(int first, int last, double hour, int day, string[] states,
            Vector2[] path, float far, float across, float up)
        {
            foreach (double span in new[] { 45.0, 120 })
            for (int d = day; d < day + 21; d++)
            for (double s = 0; s < span; s += .25)
            {
                double t = (d + hour / 24) * GameServices.SecondsPerDay + s;
                Restart();
                Set(_oldSeed, t, Elsewhere, default);
                for (int i = first; i < last; i++)
                {
                    var a = _host.Drawn(i);
                    if (!a.Present || Array.IndexOf(states, a.Motion.state) < 0) continue;
                    if (a.Motion.state == "pounce" && (a.Frame != 4 || a.Heading % 4 == 0)) continue;
                    var at = new Vector2((float)a.At.x, (float)a.At.y);
                    if (path == null) return (t, at + Vector2.down * 7, i);
                    float best = far;
                    var stand = Elsewhere;
                    for (float m = 0; m < LandAnimalIslandTests.Length(path); m += .25f)
                    {
                        var p = LandAnimalIslandTests.Along(path, m);
                        float gap = Vector2.Distance(p, at);
                        if (gap < 5.4f || gap >= best || Mathf.Abs(p.x - at.x) > across || Mathf.Abs(p.y - at.y) > up) continue;
                        best = gap;
                        stand = p;
                    }
                    if (stand != Elsewhere) return (t, stand, i);
                }
            }
            File.AppendAllText(Path.Combine(_root, "shots.txt"), $"nothing to see after {hour} within {far} m\n");
            return (-1, default, 0);
        }

        static Vector2 Route(string name, Vector2[] path, float from, Vector2 fox, float seconds)
        {
            if (name is "kit" or "path") return LandAnimalIslandTests.Along(path, from + 3 * seconds);
            var stop = LandAnimalIslandTests.Along(path, from + 3 * Mathf.Min(seconds, 3));
            return name == "approach" && seconds > 5 ? Vector2.MoveTowards(stop, fox, (seconds - 5) * 3) : stop;
        }

        static int Tenths(string name) => name == "stop" ? 200 : name == "approach" ? 90 : 100;

        // Play the walk through unseen, and keep the first morning or evening on which it shows its point.
        (bool found, double t, float from, Vector2 fox, int who) Rehearse(Vector2[] path, string name)
        {
            float length = LandAnimalIslandTests.Length(path);
            int walks = 0, sent = 0, scared = 0;
            (bool found, double t, float from, Vector2 fox, int who) best = default;
            for (int d = 0; d < 28; d++)
            foreach (double hour in new[] { 7.5, 8, 17.2, 18, 18.6 })
            for (double s = 0; s < 36; s += 4)
            {
                double t = (d + hour / 24) * GameServices.SecondsPerDay + s;
                Restart();
                Set(_oldSeed, t, Elsewhere, default);
                for (int who = 0; who < 2; who++)
                {
                    var a = _host.Drawn(who);
                    if (!a.Present || a.Motion.v > 0) continue;
                    var fox = new Vector2((float)a.At.x, (float)a.At.y);
                    float near = 100, from = 0;
                    for (float m = 0; m < length; m += .25f)
                    {
                        float gap = Vector2.Distance(LandAnimalIslandTests.Along(path, m), fox);
                        if (gap < near) { near = gap; from = m - 13; }
                    }
                    if (near < 5.4f || near > 8 || from < 0) continue;
                    (bool alert, bool gone, bool moves, bool hunts) Play(bool kit)
                    {
                        Restart();
                        _fox.LeaveAfterPathAlert = kit;
                        bool alert = false, gone = false, moves = false, hunts = false;
                        for (int i = 0; i < Tenths(name); i++)
                        {
                            Set(_oldSeed, t + i / 10.0, Route(name, path, from, fox, i / 10f), default);
                            var mood = _host.Reaction(who);
                            alert |= mood == LandPhase.Alert;
                            gone |= mood is LandPhase.Walk or LandPhase.Flee;
                            moves |= _host.Drawn(who).Motion.v > 0;
                            // The hunt has to happen inside the ordinary view of whoever stopped.
                            var gap = new Vector2((float)_host.Drawn(who).At.x, (float)_host.Drawn(who).At.y) -
                                Route(name, path, from, fox, i / 10f);
                            hunts |= i > 100 && mood == LandPhase.Calm && _host.Drawn(who).Motion.state == "pounce" &&
                                Mathf.Abs(gap.x) < 9 && Mathf.Abs(gap.y) < 4.6f;
                        }
                        _fox.LeaveAfterPathAlert = _original;
                        return (alert, gone, moves, hunts);
                    }
                    var ours = Play(false);
                    bool good = ours.alert && !ours.gone && (name == "path" || !ours.moves && ours.hunts);
                    if (name == "path")
                    {
                        bool kit = Play(true).gone;
                        walks++;
                        if (kit) sent++;
                        if (ours.gone) scared++;
                        good &= kit;
                    }
                    if (good && !best.found) best = (true, t, from, fox, who);
                    if (good && name != "path") return best;
                    Restart();
                    Set(_oldSeed, t, Elsewhere, default);
                }
            }
            string line = $"{name}: {walks} walks past, sent off by the kit rule {sent}, by ours {scared}";
            Debug.Log("LAND CHECK " + line);
            File.AppendAllText(Path.Combine(_root, "shots.txt"), line + "\n");
            return best;
        }

        void Lens(bool wide, Vector2 centre)
        {
            _lens.GetType().GetProperty("refResolutionY").SetValue(_lens, wide ? 540 : 360);
            _lens.GetType().GetProperty("refResolutionX").SetValue(_lens, wide ? 960 : 640);
            _stage.Camera.transform.position = new Vector3(centre.x, centre.y, _stage.Camera.transform.position.z);
        }

        void Set(int seed, double t, Vector2 walker, LandPoint wind)
        {
            var env = GameServices.Environment;
            typeof(EnvironmentService).GetField("_worldSeed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(env, seed);
            _clock.SeekTo(t);
            _player.transform.position = walker;
            _host.Step(seed, t, t, _clock.DayIndex, (int)_clock.Season,
                new LandWeather { visibility = 1, wind = wind.Distance(default) }, wind);
        }

        // The same frame without and with them. Settle has put the plants into their season.
        IEnumerator Pair(string name, double t, Vector2 walker, Vector2 centre, bool wide)
        {
            Lens(wide, centre);
            _player.Face(Facing.Up);
            _host.enabled = false;
            _clock.SeekTo(t);
            _player.transform.position = walker;
            for (int i = 0; i < 6; i++) yield return null;
            Save("stills/" + name + "-before", wide);
            _host.enabled = true;
            Set(_oldSeed, t, walker, default);
            SunCasterInstaller.Instance.ScanLoadedScenes();
            for (int i = 0; i < 6; i++) yield return null;
            Assert.AreEqual("region.st_peters", GameServices.CurrentRegionId);
            Assert.Greater(_host.Count, 0, name);
            if (walker != Elsewhere) Assert.AreEqual(SwimPose.None, _player.GetComponent<PlayerSwimAnimator>().Pose, name);
            Save("stills/" + name, wide);
            Note(name);
        }
        void Note(string label)
        {
            string line = label + " " + _clock.Season + " " + _stage.Camera.orthographicSize;
            foreach (Transform child in _host.transform)
            {
                var sr = child.GetComponent<SpriteRenderer>();
                if (!sr || !sr.enabled) continue;
                var cast = sr.GetComponents<SpriteShadow>();
                line += $" {sr.sprite.name} {child.position} casts={cast.Length}/{(cast.Length > 0 && cast[0].IsDrawing)}";
            }
            File.AppendAllText(Path.Combine(_root, "shots.txt"), line + "\n");
        }

        void Save(string name, bool wide)
        {
            byte[] pixels = _stage.Capture();
            int scale = wide ? 2 : 3;
            int w = _stage.Width / scale, h = _stage.Height / scale;
            var small = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int src = ((y * scale + 1) * _stage.Width + x * scale + 1) * 4;
                int dst = (y * w + x) * 4;
                small[dst] = pixels[src];
                small[dst+1] = pixels[src+1];
                small[dst+2] = pixels[src+2];
                small[dst+3] = 255;
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(small);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(_root, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        IEnumerator Timing(Vector2[] path)
        {
            var shot = Find(0, 2, 7.7, 0, new[] { "stand", "listen", "trot" }, path, 9, 9, 4.6f);
            Assert.GreaterOrEqual(shot.t, 0);
            yield return Settle(_oldSeed, shot.t, shot.stand);
            Lens(false, shot.stand);
            foreach (bool on in new[] { false, true, true, false, false, true })
            {
                _host.enabled = on;
                Set(_oldSeed, shot.t, shot.stand, default);
                SunCasterInstaller.Instance.ScanLoadedScenes();
                for (int i = 0; i < 30; i++) yield return null;
                var ms = new double[240];
                for (int i = 0; i < ms.Length; i++)
                {
                    double start = Time.realtimeSinceStartupAsDouble;
                    _clock.SeekTo(shot.t + i / 60.0);
                    yield return null;
                    ms[i] = 1000 * (Time.realtimeSinceStartupAsDouble - start);
                }
                Array.Sort(ms);
                File.AppendAllText(Path.Combine(_root, "shots.txt"), $"Frame ms animals={on} median={ms[120]:F3} p95={ms[228]:F3}\n");
            }
        }

        // Ten pictures a second, three rendered frames to each, so the walker's gait keeps the film's time.
        IEnumerator Film(string name, (bool found, double t, float from, Vector2 fox, int who) shot, Vector2[] path, bool wide)
        {
            Directory.CreateDirectory(Path.Combine(_root, name));
            var skin = _player.GetComponent<IsoCharacterSprite>();
            var body = _player.GetComponent<Rigidbody2D>();
            body.simulated = false;
            Restart();
            _fox.LeaveAfterPathAlert = name == "kit";
            int rate = Time.captureFramerate;
            Time.captureFramerate = 30;
            Time.timeScale = 1;
            var last = Route(name, path, shot.from, shot.fox, 0);
            for (int i = 0; i < Tenths(name) * 3; i++)
            {
                float seconds = i / 30f;
                var at = Route(name, path, shot.from, shot.fox, seconds);
                var moved = at - last;
                last = at;
                if (skin) skin.HoldSpeed(moved.magnitude > 0 ? 3 : 0);
                if (moved.magnitude > 0)
                    _player.Face(Mathf.Abs(moved.x) >= Mathf.Abs(moved.y) ? moved.x > 0 ? Facing.Right : Facing.Left
                        : moved.y > 0 ? Facing.Up : Facing.Down);
                Lens(wide, at);
                Set(_oldSeed, shot.t + seconds, at, default);
                if (i == 0) SunCasterInstaller.Instance.ScanLoadedScenes();
                yield return null;
                if (i % 3 != 2) continue;
                Save(name + "/" + (i / 3).ToString("D3"), wide);
                Note(name + i / 3 + " path=" + WalkedPaths.IsOnPath(at) + " " + _host.Reaction(shot.who));
            }
            if (skin) skin.HoldSpeed(0);
            Time.captureFramerate = rate;
            Time.timeScale = 0;
            body.simulated = true;
            _fox.LeaveAfterPathAlert = _original;
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_fox)
            {
                _fox.LeaveAfterPathAlert = _original;
                typeof(EnvironmentService).GetField("_worldSeed", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(GameServices.Environment, _oldSeed);
            }
            if (_stage != null)
            {
                yield return _stage.TearDown();
                GameServices.Save = _previous;
            }
        }
    }
}
