using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Plates for three faults a recorded clip showed: the ring the player's rod drew round a hooked fish, the
    /// hooked fish's shade (its size and where it sits against the line), and how fast the gulls and the dory's
    /// oars run when frames are captured at a fixed rate against live play. Explicit, and run only into a folder
    /// named by HH_CLIPFIX_DIR (a subfolder per HH_CLIPFIX_TAG, so a before and an after keep the same framing).
    /// The save is never written: a no-op save service stands in. St Peters' wharf head, 19:54, the sea held calm
    /// through the environment service's own dev override.
    /// </summary>
    public class ZzHookedFishAndGullPacePlate
    {
        private const string Scene = "StPeters";
        private const string PlateDir = "zz-hooked-fish-gulls";
        private const string DirEnv = "HH_CLIPFIX_DIR";
        private const string TagEnv = "HH_CLIPFIX_TAG";
        private const int Fps = 60;
        private const int W = 1920, H = 1080;
        private const int SettleFrames = 60;
        private const int Timeout = 3_600_000;
        private const float Hour = 19.9f;   // 19:54
        private const int Day = 1100;       // the clip's evening
        private const float Zoom2Height = 1080f / (2f * 32f);
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private WharfNightStage _stage;
        private bool _loadedAny, _introOnEntry, _saveSwapped;
        private ISaveService _saveBefore;
        private HiddenHarbours.Environment.EnvironmentService _env;
        private IGameClock _clock;
        private PlayerWalkController _player;
        private Rigidbody2D _playerBody;
        private CameraFollow _follow;
        private RenderTexture _rt;
        private Texture2D _read, _out;
        private Color32[] _pixels;
        private string _dir;
        private readonly StringBuilder _log = new StringBuilder();
        private double _spd;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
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
            _player = null; _playerBody = null; _clock = null; _follow = null;
            if (_stage != null) { yield return _stage.TearDown(); _stage = null; }
            if (!_loadedAny) yield break;
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = _introOnEntry;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _loadedAny = false;
            yield return null;
        }

        // ------------------------------------------------------------------------------------------ the fish

        /// <summary>The player's rod fight at the wharf head, puppeted from the wharf angler's timeline as the
        /// clip filmed it, drawn by his own presenters: a per-frame log of the line's water end, the shade and the
        /// ring, and two strips of frames (the deep fight and the surface fight).</summary>
        [UnityTest, Timeout(Timeout), Explicit("plate; run by name only")]
        public IEnumerator Zz_Fish_01_HookedRead()
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(DirEnv))) Assert.Ignore($"plates only into {DirEnv}");
            WharfNightStage.RequireAGraphicsDevice();
            yield return Begin("fish");
#if UNITY_EDITOR
            var activity = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcAnglingActivityDef>("Assets/_Project/Data/NPCs/Activities/WharfRodActivity.asset");
            var rodDef = UnityEditor.AssetDatabase.LoadAssetAtPath<ToolDef>("Assets/_Project/Data/Tools/Rod.asset");
#else
            NpcAnglingActivityDef activity = null; ToolDef rodDef = null;
#endif
            Assert.IsNotNull(activity, "harness: the wharf rod activity asset");
            Assert.IsNotNull(rodDef, "harness: the shipped rod");
            Assert.IsTrue(GameServices.ShoreCatch.TryGetStand(activity.CatchSpotId, out ShoreStand stand), "harness: the wharf head has no stand");
            AnglerScript script = activity.Script;
            script.CastReachM = 3.5f;
            script.CastBearingJitterDegrees = 0f;
            script.CastBearingDegrees = 0f;
            script.WaitMinSeconds = 2.5f;
            script.WaitMaxSeconds = 3.5f;
            float heading = stand.HeadingDegrees;
            Vector2 fwd = Compass(heading), right = Compass(heading + 90f);
            Vector2 at = stand.Position + right * 1.8f;
            ShoreEdge edge = stand.Edge.RelativeTo(at);
            int seed = _env.WorldSeed;
            uint key = FigureKeyHash.Of("player.rod_clip_puppet");
            long slot = AnglerTimeline.SlotIndex(in script, seed, key, At(Hour));
            ShoreCatch fish = default; bool found = false;
            for (long i = 0; i < 80 && !found; i++, slot++)
                found = GameServices.ShoreCatch.TryPick(activity.CatchSpotId, seed, key, slot, AnglerTimeline.SlotStartSeconds(in script, seed, key, slot), out fish);
            if (found) slot--;
            Assert.IsTrue(found, "no slot with a fish near the hour asked");
            double start = AnglerTimeline.SlotStartSeconds(in script, seed, key, slot);
            double windBack = double.NaN, landStart = double.NaN, deepStart = double.NaN, surfStart = double.NaN;
            FishingPhase last = FishingPhase.Idle;
            for (double t = start; t < start + script.SlotSeconds; t += 0.005d)
            {
                AnglerTimeline.Evaluate(in script, in fish, true, seed, key, heading, t, in edge, out AnglerBeat b);
                if (b.Phase == last) continue;
                if (double.IsNaN(windBack) && b.Phase != FishingPhase.Idle) windBack = b.PhaseStartSeconds;
                if (b.Phase == FishingPhase.FightDeep && double.IsNaN(deepStart)) deepStart = b.PhaseStartSeconds;
                if (b.Phase == FishingPhase.FightSurface && double.IsNaN(surfStart)) surfStart = b.PhaseStartSeconds;
                if (b.Phase == FishingPhase.Landed) { landStart = b.PhaseStartSeconds; break; }
                last = b.Phase;
            }
            Assert.IsFalse(double.IsNaN(landStart), "the session never lands its fish");
            double lead = 0.8d;
            Time.captureFramerate = Fps;
            _clock.SeekTo(windBack - lead);
            for (int f = 0; f < SettleFrames; f++) { _clock.SeekTo(windBack - lead); yield return null; }
            PutThePlayerAt(at);
            var iso = _player.GetComponent<IsoCharacterSprite>();
            if (_playerBody != null) _playerBody.simulated = false;
            if (iso != null) iso.HoldHeading(heading);
            var hands = _player.GetComponent<CarryHands>();
            Assert.IsNotNull(hands, "harness: the player has no hands");
            var rodGo = _stage.Track(new GameObject("PlateRod"));
            var tool = rodGo.AddComponent<CarriableTool>();
            tool.Configure(rodDef, rodGo.AddComponent<SpriteRenderer>(), rodDef.Id + "#plate");
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(tool), "the rod would not go in his hand");
            yield return Camera(at + fwd * 1.6f, GameServices.Config.PlayerZoom.Sanitized().ClosestWorldHeightMeters);
            var rod = _player.GetComponent<RodFightPresenter>();
            var anim = _player.GetComponent<PlayerFishingAnimator>();
            Assert.IsNotNull(rod); Assert.IsNotNull(anim);
            PlayerRodLookDef look = rod.RodLook;
            double end = landStart + 1.5d + look.LandingSecondsNeeded + 0.5d;
            Note(F("catch {0} {1:0.###} kg; at {2} heading {3:0}; deep {4:0.00}s surface {5:0.00}s landed {6:0.00}s from windback",
                   fish.FishId, fish.WeightKg, at, heading, deepStart - windBack, surfStart - windBack, landStart - windBack));
            var csv = new StringBuilder("frame,t,phase,anglerX,anglerY,offX,offY,lineEndX,lineEndY,shadeOn,shadeX,shadeY,shadeW,shadeH,rings\n");
            int deepFrame0 = (int)System.Math.Round((deepStart - (windBack - lead)) * Fps);
            int surfFrame0 = (int)System.Math.Round((surfStart - (windBack - lead)) * Fps);
            int landFrame0 = (int)System.Math.Round((landStart - (windBack - lead)) * Fps);
            var strip = new HashSet<int>();
            for (int k = 0; k < 8; k++) { strip.Add(deepFrame0 + 40 + 5 * k); strip.Add(surfFrame0 + 70 + 5 * k); }
            bool inHand = false, published = false, landedLogged = false;
            int n = 0;
            try
            {
                for (double t = windBack - lead; t <= end; t += 1d / Fps, n++)
                {
                    _clock.SeekTo(t);
                    AnglerTimeline.Evaluate(in script, in fish, true, seed, key, heading, t, in edge, out AnglerBeat b);
                    FishingState s = AsThePlayer(in b, t - landStart);
                    if (s.Phase == FishingPhase.Landed && !inHand && GameServices.CatchHands != null)
                    {
                        var item = new CatchItem(fish.FishId, fish.FishId, s.Category, fish.WeightKg, 1, 0f);
                        inHand = GameServices.CatchHands.TryPutInHand(in item);
                    }
                    EventBus.Publish(new FishingStateChanged(s));
                    published = true;
                    yield return null;
                    if (strip.Contains(n)) SaveFrame(System.IO.Path.Combine(_dir, $"f_{n:0000}.png"));
                    csv.Append(FishRow(n, t - windBack, in s, rod));
                    if (!landedLogged && n >= landFrame0 + Mathf.RoundToInt(0.9f * Fps))
                    {
                        landedLogged = true;
                        LogRenderers("landed+0.9s", _player.transform);
                        SaveFrame(System.IO.Path.Combine(_dir, $"landed_{n:0000}.png"));
                    }
                }
            }
            finally
            {
                if (published) EventBus.Publish(new FishingStateChanged(FishingState.Idle));
                if (inHand && GameServices.CatchHands != null) GameServices.CatchHands.TryTakeFromHand(out _);
                if (iso != null) iso.ReleaseHeading();
            }
            File.WriteAllText(System.IO.Path.Combine(_dir, "frames.csv"), csv.ToString());
            Note($"wrote {n} frames; strip frames deep from {deepFrame0 + 40}, surface from {surfFrame0 + 70}; landed at {landFrame0}");
        }

        private string FishRow(int n, double t, in FishingState s, RodFightPresenter rod)
        {
            Vector2 angler = _player.transform.position;
            Vector2 lineEnd = Vector2.zero;
            object strand = rod.GetType().GetField("_strand", Any)?.GetValue(rod);
            if (strand != null && strand.GetType().GetProperty("Line", Any)?.GetValue(strand) is LineRenderer lr && lr.enabled && lr.positionCount > 0)
                lineEnd = lr.GetPosition(lr.positionCount - 1);
            // The shade: its own renderer once it has one (its position is her head), else the fish renderer.
            Transform shadeT = rod.transform.Find("HookedFishShade");
            var fishSr = shadeT != null ? shadeT.GetComponent<SpriteRenderer>()
                                        : rod.GetType().GetField("_fishSr", Any)?.GetValue(rod) as SpriteRenderer;
            bool shadeOn = fishSr != null && fishSr.enabled && s.Phase == FishingPhase.FightDeep;
            Bounds sb = shadeOn ? fishSr.bounds : default;
            if (shadeOn && shadeT != null) sb = new Bounds(shadeT.position, sb.size);
            var rings = new StringBuilder();
            foreach (SpriteRenderer r in rod.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (!r.enabled || r.sprite == null) continue;
                if (r.name.IndexOf("Ripple", System.StringComparison.Ordinal) < 0 && r.name.IndexOf("Ring", System.StringComparison.Ordinal) < 0
                    && r.name.IndexOf("Splash", System.StringComparison.Ordinal) < 0) continue;
                rings.Append(F("{0}@({1:0.###};{2:0.###}) rot{3:0.#} sc({4:0.###};{5:0.###}) a{6:0.##} | ", r.name, r.transform.position.x, r.transform.position.y,
                               r.transform.eulerAngles.z, r.transform.lossyScale.x, r.transform.lossyScale.y, r.color.a));
            }
            return F("{0},{1:0.000},{2},{3:0.###},{4:0.###},{5:0.###},{6:0.###},{7:0.###},{8:0.###},{9},{10:0.###},{11:0.###},{12:0.###},{13:0.###},{14}\n",
                     n, t, s.Phase, angler.x, angler.y, s.FishOffsetX, s.FishOffsetY, lineEnd.x, lineEnd.y, shadeOn,
                     sb.center.x, sb.center.y, sb.size.x, sb.size.y, rings.ToString());
        }

        private void LogRenderers(string when, Transform root)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled) continue;
                Bounds b = r.bounds;
                Note(F("{0}: renderer {1} ({2}) centre ({3:0.###};{4:0.###}) size ({5:0.###};{6:0.###})", when, Path(r.transform), r.GetType().Name,
                       b.center.x, b.center.y, b.size.x, b.size.y));
            }
        }

        private static FishingState AsThePlayer(in AnglerBeat b, double sinceLanded)
        {
            if (!b.InSession) return FishingState.Idle;
            FishingState s = b.State;
            if (s.Phase == FishingPhase.Landed && sinceLanded >= 1.5d) return FishingState.Idle;
            float aimX = s.CastAimX, aimY = s.CastAimY;
            if (s.Phase == FishingPhase.Cast) { aimX *= s.CastCharge01; aimY *= s.CastCharge01; }
            else if (s.Phase != FishingPhase.WindBack && s.Phase != FishingPhase.Waiting
                     && s.Phase != FishingPhase.Bite && s.Phase != FishingPhase.BiteNibble) { aimX = 0f; aimY = 0f; }
            return new FishingState(s.Phase, s.Tension01, s.Landing01, s.FishId, s.DisplayName, s.Category, s.WeightKg,
                                    s.Depth01, s.SlackWindowOpen, s.RodBend01, s.FishOffsetX, s.FishOffsetY,
                                    s.CastCharge01, aimX, aimY, s.RigDepthM, s.FishRunDirX, s.FishRunDirY, s.Size01);
        }

        // ------------------------------------------------------------------------------------------ the gulls

        /// <summary>The gulls over the wharf, live (no capture rate, the clock running on its own) and then as the
        /// clip filmed them (capture at 60 fps, the clock seeked a 60th per frame, a full-frame readback each
        /// frame): every drawn bird's ground position per frame, and the engine's three clocks per frame.</summary>
        [UnityTest, Timeout(Timeout), Explicit("plate; run by name only")]
        public IEnumerator Zz_Gulls_01_Pace()
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(DirEnv))) Assert.Ignore($"plates only into {DirEnv}");
            WharfNightStage.RequireAGraphicsDevice();
            yield return Begin("gulls");
            Rect deck = StPetersWharf.DeckFootprint();
            PutThePlayerAt(new Vector2(deck.xMax - 0.4f, deck.center.y));
            GullFlock flock = null;
            foreach (GullFlock g in Resources.FindObjectsOfTypeAll<GullFlock>()) if (g != null && g.isActiveAndEnabled) flock = g;
            Assert.IsNotNull(flock, "no live gull flock");
            Time.captureFramerate = 0;
            yield return SeekHour(Hour, 4);
            yield return Camera(new Vector2(deck.center.x, deck.center.y + 4f), Zoom2Height);
            Time.timeScale = 1f;

            // live: the game as played. Nothing seeked; the clock runs on its own.
            var live = new StringBuilder("frame,real,unscaledDt,dt,flow,birds\n");
            yield return Sample(flock, 600, false, live);
            File.WriteAllText(System.IO.Path.Combine(_dir, "gulls-live.csv"), live.ToString());

            // capture: as the clip filmed it.
            Time.captureFramerate = Fps;
            var cap = new StringBuilder("frame,real,unscaledDt,dt,flow,birds\n");
            yield return Sample(flock, 300, true, cap);
            Time.captureFramerate = 0;
            File.WriteAllText(System.IO.Path.Combine(_dir, "gulls-capture.csv"), cap.ToString());
        }

        private IEnumerator Sample(GullFlock flock, int frames, bool capture, StringBuilder csv)
        {
            FieldInfo birdsF = typeof(GullFlock).GetField("_birds", Any);
            double t0 = _clock.TotalSeconds;
            var speeds = new List<double>();
            var lastPos = new Dictionary<int, Vector2>();
            double lastReal = Time.realtimeSinceStartupAsDouble, sumUnscaled = 0d, sumReal = 0d, sumFlow = 0d, lastFlow = _clock.FlowSeconds;
            for (int n = 0; n < frames; n++)
            {
                if (capture) _clock.SeekTo(t0 + n / (double)Fps);
                yield return null;
                if (capture) SaveFrame(System.IO.Path.Combine(_dir, "gull-cap.png"), n % 60 == 0);
                double real = Time.realtimeSinceStartupAsDouble;
                double dReal = real - lastReal; lastReal = real;
                double flow = _clock.FlowSeconds; double dFlow = flow - lastFlow; lastFlow = flow;
                // video seconds per frame in capture; real seconds per frame live
                double basis = capture ? 1d / Fps : dReal;
                if (n > 0) { sumUnscaled += Time.unscaledDeltaTime; sumReal += dReal; sumFlow += dFlow; }
                var sb = new StringBuilder();
                var arr = birdsF.GetValue(flock) as System.Array;
                for (int i = 0; arr != null && i < arr.Length; i++)
                {
                    object b = arr.GetValue(i);
                    int k = (int)b.GetType().GetField("Key", Any).GetValue(b);
                    if (k < 0) { lastPos.Remove(i); continue; }
                    object sim = b.GetType().GetField("Sim", Any).GetValue(b);
                    double x = (double)sim.GetType().GetField("X", Any).GetValue(sim);
                    double y = (double)sim.GetType().GetField("Y", Any).GetValue(sim);
                    double alt = (double)sim.GetType().GetField("AltitudeMetres", Any).GetValue(sim);
                    var p = new Vector2((float)x, (float)y);
                    if (n > 0 && alt > 0.5 && lastPos.TryGetValue(i, out Vector2 q) && basis > 1e-6)
                    {
                        double v = (p - q).magnitude / basis;
                        if (v < 200) speeds.Add(v);
                    }
                    lastPos[i] = p;
                    sb.Append(F("{0}:{1:0.##};{2:0.##};{3:0.#} ", i, x, y, alt));
                }
                csv.Append(F("{0},{1:0.0000},{2:0.00000},{3:0.00000},{4:0.0000},{5}\n", n, real, Time.unscaledDeltaTime, Time.deltaTime, flow, sb.ToString()));
            }
            speeds.Sort();
            double med = speeds.Count > 0 ? speeds[speeds.Count / 2] : 0d;
            double p90 = speeds.Count > 0 ? speeds[(int)(speeds.Count * 0.9)] : 0d;
            Note(F("{0}: {1} frames; per frame mean real {2:0.0000}s unscaledDt {3:0.0000}s clock flow {4:0.0000}s; airborne gull ground speed median {5:0.00} m/s p90 {6:0.00} m/s over {7} samples ({8})",
                   capture ? "CAPTURE" : "LIVE", frames, sumReal / (frames - 1), sumUnscaled / (frames - 1), sumFlow / (frames - 1), med, p90, speeds.Count,
                   capture ? "per video second" : "per real second"));
        }

        // ------------------------------------------------------------------------------------------ the oars

        /// <summary>The dory rowed live and as the clip filmed her, at the player's style and full input, then at
        /// half input, then at the casual style: strokes per minute and speed, for the report only.</summary>
        [UnityTest, Timeout(Timeout), Explicit("plate; run by name only")]
        public IEnumerator Zz_Row_01_Pace()
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(DirEnv))) Assert.Ignore($"plates only into {DirEnv}");
            WharfNightStage.RequireAGraphicsDevice();
            yield return Begin("row");
            Time.captureFramerate = 0;
            yield return SeekHour(Hour, 4);
            yield return AboardAndSeated();
            Rect deck = StPetersWharf.DeckFootprint();
            var from = new Vector2(deck.xMax + 22f, deck.yMin - 2.4f);
            yield return Camera(from, 1080f / (3f * 32f));
            Time.timeScale = 1f;
            RowingStyleDef shipped = GameServices.Config.PlayerRowingStyle;
#if UNITY_EDITOR
            var casual = UnityEditor.AssetDatabase.LoadAssetAtPath<RowingStyleDef>("Assets/_Project/Data/Boats/RowingStyles/RowingStyleCasual.asset");
#else
            RowingStyleDef casual = null;
#endif
            try
            {
                yield return Row("live, player style, full input", from, 1f, false);
                yield return Row("capture, player style, full input", from, 1f, true);
                yield return Row("live, player style, half input", from, 0.5f, false);
                if (casual != null)
                {
                    GameServices.Config.PlayerRowingStyle = casual;
                    yield return Row("live, casual style, full input", from, 1f, false);
                    yield return Row("live, casual style, half input", from, 0.5f, false);
                }
            }
            finally { GameServices.Config.PlayerRowingStyle = shipped; }
        }

        private IEnumerator Row(string label, Vector2 from, float input, bool capture)
        {
            PlaceBoat(from, 270f);
            Time.captureFramerate = capture ? Fps : 0;
            double t0 = _clock.TotalSeconds;
            var catches = new List<double>();
            double clockNow = 0d;
            void OnOar(OarBladeWater e) { if (e.Moment == OarStrokePart.Catch) catches.Add(clockNow); }
            EventBus.Subscribe<OarBladeWater>(OnOar);
            double startReal = Time.realtimeSinceStartupAsDouble;
            int frames = 0;
            try
            {
                // 3 s to get going, then 9 s measured (seconds of the basis: real live, video in capture)
                double measured = 0d, travelled = 0d; Vector2 lastBoat = _boatBody.position; bool counting = false;
                double basisNow = 0d;
                while (basisNow < 12d)
                {
                    _oars.DriveOars(input, input, false);
                    if (capture) _clock.SeekTo(t0 + frames / (double)Fps);
                    yield return null;
                    frames++;
                    basisNow = capture ? frames / (double)Fps : Time.realtimeSinceStartupAsDouble - startReal;
                    if (capture) SaveFrame(System.IO.Path.Combine(_dir, "row-cap.png"), false);
                    clockNow = basisNow;
                    if (!counting && basisNow >= 3d) { counting = true; catches.Clear(); lastBoat = _boatBody.position; measured = basisNow; }
                    if (counting) { travelled += (_boatBody.position - lastBoat).magnitude; lastBoat = _boatBody.position; }
                }
                double span = basisNow - measured;
                // two oars: each catch is published for each blade
                int strokes = catches.Count / 2;
                double spm = strokes / span * 60d;
                double period = catches.Count >= 4 ? (catches[catches.Count - 1] - catches[0]) / (catches.Count / 2 - 1) : 0d;
                Note(F("ROW {0}: {1} strokes in {2:0.00} s = {3:0.0} strokes/min (period {4:0.000} s); {5:0.00} m = {6:0.00} m/s; {7} frames",
                       label, strokes, span, spm, period, travelled, travelled / span, frames));
            }
            finally { EventBus.Unsubscribe<OarBladeWater>(OnOar); Time.captureFramerate = 0; }
        }

        private ControlSwitcher _switcher;
        private BoatController _boat;
        private Rigidbody2D _boatBody;
        private DevBoatInput _oars;

        private IEnumerator AboardAndSeated()
        {
            Rect deck = StPetersWharf.DeckFootprint();
            _switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            Assert.IsNotNull(_switcher, "St Peters has no ControlSwitcher");
            PutThePlayerAt(new Vector2(deck.xMax - 0.25f, deck.center.y));
            for (int f = 0; f < 4; f++) yield return null;
            Assert.IsTrue(_switcher.BeginInteract(), $"boarding from the pier head did not start (mode {_switcher.Mode})");
            for (int f = 0; f < 1200 && _switcher.IsBoardingMove; f++) yield return null;
            for (int f = 0; f < 4; f++) yield return null;
            BoatController nb = null;
            float best = float.MaxValue;
            foreach (BoatController b in Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None))
            {
                float d = Vector2.Distance(b.transform.position, _player.transform.position);
                if (d < best) { best = d; nb = b; }
            }
            Assert.IsNotNull(nb, "no boat near him after boarding");
            if (_switcher.Mode == ControlMode.OnDeck)
            {
                var deckWalk = _player.GetComponent<DeckWalkController>();
                var held = new HeldDeckIntents();
                if (deckWalk != null) deckWalk.ConfigureDeckInput(held);
                for (int f = 0; f < 600 && !_switcher.WithinHelmReach(); f++)
                {
                    Vector2 toHelm = (Vector2)_switcher.HelmWorldPosition - (Vector2)_player.transform.position;
                    Vector2 local = new Vector2(Vector2.Dot(toHelm, nb.transform.right), Vector2.Dot(toHelm, nb.transform.up));
                    held.Walk(local.normalized);
                    yield return null;
                }
                held.Release();
                for (int f = 0; f < 3; f++) yield return null;
                Assert.IsTrue(_switcher.BeginInteract(), $"taking the oars did not happen (mode {_switcher.Mode})");
                for (int f = 0; f < 1200 && _switcher.IsBoardingMove; f++) yield return null;
                for (int f = 0; f < 4; f++) yield return null;
            }
            Assert.AreEqual(ControlMode.Aboard, _switcher.Mode, "he is not seated at the oars");
            _boat = GameServices.Helm.PilotedHull as BoatController ?? nb;
            _boatBody = _boat.GetComponent<Rigidbody2D>();
            _oars = _boat.GetComponent<DevBoatInput>();
            Assert.IsNotNull(_oars, "his boat has no oar input");
            var rope = _boat.GetComponent<BoatMooring>();
            if (rope != null)
            {
                if (rope.IsMadeFast) rope.CastOff();
                else if (rope.HasLineOut) rope.Stow();
            }
            _oars.enabled = false;
        }

        private void PlaceBoat(Vector2 at, float headingDegrees)
        {
            _boatBody.linearVelocity = Vector2.zero;
            _boatBody.angularVelocity = 0f;
            _boatBody.position = at;
            _boatBody.rotation = -headingDegrees;
            _boat.transform.SetPositionAndRotation(new Vector3(at.x, at.y, _boat.transform.position.z), Quaternion.Euler(0f, 0f, -headingDegrees));
        }

        // ------------------------------------------------------------------------------------------ shared

        private static Vector2 Compass(float headingDegrees)
        {
            float r = headingDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        private IEnumerator Begin(string shot)
        {
            string root = System.Environment.GetEnvironmentVariable(DirEnv);
            string tag = System.Environment.GetEnvironmentVariable(TagEnv);
            if (string.IsNullOrEmpty(tag)) tag = "run";
            string active = SaveStore.ActivePath;
            Assert.AreNotEqual(System.IO.Path.GetFullPath(SaveStore.DefaultPath), System.IO.Path.GetFullPath(active), "the owner's save must never be active");
            Assert.IsTrue(System.IO.Path.GetFullPath(active).StartsWith(@"D:\hh-boxes\", System.StringComparison.OrdinalIgnoreCase), "save not box-local: " + active);
            _dir = System.IO.Path.Combine(root, tag, shot);
            Directory.CreateDirectory(_dir);
            Note($"{shot}; active save {active}");

            if (!_loadedAny) _introOnEntry = GameServices.OpeningCinematicRunning;
            _loadedAny = true;
            if (GameServices.ShoreCatch is EmptyShoreCatchFacts)
            {
                var lib = Resources.Load<ShoreSpotLibrary>(ShoreCatchRegistrar.ResourcesPath);
                Assert.IsNotNull(lib, "harness: no shore spot library in Resources");
                GameServices.ShoreCatch = lib.BuildFacts();
            }
            if (GameServices.FishBehaviour is EmptyFishBehaviourFacts)
            {
                var species = Resources.Load<FishSpeciesLibrary>(FishSpeciesRegistrar.ResourcesPath);
                Assert.IsNotNull(species, "harness: no fish species library in Resources");
                species.RegisterAll();
            }
            _saveBefore = GameServices.Save;
            GameServices.Save = new PlateSave();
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
            yield return SeekHour(Hour, SettleFrames);
        }

        private double At(float hour) => (Day + hour / 24.0) * _spd;

        private IEnumerator SeekHour(float hour, int frames)
        {
            _clock.SeekTo(At(hour));
            for (int i = 0; i < frames; i++) { _clock.SeekTo(At(hour)); yield return null; }
        }

        private void PutThePlayerAt(Vector2 at)
        {
            if (_playerBody != null) { _playerBody.linearVelocity = Vector2.zero; _playerBody.position = at; }
            Vector3 was = _player.transform.position;
            _player.transform.position = new Vector3(at.x, at.y, was.z);
        }

        private IEnumerator Camera(Vector2 at, float worldHeight)
        {
            if (_rt == null)
            {
                yield return _stage.FrameOn(at);
                _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
                _stage.Camera.targetTexture = _rt;
            }
            else
            {
                var anchor = _stage.Track(new GameObject("PlateAnchor2"));
                anchor.transform.position = new Vector3(at.x, at.y, 0f);
                _follow.Target = anchor.transform;
                _follow.Smooth = 1000f;
            }
            Time.timeScale = 1f;
            _follow.SetFraming(worldHeight, 0f);
            for (int f = 0; f < 20; f++) yield return null;
        }

        /// <summary>A full-frame readback as the clip took one (its cost per frame is part of what is measured);
        /// written to <paramref name="path"/> only when <paramref name="write"/>.</summary>
        private void SaveFrame(string path, bool write = true)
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
            if (!write) return;
            _out.SetPixels32(_pixels);
            _out.Apply(false);
            File.WriteAllBytes(path, _out.EncodeToPNG());
        }

        private void Note(string s)
        {
            _log.AppendLine(s);
            if (_dir != null) File.WriteAllText(System.IO.Path.Combine(_dir, "log.txt"), _log.ToString(), new UTF8Encoding(false));
        }

        private static string F(string format, params object[] args) => string.Format(CultureInfo.InvariantCulture, format, args);

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
