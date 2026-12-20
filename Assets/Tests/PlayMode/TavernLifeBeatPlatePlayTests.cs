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
    /// <b>Tavern life, pass 1: the five-piece band, a villager sitting down, and listeners on the beat.</b> An evidence
    /// run only, asked for on the command line with <c>-tavernLifeBeatPlates &lt;dir&gt;</c> and skipped everywhere else
    /// (CI has no graphics device; the pictures are for a person to look at). The game's own camera, uncropped:
    /// <list type="bullet">
    /// <item>the room at 21:40 at the game lens, and the band close at half the lens, five players on the stage;</item>
    /// <item>four frames of Eileen sitting down at the door table at her midday block, from the instant her walk
    /// ends to the seated pose, the camera still;</item>
    /// <item>two listeners on beats 1, 2 and 3 of a bar of the waltz: Marguerite at the door table, whose evening it is,
    /// and a second listener LENT a seat for the picture (her routine is copied in memory, the block she is in
    /// at the band's hour swapped for the seat she sat in before it; nothing on disk changes), because in the game Marguerite is the only
    /// villager seated while the band plays.</item>
    /// </list>
    /// The music's own clock is set aside for the run (as the band plates do), so the band and the listeners keep the
    /// waltz's tempo on the paused game clock and every picture is a pure function of the time it names.
    /// </summary>
    public class TavernLifeBeatPlatePlayTests
    {
        const string Region = "StPeters";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;
        const float CloseLens = 0.5f;
        const float RoomHour = 21f + 40f / 60f;
        /// <summary>Five minutes on: the day's jitter can still have the last player a step from his stool at 21:40.</summary>
        const float RoomSettledHour = 21f + 45f / 60f;
        static readonly Vector2 TaproomLook = new Vector2(-1.4f, 0.1f);
        const float CloseLookLift = 0.55f;
        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);
        const int LoopFrames = 24;
        const string Sitter = "routine.eileen_doiron";
        const float SitterAround = 12.25f;
        const string Listener = "routine.marguerite_leblanc";
        /// <summary>Who is lent the door table's other stool for the listeners' picture, in order of preference: a villager
        /// with no part in the evening first; Bernadette (a dancer, couple A left a dancer short in that picture) last.</summary>
        static readonly string[] LentListeners = { "routine.odile_marchand", "routine.alban_doucet", "routine.bernadette_pitre" };
        const string LentSeat = "station.st_peters.tavern_table_b";
        const int DaysSearched = 120;

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _capturing;
        string _reportPath;
        string _lentSeat;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;
        readonly List<(VillagerRoutine villager, RoutineDef original, RoutineDef copy)> _lent =
            new List<(VillagerRoutine, RoutineDef, RoutineDef)>();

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
        public IEnumerator TheBandOfFive_ASitDown_AndListenersOnTheBeat()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-tavernLifeBeatPlates");
            if (output == null) Assert.Ignore("Tavern life beat plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "TavernLifeBeatPlates");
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

            var players = new List<VillagerRoutine>();
            TavernBandDef band = null;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
            {
                if (v.Routine == null || v.Routine.Entries == null) continue;
                foreach (RoutineEntry e in v.Routine.Entries)
                    if (e.Doing is NpcBandActivityDef part)
                    {
                        players.Add(v);
                        band = part.Band;
                    }
            }
            Assert.That(players.Count, Is.EqualTo(5), "five players in the scene's villagers");
            Assert.IsNotNull(band);
            double perDay = clock.Config.SecondsPerDay;
            double perHour = perDay / RoutineSchedule.HoursPerDay;
            double secondsPerBeat = 60d / band.FallbackBpm;
            var report = new StringBuilder();
            report.Append("music clock set aside: the band keeps ").Append(band.FallbackBpm.ToString("F0", CultureInfo.InvariantCulture))
                  .Append(" bpm on the game clock\n");

            if (Arg("-drinkTable") != null)
            {
                double barTime = (1d + 20.75 / 24d) * perDay;
                var customer = Find("routine.junior_poirier");
                yield return Lens(0.64f);
                clock.SeekTo(barTime);
                yield return new WaitForSecondsRealtime(2f);
                for (int i = 0; i < 8; i++) yield return null;
                var bar = (Vector2)customer.transform.position + Vector2.up;
                yield return Sequence(clock, output, "bar", bar, barTime, 16,
                                      new List<VillagerRoutine> { customer }, report);
                yield return FullTable(clock, output, ground, (1d + RoomSettledHour / 24d) * perDay, report);
                yield break;
            }

            // ---- the room at 21:40, and the band close -------------------------------------------------------
            double room = (1.0 + RoomHour / 24.0) * perDay;
            yield return Lens(1f);
            yield return Still(clock, output, "01-room-2140-game-lens", ground + TaproomLook, room, report);
            var everyone = new List<VillagerRoutine>(Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None));
            everyone.RemoveAll(v => v.Routine == null);
            everyone.Sort((x, y) => string.CompareOrdinal(x.Routine.Id, y.Routine.Id));
            Report(report, "everyone in the scene at 21:40", everyone, clock, band);
            yield return Lens(CloseLens);
            yield return Still(clock, output, "02-room-2140-tight-lens-five-players", Centre(players) + Vector2.up * CloseLookLift,
                               room, report);
            Report(report, "the band close at 21:40", players, clock, band);
            foreach (VillagerRoutine p in players)
            {
                RoutinePlan today = p.Today;
                int b = p.Pose.BlockIndex;
                if (today == null || b < 0 || b >= today.BlockCount) continue;
                report.Append(string.Format(CultureInfo.InvariantCulture,
                    "  {0} block {1}: leaves at hour {2:F3}, route {3:F1} m, {4:F3} h on the way\n", p.Routine.Id, b,
                    today.DepartureHours[b], today.RouteLengthMetres[b], today.TravelHours(b, (float)perHour)));
            }

            double settled = (1.0 + RoomSettledHour / 24.0) * perDay;
            yield return Still(clock, output, "02b-room-2145-tight-lens-five-players", Centre(players) + Vector2.up * CloseLookLift,
                               settled, report);
            Report(report, "the band close at 21:45", players, clock, band);

            // ---- Eileen sitting down at the door table at her dinner hour --------------------------------------
            VillagerRoutine sitter = Find(Sitter);
            clock.SeekTo((1.0 + (SitterAround - 0.5f) / 24.0) * perDay);
            Time.timeScale = 1f;
            for (int i = 0; i < 6; i++) yield return null;
            RoutinePlan plan = sitter.Today;
            Assert.IsNotNull(plan);
            int block = -1;
            for (int b = 0; b < plan.BlockCount; b++)
                if (plan.DoingAt(b) is NpcSeatedActivityDef && Mathf.Abs(plan.DepartureHours[b] - SitterAround) < 0.5f) block = b;
            Assert.That(block, Is.GreaterThanOrEqualTo(0), "Eileen's dinner block");
            var seat = (NpcSeatedActivityDef)plan.DoingAt(block);
            double arrival = (1.0 + (plan.DepartureHours[block] + plan.TravelHours(block, (float)perHour)) / 24.0) * perDay;
            CharacterSkinDef sitterSkin = SkinOf(sitter);
            Assert.IsNotNull(sitterSkin, "Eileen's skin");
            Assert.That(sitterSkin.DrawsAsMesh(seat.SitDownState), Is.True, "Eileen's skin draws the sit-down");
            Assert.That(sitterSkin.TryGetClip(seat.SitDownState, out CharacterSkinDef.SkinClip sitClip), Is.True);
            double sitSeconds = sitClip.FrameCount / sitClip.FramesPerSecond;
            report.Append(string.Format(CultureInfo.InvariantCulture,
                "Eileen arrives at her dinner seat at hour {0:F4} (flow {1:F3}); the sit-down is {2:F2} s\n",
                (arrival / perDay - 1.0) * 24.0, arrival, sitSeconds));
            yield return Lens(CloseLens);
            // Frame on her feet once, from the stopped walk; the camera then holds still for the four frames.
            clock.SeekTo(arrival + 0.02);
            Time.timeScale = 1f;
            for (int i = 0; i < 6; i++) yield return null;
            Vector2 sitAt = (Vector2)sitter.transform.position + Vector2.up * CloseLookLift;
            if (Arg("-keyedSeats") != null)
            {
                // Exercise each choice through the live rotation, keeping Eileen,
                // her seat and the game camera fixed. The empty turn is the old rest.
                var original = seat.Rotation.Clips;
                int cadence = seat.Rotation.SipEveryTurns;
                seat.Rotation.SipEveryTurns = 0;
                try
                {
                    uint seed = FigureKeyHash.Of(sitter.Routine.Npc.Id);
                    float turn = seat.Rotation.TurnSeconds;
                    double offset = TavernClipSchedule.KeyPhase01(seed) * turn;
                    double start = Math.Ceiling((arrival + sitSeconds + offset) / turn) * turn - offset;
                    foreach (string key in new[] { "", "sitDrink", "sitTalk", "sitClap", "sitTapFoot" })
                    {
                        if (key.Length > 0) Assert.IsTrue(Array.Exists(original, c => c.StateKey == key), key);
                        seat.Rotation.Clips = new[] { new NpcClipChoice { StateKey = key, Weight = 1 } };
                        string state = key.Length == 0 ? seat.PoseState : key;
                        Assert.IsTrue(sitterSkin.TryGetClip(state, out var clip));
                        for (int f = 0; f < (key.Length == 0 ? 1 : clip.FrameCount); f++)
                        {
                            clock.SeekTo(start + (f + 0.5) / clip.FramesPerSecond);
                            Time.timeScale = 0;
                            _stage.Camera.transform.position = new Vector3(sitAt.x, sitAt.y, _stage.Camera.transform.position.z);
                            TickLight();
                            for (int j = 0; j < 4; j++) yield return null;
                            var figure = sitter.GetComponentInChildren<IsoCharacterFigureRenderer>();
                            Assert.IsNotNull(figure);
                            Assert.AreEqual(state, figure.DrawnStateKey);
                            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                            texture.LoadRawTextureData(_stage.Capture());
                            texture.Apply();
                            var near = new Texture2D(320, 320, TextureFormat.RGBA32, false);
                            near.SetPixels(texture.GetPixels((_stage.Width - 320) / 2, (_stage.Height - 320) / 2, 320, 320));
                            near.Apply();
                            File.WriteAllBytes(Path.Combine(output, $"{state}-{f:D2}.png"), near.EncodeToPNG());
                            Object.DestroyImmediate(near);
                            Object.DestroyImmediate(texture);
                        }
                    }
                }
                finally { seat.Rotation.Clips = original; seat.Rotation.SipEveryTurns = cadence; }
                yield break;
            }
            double[] sitTimes = { 0.02, sitSeconds * 0.35, sitSeconds * 0.7, sitSeconds + 0.3 };
            for (int k = 0; k < sitTimes.Length; k++)
            {
                yield return Still(clock, output, $"03-sit-down-{k + 1}", sitAt, arrival + sitTimes[k], report);
                Report(report, $"sit-down frame {k + 1} (+{sitTimes[k]:F2} s)", new List<VillagerRoutine> { sitter }, clock, band);
            }

            // ---- two listeners at the door table on beats 1, 2 and 3 ---------------------------------------------
            VillagerRoutine listener = Find(Listener);
            VillagerRoutine lent = null;
            foreach (string id in LentListeners)
            {
                lent = TryFind(id);
                if (lent != null) break;
            }
            Assert.IsNotNull(lent, "nobody to lend the door table's other stool");
            LendSeat(lent, LentSeat, Find(Sitter));
            double downbeat = FindBothOnTheBeat(clock, band, listener, lent, perDay, report);
            Assert.That(downbeat, Is.GreaterThan(0d), "no cycle in " + DaysSearched + " evenings where both listeners keep the beat");
            clock.SeekTo(downbeat + 0.125 * secondsPerBeat);
            Time.timeScale = 1f;
            for (int i = 0; i < 6; i++) yield return null;
            Vector2 pair = ((Vector2)listener.transform.position + (Vector2)lent.transform.position) * 0.5f + Vector2.up * CloseLookLift;
            for (int beat = 0; beat < 3; beat++)
            {
                double at = downbeat + (beat + 0.125) * secondsPerBeat;
                yield return Still(clock, output, $"04-listeners-beat-{beat + 1}", pair, at, report);
                Report(report, $"listeners on beat {beat + 1} (lent: {lent.Routine.Id} seated at {_lentSeat} for the evening, plate only)",
                       new List<VillagerRoutine> { listener, lent }, clock, band);
            }
            yield return Lens(1f);
            yield return Still(clock, output, "05-room-listeners-game-lens", ground + TaproomLook, downbeat + 0.125 * secondsPerBeat, report);

            File.WriteAllText(Path.Combine(output, "tavern-life-beat.txt"), report.ToString());
        }

        /// <summary>The first band cycle, over the evenings from day 1, in which both listeners play a beat-locked clip
        /// for the whole cycle (read off the same pure functions the figures draw from), as its downbeat's flow; -1 if
        /// none.</summary>
        static double FindBothOnTheBeat(HiddenHarbours.Environment.GameClock clock, TavernBandDef band, VillagerRoutine a,
                                        VillagerRoutine b, double perDay, StringBuilder report)
        {
            NpcClipRotation ra = RotationAtBand(a), rb = RotationAtBand(b);
            Assert.IsNotNull(ra, a.Routine.Id + " is not seated at the band's hour");
            Assert.IsNotNull(rb, b.Routine.Id + " is not seated at the band's hour");
            var la = new TavernClipSchedule.SkinClipLengths(SkinOf(a));
            var lb = new TavernClipSchedule.SkinClipLengths(SkinOf(b));
            uint ka = FigureKeyHash.Of(a.Routine.Npc.Id), kb = FigureKeyHash.Of(b.Routine.Npc.Id);
            double loop = band.LoopSeconds, beat = 60d / band.FallbackBpm;
            for (int day = 1; day <= DaysSearched; day++)
            {
                // Inside the band's evening, clear of its first and last ten minutes.
                double from = (day + (band.PlaysFromHour + 1f / 6f) / 24.0) * perDay;
                double until = (day + (band.PlaysUntilHour - 1f / 6f) / 24.0) * perDay;
                for (double cycle = Math.Ceiling(from / loop) * loop; cycle + loop < until; cycle += loop)
                {
                    double t = cycle + 0.125 * beat;
                    double phase = band.LoopPhase(null, t);
                    if (!ra.TryAt(t, ka, in la, true, phase, out string sa, out _, out _) || !BeatLocked(ra, sa)) continue;
                    if (!rb.TryAt(t, kb, in lb, true, phase, out string sb, out _, out _) || !BeatLocked(rb, sb)) continue;
                    report.Append(string.Format(CultureInfo.InvariantCulture,
                        "both listeners on the beat from day {0}, flow {1:F3} (hour {2:F3}): {3} {4}, {5} {6}\n",
                        day, cycle, (cycle / perDay - day) * 24.0, a.Routine.Id, sa, b.Routine.Id, sb));
                    return cycle;
                }
            }
            return -1d;
        }

        static bool BeatLocked(NpcClipRotation rotation, string stateKey)
        {
            foreach (NpcClipChoice c in rotation.Clips)
                if (c.BeatLocked && c.StateKey == stateKey) return true;
            return false;
        }

        static NpcClipRotation RotationAtBand(VillagerRoutine v)
        {
            RoutineEntry[] e = v.Routine.Entries;
            float[] hours = new float[e.Length];
            for (int i = 0; i < hours.Length; i++) hours[i] = e[i].StartHour;
            RoutineEntry at = e[RoutineSchedule.BlockIndexAt(22f, hours)];
            return at.Doing is NpcSeatedActivityDef s ? s.Rotation : null;
        }

        static CharacterSkinDef SkinOf(VillagerRoutine v)
        {
            var sprite = v.GetComponent<IsoCharacterSprite>();
            return sprite != null && sprite.Visual != null ? sprite.Visual.Skin : null;
        }

        static VillagerRoutine TryFind(string routineId) =>
            Array.Find(Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None),
                       x => x.Routine != null && x.Routine.Id == routineId);

        static VillagerRoutine Find(string routineId)
        {
            VillagerRoutine v = TryFind(routineId);
            Assert.IsNotNull(v, routineId + " is not in the scene");
            return v;
        }

        /// <summary>Lends <paramref name="v"/> a seat for the evening, in memory: the block she is in at the band's hour
        /// becomes the seat she sat in just before it, if she had one (so she simply stays sitting), or else
        /// <paramref name="station"/> with the seated activity <paramref name="seatedOwner"/>'s routine uses there.</summary>
        void LendSeat(VillagerRoutine v, string station, VillagerRoutine seatedOwner)
        {
            RoutineDef original = v.Routine;
            RoutineDef copy = Object.Instantiate(original);
            copy.name = original.name + " (listening, plate only)";
            float[] hours = new float[copy.Entries.Length];
            for (int i = 0; i < hours.Length; i++) hours[i] = copy.Entries[i].StartHour;
            int at = RoutineSchedule.BlockIndexAt(22f, hours);
            NpcSeatedActivityDef seated = null;
            if (at > 0 && copy.Entries[at - 1].Doing is NpcSeatedActivityDef own)
            {
                seated = own;
                station = copy.Entries[at - 1].StationId;
            }
            else
                foreach (RoutineEntry e in seatedOwner.Routine.Entries)
                    if (e.StationId == station && e.Doing is NpcSeatedActivityDef s) seated = s;
            Assert.IsNotNull(seated, "the seat's own activity");
            _lentSeat = station;
            copy.Entries[at].Doing = seated;
            copy.Entries[at].StationId = station;
            copy.WeeklyDays = Array.Empty<RoutineWeeklyDay>();
            var stations = typeof(VillagerRoutine).GetField("_stations", BindingFlags.NonPublic | BindingFlags.Instance)
                                                  ?.GetValue(v) as RoutineStations;
            Assert.IsNotNull(stations, "the villager's stations");
            Rewire(v, copy, stations);
            _lent.Add((v, original, copy));
        }

        /// <summary>Gives <paramref name="v"/> <paramref name="routine"/>, keeping her a visitor if she was one (a
        /// villager from another region is wired with the region she is drawn in; plain Configure would send her
        /// home).</summary>
        static void Rewire(VillagerRoutine v, RoutineDef routine, RoutineStations stations)
        {
            string here = typeof(VillagerRoutine).GetField("_regionHere", BindingFlags.NonPublic | BindingFlags.Instance)
                                                 ?.GetValue(v) as string;
            if (!string.IsNullOrEmpty(here))
                v.ConfigureVisitor(routine, stations, v.Lanes, v.GetComponent<SpriteRenderer>(), here);
            else
                v.Configure(routine, stations, v.Lanes, v.GetComponent<SpriteRenderer>());
        }

        static Vector2 Centre(List<VillagerRoutine> group)
        {
            Vector2 sum = Vector2.zero;
            foreach (VillagerRoutine v in group) sum += (Vector2)v.transform.position;
            return group.Count > 0 ? sum / group.Count : sum;
        }

        void Report(StringBuilder report, string what, List<VillagerRoutine> group,
                           HiddenHarbours.Environment.GameClock clock, TavernBandDef band)
        {
            double phase = band.LoopPhase(null, clock.FlowSeconds);
            report.Append(string.Format(CultureInfo.InvariantCulture, "{0}: flow {1:F3} hour {2:F4} phase {3:F4} (beat {4:F2})\n",
                what, clock.FlowSeconds, clock.HourOfDay, phase, phase * band.BeatsPerLoop));
            foreach (VillagerRoutine v in group)
            {
                var stand = v.GetComponent<NpcFigureStand>();
                var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
                string key = null;
                float scrub = float.NaN;
                bool beat = stand != null && stand.TryGetFigureBeat(out key, out _, out scrub, out _);
                report.Append(string.Format(CultureInfo.InvariantCulture,
                    "  {0} at ({1:F3}, {2:F3}) pose block {3} walking {4} stand {5} {6} scrub {7:F3} drawn {8} f{9} lift {10:F2} band f{11}\n",
                    v.Routine.Id, v.transform.position.x, v.transform.position.y, v.Pose.BlockIndex, v.Pose.Walking,
                    beat ? "clip" : "none", key, scrub,
                    figure != null ? figure.DrawnStateKey : "-", figure != null ? figure.DrawnFrame : -1,
                    stand != null ? stand.FigureLiftPx : 0f, TavernClipSchedule.FrameFromLoopPhase(phase, LoopFrames)));
            }
            if (_reportPath != null) File.WriteAllText(_reportPath, report.ToString());
        }

        IEnumerator Still(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, double flow,
                          StringBuilder report)
        {
            clock.SeekTo(flow);
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            yield return new WaitForSecondsRealtime(2f);
            IMusicClock music = MusicClocks.Current;
            if (music != null && !ReferenceEquals(music, Elsewhere))
                report.Append(string.Format(CultureInfo.InvariantCulture,
                    "{0}: music clock seen ({1} in {2}, playing {3}, beat {4:F2}); set aside\n",
                    name, music.MusicId, music.VenueId, music.Playing, music.Beat));
            MusicClocks.Current = Elsewhere;
            // The two real seconds above ran the paused clock nowhere, but the seek is said again so the frame is the
            // time it names.
            clock.SeekTo(flow);
            Time.timeScale = 0f;
            TickLight();
            for (int i = 0; i < 4; i++) yield return null;
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            _reportPath = Path.Combine(output, "tavern-life-beat.txt");
            report.Append(name).Append(": hour ").Append(clock.HourOfDay.ToString("F4", CultureInfo.InvariantCulture))
                  .Append(" flow ").Append(clock.FlowSeconds.ToString("F3", CultureInfo.InvariantCulture)).Append('\n');
            File.WriteAllText(_reportPath, report.ToString());
        }

        // The live door table has only east and west stations. Lend it north and south places
        // for this plate only. No scene, saved routine, animation choice or skin is edited.
        IEnumerator FullTable(HiddenHarbours.Environment.GameClock clock, string output, Vector2 ground,
                              double evening, StringBuilder report)
        {
            var group = new List<VillagerRoutine> { Find(Listener), Find("routine.monique_landry"),
                Find("routine.bernadette_pitre"), Find("routine.lionel_cormier") };
            var field = typeof(VillagerRoutine).GetField("_stations", BindingFlags.NonPublic | BindingFlags.Instance);
            var stations = (RoutineStations)field.GetValue(group[0]);
            var original = stations.Stations;
            const string west = "station.st_peters.tavern_table_a";
            Assert.IsTrue(stations.TryFind(west, out var a));
            Assert.IsTrue(stations.TryFind(LentSeat, out var b));
            Vector2 centre = (a.Position + b.Position) / 2f;
            float radius = Vector2.Distance(a.Position, centre);
            var entries = new List<RoutineStationEntry>(original);
            var ids = new[] { west, LentSeat, "plate.north", "plate.south" };
            for (int i = 2; i < group.Count; ++i)
            {
                var place = a;
                place.Id = ids[i];
                place.Position = centre + Vector2.up * ((i == 2 ? radius : -radius) * SpriteLightMath.GroundDepthScale);
                place.StandHeadingDegrees = i == 2 ? 180f : 0f;
                entries.Add(place);
            }
            var seat = Array.Find(group[0].Routine.Entries, e => e.StationId == west);
            Assert.IsInstanceOf<NpcSeatedActivityDef>(seat.Doing);
            stations.Configure(entries.ToArray());
            try
            {
                for (int i = 0; i < group.Count; i++)
                {
                    var v = group[i];
                    var copy = Object.Instantiate(v.Routine);
                    copy.RegionId = group[0].Routine.RegionId;
                    copy.WeeklyDays = Array.Empty<RoutineWeeklyDay>();
                    seat.StationId = ids[i];
                    seat.StartHour = 0;
                    copy.Entries = new[] { seat, seat };
                    copy.Entries[1].StartHour = 12;
                    _lent.Add((v, v.Routine, copy));
                    Rewire(v, copy, stations);
                }
                yield return Lens(1f);
                yield return Still(clock, output, "evening", ground + TaproomLook, evening, report);
                yield return Lens(0.64f);
                if (Arg("-tableStill") != null) yield break;
                yield return Sequence(clock, output, "table", centre + Vector2.up * CloseLookLift,
                                      evening, 50, group, report);
            }
            finally { stations.Configure(original); }
        }

        IEnumerator Sequence(HiddenHarbours.Environment.GameClock clock, string output, string label, Vector2 at,
                             double start, int seconds, List<VillagerRoutine> group, StringBuilder report)
        {
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            for (int i = 0; i < seconds; i++)
            {
                clock.SeekTo(start + i);
                Time.timeScale = 0;
                TickLight();
                for (int frame = 0; frame < 4; frame++) yield return null;
                report.Append(label).Append(' ').Append(i);
                foreach (var v in group)
                {
                    var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
                    Assert.IsNotNull(figure);
                    var props = v.GetComponent<CharacterFigurePresenter>().ClipProps;
                    if (label == "table") Assert.AreEqual(1, props?.DrawnCount, $"{v.name} at second {i}");
                    report.AppendFormat(" {0}/{1}/{2}", figure.DrawnStateKey, figure.DrawnFrame, props?.DrawnCount ?? 0);
                }
                report.AppendLine();
                File.WriteAllText(Path.Combine(output, "draws.txt"), report.ToString());
                const int side = 288;
                var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                texture.LoadRawTextureData(_stage.Capture());
                texture.Apply();
                var near = new Texture2D(side, side, TextureFormat.RGBA32, false);
                near.SetPixels(texture.GetPixels((_stage.Width - side) / 2, (_stage.Height - side) / 2, side, side));
                near.Apply();
                File.WriteAllBytes(Path.Combine(output, $"{label}-{i:D2}.png"), near.EncodeToPNG());
                Object.DestroyImmediate(near);
                Object.DestroyImmediate(texture);
            }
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
            foreach ((VillagerRoutine v, RoutineDef original, RoutineDef copy) in _lent)
            {
                if (v != null)
                {
                    var stations = typeof(VillagerRoutine).GetField("_stations", BindingFlags.NonPublic | BindingFlags.Instance)
                                                          ?.GetValue(v) as RoutineStations;
                    Rewire(v, original, stations);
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
