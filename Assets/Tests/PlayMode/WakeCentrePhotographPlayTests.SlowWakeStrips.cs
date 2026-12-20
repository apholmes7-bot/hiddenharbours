using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// CAPTURE HARNESS, run by name only: the lobster boat along the wharf at harbour speeds (0.5, 1 and 2 m/s)
    /// and slowing from 2 m/s to a stop, by day and at dusk, through the game's own camera at the game's own
    /// zoom, followed as the game follows her, at real game speed (30 fps, a fixed capture step). Every sixth
    /// frame is written as a JPEG to <c>HH_STRIP_DIR</c> (default <c>Evidence~/slow-wake</c>).
    /// <c>HH_WAKE_SLOW_PHASE</c> (default "before,after") names the arms: "before" zeroes the harbour-speed dials
    /// (<see cref="HullWaveSettings.MotorVSlowCrestMetres"/>, <see cref="HullWaveSettings.MotorVSlowTrail"/>),
    /// which is exactly the wake as it shipped before them, so the arms are the same shot.
    /// </summary>
    public partial class WakeCentrePhotographPlayTests
    {
        const string SlowLobsterHullPath = "Assets/_Project/Data/Boats/LobsterBoat.asset";
        const string SlowLobsterVisualPath = "Assets/_Project/Data/Boats/Visuals/LobsterBoatIso.asset";
        const float SlowGameZoomOrtho = 7.03125f;
        const int SlowFps = 30;
        const int SlowEvery = 6;
        const float SlowWharfStandOffMetres = 6f;
        const float SlowSettleSeconds = 40f;
        const float SlowWharfMaxMetres = 150f;
        const float SlowWharfPieceMetres = 8f;
        const float SlowWharfRunInMetres = 18f;
        const float SlowLookAsternMetres = 2.5f;

        [UnityTest, Timeout(7200000), Explicit("capture harness: the lobster boat's wake at harbour speeds; run by name only")]
        public IEnumerator ZzSlowWakeStrips()
        {
            RequireAGraphicsDevice();
            yield return LoadRegion();

            bool wharf = TryWharfRun(out Vector2 runStart, out Vector2 runDir, out string where);
            if (!wharf)
            {
                Assert.IsTrue(TryLegAnchors(1, out var starts, out _), "no wharf and no open water");
                runStart = starts[0] - Vector2.right * 14f;
                runDir = Vector2.right;
                where = "open water (no wharf found)";
            }
            Debug.Log($"[slow-wake] run start {runStart} dir {runDir} along {where}");

            string root = System.Environment.GetEnvironmentVariable("HH_STRIP_DIR");
            if (string.IsNullOrEmpty(root)) root = Path.Combine(Application.dataPath, "../Evidence~/slow-wake");
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, "where.txt"),
                $"start {runStart.x:F1},{runStart.y:F1} dir {runDir.x:F3},{runDir.y:F3} along {where}\n");

            string phases = System.Environment.GetEnvironmentVariable("HH_WAKE_SLOW_PHASE") ?? "before,after";
            string hours = System.Environment.GetEnvironmentVariable("HH_WAKE_SLOW_HOURS") ?? "11,21.4";
            float captureWas = Time.captureDeltaTime;
            try
            {
                foreach (string h in hours.Split(','))
                {
                    float hour = float.Parse(h, CultureInfo.InvariantCulture);
                    string when = hour < 18f ? "day" : "dusk";
                    foreach (string phase in phases.Split(','))
                    {
                        RestoreHullWaves();
                        if (phase == "before")
                            EditHullWaves((ref HullWaveSettings w) => { w.MotorVSlowCrestMetres = 0f; w.MotorVSlowTrail = 0f; });
                        if (GameServices.Clock != null) GameServices.Clock.IsHeld = false;
                        yield return SetHour(hour);
                        string runs = System.Environment.GetEnvironmentVariable("HH_WAKE_SLOW_RUNS") ?? "0.5,1,2,stop";
                        foreach (string run in runs.Split(','))
                        {
                            if (run == "stop")
                            {
                                // 5 s at 2 m/s, slowing evenly to a stop over 8 s, then 6 s lying still.
                                yield return SlowRun(root, $"{phase}-{when}-stopping", runStart, runDir,
                                    t => t < 5f ? 2f : Mathf.Max(0f, 2f - (t - 5f) * 0.25f), 19f);
                                continue;
                            }
                            float v = float.Parse(run, CultureInfo.InvariantCulture);
                            yield return SlowRun(root, $"{phase}-{when}-{run}ms", runStart, runDir, _ => v, 14f);
                        }
                    }
                }
            }
            finally
            {
                RestoreHullWaves();
                if (GameServices.Clock != null) GameServices.Clock.IsHeld = false;
                Time.captureDeltaTime = captureWas;
            }
        }

        /// <summary>A line along the region's wharf face, out on the water beside it, from one end. The face is
        /// found from the small pieces hung on it (fenders, ladders: the object named for the wharf's water
        /// side), and the land from the object named for its land side. False if either is missing.</summary>
        static bool TryWharfRun(out Vector2 start, out Vector2 dir, out string where)
        {
            start = Vector2.zero; dir = Vector2.right; where = null;
            if (!TryNamedBounds("wharfwaterside", SlowWharfPieceMetres, out Bounds face, out string faceName)) return false;
            if (!TryNamedBounds("wharflandside", SlowWharfMaxMetres, out Bounds land, out _)) return false;
            bool alongX = face.size.x >= face.size.y;
            dir = alongX ? Vector2.right : Vector2.up;
            Vector2 across = alongX ? Vector2.up : Vector2.right;
            float halfAcross = alongX ? face.extents.y : face.extents.x;
            float halfAlong = alongX ? face.extents.x : face.extents.y;
            Vector2 c = face.center;
            float outward = Vector2.Dot(c - (Vector2)land.center, across) >= 0f ? 1f : -1f;
            Vector2 line = c + across * outward * (halfAcross + SlowWharfStandOffMetres);
            start = line - dir * (halfAlong - SlowWharfRunInMetres);
            where = $"{faceName} (face {face.size.x:F0} x {face.size.y:F0} m), {SlowWharfStandOffMetres} m out from its fenders";
            return true;
        }

        static bool TryNamedBounds(string nameKey, float maxPiece, out Bounds bounds, out string name)
        {
            bounds = default; name = null;
            bool any = false;
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (GameObject rootGo in scene.GetRootGameObjects())
                foreach (Transform t in rootGo.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf(nameKey, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                    foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
                    {
                        Vector3 sz = r.bounds.size;
                        if (sz.x <= 0f || sz.y <= 0f || sz.x > maxPiece || sz.y > maxPiece) continue;
                        if (!any) { bounds = r.bounds; any = true; name = t.name; } else bounds.Encapsulate(r.bounds);
                    }
                    if (any) return true;
                }
            }
            return false;
        }

        IEnumerator SlowRun(string root, string tag, Vector2 start, Vector2 dir, System.Func<float, float> speedAt,
                            float seconds)
        {
            var hull = LoadAsset<BoatHullDef>(SlowLobsterHullPath);
            var visual = LoadAsset<BoatVisualDef>(SlowLobsterVisualPath);
            float heading = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            Spawned she = Spawn("slow-" + tag, hull, visual, false, new Leg("along", heading, 0f), start);
            she.Boat.enabled = false;
            she.Rb.simulated = false;

            // Followed as the game follows her, held a little astern of her middle so her bow is still in the
            // frame and as much of the water behind her as the game's zoom allows.
            Vector2 Look() => (Vector2)she.Go.transform.position - dir * SlowLookAsternMetres;
            yield return FrameOn(she.Go.transform, new Bounds(Look(),
                new Vector3(2f * SlowGameZoomOrtho, 2f * SlowGameZoomOrtho, 0f)));
            // The sea flows at the game's pace while the hour is held where SetHour put it.
            if (GameServices.Clock != null) { GameServices.Clock.IsHeld = true; GameServices.Clock.TimeScale = 1f; }

            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / SlowFps;
            var csv = new StringBuilder("frame,seconds,speed,hersources,fieldsources,herstrongest,flow,livepeak,arms,uploaded\n");
            int frames = Mathf.CeilToInt(seconds * SlowFps);
            int shot = 0;
            for (int frame = 0; frame < frames; frame++)
            {
                float t = frame / (float)SlowFps;
                float v = speedAt(t);
                she.Rb.linearVelocity = dir * v;
                she.Go.transform.position += (Vector3)(dir * v / SlowFps);
                Vector2 look = Look();
                _cam.transform.position = new Vector3(look.x, look.y, _cam.transform.position.z);
                yield return null;
                int owner = HullWaves.OwnerOf(she.Go);
                HullWaveField field = HullWaves.Field;
                double flow = GameServices.Clock?.FlowSeconds ?? Time.timeAsDouble;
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
                csv.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0},{1:F3},{2:F3},{3},{4},{5:F4},{6:F3},{7:F4},{8},{9}", frame, t, v,
                    hers, field?.Count ?? -1, strongest, flow, livePeak, arms, Shader.GetGlobalVector("_HHHullWaveParams").x));
                if ((frame + 1) % SlowEvery != 0) continue;
                byte[] rgba = Capture();
                var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                tex.LoadRawTextureData(rgba);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(root, $"{tag}-{shot++:D4}.jpg"), tex.EncodeToJPG(92));
                Object.DestroyImmediate(tex);
            }
            File.WriteAllText(Path.Combine(root, $"{tag}.csv"), csv.ToString());
            _spawned.Remove(she.Go);
            Object.Destroy(she.Go);

            // Let her foam and waves die away before the next run over the same water.
            Time.captureDeltaTime = 0.5f;
            for (int i = 0; i < Mathf.CeilToInt(SlowSettleSeconds / 0.5f); i++) yield return null;
            Time.captureDeltaTime = 0f;
        }
    }
}
