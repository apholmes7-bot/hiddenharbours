using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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
    /// <summary>
    /// <b>The tavern's stage, its band and its dance floor, through a day.</b> An evidence run only, asked for on the
    /// command line with <c>-tavernBandPlates &lt;dir&gt;</c> and skipped everywhere else (CI has no graphics device;
    /// the pictures are for a person to look at). The player stands inside by the street door, out of the floor's
    /// way; the game's own camera, uncropped, takes the room at the game lens by day (the stage bare), at 13:00 (the
    /// keeper at his stove), in lamp light before the music, and at 22:00 with the four-piece playing; then the band
    /// close at half the lens on a downbeat, and the floor close on a downbeat and one beat on.
    ///
    /// <para><b>The dancers are borrowed.</b> No routine sends anyone to the floor yet (no free grown villager in
    /// St Peters but Eileen draws the dance clips, and nobody from Nine Mile Creek is drawn in St Peters), so for the
    /// floor's pictures four rig-12 villagers at the tavern are lent the four dance spots: their routines are COPIED
    /// in memory, the block they are in at 22:00 swapped for a dance spot at the stage, and the copies handed to their
    /// villagers. Nothing on disk changes.</para>
    ///
    /// <para>The music's own clock is set aside for the run (the venue loop's phase follows the speaker, which a
    /// batch run cannot hold still), so the band keeps the waltz's tempo on the paused game clock and every picture is
    /// a pure function of the time it names.</para>
    /// </summary>
    public partial class TavernBandPlatePlayTests
    {
        const string Region = "StPeters";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;
        const float CloseLens = 0.5f;
        const float MusicEveningHour = 22f;
        /// <summary>Where the camera looks in the taproom for the whole-room picture, from the tavern's ground point
        /// (metres): the middle of the taproom, west of the partition.</summary>
        static readonly Vector2 TaproomLook = new Vector2(-1.4f, 0.1f);
        /// <summary>The camera's lift over a group's feet for a close picture, metres.</summary>
        const float CloseLookLift = 0.55f;
        /// <summary>The kit's beat-locked clips: 24 frames over the band's cycle.</summary>
        const int LoopFrames = 24;
        /// <summary>Where the player stands, from the tavern's ground point: inside by the street door, east of the
        /// aisle and south of the east table, out of the band's and the floor's way, so the shell comes away as in
        /// play.</summary>
        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);
        /// <summary>The empty room by day, and the keeper's first turn at his stove (authored 13:00, a little after
        /// for his walk and the day's jitter), and an evening in lamp light before the band starts.</summary>
        const float DayHour = 10.5f, StoveHour = 13.25f, BeforeTheMusicHour = 20.75f;
        /// <summary>Who is lent the floor's two couples: (lead, follow) by routine id. Every one draws on the rig 12
        /// skin that carries the dance clips; Eileen sits in the audience, the other three are in the band.</summary>
        static readonly (string lead, string follow)[] BorrowedCouples =
        {
            ("routine.junior_poirier", "routine.eileen_doiron"),
            ("routine.basil_samson", "routine.rose_macisaac"),
        };

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _capturing;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;
        readonly List<(VillagerRoutine villager, RoutineDef original, RoutineDef copy)> _lent =
            new List<(VillagerRoutine, RoutineDef, RoutineDef)>();

        /// <summary>A loop "playing" in no venue: the audio takes up the tavern's loop only while the published clock is
        /// absent or stopped, so this holds the tavern's loop off the band for the run and the band keeps the waltz's
        /// tempo on the paused game clock.</summary>
        static readonly IMusicClock Elsewhere = new PlateClock();

        sealed class PlateClock : IMusicClock
        {
            public string MusicId => "music.plate_elsewhere";
            public string VenueId { get; set; } = "venue.plate_elsewhere";
            public bool Playing => true;
            public float Bpm => 0f;
            public int BeatsPerBar => 0;
            public int LoopBeats => 0;
            public double Beat { get; set; }
            public double BeatsSinceStart => Beat;
            public int BeatInBar => 0;
            public int Bar => 0;
            public long Passes => 0;
            public bool Captured => false;
            public double PhaseOver(double cycleBeats) => MusicClockMath.Phase(Beat, cycleBeats);
        }

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TheBandAndTheFloor_AtTwoBeats()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string comparison = Arg("-tavernFigureLight");
            string output = comparison ?? Arg("-tavernBandPlates");
            if (output == null) Assert.Ignore("Tavern band plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "TavernBandPlates");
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
            yield return _stage.FrameOn(ground, comparison == null ? WharfNightStage.PlateHeightPx : 540);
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
            Vector2 inside = ground + PlayerStands;
            if (body != null) body.position = inside;
            player.transform.position = inside;

            // The band, from the players' own routines.
            var players = new List<(VillagerRoutine villager, NpcBandActivityDef part)>();
            TavernBandDef band = null;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
            {
                if (v.Routine == null || v.Routine.Entries == null) continue;
                foreach (RoutineEntry e in v.Routine.Entries)
                    if (e.Doing is NpcBandActivityDef part)
                    {
                        players.Add((v, part));
                        band = part.Band;
                    }
            }
            Assert.That(players.Count, Is.EqualTo(5), "five players in the scene's villagers");
            Assert.IsNotNull(band);
            double secondsPerBeat = 60d / band.FallbackBpm;

            // A downbeat at 22:00 on the first evening, nudged to the middle of its first frame.
            double evening = (1.0 + MusicEveningHour / 24.0) * clock.Config.SecondsPerDay;
            double cycle = band.BeatsPerLoop * secondsPerBeat;
            double downbeat = Math.Ceiling(evening / cycle) * cycle + secondsPerBeat * 0.125;
            Assert.That(band.LoopPhase(null, downbeat) * band.BeatsPerLoop, Is.LessThan(0.25d));
            clock.SeekTo(downbeat);
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            yield return new WaitForSecondsRealtime(2f); // the lamps look at the clock once a real second

            if (comparison != null)
            {
                yield return CompareRoomLight(clock, comparison, ground, players);
#if UNITY_EDITOR
                string reference = Arg("-figureBaselineShader");
                if (reference != null) yield return CompareOtherPools(comparison, reference, player);
#endif
                yield break;
            }

            var report = new StringBuilder();
            report.Append("music clock set aside: the band keeps ").Append(band.FallbackBpm.ToString("F0", CultureInfo.InvariantCulture))
                  .Append(" bpm on the game clock\n");
            yield return Lens(1f);
#if UNITY_EDITOR
            if (Arg("-tavernFramePairs") is string skinPath)
            {
                yield return FramePairs(output, skinPath, clock, ground, downbeat, band);
                yield break;
            }
#endif
            double perDay = clock.Config.SecondsPerDay;
            if (Arg("-stageKitchen") != null)
            {
                var hidden = new List<Renderer>();
                void Hide(Transform root)
                {
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                        if (!r.forceRenderingOff)
                        {
                            r.forceRenderingOff = true;
                            hidden.Add(r);
                        }
                }
                Hide(player);
                foreach (var v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                    Hide(v.transform);
                double noon = 1.5 * perDay;
                Vector2 kitchen = ground + new Vector2(4.1f, 1.12f);
                Vector2 platform = ground + new Vector2(-2.75f, 2.85f);
                try
                {
                    yield return Still(clock, output, "room-noon", ground, noon, report);
                    yield return Lens(0.405f);
                    yield return Still(clock, output, "stage-noon", platform, noon, report);
                    yield return Lens(0.56f);
                yield return Still(clock, output, "kitchen-noon", kitchen, noon, report);
                }
                finally { foreach (var r in hidden) if (r) r.forceRenderingOff = false; }
                yield return Lens(0.3f);
                yield return Still(clock, output, "kitchen-cook", ground + new Vector2(4f, 2.9f), (1d + StoveHour / 24d) * perDay, report);
                if (Arg("-kitchenBeats") != null)
                {
                    var keeper = Array.Find(Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None),
                        v => v.Routine && v.Routine.Id == "routine.hubert_gaudet");
                    Assert.IsNotNull(keeper);
                    var npc = keeper.Routine.Npc;
                    var lengths = new TavernClipSchedule.SkinClipLengths(npc.Build.Visual.Skin);
                    var entry = Array.Find(keeper.Routine.Entries, e => e.StationId == "station.st_peters.tavern_stove");
                    var cook = (NpcBarKeeperActivityDef)entry.Doing;
                    foreach (var desired in new[] { "stirPot", "tasteSpoon" })
                    {
                        bool found = false;
                        for (double t = (1 + (entry.StartHour + .075) / 24) * perDay;
                             t < (1 + (entry.StartHour + .37) / 24) * perDay; t += .05)
                        {
                            if (!TavernClipSchedule.TryKeeperStep(cook.Tasks, cook.RestSeconds, t,
                                FigureKeyHash.Of(npc.Id), in lengths, out var key, out var scrub) ||
                                key != desired || scrub < .45f || scrub > .55f) continue;
                            yield return Still(clock, output, desired, ground + new Vector2(4f, 2.9f), t, report);
                            var mesh = keeper.GetComponent<CharacterFigurePresenter>().AshoreFigure;
                            Assert.AreEqual(desired, mesh.DrawnStateKey);
                            report.AppendLine(desired + " frame " + mesh.DrawnFrame);
                            found = true;
                            break;
                        }
                        Assert.IsTrue(found, desired);
                    }
                }
                yield return Lens(1f);
                yield return Still(clock, output, "01-taproom-night", ground, downbeat, report);
                yield return Lens(0.405f);
                yield return Still(clock, output, "stage-night", platform, downbeat, report);
                yield return Lens(0.56f);
                yield return Still(clock, output, "kitchen-night", kitchen, downbeat, report);
                Report(report, "the band", players, clock, band);
                File.WriteAllText(Path.Combine(output, "tavern-band.txt"), report.ToString());
                yield break;
            }
            yield return Still(clock, output, "00-taproom-by-day-game-lens", ground + TaproomLook, (1.0 + DayHour / 24.0) * perDay, report);
            yield return Still(clock, output, "05-taproom-1300-keeper-at-the-stove-game-lens", ground + TaproomLook,
                               (1.0 + StoveHour / 24.0) * perDay, report);
            yield return Still(clock, output, "06-taproom-evening-before-the-music-game-lens", ground + TaproomLook,
                               (1.0 + BeforeTheMusicHour / 24.0) * perDay, report);
            yield return Still(clock, output, "01-taproom-music-evening-game-lens", ground + TaproomLook, downbeat, report);
            Report(report, "the band", players, clock, band);

            yield return Lens(CloseLens);
            Vector2 bandAt = Centre(players);
            yield return Still(clock, output, "02-band-close-downbeat", bandAt + Vector2.up * CloseLookLift, downbeat, report);
            Report(report, "the band on the downbeat", players, clock, band);
            double halfBar = downbeat + 1.5 * secondsPerBeat;
            yield return Still(clock, output, "02-band-close-half-a-bar-later", bandAt + Vector2.up * CloseLookLift, halfBar, report);
            Report(report, "the band half a bar later", players, clock, band);

            // An occupied hold has two different bodies baked around one
            // moving origin. Photograph its own dancers, without lending the spots.
            if (Array.Exists(band.Dancers, spot => spot.TravelsInHold))
            {
                var pair = Array.FindAll(Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None),
                    v => v.Routine && (v.Routine.Id == "routine.lionel_cormier" || v.Routine.Id == "routine.bernadette_pitre"));
                Assert.AreEqual(2, pair.Length);
                yield return CheckTravellingHold(pair, band, clock, evening);
                MusicClocks.Current = Elsewhere;
                for (int i = 0; i < 3; i++)
                {
                    double when = downbeat + i * secondsPerBeat;
                    clock.SeekTo(when);
                    for (int j = 0; j < 4; j++) yield return null;
                    Vector2 centre = (pair[0].transform.position + pair[1].transform.position) * .5f;
                    yield return Still(clock, output, "04-waltz-" + i, centre + Vector2.up * CloseLookLift, when, report);
                    foreach (var v in pair)
                    {
                        Assert.IsTrue(v.GetComponent<NpcFigureStand>().TryGetFigureBeat(out string key, out _, out _, out _));
                        StringAssert.StartsWith("waltz", key);
                        report.AppendLine(v.Routine.Id + " " + key);
                    }
                }
                File.WriteAllText(Path.Combine(output, "tavern-band.txt"), report.ToString());
                yield break;
            }

            // The floor: four players lent the dance spots, in memory.
            var dancers = new List<(VillagerRoutine villager, NpcBandActivityDef part)>();
            foreach ((string lead, string follow2) in BorrowedCouples)
            {
                int couple = dancers.Count / 2;
                Lend(lead, band.Dancers, couple, DanceRole.Lead, band.AnchorStationId, dancers);
                Lend(follow2, band.Dancers, couple, DanceRole.Follow, band.AnchorStationId, dancers);
            }
            clock.SeekTo(downbeat);
            Time.timeScale = 1f;
            for (int i = 0; i < 10; i++) yield return null;
            Vector2 floorAt = Centre(dancers);
            yield return Still(clock, output, "04-dancers-close-downbeat", floorAt + Vector2.up * CloseLookLift, downbeat, report);
            Report(report, "the dancers on the downbeat (borrowed)", dancers, clock, band);
            yield return Still(clock, output, "04-dancers-close-next-beat", floorAt + Vector2.up * CloseLookLift,
                               downbeat + secondsPerBeat, report);
            Report(report, "the dancers one beat on (borrowed)", dancers, clock, band);
            yield return Lens(1f);
            yield return Still(clock, output, "03-taproom-with-the-borrowed-floor-game-lens", ground + TaproomLook, downbeat, report);

            File.WriteAllText(Path.Combine(output, "tavern-band.txt"), report.ToString());
        }

        // Hold the routines, pose, hearth and camera for all four renders. The native lens
        // deliberately has no separate figure target. The close lens must use it.
        IEnumerator CompareRoomLight(HiddenHarbours.Environment.GameClock clock, string output,
                                     Vector2 ground, List<(VillagerRoutine villager, NpcBandActivityDef part)> players)
        {
            var profile = LampPoolSystem.Instance.Profile;
            var rooms = Object.FindObjectsByType<RoomAmbient>(FindObjectsInactive.Include);
#if UNITY_EDITOR
            var previous = Array.ConvertAll(rooms, room => room.CaptureFigureLook);
            void SelectLook(int k)
            {
                foreach (var room in rooms) room.CaptureFigureLook = (LampShadowProfile.FigureLook)k;
            }
#else
            void SelectLook(int k) => Assert.Ignore("Room look overrides require the editor.");
#endif
            var report = new StringBuilder();
            string[] labels = { "NOW", "A", "B", "C" };
            try
            {
                yield return Lens(1f);
                foreach (double hour in new[] { 19.5, 22.0 })
                {
                    clock.SeekTo((97d + hour / 24d) * clock.Config.SecondsPerDay); // Hard Winter day 14
                    Time.timeScale = 1f;
                    Vector2 centre = ground + Vector2.up;
                    var cam = _stage.Camera;
                    cam.transform.position = new Vector3(centre.x, centre.y, cam.transform.position.z);
                    yield return new WaitForSecondsRealtime(2f);
                    MusicClocks.Current = Elsewhere;
                    Time.timeScale = 0f;
                    TickLight();
                    for (int i = 0; i < 6; i++) yield return null;
                    Grab(hour < 20 ? "1930" : "2200", false);
                }

                // Rotate the starting look each block. Exclude readback, PNG encoding and switch frames.
                var timer = new System.Diagnostics.Stopwatch();
                using (var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"))
                {
                    for (int pass = 0; pass < 4; pass++)
                        for (int j = 0; j < labels.Length; j++)
                        {
                            int k = (j + pass) % labels.Length;
                            SelectLook(k);
                            for (int i = 0; i < 4; i++) yield return null;
                            for (int i = 0; i < 12; i++)
                            {
                                timer.Restart();
                                yield return null;
                                timer.Stop();
                                long calls = draws.Valid ? draws.LastValue : 0;
#if UNITY_EDITOR
                                if (calls <= 0) calls = UnityEditor.UnityStats.drawCalls;
#endif
                                report.AppendLine(FormattableString.Invariant($"sample {labels[k]} {timer.Elapsed.TotalMilliseconds:F4} {calls}"));
                            }
                        }
                }
                yield return Lens(CloseLens);
                Vector2 band = Centre(players) + Vector2.up * CloseLookLift;
                _stage.Camera.transform.position = new Vector3(band.x, band.y, _stage.Camera.transform.position.z);
                MusicClocks.Current = Elsewhere;
                Time.timeScale = 0f;
                for (int i = 0; i < 6; i++) yield return null;
                Grab("band", true);
            }
            finally
            {
#if UNITY_EDITOR
                for (int i = 0; i < rooms.Length; i++)
                    if (rooms[i] != null) rooms[i].CaptureFigureLook = previous[i];
#endif
                Assert.AreEqual(LampShadowProfile.FigureLook.WarmFill, profile.RoomFigures);
                File.WriteAllText(Path.Combine(output, "measurements.txt"), report.ToString());
            }

            void Grab(string name, bool close)
            {
                // Presenters mark their figure children DontSave, excluded by FindObjectsByType.
                var figures = Resources.FindObjectsOfTypeAll<IsoCharacterFigureRenderer>();
                var block = new MaterialPropertyBlock();
                var show = typeof(RoomAmbient).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                var write = typeof(IsoCharacterFigureRenderer).GetMethod("WriteAshoreProperties", BindingFlags.Instance | BindingFlags.NonPublic);
                var cam = _stage.Camera;
                Assert.IsTrue(IsoFacetFigureTarget.FiguresLive);
                var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                try
                {
                    for (int k = 0; k < labels.Length; k++)
                    {
                        SelectLook(k);
                        foreach (var room in rooms)
                            if (room.isActiveAndEnabled) show.Invoke(room, null);
                        int lit = 0;
                        foreach (var figure in figures)
                        {
                            if (!figure.isActiveAndEnabled || !figure.gameObject.scene.isLoaded || figure.AshoreOverlay == null) continue;
                            write.Invoke(figure, null);
                            figure.AshoreOverlay.GetPropertyBlock(block);
                            var light = block.GetVector("_HHRoomFigure");
                            if (light.w <= 0f) continue;
                            lit++;
                            Assert.AreEqual(k >= 2, light.x > 0f);
                        }
                        report.AppendLine($"look {labels[k]} lit {lit} face lamps {Shader.GetGlobalFloat("_HHLampFaceCount")}");
                        Assert.AreEqual(k > 0 && RoomAmbient.Lit.Count > 0, lit > 0);
                        texture.LoadRawTextureData(_stage.Capture());
                        texture.Apply();
                        string id = name + "-" + labels[k];
                        File.WriteAllBytes(Path.Combine(output, id + ".png"), texture.EncodeToPNG());
                        var map = Shader.GetGlobalVector(IsoFacetFigureTarget.PixelMapId);
                        report.AppendLine($"{id} frame {Time.frameCount} hour {clock.HourOfDay:F3} at {cam.transform.position} half {cam.orthographicSize} grid {map} pools {LampPoolSystem.Instance.ActivePoolCount} rooms {RoomAmbient.Lit.Count}");
                        Assert.AreEqual(close, map.w > 1f, id);
                    }
                }
                finally { Object.DestroyImmediate(texture); }
            }
        }

#if UNITY_EDITOR
        // Use the supplied main shader on the player's live overlay, holding everything else
        // (including lamp flicker and water) in the same frame. A third draw proves visibility.
        IEnumerator CompareOtherPools(string output, string shaderPath, Transform player)
        {
            var baseline = UnityEditor.ShaderUtil.CreateShaderAsset(File.ReadAllText(shaderPath)
                .Replace("HiddenHarbours/IsoFacetOverlay", "Hidden/ReferenceFigureOverlay"));
            var report = new StringBuilder();
            try
            {
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(baseline));
                yield return Lens(1f);
                yield return Compare("store", "light.st_peters.doorstep_lantern_general_store", new Vector2(1f, -0.6f));
                yield return Compare("inside", "light.st_peters.doorstep_lantern_general_store", new Vector2(1f, 1.7f));
                Assert.IsTrue(GameObject.Find("generalStore").GetComponent<BuildingInterior>().IsInside);
                yield return Compare("street", "light.st_peters.lantern_post_green", new Vector2(-1.2f, -0.5f));
                yield return Compare("wharf", "lanternPost_1", new Vector2(-0.75f, -1.5f));
            }
            finally
            {
                Object.DestroyImmediate(baseline);
                File.WriteAllText(Path.Combine(output, "other-pools.txt"), report.ToString());
            }

            IEnumerator Compare(string place, string lampName, Vector2 offset)
            {
                var post = GameObject.Find(lampName);
                Assert.IsNotNull(post, lampName);
                var lamp = post.GetComponentInChildren<SceneLight>();
                Assert.IsNotNull(lamp, lampName);
                var at = lamp.WorldOrigin + offset;
                var body = player.GetComponent<Rigidbody2D>();
                if (body != null) body.position = at;
                player.position = at;
                var cam = _stage.Camera;
                cam.transform.position = new Vector3(at.x, at.y + 1f, cam.transform.position.z);
                Time.timeScale = 1f;
                yield return new WaitForSecondsRealtime(2f);
                Time.timeScale = 0f;
                TickLight();
                for (int i = 0; i < 6; i++) yield return null;

                Assert.AreEqual(0, RoomAmbient.Lit.Count, place);
                var figure = player.GetComponentInChildren<IsoCharacterFigureRenderer>();
                Assert.IsNotNull(figure, place);
                var overlay = figure.AshoreOverlay;
                Assert.IsTrue(overlay.enabled);
                var block = new MaterialPropertyBlock();
                overlay.GetPropertyBlock(block);
                Assert.AreEqual(Vector4.zero, block.GetVector("_HHRoomFigure"));
                float luma = LightMath.Luminance(Shader.GetGlobalColor("_DayNightTint"));
                Assert.IsTrue(LampPoolSystem.PoolsLight(lamp, luma, true, out _), lampName);
                Assert.Less(Vector2.Distance(player.position, lamp.WorldOrigin), lamp.ReachMetres);
                Assert.Greater(LampPoolSystem.Instance.ActivePoolCount, 0);
                var material = overlay.sharedMaterial;
                var current = material.shader;
                byte[] before, after, hidden;
                try
                {
                    material.shader = baseline;
                    before = _stage.Capture();
                    material.shader = current;
                    after = _stage.Capture();
                    overlay.enabled = false;
                    hidden = _stage.Capture();
                }
                finally
                {
                    overlay.enabled = true;
                    material.shader = current;
                }
                Assert.LessOrEqual(Shader.GetGlobalVector(IsoFacetFigureTarget.PixelMapId).w, 1f);
                int visible = 0, changed = 0;
                for (int i = 0; i < before.Length; i += 4)
                {
                    if (Different(after, hidden, i)) visible++;
                    if (Different(before, after, i)) changed++;
                }
                var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                try
                {
                    Write("main", before);
                    Write("B", after);
                }
                finally { Object.DestroyImmediate(texture); }
                report.AppendLine($"{place} frame {Time.frameCount} lamp {lamp.WorldOrigin} reach {lamp.ReachMetres} foot {player.position} pools {LampPoolSystem.Instance.ActivePoolCount} visible {visible} changed {changed}");
                Assert.Greater(visible, 0, place);
                Assert.Zero(changed, place);

                void Write(string version, byte[] data)
                {
                    texture.LoadRawTextureData(data);
                    texture.Apply();
                    File.WriteAllBytes(Path.Combine(output, $"{place}-{version}.png"), texture.EncodeToPNG());
                }
            }

            static bool Different(byte[] a, byte[] b, int i) =>
                a[i] != b[i] || a[i + 1] != b[i + 1] || a[i + 2] != b[i + 2];
        }
#endif

        void Lend(string routineId, NpcDanceActivityDef[] spots, int couple, DanceRole role, string stageStation,
                  List<(VillagerRoutine villager, NpcBandActivityDef part)> lent)
        {
            VillagerRoutine v = Array.Find(Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None),
                                           x => x.Routine != null && x.Routine.Id == routineId);
            Assert.IsNotNull(v, routineId + " is not in the scene");
            var coupleIds = new List<string>();
            foreach (NpcDanceActivityDef s in spots)
                if (!coupleIds.Contains(s.CoupleId)) coupleIds.Add(s.CoupleId);
            Assert.That(couple, Is.LessThan(coupleIds.Count), "a couple's spots for every borrowed pair");
            NpcDanceActivityDef spot = Array.Find(spots, s => s.CoupleId == coupleIds[couple] && s.Role == role);
            Assert.IsNotNull(spot);

            RoutineDef original = v.Routine;
            RoutineDef copy = Object.Instantiate(original);
            copy.name = original.name + " (dancing, plate only)";
            // The block he or she is in at the music evening's hour becomes the dance spot, at the stage.
            float[] hours = new float[copy.Entries.Length];
            for (int i = 0; i < hours.Length; i++) hours[i] = copy.Entries[i].StartHour;
            int at = RoutineSchedule.BlockIndexAt(MusicEveningHour, hours);
            Assert.That(at, Is.GreaterThanOrEqualTo(0), routineId + " has no block at the music evening's hour");
            copy.Entries[at].Doing = spot;
            copy.Entries[at].StationId = stageStation;
            copy.WeeklyDays = Array.Empty<RoutineWeeklyDay>();
            var stations = typeof(VillagerRoutine).GetField("_stations", BindingFlags.NonPublic | BindingFlags.Instance)
                                                  ?.GetValue(v) as RoutineStations;
            Assert.IsNotNull(stations, "the villager's stations");
            v.Configure(copy, stations, v.Lanes, v.GetComponent<SpriteRenderer>());
            _lent.Add((v, original, copy));
            lent.Add((v, null));
        }

        static Vector2 DrawnOrigin(VillagerRoutine routine)
        {
            var step = routine.GetComponent<NpcFigureStand>().FigureStepMetres;
            return (Vector2)routine.transform.position + new Vector2(step.x, step.y * IsoGround.GroundDepthScale);
        }

        static IEnumerator CheckTravellingHold(VillagerRoutine[] pair, TavernBandDef band,
                                               HiddenHarbours.Environment.GameClock clock, double evening)
        {
            // Walk in at 22:00 with the music starting at its top. Read what actually reached
            // the ashore meshes, including the transform the routine wrote this frame.
            var music = new PlateClock { VenueId = band.VenueId };
            for (int beat = 0; beat < 12; beat++)
            {
                music.Beat = beat + 0.125;
                clock.SeekTo(evening + music.Beat * 60d / band.FallbackBpm);
                for (int j = 0; j < 5; j++)
                {
                    MusicClocks.Current = music;
                    yield return null;
                }
                Assert.Less(Vector2.Distance(DrawnOrigin(pair[0]), DrawnOrigin(pair[1])), 0.0001f,
                            $"The hold opens on beat {beat}");
                foreach (var v in pair)
                {
                    var mesh = v.GetComponent<CharacterFigurePresenter>().AshoreFigure;
                    StringAssert.StartsWith("waltz", mesh.DrawnStateKey);
                    Assert.AreEqual(beat * 4, mesh.DrawnFrame, v.name);
                }
            }
        }

        static Vector2 Centre(List<(VillagerRoutine villager, NpcBandActivityDef part)> group)
        {
            Vector2 sum = Vector2.zero;
            foreach ((VillagerRoutine v, _) in group) sum += (Vector2)v.transform.position;
            return group.Count > 0 ? sum / group.Count : sum;
        }

        static void Report(StringBuilder report, string what, List<(VillagerRoutine villager, NpcBandActivityDef part)> group,
                           HiddenHarbours.Environment.GameClock clock, TavernBandDef band)
        {
            double phase = band.LoopPhase(null, clock.FlowSeconds);
            report.Append(string.Format(CultureInfo.InvariantCulture, "{0}: flow {1:F3} hour {2:F3} phase {3:F4} (beat {4:F2})\n",
                what, clock.FlowSeconds, clock.HourOfDay, phase, phase * band.BeatsPerLoop));
            foreach ((VillagerRoutine v, NpcBandActivityDef part) in group)
            {
                var stand = v.GetComponent<NpcFigureStand>();
                var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
                var presenter = v.GetComponentInChildren<CharacterFigurePresenter>();
                string key = null;
                float scrub = float.NaN;
                bool beat = stand != null && stand.TryGetFigureBeat(out key, out _, out scrub, out _);
                if (beat && figure != null && figure.DrawnStateKey == key)
                    Assert.That(figure.DrawnFrame, Is.EqualTo(TavernClipSchedule.FrameFromLoopPhase(phase, LoopFrames)),
                                v.Routine.Id + " is drawn on the band's beat");
                report.Append(string.Format(CultureInfo.InvariantCulture,
                    "  {0} [{1}] at ({2:F2}, {3:F2}) stand {4} {5} scrub {6:F3} drawn {7} f{8} lift {9} props {10} skin {11}\n",
                    v.Routine.Id, part != null ? part.Instrument.ToString() : "dancing",
                    v.transform.position.x, v.transform.position.y, beat ? "beat" : "none", key, scrub,
                    figure != null ? figure.DrawnStateKey : "-", figure != null ? figure.DrawnFrame : -1,
                    stand != null ? stand.FigureLiftPx : 0f,
                    presenter != null && presenter.ClipProps != null ? presenter.ClipProps.DrawnCount : 0,
                    presenter != null && presenter.Skin != null ? presenter.Skin.name : "-"));
            }
        }

        IEnumerator Still(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, double flow,
                          StringBuilder report)
        {
            clock.SeekTo(flow);
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            yield return new WaitForSecondsRealtime(2f);
            // The venue loop's clock is published again whenever the audio takes up the venue: note it, then set it
            // aside so the picture is the time it names.
            IMusicClock music = MusicClocks.Current;
            if (music != null && !ReferenceEquals(music, Elsewhere))
                report.Append(string.Format(CultureInfo.InvariantCulture,
                    "{0}: music clock seen ({1} in {2}, playing {3}, beat {4:F2}); set aside\n",
                    name, music.MusicId, music.VenueId, music.Playing, music.Beat));
            MusicClocks.Current = Elsewhere;
            Time.timeScale = 0f;
            TickLight();
            for (int i = 0; i < 4; i++) yield return null;
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            AssertFigurePixelTargetApplied(name);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            if (name.StartsWith("01-taproom", StringComparison.Ordinal) && Arg("-rig13Budget") != null)
            {
                var samples = new float[60];
                Time.timeScale = 1f;
                for (int i = -8; i < samples.Length; i++)
                {
                    clock.SeekTo(flow + (i + 8) / 60d);
                    yield return null;
                    if (i >= 0) samples[i] = Time.unscaledDeltaTime * 1000f;
                }
                Time.timeScale = 0f;
                clock.SeekTo(flow);
                for (int i = 0; i < 4; i++) yield return null;
                Array.Sort(samples);
                Debug.Log($"[tavern-cost] medianMs={samples[30]} p95Ms={samples[56]}");
            }
            report.Append(name).Append(": hour ").Append(clock.HourOfDay.ToString("F3", CultureInfo.InvariantCulture)).Append('\n');
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
        }

        /// <summary>The figures must be drawn on the art-pixel grid, as in play (see the tavern-life plates).</summary>
        static void AssertFigurePixelTargetApplied(string what)
        {
            if (!GameServices.FigurePixelTarget || !IsoFacetFigureTarget.FiguresLive) return;
            Assert.AreNotEqual(Vector4.zero, Shader.GetGlobalVector(IsoFacetFigureTarget.PixelMapId),
                what + ": figures are live but the figure pixel target did not apply to this render, so they " +
                "are drawn at screen resolution instead of on the art-pixel grid");
        }

        IEnumerator Lens(float widen)
        {
            // Only the reference resolution: the crop stays None, as the game camera ships.
            int referenceHeight = Mathf.RoundToInt(GameLensHalfHeight * 2f * widen * Read<int>("assetsPPU"));
            Write("refResolutionY", referenceHeight);
            Write("refResolutionX", Mathf.RoundToInt(referenceHeight * _stage.Camera.aspect));
            _lens.enabled = true;
            Time.timeScale = 1f;
            yield return null;
            yield return null;
        }

        T Read<T>(string property) => (T)_lens.GetType().GetProperty(property).GetValue(_lens);
        void Write(string property, object value) => _lens.GetType().GetProperty(property).SetValue(_lens, value);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            foreach ((VillagerRoutine v, RoutineDef original, RoutineDef copy) in _lent)
            {
                if (v != null)
                {
                    var stations = typeof(VillagerRoutine).GetField("_stations", BindingFlags.NonPublic | BindingFlags.Instance)
                                                          ?.GetValue(v) as RoutineStations;
                    v.Configure(original, stations, v.Lanes, v.GetComponent<SpriteRenderer>());
                }
                if (copy != null) Object.Destroy(copy);
            }
            _lent.Clear();
            MusicClocks.Current = _previousMusic;
            _previousMusic = null;
            if (_lens != null)
            {
                Write("refResolutionX", _refX);
                Write("refResolutionY", _refY);
                _lens.enabled = _lensEnabled;
                _lens = null;
            }
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _capturing = false;
            yield return null;
        }
    }
}
