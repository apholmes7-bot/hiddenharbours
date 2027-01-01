using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The sea as the game publishes it each frame, for tests with no game running: the same trains out of the same
    /// wind, travelled to the clock, and drawn as high.</summary>
    internal static class SeaForSplashes
    {
        private static readonly object Owner = new object();
        private static readonly WaveTrain[] Shifted = new WaveTrain[WaveTrains.MaxTrains];

        /// <summary>The game as it is tuned and shipped: its own sea, its own splashes.</summary>
        public static GameConfig Shipped => UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");

        /// <summary>Takes what stands in the open scenes out of the picture, so that only the test's own things are struck and only
        /// its own sea is read: an earlier test may have left a harbour open. Hand the list back to <see cref="PutBack"/>.</summary>
        public static List<GameObject> ClearTheScenes()
        {
            var hidden = new List<GameObject>();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (GameObject root in scene.GetRootGameObjects())
                    if (root.activeSelf) { root.SetActive(false); hidden.Add(root); }
            }
            return hidden;
        }

        /// <summary>Out of play the frame never ends, and with it every hull that was ever laid on the water stays there.</summary>
        public static void NoHulls() => typeof(HullFootprintRegistry)
            .GetField("s_Frame", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, -1);

        public static void PutBack(List<GameObject> hidden)
        {
            foreach (GameObject root in hidden) if (root != null) root.SetActive(true);
            hidden.Clear();
        }

        public static void Run(Vector2 wind, double seconds)
        {
            WaveTrains trains = WaveMath.TrainsFrom(wind, WeatherModel.SeaState01(wind.magnitude), GameServices.WaveField);
            const double Turn = System.Math.PI * 2.0;
            for (int i = 0; i < trains.Count; i++)
            {
                WaveTrain t = trains[i];
                double phase = t.PhaseOffset - Turn / t.Wavelength * t.PhaseSpeed * seconds;
                Shifted[i] = new WaveTrain(t.Direction, t.Wavelength, t.Amplitude, (float)(phase - System.Math.Floor(phase / Turn) * Turn), GameServices.WaveField.Gravity);
            }
            WaveTrains now = WaveTrains.From(Shifted, trains.Count, trains.CrestSharpening, trains.DominantIndex);
            WaveFieldBridge.PublishGlobals(WaveFieldBridge.Pack(in now));
            WaveFieldBridge.PublishFetchOff();
            var drawn = new DisplacedSeaState(1.5f, 0.5f);
            DisplacedSea.Publish(Owner, in drawn);
        }

        public static void None()
        {
            DisplacedSea.Clear(Owner);
            WaveFieldBridge.PublishGlobals(PackedWaveField.Empty);
        }

        /// <summary>How high the surface stands at a spot over deep water, as it is drawn now.</summary>
        public static float Lift(Vector2 at)
        {
            DisplacedSea.TryGet(out DisplacedSeaState drawn);
            PackedWaveField field = WaveFieldBridge.ReadPublishedField();
            float floor = GameServices.TidalTerrain.ElevationAt(at), level = GameServices.Environment.WaterLevelAt(0.0);
            return ShoreFadeMath.DisplacedHeight(WaveFieldBridge.ShaderTwinSample(at, in field, drawn.FreqScale, GameServices.FetchAt(at)).Height, level - floor, drawn.ShoreFadeBandMeters, drawn.Exaggeration);
        }

        /// <summary>The point under the surface's own lift that is drawn there: how the game lays a hull's outline.</summary>
        public static Vector2 Laid(Vector2 drawn)
        {
            Vector2 at = drawn;
            for (int n = 0; n < 8; n++) at = Vector2.Lerp(at, drawn - Vector2.up * Lift(at), 0.7f);
            return at;
        }

        /// <summary>One thing on screen: a sea that broke, or a loose bit; its box is what is drawn of it.</summary>
        public struct Bit
        {
            public Bounds bounds;
            public Color color;
            public SpriteRenderer Picture;
            public bool Sea;
            public Vector2 Foot;
            public int Strike;
            public float Lift;
        }

        public static List<Bit> Flying(GaleSpray spray)
        {
            var all = Seas(spray);
            foreach (SpriteRenderer r in spray.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.enabled && r.name == "streak") all.Add(new Bit { bounds = r.bounds, color = r.color, Picture = r, Strike = -1 });
            return all;
        }

        public static List<Bit> Seas(GaleSpray spray)
        {
            var all = new List<Bit>();
            for (int i = 0; i < GaleSpray.MostSeas; i++)
                if (spray.SeaAt(i, out Vector2 foot, out Rect box, out int strike, out SpriteRenderer r))
                    all.Add(new Bit { bounds = new Bounds(box.center, box.size), color = r.color, Picture = r, Sea = true, Foot = foot, Strike = strike, Lift = spray.SeaUnder(i) });
            return all;
        }

        /// <summary>How well one follows the other in rank: 1 is in the same order, 0 no order at all.</summary>
        public static double Rank(IList<float> a, IList<float> b)
        {
            double[] Ranks(IList<float> v) => v.Select(x => v.Count(o => o < x) + 0.5 * v.Count(o => o == x)).ToArray();
            double[] p = Ranks(a), q = Ranks(b);
            double pm = p.Average(), qm = q.Average();
            return p.Zip(q, (x, y) => (x - pm) * (y - qm)).Sum() / System.Math.Sqrt(p.Sum(x => (x - pm) * (x - pm)) * q.Sum(y => (y - qm) * (y - qm)));
        }
    }
}
