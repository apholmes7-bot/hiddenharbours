using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>The splashes' own copy of the drawn sea: the straight waves everyone shares far out, and near land the waves the
    /// shader turns along the beach. (On the card itself: TheSplashesReadTheSea_ThatTheShaderDraws.)</summary>
    public class SplashSeaTests
    {
        private Texture2D _beach;
        private const float Reach = 40f, Bend = 0.75f;
        private static readonly Rect World = new Rect(-64f, -64f, 128f, 128f);

        [SetUp]
        public void ABeachToTheNorth()
        {
            // Land lies north of y = 10: metres off it, and the way off it, as WaterSurface feeds them.
            _beach = new Texture2D(64, 64, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++) _beach.SetPixel(x, y, new Color(10f - (World.yMin + (y + 0.5f) * 2f), 0f, -1f, 0f));
            _beach.Apply(false, false);
            SplashSea.Bind(_beach, World, Bend, Reach);
        }

        [TearDown]
        public void Clear() { SplashSea.Bind(null, default, 0f, 40f); Object.DestroyImmediate(_beach); }

        private static PackedWaveField Sea(int seed)
        {
            WaveTrains trains = WaveMath.TrainsFrom(new Vector2(3f + seed, 9f - 2f * seed), 0.6f, WaveFieldSettings.Default);
            return WaveFieldBridge.Pack(in trains);
        }

        [Test]
        public void FarOut_ItIsTheSeaTheBoatsRide([Values(0, 1, 2)] int seed)
        {
            PackedWaveField field = Sea(seed);
            var fetch = new WaveFetchSample(0.6f, WaveFetchSettings.Default);
            SplashSea.Shares shares = SplashSea.SharesOf(fetch, in field);
            for (int i = 0; i < 200; i++)
            {
                var at = new Vector2(i * 0.61f - 60f, -32f - i * 0.15f);
                SplashSea.Shore shore = SplashSea.ShoreAt(at);
                Assert.AreEqual(0f, shore.Turned, 1e-4f);
                WaveSample straight = WaveFieldBridge.ShaderTwinSample(at, in field, 2.8f, fetch);
                Assert.AreEqual(straight.Height, SplashSea.Height(at, in field, 2.8f, in shares, in shore, out Vector2 slope), 2e-3f);
                Assert.Less((straight.Slope - slope).magnitude, 5e-3f);
            }
        }

        [Test]
        public void NearTheBeach_TheTurnedPartRunsInAlongIt([Values(0, 1, 2)] int seed)
        {
            PackedWaveField field = Sea(seed);
            SplashSea.Shares all = SplashSea.Shares.All;
            float most = 0f;
            for (int i = 0; i < 200; i++)
            {
                var at = new Vector2(i * 0.23f - 20f, 9f - i * 0.17f);
                float metres = 10f - at.y, t = Mathf.Clamp01(metres / Reach), turned = Bend * (1f - t * t * (3f - 2f * t)), straight = 0f, along = 0f;
                for (int k = 0; k < field.Count; k++)
                {
                    Vector4 train = field.Train(k);
                    float Shape(float theta) => train.w * (2f * Mathf.Pow((Mathf.Sin(theta) + 1f) * 0.5f, Mathf.Max(1f, field.CrestSharpening)) - 1f);
                    straight += Shape(train.z * Vector2.Dot(new Vector2(train.x, train.y), at) + field.Phase(k));
                    along += Shape(field.Phase(k) - train.z * metres);
                }
                SplashSea.Shore shore = SplashSea.ShoreAt(at);
                Assert.AreEqual(metres, shore.Metres, 0.02f);
                float h = SplashSea.Height(at, in field, 1f, in all, in shore, out Vector2 slope);
                Assert.AreEqual(straight * (1f - turned) + along * turned, h, 0.01f);
                most = Mathf.Max(most, Mathf.Abs(h - straight));
                // Its slope is that of the surface: how it lies along the beach comes from the straight part alone.
                float east = (SplashSea.Height(at + Vector2.right * 0.02f, in field, 1f, in all, in shore, out _) - SplashSea.Height(at - Vector2.right * 0.02f, in field, 1f, in all, in shore, out _)) / 0.04f;
                Assert.AreEqual(east, slope.x, 0.01f);
            }
            Assert.Greater(most, 0.05f, "the turn makes no difference here: nothing is tested");
        }

        [Test]
        public void OffTheMapOfTheShore_NothingTurns()
        {
            Assert.AreEqual(0f, SplashSea.ShoreAt(new Vector2(200f, 0f)).Turned);
            SplashSea.Bind(null, default, 0f, 40f);
            Assert.AreEqual(0f, SplashSea.ShoreAt(new Vector2(0f, 8f)).Turned);
        }
    }
}