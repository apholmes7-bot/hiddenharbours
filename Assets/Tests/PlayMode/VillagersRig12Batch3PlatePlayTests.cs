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
    /// <b>Villagers moved to rig 12, batch 3, in play.</b> An evidence run only, asked for on the command line with
    /// <c>-rig12Batch3Plates &lt;dir&gt;</c> and skipped everywhere else (CI has no graphics device). St Peters with the
    /// player inside the tavern by the street door; Marguerite LeBlanc, Bernadette Pitre and Lionel Cormier (the two
    /// Nine Mile Creek visitors) each framed on their own figure at 21:00, before the band, at the game lens and at a
    /// 3x close; Marguerite also on the green at 19:00; then the taproom and the dance floor at 22:00 on a downbeat.
    /// Every file name carries the rig revision the villager's figure drew, so a run before the move and one after
    /// it give pairs at the same framing and game time. Nothing on disk changes.
    /// </summary>
    public class VillagersRig12Batch3PlatePlayTests
    {
        const string Region = "StPeters";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;
        const float CloseLens = 1f / 3f;
        const float FloorCloseLens = 0.5f;
        const float BeforeTheBandHour = 21f, OnTheGreenHour = 19f, MusicEveningHour = 22f;
        const float LookLift = 0.55f;
        static readonly Vector2 TaproomLook = new Vector2(-1.4f, 0.1f);
        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);

        static readonly (string key, string routine)[] Villagers =
        {
            ("marguerite_leblanc", "routine.marguerite_leblanc"),
            ("bernadette_pitre", "routine.bernadette_pitre"),
            ("lionel_cormier", "routine.lionel_cormier"),
        };

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _capturing;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;

        static readonly IMusicClock Elsewhere = new ElsewhereClock();

        sealed class ElsewhereClock : IMusicClock
        {
            public string MusicId => "music.plate_elsewhere";
            public string VenueId => "venue.plate_elsewhere";
            public bool Playing => true;
            public float Bpm => 0f;
            public int BeatsPerBar => 0;
            public int LoopBeats => 0;
            public double Beat => 0d;
            public double BeatsSinceStart => 0d;
            public int BeatInBar => 0;
            public int Bar => 0;
            public long Passes => 0;
            public bool Captured => false;
            public double PhaseOver(double cycleBeats) => 0d;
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
        public IEnumerator Batch3_InPlay_BeforeTheBand_AndTheFloorAt2200()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-rig12Batch3Plates");
            if (output == null) Assert.Ignore("Rig 12 batch 3 plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "Rig12Batch3Plates");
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
            Vector2 inside = ground + PlayerStands;
            if (body != null) body.position = inside;
            player.transform.position = inside;

            TavernBandDef band = null;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                if (v.Routine?.Entries != null)
                    foreach (RoutineEntry e in v.Routine.Entries)
                        if (e.Doing is NpcBandActivityDef part) band = part.Band;
            Assert.IsNotNull(band, "the band's def, from a player's routine");
            double perDay = clock.Config.SecondsPerDay;
            double secondsPerBeat = 60d / band.FallbackBpm;
            double evening = (1.0 + MusicEveningHour / 24.0) * perDay;
            double cycle = band.BeatsPerLoop * secondsPerBeat;
            double downbeat = Math.Ceiling(evening / cycle) * cycle + secondsPerBeat * 0.125;

            var report = new StringBuilder();
            var missing = new List<string>();

            // Each villager on its own figure at 21:00, before the band: the game lens, then a 3x close.
            double beforeTheBand = (1.0 + BeforeTheBandHour / 24.0) * perDay;
            yield return Settle(clock, beforeTheBand);
            foreach ((string key, string routine) in Villagers)
            {
                VillagerRoutine v = Find(routine);
                if (v == null || !v.isActiveAndEnabled) { missing.Add(routine + " at 21:00"); continue; }
                Vector2 at = (Vector2)v.transform.position + Vector2.up * LookLift;
                string rig = RigOf(v);
                yield return Lens(1f);
                yield return Still(clock, output, $"{key}-2100-game-lens-{rig}", at, beforeTheBand, report);
                yield return Lens(CloseLens);
                yield return Still(clock, output, $"{key}-2100-close3x-{rig}", at, beforeTheBand, report);
                Report(report, key + " at 21:00", v);
            }

            // Marguerite on the green at 19:00 (her block 18:00 to 20:28), standing out of doors in the dusk.
            double onTheGreen = (1.0 + OnTheGreenHour / 24.0) * perDay;
            yield return Settle(clock, onTheGreen);
            {
                VillagerRoutine v = Find(Villagers[0].routine);
                if (v == null || !v.isActiveAndEnabled) missing.Add(Villagers[0].routine + " at 19:00");
                else
                {
                    Vector2 at = (Vector2)v.transform.position + Vector2.up * LookLift;
                    string rig = RigOf(v);
                    yield return Lens(1f);
                    yield return Still(clock, output, $"{Villagers[0].key}-1900-green-game-lens-{rig}", at, onTheGreen, report);
                    yield return Lens(CloseLens);
                    yield return Still(clock, output, $"{Villagers[0].key}-1900-green-close3x-{rig}", at, onTheGreen, report);
                    Report(report, Villagers[0].key + " at 19:00", v);
                }
            }

            // The taproom and the floor at 22:00, on a downbeat.
            yield return Settle(clock, downbeat);
            yield return Lens(1f);
            yield return Still(clock, output, "tavern-2200-game-lens", ground + TaproomLook, downbeat, report);
            var onTheFloor = new List<VillagerRoutine>();
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
            {
                var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
                if (v.isActiveAndEnabled && figure != null && figure.DrawnStateKey != null &&
                    figure.DrawnStateKey.StartsWith("dance", StringComparison.Ordinal))
                    onTheFloor.Add(v);
            }
            Vector2 floorAt = Vector2.zero;
            if (onTheFloor.Count > 0)
            {
                foreach (VillagerRoutine v in onTheFloor) floorAt += (Vector2)v.transform.position;
                floorAt /= onTheFloor.Count;
            }
            else floorAt = ground + TaproomLook;
            yield return Lens(FloorCloseLens);
            yield return Still(clock, output, "tavern-2200-floor-close", floorAt + Vector2.up * LookLift, downbeat, report);
            report.Append(onTheFloor.Count).Append(" figure(s) drawing a dance clip at 22:00\n");
            foreach ((string key, string routine) in Villagers)
            {
                VillagerRoutine v = Find(routine);
                if (v == null || !v.isActiveAndEnabled) { missing.Add(routine + " at 22:00"); continue; }
                Report(report, key + " at 22:00", v);
            }
            foreach (VillagerRoutine v in onTheFloor) Report(report, "on the floor", v);

            report.Append("not drawn: ").Append(missing.Count == 0 ? "none" : string.Join(", ", missing)).Append('\n');
            File.WriteAllText(Path.Combine(output, "rig12-batch-3.txt"), report.ToString());
            Assert.IsEmpty(missing, "villagers not drawn where the plate frames them");
        }

        static VillagerRoutine Find(string routineId) =>
            Array.Find(Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                       x => x.Routine != null && x.Routine.Id == routineId);

        static string RigOf(VillagerRoutine v)
        {
            var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
            return figure != null && figure.SkinDef != null ? "rig" + figure.SkinDef.SourceRigRevision : "rig-none";
        }

        static void Report(StringBuilder report, string what, VillagerRoutine v)
        {
            var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
            var stand = v.GetComponent<NpcFigureStand>();
            report.Append(string.Format(CultureInfo.InvariantCulture,
                "{0}: {1} visitor {2} at ({3:F2}, {4:F2}) skin {5} rev {6} drawn {7} f{8} lift {9}\n",
                what, v.Routine.Id, v.IsVisitor, v.transform.position.x, v.transform.position.y,
                figure != null && figure.SkinDef != null ? figure.SkinDef.Id : "-",
                figure != null && figure.SkinDef != null ? figure.SkinDef.SourceRigRevision : "-",
                figure != null ? figure.DrawnStateKey : "-", figure != null ? figure.DrawnFrame : -1,
                stand != null ? stand.FigureLiftPx : 0f));
        }

        IEnumerator Settle(HiddenHarbours.Environment.GameClock clock, double flow)
        {
            clock.SeekTo(flow);
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            yield return new WaitForSecondsRealtime(2f); // the lamps look at the clock once a real second
            MusicClocks.Current = Elsewhere;
        }

        IEnumerator Still(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, double flow,
                          StringBuilder report)
        {
            clock.SeekTo(flow);
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            yield return new WaitForSecondsRealtime(2f);
            MusicClocks.Current = Elsewhere;
            Time.timeScale = 0f;
            TickLight();
            for (int i = 0; i < 4; i++) yield return null;
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            report.Append(name).Append(": hour ").Append(clock.HourOfDay.ToString("F3", CultureInfo.InvariantCulture))
                  .Append(" camera (").Append(at.x.ToString("F2", CultureInfo.InvariantCulture)).Append(", ")
                  .Append(at.y.ToString("F2", CultureInfo.InvariantCulture)).Append(")\n");
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
        }

        IEnumerator Lens(float widen)
        {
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
