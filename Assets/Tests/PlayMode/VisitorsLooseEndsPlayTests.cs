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
    /// <b>The evening visitors, watched where it matters.</b> St Peters loaded on its own, the creek's two visitors
    /// (Bernadette Pitre, Lionel Cormier) drawn there by the visitor director:
    /// <list type="bullet">
    /// <item><description>a conversation the player has open in the tavern stays open, and the talker stays held,
    /// while the visitors walk in through the street door and take their own places (they keep walking: nobody
    /// freezes, nobody takes the talker's place);</description></item>
    /// <item><description>a player standing at the bar head (<c>flats_head</c>, the passage's landing) when the skiff
    /// lands does not see a visitor drawn there out of nothing: anyone who steps ashore in view is first drawn out
    /// of view (or through a door).</description></item>
    /// </list>
    /// With <c>-looseEndsOut &lt;dir&gt;</c> it also writes the plates (a GPU) and the tide report there.
    /// </summary>
    public class VisitorsLooseEndsPlayTests
    {
        const string Region = "StPeters";
        const string StPetersId = "region.st_peters";
        const string BuildingName = "tavern";
        const string BarHead = "station.st_peters.flats_head";
        const float GameLensHalfHeight = 7.03125f;
        static readonly Vector2 TaproomLook = new Vector2(-1.4f, 0.1f);
        /// <summary>Inside by the street door (the band plates' own spot).</summary>
        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);
        const float AtTheirPlace = 1.5f;
        /// <summary>A talk is opened from just south of the talker, inside the interactor's reach.</summary>
        static readonly Vector2 TalkFrom = new Vector2(0f, -1.0f);
        static readonly (string routine, string npc)[] Visitors =
        {
            ("routine.bernadette_pitre", "npc.bernadette_pitre"),
            ("routine.lionel_cormier", "npc.lionel_cormier"),
        };

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _loaded;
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

        static string F(double v) => v.ToString("0.000", CultureInfo.InvariantCulture);

        static string Clock24(double hourOfDay)
        {
            int m = (int)Math.Round(hourOfDay * 60d);
            return $"{m / 60:00}:{m % 60:00}";
        }

        // ---- the region, the clock, the player -------------------------------------------------------------

        IEnumerator LoadRegion(string tag)
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            _loaded = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage(Region, tag);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>())
                opening.enabled = false;
            var clock = Clock();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            _previousMusic = MusicClocks.Current;
            MusicClocks.Current = Elsewhere;
        }

        static HiddenHarbours.Environment.GameClock Clock()
        {
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock, "no game clock in the region");
            return clock;
        }

        static void StandPlayer(Vector2 at)
        {
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand");
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            player.transform.position = at;
        }

        /// <summary>Seek the (paused) clock to <paramref name="hour"/> of day 1.</summary>
        static void Seek(double hour)
        {
            var clock = Clock();
            clock.SeekTo((1.0 + hour / 24.0) * clock.Config.SecondsPerDay);
        }

        static IEnumerator At(double hour)
        {
            Seek(hour);
            Time.timeScale = 1f;
            for (int i = 0; i < 12; i++) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);   // past the quarter-second shelter read, twice
        }

        static VillagerRoutine VisitorOf(string routineId)
        {
            VillagerRoutine found = null;
            int copies = 0;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include))
            {
                if (v.Routine == null || v.Routine.Id != routineId) continue;
                copies++;
                found = v;
            }
            Assert.That(copies, Is.EqualTo(1), $"{routineId}: one figure in the loaded world, never two");
            return found;
        }

        static bool Drawn(VillagerRoutine v)
        {
            var sr = v.GetComponent<SpriteRenderer>();
            var talk = v.GetComponent<Interactable>();
            return v.isActiveAndEnabled && sr != null && sr.enabled && talk != null && talk.enabled;
        }

        static Vector2 StationPosition(string stationId)
        {
            foreach (RoutineStations t in Object.FindObjectsByType<RoutineStations>())
                if (t.TryFind(stationId, out RoutineStationEntry s)) return s.Position;
            Assert.Fail("no loaded table declares " + stationId);
            return default;
        }

        static RoutineLegContext Ctx() => new RoutineLegContext
        {
            WorldSeed = GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0,
            SecondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay,
            DaysPerWeek = GameServices.Config != null ? GameServices.Config.DaysPerWeek : 7,
            Gate = GameServices.CrossingGate,
        };

        /// <summary>The hour of day (on <paramref name="day"/>) the passage over to St Peters lands, and the hour
        /// the passage home leaves, for <paramref name="routine"/>, from the resolver's own window.</summary>
        static (double lands, double leaves) PassageHours(RoutineDef routine, int day)
        {
            var window = new List<RoutineSegment>();
            RoutineLegs.BuildWindow(routine, day, Ctx(), window);
            double lands = double.NaN, leaves = double.NaN;
            foreach (RoutineSegment s in window)
            {
                if (s.Day != day || s.Kind != RoutineLegKind.Passage) continue;
                if (s.RegionId == StPetersId) lands = s.End - day * 24d;
                else if (s.FromRegionId == StPetersId) leaves = s.Start - day * 24d;
            }
            Assert.That(double.IsNaN(lands), Is.False, routine.Id + " has no passage over on day " + day);
            return (lands, leaves);
        }

        static Rect ViewOf(Camera cam)
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            Vector3 p = cam.transform.position;
            return new Rect(p.x - w, p.y - h, 2f * w, 2f * h);
        }

        CameraFollow FollowThePlayer()
        {
            CameraFollow follow = null;
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f != null && f.isActiveAndEnabled) { follow = f; break; }
            Assert.IsNotNull(follow, "no camera follow in the loaded region");
            follow.Target = GameServices.PlayerTransform;
            follow.Smooth = 1000f;
            return follow;
        }

        // ---- 1. a walk-in while the player is talking -----------------------------------------------------

        /// <summary>The drawn islanders in the tavern, nearest first to where the visitors are going.</summary>
        static List<VillagerRoutine> Talkers(Vector2 near, Vector2 tavern)
        {
            var all = new List<VillagerRoutine>();
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>())
            {
                if (v.Routine == null || v.IsVisitor || !Drawn(v)) continue;
                if (((Vector2)v.transform.position - tavern).sqrMagnitude > 12f * 12f) continue;
                all.Add(v);
            }
            all.Sort((a, b) => ((Vector2)a.transform.position - near).sqrMagnitude
                                .CompareTo(((Vector2)b.transform.position - near).sqrMagnitude));
            return all;
        }

        /// <summary>Open a talk with the first of <paramref name="candidates"/> who stops for it (a block may be
        /// authored uninterruptible). The talker, or null when nobody would.</summary>
        static VillagerRoutine TalkTo(List<VillagerRoutine> candidates, WorldInteractor interactor,
                                      DialoguePresenter presenter)
        {
            foreach (VillagerRoutine v in candidates)
            {
                Vector2 at = (Vector2)v.transform.position + TalkFrom;
                StandPlayer(at);
                InteractActorProbe.Set(new InteractActor(at, -TalkFrom.normalized, InteractContext.OnFoot));
                interactor.BeginInteract();
                if (presenter.IsShowing && v.IsTalking) return v;
                if (presenter.IsShowing) presenter.Close();
            }
            return null;
        }

        IEnumerator OpenATalk(List<VillagerRoutine> candidates, WorldInteractor interactor,
                              DialoguePresenter presenter, VillagerRoutine[] talker)
        {
            yield return null;
            talker[0] = TalkTo(candidates, interactor, presenter);
            Assert.IsNotNull(talker[0], "nobody in the tavern would stop to talk");
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(presenter.IsShowing, Is.True, "the conversation did not stay open");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AVisitorWalkingIn_WhileThePlayerTalks_TheTalkStaysOpen_AndTheyTakeTheirOwnPlaces()
        {
            yield return LoadRegion("VisitorsLooseEndsTalk");
            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
            Vector2 ground = tavern.transform.position;
            StandPlayer(ground + PlayerStands);
            var interactor = Object.FindAnyObjectByType<WorldInteractor>();
            var presenter = Object.FindAnyObjectByType<DialoguePresenter>();
            Assert.IsNotNull(interactor);
            Assert.IsNotNull(presenter);

            var visitors = new VillagerRoutine[Visitors.Length];
            var places = new Vector2[Visitors.Length];
            double latestLanding = 0d;
            for (int i = 0; i < Visitors.Length; i++)
            {
                visitors[i] = VisitorOf(Visitors[i].routine);
                latestLanding = Math.Max(latestLanding, PassageHours(visitors[i].Routine, 1).lands);
            }

            // Talk from before they reach the street door (the walk up from the bar head is about 40 minutes).
            double talkFrom = latestLanding + 0.30;
            yield return At(talkFrom);
            for (int i = 0; i < visitors.Length; i++)
                Assert.That(visitors[i].Whereabouts.RegionId, Is.EqualTo(StPetersId), Visitors[i].routine + " has landed");

            Vector2 barC = StationPosition("station.st_peters.tavern_bar_c");
            var holder = new VillagerRoutine[1];
            yield return OpenATalk(Talkers(barC, ground), interactor, presenter, holder);
            VillagerRoutine talker = holder[0];
            Assert.That(talker.IsTalking, Is.True, talker.Routine.Id + " did not stop to talk");
            Vector2 playerAt = GameServices.PlayerTransform.position;

            var walked = new float[visitors.Length];
            var last = new Vector2[visitors.Length];
            var nearest = new float[visitors.Length];
            var inside = new bool[visitors.Length];
            for (int i = 0; i < visitors.Length; i++)
            {
                last[i] = visitors[i].transform.position;
                nearest[i] = float.MaxValue;
            }

            var clock = Clock();
            clock.TimeScale = 2f;
            clock.IsPaused = false;
            double until = latestLanding + 0.85;   // past the worst-case seated time (about 0.70 h after landing)
            int frames = 0;
            string closedAt = null, releasedAt = null;
            while (clock.HourOfDay < until && frames < 20000)
            {
                yield return null;
                frames++;
                if (closedAt == null && !presenter.IsShowing) closedAt = Clock24(clock.HourOfDay);
                if (releasedAt == null && !talker.IsTalking) releasedAt = Clock24(clock.HourOfDay);
                for (int i = 0; i < visitors.Length; i++)
                {
                    Vector2 p = visitors[i].transform.position;
                    walked[i] += Vector2.Distance(p, last[i]);
                    last[i] = p;
                    if (Drawn(visitors[i]))
                    {
                        inside[i] = true;
                        nearest[i] = Mathf.Min(nearest[i], Vector2.Distance(p, (Vector2)GameServices.PlayerTransform.position));
                    }
                }
            }
            clock.IsPaused = true;
            clock.TimeScale = 1f;

            var report = new StringBuilder();
            report.Append($"[LooseEnds] talk with {talker.Routine.Id} from {Clock24(talkFrom)} to {Clock24(clock.HourOfDay)}; " +
                          $"closed at {closedAt ?? "never"}, released at {releasedAt ?? "never"}; frames {frames}\n");
            for (int i = 0; i < visitors.Length; i++)
            {
                places[i] = StationPosition(visitors[i].Whereabouts.StationId);
                report.Append(string.Format(CultureInfo.InvariantCulture,
                    "[LooseEnds]   {0}: walked {1:0.0} m, drawn in the room {2}, nearest the player {3:0.00} m, ends {4:0.00} m from {5}, walking {6}\n",
                    Visitors[i].routine, walked[i], inside[i], nearest[i],
                    Vector2.Distance(visitors[i].transform.position, places[i]), visitors[i].Whereabouts.StationId,
                    visitors[i].Pose.Walking));
            }
            Debug.Log(report.ToString());

            Assert.That(closedAt, Is.Null, "the conversation closed while the visitors walked in:\n" + report);
            Assert.That(releasedAt, Is.Null, "the talker was let go mid-talk:\n" + report);
            Assert.That(((Vector2)GameServices.PlayerTransform.position - playerAt).magnitude, Is.LessThan(0.05f),
                        "the player was moved while talking");
            for (int i = 0; i < visitors.Length; i++)
            {
                Assert.That(walked[i], Is.GreaterThan(10f), Visitors[i].routine + " froze: " + report);
                Assert.That(inside[i], Is.True, Visitors[i].routine + " was never drawn in the room: " + report);
                Assert.That(Vector2.Distance(visitors[i].transform.position, places[i]), Is.LessThan(AtTheirPlace),
                            Visitors[i].routine + " did not reach their own place: " + report);
                Assert.That(visitors[i].Pose.Walking, Is.False, Visitors[i].routine + " is still walking: " + report);
                Assert.That(Vector2.Distance(talker.transform.position, places[i]), Is.GreaterThan(0.6f),
                            Visitors[i].routine + "'s place is where the talker stands");
            }
            presenter.Close();
            yield return null;
        }

        // ---- 3. stepping ashore at the bar head in view ------------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator AtTheBarHead_WhenTheSkiffLands_NoVisitorIsDrawnOutOfNothingInView()
        {
            yield return LoadRegion("VisitorsLooseEndsLanding");
            Vector2 barHead = StationPosition(BarHead);
            StandPlayer(barHead + new Vector2(0f, -1.5f));
            FollowThePlayer();
            for (int i = 0; i < 30; i++) yield return null;
            Camera cam = Camera.main;
            Assert.IsNotNull(cam, "no main camera");
            Assert.That(ViewOf(cam).Contains(barHead), Is.True, "the bar head is not in view from where he stands");

            var report = new StringBuilder();
            for (int k = 0; k < Visitors.Length; k++)
            {
                VillagerRoutine v = VisitorOf(Visitors[k].routine);
                double lands = PassageHours(v.Routine, 1).lands;
                bool was = false, popped = false, shownOutOfView = false, everShown = false;
                string firstShown = "never";
                yield return At(lands - 1.5 / 60d);
                Assert.That(v.Whereabouts.InTransit, Is.True, Visitors[k].routine + " is not in transit just before landing");
                was = Drawn(v);

                // Second by second over the landing, then on up the lane, the shelter read given its quarter second.
                for (double t = lands - 1.0 / 60d; t < lands + 40.0 / 60d;
                     t += t < lands + 3.0 / 60d ? 2.0 / 3600d : 20.0 / 3600d)
                {
                    Seek(t);
                    yield return null;
                    yield return new WaitForSecondsRealtime(0.26f);
                    bool now = Drawn(v);
                    Vector2 p = v.transform.position;
                    bool seen = ViewOf(cam).Contains(p);
                    if (now && !was)
                    {
                        everShown = true;
                        if (firstShown == "never")
                            firstShown = string.Format(CultureInfo.InvariantCulture, "{0} at ({1:0.0}, {2:0.0}) {3}",
                                                       Clock24(t), p.x, p.y, seen ? "IN VIEW" : "out of view");
                        if (seen) popped = true; else shownOutOfView = true;
                    }
                    was = now;
                    if (v.Pose.Shelter != RoutineShelter.Outdoors) break;   // through the tavern door
                }
                report.Append($"[LooseEnds] {Visitors[k].routine}: lands {Clock24(lands)} ({F(lands)} h); first drawn " +
                              $"{firstShown}; popped in view {popped}; drawn out of view {shownOutOfView}\n");
                Assert.That(popped, Is.False, "drawn out of nothing in view at the bar head:\n" + report);
                Assert.That(everShown && shownOutOfView, Is.True,
                            Visitors[k].routine + " was never drawn on the walk up from the bar head:\n" + report);
            }
            Debug.Log(report.ToString());
        }

        // ---- 4. the tide at the passage, reported ------------------------------------------------------------

        /// <summary>Draught a skiff needs to come in to a landing, metres: the report's reading of "afloat".</summary>
        const float SkiffDraughtMetres = 0.3f;

        [UnityTest, Timeout(600000)]
        public IEnumerator Report_TheTideAtThePassage_ForAMonthOfDays()
        {
            string output = Arg("-looseEndsOut");
            if (output == null) Assert.Ignore("The tide report is written only on request.");
            Directory.CreateDirectory(output);
            yield return LoadRegion("VisitorsLooseEndsTide");
            IEnvironmentService env = GameServices.Environment;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            Assert.IsNotNull(env, "no environment service");
            Assert.IsNotNull(terrain, "no tidal terrain for St Peters");
            Vector2 barHead = StationPosition(BarHead);
            float spd = GameServices.SecondsPerDay;
            var sb = new StringBuilder();
            sb.Append("St Peters tide at the evening passage (TideHeightAt, the region's own profile; metres above datum)\n");
            sb.Append($"bar head {BarHead} at ({barHead.x:0.0}, {barHead.y:0.0}), ground {terrain.ElevationAt(barHead):0.00} m; " +
                      $"afloat = water at least {SkiffDraughtMetres} m over the ground; 'water at' = nearest afloat point to the bar head\n");
            sb.Append("day | 20:10 tide | afloat within | 23:45 tide | afloat within | Bernadette lands/leaves (tide) | Lionel lands/leaves (tide)\n");
            RoutineDef bern = VisitorOf(Visitors[0].routine).Routine, lion = VisitorOf(Visitors[1].routine).Routine;
            for (int day = 0; day < 30; day++)
            {
                double t1 = (day + 20d / 24d + 10d / 1440d) * spd, t2 = (day + 23d / 24d + 45d / 1440d) * spd;
                float h1 = env.TideHeightAt(t1), h2 = env.TideHeightAt(t2);
                (double bl, double bx) = PassageHours(bern, day);
                (double ll, double lx) = PassageHours(lion, day);
                sb.Append(string.Format(CultureInfo.InvariantCulture,
                    "{0,3} | {1,6:0.00} | {2} | {3,6:0.00} | {4} | {5}/{6} ({7:0.00}/{8:0.00}) | {9}/{10} ({11:0.00}/{12:0.00})\n",
                    day, h1, Afloat(terrain, barHead, h1), h2, Afloat(terrain, barHead, h2),
                    Clock24(bl), Clock24(bx), env.TideHeightAt((day + bl / 24d) * spd), env.TideHeightAt((day + bx / 24d) * spd),
                    Clock24(ll), Clock24(lx), env.TideHeightAt((day + ll / 24d) * spd), env.TideHeightAt((day + lx / 24d) * spd)));
            }
            File.WriteAllText(Path.Combine(output, "tide-at-the-passage.txt"), sb.ToString());
        }

        static string Afloat(ITidalTerrain terrain, Vector2 from, float water)
        {
            for (int r = 0; r <= 200; r++)
                for (int b = 0; b < 32; b++)
                {
                    float a = b * Mathf.PI * 2f / 32f;
                    Vector2 p = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (water - terrain.ElevationAt(p) >= SkiffDraughtMetres) return $"{r,3} m";
                }
            return ">200 m";
        }

        // ---- the plates (a GPU and an explicit request) ----------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator Plates_TheWalkInDuringATalk_AndTheBarHeadAtLanding()
        {
            string output = Arg("-looseEndsOut");
            if (output == null) Assert.Ignore("Plates are an explicitly requested GPU evidence run.");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(output);
            yield return LoadRegion("VisitorsLooseEndsPlates");
            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern);
            Vector2 ground = tavern.transform.position;
            VillagerRoutine bern = VisitorOf(Visitors[0].routine), lion = VisitorOf(Visitors[1].routine);
            var report = new StringBuilder();

            // ---- 1: the walk-in, with a talk open ----
            Time.timeScale = 1f;
            yield return _stage.FrameOn(ground + TaproomLook);
            yield return TakeTheLens();
            yield return Lens(1f);
            StandPlayer(ground + PlayerStands);
            double latest = Math.Max(PassageHours(bern.Routine, 1).lands, PassageHours(lion.Routine, 1).lands);
            yield return At(latest + 0.30);
            var interactor = Object.FindAnyObjectByType<WorldInteractor>();
            var presenter = Object.FindAnyObjectByType<DialoguePresenter>();
            var holder = new VillagerRoutine[1];
            yield return OpenATalk(Talkers(StationPosition("station.st_peters.tavern_bar_c"), ground), interactor,
                                   presenter, holder);
            report.Append($"talking with {holder[0].Routine.Id}\n");

            // The first moment a visitor is drawn in the room on their feet.
            double walkIn = double.NaN;
            for (double t = latest + 0.30; t < latest + 0.80; t += 15d / 3600d)
            {
                Seek(t);
                yield return null;
                yield return new WaitForSecondsRealtime(0.26f);
                foreach (VillagerRoutine v in new[] { bern, lion })
                    if (Drawn(v) && v.Pose.Walking && v.Pose.Shelter != RoutineShelter.Outdoors) { walkIn = t; break; }
                if (!double.IsNaN(walkIn)) break;
            }
            Assert.That(double.IsNaN(walkIn), Is.False, "no visitor was seen walking in the room");
            double seatedAt = latest + 0.75;
            yield return Still(output, "1a-walk-in-during-talk", ground + TaproomLook, walkIn + 40d / 3600d, report, presenter);
            yield return Still(output, "1b-seated-talk-still-open", ground + TaproomLook, seatedAt, report, presenter);
            presenter.Close();
            yield return null;

            // ---- 3: the bar head as the skiff lands ----
            Vector2 barHead = StationPosition(BarHead);
            double lands = PassageHours(bern.Routine, 1).lands;
            Vector2 look = barHead + new Vector2(0f, 1.5f);
            StandPlayer(barHead + new Vector2(0f, -1.5f));
            yield return _stage.FrameOn(look);
            yield return Lens(1f);
            yield return Still(output, "3a-bar-head-20s-before-landing", look, lands - 20d / 3600d, report, null);
            yield return Still(output, "3b-bar-head-20s-after-landing", look, lands + 20d / 3600d, report, null);
            yield return Still(output, "3c-bar-head-3min-after-landing", look, lands + 3d / 60d, report, null);
            File.WriteAllText(Path.Combine(output, "plates.txt"), report.ToString());
        }

        static string Line(VillagerRoutine v) => string.Format(CultureInfo.InvariantCulture,
            "  {0} drawn {1} at ({2:F2}, {3:F2}) kind {4} station {5} walking {6} shelter {7}\n",
            v.Routine.Id, Drawn(v), v.transform.position.x, v.transform.position.y,
            v.Whereabouts.Kind, v.Whereabouts.StationId, v.Pose.Walking, v.Pose.Shelter);

        IEnumerator TakeTheLens()
        {
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            if (follow != null) follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;
            yield return null;
        }

        IEnumerator Still(string output, string name, Vector2 at, double hour, StringBuilder report,
                          DialoguePresenter talk)
        {
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            Seek(hour);
            for (int i = 0; i < 4; i++) yield return null;
            yield return new WaitForSecondsRealtime(1.4f);   // the lamps look at the clock once a real second
            MusicClocks.Current = Elsewhere;
            Time.timeScale = 0f;
            TickLight();
            for (int i = 0; i < 4; i++) yield return null;
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            report.Append(name).Append(": hour ").Append(F(Clock().HourOfDay))
                  .Append(talk != null ? $" talk open {talk.IsShowing}" : "").Append('\n');
            foreach ((string routine, _) in Visitors) report.Append(Line(VisitorOf(routine)));
            Time.timeScale = 1f;
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>())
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
            if (!_loaded) yield break;
            InteractActorProbe.Reset();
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
            _loaded = false;
            yield return null;
        }
    }
}
