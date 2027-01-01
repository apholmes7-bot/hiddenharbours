using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// CAPTURE HARNESS, run by name only: the lobster boat along the wharf at harbour speeds (0.5, 1 and 2 m/s)
    /// and slowing from 2 m/s to a stop, by day, dusk and night, through the game's own camera at the game's own
    /// zoom, followed as the game follows her, at real game speed (30 fps, a fixed capture step). Every sixth
    /// frame is written as a JPEG to <c>HH_STRIP_DIR</c> (default <c>Evidence~/slow-wake</c>).
    /// <c>HH_WAKE_SLOW_PHASE</c> (default "before,after") names the arms: "before" zeroes the harbour-speed dials
    /// (<see cref="HullWaveSettings.MotorVSlowCrestMetres"/>, <see cref="HullWaveSettings.MotorVSlowTrail"/>),
    /// which is the wake as it shipped before them. Optional "contrast" is a diagnostic only. It forces the
    /// post-grade light at noon. HH_WAKE_PROBE=1 counts green-channel differences with no sources on the
    /// same frozen frame. HH_WAKE_OPEN=1 moves the run off the wharf. HH_WAKE_SLOW_RUNS selects speeds
    /// in m/s, with "dory0.5" and "dory1" selecting the rowed hull.
    /// </summary>
    public partial class WakeCentrePhotographPlayTests
    {
        const string SlowLobsterHullPath = "Assets/_Project/Data/Boats/LobsterBoat.asset";
        const string SlowLobsterVisualPath = "Assets/_Project/Data/Boats/Visuals/LobsterBoatIso.asset";
        const float SlowGameZoomOrtho = 7.03125f;
        const int SlowFps = 30;
        const int SlowEvery = 6;
        const float SlowSettleSeconds = 40f;
        const float SlowLookAsternMetres = 1.25f;
        const int SlowHeightPx = 450; // 14.0625 metres at the game scale of 32 pixels per metre
        // NineMileCreekGroundPlan.CraneCap spans x 50..78 at y 76. Keep the beam off the fenders.
        static readonly Vector2 Alongside = new Vector2(64f, 70.5f);

        [UnityTest, Timeout(7200000), Explicit("capture harness: the lobster boat's wake at harbour speeds; run by name only")]
        public IEnumerator ZzSlowWakeStrips()
        {
            RequireAGraphicsDevice();
            yield return LoadRegion();

            bool open = System.Environment.GetEnvironmentVariable("HH_WAKE_OPEN") == "1";
            Vector2 finish = open ? new Vector2(110f, 37f) : Alongside;
            Vector2 runDir = Vector2.left;
            string root = System.Environment.GetEnvironmentVariable("HH_STRIP_DIR");
            if (string.IsNullOrEmpty(root)) root = Path.Combine(Application.dataPath, "../Evidence~/slow-wake");
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, "where.txt"),
                $"Nine Mile Creek, arriving at {finish} heading west\n");

            string phases = System.Environment.GetEnvironmentVariable("HH_WAKE_SLOW_PHASE") ?? "before,after";
            string hours = System.Environment.GetEnvironmentVariable("HH_WAKE_SLOW_HOURS") ?? "15,21.4,23.5";
            float captureWas = Time.captureDeltaTime;
            var clock = GameServices.Clock;
            Assert.IsNotNull(clock);
            bool paused = clock.IsPaused, held = clock.IsHeld;
            float scale = clock.TimeScale;
            try
            {
                // The region boots at the title. Holding the hour keeps tide and lighting fixed,
                // but a paused clock also freezes FlowSeconds and the wave chains lay nothing.
                Debug.Log($"[slow-wake] entering capture paused={paused} held={held} scale={scale}");
                clock.IsPaused = false;
                clock.IsHeld = true;
                foreach (string h in hours.Split(','))
                {
                    float hour = float.Parse(h, CultureInfo.InvariantCulture);
                    string when = hour < 6f || hour >= 23f ? "night" : hour < 18f ? "day" : "dusk";
                    foreach (string phase in phases.Split(','))
                    {
                        RestoreHullWaves();
                        // Diagnostic only. These luminance thresholds are shared with oar rings.
                        if (phase == "contrast")
                            EditHullWaves((ref HullWaveSettings w) => { w.LowLightStartLuminance = 1f; w.LowLightFullLuminance = 0.98f; w.MotorVLowLightGain = 2f; });
                        if (phase == "before")
                            EditHullWaves((ref HullWaveSettings w) => { w.MotorVSlowCrestMetres = 0f; w.MotorVSlowTrail = 0f; });
                        clock.TimeScale = 1f;
                        Time.captureDeltaTime = 1f / SlowFps;
                        yield return SetHour(hour);
                        string runs = System.Environment.GetEnvironmentVariable("HH_WAKE_SLOW_RUNS") ?? "0.5,1,2,stop";
                        foreach (string run in runs.Split(','))
                        {
                            // Rebase flow for each pair after the previous wash has settled. The
                            // tint can take different numbers of frames to settle on each pass.
                            clock.TimeScale = 0f;
                            clock.SeekTo(clock.TotalSeconds);
                            for (int settle = 0; settle < 3; settle++) yield return null;
                            if (run == "stop")
                            {
                                // 5 s at 2 m/s, slowing evenly to a stop over 8 s, then 6 s lying still.
                                yield return SlowRun(root, $"{phase}-{when}-stopping", finish - runDir * 18f, runDir,
                                    t => t < 5f ? 2f : Mathf.Max(0f, 2f - (t - 5f) * 0.25f), 19f);
                                continue;
                            }
                            bool rowed = run.StartsWith("dory", System.StringComparison.Ordinal);
                            float v = float.Parse(rowed ? run.Substring(4) : run, CultureInfo.InvariantCulture);
                            float duration = Mathf.Min(14f, 28f / v);
                            yield return SlowRun(root, $"{phase}-{when}-{run}ms", finish - runDir * v * duration,
                                runDir, _ => v, duration, rowed);
                        }
                    }
                }
            }
            finally
            {
                RestoreHullWaves();
                clock.IsHeld = held;
                clock.IsPaused = paused;
                clock.TimeScale = scale;
                Time.captureDeltaTime = captureWas;
            }
        }

        IEnumerator SlowRun(string root, string tag, Vector2 start, Vector2 dir, System.Func<float, float> speedAt,
                            float seconds, bool rowed = false)
        {
            var hull = LoadAsset<BoatHullDef>(rowed ? DoryHullPath : SlowLobsterHullPath);
            var visual = LoadAsset<BoatVisualDef>(rowed ? DoryVisualPath : SlowLobsterVisualPath);
            float heading = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            // The rowed dory shares her visual with the upgrade. Without the hull's propulsion
            // the skinner fits the outboard, which stows the oars and selects the motor V.
            Spawned she = Spawn("slow-" + tag, hull, visual, false, new Leg("along", heading, 0f), start, hull.Propulsion);
            she.Boat.enabled = rowed;
            she.Rb.simulated = false;
            if (rowed)
            {
                Assert.IsTrue(she.Go.GetComponentInChildren<IRowedHull>()?.IsRowed == true);
                she.Boat.SetOarInput(1f, 1f, false);
            }

            // Followed as the game follows her, held a little astern of her middle so her bow is still in the
            // frame and as much of the water behind her as the game's zoom allows.
            Vector2 Look() => (Vector2)she.Go.transform.position - dir * SlowLookAsternMetres;
            yield return FrameOn(she.Go.transform, new Bounds(Look(),
                new Vector3(2f * SlowGameZoomOrtho, 2f * SlowGameZoomOrtho, 0f)), SlowHeightPx, 800);
            // The sea flows at the game's pace while the hour is held where SetHour put it.
            var clock = GameServices.Clock;
            clock.TimeScale = 1f;
            double startFlow = clock.FlowSeconds;
            // Track in water-relative metres so the two arms have identical framing through the
            // stop. Give the non-simulated body the corresponding ground velocity for FoamInjector.
            Vector2 current = GameServices.Environment.Sample().CurrentVector;
            Debug.Log($"[slow-wake] {tag} current {current:F3}");

            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / SlowFps;
            var csv = new StringBuilder("frame,seconds,speed,hersources,fieldsources,herstrongest,flow,livepeak,arms,uploaded\n");
            int frames = Mathf.CeilToInt(seconds * SlowFps);
            bool contactPair = System.Environment.GetEnvironmentVariable("HH_WAKE_CONTACT_PAIR") == "1";
            int shot = 0;
            bool sawWave = false;
            int owner = HullWaves.OwnerOf(she.Go);
            for (int frame = 0; frame < frames; frame++)
            {
                float t = frame / (float)SlowFps;
                float v = speedAt(t);
                she.Rb.linearVelocity = dir * v + current;
                she.Go.transform.position += (Vector3)(dir * v / SlowFps);
                Vector2 look = Look();
                _cam.transform.position = new Vector3(look.x, look.y, _cam.transform.position.z);
                yield return null;
                HullWaveField field = HullWaves.Field;
                double flow = clock.FlowSeconds;
                if (frame == SlowEvery)
                    Assert.Greater(flow, startFlow, $"{tag}: wave clock stopped, paused={clock.IsPaused}, scale={clock.TimeScale}");
                int hers = 0, arms = 0;
                float strongest = 0f, livePeak = 0f;
                if (field != null)
                    for (int k = 0; k < field.Count; k++)
                    {
                        var wave = field[k];
                        if (wave.Owner != owner) continue;
                        hers++;
                        if (wave.Travel != Vector2.zero) arms++;
                        strongest = Mathf.Max(strongest, wave.Amplitude);
                        livePeak = Mathf.Max(livePeak, wave.AmplitudeAt(flow));
                    }
                float uploaded = Shader.GetGlobalVector("_HHHullWaveParams").x;
                sawWave |= livePeak > 0f && uploaded > 0f;
                if (rowed) Assert.Zero(arms, "Rowed dory laid a motor V");
                csv.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0},{1:F3},{2:F3},{3},{4},{5:F4},{6:F3},{7:F4},{8},{9}", frame, t, v,
                    hers, field?.Count ?? -1, strongest, flow, livePeak, arms, uploaded));
                if ((frame + 1) % SlowEvery != 0) continue;
                if (contactPair) { shot++; continue; }
                byte[] rgba = Capture();
                var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                tex.LoadRawTextureData(rgba);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(root, $"{tag}-{shot++:D4}.jpg"), tex.EncodeToJPG(92));
                Object.DestroyImmediate(tex);
            }
            File.WriteAllText(Path.Combine(root, $"{tag}.csv"), csv.ToString());
            Assert.AreEqual(frames / SlowEvery, shot);
            Assert.AreEqual(seconds, clock.FlowSeconds - startFlow, 2.0 / SlowFps, $"{tag}: clock drift");
            if (speedAt(0f) > GameServices.HullWaves.MinSpeed)
                Assert.IsTrue(sawWave, $"{tag}: no live waves reached the water");
            if (contactPair)
            {
                // Compare only the pressure ridge at one frozen instant. Retain
                // the exact same foam history, wave sources and hull placement.
                Time.timeScale = 0;
                clock.TimeScale = 0;
                for (int i = 0; i < 3; i++) yield return null;
                var saved = Shader.GetGlobalVectorArray("_HHHullContact");
                Assert.IsNotNull(saved);
                var bare = (Vector4[])saved.Clone();
                for (int i = 0; i < bare.Length; i++) bare[i].y = 0f;
                var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                try
                {
                    byte[] SaveContact(string arm, Vector4[] values)
                    {
                        Shader.SetGlobalVectorArray("_HHHullContact", values);
                        byte[] pixels = Capture();
                        tex.LoadRawTextureData(pixels);
                        tex.Apply();
                        File.WriteAllBytes(Path.Combine(root, $"{tag}-{arm}.png"), tex.EncodeToPNG());
                        return pixels;
                    }
                    byte[] control = SaveContact("off", bare);
                    byte[] visible = SaveContact("on", saved);
                    int changed = 0;
                    for (int i = 0; i < visible.Length; i += 4)
                        if (visible[i] != control[i] || visible[i + 1] != control[i + 1]
                            || visible[i + 2] != control[i + 2]) changed++;
                    File.WriteAllText(Path.Combine(root, $"{tag}-changed-rgb.txt"),
                        changed.ToString(CultureInfo.InvariantCulture));
                    // The fixed-speed fast controls must be identical, down to the last
                    // visible pixel. Compare the same frame so history cannot drift.
                    if (speedAt(0f) >= 2f && speedAt(seconds) >= 2f)
                        Assert.Zero(changed, $"{tag}: the harbour ripple changed the fast wake");
                }
                finally
                {
                    Shader.SetGlobalVectorArray("_HHHullContact", saved);
                    Object.DestroyImmediate(tex);
                    clock.TimeScale = 1;
                    Time.timeScale = 1;
                }
            }
            if (System.Environment.GetEnvironmentVariable("HH_WAKE_PROBE") == "1")
            {
                Time.timeScale = 0;
                clock.TimeScale = 0;
                for (int i = 0; i < 3; i++) yield return null;
                var on = Capture();
                var normal = Shader.GetGlobalVector("_HHHullWaveParams");
                try
                {
                    var off = normal;
                    off.x = 0;
                    Shader.SetGlobalVector("_HHHullWaveParams", off);
                    var bare = Capture();
                    int count = 0, peak = 0, changed = 0;
                    for (int i = 0; i < on.Length; i += 4)
                    {
                        int delta = Mathf.Abs(on[i + 1] - bare[i + 1]);
                        if (delta > 0) changed++;
                        if (delta >= 5) count++;
                        peak = Mathf.Max(peak, delta);
                    }
                    Debug.Log($"[slow-wake] {tag} params {normal:F3} changed {changed} over4 {count} peak {peak}");
                }
                finally
                {
                    Shader.SetGlobalVector("_HHHullWaveParams", normal);
                    clock.TimeScale = 1;
                    Time.timeScale = 1;
                }
            }
            Assert.IsNotNull(she.Injector);
            Vector2 stern = she.Injector.EmissionStern;
            DisplacedSea.TryGet(out var state);
            var water = GameServices.Environment.WaterLevelAt(clock.TotalSeconds);
            float depth = TidalExposure.WaterDepth(water, GameServices.TidalTerrain.ElevationAt(stern));
            Debug.Log($"[slow-wake] {tag} stern {stern:F2} depth {depth:F2} band {state.ShoreFadeBandMeters:F2}");
            _spawned.Remove(she.Go);
            Object.Destroy(she.Go);

            // Let her foam and waves die away before the next run over the same water.
            Time.captureDeltaTime = 0.5f;
            for (int i = 0; i < Mathf.CeilToInt(SlowSettleSeconds / 0.5f); i++) yield return null;
            Time.captureDeltaTime = 1f / SlowFps;
        }
    }
}
