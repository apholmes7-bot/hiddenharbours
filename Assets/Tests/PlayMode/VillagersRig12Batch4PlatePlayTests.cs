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
    /// <b>Villagers moved to rig 12, batch 4, in play.</b> An evidence run only, asked for on the command line with
    /// <c>-rig12Batch4Plates &lt;dir&gt;</c> (one case for St Peters, one for Nine Mile Creek), skipped
    /// everywhere else (CI has no graphics device). In the region, each villager of the batch who lives there is looked
    /// for on its own figure at a few game hours of day 1 (the first hour it is drawn is the one framed), then framed at
    /// the game lens and at a 3x close. In St Peters the taproom is also framed at 22:00 on a downbeat. Every file name
    /// carries the rig revision the figure drew, so a run before the move and one after it give pairs at the same
    /// framing and game time. Nothing on disk changes.
    /// </summary>
    public class VillagersRig12Batch4PlatePlayTests
    {
        const float GameLensHalfHeight = 7.03125f;
        const float CloseLens = 1f / 3f;
        const float MusicEveningHour = 22f;
        const float LookLift = 0.55f;
        static readonly Vector2 TaproomLook = new Vector2(-1.4f, 0.1f);
        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);

        // (key, region, hours to look at in order): the first hour the villager's figure is drawn is framed.
        static readonly (string key, string region, float[] hours)[] Villagers =
        {
            ("monique_landry", "StPeters", new[] { 14f, 16f, 18f, 12f, 9f, 5.9f }),
            ("alban_doucet", "StPeters", new[] { 10f, 12.5f, 16f }),
            ("wendell_arsenault", "NineMileCreek", new[] { 10f, 14f }),
            ("leo_arsenault", "NineMileCreek", new[] { 14f, 16f, 18f, 10f, 4.6f }),
            ("yvette_doiron", "NineMileCreek", new[] { 14f, 16f, 18f, 10f, 5.9f }),
            ("ross_macdonald", "NineMileCreek", new[] { 10f, 14f, 18f }),
            ("marie_gallant", "NineMileCreek", new[] { 14f, 16f, 18f, 10f, 7.1f }),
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

        [UnityTest, Timeout(1500000)]
        public IEnumerator Batch4_InPlay_StPeters() => Run("StPeters");

        [UnityTest, Timeout(1500000)]
        public IEnumerator Batch4_InPlay_NineMileCreek() => Run("NineMileCreek");

        IEnumerator Run(string region)
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-rig12Batch4Plates");
            if (output == null) Assert.Ignore("Rig 12 batch 4 plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(region, "Rig12Batch4Plates");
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
            Time.timeScale = 1f;

            Transform player = GameServices.PlayerTransform;
            Vector2 start = player != null ? (Vector2)player.position : Vector2.zero;
            yield return _stage.FrameOn(start);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            if (follow != null) follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;

            double perDay = clock.Config.SecondsPerDay;
            var report = new StringBuilder();
            var missing = new List<string>();

            foreach ((string key, string home, float[] hours) in Villagers)
            {
                if (home != region) continue;
                bool found = false;
                foreach (float hour in hours)
                {
                    double flow = (1.0 + hour / 24.0) * perDay;
                    yield return Settle(clock, flow);
                    IsoCharacterSprite figure = FindFigure(key);
                    report.Append(string.Format(CultureInfo.InvariantCulture, "look {0} at {1:F2}: {2}\n", key, hour,
                        figure == null ? "not drawn" : Describe(figure)));
                    if (figure == null) continue;
                    Vector2 at = (Vector2)figure.transform.position + Vector2.up * LookLift;
                    string rig = RigOf(figure);
                    string stamp = ((int)Math.Round(hour * 100f)).ToString("0000", CultureInfo.InvariantCulture);
                    yield return Lens(1f);
                    yield return Still(clock, output, $"{key}-{stamp}-game-lens-{rig}", at, flow, report);
                    yield return Lens(CloseLens);
                    yield return Still(clock, output, $"{key}-{stamp}-close3x-{rig}", at, flow, report);
                    figure = FindFigure(key);
                    report.Append(key).Append(" framed: ").Append(figure == null ? "gone" : Describe(figure)).Append('\n');
                    found = true;
                    break;
                }
                if (!found) missing.Add(key);
            }

            if (region == "StPeters")
            {
                GameObject tavern = GameObject.Find("tavern");
                Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
                Vector2 ground = tavern.transform.position;
                if (player != null)
                {
                    var body = player.GetComponent<Rigidbody2D>();
                    Vector2 inside = ground + PlayerStands;
                    if (body != null) body.position = inside;
                    player.position = inside;
                }
                TavernBandDef band = null;
                foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                    if (v.Routine?.Entries != null)
                        foreach (RoutineEntry e in v.Routine.Entries)
                            if (e.Doing is NpcBandActivityDef part) band = part.Band;
                Assert.IsNotNull(band, "the band's def, from a player's routine");
                double secondsPerBeat = 60d / band.FallbackBpm;
                double evening = (1.0 + MusicEveningHour / 24.0) * perDay;
                double cycle = band.BeatsPerLoop * secondsPerBeat;
                double downbeat = Math.Ceiling(evening / cycle) * cycle + secondsPerBeat * 0.125;
                yield return Settle(clock, downbeat);
                yield return Lens(1f);
                yield return Still(clock, output, "tavern-2200-game-lens", ground + TaproomLook, downbeat, report);
                foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                {
                    var sprite = v.GetComponentInChildren<IsoCharacterSprite>();
                    if (v.isActiveAndEnabled && sprite != null && ((Vector2)v.transform.position - ground).magnitude < 9f)
                        report.Append("tavern 22:00 ").Append(v.Routine != null ? v.Routine.Id : "-").Append(": ")
                              .Append(Describe(sprite)).Append('\n');
                }
            }

            report.Append("not drawn at any hour looked at: ").Append(missing.Count == 0 ? "none" : string.Join(", ", missing)).Append('\n');
            File.WriteAllText(Path.Combine(output, $"rig12-batch-4-{region}.txt"), report.ToString());
        }

        static IsoCharacterSprite FindFigure(string key)
        {
            string id = $"visual.{key}_iso";
            foreach (IsoCharacterSprite s in Object.FindObjectsByType<IsoCharacterSprite>(FindObjectsSortMode.None))
            {
                if (s.Visual == null || s.Visual.Id != id || !s.isActiveAndEnabled) continue;
                return s;
            }
            return null;
        }

        /// <summary>The mesh figure drawn for this sprite: aboard a hull it hangs under the hull's posed mesh, so it
        /// is read through the presenter; ashore it is a child of the sprite.</summary>
        static IsoCharacterFigureRenderer FigureOf(IsoCharacterSprite s)
        {
            var presenter = s.GetComponent<CharacterFigurePresenter>();
            if (presenter != null && presenter.Figure != null) return presenter.Figure;
            if (presenter != null && presenter.AshoreFigure != null) return presenter.AshoreFigure;
            return s.GetComponent<IsoCharacterFigureRenderer>() ?? s.GetComponentInChildren<IsoCharacterFigureRenderer>();
        }

        static string RigOf(IsoCharacterSprite s)
        {
            var figure = FigureOf(s);
            return figure != null && figure.SkinDef != null ? "rig" + figure.SkinDef.SourceRigRevision : "rig-none";
        }

        static string Describe(IsoCharacterSprite s)
        {
            var figure = FigureOf(s);
            return string.Format(CultureInfo.InvariantCulture, "{0} at ({1:F2}, {2:F2}) skin {3} rev {4} drawn {5} f{6}",
                s.gameObject.name, s.transform.position.x, s.transform.position.y,
                figure != null && figure.SkinDef != null ? figure.SkinDef.Id : "-",
                figure != null && figure.SkinDef != null ? figure.SkinDef.SourceRigRevision : "-",
                figure != null ? figure.DrawnStateKey : "-", figure != null ? figure.DrawnFrame : -1);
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
