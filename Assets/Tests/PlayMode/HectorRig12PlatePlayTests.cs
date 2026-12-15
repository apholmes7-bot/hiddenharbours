using System;
using System.Collections;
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
    /// <b>Hector Bernard moved to rig 12, in play.</b> An evidence run only, asked for on the command line with
    /// <c>-hectorRig12Plates &lt;dir&gt;</c>, skipped everywhere else (CI has no graphics device). At Nine Mile Creek his
    /// figure at Hector's Barrel is looked for at a few game hours of day 1 (the first hour it is drawn is the one
    /// framed), then framed at the game lens and at a 3x close. Every file name carries the rig revision the figure
    /// drew, so a run before the move and one after it give pairs at the same framing and game time. Nothing on disk
    /// changes. The method is the batch 4 plate's (<see cref="VillagersRig12Batch4PlatePlayTests"/>).
    /// </summary>
    public class HectorRig12PlatePlayTests
    {
        const string Key = "hector_bernard";
        const string Region = "NineMileCreek";
        const float GameLensHalfHeight = 7.03125f;
        const float CloseLens = 1f / 3f;
        const float LookLift = 0.55f;
        static readonly float[] Hours = { 10f, 14f, 18f };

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
        public IEnumerator Hector_InPlay_AtHisBarrel()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-hectorRig12Plates");
            if (output == null) Assert.Ignore("Hector's rig 12 plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "HectorRig12Plates");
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
            bool found = false;
            foreach (float hour in Hours)
            {
                double flow = (1.0 + hour / 24.0) * perDay;
                yield return Settle(clock, flow);
                IsoCharacterSprite figure = FindFigure();
                report.Append(string.Format(CultureInfo.InvariantCulture, "look {0} at {1:F2}: {2}\n", Key, hour,
                    figure == null ? "not drawn" : Describe(figure)));
                if (figure == null) continue;
                Vector2 at = (Vector2)figure.transform.position + Vector2.up * LookLift;
                string rig = RigOf(figure);
                string stamp = ((int)Math.Round(hour * 100f)).ToString("0000", CultureInfo.InvariantCulture);
                yield return Lens(1f);
                yield return Still(clock, output, $"{Key}-{stamp}-game-lens-{rig}", at, flow, report);
                yield return Lens(CloseLens);
                yield return Still(clock, output, $"{Key}-{stamp}-close3x-{rig}", at, flow, report);
                figure = FindFigure();
                report.Append(Key).Append(" framed: ").Append(figure == null ? "gone" : Describe(figure)).Append('\n');
                found = true;
                break;
            }
            report.Append(found ? "framed\n" : "not drawn at any hour looked at\n");
            File.WriteAllText(Path.Combine(output, $"hector-rig12-{Region}.txt"), report.ToString());
            Assert.IsTrue(found, "Hector was not drawn at any hour looked at:\n" + report);
        }

        static IsoCharacterSprite FindFigure()
        {
            string id = $"visual.{Key}_iso";
            foreach (IsoCharacterSprite s in Object.FindObjectsByType<IsoCharacterSprite>(FindObjectsSortMode.None))
            {
                if (s.Visual == null || s.Visual.Id != id || !s.isActiveAndEnabled) continue;
                return s;
            }
            return null;
        }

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
