using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using SwimPose = HiddenHarbours.Environment.SwimPose;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.Vehicles;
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
        SeaMammalHost _host, _live;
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
            if (_live != null)
            {
                Object.DestroyImmediate(_host.gameObject);
                _live.enabled = true;
                _host = _live = null;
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
            foreach (var o in Object.FindObjectsByType<ArrivalOpening>()) o.enabled = false;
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
            _controls = Object.FindAnyObjectByType<ControlSwitcher>();
            var boat = Object.FindObjectsByType<BoatController>()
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

        // Two groups on every lap, for a test that needs a roll at a set time.
        void Crowd()
        {
            _live = _host;
            _live.enabled = false;
            _host = CrowdedSwim.Host(CrowdedSwim.Place);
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
            for (double t = 10 * hour; t < 20 * hour; t += .125)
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
                    if (Mathf.Abs(back.x - Watch.x) < 9.4f && Mathf.Abs(back.y - y) < 5.3f)
                    {
                        _clock.SeekTo(t + .2);
                        Debug.Log($"[porpoise] sight at {back} from {_camera.transform.position} t={t}");
                        return true;
                    }
                }
            }
            back = default;
            return false;
        }

        // The strongest wind of the first week in which one of them still rolls, by daylight.
        static bool RoughestRoll(SwimPlaceDef place, SwimRoute route, out double at, out int group, out int animal, out SwimPose roll)
        {
            double hour = GameServices.Config.SecondsPerDay / 24d;
            var sea = GameServices.Environment;
            var poses = new SwimPose[place.Species.Slots.Length];
            float most = 0;
            at = group = animal = 0;
            roll = default;
            for (int day = 0; day < 7; day++)
                for (double t = (24 * day + 8) * hour; t < (24 * day + 18) * hour; t += .35)
                    for (int g = 0; g < place.Groups.Length; g++)
                    {
                        int n = route.Sample(sea.WorldSeed, place.Groups[g], t, t, sea.WaterLevelAt(t), s => sea.SeaState01At(s),
                            s => sea.WaterLevelAt(s), poses);
                        for (int i = 0; i < n; i++)
                        {
                            if (!poses[i].Moment || !string.IsNullOrEmpty(place.Marks[poses[i].Mark].StandsWhileFlag)) continue;
                            float state = sea.SeaState01At(t);
                            if (state <= most) continue;
                            most = state;
                            at = t;
                            group = g;
                            animal = i;
                            roll = poses[i];
                        }
                    }
            Debug.Log($"[swell] sea state {most:F2} at {at:F2}, animal {animal} of group {group} at {roll.Position.World}");
            return most > 0;
        }

        // The clock runs, the island's own wind blows, and the dory lies beside the roll. With HH_PORPOISE
        // set it also writes the pictures of a moving clip.
        [UnityTest, Timeout(240000)]
        public IEnumerator InASwellThePorpoiseRidesTheWaterItIsDrawnOn()
        {
            yield return Island();
            Crowd();
            var place = CrowdedSwim.Place;
            var route = new SwimRoute(place, GameServices.Config);
            var sea = GameServices.Environment;
            Assert.IsTrue(RoughestRoll(place, route, out double at, out int group, out int animal, out SwimPose roll));
            // Alongside, bow the way it swims, a little outside the distance they keep.
            SwimPoint way = SwimPoint.Forward(roll.Heading);
            Vector2 middle = roll.Position.World + way.World * .5f, side = way.Right.World * 5.8f;
            var bed = GameServices.TidalTerrain;
            Vector2 berth = bed.ElevationAt(middle - side) < bed.ElevationAt(middle + side) ? middle - side : middle + side;
            Move(_boat, berth);
            _boat.transform.rotation = Quaternion.Euler(0, 0, -(float)roll.Heading * Mathf.Rad2Deg);
            _clock.SeekTo(at - 2.2);
            Vector2 centre = (berth + middle) * .5f;
            _camera.transform.position = new Vector3(centre.x, centre.y + TidalRide.ScreenRise(sea.WaterLevelAt(at), 0), -10);
            yield return Settle();

            var mesh = _boat.GetComponentInChildren<MeshHullDriver>();
            var sprite = _boat.GetComponentInChildren<DirectionalBoatSprite>();
            float DoryRide() => mesh != null ? mesh.DrawnRideMeters : sprite != null ? sprite.DrawnRideMeters : 0;
            var under = _host.transform.Find($"Swimmer under {group * place.Species.Slots.Length + animal}").GetComponent<SpriteRenderer>();
            var poses = new SwimPose[place.Species.Slots.Length];
            float worst = 0, high = float.MinValue, low = float.MaxValue;
            int rolling = 0;
            float before = Time.captureDeltaTime;
            Texture2D pixels = _target != null ? new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false) : null;
            try
            {
                Time.captureDeltaTime = 1f / 30;
                _clock.IsPaused = false;
                for (int frame = 0; frame < 150; frame++)
                {
                    yield return null;
                    if (pixels != null && frame % 3 == 0)
                    {
                        var previous = RenderTexture.active;
                        RenderTexture.active = _target;
                        pixels.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0);
                        RenderTexture.active = previous;
                        File.WriteAllBytes(Path.Combine(_output, $"swell-{frame / 3:00}.png"), pixels.EncodeToPNG());
                    }
                    _host.Refresh(_camera);
                    double t = _clock.TotalSeconds;
                    float level = sea.WaterLevelAt(t);
                    route.Sample(sea.WorldSeed, place.Groups[group], _clock.FlowSeconds, t, level, s => sea.SeaState01At(s),
                        s => sea.WaterLevelAt(s), poses);
                    SwimPose p = poses[animal];
                    Assert.IsTrue(under.enabled, $"in view at {t:F2}");
                    float water = VehicleGrounding.SharedSeaRideMetersNow(p.Position.World);
                    float animalLift = under.transform.position.y - p.Position.World.y - TidalRide.ScreenRise(level, 0)
                        - SwimmerPicture.Shift((float)p.Depth, place.Species.Clip(p.Stroke).Picture(p.Heading, p.Frame).AxisDepth);
                    if (p.Moment) rolling++;
                    worst = Mathf.Max(worst, Mathf.Abs(animalLift - water));
                    high = Mathf.Max(high, water);
                    low = Mathf.Min(low, water);
                    if (frame % 3 == 0)
                        Debug.Log($"[swell] {frame / 3:00} t {t:F2} {p.Stroke} {p.Frame} water {water:F3} animal {animalLift:F3} dory {DoryRide():F3}");
                }
            }
            finally
            {
                Time.captureDeltaTime = before;
                _clock.IsPaused = true;
                if (pixels != null) Object.DestroyImmediate(pixels);
            }
            Debug.Log($"[swell] water {low:F3} to {high:F3} m, animal off it by {worst:F3} m at worst, back out on {rolling} frames");
            Assert.Greater(rolling, 10, "the roll must be in the clip");
            Assert.Greater(high - low, .25f, "a swell worth the name");
            Assert.Less(worst, .03f, "the animal on the water it is drawn on");
        }

        // A roll off the Whelps at half past eleven of the first morning. She lies seven metres off, then
        // rows at it. The animal goes down and away, and stays in view under the water all the while.
        [UnityTest, Timeout(240000)]
        public IEnumerator RowedAtDuringARollItSinksInView()
        {
            yield return Island();
            Crowd();
            const double at = 854.17;
            const int key = 3;
            const float step = 1f / 30;
            var animal = CrowdedSwim.Place.Species;
            float reach = (float)(animal.Clearance + animal.Length / 2), speed = 0;
            Vector2 bow = new Vector2(-1, 1).normalized, dory = new Vector2(235.6f, -60) - bow * 9.25f;
            _boat.transform.rotation = Quaternion.Euler(0, 0, 45);
            SpriteRenderer Part(string part) => _host.transform.Find($"Swimmer {part} {key}").GetComponent<SpriteRenderer>();
            SpriteRenderer under = Part("under"), back = Part("back");
            int backs = 0, beside = 0, lost = 0;
            for (int frame = 0; frame < 120; frame++)
            {
                double t = at - 1 + frame * step;
                if (t > at + .2) speed = Mathf.Min(1.5f, speed + .8f * step);
                dory += bow * (speed * step);
                Move(_boat, dory);
                _clock.SeekTo(t);
                float rise = TidalRide.ScreenRise(GameServices.Environment.WaterLevelAt(t), 0);
                _camera.transform.position = new Vector3(238.5f, -62.8f + rise, -10);
                yield return null;
                if (!under.enabled) lost++;
                if (back.enabled) backs++;
                float off = float.NaN;
                int n = _host.CopySightings(_seen);
                for (int i = 0; i < n; i++)
                    if (_seen[i].Key == key && !_seen[i].Visible)
                        off = HullPresences.DistanceToNearestOutlineNow(_seen[i].WorldPosition - Vector2.up * rise);
                // It is reported on the swell, which moves it up to half a metre on the plan.
                if (off < reach - .5f)
                {
                    beside++;
                    Assert.IsFalse(back.enabled, $"a back {off:F1} m from her at {t:F2}");
                }
                if (frame % 3 != 0) continue;
                Debug.Log($"[fright] {frame / 3:00} t {t:F2} drawn {under.enabled} {(under.enabled ? under.sprite.name : "-")} back {back.enabled} hull {off:F1}");
                if (_target != null)
                    yield return PorpoiseWaterlinePlayTests.Grab(_target, Path.Combine(_output, $"fright-{frame / 3:00}.png"));
            }
            Debug.Log($"[fright] back out on {backs} frames, beside her on {beside}, lost from view on {lost}");
            Assert.Greater(backs, 20, "it must roll in view first");
            Assert.Zero(lost, "frames with the animal gone from view");
            Assert.Greater(beside, 20, "she must come close to it");
        }

        // The other tests ask the host for a roll. This one only waits, as a player lying off the
        // Whelps does, and looks at what is drawn. It fails when no porpoise ever appears.
        [UnityTest, Timeout(240000)]
        public IEnumerator TheIslandShowsAPorpoiseToAPlayerWhoWaits()
        {
            yield return Island();
            var backs = _host.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(r => r.name.StartsWith("Swimmer back")).ToArray();
            Assert.AreEqual(3, backs.Length, "one group");
            _camera.orthographicSize = 7.03125f;
            float half = _camera.orthographicSize;
            int frames = 0, reported = 0;
            // The group comes one lap in three. A player who waits from ten till eight sees it.
            for (double t = 750; t < 1500 && (frames < 8 || reported < 4); t += .25)
            {
                _clock.SeekTo(t);
                float y = Watch.y + TidalRide.ScreenRise(GameServices.Environment.WaterLevelAt(t), 0);
                _camera.transform.position = new Vector3(Watch.x, y, -10);
                yield return null;
                foreach (var back in backs)
                    if (back.enabled && back.gameObject.activeInHierarchy && back.sprite != null &&
                        Mathf.Abs(back.transform.position.x - Watch.x) < half * _camera.aspect &&
                        Mathf.Abs(back.transform.position.y - y) < half) frames++;
                int n = _host.CopySightings(_seen);
                for (int i = 0; i < n; i++) if (_seen[i].Visible) reported++;
            }
            Debug.Log($"[porpoise] drawn on {frames} looks, countable on {reported}");
            Assert.GreaterOrEqual(frames, 8, "backs drawn inside the view from the dory");
            Assert.GreaterOrEqual(reported, 4, "backs the camera can count");
            _camera.transform.position = new Vector3(-500, 0, -10);
            yield return null;
            yield return null;
            Assert.IsFalse(backs.Any(b => b.enabled), "nobody is drawn out of view");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator CliffAndApproach()
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("HH_PORPOISE")) ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Capture with HH_PORPOISE and a graphics device");
            yield return Island();
            Assert.IsTrue(FindRoll(out var back));
            double roll = _clock.TotalSeconds;
            _camera.transform.position = new Vector3(178.8f, -18.9f, -10);
            yield return PorpoiseWaterlinePlayTests.Grab(_target, Path.Combine(_output, "cliff.png"));
            _camera.orthographicSize = 8.4375f;
            yield return PorpoiseWaterlinePlayTests.Grab(_target, Path.Combine(_output, "cliff-wide.png"));

            var deck = BoatDeckAreas.Resolve(_boat.gameObject);
            var walk = GameServices.PlayerTransform.GetComponent<DeckWalkController>();
            walk.SnapToDeckLocal(new Vector2(deck.HelmStationLocalMeters.x, deck.HelmStationLocalMeters.y));
            yield return Settle();
            Assert.IsTrue(TimedBoarding.Interact(_controls));
            Assert.AreEqual(ControlMode.Aboard, _controls.Mode);
            var input = _boat.GetComponentInChildren<DevBoatInput>(true);
            _camera.orthographicSize = 7.03125f;
            _clock.SeekTo(roll - 1);
            _boat.constraints = RigidbodyConstraints2D.None;
            Vector2 delta = back - Watch;
            _boat.rotation = Vector2.SignedAngle(Vector2.up, delta);
            _boat.linearVelocity = delta.normalized * 2;
            _clock.IsPaused = false;
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            while (_clock.TotalSeconds < roll + .25 && Time.realtimeSinceStartupAsDouble < deadline)
            {
                input.DriveOars(1, 1, false);
                _camera.transform.position = new Vector3(_boat.position.x, _boat.position.y, -10);
                yield return null;
            }
            _clock.IsPaused = true;
            Assert.Greater(Vector2.Distance(Watch, _boat.position), .5f);
            yield return PorpoiseWaterlinePlayTests.Grab(_target, Path.Combine(_output, "approach.png"));
            input.DriveOars(0, 0, false);
        }

        // Opt in only on the measurement machine. Use runtime copies of the data for the
        // alternative schedules and restore the host before returning to the game.
        [UnityTest, Timeout(600000)]
        public IEnumerator FirstWeekAndFrameCost()
        {
            if (System.Environment.GetEnvironmentVariable("HH_PORPOISE_WEEK") != "1")
                Assert.Ignore("Long first-week benchmark");
            yield return Island();
            var decided = Resources.Load<SwimPlaceDef>("SeaMammals/StPetersSwim");
            var original = CrowdedSwim.Place;
            var place = Object.Instantiate(original);
            place.Species = Object.Instantiate(original.Species);
            // Build the same host in isolation, with its own route and six slots.
            _host.enabled = false;
            var live = _host;
            _host = CrowdedSwim.Host(place);
            _host.enabled = false;
            var root = _host.gameObject;
            try
            {
                for (int option = 0; option < 3; option++)
                {
                    // The last is what the game does.
                    place.Groups = option == 0 ? original.Groups : decided.Groups;
                    place.LapShare = option == 2 ? decided.LapShare : 1f / (option + 1);
                    for (int day = 0; day < 7; day++)
                    {
                        int still = CountDay(day, false, false, out int deck, out _);
                        int cliff = CountDay(day, true, false, out _, out _);
                        int drift = CountDay(day, false, true, out _, out float distance);
                        Debug.Log($"[week] {(char)('a' + option)} {day+1} {still} {deck} {cliff} {drift} {distance:F1}");
                        if (option == 2) Assert.Positive(still, $"a visit on day {day+1}");
                    }
                    yield return null;
                }
                Move(_boat, Watch);
                place.Groups = original.Groups;
                place.LapShare = 1;
                Assert.IsTrue(FindRoll(out _));
                place.Species.MinGroup = 3;
                var second = original.Groups[1];
                second.Phase = original.Groups[0].Phase;
                place.Groups = new[] { original.Groups[0], second };
                // Centre on the first group as it passes the watch point.
                double at = _clock.TotalSeconds;
                var probe = new SwimPose[3];
                var route = new SwimRoute(place, GameServices.Config);
                var sea = GameServices.Environment;
                for (; at < _clock.TotalSeconds + 2 * place.Seconds; at += .125)
                {
                    route.Sample(12345, place.Groups[0], at, at, sea.WaterLevelAt(at), t => sea.SeaState01At(t),
                        t => sea.WaterLevelAt(t), probe);
                    if (probe[0].Moment && Vector2.Distance(probe[0].Position.World, Watch) < 12) break;
                }
                _clock.SeekTo(at);
                Vector2 centre = (probe[0].Position.World + probe[2].Position.World) * .5f;
                _camera.transform.position = new Vector3(centre.x, centre.y + TidalRide.ScreenRise(sea.WaterLevelAt(at), 0), -10);
                _camera.orthographicSize = 7.03125f;
                place.LapShare = 0;
                yield return Measure(0, at);
                place.LapShare = 1;
                yield return Measure(6, at);
                var sheets = place.Species.Roll.Pictures.Concat(place.Species.Travel.Pictures)
                    .SelectMany(c => new[] { c.Above != null ? c.Above.texture : null, c.Under.texture,
                        c.Deep != null ? c.Deep.texture : null, c.Height })
                    .Concat(place.Species.Wake.Frames.Concat(place.Species.Ring.Frames).Select(s => s.texture))
                    .Where(t => t != null).Distinct().ToArray();
                Assert.AreEqual(7, sheets.Length);
                Debug.Log("[week] texture bytes " + sheets.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(place.Species);
                Object.DestroyImmediate(place);
                _host = live;
                live.enabled = true;
            }
        }

        // Count consecutive sightings as one visit until twelve clear seconds pass.
        // Integrate the dory's free drift in open water, stopping at grounding. No steering.
        int CountDay(int day, bool land, bool drift, out int deck, out float distance)
        {
            const float dt = .125f;
            double hour = GameServices.Config.SecondsPerDay / 24d;
            double last = -100, lastDeck = -100;
            var sea = GameServices.Environment;
            Vector2 position = Watch, v = Vector2.zero;
            var hull = _boat.GetComponent<BoatController>().Hull;
            float mass = _boat.mass, damping = _boat.linearDamping;
            Vector2 bow = _boat.transform.up;
            int visits = 0;
            deck = 0;
            _camera.orthographicSize = land ? 8.4375f : 7.03125f;
            Move(_boat, Watch);
            bool stopped = false;
            for (double t = (24 * day + 5) * hour; t < (24 * day + 20) * hour; t += dt)
            {
                _clock.SeekTo(t);
                float water = sea.WaterLevelAt(t);
                if (drift && !stopped)
                {
                    var env = sea.Sample();
                    Vector2 force = BoatMooring.DriftForce(v, bow, env.WindVector, env.CurrentVector,
                        hull.ForwardDrag, hull.LateralDrag, hull.WindExposure) * BoatController.ForceFeelScale
                        + BoatController.BodyDampingCurrentForce(env.CurrentVector, mass, damping);
                    v = (v + dt * force / mass) / (1 + dt * damping);
                    var next = position + v * dt;
                    stopped = water - GameServices.TidalTerrain.ElevationAt(next) <= hull.DraughtMeters;
                    if (!stopped) position = next;
                    _boat.position = position;
                    _boat.transform.position = position;
                }
                Vector2 eye = land ? new Vector2(178.8f, -18.9f) : position + Vector2.up * TidalRide.ScreenRise(water, 0);
                _camera.transform.position = new Vector3(eye.x, eye.y, -10);
                _host.Refresh(_camera);
                int count = _host.CopySightings(_seen);
                for (int i = 0; i < count; i++)
                {
                    if (!_seen[i].Visible) continue;
                    Vector2 delta = _seen[i].WorldPosition - eye;
                    if (Mathf.Abs(delta.x) > _camera.orthographicSize * _camera.aspect ||
                        Mathf.Abs(delta.y) > _camera.orthographicSize) continue;
                    if (t - last > 12) visits++;
                    last = t;
                    if (Mathf.Abs(delta.x) > 10 || Mathf.Abs(delta.y) > 5.625f) continue;
                    if (t - lastDeck > 12) deck++;
                    lastDeck = t;
                }
            }
            distance = (position - Watch).magnitude;
            return visits;
        }

        IEnumerator Measure(int expected, double at)
        {
            for (int i = 0; i < 20; i++) { _host.Refresh(_camera); yield return null; }
            Assert.AreEqual(expected, _host.Count);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            long ticks = 0, worst = 0, bytes = 0;
            int frames = 0, collected = System.GC.CollectionCount(0);
            double last = 0, slow = 0;
            double ms = 1000d / System.Diagnostics.Stopwatch.Frequency, cyclesPerMs = ThreadCycles.PerMillisecond();
            while (last < 60)
            {
                // Replay the same two-second pass, including all three slow ticks.
                _clock.SeekTo(at + last % 2);
                long alloc = System.GC.GetAllocatedBytesForCurrentThread();
                int swept = System.GC.CollectionCount(0);
                ulong ran = ThreadCycles.Now();
                long before = watch.ElapsedTicks;
                _host.Refresh(_camera);
                long took = watch.ElapsedTicks - before;
                // Say what a slow one was: a long wait with little work done is the machine, not this code.
                if (took * ms > 2)
                    Debug.Log($"[week] slow {took*ms:F2} ms, of which running {(ThreadCycles.Now() - ran) / cyclesPerMs:F2} ms, " +
                        $"frame {frames}, {last%2:F2} s into the pass, collections {System.GC.CollectionCount(0) - swept}");
                bytes += System.GC.GetAllocatedBytesForCurrentThread() - alloc;
                if (_host.Count != expected) Assert.Fail($"Expected {expected} in view, saw {_host.Count}");
                ticks += took;
                worst = System.Math.Max(worst, took);
                frames++;
                yield return null;
                double now = watch.Elapsed.TotalSeconds;
                slow = System.Math.Max(slow, now - last);
                last = now;
            }
            Debug.Log($"[week] {expected} visible {frames} frames mean {last*1000/frames:F4} worst {slow*1000:F4} ms " +
                $"host mean {ticks*ms/frames:F5} worst {worst*ms:F5} ms allocated {bytes} bytes, collections {System.GC.CollectionCount(0) - collected}");
        }

        // Processor cycles this thread has really used. Zero where the machine does not tell.
        static class ThreadCycles
        {
#if UNITY_EDITOR_WIN
            [System.Runtime.InteropServices.DllImport("kernel32")] static extern System.IntPtr GetCurrentThread();
            [System.Runtime.InteropServices.DllImport("kernel32")] static extern bool QueryThreadCycleTime(System.IntPtr thread, out ulong cycles);
            public static ulong Now() => QueryThreadCycleTime(GetCurrentThread(), out ulong cycles) ? cycles : 0;
#else
            public static ulong Now() => 0;
#endif
            public static double PerMillisecond()
            {
                double best = 1;
                for (int i = 0; i < 20; i++)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    ulong from = Now();
                    while (watch.Elapsed.TotalMilliseconds < 2) { }
                    best = System.Math.Max(best, (Now() - from) / watch.Elapsed.TotalMilliseconds);
                }
                return best;
            }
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
            var print = def.Subject(Subject);
            Assert.Positive(print.CropWidthMetres, "the print is cut to the animal");
            Assert.Less(print.CropWidthMetres, camera.Model.FrameFor(InteractActorProbe.Current.Position).width, "the viewfinder is not");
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
            StringAssert.Contains("harbour porpoise", words.ToLowerInvariant());
            Debug.Log("[porpoise] " + words);
            var rows = NotebookPhotoPage.Entries(_save.Current, SavePlayerKeys.Local, def, GameServices.Config.SecondsPerDay);
            var entry = rows.Single();
            Assert.AreEqual("Rolling", NotebookPhotoGrid.OnCardCaption(entry));
            var grid = new NotebookPhotoGrid(1, 89, 18);
            StringAssert.Contains(words, string.Join(" ", grid.CaptionLines(entry)));
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            Assert.IsTrue(PhotoThumbnail.IsValid(kept.Thumbnail));
            var book = NotebookPresenter.Instance;
            book.ScreenPixelsOverride = new Vector2Int(1920, 1080);
            book.WirePhotos(() => rows);
            book.Open();
            yield return null;
            book.SelectTab(book.TabIndexOf(NotebookContent.TabPhotos));
            yield return Settle();
            // The album draws its own prints now: the small one, and the large one with everything under it.
            bool Shown(string said) => book.GetComponentsInChildren<UnityEngine.UI.Text>().Any(text => text.text.Contains(said));
            Assert.IsTrue(book.GetComponentsInChildren<UnityEngine.UI.Image>().Any(i =>
                i.name == NotebookPresenter.PagePhotoPieceName && i.sprite != null), "the print");
            Assert.IsFalse(Shown(book.PurseLine()), "no money floats on the unruled album page");
            book.TurnPage(1);
            yield return null;
            Assert.IsTrue(Shown("Harbour porpoise"), "her name under the large print");
            Assert.IsTrue(Shown("olling"), "and what she was doing");
            Assert.IsTrue(book.GetComponentsInChildren<UnityEngine.UI.Image>().Any(i =>
                i.name == NotebookPresenter.PagePhotoPieceName && i.sprite != null), "the large print");
            book.SelectTab(book.TabIndexOf(NotebookContent.TabSeen));
            yield return null;
            Assert.AreEqual(NotebookContent.TabSeen, book.Tabs[book.TabIndex].Key, "the picture opened SEEN");
            Assert.IsTrue(Shown("Porpoise"), "she stands in the list");
            book.TurnPage(1);
            yield return null;
            Assert.IsTrue(Shown("Harbour Porpoise") && Shown(NotebookPageStrings.NeverCaught), "and has a page of her own");
            Assert.IsTrue(book.GetComponentsInChildren<UnityEngine.UI.Image>().Any(i =>
                i.sprite != null && i.sprite.texture != null && i.sprite.texture.name.ToLowerInvariant().Contains("porpoise")), "with her picture");
            if (_target != null)
                yield return ZzPhotoAlbumPolaroidPlatePlayTests.Plate(_camera, null, Path.Combine(_output, "seen"));
            book.SelectTab(book.TabIndexOf(NotebookContent.TabPhotos));
            yield return null;
            if (_target != null)
            {
                yield return new WaitForSecondsRealtime(def.ResultShowSeconds);
                yield return ZzPhotoAlbumPolaroidPlatePlayTests.Plate(_camera, null, Path.Combine(_output, "album"));
            }
        }
    }
}
