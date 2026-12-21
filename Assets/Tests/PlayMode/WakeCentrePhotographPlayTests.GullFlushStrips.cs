using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// CAPTURE HARNESS, run by name only: the lobster boat comes at a gull resting on open water, slow and fast,
    /// at the game's own zoom and real game speed (30 fps, a fixed capture step). Frames go to
    /// <c>HH_STRIP_DIR</c> (default <c>Evidence~/gull-flush</c>) as JPEG, every third frame, with a CSV of
    /// the gull's state and her distance to the hull's outline. <c>HH_GULL_PHASE=before</c> runs it with the
    /// flush switched off (<see cref="GullFlushTuning.Enabled"/>), so the before and after are the same shot.
    /// </summary>
    public partial class WakeCentrePhotographPlayTests
    {
        const string StripLobsterHullPath = "Assets/_Project/Data/Boats/LobsterBoat.asset";
        const string StripLobsterVisualPath = "Assets/_Project/Data/Boats/Visuals/LobsterBoatIso.asset";

        /// <summary>The shipped camera's half-height: refResolutionY / (2 x 32 px/m).</summary>
        const float StripGameZoomOrtho = 7.03125f;

        const int StripFps = 30;
        const int StripEvery = 6;

        static string StripDir(string topic)
        {
            string root = System.Environment.GetEnvironmentVariable("HH_STRIP_DIR");
            if (string.IsNullOrEmpty(root)) root = Path.Combine(Application.dataPath, "../Evidence~", topic);
            Directory.CreateDirectory(root);
            return root;
        }

        void SaveJpeg(string dir, string name, byte[] rgba)
        {
            var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgba);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToJPG(92));
            Object.DestroyImmediate(tex);
        }

        [UnityTest, Timeout(3600000), Explicit("capture harness: a boat approaching a resting gull; run by name only")]
        public IEnumerator ZzGullFlushStrips()
        {
            RequireAGraphicsDevice();
            yield return LoadRegion();
            yield return SetHour(ShotHour);
            Assert.IsTrue(TryLegAnchors(2, out var starts, out _), "no open water for the two runs");

            string phases = System.Environment.GetEnvironmentVariable("HH_GULL_PHASE") ?? "before,after";
            var library = Resources.Load<BirdHauntLibrary>(BirdHauntLibrary.ResourcesPath);
            Assert.IsNotNull(library);
            bool was = library.Flush.Enabled;

            GullFlock installed = null;
            foreach (GullFlock f in Resources.FindObjectsOfTypeAll<GullFlock>())
                if (f != null && f.gameObject.name == "GullFlock") installed = f;
            bool installedWas = installed != null && installed.enabled;
            if (installed != null) installed.enabled = false;

            float captureWas = Time.captureDeltaTime;
            try
            {
                foreach (string phase in phases.Split(','))
                {
                    library.Flush.Enabled = phase != "before";
                    yield return GullApproach(1f, starts[0], phase);
                    yield return GullApproach(6f, starts[1], phase);
                }
            }
            finally
            {
                library.Flush.Enabled = was;
                if (installed != null) installed.enabled = installedWas;
                Time.captureDeltaTime = captureWas;
            }
        }

        IEnumerator GullApproach(float speed, Vector2 anchor, string phase)
        {
            string dir = StripDir("gull-flush");
            string tag = $"{phase}-{speed.ToString("0.#", CultureInfo.InvariantCulture)}ms";
            var hull = LoadAsset<BoatHullDef>(StripLobsterHullPath);
            var visual = LoadAsset<BoatVisualDef>(StripLobsterVisualPath);

            Vector2 spot = anchor;
            double lead = GullFlush.LeadMetres(GullFlushTuning.Default, speed, hull.LengthMeters);
            float runIn = (float)(lead + hull.LengthMeters * 0.5 + 3.0);
            Vector2 start = spot - Vector2.right * runIn;
            Spawned she = Spawn("gull-" + tag, hull, visual, false, new Leg("east", 90f, 0f), start);
            she.Boat.enabled = false;
            she.Rb.simulated = false;

            var flock = new GameObject("ZzStripFlock").AddComponent<GullFlock>();
            _spawned.Add(flock.gameObject);
            flock.enabled = false;
            flock.PinFixtureHaunt(spot, new Vector2(6f, 4f), 3);
            const double tickMs = 1000.0 / StripFps;
            for (int i = 0; i < 90; i++) flock.Tick(tickMs);
            int bird = -1;
            for (int i = 0; i < flock.BirdCount && bird < 0; i++)
            {
                SeagullSimBird b = flock.BirdState(i);
                if (b.FlockBound && b.IntentState < 0 && b.AltitudeMetres >= 1.0 &&
                    flock.Behaviour.SurfaceOf(b.State) == SeagullSurface.None) bird = i;
            }
            Assert.GreaterOrEqual(bird, 0, "no gull aloft to put on the water");
            Assert.IsTrue(flock.CommandLanding(bird, spot, flock.Behaviour.IndexOf(SeagullStates.Splash), 0.75));
            for (int i = 0; i < 3600 && flock.Behaviour.IdOf(flock.BirdState(bird).State) != SeagullStates.Float; i++)
                flock.Tick(tickMs);
            Assert.AreEqual(SeagullStates.Float, flock.Behaviour.IdOf(flock.BirdState(bird).State),
                "the gull never settled on the water");

            // The game's own camera at the game's own zoom, framed on the gull's spot a little ahead of her.
            yield return FrameOn(she.Go.transform, new Bounds(spot - Vector2.right * 4f,
                new Vector3(2f * StripGameZoomOrtho, 2f * StripGameZoomOrtho, 0f)));
            if (GameServices.Clock != null) GameServices.Clock.TimeScale = 1f;   // the world runs as in the game

            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / StripFps;
            var csv = new StringBuilder("frame,seconds,state,altitude,x,y,distanceToHull,bowToSpot\n");
            int frames = Mathf.CeilToInt((runIn - hull.LengthMeters * 0.5f + 4f) / speed * StripFps);
            int shot = 0;
            for (int frame = 0; frame < frames; frame++)
            {
                she.Rb.linearVelocity = Vector2.right * speed;
                she.Go.transform.position += (Vector3)(Vector2.right * speed / StripFps);
                flock.Tick(tickMs);
                yield return null;

                SeagullSimBird b = flock.BirdState(bird);
                HullFootprint f = HullFootprint.FromBowDirection(she.Go.transform.position, she.Go.transform.up,
                                                                 hull.LengthMeters, HullPresence.HalfBeamOf(hull, visual));
                float bowToSpot = spot.x - f.BowPoint.x;
                csv.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1:F3},{2},{3:F3},{4:F2},{5:F2},{6:F2},{7:F2}",
                    frame, frame / (float)StripFps, flock.Behaviour.IdOf(b.State), b.AltitudeMetres, b.X, b.Y,
                    f.DistanceTo(new Vector2((float)b.X, (float)b.Y)), bowToSpot));
                if (frame % StripEvery != 0) continue;
                SaveJpeg(dir, $"{tag}-{shot++:D4}.jpg", Capture());
            }
            File.WriteAllText(Path.Combine(dir, $"{tag}.csv"), csv.ToString());
            Time.captureDeltaTime = 0f;
            _spawned.Remove(she.Go);
            Object.Destroy(she.Go);
            _spawned.Remove(flock.gameObject);
            Object.Destroy(flock.gameObject);
            yield return null;
        }
    }
}
