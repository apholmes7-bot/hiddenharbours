using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Measurement and picture harness for the island lobster boat coming onto her berth (St Peters). One explicit
    /// test: on one day (HH_BERTH_DAY, default 1114) it writes her whole working day's track (position, heading,
    /// speed, turn rate, stage, and the clear water between her outline and the wharf deck and every other hull)
    /// and the footprints of what lies at the wharf, then films each arrival at her berth and her move between
    /// berth and mooring, one frame every half clock second, from a fixed camera at the game's own lens. The
    /// clock is stepped every frame so the wake and the water run as in play. Read only: nothing is moved but the
    /// hidden player. Writes only into the folder named by HH_BERTH_DIR; the save is never written.
    /// </summary>
    public class ZzBoatBerthingPlates
    {
        private const string Scene = "StPeters";
        private const string PlateDir = "zz-boat-berthing";
        private const string DirEnv = "HH_BERTH_DIR";
        private const string PotDayId = "potday.stp_landry_monique";
        private const int Fps = 60;
        private const int W = 1920, H = 1080;
        private const int Timeout = 7_200_000;
        private const float GameLens = 1080f / (3f * 32f);
        private const float SurveyRadius = 25f;

        private sealed class PlateSave : ISaveService
        {
            public bool Arrived = true;
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey && Arrived;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        /// <summary>The real environment with its tidal stream taken out: the A/B for the arrival trace.</summary>
        private sealed class StillWater : IEnvironmentService
        {
            private readonly IEnvironmentService _real;
            public StillWater(IEnvironmentService real) { _real = real; }
            public int WorldSeed => _real.WorldSeed;
            public TideProfile ActiveTideProfile { get => _real.ActiveTideProfile; set => _real.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
            {
                EnvironmentSample s = _real.Sample();
                return new EnvironmentSample(s.WindVector, Vector2.zero, s.TideHeight, s.SeaState, s.Visibility, s.SeaState01);
            }
            public float TideHeightAt(double t) => _real.TideHeightAt(t);
            public float TideHeightAt(double t, TideProfile place) => _real.TideHeightAt(t, place);
            public float WaterLevelAt(double t) => _real.WaterLevelAt(t);
            public float SeaState01At(double t) => _real.SeaState01At(t);
            public long TideCycleIndexAt(double t) => _real.TideCycleIndexAt(t);
        }

        private PlateSave _plateSave;
        private GameObject _his;

        private WharfNightStage _stage;
        private bool _loadedAny, _introOnEntry, _saveSwapped, _hidePlayer;
        private ISaveService _saveBefore;
        private HiddenHarbours.Environment.EnvironmentService _env;
        private IGameClock _clock;
        private PlayerWalkController _player;
        private Rigidbody2D _playerBody;
        private CameraFollow _follow;
        private RenderTexture _rt;
        private Texture2D _read, _out;
        private Color32[] _pixels;
        private GameObject _anchor;
        private string _root;
        private readonly StringBuilder _log = new StringBuilder();
        private int _day;
        private double _spd;
        private NpcPotDayDef _def;
        private MooredBoat _hull;
        private NpcPotDay _today;
        private float _halfBeam;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            if (_player != null) foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
            if (_env != null) { _env.DevForceSeaState = false; _env = null; }
            if (_saveSwapped) { GameServices.Save = _saveBefore; _saveSwapped = false; }
            if (_read != null) Object.DestroyImmediate(_read);
            if (_out != null) Object.DestroyImmediate(_out);
            _read = null; _out = null; _pixels = null;
            if (_rt != null)
            {
                if (_stage?.Camera != null && _stage.Camera.targetTexture == _rt) _stage.Camera.targetTexture = null;
                _rt.Release();
                Object.DestroyImmediate(_rt);
                _rt = null;
            }
            if (_his != null) Object.Destroy(_his);
            _his = null; _plateSave = null;
            _player = null; _playerBody = null; _clock = null; _follow = null; _anchor = null; _hull = null; _def = null;
            if (_stage != null) { yield return _stage.TearDown(); _stage = null; }
            if (!_loadedAny) yield break;
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = _introOnEntry;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _loadedAny = false;
            yield return null;
        }

        [UnityTest, Timeout(Timeout), Explicit("berthing measurement and pictures; run by name only")]
        public IEnumerator Zz_BoatBerthing_MeasureAndFilm()
        {
            yield return Begin();
            yield return Bind();
            Assert.IsNotNull(_def, "the island lobster boat's day is not bound");
            Survey();
            WriteTrack();
            Flush();

            if (EnvI("HH_BERTH_HIS", 0) == 1) yield return PlaceHisBoat();
            if (EnvI("HH_BERTH_STILLS", 0) == 1) yield return Stills();
            if (EnvI("HH_BERTH_FILMS", 1) == 0) { Flush(); yield break; }

            var cam = new Vector2(EnvF("HH_BERTH_CAMX", 221.5f), EnvF("HH_BERTH_CAMY", 3.8f));
            float before = EnvF("HH_BERTH_BEFORE", 30f), after = EnvF("HH_BERTH_AFTER", 10f);
            double[] home = _today.TripReturnSeconds;
            for (int k = 0; k < home.Length; k++)
            {
                string name = k == home.Length - 1 ? "dusk-arrival" : "day-arrival";
                if (home.Length > 2) name += "-" + k;
                yield return Film(name, home[k] - before, home[k] + after, cam);
            }
            // Her moves between berth and mooring: every Harbour stretch of the day, from the plan itself.
            int n = 0;
            foreach ((double a, double b) in HarbourStretches())
            {
                yield return Film("moor-move-" + n, a - 3.0, b + 3.0, cam);
                n++;
            }
            Flush();
        }

        /// <summary>The player's arrival onto his berth, filmed at game zoom from a fixed camera: the region's own
        /// arrival opening run on a fresh save at HH_BERTH_ARRIVE_HOUR (default 20.5), the island lobster boat
        /// lying wherever her day has her. One frame every half second until he is handed over.</summary>
        [UnityTest, Timeout(Timeout), Explicit("arrival pictures; run by name only")]
        public IEnumerator Zz_PlayerArrival_Film()
        {
            yield return Begin();
            yield return Bind();
            _plateSave.Arrived = false;
            _hidePlayer = false;
            foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
            ArrivalOpening opening = Object.FindAnyObjectByType<ArrivalOpening>(FindObjectsInactive.Include);
            Assert.IsNotNull(opening, "no arrival opening in the region");
            typeof(ArrivalOpening).GetField("_alwaysRunInEditor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(opening, true);
            opening.enabled = true;
            double start = At(EnvF("HH_BERTH_ARRIVE_HOUR", 20.5f));
            _clock.SeekTo(start);
            var cam = new Vector2(EnvF("HH_BERTH_CAMX", 226f), EnvF("HH_BERTH_CAMY", 0.5f));
            yield return Camera(cam);
            string mouthY = System.Environment.GetEnvironmentVariable("HH_BERTH_MOUTH_Y");
            if (!string.IsNullOrEmpty(mouthY) && opening.Route.Length >= 2)
            {
                int m = opening.Route.Length - 2;
                opening.Route[m] = new Vector2(opening.Route[m].x, float.Parse(mouthY, CultureInfo.InvariantCulture));
            }
            Assert.IsTrue(opening.TryBegin(), "the arrival would not begin on a fresh save");
            Note($"arrival begun at {Hm(start)}; route {string.Join(" ", System.Linq.Enumerable.Select(opening.Route, p => p.ToString()))}; berth {StPetersArrivalOpening.Berth()}");
            EnvironmentSample begun = GameServices.Environment.Sample();
            Note($"tide at the start {begun.TideHeight:F2} m, stream ({begun.CurrentVector.x:F3}, {begun.CurrentVector.y:F3}) m/s");
            string dir = System.IO.Path.Combine(_root, "player-arrival");
            Directory.CreateDirectory(dir);
            Time.captureFramerate = Fps;
            var csv = new StringBuilder("file,frame,phase,pilot,x,y,heading\n");
            int shot = 0;
            var trace = new StringBuilder("frame,phase,pilot,x,y,heading,vx,vy,throttle,steer,aground,bowFloat,bowDepth,windX,windY,curX,curY,wallPush,contacts\n");
            var contacts = new System.Collections.Generic.List<ContactPoint2D>();
            var wallDirector = Object.FindAnyObjectByType<HiddenHarbours.World.CampaignBarrierDirector>();
            for (int n = 0; n < Fps * 240 && opening.Current != ArrivalOpening.Phase.HandedOver; n++)
            {
                yield return null;
                if (opening.Boat == null) continue;
                Vector2 at = opening.Boat.transform.position;
                if (n % 5 == 0 && (opening.Current == ArrivalOpening.Phase.Docking
                                   || (opening.Current == ArrivalOpening.Phase.Approaching && at.x < 300f)))
                {
                    var bc = opening.Boat;
                    var rb = bc.GetComponent<Rigidbody2D>();
                    Vector2 fwd = bc.transform.up;
                    Vector2 bow = rb.position + fwd * Mathf.Max(0.5f, 8.6f * 0.5f);
                    var env = GameServices.Environment != null ? GameServices.Environment.Sample() : default;
                    float bowDepth = HiddenHarbours.Boats.BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment,
                        GameServices.Clock.TotalSeconds, bow);
                    contacts.Clear();
                    rb.GetContacts(contacts);
                    var names = new System.Collections.Generic.List<string>();
                    foreach (var c in contacts) names.Add(c.collider.name + "@" + c.point.x.ToString("0.00", CultureInfo.InvariantCulture) + "/" + c.point.y.ToString("0.00", CultureInfo.InvariantCulture));
                    trace.Append(string.Format(CultureInfo.InvariantCulture,
                        "{0},{1},{2},{3:0.000},{4:0.000},{5:0.0},{6:0.000},{7:0.000},{8:0.00},{9:0.00},{10},{11},{12:0.00},{13:0.00},{14:0.00},{15:0.000},{16:0.000},{17:0.00},{18}\n",
                        n, opening.Current, opening.Pilotage, rb.position.x, rb.position.y, ArrivalPilot.HeadingOf(bc.transform),
                        rb.linearVelocity.x, rb.linearVelocity.y, bc.Throttle, bc.Steer, bc.IsAground,
                        HiddenHarbours.Boats.BoatCrossing.CanFloatNow(bow, 1f), bowDepth,
                        env.WindVector.x, env.WindVector.y, env.CurrentVector.x, env.CurrentVector.y,
                        wallDirector != null ? wallDirector.PushAcceleration : -1f, string.Join(" ", names)));
                }
                if (n % (Fps / 2) != 0 || Vector2.Distance(at, cam) > 40f) continue;
                if (opening.CanStepAshore) opening.StepAshore();
                string file = $"player-arrival_{shot:000}.png";
                SaveFrame(System.IO.Path.Combine(dir, file));
                csv.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:0.000},{5:0.000},{6:0.0}\n",
                    file, n, opening.Current, opening.Pilotage, at.x, at.y, ArrivalPilot.HeadingOf(opening.Boat.transform)));
                shot++;
            }
            for (int n = 0; n < Fps * 4; n++)
            {
                yield return null;
                if (n % (Fps / 2) != 0) continue;
                SaveFrame(System.IO.Path.Combine(dir, $"player-arrival_{shot:000}.png"));
                csv.Append($"player-arrival_{shot:000}.png,after,{opening.Current},,,,\n");
                shot++;
            }
            File.WriteAllText(System.IO.Path.Combine(dir, "frames.csv"), csv.ToString());
            File.WriteAllText(System.IO.Path.Combine(dir, "trace.csv"), trace.ToString());
            Note($"player arrival: {shot} frames, ended {opening.Current}, tied up honestly {opening.TiedUpHonestly}, aborts {opening.Aborts}");
            Flush();
        }

        /// <summary>
        /// Her dusk arrival and the first crate going ashore, at the game's own speed (one clock second a second,
        /// sixty frames a second), from a fixed camera at the game lens: the approach, alongside, the deck walk to
        /// the ladder, the climb, and the walk onto the wharf with the crate. Every frame is logged (where each of
        /// her two figures is drawn, which is drawn, the crate's order against hers); pictures are written four a
        /// second, and every frame around the ladder. HH_ASHORE_BEFORE / HH_ASHORE_AFTER widen the window.
        /// </summary>
        [UnityTest, Timeout(Timeout), Explicit("going-ashore measurement and pictures; run by name only")]
        public IEnumerator Zz_GoingAshore_Film()
        {
            yield return Begin();
            yield return Bind();
            Assert.IsNotNull(_def, "the island lobster boat's day is not bound");
            NpcPotBoats boats = NpcPotBoats.Instance;
            NpcPotLandingWalk walk = boats.LandingWalkOf(PotDayId);
            NpcPotDeck deck = boats.DeckOf(PotDayId);
            Assert.IsNotNull(walk, "no landing walk");
            double home = _today.TripReturnSeconds[_today.TripReturnSeconds.Length - 1];
            _clock.SeekTo(home);
            yield return null;
            GameConfig cfg = GameServices.Config;
            NpcPotDay yesterday = NpcPotDay.Build(_def, _env.WorldSeed, _day - 1, _spd, cfg.DaysPerSeason, cfg.StartDayOfYear);
            NpcPotDayCatch caught = NpcPotDayCatch.Build(_def, _env.WorldSeed, _today, yesterday, _clock.Season, GameServices.Environment.WaterLevelAt, _spd);
            NpcPotLanding landing = NpcPotLanding.Build(_def, _today, caught);
            Assert.IsTrue(landing.HasLanding, $"day {_day} has nothing to land; pick another HH_BERTH_DAY");
            // The first crate: from the landing's start to the moment it is set down at the counter.
            double ladderUp = double.NaN, ladderTop = double.NaN, setDown = double.NaN;
            int visit = landing.VisitCount - 1;
            for (double t = landing.VisitStartSeconds(visit); t < landing.VisitEndSeconds(visit); t += 1.0 / Fps)
            {
                NpcLandingMoment m = landing.MomentAt(t);
                if (double.IsNaN(ladderUp) && m.OnLadder) ladderUp = t;
                if (!double.IsNaN(ladderUp) && double.IsNaN(ladderTop) && !m.OnLadder) ladderTop = t;
                if (m.Step == NpcLandingStep.SettingDown) { setDown = t; break; }
            }
            Note($"going ashore day {_day}: fast {Hm(home - _def.MakeFastSeconds)} (clock {home - _def.MakeFastSeconds:0.00}), landing starts {landing.VisitStartSeconds(visit):0.00}, " +
                 $"on the ladder {ladderUp:0.00}..{ladderTop:0.00}, first crate set down {setDown:0.00}");

            double from = home - EnvF("HH_ASHORE_BEFORE", 40f);
            double to = (double.IsNaN(setDown) ? landing.VisitStartSeconds(visit) + 30.0 : setDown) + EnvF("HH_ASHORE_AFTER", 3f);
            var cam = new Vector2(EnvF("HH_BERTH_CAMX", 209f), EnvF("HH_BERTH_CAMY", 1.5f));
            string dir = System.IO.Path.Combine(_root, "going-ashore");
            Directory.CreateDirectory(dir);
            Time.captureFramerate = Fps;
            PutThePlayerAt(cam + new Vector2(-60f, 40f));
            _clock.SeekTo(from - 2.0);
            yield return Camera(cam);
            for (int i = 0; i < 30; i++) { _clock.SeekTo(from - 2.0 + i / (double)Fps); yield return null; ForceHidden(); }

            var aboard = _hull.GetComponentInChildren<IsoCharacterSprite>(true);
            SpriteRenderer aboardSprite = aboard != null ? aboard.GetComponent<SpriteRenderer>() : null;
            HiddenHarbours.Art.CharacterFigurePresenter aboardFig = aboard != null ? aboard.GetComponent<HiddenHarbours.Art.CharacterFigurePresenter>() : null;
            Transform ashoreT = walk.FigureCharacter != null ? walk.FigureCharacter.transform : null;
            SpriteRenderer ashoreSprite = ashoreT != null ? ashoreT.GetComponent<SpriteRenderer>() : null;
            HiddenHarbours.Art.CharacterFigurePresenter ashoreFig = ashoreT != null ? ashoreT.GetComponent<HiddenHarbours.Art.CharacterFigurePresenter>() : null;
            Note($"aboard figure {(aboard != null ? Path(aboard.transform) : "-")} presenter {aboardFig != null}; ashore figure presenter {ashoreFig != null}");

            var csv = new StringBuilder("frame,clock,hour,file,stage,hullX,hullY,heading,step,onLadder,ashore," +
                                        "aboardSprite,aboardMesh,aboardWhy,aboardKey,aboardX,aboardY," +
                                        "ashoreSprite,ashoreMesh,ashoreWhy,ashoreKey,ashoreFrame,ashoreX,ashoreY,ashoreOrder," +
                                        "crateAshore,crateAshoreOrder,crateAshoreX,crateAshoreY,crateDeck,crateDeckOrder,crateDeckX,crateDeckY,drawn,heldHeading\n");
            int frames = Mathf.CeilToInt((float)((to - from) * Fps));
            int shot = 0;
            bool legNoted = false;
            for (int n = 0; n <= frames; n++)
            {
                double t = from + n / (double)Fps;
                // Three frames on the same clock: a plate rendered straight after one Update shows that Update with
                // the LAST frame's LateUpdate (the figure presenters, her place on the ladder), a mix the game never
                // draws; and a seek is read by the next frame's Update. After the third, every phase ran on t.
                for (int settle = 0; settle < 3; settle++)
                {
                    _clock.SeekTo(t);
                    yield return null;
                }
                ForceHidden();
                bool dense = !double.IsNaN(ladderUp) && t >= ladderUp - 2.0 && t <= ladderTop + 3.0;
                string file = "";
                if (dense || n % (Fps / 4) == 0)
                {
                    file = $"ashore_{n:00000}.png";
                    SaveFrame(System.IO.Path.Combine(dir, file));
                    shot++;
                }
                NpcPotBoatPose pose = _today.PoseAt(t);
                NpcLandingMoment m = landing.IsLandingAt(t) ? landing.MomentAt(t) : default;
                if (m.OnLadder && !legNoted)
                {
                    NpcLadderLeg leg = walk.LadderLeg();
                    Note($"ladder leg at {t:0.00}: foot {leg.Foot} rungs {leg.RungsStart} seat {leg.Seat} top {leg.Top} heading {leg.ClimberHeading:0} " +
                         $"gap {leg.GapMetres:0.00} m, across {leg.AcrossSeconds:0.00} wait {leg.WaitSeconds:0.00} climb {leg.ClimbSeconds:0.00} off {leg.OffSeconds:0.00} s; " +
                         $"ladders {BoardingLadders.Count}");
                    legNoted = true;
                }
                bool aboardMesh = aboardFig != null && aboardFig.DrawsInsteadOfSprite;
                bool aboardSpr = aboardSprite != null && aboardSprite.enabled && !aboardSprite.forceRenderingOff && aboardSprite.gameObject.activeInHierarchy;
                bool ashoreMesh = ashoreFig != null && ashoreFig.DrawsInsteadOfSprite;
                bool ashoreSpr = ashoreSprite != null && ashoreSprite.enabled && !ashoreSprite.forceRenderingOff;
                Vector3 ap = aboardMesh && aboardFig.Figure != null && aboardFig.Figure.FacetTransform != null
                    ? aboardFig.Figure.FacetTransform.position : (aboard != null ? aboard.transform.position : Vector3.zero);
                Vector3 sp = ashoreT != null ? ashoreT.position : Vector3.zero;
                SpriteRenderer ca = walk.InHands, cd = deck != null ? deck.InHand : null;
                bool caOn = ca != null && ca.enabled, cdOn = cd != null && cd.enabled;
                int drawn = ((aboardMesh || aboardSpr) ? 1 : 0) + ((ashoreMesh || ashoreSpr) ? 1 : 0);
                csv.Append(string.Format(CultureInfo.InvariantCulture,
                    "{0},{1:0.000},{2},{3},{4},{5:0.000},{6:0.000},{7:0.0},{8},{9},{10},{11},{12},{13},{14},{15:0.000},{16:0.000},{17},{18},{19},{20},{21},{22:0.000},{23:0.000},{24},{25},{26},{27:0.000},{28:0.000},{29},{30},{31:0.000},{32:0.000},{33},{34:0.0}\n",
                    n, t, Hm(t), file, pose.Stage, pose.Position.x, pose.Position.y, pose.HeadingDegrees, m.Step, m.OnLadder, m.Ashore,
                    aboardSpr, aboardMesh, aboardFig != null ? aboardFig.WhyNot.ToString() : "-", aboardFig != null ? aboardFig.DrawnStateKey : "-", ap.x, ap.y,
                    ashoreSpr, ashoreMesh, ashoreFig != null ? ashoreFig.WhyNot.ToString() : "-", ashoreFig != null ? ashoreFig.DrawnStateKey : "-",
                    ashoreFig != null ? ashoreFig.DrawnFrame : -1, sp.x, sp.y, ashoreSprite != null ? ashoreSprite.sortingOrder : 0,
                    caOn, caOn ? ca.sortingOrder : 0, caOn ? ca.transform.position.x : 0f, caOn ? ca.transform.position.y : 0f,
                    cdOn, cdOn ? cd.sortingOrder : 0, cdOn ? cd.transform.position.x : 0f, cdOn ? cd.transform.position.y : 0f,
                    drawn, m.HeadingDegrees));
            }
            File.WriteAllText(System.IO.Path.Combine(dir, "frames.csv"), csv.ToString());
            Note($"going ashore: {frames + 1} frames logged, {shot} pictures, {Hm(from)}-{Hm(to)}, camera {cam}");
            Flush();
        }

        /// <summary>
        /// Her ride alongside: at her berth through three windows of the day (the evening after she is fast, the
        /// lowest and the highest water she lies at), every frame at the game's rate, her drawn heave (the rig's
        /// canned rock plus the sea's ride), the sea's dominant train and the wind-fetch shelter at her berth and
        /// out in open water, then the decor drawn near her with its sorting. Pictures every half second.
        /// </summary>
        [UnityTest, Timeout(Timeout), Explicit("alongside bob measurement and pictures; run by name only")]
        public IEnumerator Zz_AlongsideBob_Probe()
        {
            yield return Begin();
            SwellAsBefore();
            yield return Bind();
            NpcPotBoats boats = NpcPotBoats.Instance;
            NpcPotDeck deck = boats.DeckOf(PotDayId);
            Assert.IsNotNull(deck);
            double home = _today.TripReturnSeconds[_today.TripReturnSeconds.Length - 1];
            float seconds = EnvF("HH_BOB_SECONDS", 20f);
            int every = Mathf.Max(1, EnvI("HH_BOB_EVERY", Fps / 2));
            // Her berth windows: the evening, then the lowest and highest water while she lies at the berth.
            double low = double.NaN, high = double.NaN;
            float lowLevel = float.MaxValue, highLevel = float.MinValue;
            for (double t = _today.ActiveFromSeconds - 0.5 * _spd; t < home + 0.5 * _spd; t += 30.0)
            {
                NpcPotBoatPose p = _today.PoseAt(t);
                if (p.Stage != NpcPotBoatStage.AtBerth || (p.Position - _def.BerthPosition).sqrMagnitude > 0.01f) continue;
                float level = GameServices.Environment.WaterLevelAt(t);
                if (level < lowLevel) { lowLevel = level; low = t; }
                if (level > highLevel) { highLevel = level; high = t; }
            }
            var windows = new List<(string name, double from)> { ("evening", home + 30.0) };
            if (!double.IsNaN(low)) windows.Add(("low", low));
            if (!double.IsNaN(high)) windows.Add(("high", high));
            var cam = new Vector2(EnvF("HH_BERTH_CAMX", 209f), EnvF("HH_BERTH_CAMY", 1.5f));
            string dir = System.IO.Path.Combine(_root, "alongside-bob");
            Directory.CreateDirectory(dir);
            Time.captureFramerate = Fps;
            PutThePlayerAt(cam + new Vector2(-60f, 40f));
            var csv = new StringBuilder("window,frame,clock,file,water,heaveM,rideM,roll,pitch,visualY,rootY,hullOrder,seaState," +
                                        "domAmp,domWavelength,fetchBerth,fetchOpen,displaced,hullWaves,harbour\n");
            foreach (var w in windows)
            {
                _clock.SeekTo(w.from - 2.0);
                yield return Camera(cam);
                for (int i = 0; i < 2 * Fps; i++) { _clock.SeekTo(w.from - 2.0 + i / (double)Fps); yield return null; ForceHidden(); }
                int frames = Mathf.CeilToInt(seconds * Fps);
                for (int n = 0; n <= frames; n++)
                {
                    double t = w.from + n / (double)Fps;
                    _clock.SeekTo(t);
                    yield return null;
                    ForceHidden();
                    string file = "";
                    if (n % every == 0)
                    {
                        file = $"{w.name}_{n:00000}.png";
                        SaveFrame(System.IO.Path.Combine(dir, file));
                    }
                    IBoatHullPresenter hull = deck.LiveHull();
                    var group = _hull.GetComponent<UnityEngine.Rendering.SortingGroup>();
                    float amp = 0f, wl = 0f;
                    if (SharedWaveField.TryGet(out WaveTrains trains)) { amp = trains.Dominant.Amplitude; wl = trains.Dominant.Wavelength; }
                    Vector2 at = _hull.transform.position;
                    csv.Append(string.Format(CultureInfo.InvariantCulture,
                        "{0},{1},{2:0.000},{3},{4:0.0000},{5:0.0000},{6:0.0000},{7:0.00},{8:0.00},{9:0.0000},{10:0.0000},{11},{12:0.000},{13:0.0000},{14:0.00},{15:0.000},{16:0.000},{17},{18},{19:0.0000}\n",
                        w.name, n, t, file, GameServices.Environment.WaterLevelAt(t),
                        hull != null ? hull.AppliedHeaveMeters : float.NaN, hull != null ? hull.DrawnRideMeters : float.NaN,
                        hull != null ? hull.AppliedRollDegrees : float.NaN, hull != null ? hull.AppliedPitchDegrees : float.NaN,
                        hull != null && hull.Visual != null ? hull.Visual.position.y : float.NaN, at.y,
                        group != null ? group.sortingOrder : int.MinValue, GameServices.Environment.Sample().SeaState01,
                        amp, wl, GameServices.FetchEnvelopeAt(at), GameServices.FetchEnvelopeAt(at + new Vector2(0f, -80f)),
                        DisplacedSea.IsActive, HullWaves.IsActive, GameServices.SwellShelter.HarbourTransmissionAt(at)));
                }
            }
            File.WriteAllText(System.IO.Path.Combine(dir, "bob.csv"), csv.ToString());

            // What is drawn near her berth, and in what order: the ladder, the piles, the fenders.
            var decor = new StringBuilder("path,layer,order,group,groupOrder,posY,boundsMinY,boundsMaxY,boundsMinX,boundsMaxX\n");
            var box = new Rect(_def.BerthPosition.x - 8f, _def.BerthPosition.y - 3f, 16f, 8f);
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                Bounds b = r.bounds;
                if (b.max.x < box.xMin || b.min.x > box.xMax || b.max.y < box.yMin || b.min.y > box.yMax) continue;
                var g = r.GetComponentInParent<UnityEngine.Rendering.SortingGroup>();
                decor.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5:0.000},{6:0.000},{7:0.000},{8:0.000},{9:0.000}\n",
                    Path(r.transform).Replace(',', ';'), r.sortingLayerName, r.sortingOrder, g != null ? Path(g.transform).Replace(',', ';') : "-",
                    g != null ? g.sortingOrder : 0, r.transform.position.y, b.min.y, b.max.y, b.min.x, b.max.x));
            }
            File.WriteAllText(System.IO.Path.Combine(dir, "decor.csv"), decor.ToString());
            Note($"alongside bob: {windows.Count} windows of {seconds:0} s; low water {lowLevel:0.00} at {Hm(low)}, high {highLevel:0.00} at {Hm(high)}");
            Flush();
        }

        /// <summary>
        /// The player's dory in the harbour's swell: the dory hull (boat.dory) on the shared ride and rock, first lying
        /// at his berth abreast of his ladder (the builder's dock zone) for HH_BOB_SECONDS, then run straight out
        /// through the harbour mouth to open water at HH_MOUTH_SPEED m/s. Every frame: where she is, the harbour's
        /// share of the swell there, the dominant train's reach, her drawn heave and ride, roll and pitch. Pictures at
        /// the berth every HH_BOB_EVERY frames. HH_SWELL_BEFORE=1 takes the harbour out first: the A/B.
        /// </summary>
        [UnityTest, Timeout(Timeout), Explicit("the player's dory in the harbour swell; run by name only")]
        public IEnumerator Zz_PlayerDorySwell_Probe()
        {
            yield return Begin();
            SwellAsBefore();
            yield return Bind();
            // The player's own dory, the live one, held on the water where the probe puts her (kinematic, so her
            // physics neither drifts nor fights the placement; her ride and rock run as in play).
            BoatController live = null;
            foreach (var controller in Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None))
            {
                Note($"live player boat: {Path(controller.transform)} hull {(controller.Hull != null ? controller.Hull.Id : "-")} at {(Vector2)controller.transform.position}");
                if (live == null) live = controller;
            }
            Assert.IsNotNull(live, "no live player boat");
            var body = live.GetComponent<Rigidbody2D>();
            if (body != null) { body.linearVelocity = Vector2.zero; body.angularVelocity = 0f; body.bodyType = RigidbodyType2D.Kinematic; }
            // Her presenter is the one her wave motion drives (a plain object, not a component).
            var waveMotion = live.GetComponentInChildren<BoatWaveMotion>(true);
            var hullProperty = typeof(BoatWaveMotion).GetProperty("Hull",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            IBoatHullPresenter presenter = waveMotion != null ? hullProperty?.GetValue(waveMotion) as IBoatHullPresenter : null;
            Vector2 berth = StPetersBuilder.DockZonePos;
            void Place(Vector2 at)
            {
                if (body != null) { body.position = at; body.rotation = -90f; body.linearVelocity = Vector2.zero; body.angularVelocity = 0f; }
                live.transform.SetPositionAndRotation(new Vector3(at.x, at.y, live.transform.position.z), Quaternion.Euler(0f, 0f, -90f));
            }
            Place(berth);
            for (int i = 0; i < 10; i++) yield return null;
            Note($"dory {live.Hull?.Id} placed at {berth} heading 90; presenter {(presenter != null ? presenter.GetType().Name : "none")}");

            double from = _today.TripReturnSeconds[_today.TripReturnSeconds.Length - 1] + 30.0;
            float seconds = EnvF("HH_BOB_SECONDS", 20f);
            float speed = EnvF("HH_MOUTH_SPEED", 2.5f);
            Vector2 seaward = new Vector2(EnvF("HH_MOUTH_DX", 110f), EnvF("HH_MOUTH_DY", -110f));
            int every = Mathf.Max(1, EnvI("HH_BOB_EVERY", Fps / 2));
            string dir = System.IO.Path.Combine(_root, "dory-swell");
            Directory.CreateDirectory(dir);
            Time.captureFramerate = Fps;
            PutThePlayerAt(berth + new Vector2(-60f, 40f));
            var csv = new StringBuilder("window,frame,clock,file,x,y,harbour,swellReach,heaveM,rideM,roll,pitch,seaState\n");
            _clock.SeekTo(from - 2.0);
            yield return Camera(berth);
            for (int i = 0; i < 2 * Fps; i++) { _clock.SeekTo(from - 2.0 + i / (double)Fps); yield return null; ForceHidden(); }
            int atBerth = Mathf.CeilToInt(seconds * Fps);
            int crossing = Mathf.CeilToInt(seaward.magnitude / Mathf.Max(0.1f, speed) * Fps);
            for (int n = 0; n <= atBerth + crossing; n++)
            {
                bool moving = n > atBerth;
                Vector2 at = moving ? berth + seaward * ((n - atBerth) / (float)crossing) : berth;
                Place(at);
                double t = from + n / (double)Fps;
                _clock.SeekTo(t);
                yield return null;
                ForceHidden();
                string file = "";
                if (!moving && n % every == 0)
                {
                    file = $"dory_{n:00000}.png";
                    SaveFrame(System.IO.Path.Combine(dir, file));
                }
                float reach = 1f;
                if (SharedWaveField.TryGet(out WaveTrains trains))
                    reach = GameServices.FetchAt(at).ForTrain(SwellMath.FirstSlot, trains[SwellMath.FirstSlot].Wavelength);
                csv.Append(string.Format(CultureInfo.InvariantCulture,
                    "{0},{1},{2:0.000},{3},{4:0.000},{5:0.000},{6:0.0000},{7:0.0000},{8:0.0000},{9:0.0000},{10:0.00},{11:0.00},{12:0.000}\n",
                    moving ? "mouth" : "berth", n, t, file, at.x, at.y, GameServices.SwellShelter.HarbourTransmissionAt(at), reach,
                    presenter != null ? presenter.AppliedHeaveMeters : float.NaN, presenter != null ? presenter.DrawnRideMeters : float.NaN,
                    presenter != null ? presenter.AppliedRollDegrees : float.NaN, presenter != null ? presenter.AppliedPitchDegrees : float.NaN,
                    GameServices.Environment.Sample().SeaState01));
            }
            File.WriteAllText(System.IO.Path.Combine(dir, "dory.csv"), csv.ToString());
            Note($"dory swell: {seconds:0} s at the berth {berth}, then {seaward.magnitude:0} m out at {speed:0.0} m/s");
            Flush();
        }

        /// <summary>HH_SWELL_BEFORE=1: register this region's swell again with its harbour taken out (the cove kept), so
        /// a probe measures the sea as it was before the harbour sheltered the swell.</summary>
        private void SwellAsBefore()
        {
            SwellShelterSettings now = GameServices.SwellShelter;
            Note($"harbour shelter: bounds {now.Harbour} share {now.HarbourSwellShare:0.00} feather {now.HarbourFeather:0.0} m (region {GameServices.CurrentRegionId})");
            if (EnvI("HH_SWELL_BEFORE", 0) != 1) return;
            now.Harbour = Vector4.zero;
            now.HarbourSwellShare = 0f;
            now.HarbourFeatherMeters = 0f;
            GameServices.RegisterSwellClimate(GameServices.CurrentRegionId, GameServices.SwellClimate, now);
            Note("HH_SWELL_BEFORE: the harbour is taken out; the sea is as it was before it sheltered the swell");
        }

        /// <summary>
        /// The pier's ladders and fender strings against the water: at the day's lowest and highest water while the
        /// island lobster boat lies at her berth, with her there (two frames half her bob period apart, so she is seen
        /// high and low) and with her hidden, at the landing ladder and at the player's ladder. Pictures only, plus
        /// fittings.csv: each hung fitting's lip, datum and the row its cut is on at that tide.
        /// </summary>
        [UnityTest, Timeout(Timeout), Explicit("wharf fittings against the water; run by name only")]
        public IEnumerator Zz_WharfFittings_Probe()
        {
            yield return Begin();
            yield return Bind();
            double low = double.NaN, high = double.NaN;
            float lowLevel = float.MaxValue, highLevel = float.MinValue;
            for (double t = _today.ActiveFromSeconds - 0.5 * _spd; t < _today.ActiveUntilSeconds + 0.5 * _spd; t += 30.0)
            {
                NpcPotBoatPose p = _today.PoseAt(t);
                if (p.Stage != NpcPotBoatStage.AtBerth || (p.Position - _def.BerthPosition).sqrMagnitude > 0.01f) continue;
                float level = GameServices.Environment.WaterLevelAt(t);
                if (level < lowLevel) { lowLevel = level; low = t; }
                if (level > highLevel) { highLevel = level; high = t; }
            }
            string dir = System.IO.Path.Combine(_root, "wharf-fittings");
            Directory.CreateDirectory(dir);
            var csv = new StringBuilder("tide,water,name,x,lipY,lipElevation,datum,cutRow\n");
            var cams = new[] { ("landing", new Vector2(EnvF("HH_BERTH_CLOSEX", 210f), EnvF("HH_BERTH_CLOSEY", 1f))),
                               ("player", (Vector2)StPetersBuilder.DockZonePos + new Vector2(0f, 1f)) };
            // The player's own dory lies at his berth, abreast of his ladder, for the player's-ladder shots.
            BoatController his = Object.FindFirstObjectByType<BoatController>();
            if (his != null)
            {
                var body = his.GetComponent<Rigidbody2D>();
                Vector2 berth = StPetersBuilder.DockZonePos;
                if (body != null) { body.bodyType = RigidbodyType2D.Kinematic; body.linearVelocity = Vector2.zero; body.angularVelocity = 0f; body.position = berth; body.rotation = -90f; }
                his.transform.SetPositionAndRotation(new Vector3(berth.x, berth.y, his.transform.position.z), Quaternion.Euler(0f, 0f, -90f));
                Note($"his boat {his.Hull?.Id} at {berth}");
            }
            Time.captureFramerate = Fps;
            foreach ((string tag, double t) in new[] { ("low", low), ("high", high) })
            {
                if (double.IsNaN(t)) continue;
                float water = GameServices.Environment.WaterLevelAt(t);
                foreach (var face in Object.FindObjectsByType<HiddenHarbours.Art.TidalFaceWaterline>(FindObjectsSortMode.None))
                {
                    string n = face.gameObject.name;
                    if (n != "Fitting_ladder" && n != "Fitting_tyre") continue;
                    var sr = face.GetComponent<SpriteRenderer>();
                    var mpb = new MaterialPropertyBlock();
                    sr.GetPropertyBlock(mpb);
                    Vector4 decode = mpb.GetVector("_HHFaceHeightDecode");
                    float datum = -decode.z;
                    csv.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1:0.000},{2},{3:0.000},{4:0.000},{5:0.000},{6:0.000},{7:0.000}\n",
                        tag, water, Path(face.transform).Replace(',', ';'), face.transform.position.x, face.LipWorldY, face.LipElevation, datum,
                        face.LipWorldY + (water - datum) * IsoGround.HeightScale));
                }
                foreach ((string cam, Vector2 at) in cams)
                {
                    PutThePlayerAt(at + new Vector2(-60f, 40f));
                    yield return Camera(at);
                    foreach (bool boat in new[] { true, false })
                    {
                        foreach (Renderer r in _hull.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !boat;
                        if (his != null) foreach (Renderer r in his.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !boat;
                        int shots = boat ? 2 : 1;
                        for (int k = 0; k < shots; k++)
                        {
                            double at0 = t + k * 2.5;
                            for (int i = 0; i < 40; i++) { _clock.SeekTo(at0 - 40.0 / Fps + i / (double)Fps); yield return null; ForceHidden(); }
                            string file = $"{tag}_{cam}_{(boat ? "boat" : "noboat")}{(shots > 1 ? "_" + k : "")}.png";
                            SaveFrame(System.IO.Path.Combine(dir, file));
                            var view = _stage.Camera;
                            Note(string.Format(CultureInfo.InvariantCulture, "{0}: water {1:0.000} camera ({2:0.000},{3:0.000}) ortho {4:0.000} {5}x{6}; hull at ({7:0.000},{8:0.000})",
                                file, GameServices.Environment.WaterLevelAt(_clock.TotalSeconds), view.transform.position.x, view.transform.position.y,
                                view.orthographicSize, W, H, _hull.transform.position.x, _hull.transform.position.y));
                        }
                    }
                    foreach (Renderer r in _hull.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
                    if (his != null) foreach (Renderer r in his.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
                }
            }
            File.WriteAllText(System.IO.Path.Combine(dir, "fittings.csv"), csv.ToString());
            Note($"wharf fittings: low water {lowLevel:0.00} m at {Hm(low)}, high {highLevel:0.00} m at {Hm(high)}");
            Flush();
        }

        /// <summary>The player's boat, moored at his berth as the plates need him: the arrival hull on her owner's
        /// art, bow east, at the dock zone.</summary>
        private IEnumerator PlaceHisBoat()
        {
            var owner = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(StPetersArrivalOpening.SkipperPath);
            Assert.IsNotNull(owner, StPetersArrivalOpening.SkipperPath);
            _his = new GameObject("PlateHisBoat");
            _his.SetActive(false);
            _his.transform.position = new Vector3(StPetersBuilder.DockZonePos.x, StPetersBuilder.DockZonePos.y, 0f);
            var moored = _his.AddComponent<MooredBoat>();
            moored.Configure(owner, 90f);
            _his.SetActive(true);
            for (int i = 0; i < 10; i++) yield return null;
            Note($"his boat placed at {StPetersBuilder.DockZonePos} heading 90 ({owner.Boat?.Id}); drawn {Drawn(moored)}");
        }

        // A short water review at the game lens. The planned hull owns her approach and stop.
        [UnityTest, Timeout(Timeout), Explicit("Set HH_BERTH_DIR and select by name")]
        public IEnumerator Zz_WaterAtBerth()
        {
            yield return Begin();
            yield return Bind();
            Assert.IsNotNull(_def);
            Assert.IsNotEmpty(_today.TripReturnSeconds);
            Time.captureFramerate = Fps;
            var at = _def.BerthPosition;
            PutThePlayerAt(at + Vector2.up * 40f);
            yield return Camera(at);
            // The return timestamp includes the time spent making fast at zero speed.
            double home = _today.ReturnSeconds - _def.MakeFastSeconds;
            _clock.TimeScale = 0f;
            // Advance in real clock steps across the last metres so the foam has a history.
            for (int i = -6 * Fps; i <= 8 * Fps; ++i)
            {
                double t = home + i / (double)Fps;
                _clock.SeekTo(t);
                yield return null;
                ForceHidden();
                if (i != -3 * Fps && i != 8 * Fps) continue;
                float speed = _today.VelocityAt(t).magnitude;
                Note($"return {i / Fps}s at {Hm(t)} stage {_today.PoseAt(t).Stage} speed {speed:0.000} m/s, hull {_hull.transform.position}");
                if (i > 0) Assert.Zero(speed);
                else Assert.Greater(speed, 0f, "the approach must still be underway");
                yield return WaterStill($"return{i / Fps}");
            }
            yield return PlaceHisBoat();
            yield return Camera(StPetersBuilder.DockZonePos);
            foreach (int hour in new[] { 12, 22 })
            {
                _clock.SeekTo(At(hour));
                for (int i = 0; i < 90; ++i) yield return null;
                yield return WaterStill($"alongside{hour}");
            }
            // Same midwinter flurry preview as WinterPlates, looking across the beach.
            var beach = new Vector2(31f, -75f);
            PutThePlayerAt(beach + Vector2.up * 40f);
            yield return Camera(beach);
            var previous = HiddenHarbours.Art.RainEmitter.PreviewKind;
            try
            {
                HiddenHarbours.Art.RainEmitter.PreviewKind = HiddenHarbours.Art.SnowKind.Flurries;
                double day = 3 * GameServices.DaysPerSeason + 13 - GameServices.Config.StartDayOfYear;
                _clock.SeekTo((day + 0.5) * _spd);
                HiddenHarbours.Art.FoliageSnowBridge.PublishFromClock();
                HiddenHarbours.Art.TreeSeasonBridge.ApplyAll();
                for (int i = 0; i < 90; ++i) yield return null;
                Assert.Greater(GameServices.SnowToday.Cover, 0f);
                Note($"winter day {day}, cover {GameServices.SnowToday.Cover}");
                yield return WaterStill("winter");
            }
            finally { HiddenHarbours.Art.RainEmitter.PreviewKind = previous; }
            Flush();
        }

        private IEnumerator WaterStill(string name)
        {
            for (int i = 0; i < 3; ++i) { yield return null; ForceHidden(); }
            SaveFrame(System.IO.Path.Combine(_root, name + ".png"));
        }

        /// <summary>The still pictures: the harbour wide (day and dusk, in game-zoom tiles), her alongside at the day's
        /// lowest and highest water, the deck joint by the dory, and the new stretch at night under its lamp.</summary>
        private IEnumerator Stills()
        {
            string dir = System.IO.Path.Combine(_root, "stills");
            Directory.CreateDirectory(dir);
            float viewH = GameLens, viewW = GameLens * W / H;
            foreach ((string tag, float hour) in new[] { ("day", 12.5f), ("dusk", 20.6f) })
            {
                int row = 0;
                for (float y = 6.5f; y > -20f; y -= viewH, row++)
                {
                    int col = 0;
                    for (float x = 186f; x < 262f; x += viewW, col++)
                        yield return Still(System.IO.Path.Combine(dir, $"wide-{tag}_r{row}_c{col}.png"), At(hour), new Vector2(x, y));
                }
            }
            // Her alongside at the lowest and highest water while she lies at her berth.
            double lo = double.NaN, hi = double.NaN; float loH = float.MaxValue, hiH = float.MinValue;
            for (double t = At(0f); t < At(24f); t += 30.0)
            {
                if (_today.PoseAt(t).Stage != NpcPotBoatStage.AtBerth) continue;
                float h = _env.TideHeightAt(t);
                if (h < loH) { loH = h; lo = t; }
                if (h > hiH) { hiH = h; hi = t; }
            }
            var close = new Vector2(EnvF("HH_BERTH_CLOSEX", 210f), EnvF("HH_BERTH_CLOSEY", 2f));
            if (!double.IsNaN(lo)) yield return Still(System.IO.Path.Combine(dir, "alongside-low.png"), lo, close);
            if (!double.IsNaN(hi)) yield return Still(System.IO.Path.Combine(dir, "alongside-high.png"), hi, close);
            Note($"alongside stills: low water {loH:0.00} m at {(double.IsNaN(lo) ? "-" : Hm(lo))}, high {hiH:0.00} m at {(double.IsNaN(hi) ? "-" : Hm(hi))}");
            yield return Still(System.IO.Path.Combine(dir, "deck-joint-day.png"), At(12.5f), new Vector2(213.5f, 5f));
            yield return Still(System.IO.Path.Combine(dir, "new-stretch-night.png"), At(23.5f), new Vector2(226f, 3f));
            yield return Still(System.IO.Path.Combine(dir, "new-stretch-dusk.png"), At(20.6f), new Vector2(226f, 3f));
            Flush();
        }

        private IEnumerator Still(string path, double t, Vector2 cam)
        {
            Time.captureFramerate = Fps;
            PutThePlayerAt(cam + new Vector2(-60f, 40f));
            yield return Camera(cam);
            for (int i = 0; i < 40; i++) { _clock.SeekTo(t - 40.0 / Fps + i / (double)Fps); yield return null; ForceHidden(); }
            SaveFrame(path);
            Note($"still {System.IO.Path.GetFileName(path)} at {Hm(t)} camera {cam} tide {_env.TideHeightAt(t):0.00} m");
        }

        // ------------------------------------------------------------------------------------------ measuring

        private IEnumerator Bind()
        {
            NpcPotBoats pb = NpcPotBoats.Instance;
            for (int i = 0; i < 30 && pb != null && pb.BoundCount == 0; i++) yield return null;
            Assert.IsNotNull(pb, "no pot boat presenter");
            var lib = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            if (!pb.IsBound(PotDayId) && lib != null)
            {
                var moored = Object.FindObjectsByType<MooredBoat>(FindObjectsSortMode.None);
                foreach (NpcPotDayDef d in lib.Days)
                {
                    if (d == null || d.Id != PotDayId) continue;
                    foreach (MooredBoat m in moored)
                        if (m.Owner != null && m.Owner.Id == d.OwnerId)
                            Note($"bind {d.Id} -> {pb.TryBind(d, m)}");
                }
            }
            for (int i = 0; i < 10; i++) yield return null;
            pb.TryGetBoat(PotDayId, out _def, out _hull, out _);
            if (_def == null) yield break;
            GameConfig cfg = GameServices.Config;
            _today = NpcPotDay.Build(_def, _env.WorldSeed, _day, _spd, cfg.DaysPerSeason, cfg.StartDayOfYear);
            BoatHullDef hullDef = _hull.Owner != null ? _hull.Owner.Boat : null;
            _halfBeam = HullPresence.HalfBeamOf(hullDef);
            Note($"day {_day}: fishing {_today.Fishing} setting {_today.SettingDay}; active {Hm(_today.ActiveFromSeconds)}-{Hm(_today.ActiveUntilSeconds)}; " +
                 $"alongside from {Hm(_today.AlongsideFromSeconds)}; leaves berth {Hm(_today.LeavesBerthSeconds)}");
            for (int k = 0; k < _today.TripDepartSeconds.Length; k++)
                Note($"  trip {k}: out {Hm(_today.TripDepartSeconds[k])} home {Hm(_today.TripReturnSeconds[k])} (clock {_today.TripReturnSeconds[k]:0.00})");
            Note($"hull {(hullDef != null ? hullDef.Id : "-")}: length {(hullDef != null ? hullDef.LengthMeters : 0f):0.00} m, half-beam {_halfBeam:0.00} m");
            Note($"def berth {_def.BerthPosition} heading {_def.BerthHeadingDegrees}; mooring {_def.MooringPosition} heading {_def.MooringHeadingDegrees}");
        }

        private void Survey()
        {
            Rect deck = StPetersWharf.WholeFootprint();
            Note($"wharf deck footprint (StPetersWharf.WholeFootprint): x {deck.xMin:0.000}..{deck.xMax:0.000}, y {deck.yMin:0.000}..{deck.yMax:0.000}");
            Vector2 berth = _def.BerthPosition;
            Note($"hull presences within {SurveyRadius} m of the berth:");
            foreach (IHullPresence p in HullPresences.Active)
            {
                if (p == null) continue;
                HullFootprint f = p.Footprint;
                if ((f.Center - berth).magnitude > SurveyRadius) continue;
                var c = p as Component;
                Note($"  {(c != null ? Path(c.transform) : p.ToString())}: {f}; drawn {Drawn(c)}; rise {p.PictureRise:0.000}");
            }
            Note("colliders within 12 m of the berth:");
            foreach (Collider2D col in Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
            {
                if (col == null || !col.enabled) continue;
                Bounds b = col.bounds;
                if (Vector2.Distance(b.ClosestPoint(berth), berth) > 12f) continue;
                Note($"  {Path(col.transform)} [{col.GetType().Name}{(col.isTrigger ? ", trigger" : "")}]: x {b.min.x:0.00}..{b.max.x:0.00}, y {b.min.y:0.00}..{b.max.y:0.00}");
            }
        }

        private static string Drawn(Component c)
        {
            if (c == null) return "-";
            bool any = false;
            Bounds all = default;
            foreach (Renderer r in c.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r is LineRenderer) continue;
                if (!any) { all = r.bounds; any = true; } else all.Encapsulate(r.bounds);
            }
            return any ? $"x {all.min.x:0.00}..{all.max.x:0.00}, y {all.min.y:0.00}..{all.max.y:0.00}" : "nothing";
        }

        private static string Path(Transform t)
        {
            string s = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return s.Replace(",", " ");
        }

        /// <summary>Her whole working day off the plan at 0.1 clock second, with the clear water to the wharf
        /// deck and to every other hull at the wharf as they lie now.</summary>
        private void WriteTrack()
        {
            Rect deck = StPetersWharf.WholeFootprint();
            HullFootprint deckBox = HullFootprint.FromHeading(deck.center, 90f, deck.width, deck.height * 0.5f);
            var others = new List<(string name, HullFootprint f)>();
            foreach (IHullPresence p in HullPresences.Active)
            {
                if (p == null) continue;
                var c = p as Component;
                if (c != null && _hull != null && c.transform.IsChildOf(_hull.transform)) continue;
                if (c != null && _hull != null && _hull.transform.IsChildOf(c.transform)) continue;
                HullFootprint f = p.Footprint;
                if ((f.Center - _def.BerthPosition).magnitude > SurveyRadius) continue;
                others.Add((c != null ? c.name.Replace(",", " ") : "hull", f));
            }
            float length = _hull.Owner != null && _hull.Owner.Boat != null ? _hull.Owner.Boat.LengthMeters : 0f;
            var csv = new StringBuilder("clock,hour,stage,x,y,heading,speed,turnRate,wharfGap,nearestHull,nearestGap\n");
            const double step = 0.1;
            double t0 = _today.ActiveFromSeconds - 2.0, t1 = _today.ActiveUntilSeconds + 2.0;
            float lastHeading = float.NaN;
            var summary = new StringBuilder();
            float minWharf = float.MaxValue, minHull = float.MaxValue, maxTurn = 0f;
            string minHullName = "-";
            for (double t = t0; t <= t1; t += step)
            {
                NpcPotBoatPose pose = _today.PoseAt(t);
                bool harbour = (pose.Position - _def.BerthPosition).magnitude < SurveyRadius;
                float speed = _today.VelocityAt(t).magnitude;
                float turn = float.IsNaN(lastHeading) ? 0f : Mathf.DeltaAngle(lastHeading, pose.HeadingDegrees) / (float)step;
                lastHeading = pose.HeadingDegrees;
                if (!harbour) continue;
                HullFootprint me = HullFootprint.FromHeading(pose.Position, pose.HeadingDegrees, length, _halfBeam);
                float wharf = me.SignedGapTo(deckBox);
                float near = float.MaxValue; string nearName = "-";
                foreach (var o in others) { float g = me.SignedGapTo(o.f); if (g < near) { near = g; nearName = o.name; } }
                csv.Append(string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0000},{2},{3:0.000},{4:0.000},{5:0.0},{6:0.000},{7:0.0},{8:0.000},{9},{10:0.000}\n",
                    t, HourOf(t), pose.Stage, pose.Position.x, pose.Position.y, pose.HeadingDegrees, speed, turn, wharf, nearName, near));
                minWharf = Mathf.Min(minWharf, wharf);
                if (near < minHull) { minHull = near; minHullName = nearName; }
                if (Mathf.Abs(turn) > maxTurn && speed < 0.05f) maxTurn = Mathf.Abs(turn);
            }
            File.WriteAllText(System.IO.Path.Combine(_root, "track.csv"), csv.ToString());
            Note(string.Format(CultureInfo.InvariantCulture,
                "track within {0} m of the berth: least clear water to the wharf deck {1:0.000} m; to another hull {2:0.000} m ({3}); " +
                "fastest turn while stopped (speed under 0.05 m/s) {4:0.0} deg/s", SurveyRadius, minWharf, minHull, minHullName, maxTurn));
            NpcPotBoatPose rest = _today.PoseAt(_today.ReturnSeconds + 1.0);
            HullFootprint atBerth = HullFootprint.FromHeading(rest.Position, rest.HeadingDegrees, length, _halfBeam);
            Note($"at her berth: {atBerth}; clear water to the deck {atBerth.SignedGapTo(deckBox):0.000} m");
            foreach (var o in others) Note($"  to {o.name}: {atBerth.SignedGapTo(o.f):0.000} m ({o.f})");
        }

        private IEnumerable<(double, double)> HarbourStretches()
        {
            double from = double.NaN;
            for (double t = _today.ActiveFromSeconds; t <= _today.ActiveUntilSeconds; t += 0.1)
            {
                bool h = _today.PoseAt(t).Stage == NpcPotBoatStage.Harbour;
                if (h && double.IsNaN(from)) from = t;
                if (!h && !double.IsNaN(from))
                {
                    double to = t + _def.MakeFastSeconds;
                    from = double.IsNaN(from) ? t : from;
                    yield return (from, to);
                    from = double.NaN;
                }
            }
        }

        // ------------------------------------------------------------------------------------------ filming

        private IEnumerator Film(string name, double from, double to, Vector2 camAt)
        {
            string dir = System.IO.Path.Combine(_root, name);
            Directory.CreateDirectory(dir);
            Time.captureFramerate = Fps;
            PutThePlayerAt(camAt + new Vector2(-60f, 40f));
            _clock.SeekTo(from - 2.0);
            yield return Camera(camAt);
            for (int i = 0; i < 30; i++) { _clock.SeekTo(from - 2.0 + i / (double)Fps); yield return null; ForceHidden(); }
            var csv = new StringBuilder("file,clock,hour,stage,x,y,heading,speed\n");
            int frames = Mathf.CeilToInt((float)((to - from) * Fps));
            int shot = 0;
            for (int n = 0; n <= frames; n++)
            {
                double t = from + n / (double)Fps;
                _clock.SeekTo(t);
                yield return null;
                ForceHidden();
                if (n % (Fps / 2) != 0) continue;
                string file = $"{name}_{shot:000}.png";
                SaveFrame(System.IO.Path.Combine(dir, file));
                shot++;
                NpcPotBoatPose pose = _today.PoseAt(t);
                csv.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1:0.00},{2},{3},{4:0.000},{5:0.000},{6:0.0},{7:0.000}\n",
                    file, t, Hm(t), pose.Stage, pose.Position.x, pose.Position.y, pose.HeadingDegrees, _today.VelocityAt(t).magnitude));
            }
            File.WriteAllText(System.IO.Path.Combine(dir, "frames.csv"), csv.ToString());
            Note($"filmed {name}: {shot} frames, {Hm(from)}-{Hm(to)}, camera {camAt} lens {GameLens:0.###} m tall");
            Flush();
        }

        // ------------------------------------------------------------------------------------------ the stage

        private IEnumerator Begin()
        {
            _root = System.Environment.GetEnvironmentVariable(DirEnv);
            if (string.IsNullOrEmpty(_root)) Assert.Ignore($"writes only into a folder named by {DirEnv}");
            WharfNightStage.RequireAGraphicsDevice();
            string active = SaveStore.ActivePath;
            Assert.AreNotEqual(System.IO.Path.GetFullPath(SaveStore.DefaultPath), System.IO.Path.GetFullPath(active), "the real save must never be active");
            Assert.IsTrue(System.IO.Path.GetFullPath(active).StartsWith(@"D:\hh-boxes\", System.StringComparison.OrdinalIgnoreCase), "save not box-local: " + active);
            Directory.CreateDirectory(_root);
            Note($"active save {active}");

            if (!_loadedAny) _introOnEntry = GameServices.OpeningCinematicRunning;
            _loadedAny = true;
            _saveBefore = GameServices.Save;
            GameServices.Save = _plateSave = new PlateSave();
            _saveSwapped = true;
            _stage = new WharfNightStage(Scene, PlateDir);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            if (GameServices.Clock == null)
            {
                var live = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
                if (live != null) { GameServices.Clock = live; if (GameServices.Config == null) GameServices.Config = live.Config; }
            }
            _clock = GameServices.Clock;
            Assert.IsNotNull(_clock, "harness: no clock");
            Assert.IsNotNull(GameServices.Config, "harness: no config");
            _clock.IsHeld = false;
            _clock.IsPaused = false;
            _clock.TimeScale = 1f;
            _spd = GameServices.Config.SecondsPerDay;
            _env = GameServices.Environment as HiddenHarbours.Environment.EnvironmentService;
            Assert.IsNotNull(_env, "harness: no environment service");
            _env.DevForceSeaState = true;
            _env.DevSeaState01 = 0f;
            if (EnvI("HH_BERTH_NO_CURRENT", 0) == 1) GameServices.Environment = new StillWater(_env);
            _day = EnvI("HH_BERTH_DAY", 1114);
            Note($"seed {_env.WorldSeed}; SecondsPerDay {_spd}; sea forced calm; day {_day}");
            for (int f = 0; f < 240 && _player == null; f++)
            {
                Transform published = GameServices.PlayerTransform;
                _player = published != null ? published.GetComponent<PlayerWalkController>() : null;
                if (_player == null) yield return null;
            }
            Assert.IsNotNull(_player, "harness: no on-foot player");
            _playerBody = _player.GetComponent<Rigidbody2D>();
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f != null) _follow = f;
            _hidePlayer = true;
            ForceHidden();
            _clock.SeekTo(At(12f));
            for (int i = 0; i < 30; i++) { yield return null; ForceHidden(); }
        }

        private double At(float hour) => (_day + hour / 24.0) * _spd;
        private float HourOf(double t) => (float)((t / _spd - _day) * 24.0);
        private string Hm(double t) => HmOfHour(HourOf(t));

        private static string HmOfHour(float h)
        {
            h = Mathf.Repeat(h, 24f);
            int s = Mathf.FloorToInt(h * 3600f + 0.0001f);
            return $"{s / 3600:00}:{(s / 60) % 60:00}:{s % 60:00}";
        }

        private void PutThePlayerAt(Vector2 at)
        {
            if (_playerBody != null) { _playerBody.linearVelocity = Vector2.zero; _playerBody.position = at; }
            Vector3 was = _player.transform.position;
            _player.transform.position = new Vector3(at.x, at.y, was.z);
        }

        private void ForceHidden()
        {
            if (_player == null || !_hidePlayer) return;
            foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
        }

        private IEnumerator Camera(Vector2 at)
        {
            if (_rt == null)
            {
                yield return _stage.FrameOn(at);
                _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
                _stage.Camera.targetTexture = _rt;
            }
            if (_anchor == null) _anchor = _stage.Track(new GameObject("BerthAnchor"));
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            _follow.Target = _anchor.transform;
            _follow.Smooth = 1000f;
            Time.timeScale = 1f;
            _follow.SetFraming(GameLens, 0f);
            for (int f = 0; f < 20; f++) { yield return null; ForceHidden(); }
        }

        private void SaveFrame(string path)
        {
            UnityEngine.Camera cam = _stage.Camera;
            cam.Render();
            int w = _rt.width, h = _rt.height;
            if (_read == null) _read = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true);
            if (_out == null) _out = new Texture2D(w, h, TextureFormat.RGBA32, false);
            if (_pixels == null) _pixels = new Color32[w * h];
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            _read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _read.Apply(false);
            RenderTexture.active = prev;
            Color[] px = _read.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b);
                c = c.gamma;
                _pixels[i] = new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f),
                                         (byte)Mathf.RoundToInt(c.b * 255f), 255);
            }
            _out.SetPixels32(_pixels);
            _out.Apply(false);
            File.WriteAllBytes(path, _out.EncodeToPNG());
        }

        private static float EnvF(string key, float fallback)
        {
            string v = System.Environment.GetEnvironmentVariable(key);
            return string.IsNullOrEmpty(v) ? fallback : float.Parse(v, CultureInfo.InvariantCulture);
        }

        private static int EnvI(string key, int fallback)
        {
            string v = System.Environment.GetEnvironmentVariable(key);
            return string.IsNullOrEmpty(v) ? fallback : int.Parse(v, CultureInfo.InvariantCulture);
        }

        private void Note(string s)
        {
            _log.AppendLine(s);
            Flush();
        }

        private void Flush()
        {
            if (_root != null) File.WriteAllText(System.IO.Path.Combine(_root, "log.txt"), _log.ToString(), new UTF8Encoding(false));
        }
    }
}
