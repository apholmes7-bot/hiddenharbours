using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The water as the player sees it, for an outside look.</b> An evidence run only, asked for on the
    /// command line with <c>-waterAudit &lt;dir&gt; -waterAuditPlan &lt;file&gt;</c> and skipped everywhere else.
    /// Each plan line names a region, a place, a zoom, a weather and an hour; the weather is never forced: the
    /// run searches the region's own deterministic weather (its world seed, its wind profile) for a day whose
    /// sea state, visibility and tide match, seeks the game clock there and lets the game draw it through its
    /// own camera, lens and grade at 1920x1080, HUD hidden. What the game then publishes (wind, sea state,
    /// tide, the wave field, rain, moon) is read back at each shot and written to NOTES.csv. Nothing on disk
    /// changes but the pictures and the notes.
    /// </summary>
    public class ZzWaterAuditPlates
    {
        const int W = 1920, H = 1080;
        const float Step = 0.02f;           // fixed engine step while capturing: 50 frames a second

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

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _capturing;
        GameClock _clock;
        EnvironmentService _env;
        CameraFollow _follow;
        Camera _cam;
        RenderTexture _rt;
        bool _noWater;
        List<SetVal> _timeAb;
        Transform _anchor;
        string _out, _region;
        readonly StringBuilder _log = new StringBuilder();
        readonly Dictionary<string, double> _found = new Dictionary<string, double>();
        float _tideLo, _tideHi;

        [UnityTest, Timeout(7_200_000)]
        public IEnumerator StPeters() { yield return Run("StPeters"); }

        [UnityTest, Timeout(7_200_000)]
        public IEnumerator NineMileCreek() { yield return Run("NineMileCreek"); }

        IEnumerator Run(string region)
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-waterAudit");
            string planPath = Arg("-waterAuditPlan");
            if (output == null || planPath == null) Assert.Ignore("Water audit plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            var lines = new List<string[]>();
            foreach (string raw in File.ReadAllLines(planPath))
            {
                string l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("#")) continue;
                string[] p = l.Split('|');
                if (p.Length >= 3 && p[2].Trim() == region) lines.Add(p);
            }
            if (lines.Count == 0) Assert.Ignore("nothing planned for " + region);
            _out = output;
            _region = region;
            _log.Clear();
            _found.Clear();
            Directory.CreateDirectory(_out);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(region, "WaterAudit" + region);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            _clock = Object.FindFirstObjectByType<GameClock>();
            Assert.IsNotNull(_clock, "no game clock in " + region);
            GameServices.Clock = _clock;
            GameServices.Config = _clock.Config;
            _env = Object.FindFirstObjectByType<EnvironmentService>();
            Assert.IsNotNull(_env, "no environment service in " + region);
            for (int i = 0; i < 10; i++) yield return null;

            _follow = null;
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f != null && f.gameObject.scene.name != null && (_follow == null || f.gameObject.scene.name == region)) _follow = f;
            Assert.IsNotNull(_follow, "no CameraFollow");
            _cam = _follow.GetComponent<Camera>();
            _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();
            _cam.targetTexture = _rt;
            _follow.ScreenPixelsOverride = new Vector2Int(W, H);
            _anchor = _stage.Track(new GameObject("WaterAuditAnchor")).transform;
            _follow.Target = _anchor;
            _follow.Smooth = 1000f;
            Time.captureDeltaTime = Step;
            TideRange();

            var zoom = GameServices.Config.PlayerZoom.Sanitized();
            _log.AppendLine($"region {region}: seed {_env.WorldSeed}, seconds/day {GameServices.Config.SecondsPerDay}, " +
                            $"zoom on foot {zoom.DefaultWorldHeightMeters} closest {zoom.ClosestWorldHeightMeters} " +
                            $"farthest {zoom.FarthestWorldHeightMeters}, boat framing {_follow.WorldHeightFor(CameraFraming.Boat)}, " +
                            $"tide range {_tideLo:0.00}..{_tideHi:0.00}, bounds {GameServices.CurrentRegionBounds}");

            foreach (Transform tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (tr != null && tr.name.IndexOf("seal", StringComparison.OrdinalIgnoreCase) >= 0 && tr.name.IndexOf("lettuce", StringComparison.OrdinalIgnoreCase) < 0)
                    _log.AppendLine($"seal-ish '{tr.name}' at {Fmt(tr.position)} parent '{(tr.parent != null ? tr.parent.name : "-")}'");

            foreach (string[] p in lines)
            {
                string kind = p[0].Trim();
                string err = null;
                IEnumerator job = null;
                try
                {
                    if (kind == "scout") job = Scout(p);
                    else if (kind == "still") job = Shot(p, false);
                    else if (kind == "motion") job = Shot(p, true);
                    else err = "unknown kind " + kind;
                }
                catch (Exception e) { err = e.Message; }
                if (job != null)
                {
                    // nested coroutines are flattened here so one failed shot is logged, not fatal
                    var stack = new Stack<IEnumerator>();
                    stack.Push(job);
                    while (stack.Count > 0)
                    {
                        object cur;
                        try
                        {
                            if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                            cur = stack.Peek().Current;
                        }
                        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; break; }
                        if (cur is IEnumerator nested) { stack.Push(nested); continue; }
                        yield return cur;
                    }
                    Time.timeScale = 1f;
                    _drive = null;
                }
                if (err != null) _log.AppendLine("ERROR " + string.Join("|", p) + " -> " + err);
                File.WriteAllText(Path.Combine(_out, "log-" + region + ".txt"), _log.ToString());
            }
        }

        // ---------------------------------------------------------------- the weather, found not forced

        void TideRange()
        {
            _tideLo = float.MaxValue; _tideHi = float.MinValue;
            double spd = GameServices.Config.SecondsPerDay;
            for (double t = spd; t < spd * 31; t += spd / 96.0)
            {
                float h = _env.TideHeightAt(t);
                _tideLo = Mathf.Min(_tideLo, h); _tideHi = Mathf.Max(_tideHi, h);
            }
        }

        struct Wx { public float Sea01, Vis, Rain, Tide, Moon, Wind; }

        Wx WeatherAt(double t)
        {
            WeatherModel.Sample(t, _env.WeatherSeeds, GameServices.Config, _env.ActiveWindProfile, out Vector2 wind, out _, out float vis);
            float sea01 = WeatherModel.SeaState01(wind.magnitude);
            float spd = GameServices.SecondsPerDay;
            MoonCycle.ComputeState(t, (float)((t / spd) % 1.0), GameServices.LunarMonthDays, spd, 14f, 0.78f, 0.30f, 0.6f,
                                   out _, out Vector4 moon);
            return new Wx
            {
                Sea01 = sea01, Vis = vis, Wind = wind.magnitude,
                Rain = AmbientParticleMath.RainIntensity(vis, sea01, 0f, 1f, 0.65f, 0.40f, 0.30f),
                Tide = _env.TideHeightAt(t), Moon = moon.z,
            };
        }

        bool TideOk(string tide, float h)
        {
            float span = _tideHi - _tideLo;
            switch (tide)
            {
                case "low": return h < _tideLo + 0.12f * span;
                case "high": return h > _tideHi - 0.12f * span;
                case "mid": return Mathf.Abs(h - (_tideLo + _tideHi) * 0.5f) < 0.08f * span;
                default: return true;
            }
        }

        /// <summary>The first (or the most extreme) moment in the region's own weather that matches.</summary>
        double Find(string weather, string hours, string tide)
        {
            string key = weather + "@" + hours + "@" + tide;
            if (_found.TryGetValue(key, out double cached)) return cached;
            double spd = GameServices.Config.SecondsPerDay;
            float h0, h1;
            string[] hp = hours.Split('-');
            h0 = float.Parse(hp[0], CultureInfo.InvariantCulture);
            h1 = hp.Length > 1 ? float.Parse(hp[1], CultureInfo.InvariantCulture) : h0;
            double best = -1; float bestScore = float.MinValue;
            int days = weather == "rough" || weather == "rain" || weather == "moon" ? 365 : 200;
            for (int d = 1; d <= days; d++)
                for (float h = h0; h <= h1 + 1e-4f; h += 0.25f)
                {
                    double t = (d + h / 24.0) * spd;
                    Wx w = WeatherAt(t);
                    if (!TideOk(tide, w.Tide)) continue;
                    float score;
                    switch (weather)
                    {
                        case "calm": if (w.Vis < 0.85f || w.Rain > 0f) continue; score = -w.Sea01 - d * 1e-5f; break;
                        case "breeze": if (w.Sea01 < 0.30f || w.Sea01 > 0.45f || w.Vis < 0.85f || w.Rain > 0f) continue; score = -d; break;
                        case "blow": if (w.Sea01 < 0.50f || w.Sea01 > 0.62f || w.Rain > 0.05f) continue; score = -d; break;
                        case "rough": score = w.Sea01 - w.Rain * 0.01f; break;
                        case "fog": if (w.Sea01 > 0.28f) continue; score = -w.Vis; break;
                        case "rain": score = w.Rain; break;
                        case "moon": if (w.Sea01 < 0.15f || w.Sea01 > 0.45f || w.Vis < 0.9f) continue; score = w.Moon; break;
                        case "any": score = -d; break;
                        default: throw new ArgumentException("weather " + weather);
                    }
                    if (score > bestScore) { bestScore = score; best = t; }
                }
            Assert.Greater(best, 0, $"the region's own weather never gives {key} in {days} days");
            _found[key] = best;
            Wx b = WeatherAt(best);
            _log.AppendLine($"found {key}: day {(int)(best / spd)} hour {(best / spd % 1) * 24:0.00} sea01 {b.Sea01:0.000} " +
                            $"vis {b.Vis:0.00} rain {b.Rain:0.00} tide {b.Tide:0.00} moon {b.Moon:0.00}");
            return best;
        }

        /// <summary>Weather that RISES: a daylight span where the sea state climbs from calm to its top.</summary>
        double FindRise(out double end)
        {
            double spd = GameServices.Config.SecondsPerDay;
            double bestT = -1; end = -1; float bestGain = 0f;
            for (int d = 1; d <= 365; d++)
                for (float h = 6f; h <= 14f; h += 0.5f)
                {
                    double t0 = (d + h / 24.0) * spd;
                    float a = WeatherAt(t0).Sea01;
                    if (a > 0.2f) continue;
                    for (float span = 2f; span <= 7f && h + span <= 20.5f; span += 0.5f)
                    {
                        double t1 = t0 + span / 24.0 * spd;
                        float b = WeatherAt(t1).Sea01;
                        if (b - a > bestGain + 0.02f || (b - a > bestGain - 0.02f && bestT > 0 && t1 - t0 < end - bestT && b - a > 0.4f))
                        { bestGain = b - a; bestT = t0; end = t1; }
                    }
                }
            _log.AppendLine($"found rise: {bestT / spd:0.000} d -> {end / spd:0.000} d gain {bestGain:0.000}");
            return bestT;
        }

        // ---------------------------------------------------------------- plan lines
        // kind|name|region|x|y|zoom|weather|hours|tide|extra
        // zoom: foot | boat | closest | far | <metres> ; extra: frames=12;dt=0.5;boat=underway|drift|stop;
        //       heading=90;player=x,y;pan=dx,dy;tseries=6x1 ; follow=boat

        static Dictionary<string, string> Extra(string[] p)
        {
            var d = new Dictionary<string, string>();
            if (p.Length < 10) return d;
            foreach (string kv in p[9].Split(';'))
            {
                int at = kv.IndexOf('=');
                if (at > 0) d[kv.Substring(0, at).Trim()] = kv.Substring(at + 1).Trim();
            }
            return d;
        }

        static float F(string s) => float.Parse(s.Trim(), CultureInfo.InvariantCulture);

        float ZoomFor(string z)
        {
            var zoom = GameServices.Config.PlayerZoom.Sanitized();
            switch (z.Trim())
            {
                case "foot": return zoom.DefaultWorldHeightMeters;
                case "closest": return zoom.ClosestWorldHeightMeters;
                case "far": return zoom.FarthestWorldHeightMeters;
                case "boat": return _boatFraming > 0f ? _boatFraming : _follow.WorldHeightFor(CameraFraming.Boat);
                default: return F(z);
            }
        }

        float _boatFraming;

        IEnumerator Shot(string[] p, bool motion)
        {
            string name = p[1].Trim();
            Vector2 at = new Vector2(F(p[3]), F(p[4]));
            string weather = p[6].Trim(), hours = p[7].Trim(), tide = p[8].Trim();
            var x = Extra(p);
            BoatController boat = null;
            Vector2 boatAt = at;
            _boatFraming = 0f;
            ClearSet();
            ShowHidden();
            _env.DevForceSeaState = false;
            _set = ParseSet(x);
            if (x.TryGetValue("hide", out string hideTypes)) Hide(hideTypes);
            // nowater=1: the water renderers are switched off for the picture only (what is under the sea shows)
            _noWater = x.ContainsKey("nowater");
            // lookat=<name part>: frame the nearest live object of that name (a buoy), at its place on the day
            Transform lookAt = null;
            if (x.TryGetValue("lookat", out string la))
            {
                lookAt = Nearest(la, at);
                Assert.IsNotNull(lookAt, "nothing named like " + la);
                at = lookAt.position;
                if (x.TryGetValue("lookofs", out string lo)) { string[] q = lo.Split(','); at += new Vector2(F(q[0]), F(q[1])); }
                _log.AppendLine($"  {name}: lookat '{lookAt.name}' at {Fmt(lookAt.position)} parent '{(lookAt.parent != null ? lookAt.parent.name : "-")}'");
                boatAt = at;
            }
            if (x.TryGetValue("boat", out string boatMode))
            {
                boat = FindBoat(x.TryGetValue("hull", out string hullId) ? hullId : null);
                Assert.IsNotNull(boat, "no boat in the region");
                if (boat.Hull != null) _boatFraming = boat.Hull.CameraWorldHeightMeters;
                if (x.TryGetValue("boatat", out string ba)) { string[] q = ba.Split(','); boatAt = new Vector2(F(q[0]), F(q[1])); }
                if (lookAt != null && x.TryGetValue("boatofs", out string bo)) { string[] q = bo.Split(','); boatAt = (Vector2)lookAt.position + new Vector2(F(q[0]), F(q[1])); }
            }

            // time series and the rising sea are a sequence of stills at different game times
            var times = new List<double>();
            if (weather == "rise")
            {
                double t0 = FindRise(out double t1);
                int n = x.TryGetValue("count", out string c) ? int.Parse(c) : 6;
                for (int i = 0; i < n; i++) times.Add(t0 + (t1 - t0) * i / (n - 1));
            }
            else
            {
                double t = Find(weather, hours, tide);
                if (x.TryGetValue("hourly", out string hc))
                {
                    int n = int.Parse(hc);
                    for (int i = 0; i < n; i++) times.Add(t + i * GameServices.Config.SecondsPerDay / 24.0);
                }
                else times.Add(t);
            }

            for (int ti = 0; ti < times.Count; ti++)
            {
                string tag = times.Count > 1 ? $"{name}-{ti:00}" : name;
                if (x.TryGetValue("player", out string pl) && pl != "wade")
                {
                    string[] xy = pl.Split(',');
                    Put(GameServices.PlayerTransform, new Vector2(F(xy[0]), F(xy[1])));
                }
                // force=<sea01>: the dev storm override, for a sea state the region's own weather never
                // reaches (St Peters' wind is railed at 5.7 m/s). Labelled in the notes; off after the shot.
                if (x.TryGetValue("force", out string fsea))
                {
                    _env.DevForceSeaState = true;
                    _env.DevSeaState01 = F(fsea);
                    _log.AppendLine($"  {tag}: FORCED sea state {F(fsea):0.00} (dev override, not the sim's weather)");
                }
                // the hour first, held, so the light and the sea mood settle on it
                yield return Settle(times[ti]);
                if (boat != null)
                {
                    float heading = x.TryGetValue("heading", out string hd) ? F(hd) : 90f;
                    yield return Boat(boat, boatMode, boatAt, heading, x);
                }
                Vector2 look = at;
                if (x.TryGetValue("waterline", out string wl) && (ti == 0 || !x.ContainsKey("fixcam")))
                {
                    string[] q = wl.Split(',');
                    Vector2 dir = new Vector2(F(q[0]), F(q[1])).normalized;
                    float off = x.TryGetValue("wlofs", out string wo) ? F(wo) : 2f;
                    Vector2 edge = at, wade = at;
                    bool hit = false, deep = false;
                    for (float s = 0f; s < 160f; s += 0.25f)
                    {
                        Vector2 pnt = at + dir * s;
                        float dpt = HiddenHarbours.Player.TidalWalkability.DepthNow(pnt);
                        if (!hit && dpt > 0.05f) { edge = pnt; hit = true; }
                        if (hit && !deep && dpt > 0.35f) { wade = pnt; deep = true; }
                    }
                    look = edge + dir * off;
                    _lastLook = look;
                    _log.AppendLine($"  {tag}: waterline from {Fmt(at)} along {Fmt(dir)} at {Fmt(edge)} (found {hit}), wading depth at {Fmt(wade)}");
                    if (x.TryGetValue("player", out string pw) && pw == "wade") Put(GameServices.PlayerTransform, wade);
                }
                else if (x.ContainsKey("fixcam") && ti > 0) look = _lastLook;
                float worldH = ZoomFor(p[5]);
                bool followBoat = boat != null && x.TryGetValue("follow", out string fb) && fb == "boat";
                if (boat != null && !x.ContainsKey("follow")) look = boat.transform.position;
                if (x.TryGetValue("lookdy", out string ldy)) look += new Vector2(0f, F(ldy));
                if (followBoat) { _follow.Target = boat.transform; _follow.Smooth = 6f; }
                else { _follow.Target = _anchor; _follow.Smooth = 1000f; _anchor.position = look; }
                _follow.SetFraming(worldH, 0f);
                yield return Arrive();
                yield return WakeCasters(tag);
                // a tried dial goes in a few frames ahead: the displaced sea's chunks copy the flat
                // renderer's block once a frame, so a write just before the render reaches only the flat pass
                if (_set != null)
                {
                    for (int f = 0; f < 3; f++) { ApplySet(); if (_drive != null) _drive(); yield return null; }
                }

                if (!motion)
                {
                    Freeze(true);
                    yield return null; yield return null; yield return null;
                    if (x.ContainsKey("shadowlog")) ShadowLog(tag);
                    SaveFrozen(tag, x, boat);
                    // ab=_Prop:v/... (same form as set=): the same frozen moment again with those dials, so a
                    // layer is told apart on one frame instead of across two moments of a moving sea
                    if (x.TryGetValue("ab", out string abs))
                    {
                        var keep = _set;
                        bool dry = abs == "nowater";
                        _set = dry ? keep : ParseSet(new Dictionary<string, string> { { "set", abs } });
                        _noWater = dry || _noWater;
                        for (int f = 0; f < 3; f++) { ApplySet(); yield return null; }
                        Save(tag + "-ab.png", null, tag + "-ab", boat);
                        _noWater = x.ContainsKey("nowater");
                        if (!dry) ClearSet();
                        _set = keep;
                    }
                    _timeAb = x.TryGetValue("timeab", out string tab) ? ParseSet(new Dictionary<string, string> { { "set", tab } }) : null;
                    if (x.TryGetValue("frameMs", out string frames)) MeasureFrames(tag, int.Parse(frames));
                    if (x.TryGetValue("time", out string tn)) TimeWater(tag, int.Parse(tn));
                    if (x.TryGetValue("gpu", out string gn)) yield return GpuTime(tag, int.Parse(gn), x);
                    Freeze(false);
                    if (x.TryGetValue("closest", out string cl) && cl == "1")
                    {
                        _follow.SetFraming(ZoomFor("closest"), 0f);
                        yield return Arrive();
                        Freeze(true);
                        yield return null; yield return null; yield return null;
                        SaveFrozen(tag + "-closest", x, boat);
                        Freeze(false);
                    }
                }
                else
                {
                    int frames = x.TryGetValue("frames", out string fs) ? int.Parse(fs) : 12;
                    float dt = x.TryGetValue("dt", out string ds) ? F(ds) : 0.5f;
                    Vector2 pan = Vector2.zero;
                    if (x.TryGetValue("pan", out string ps)) { string[] q = ps.Split(','); pan = new Vector2(F(q[0]), F(q[1])); }
                    string dir = Path.Combine(_out, "motion", tag);
                    Directory.CreateDirectory(dir);
                    // the world runs as in play: the game clock at its own rate, engine time in fixed steps
                    _clock.TimeScale = 1f; _clock.IsPaused = false;
                    Time.timeScale = 1f;
                    int per = Mathf.Max(1, Mathf.RoundToInt(dt / Step));
                    if (boatMode == "stop" && boat != null) { BoatController sb = boat; _drive = () => { sb.SetOarInput(0f, 0f, false); sb.SetControl(0f, 0f); }; }
                    // the light first: after a seek the day/night tint, the grade and the 10 Hz sun shadows
                    // must be ticked before frame 0, or frame 0 is drawn with no shadows (audit m07 #00)
                    TickLight();
                    for (int f = 0; f < 10; f++) { if (boat != null && _drive != null) _drive(); yield return null; }
                    TickLight();
                    for (int i = 0; i < frames; i++)
                    {
                        string file = Path.Combine("motion", tag, $"{tag}-{i:00}-t{i * per * Step:00.00}s.png");
                        Save(file, dir, tag + $" frame {i} t={i * per * Step:0.00}s", boat);
                        foreach (Transform tr in Tracked(x, boat))
                        {
                            var rend = tr.GetComponentInChildren<Renderer>();
                            Vector3 rp = rend != null ? rend.transform.position : tr.position;
                            Vector3 re = rend != null ? rend.transform.eulerAngles : tr.eulerAngles;
                            float wave = float.NaN;
                            if (SharedWaveField.TryGet(out WaveTrains tw)) wave = WaveMath.Sample(tr.position, 0.0, tw).Height;
                            _log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                                "  track {0} frame {1} t={2:0.00}s: root ({3:0.000}, {4:0.000}) rotZ {5:0.0}; drawn renderer ({6:0.000}, {7:0.000}) rot ({8:0.0}, {9:0.0}, {10:0.0}) scale {11:0.000}; published wave height here {12:0.000} m",
                                tr.name, i, i * per * Step, tr.position.x, tr.position.y, tr.eulerAngles.z, rp.x, rp.y, re.x, re.y, re.z,
                                rend != null ? rend.transform.lossyScale.y : 1f, wave));
                        }
                        for (int k = 0; k < per; k++)
                        {
                            if (pan != Vector2.zero && !followBoat)
                                _anchor.position = (Vector2)_anchor.position + pan * Step;
                            if (boat != null && _drive != null) _drive();
                            yield return null;
                        }
                    }
                    _clock.TimeScale = 0f;
                }
                _drive = null;
            }
            ClearSet();
            ShowHidden();
            if (_env.DevForceSeaState) { _env.DevForceSeaState = false; _env.DevSeaState01 = 0f; }
        }

        // ---------------------------------------------------------------- a layer hidden for one shot only
        // hide=TypeA/TypeB : every live component of that type name has its GameObject switched off for this
        // shot (hidden self-installed hosts included), and switched back on after it.
        readonly List<GameObject> _hidden = new List<GameObject>();

        void Hide(string types)
        {
            var names = new HashSet<string>(types.Split('/'));
            foreach (MonoBehaviour mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
            {
                if (mb == null || !names.Contains(mb.GetType().Name) || !mb.gameObject.scene.IsValid() && mb.gameObject.hideFlags == HideFlags.None) continue;
                if (!mb.gameObject.activeSelf) continue;
                mb.gameObject.SetActive(false);
                _hidden.Add(mb.gameObject);
                Debug.Log($"[ZzWaterAudit] hidden for this shot: {mb.GetType().Name} on '{mb.gameObject.name}'");
            }
        }

        void ShowHidden()
        {
            foreach (GameObject go in _hidden) if (go != null) go.SetActive(true);
            _hidden.Clear();
        }

        // ---------------------------------------------------------------- a dial tried for one shot only
        // set=_Prop:value/_Prop2:x,y,z,w : written into every water renderer's property block just before
        // each render of this shot, and put back to the material's own value after it. Nothing on disk.

        struct SetVal { public int Id; public string Name; public bool Vec; public Vector4 V; }
        List<SetVal> _set;
        readonly MaterialPropertyBlock _setBlock = new MaterialPropertyBlock();

        static List<SetVal> ParseSet(Dictionary<string, string> x)
        {
            if (!x.TryGetValue("set", out string s)) return null;
            var list = new List<SetVal>();
            foreach (string e in s.Split('/'))
            {
                int at = e.IndexOf(':');
                if (at <= 0) continue;
                string[] v = e.Substring(at + 1).Split(',');
                var sv = new SetVal { Name = e.Substring(0, at).Trim(), Vec = v.Length > 1 };
                sv.Id = Shader.PropertyToID(sv.Name);
                for (int i = 0; i < v.Length && i < 4; i++) sv.V[i] = F(v[i]);
                list.Add(sv);
            }
            return list;
        }

        // Resources.FindObjectsOfTypeAll, not FindObjectsByType: the displaced sea's chunk renderers are
        // DontSave objects, which FindObjectsByType never returns. Without them a set only reached the
        // (disabled) flat renderer and arrived on the chunks a frame later through the block copy, so any
        // value WaterSurface pushes every frame (_RainIntensity) was overwritten before the copy.
        static IEnumerable<Renderer> WaterRenderers()
        {
            // hidden hosts too: the displaced sea's chunks (what is actually drawn) are not found by FindObjectsByType
            foreach (Renderer r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (r == null || !r.gameObject.scene.IsValid()) continue;
                Material m = r.sharedMaterial;
                if (m != null && m.shader != null && m.shader.name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0
                    && m.shader.name.IndexOf("Overlay", StringComparison.OrdinalIgnoreCase) < 0)
                    yield return r;
            }
        }

        void ApplySet()
        {
            if (_set == null) return;
            foreach (Renderer r in WaterRenderers())
            {
                r.GetPropertyBlock(_setBlock);
                foreach (SetVal s in _set)
                {
                    if (!r.sharedMaterial.HasProperty(s.Id)) continue;
                    if (s.Vec) _setBlock.SetVector(s.Id, s.V); else _setBlock.SetFloat(s.Id, s.V.x);
                }
                r.SetPropertyBlock(_setBlock);
            }
        }

        void ClearSet()
        {
            if (_set == null) return;
            foreach (Renderer r in WaterRenderers())
            {
                r.GetPropertyBlock(_setBlock);
                foreach (SetVal s in _set)
                {
                    Material m = r.sharedMaterial;
                    if (!m.HasProperty(s.Id)) continue;
                    if (s.Vec) _setBlock.SetVector(s.Id, m.GetVector(s.Id)); else _setBlock.SetFloat(s.Id, m.GetFloat(s.Id));
                }
                r.SetPropertyBlock(_setBlock);
            }
            _set = null;
        }

        Transform Nearest(string part, Vector2 near)
        {
            Transform best = null;
            float bd = float.MaxValue;
            foreach (Transform tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr == null || tr.name.IndexOf(part, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (tr.parent != null && tr.parent.name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) continue;
                float d = ((Vector2)tr.position - near).sqrMagnitude;
                if (d < bd) { bd = d; best = tr; }
            }
            return best;
        }

        Action _drive;
        Vector2 _lastLook;

        List<Transform> Tracked(Dictionary<string, string> x, BoatController boat)
        {
            var list = new List<Transform>();
            if (boat != null) list.Add(boat.transform);
            if (x.TryGetValue("track", out string names))
                foreach (string n in names.Split(','))
                {
                    // the nearest of that name to the camera: a name alone found a buoy 300 m away (audit m09)
                    Transform tr = Nearest(n.Trim(), _cam.transform.position);
                    if (tr != null) list.Add(tr);
                }
            return list;
        }

        BoatController FindBoat(string hullId)
        {
            BoatController pick = null;
            foreach (BoatController b in Object.FindObjectsByType<BoatController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (b == null || b.Hull == null) continue;
                if (hullId != null) { if (b.Hull.Id == hullId) return b; continue; }
                if (b.Hull.Id == "boat.dory") return b;
                if (pick == null) pick = b;
            }
            return pick;
        }

        IEnumerator Boat(BoatController boat, string mode, Vector2 at, float heading, Dictionary<string, string> x)
        {
            var mooring = boat.GetComponent<BoatMooring>();
            if (mooring != null && mooring.HasLineOut)
            {
                var stow = typeof(BoatMooring).GetMethod("Stow", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (stow != null && stow.GetParameters().Length == 0) stow.Invoke(mooring, null);
                _log.AppendLine($"  boat '{boat.name}' mooring line out: {mooring.HasLineOut} after Stow {(stow != null)}");
            }
            foreach (var input in Object.FindObjectsByType<DevBoatInput>(FindObjectsSortMode.None)) input.enabled = false;
            var rb = boat.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = at; rb.rotation = -heading; rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f; }
            boat.transform.SetPositionAndRotation(new Vector3(at.x, at.y, boat.transform.position.z), Quaternion.Euler(0f, 0f, -heading));
            float throttle = mode == "drift" ? 0f : x.TryGetValue("throttle", out string th) ? F(th) : 1f;
            boat.enabled = true;
            bool oars = boat.Hull != null && boat.Hull.Propulsion == PropulsionType.Oars;
            if (oars) boat.SetRowingStyle(RowingStyle.ChooseForPlayer(GameServices.Config));
            _drive = oars ? (Action)(() => { boat.SetOarInput(throttle, throttle, false); boat.SetControl(0f, 0f); })
                          : () => boat.SetControl(throttle, 0f);
            Time.timeScale = 1f;
            _clock.TimeScale = 0f;
            float run = x.TryGetValue("run", out string rs) ? F(rs) : (mode == "drift" ? 4f : 10f);
            for (float s = 0f; s < run; s += Step)
            {
                _drive(); yield return null;
                if (mode != "drift" && throttle > 0f && rb != null && s > 2f && s < 2f + Step * 1.5f && boat.Velocity.magnitude < 0.5f)
                {
                    // the rowing input alone does not move her here (no skipper aboard): fall back to a
                    // steady push along her heading, logged so the reader knows the speed is set, not rowed
                    float push = x.TryGetValue("push", out string pv) ? F(pv) : 1.6f;
                    Action rowed = _drive;
                    _drive = () => { rowed(); rb.linearVelocity = (Vector2)boat.transform.up * push * throttle; };
                    _log.AppendLine($"  boat ' {boat.name}' rowing gave {boat.Velocity.magnitude:0.00} m/s after 2 s: FALLBACK push {push * throttle:0.00} m/s along heading");
                }
            }
            _log.AppendLine($"  boat '{boat.name}' {boat.Hull.Id} mode {mode} after {run:0.0} s: at {Fmt(boat.transform.position)} " +
                            $"speed {boat.Velocity.magnitude:0.00} m/s, aground {boat.IsAground}, enabled {boat.enabled}");
        }

        IEnumerator Settle(double t)
        {
            _clock.IsPaused = false; _clock.IsHeld = false;
            Time.timeScale = 1f;
            _clock.SeekTo(t);
            _clock.TimeScale = 0f;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            int still = 0;
            for (int f = 0; f < 600 && still < 6; f++)
            {
                yield return null;
                Color now = Shader.GetGlobalColor("_DayNightTint");
                float move = Mathf.Abs(now.r - tint.r) + Mathf.Abs(now.g - tint.g) + Mathf.Abs(now.b - tint.b);
                still = move < 1e-4f && f > 20 ? still + 1 : 0;
                tint = now;
            }
            for (int f = 0; f < 200; f++) yield return null;   // the water mood and the wave field ease on engine time
            HideHud();
        }

        // Sun-shadow casters near a fresh view come on a moment after the region and the camera arrive (the
        // first still after a load caught the creek house with its shadow component still off, the second did
        // not). Hold the clock and let real frames run until every caster in view is on, or 5 s pass.
        IEnumerator WakeCasters(string tag)
        {
            float waited = 0f;
            int asleep = AsleepCasters();
            if (asleep == 0) yield break;
            Time.timeScale = 1f;
            while (waited < 5f && (asleep = AsleepCasters()) > 0)
            {
                if (_drive != null) _drive();
                yield return null;
                waited += Time.unscaledDeltaTime;
            }
            _log.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0}: waited {1:0.00} s for the shadow casters in view, {2} still off", tag, waited, asleep));
        }

        int AsleepCasters()
        {
            Vector3 c = _cam.transform.position;
            float hh = _cam.orthographicSize, hw = hh * _cam.aspect;
            int n = 0;
            foreach (SpriteShadow s in Resources.FindObjectsOfTypeAll<SpriteShadow>())
            {
                if (s == null || !s.gameObject.scene.IsValid() || !s.gameObject.activeInHierarchy || s.enabled) continue;
                Vector3 q = s.transform.position;
                if (Mathf.Abs(q.x - c.x) <= hw + 6f && Mathf.Abs(q.y - c.y) <= hh + 6f) n++;
            }
            return n;
        }

        IEnumerator Arrive()
        {
            Time.timeScale = 1f;
            Vector3 lastPos = _cam.transform.position;
            float lastSize = _cam.orthographicSize;
            int still = 0;
            for (int f = 0; f < 400 && still < 5; f++)
            {
                if (_drive != null) _drive();
                yield return null;
                bool moved = (_cam.transform.position - lastPos).sqrMagnitude > 1e-6f || Mathf.Abs(_cam.orthographicSize - lastSize) > 1e-5f;
                still = moved ? 0 : still + 1;
                lastPos = _cam.transform.position;
                lastSize = _cam.orthographicSize;
            }
            for (int f = 0; f < 4; f++) { if (_drive != null) _drive(); yield return null; }
            HideHud();
        }

        // shadowlog=1: every sun-shadow caster in view, what its shadow renderer is doing at the shot
        void ShadowLog(string tag)
        {
            var f = typeof(SpriteShadow).GetField("_shadow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Vector3 c = _cam.transform.position;
            float hh = _cam.orthographicSize, hw = hh * _cam.aspect;
            _log.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0}: SHADOWLOG strength {1:0.000} elev {2:0.000}",
                tag, Shader.GetGlobalFloat("_ShadowStrength"), Shader.GetGlobalFloat("_SunElevation")));
            foreach (SpriteShadow s in Object.FindObjectsByType<SpriteShadow>(FindObjectsSortMode.None))
            {
                Vector3 q = s.transform.position;
                if (Mathf.Abs(q.x - c.x) > hw + 6f || Mathf.Abs(q.y - c.y) > hh + 6f) continue;
                var r = f != null ? f.GetValue(s) as SpriteRenderer : null;
                var mpb = new MaterialPropertyBlock();
                Color col = Color.clear;
                if (r != null) { r.GetPropertyBlock(mpb); col = r.color; }
                _log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "    caster '{0}' at {1} active {2} shadow {3} enabled {4} visible {5} force-off {6} order {7} mat '{8}' colour a {9:0.000} quiet {10}",
                    s.name, Fmt(q), s.isActiveAndEnabled, r != null, r != null && r.enabled, r != null && r.isVisible,
                    r != null && r.forceRenderingOff, r != null ? r.sortingOrder : 0,
                    r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "-", col.a, s.Quiet));
                if (!s.isActiveAndEnabled) _log.AppendLine("      path " + PathOf(s.transform) + " compEnabled " + s.enabled);
            }
            // every other shadow-ish behaviour and renderer in view, active or not
            foreach (MonoBehaviour mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
            {
                if (mb == null || mb is SpriteShadow || !mb.gameObject.scene.IsValid()) continue;
                string tn = mb.GetType().Name;
                if (tn.IndexOf("Shadow", System.StringComparison.OrdinalIgnoreCase) < 0 && tn.IndexOf("Shade", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                Vector3 q = mb.transform.position;
                bool near = Mathf.Abs(q.x - c.x) <= hw + 12f && Mathf.Abs(q.y - c.y) <= hh + 12f;
                if (!near && q.sqrMagnitude > 1f) continue;
                _log.AppendLine(string.Format(CultureInfo.InvariantCulture, "    other {0} on '{1}' at {2} activeAndEnabled {3}",
                    tn, PathOf(mb.transform), Fmt(q), mb.isActiveAndEnabled));
            }
            foreach (Renderer rr in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (rr == null || !rr.enabled) continue;
                string nm = rr.gameObject.name;
                if (nm.IndexOf("hadow", System.StringComparison.OrdinalIgnoreCase) < 0 && nm.IndexOf("hade", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                Bounds b = rr.bounds;
                if (Mathf.Abs(b.center.x - c.x) > hw + b.extents.x || Mathf.Abs(b.center.y - c.y) > hh + b.extents.y) continue;
                _log.AppendLine(string.Format(CultureInfo.InvariantCulture, "    renderer '{0}' {1} visible {2} bounds {3} size {4} mat '{5}' order {6}",
                    PathOf(rr.transform), rr.GetType().Name, rr.isVisible, Fmt(b.center), Fmt(b.size),
                    rr.sharedMaterial != null ? rr.sharedMaterial.name : "-", rr.sortingOrder));
            }
        }

        static string PathOf(Transform t)
        {
            string p = t.name;
            for (Transform u = t.parent; u != null; u = u.parent) p = u.name + (u.gameObject.activeSelf ? "" : "(off)") + "/" + p;
            return p;
        }

        void Freeze(bool on)
        {
            Time.timeScale = on ? 0f : 1f;
            if (on) TickLight();
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
        }

        int _hudHidden;
        void HideHud()
        {
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c != null && c.enabled && c.isRootCanvas) { c.enabled = false; _hudHidden++; }
        }

        static void Put(Transform player, Vector2 at)
        {
            if (player == null) return;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = at;
            player.position = at;
        }

        // ---------------------------------------------------------------- the water's frame cost
        // frameMs=N: time individual frozen camera renders, including CPU submit
        // and one-pixel readback to drain the queue. No render scale conversion.
        void MeasureFrames(string tag, int count)
        {
            Assert.AreSame(_rt, _cam.targetTexture);
            Assert.AreEqual(1920, _rt.width);
            Assert.AreEqual(1080, _rt.height);
            var samples = new double[count];
            var sw = new System.Diagnostics.Stopwatch();
            for (int warm = 0; warm < 16; warm++) _cam.Render();
            Sync();
            for (int i = 0; i < count; i++)
            {
                sw.Restart();
                _cam.Render();
                Sync();
                sw.Stop();
                samples[i] = sw.Elapsed.TotalMilliseconds;
            }
            var rows = new StringBuilder("renderMs\n");
            foreach (double ms in samples) rows.AppendLine(ms.ToString("F5", CultureInfo.InvariantCulture));
            File.WriteAllText(Path.Combine(_out, tag + "-frames.csv"), rows.ToString());
        }

        void TimeWater(string tag, int n)
        {
            var water = new List<Renderer>(WaterRenderers());
            var was = new List<bool>();
            foreach (Renderer r in water) was.Add(r.enabled);
            double Pass(bool on)
            {
                for (int i = 0; i < water.Count; i++) water[i].enabled = on && was[i];
                ApplySet();
                for (int i = 0; i < 5; i++) _cam.Render();
                Sync();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < n; i++) _cam.Render();
                Sync();   // the queue drained: n renders back to back, GPU-bound when the GPU is the slower side
                sw.Stop();
                return sw.Elapsed.TotalMilliseconds / n;
            }
            var ons = new List<double>(); var offs = new List<double>();
            for (int k = 0; k < 3; k++) { ons.Add(Pass(true)); offs.Add(Pass(false)); }
            for (int i = 0; i < water.Count; i++) water[i].enabled = was[i];
            // timeab=_Prop:v/... : the same GPU-bound big render with those dials (the base's), against the shipped
            // ones, interleaved five times; its median difference is the dials' cost
            if (_timeAb != null)
            {
                const int bigAb = 4;
                var abRt = new RenderTexture(W * bigAb, H * bigAb, 24, RenderTextureFormat.ARGBHalf);
                RenderTexture keepAb = _cam.targetTexture, keepAbRt = _rt;
                _cam.targetTexture = abRt; _rt = abRt;
                List<SetVal> shipped = _set;
                var sh = new List<double>(); var bs = new List<double>();
                for (int k = 0; k < 5; k++)
                {
                    // the order alternates, so neither set always pays for the other's warm-up
                    if (k % 2 == 0)
                    {
                        _set = shipped; sh.Add(Pass(true));
                        _set = _timeAb; bs.Add(Pass(true));
                        ClearSet(); _set = shipped;
                    }
                    else
                    {
                        _set = _timeAb; bs.Add(Pass(true));
                        ClearSet(); _set = shipped; sh.Add(Pass(true));
                    }
                }
                _cam.targetTexture = keepAb; _rt = keepAbRt;
                abRt.Release(); Object.Destroy(abRt);
                sh.Sort(); bs.Sort();
                _log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  {0}: TIMEAB {1}x5 renders at {2}x{3}, {4} water renderers: shipped {5:0.000} ms (min {6:0.000}), timeab dials {7:0.000} ms (min {8:0.000}); per 1080p frame (/ {9}): shipped - timeab = {10:0.000} ms",
                    tag, n, W * bigAb, H * bigAb, water.Count, sh[2], sh[0], bs[2], bs[0], bigAb * bigAb, (sh[2] - bs[2]) / (bigAb * bigAb)));
            }
            // The 1080p render above is bound by the editor's CPU side (the water's share drowns in it). So the
            // same view is also rendered into a target with BIG x BIG the pixels (same ortho view, so the same
            // water at a finer pixel): the CPU work is unchanged and the GPU's grows BIG x BIG fold. The water's
            // on-minus-off there, divided by BIG x BIG, is its GPU time at 1080p (its shading is per pixel).
            const int big = 4;
            var bigRt = new RenderTexture(W * big, H * big, 24, RenderTextureFormat.ARGBHalf);
            RenderTexture keep = _cam.targetTexture;
            RenderTexture keepRt = _rt;
            _cam.targetTexture = bigRt; _rt = bigRt;
            var bigOns = new List<double>(); var bigOffs = new List<double>();
            for (int k = 0; k < 3; k++) { bigOns.Add(Pass(true)); bigOffs.Add(Pass(false)); }
            for (int i = 0; i < water.Count; i++) water[i].enabled = was[i];
            _cam.targetTexture = keep; _rt = keepRt;
            bigRt.Release(); Object.Destroy(bigRt);
            bigOns.Sort(); bigOffs.Sort();
            _log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  {0}: TIME {1}x3 renders at {2}x{3}: on {4:0.000}/{5:0.000}/{6:0.000} ms, off {7:0.000}/{8:0.000}/{9:0.000} ms, water at 1080p = (median on - median off) / {10} = {11:0.000} ms",
                tag, n, W * big, H * big, bigOns[0], bigOns[1], bigOns[2], bigOffs[0], bigOffs[1], bigOffs[2],
                big * big, (bigOns[1] - bigOffs[1]) / (big * big)));
            ons.Sort(); offs.Sort();
            _log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  {0}: TIME {1}x3 back-to-back {2}x{3} renders, {4} water renderers: on {5:0.000}/{6:0.000}/{7:0.000} ms, off {8:0.000}/{9:0.000}/{10:0.000} ms, water (median on - median off) {11:0.000} ms",
                tag, n, W, H, water.Count, ons[0], ons[1], ons[2], offs[0], offs[1], offs[2], ons[1] - offs[1]));
        }

        // gpu=N;gpuab=_Prop:v/... : the GPU's own frame time, read over N live frames of the game camera (its
        // 1920 x 1080 target) at the frozen moment, in blocks: the shipped dials, the gpuab dials, and the water off
        // (every water renderer, the displaced sea's chunks included), three rounds each. Two readers, both logged
        // with how many frames gave a value: FrameTimingManager's gpuFrameTime and the "GPU Frame Time" recorder.
        IEnumerator GpuTime(string tag, int n, Dictionary<string, string> x)
        {
#if UNITY_EDITOR
            bool statsWere = UnityEditor.PlayerSettings.enableFrameTimingStats;
            UnityEditor.PlayerSettings.enableFrameTimingStats = true;
#endif
            var rec = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "GPU Frame Time", 4);
            List<SetVal> shipped = _set;
            List<SetVal> other = x.TryGetValue("gpuab", out string ab) ? ParseSet(new Dictionary<string, string> { { "set", ab } }) : null;
            string[] names = { "shipped", "gpuab", "nowater" };
            var ftm = new List<double>[3]; var prof = new List<double>[3];
            for (int b = 0; b < 3; b++) { ftm[b] = new List<double>(); prof[b] = new List<double>(); }
            var timings = new FrameTiming[1];
            const int settle = 20;
            for (int round = 0; round < 3; round++)
                for (int b = 0; b < 3; b++)
                {
                    if (b == 1 && other == null) continue;
                    _set = b == 1 ? other : shipped;
                    var dry = new List<Renderer>();
                    if (b == 2)
                        foreach (Renderer r in Resources.FindObjectsOfTypeAll<Renderer>())
                        {
                            Material m = r != null ? r.sharedMaterial : null;
                            if (m == null || m.shader == null || !r.gameObject.scene.IsValid() || !r.enabled) continue;
                            if (m.shader.name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) < 0
                                || m.shader.name.IndexOf("Overlay", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                            r.enabled = false; dry.Add(r);
                        }
                    for (int f = 0; f < settle + n; f++)
                    {
                        ApplySet();
                        yield return null;
                        FrameTimingManager.CaptureFrameTimings();
                        if (f < settle) continue;
                        if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0.0)
                            ftm[b].Add(timings[0].gpuFrameTime);
                        if (rec.Valid && rec.LastValue > 0) prof[b].Add(rec.LastValue / 1e6);
                    }
                    foreach (Renderer r in dry) r.enabled = true;
                    if (b == 1) { ClearSet(); }
                }
            _set = shipped;
            rec.Dispose();
#if UNITY_EDITOR
            UnityEditor.PlayerSettings.enableFrameTimingStats = statsWere;
#endif
            string Med(List<double> v)
            {
                if (v.Count == 0) return "none";
                v.Sort();
                return string.Format(CultureInfo.InvariantCulture, "median {0:0.000} ms (p10 {1:0.000}, p90 {2:0.000}, {3} frames)",
                    v[v.Count / 2], v[v.Count / 10], v[v.Count * 9 / 10], v.Count);
            }
            for (int b = 0; b < 3; b++)
                _log.AppendLine($"  {tag}: GPU {names[b]}: FrameTimingManager {Med(ftm[b])}; GPU Frame Time recorder {Med(prof[b])}");
        }

        void Sync() => UnityEngine.Rendering.AsyncGPUReadback.Request(_rt, 0, 0, 1, 0, 1, 0, 1).WaitForCompletion();

        // ---------------------------------------------------------------- capture and notes

        byte[] Capture()
        {
            WharfNightStage.AssertTheLensKeepsTheFigureGrid(_cam);
            ApplySet();
            var dry = new List<Renderer>();
            if (_noWater)
                // every live water renderer, hidden hosts too: the displaced sea's chunks are what is drawn
                foreach (Renderer r in Resources.FindObjectsOfTypeAll<Renderer>())
                {
                    Material m = r != null ? r.sharedMaterial : null;
                    if (m == null || m.shader == null || !r.gameObject.scene.IsValid() || !r.enabled) continue;
                    if (m.shader.name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    _log.AppendLine($"  nowater sees '{r.name}' shader '{m.shader.name}' mat '{m.name}' layer {r.sortingLayerName}/{r.sortingOrder}");
                    if (m.shader.name.IndexOf("Overlay", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    r.enabled = false; dry.Add(r);
                }
                if (dry.Count > 0) _log.AppendLine($"  nowater: {dry.Count} water renderers off for the picture");
            _cam.Render();
            foreach (Renderer r in dry) r.enabled = true;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(W, H, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            var bytes = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); c.a = 1f;
                c = c.gamma;
                bytes[i * 4 + 0] = (byte)Mathf.RoundToInt(c.r * 255f);
                bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(c.g * 255f);
                bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(c.b * 255f);
                bytes[i * 4 + 3] = 255;
            }
            Object.DestroyImmediate(tex);
            return bytes;
        }

        // A still, and with "pair=_Dial:v/..." two more renders of the SAME frozen frame with no frame in between:
        // <name>-pair.png with those dials laid over the set, then <name>-repeat.png with the set alone again, so an
        // on/off comparison is exact (the repeat shows what an unchanged render of that frame gives).
        void SaveFrozen(string name, Dictionary<string, string> x, BoatController boat)
        {
            Save(name + ".png", null, name, boat);
            if (!x.TryGetValue("pair", out string pr)) return;
            List<SetVal> keep = _set;
            List<SetVal> pair = ParseSet(new Dictionary<string, string> { { "set", pr } });
            var both = new List<SetVal>();
            if (keep != null) both.AddRange(keep);
            both.AddRange(pair);                       // applied in order, so the pair's values win
            _set = both;
            Save(name + "-pair.png", null, name + " pair", boat);
            _set = pair; ClearSet();                   // the pair's dials back to the material's own values
            _set = keep;
            Save(name + "-repeat.png", null, name + " repeat", boat);
            if (x.TryGetValue("profile", out string ns)) Profile(name, int.Parse(ns), keep, both, pair);
        }

        // "profile=N" with a pair: N renders of the same frozen frame at W x H, alternating shipped and paired,
        // each closed by a one-pixel readback so the GPU has finished before the clock stops. Logs the median
        // and mean ms of each and their difference: what the paired-off part costs per frame on this machine.
        void Profile(string name, int n, List<SetVal> keep, List<SetVal> both, List<SetVal> pair)
        {
            var one = new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true);
            var on = new List<double>(); var off = new List<double>();
            var sw = new System.Diagnostics.Stopwatch();
            for (int i = 0; i < 2 * n + 4; i++)
            {
                bool paired = (i & 1) == 1;
                _set = paired ? both : keep;
                ApplySet();
                RenderTexture prev = RenderTexture.active;
                sw.Restart();
                _cam.Render();
                RenderTexture.active = _rt;
                one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                one.Apply();
                sw.Stop();
                RenderTexture.active = prev;
                if (paired) { _set = pair; ClearSet(); }
                if (i < 4) continue;                    // warm-up renders are not counted
                (paired ? off : on).Add(sw.Elapsed.TotalMilliseconds);
            }
            _set = keep;
            Object.DestroyImmediate(one);
            on.Sort(); off.Sort();
            double mOn = 0, mOff = 0;
            foreach (double v in on) mOn += v;
            foreach (double v in off) mOff += v;
            mOn /= Math.Max(1, on.Count); mOff /= Math.Max(1, off.Count);
            double medOn = on.Count > 0 ? on[on.Count / 2] : 0, medOff = off.Count > 0 ? off[off.Count / 2] : 0;
            _log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  PROFILE {0} {1}x{2} n={3}: shipped median {4:0.000} ms mean {5:0.000} | paired median {6:0.000} ms mean {7:0.000} | shipped minus paired median {8:0.000} ms mean {9:0.000}",
                name, W, H, on.Count, medOn, mOn, medOff, mOff, medOn - medOff, mOn - mOff));
        }

        void Save(string file, string dir, string label, BoatController boat)
        {
            byte[] px = Capture();
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(px);
            tex.Apply();
            string path = Path.Combine(_out, dir == null ? Path.Combine("stills", file) : file);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Note(file.Replace('\\', '/'), boat);
            if (boat != null && dir == null) WhereDrawn(file, boat);
        }

        /// <summary>Where the camera's own maths puts the boat, against where her drawn parts are: the check
        /// for the "drawn about 4 m low" report. Logged only.</summary>
        void WhereDrawn(string file, BoatController boat)
        {
            Vector3 root = boat.transform.position;
            Vector3 vp = _cam.WorldToViewportPoint(root);
            var sb = new StringBuilder();
            sb.Append(string.Format(CultureInfo.InvariantCulture,
                "  where {0}: cam ({1:0.000}, {2:0.000}, {3:0.00}) ortho {4:0.000} pixelRect {5} screen {6}x{7} rt {8}x{9}; boat root ({10:0.000}, {11:0.000}, {12:0.000}) viewport ({13:0.000}, {14:0.000}) = px ({15:0}, {16:0}) from top-left",
                file, _cam.transform.position.x, _cam.transform.position.y, _cam.transform.position.z, _cam.orthographicSize,
                _cam.pixelRect, Screen.width, Screen.height, _rt.width, _rt.height, root.x, root.y, root.z, vp.x, vp.y, vp.x * W, (1f - vp.y) * H));
            Matrix4x4 pm = _cam.projectionMatrix;
            sb.Append(string.Format(CultureInfo.InvariantCulture, "; proj m02 {0:0.0000} m12 {1:0.0000} m03 {2:0.0000} m13 {3:0.0000}", pm.m02, pm.m12, pm.m03, pm.m13));
            foreach (Renderer r in boat.GetComponentsInChildren<Renderer>())
            {
                if (r == null || !r.enabled) continue;
                Bounds b = r.bounds;
                Vector3 bv = _cam.WorldToViewportPoint(b.center);
                sb.Append(string.Format(CultureInfo.InvariantCulture, "\n    renderer '{0}' ({1}) at ({2:0.00}, {3:0.00}, {4:0.00}) bounds centre ({5:0.00}, {6:0.00}, {7:0.00}) size ({8:0.00}, {9:0.00}, {10:0.00}) -> px ({11:0}, {12:0})",
                    r.name, r.GetType().Name, r.transform.position.x, r.transform.position.y, r.transform.position.z,
                    b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z, bv.x * W, (1f - bv.y) * H));
            }
            _log.AppendLine(sb.ToString());
        }

        void Note(string file, BoatController boat)
        {
            string csv = Path.Combine(_out, "NOTES.csv");
            if (!File.Exists(csv))
                File.WriteAllText(csv, "file,scene,cam_x,cam_y,day,hour,tide_m,tide_trend,wind_ms,wind_toward_deg,sea_state,sea01," +
                                       "visibility,rain01,moon_bright,Hs_m,dominant_length_m,dominant_toward_deg,dominant_speed_ms," +
                                       "dominant_period_s,trains,depth_at_centre_m,world_height_m,ortho,ppc,seed,weather_source," +
                                       "boat,boat_x,boat_y,boat_heading_deg,boat_speed_ms,wave_height_at_boat_m,wave_slope_at_boat\n");
            EnvironmentSample s = _env.Sample();
            double spd = GameServices.Config.SecondsPerDay;
            double t = _clock.TotalSeconds;
            bool rising = TideModel.IsRising(t, _env.ActiveTideProfile, GameServices.Config);
            Vector2 c = _cam.transform.position;
            float hs = 0f, len = 0f, dirDeg = 0f, speed = 0f, period = 0f; int count = 0;
            bool pub = SharedWaveField.TryGet(out WaveTrains trains);
            if (pub && trains.Count > 0)
            {
                hs = WaveMath.SignificantHeightMeters(trains);
                WaveTrain d = trains.Dominant;
                len = d.Wavelength; speed = d.PhaseSpeed; count = trains.Count;
                dirDeg = Compass(d.Direction);
                period = speed > 1e-4f ? len / speed : 0f;
            }
            float depth = float.NaN;
            try { depth = HiddenHarbours.Player.TidalWalkability.DepthNow(c); } catch { }
            var ppc = _cam.GetComponent("PixelPerfectCamera") as Behaviour;
            string bx = "", by = "", bh = "", bs = "", wh = "", ws = "";
            if (boat != null)
            {
                Vector2 bp = boat.transform.position;
                bx = F2(bp.x); by = F2(bp.y);
                bh = F2(Compass(boat.transform.up)); bs = F2(boat.Velocity.magnitude);
                if (pub)
                {
                    WaveSample w = WaveMath.Sample(bp, 0.0, trains);
                    wh = F3(w.Height); ws = F3(w.Slope.magnitude);
                }
            }
            string row = string.Join(",", new[]
            {
                file, _region, F2(c.x), F2(c.y), ((int)(t / spd)).ToString(CultureInfo.InvariantCulture),
                F2(_clock.HourOfDay), F2(s.TideHeight), rising ? "rising" : "falling", F2(s.WindVector.magnitude),
                F2(Compass(s.WindVector)), s.SeaState.ToString(), F3(s.SeaState01), F2(s.Visibility), F2(VisibleRain.Intensity01),
                F2(Shader.GetGlobalVector("_MoonPhaseState").z), pub ? F2(hs) : "unpublished", F2(len), F2(dirDeg), F2(speed), F2(period),
                count.ToString(CultureInfo.InvariantCulture), F2(depth), F2(_cam.orthographicSize * 2f), F2(_cam.orthographicSize),
                ppc != null && ppc.enabled ? "on" : "off", _env.WorldSeed.ToString(CultureInfo.InvariantCulture),
                "sim(seed,time) searched", boat != null ? boat.Hull.Id : "", bx, by, bh, bs, wh, ws,
            });
            File.AppendAllText(csv, row + "\n");
        }

        static float Compass(Vector2 v) => v.sqrMagnitude < 1e-10f ? 0f : (Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg + 360f) % 360f;
        static string F2(float v) => float.IsNaN(v) ? "" : v.ToString("0.00", CultureInfo.InvariantCulture);
        static string F3(float v) => float.IsNaN(v) ? "" : v.ToString("0.000", CultureInfo.InvariantCulture);
        static string Fmt(Vector2 v) => string.Format(CultureInfo.InvariantCulture, "({0:F1}, {1:F1})", v.x, v.y);

        // ---------------------------------------------------------------- scouting (a map, not evidence)

        IEnumerator Scout(string[] p)
        {
            Rect b = GameServices.CurrentRegionBounds;
            if (b.width < 10f) b = new Rect(-400f, -400f, 800f, 800f);
            if (p.Length > 6 && p[3].Trim().Length > 0)
            {
                // scout|name|region|x|y|halfHeight
                Vector2 c = new Vector2(F(p[3]), F(p[4]));
                float hh = F(p[5]);
                b = new Rect(c.x - hh * 16f / 9f, c.y - hh, hh * 32f / 9f, hh * 2f);
            }
            _log.AppendLine($"scout {p[1]} rect {b}");
            yield return Settle(Find("any", "12", "mid"));
            // the objects worth knowing
            var sb = new StringBuilder();
            foreach (BoatController bc in Object.FindObjectsByType<BoatController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var m = bc.GetComponent<BoatMooring>();
                sb.AppendLine($"boat {bc.name} hull {(bc.Hull != null ? bc.Hull.Id : "-")} at {Fmt(bc.transform.position)} enabled {bc.enabled} " +
                              $"active {bc.gameObject.activeInHierarchy} mooring {(m != null ? m.HasLineOut.ToString() : "none")} framing {(bc.Hull != null ? bc.Hull.CameraWorldHeightMeters : 0f)}");
            }
            var rx = new Regex("pond|creek|brook|stream|river|buoy|seal|swim|moor|wharf|beach|bar\\b|cliff|light|reef|rock|harbour|dock|pier|slip|lobster|water", RegexOptions.IgnoreCase);
            int n = 0;
            foreach (Transform tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr == null || n > 600) continue;
                if (tr.parent != null && rx.IsMatch(tr.parent.name)) continue;
                if (!rx.IsMatch(tr.name)) continue;
                sb.AppendLine($"obj '{tr.name}' at {Fmt(tr.position)} parent '{(tr.parent != null ? tr.parent.name : "-")}'");
                n++;
            }
            var player = GameServices.PlayerTransform;
            sb.AppendLine($"player at {(player != null ? Fmt(player.position) : "-")}");
            File.WriteAllText(Path.Combine(_out, $"scout-{_region}-{p[1]}-objects.txt"), sb.ToString());

            // the elevation map at the sim's own terrain, mean water, with a 50 m grid
            ITidalTerrain terrain = GameServices.TidalTerrain;
            IStillWater still = GameServices.StillWater;
            int mw = 1600, mh = Mathf.RoundToInt(mw * b.height / b.width);
            var map = new Texture2D(mw, mh, TextureFormat.RGBA32, false);
            var cols = new Color32[mw * mh];
            for (int j = 0; j < mh; j++)
                for (int i = 0; i < mw; i++)
                {
                    Vector2 w = new Vector2(b.xMin + (i + 0.5f) * b.width / mw, b.yMin + (j + 0.5f) * b.height / mh);
                    float e = terrain != null ? terrain.ElevationAt(w) : 0f;
                    float sl = still != null ? still.StillLevelAt(w) : float.NaN;
                    Color32 col;
                    if (!float.IsNaN(sl) && sl > e) col = new Color32(0, 230, 230, 255);
                    else if (e < _tideLo) col = Lerp32(new Color32(40, 80, 160, 255), new Color32(5, 10, 50, 255), Mathf.Clamp01((_tideLo - e) / 12f));
                    else if (e < 0f) col = new Color32(90, 150, 220, 255);
                    else if (e < _tideHi) col = new Color32(220, 200, 140, 255);
                    else col = Lerp32(new Color32(120, 170, 90, 255), new Color32(90, 70, 50, 255), Mathf.Clamp01((e - _tideHi) / 20f));
                    float gx = w.x / 50f, gy = w.y / 50f;
                    float px = b.width / mw;
                    bool lx = Mathf.Abs(w.x - Mathf.Round(gx) * 50f) < px * 0.5f, ly = Mathf.Abs(w.y - Mathf.Round(gy) * 50f) < px * 0.5f;
                    if (lx || ly)
                    {
                        bool hundred = (lx && Mathf.RoundToInt(gx) % 2 == 0) || (ly && Mathf.RoundToInt(gy) % 2 == 0);
                        col = hundred ? new Color32(255, 0, 0, 255) : new Color32(255, 120, 120, 255);
                    }
                    cols[j * mw + i] = col;
                }
            foreach (BoatController bc in Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None))
                Dot(cols, mw, mh, b, bc.transform.position, new Color32(255, 0, 255, 255));
            if (player != null) Dot(cols, mw, mh, b, player.position, new Color32(255, 255, 0, 255));
            map.SetPixels32(cols); map.Apply();
            File.WriteAllBytes(Path.Combine(_out, $"scout-{_region}-{p[1]}-elevation.png"), map.EncodeToPNG());
            Object.DestroyImmediate(map);

            // and the region as drawn, from high above (not the game's zoom: a map)
            var ppc = _cam.GetComponent("PixelPerfectCamera") as Behaviour;
            bool ppcWas = ppc != null && ppc.enabled;
            _follow.enabled = false;
            if (ppc != null) ppc.enabled = false;
            _cam.transform.position = new Vector3(b.center.x, b.center.y, _cam.transform.position.z);
            _cam.orthographicSize = b.height * 0.5f;
            for (int f = 0; f < 10; f++) yield return null;
            Freeze(true);
            yield return null;
            byte[] px2 = Capture();
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(px2); tex.Apply();
            File.WriteAllBytes(Path.Combine(_out, $"scout-{_region}-{p[1]}-drawn.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Freeze(false);
            _follow.enabled = true;
            if (ppc != null) ppc.enabled = ppcWas;
            _log.AppendLine($"scout drawn: centre {Fmt(b.center)} half-height {b.height * 0.5f:0.0} m, width {b.height * 16f / 9f:0.0} m (aspect 16:9)");
        }

        static Color32 Lerp32(Color32 a, Color32 c, float t) => Color32.Lerp(a, c, t);

        static void Dot(Color32[] cols, int mw, int mh, Rect b, Vector2 w, Color32 col)
        {
            int ci = Mathf.RoundToInt((w.x - b.xMin) / b.width * mw), cj = Mathf.RoundToInt((w.y - b.yMin) / b.height * mh);
            for (int dj = -3; dj <= 3; dj++)
                for (int di = -3; di <= 3; di++)
                {
                    int i = ci + di, j = cj + dj;
                    if (i >= 0 && j >= 0 && i < mw && j < mh) cols[j * mw + i] = col;
                }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            if (_follow != null) _follow.ScreenPixelsOverride = Vector2Int.zero;
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _capturing = false;
            yield return null;
        }
    }
}
