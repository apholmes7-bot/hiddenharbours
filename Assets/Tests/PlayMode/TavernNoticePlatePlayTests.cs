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
    /// <b>The room notices.</b> An evidence run only, asked for with <c>-tavernNoticePlates &lt;dir&gt;</c> and
    /// skipped everywhere else (CI has no graphics device). The player stands in the taproom; the clock runs in real
    /// time through the evening while villagers walk in by their own routines, and the game's camera at half the
    /// game's lens takes the room before each arrival, with heads turned, and after they have turned back (the
    /// shipped numbers); then, with the mug chance raised to one for the picture only, a regular raising his mug at
    /// an arrival; then, with the band playing, a player's glance on a bar line. Each strip has a sidecar naming,
    /// for every frame, the game time and each person's glance weight and clip.
    /// </summary>
    public class TavernNoticePlatePlayTests
    {
        const string Region = "StPeters";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;
        const float CloseLens = 0.5f;
        /// <summary>The crop round the room, screen pixels at the capture's size, and the gap between cells.</summary>
        const int CropW = 1280, CropH = 1040, SheetGap = 6;
        /// <summary>Hours watched for arrivals: Eileen is due at table B at 19:45 and Basil is on his stool from
        /// 17:30; Junior, Lionel and Bernadette come in for 20:15 and Marguerite for 20:28.</summary>
        const double WatchFromHour = 19.3, FirstStripUntilHour = 20.15, MugStripUntilHour = 21.2;
        /// <summary>When the band has settled on the stage.</summary>
        const double BandHour = 21.75;
        /// <summary>The flow seconds between rolling "before" frames.</summary>
        const double RollSeconds = 0.35;

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _capturing;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;
        HiddenHarbours.Environment.GameClock _clock;
        Vector2 _ground;
        RoomGlanceBoard _board;
        RoomGlanceDef _shippedDef;
        IRoofedRoom _room;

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

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheRoomTurnsToTheDoor_AMugIsRaised_TheBandGlancesOnABar()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-tavernNoticePlates");
            if (output == null) Assert.Ignore("Tavern-notice plates are an explicitly requested GPU evidence run.");
            yield return Open(output);
            _board = RoomGlanceInstaller.Board;
            Assert.IsNotNull(_board, "no glance board installed (Resources/RoomGlances missing?)");
            _shippedDef = _board.Def;

            var report = new StringBuilder();
            yield return Lens(CloseLens);
            _clock.SeekTo((1.0 + WatchFromHour / 24.0) * _clock.Config.SecondsPerDay);
            _clock.IsPaused = false;
            Time.timeScale = 1f;
            for (int i = 0; i < 10; i++) yield return null;

            // A: the shipped numbers, the first villager in.
            report.Append("A: shipped numbers (glance chance ").Append(_shippedDef.ArrivalGlanceChance.ToString(CultureInfo.InvariantCulture))
                  .Append(", mug chance ").Append(_shippedDef.MugRaiseChance.ToString(CultureInfo.InvariantCulture)).Append(")\n");
            yield return Arrival(output, "a-villager-walks-in", FirstStripUntilHour, false, report);

            // B: the mug chance raised to one for this picture only (a copy of the asset, never written back).
            RoomGlanceDef sure = Object.Instantiate(_shippedDef);
            sure.MugRaiseChance = 1f;
            _board.Def = sure;
            report.Append("B: mug chance 1 for the picture (the asset ships ").Append(_shippedDef.MugRaiseChance.ToString(CultureInfo.InvariantCulture)).Append(")\n");
            yield return Arrival(output, "b-mug-raised", MugStripUntilHour, true, report);
            _board.Def = _shippedDef;
            Object.Destroy(sure);

            // C: the band, the shipped numbers.
            _clock.SeekTo((1.0 + BandHour / 24.0) * _clock.Config.SecondsPerDay);
            for (int i = 0; i < 10; i++) yield return null;
            yield return new WaitForSecondsRealtime(3f);
            yield return BarGlance(output, "c-band-glance-on-a-bar-line", report);

            File.WriteAllText(Path.Combine(output, "tavern-notice.txt"), report.ToString());
        }

        // ----------------------------------------------------------------------------------- arrivals

        IEnumerator Arrival(string output, string name, double untilHour, bool wantRaiser, StringBuilder report)
        {
            double seenUpTo = _board.Arrivals.Count > 0 ? _board.Arrivals[_board.Arrivals.Count - 1].At : double.NegativeInfinity;
            byte[] rolling = null;
            string rollingNote = null;
            double rolledAt = double.NegativeInfinity;
            while (_clock.HourOfDay < untilHour)
            {
                double now = _clock.FlowSeconds;
                RoomGlanceBoard.Arrival found = default;
                bool got = false;
                for (int i = 0; i < _board.Arrivals.Count; i++)
                {
                    RoomGlanceBoard.Arrival a = _board.Arrivals[i];
                    if (a.At <= seenUpTo || !ReferenceEquals(a.Room, _room) || a.ArriverKey == null) continue;
                    seenUpTo = a.At;
                    if (wantRaiser && a.RaiserKey == null)
                    {
                        report.Append("  ").Append(a.ArriverKey).Append(" came in at hour ").Append(Hour(a.At))
                              .Append(" with nobody eligible to raise a mug; waiting for the next\n");
                        continue;
                    }
                    found = a;
                    got = true;
                }
                if (got)
                {
                    yield return Strip(output, name, found, rolling, rollingNote, report);
                    yield break;
                }
                if (now - rolledAt >= RollSeconds)
                {
                    rolling = CaptureRoom();
                    rollingNote = Line("before", now);
                    rolledAt = now;
                }
                yield return null;
            }
            report.Append(name).Append(": no arrival seen before hour ").Append(untilHour.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        IEnumerator Strip(string output, string name, RoomGlanceBoard.Arrival a, byte[] before, string beforeNote,
                          StringBuilder report)
        {
            report.Append(name).Append(": ").Append(a.ArriverKey).Append(" came in at hour ").Append(Hour(a.At))
                  .Append(" (flow ").Append(a.At.ToString("F3", CultureInfo.InvariantCulture)).Append("), raiser ")
                  .Append(a.RaiserKey ?? "none").Append('\n');
            var cells = new List<byte[]>();
            if (before != null) { cells.Add(before); report.Append("  ").Append(beforeNote); }

            double[] after;
            if (a.RaiserKey != null)
            {
                double start = a.At + RoomGlanceBoard.StaggerSeconds(FigureKeyHash.Of(a.RaiserKey), a.Index, _board.Def);
                report.Append("  the raiser's toast starts at flow ").Append(start.ToString("F3", CultureInfo.InvariantCulture)).Append('\n');
                after = new[] { start + 0.25, start + 0.7, start + 1.2, start + 1.8, a.At + RoomGlanceBoard.ArrivalMemorySeconds(_board.Def) + 0.6 };
            }
            else
            {
                after = new[] { a.At + 1.35, a.At + RoomGlanceBoard.ArrivalMemorySeconds(_board.Def) + 0.6 };
            }
            string[] labels = a.RaiserKey != null
                ? new[] { "toast 1", "toast 2", "toast 3", "toast 4", "returned" }
                : new[] { "heads turned", "returned" };
            for (int k = 0; k < after.Length; k++)
            {
                while (_clock.FlowSeconds < after[k]) yield return null;
                cells.Add(CaptureRoom());
                report.Append("  ").Append(Line(labels[k], _clock.FlowSeconds));
            }
            WriteSheet(Path.Combine(output, name + ".png"), cells);
        }

        // ------------------------------------------------------------------------------------- the band

        IEnumerator BarGlance(string output, string name, StringBuilder report)
        {
            RoomGlanceDef def = _board.Def;
            TavernBandDef band = def.Band;
            Assert.IsNotNull(band);
            // A player who is not the lead, on the stage now.
            NpcFigureStand player = null;
            foreach (NpcFigureStand s in Object.FindObjectsByType<NpcFigureStand>(FindObjectsSortMode.None))
            {
                if (!s.TryGetFigureBeat(out string clip, out _, out _, out _)) continue;
                foreach (NpcBandActivityDef part in band.Players)
                    if (part != null && part != def.LeadPart && part.StateKey == clip) { player = s; break; }
                if (player != null) break;
            }
            if (player == null) { report.Append(name).Append(": no band player on the stage at hour ").Append(Hour(_clock.FlowSeconds)).Append('\n'); yield break; }
            uint hash = FigureKeyHash.Of(player.FigureKey);
            long bar = RoomGlanceBoard.BarAt(band, MusicClocks.Current, def.FallbackBeatsPerBar, _clock.FlowSeconds, out _, out _);
            long target = bar + 2;
            while (!RoomGlanceBoard.GlancesOnBar(hash, target, def.PlayerGlanceChancePerBar)) target++;
            IMusicClock music = MusicClocks.Current;
            report.Append(name).Append(": ").Append(player.FigureKey).Append(" glances on bar ").Append(target)
                  .Append(" (now bar ").Append(bar).Append("; music ")
                  .Append(music != null && music.Playing ? "playing, its own bars" : "not heard, the band's tempo").Append(")\n");

            var cells = new List<byte[]>();
            bool gotBefore = false, gotLine = false, gotTurned = false;
            while (true)
            {
                long now = RoomGlanceBoard.BarAt(band, MusicClocks.Current, def.FallbackBeatsPerBar, _clock.FlowSeconds,
                                                 out double into, out double perBeat);
                double barSeconds = perBeat * (music != null && music.Playing && music.BeatsPerBar > 0 ? music.BeatsPerBar : def.FallbackBeatsPerBar);
                if (now > target + 1) break;
                if (!gotBefore && now == target - 1 && into >= barSeconds - 0.45)
                {
                    cells.Add(CaptureRoom()); gotBefore = true;
                    report.Append("  ").Append(Line("before the bar line", _clock.FlowSeconds));
                }
                else if (!gotLine && now == target && into >= 0.12)
                {
                    cells.Add(CaptureRoom()); gotLine = true;
                    report.Append("  ").Append(Line("on the bar line", _clock.FlowSeconds));
                }
                else if (!gotTurned && now == target && into >= 0.75)
                {
                    cells.Add(CaptureRoom()); gotTurned = true;
                    report.Append("  ").Append(Line("turned", _clock.FlowSeconds));
                }
                else if (now == target + 1 && into >= 0.4)
                {
                    cells.Add(CaptureRoom());
                    report.Append("  ").Append(Line("back to the instrument (next bar)", _clock.FlowSeconds));
                    break;
                }
                yield return null;
            }
            WriteSheet(Path.Combine(output, name + ".png"), cells);
        }

        // ------------------------------------------------------------------------------------- helpers

        string Hour(double flow) =>
            ((flow / _clock.Config.SecondsPerDay % 1.0) * 24.0).ToString("F3", CultureInfo.InvariantCulture);

        /// <summary>One line naming the frame's game time and, for everyone under the roof, their glance weight and
        /// the clip drawn.</summary>
        string Line(string label, double flow)
        {
            var sb = new StringBuilder();
            sb.Append(label).Append(" @ hour ").Append(Hour(flow)).Append(" flow ").Append(flow.ToString("F3", CultureInfo.InvariantCulture)).Append(":");
            foreach (NpcFigureStand s in Object.FindObjectsByType<NpcFigureStand>(FindObjectsSortMode.None))
            {
                if (!_room.Covers(s.transform.position)) continue;
                var presenter = s.GetComponentInChildren<CharacterFigurePresenter>();
                var figure = s.GetComponentInChildren<IsoCharacterFigureRenderer>();
                sb.Append(' ').Append(s.FigureKey).Append('[')
                  .Append(presenter != null ? presenter.FigureLife.GlanceWeight.ToString("F2", CultureInfo.InvariantCulture) : "-")
                  .Append(' ').Append(figure != null ? figure.DrawnStateKey : "-").Append(']');
            }
            return sb.Append('\n').ToString();
        }

        byte[] CaptureRoom()
        {
            _stage.Camera.transform.position = new Vector3(_ground.x, _ground.y + 0.8f, _stage.Camera.transform.position.z);
            TickLight();
            byte[] frame = _stage.Capture();
            var full = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            full.LoadRawTextureData(frame);
            full.Apply();
            int w = Mathf.Min(CropW, _stage.Width), h = Mathf.Min(CropH, _stage.Height);
            int x0 = (_stage.Width - w) / 2, y0 = (_stage.Height - h) / 2;
            var crop = new Texture2D(w, h, TextureFormat.RGBA32, false);
            crop.SetPixels(full.GetPixels(x0, y0, w, h));
            crop.Apply();
            byte[] png = crop.EncodeToPNG();
            Object.DestroyImmediate(full);
            Object.DestroyImmediate(crop);
            return png;
        }

        static void WriteSheet(string path, List<byte[]> pngs)
        {
            if (pngs.Count == 0) return;
            var cells = new List<Texture2D>();
            foreach (byte[] p in pngs)
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.LoadImage(p);
                cells.Add(t);
            }
            int w = cells[0].width, h = cells[0].height;
            int cols = Mathf.Max(1, Mathf.Min(cells.Count, (4000 - SheetGap) / (w + SheetGap)));
            int rows = (cells.Count + cols - 1) / cols;
            var sheet = new Texture2D(cols * w + (cols + 1) * SheetGap, rows * h + (rows + 1) * SheetGap, TextureFormat.RGBA32, false);
            var fill = new Color32[sheet.width * sheet.height];
            for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(24, 24, 24, 255);
            sheet.SetPixels32(fill);
            for (int i = 0; i < cells.Count; i++)
            {
                int col = i % cols, row = rows - 1 - i / cols;
                sheet.SetPixels(SheetGap + col * (w + SheetGap), SheetGap + row * (h + SheetGap), w, h, cells[i].GetPixels());
            }
            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            foreach (Texture2D t in cells) Object.DestroyImmediate(t);
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
        }

        /// <summary>The region loaded, the opening skipped, the clock paused, the camera's follow off and its lens
        /// read, the player stood inside the taproom (so the cutaway shows the room, as in play).</summary>
        IEnumerator Open(string output)
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "TavernNoticePlates");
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

            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
            _room = tavern.GetComponent<BuildingInterior>();
            Assert.IsNotNull(_room, "the tavern has no BuildingInterior");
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
            Vector2 inside = ground + new Vector2(0f, 0.6f);
            if (body != null) body.position = inside;
            player.transform.position = inside;
            _clock = clock;
            _ground = ground;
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
            if (_board != null && _shippedDef != null) _board.Def = _shippedDef;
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
