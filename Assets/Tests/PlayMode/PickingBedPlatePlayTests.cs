using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The picking beds, photographed</b>: an explicitly requested GPU evidence run
    /// (<c>-pickingBedPlates &lt;folder&gt;</c>; CI has no graphics device and skips it). For every placed bed:
    /// bare at a midday low water with the player standing at it, covered near a midday high water, just covered
    /// at a midday mid tide (the water's edge over the bed), and bare at
    /// a night low water; a bed with its own art also picked down at that midday low water to its part-picked
    /// and bare pictures; plus one wide plate of the walk from the west trail foot at a midday low water. Each
    /// plate has a text file beside it with the hour, the water level and what the interact press would do.
    /// Nothing is asserted about pictures; they are for a person to look at.
    /// </summary>
    public class PickingBedPlatePlayTests
    {
        const float GameLensSize = 7.03125f;
        const int WideReferenceHeight = 900;
        const float BareMarginMetres = 0.15f;
        const float CoveredMarginMetres = 0.6f;
        const float EdgeMarginMetres = 0.25f;
        const double ScanStepSeconds = 60d;
        const int ScanDays = 15;
        static readonly Vector2 WestTrailFoot = new Vector2(25f, -81f);
        static readonly Vector2 StandOffset = new Vector2(0f, -0.6f);
        // Beside the bed: a metre south of its near edge and off to the east, so his figure does not cover it.
        static readonly Vector2 BesideOffset = new Vector2(1.5f, -1f);
        // On the bed: the middle of its picture (the anchor is the picture's near edge).
        static readonly Vector2 OnBedOffset = new Vector2(0f, 0.6f);

        WharfNightStage _stage;
        ISaveService _previousSave;
        ILicenseService _previousLicences;
        bool _capturing;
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

        /// <summary>Takes every picked shellfish, so a plate can pick a bed down without filling his hands.</summary>
        sealed class Sink : ICatchHands
        {
            public bool TryPutInHand(in CatchItem item) => true;
            public bool TryTakeFromHand(out CatchItem item) { item = default; return false; }
            public bool TryPeekHand(out CatchItem item) { item = default; return false; }
        }

        sealed class AllLicences : ILicenseService
        {
            public bool IsLicensed(string licenseId) => true;
            public void Grant(string licenseId) { }
            public int Count => 1;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator PickingBeds_BareCoveredAndAtNight()
        {
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath);
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-pickingBedPlates");
            if (at < 0 || at + 1 >= args.Length)
                Assert.Ignore("Picking bed plates are an explicitly requested GPU evidence run.");
            string output = args[at + 1];
            Directory.CreateDirectory(output);

            _capturing = true;
            _previousSave = GameServices.Save;
            _previousLicences = GameServices.Licenses;
            var save = new PlateSave();
            save.Current.OwnedGear.Add(PlayerGear.BucketId);
            GameServices.Save = save;
            _stage = new WharfNightStage("StPeters", "PickingBeds");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            GameServices.Save = save;
            GameServices.Licenses = new AllLicences();

            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock);
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            IEnvironmentService env = GameServices.Environment;
            Assert.IsNotNull(env);
            double perDay = clock.Config.SecondsPerDay;
            double start = (clock.DayIndex + 1) * perDay;

            var host = Object.FindAnyObjectByType<PickingBedHost>();
            Assert.IsNotNull(host, "the scene carries the picking beds host");
            Assert.IsNotEmpty(host.Sites);
            var walk = Object.FindAnyObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk);
            var body = walk.GetComponent<Rigidbody2D>();

            // ---- the camera: the game's own, its lens pinned ----
            yield return _stage.FrameOn(host.Sites[0].transform.position);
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
            int gameReferenceHeight = Mathf.RoundToInt(GameLensSize * 2f * ReadLens<int>("assetsPPU"));
            float cameraZ = _stage.Camera.transform.position.z;

            var index = new StringBuilder();
            index.AppendLine($"worldSeed={env.WorldSeed} gameReferenceHeight={gameReferenceHeight} plateHeight={_stage.Height}");

            float lowestThreshold = float.MaxValue;
            foreach (PickingBedSite site in host.Sites)
            {
                PickingBedDef bed = site.Bed;
                lowestThreshold = Mathf.Min(lowestThreshold, bed.UncoveredBelowMetres);
                Vector2 spot = site.transform.position;
                var shots = new (string tag, double time)[]
                {
                    ("low-day", Find(env, start, perDay, t => env.WaterLevelAt(t) < bed.UncoveredBelowMetres - BareMarginMetres, 11f, 15f)),
                    ("high-day", Find(env, start, perDay, t => env.WaterLevelAt(t) > bed.UncoveredBelowMetres + CoveredMarginMetres, 10f, 16f)),
                    ("mid-day", Find(env, start, perDay, t => env.WaterLevelAt(t) > bed.UncoveredBelowMetres
                        && env.WaterLevelAt(t) < bed.UncoveredBelowMetres + EdgeMarginMetres, 10f, 16f)),
                    ("low-night", Find(env, start, perDay, t => env.WaterLevelAt(t) < bed.UncoveredBelowMetres - BareMarginMetres, 22f, 26.5f)),
                };
                foreach (var shot in shots)
                {
                    yield return Settle(clock, shot.time);
                    Place(walk, body, spot + StandOffset);
                    yield return Lens(gameReferenceHeight, spot, cameraZ);
                    string name = $"{bed.Id.Substring("pickingbed.".Length)}-{shot.tag}";
                    Write(output, name, _stage.Capture());
                    File.WriteAllText(Path.Combine(output, name + ".txt"), Note(clock, env, site, walk));
                    index.AppendLine($"{name}: {Note(clock, env, site, walk).Replace("\n", " ")}");
                }

                // ---- the same low water, picked down: part picked, then bare ----
                if (bed.HasStateLook)
                {
                    yield return Settle(clock, shots[0].time);
                    string bedName = bed.Id.Substring("pickingbed.".Length);
                    // Full, with him standing on the bed, then beside it (clear of the picture) for each state.
                    Place(walk, body, spot + OnBedOffset);
                    yield return Lens(gameReferenceHeight, spot, cameraZ);
                    Write(output, $"{bedName}-low-day-full-on", _stage.Capture());
                    Place(walk, body, spot + BesideOffset);
                    yield return Lens(gameReferenceHeight, spot, cameraZ);
                    Write(output, $"{bedName}-low-day-full-beside", _stage.Capture());
                    Place(walk, body, spot + StandOffset);
                    foreach (PickingBedLookState want in new[] { PickingBedLookState.PartPicked, PickingBedLookState.Bare })
                    {
                        PickingBedSession session = site.Session;
                        var sink = new Sink();
                        while (site.LookState != want && session.RemainingAt(clock.TotalSeconds) > 0)
                        {
                            session.TryPick(site.ActiveRegionId, site.ToBedFrame(spot), clock.TotalSeconds, sink,
                                GameServices.Licenses);
                            site.RefreshLookNow();
                        }
                        yield return Lens(gameReferenceHeight, spot, cameraZ);
                        string name = $"{bed.Id.Substring("pickingbed.".Length)}-low-day-{(want == PickingBedLookState.Bare ? "bare" : "part")}";
                        Write(output, name, _stage.Capture());
                        index.AppendLine($"{name}: state={site.LookState} left={session.RemainingAt(clock.TotalSeconds)}/{bed.Capacity} " +
                                         $"sprite={(site.Marker != null && site.Marker.sprite != null ? site.Marker.sprite.name : "none")}");
                        Place(walk, body, spot + BesideOffset);
                        yield return Lens(gameReferenceHeight, spot, cameraZ);
                        Write(output, name + "-beside", _stage.Capture());
                        Place(walk, body, spot + StandOffset);
                    }
                    PickingBedRegistry.Reset();
                    site.RefreshLookNow();
                }
            }

            // ---- the walk from the west trail foot ----
            Vector2 middle = WestTrailFoot;
            foreach (PickingBedSite site in host.Sites) middle += (Vector2)site.transform.position;
            middle /= host.Sites.Count + 1;
            double wideTime = Find(env, start, perDay, t => env.WaterLevelAt(t) < lowestThreshold - BareMarginMetres, 11f, 15f);
            yield return Settle(clock, wideTime);
            Place(walk, body, WestTrailFoot);
            yield return Lens(WideReferenceHeight, middle, cameraZ);
            Write(output, "walk-from-west-trail-low-day", _stage.Capture());
            index.AppendLine($"walk-from-west-trail-low-day: centre={middle} hour={clock.HourOfDay:0.00} water={env.WaterLevelAt(clock.TotalSeconds):0.00}");
            foreach (PickingBedSite site in host.Sites)
                index.AppendLine($"  bed {site.Bed.Id} at world {(Vector2)site.transform.position}: " +
                                 RouteProbe(WestTrailFoot, site.transform.position, walk.transform.root, env, clock.TotalSeconds));

            File.WriteAllText(Path.Combine(output, "index.txt"), index.ToString());
            Debug.Log("[PickingBedPlates] " + index);
        }

        static string Note(HiddenHarbours.Environment.GameClock clock, IEnvironmentService env, PickingBedSite site, PlayerWalkController walk)
        {
            var actor = new InteractActor((Vector2)walk.transform.position, Vector2.zero, InteractContext.OnFoot);
            string press = InteractResolver.TryResolveNow(actor, 360f, out IInteractable best)
                ? $"{best.Id} \"{best.VerbLabel}\"" : "nothing";
            return $"bed={site.Bed.Id} day={clock.DayIndex} hour={clock.HourOfDay:0.00} water={env.WaterLevelAt(clock.TotalSeconds):0.00} " +
                   $"bareBelow={site.Bed.UncoveredBelowMetres:0.00} bare={site.IsUncoveredNow()} available={site.IsAvailable} " +
                   $"press={press} player={(Vector2)walk.transform.position} markerOrder={(site.Marker != null ? site.Marker.sortingOrder : 0)} " +
                   $"tint={Shader.GetGlobalColor("_DayNightTint")}\n";
        }

        /// <summary>The first moment from <paramref name="start"/> on whose hour is within the window (hours past
        /// 24 wrap into the next morning) and whose tide is as wanted.</summary>
        static double Find(IEnvironmentService env, double start, double perDay, System.Func<double, bool> tide,
                           float fromHour, float toHour)
        {
            for (double t = start; t < start + ScanDays * perDay; t += ScanStepSeconds)
            {
                double hour = (t % perDay) / perDay * 24d;
                bool inWindow = toHour <= 24f
                    ? hour >= fromHour && hour <= toHour
                    : hour >= fromHour || hour <= toHour - 24f;
                if (inWindow && tide(t)) return t;
            }
            Assert.Fail($"no {fromHour}-{toHour} h moment with that tide in {ScanDays} days");
            return start;
        }

        /// <summary>The straight walk from <paramref name="from"/> to the bed at this moment: solid colliders
        /// crossed (not the player's own, not triggers) and the deepest water over the ground on the way.</summary>
        static string RouteProbe(Vector2 from, Vector2 to, Transform player, IEnvironmentService env, double now)
        {
            const float step = 0.25f;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            float water = env.WaterLevelAt(now), deepest = float.NegativeInfinity;
            var blockers = new HashSet<string>();
            int samples = Mathf.CeilToInt(Vector2.Distance(from, to) / step);
            for (int i = 0; i <= samples; i++)
            {
                Vector2 p = Vector2.Lerp(from, to, i / (float)samples);
                foreach (Collider2D c in Physics2D.OverlapPointAll(p))
                    if (c != null && !c.isTrigger && c.transform.root != player) blockers.Add(c.name);
                if (terrain != null) deepest = Mathf.Max(deepest, water - terrain.ElevationAt(p));
            }
            return $"walk {Vector2.Distance(from, to):0.0} m, solid colliders crossed: " +
                   (blockers.Count == 0 ? "none" : string.Join(", ", blockers)) +
                   (terrain != null ? $", deepest water on the way {deepest:0.00} m (negative = dry)" : ", no tidal terrain");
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

        void RestoreLens()
        {
            if (_pinnedLens == null) return;
            WriteLens("refResolutionX", _previousRefX);
            WriteLens("refResolutionY", _previousRefY);
            WriteLens("cropFrame", _previousCrop);
            _pinnedLens.enabled = _previousLensEnabled;
            _pinnedLens = null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            RestoreLens();
            if (_pinnedFollow != null) _pinnedFollow.enabled = true;
            _pinnedFollow = null;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            PickingBedRegistry.Reset();
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            GameServices.Licenses = _previousLicences;
            _capturing = false;
            yield return null;
        }
    }
}
