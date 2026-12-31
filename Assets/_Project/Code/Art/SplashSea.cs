using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The surface of the sea as the water shader lifts it, for what breaks on it.</b> The same sum of waves as
    /// <see cref="WaveFieldBridge.ShaderTwinSample(Vector2, in PackedWaveField)"/>, and with it what only the drawing knows:
    /// near land the waves turn to run in along the beach (ShoreWaveTurn and the turned half of WaveFieldSample in
    /// HiddenHarboursWater.shader; change them together). The field they turn by is read where the surface that is drawn
    /// has bound it, never worked out again.
    ///
    /// <para>Only the splashes read it. A boat rides the straight sum as she always has. A picture only.</para>
    /// </summary>
    public static class SplashSea
    {
        /// <summary>How the waves lie to the shore at one spot: how far off it, which way is off, and how much of each wave
        /// has turned. It changes only with the region.</summary>
        public struct Shore
        {
            public float Metres, Turned;
            public Vector2 Offshore;
        }

        /// <summary>What is left of each wave in the shelter of a spot.</summary>
        public struct Shares
        {
            public Vector4 Low, High;
            public static Shares All => new Shares { Low = Vector4.one, High = Vector4.one };
        }

        private static readonly int IdTex = Shader.PropertyToID("_ShoreWaveTex"), IdOn = Shader.PropertyToID("_ShoreWaveOn"),
            IdBend = Shader.PropertyToID("_ShoreWaveBend"), IdReach = Shader.PropertyToID("_ShoreWaveReach"),
            IdMin = Shader.PropertyToID("_HeightWorldMin"), IdSize = Shader.PropertyToID("_HeightWorldSize");

        private static MaterialPropertyBlock s_Block;
        private static WaterSurface s_Surface;
        private static Renderer s_Drawn;
        private static Texture2D s_Field;
        private static Vector2 s_Min, s_Size;
        private static float s_Bend, s_Reach = 40f;
        private static bool s_Held;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() { s_Surface = null; s_Drawn = null; s_Field = null; s_Held = false; s_Bend = 0f; }

        /// <summary>How far out the waves begin to turn; 0 where none do.</summary>
        public static float Reach => s_Field != null ? s_Reach : 0f;

        /// <summary>The field to turn by, instead of the drawn surface's own (tests). Null: the surface's own again.</summary>
        public static void Bind(Texture2D field, Rect world, float bend, float reach)
        {
            s_Held = field != null;
            s_Field = field;
            s_Min = world.min;
            s_Size = world.size;
            s_Bend = bend;
            s_Reach = reach;
        }

        /// <summary>Looks at what the drawn surface has bound now. True when it is another field than before: what was known of
        /// a spot no longer holds.</summary>
        public static bool Follow()
        {
            if (s_Held) return false;
            Texture2D was = s_Field;
            float bent = s_Bend, reached = s_Reach;
            if (s_Surface == null || !s_Surface.isActiveAndEnabled)
            {
                s_Surface = Object.FindAnyObjectByType<WaterSurface>();
                s_Drawn = s_Surface != null ? s_Surface.GetComponent<Renderer>() : null;
            }
            s_Field = null;
            if (s_Drawn != null)
            {
                s_Block ??= new MaterialPropertyBlock();
                s_Drawn.GetPropertyBlock(s_Block);
                Material material = s_Drawn.sharedMaterial;
                if (s_Block.HasFloat(IdOn) && s_Block.GetFloat(IdOn) > 0f && s_Block.GetTexture(IdTex) is Texture2D field && field.isReadable && field.format == TextureFormat.RGBAHalf)
                {
                    s_Field = field;
                    s_Min = Of(IdMin, material);
                    s_Size = Of(IdSize, material);
                    s_Bend = One(IdBend, material);
                    s_Reach = One(IdReach, material);
                }
            }
            return !ReferenceEquals(was, s_Field) || Mathf.Abs(bent - s_Bend) > 0.02f || Mathf.Abs(reached - s_Reach) > 1f;
        }

        private static Vector2 Of(int id, Material material) => s_Block.HasVector(id) ? s_Block.GetVector(id) : material != null && material.HasProperty(id) ? material.GetVector(id) : Vector4.zero;
        private static float One(int id, Material material) => s_Block.HasFloat(id) ? s_Block.GetFloat(id) : material != null && material.HasProperty(id) ? material.GetFloat(id) : 0f;

        /// <summary>ShoreWaveTurn: read between four points of the field, as the card reads it.</summary>
        public static Shore ShoreAt(Vector2 at)
        {
            var none = new Shore { Metres = float.MaxValue };
            if (s_Field == null || s_Bend <= 0f) return none;
            float u = (at.x - s_Min.x) / Mathf.Max(s_Size.x, 1e-3f), v = (at.y - s_Min.y) / Mathf.Max(s_Size.y, 1e-3f);
            if (u < 0f || v < 0f || u > 1f || v > 1f) return none;
            int wide = s_Field.width, high = s_Field.height;
            float x = Mathf.Clamp(u * wide - 0.5f, 0f, wide - 1f), y = Mathf.Clamp(v * high - 0.5f, 0f, high - 1f);
            int x0 = (int)x, y0 = (int)y, x1 = Mathf.Min(x0 + 1, wide - 1), y1 = Mathf.Min(y0 + 1, high - 1);
            Unity.Collections.NativeArray<ushort> field = s_Field.GetPixelData<ushort>(0);
            float One4(int c)
            {
                float H(int px, int py) => Mathf.HalfToFloat(field[(py * wide + px) * 4 + c]);
                return Mathf.Lerp(Mathf.Lerp(H(x0, y0), H(x1, y0), x - x0), Mathf.Lerp(H(x0, y1), H(x1, y1), x - x0), y - y0);
            }
            var shore = new Shore { Metres = One4(0) };
            float t = Mathf.Clamp01(shore.Metres / Mathf.Max(s_Reach, 1e-3f));
            shore.Turned = Mathf.Clamp01(s_Bend) * (1f - t * t * (3f - 2f * t));
            if (shore.Turned > 0f) shore.Offshore = new Vector2(One4(1), One4(2));
            return shore;
        }

        public static Shares SharesOf(in WaveFetchSample fetch, in PackedWaveField field)
        {
            Shares all = Shares.All;
            float uniform = Mathf.Min(1f, fetch.Uniform);
            for (int i = 0; i < PackedWaveField.MaxTrains; i++)
            {
                float k = field.Train(i).z, share = uniform * (fetch.Spectral && k > 0f ? fetch.ForTrain(i, 2f * Mathf.PI / k) : 1f);
                if (i < 4) all.Low[i] = share; else all.High[i - 4] = share;
            }
            return all;
        }

        /// <summary>WaveFieldSample: the height before it is exaggerated and before the shallows take it down.</summary>
        public static float Height(Vector2 at, in PackedWaveField field, float freqScale, in Shares shares, in Shore shore, out Vector2 slope)
        {
            float height = 0f, p = Mathf.Max(field.CrestSharpening, 1f), straight = 1f - shore.Turned, fs = Mathf.Max(freqScale, 1e-3f);
            slope = Vector2.zero;
            int count = Mathf.Min(field.Count, PackedWaveField.MaxTrains);
            for (int i = 0; i < count; i++)
            {
                Vector4 train = field.Train(i);
                float amplitude = train.w * (i < 4 ? shares.Low[i] : shares.High[i - 4]);
                if (amplitude <= 0f) continue;
                float k = train.z * fs, phase = field.Phase(i);
                if (straight > 0f)
                {
                    float theta = k * (train.x * at.x + train.y * at.y) + phase;
                    float s = Mathf.Max((Mathf.Sin(theta) + 1f) * 0.5f, 1e-6f), shaped = Mathf.Pow(s, p);
                    height += amplitude * straight * (2f * shaped - 1f);
                    slope += amplitude * straight * p * shaped / s * Mathf.Cos(theta) * k * new Vector2(train.x, train.y);
                }
                if (shore.Turned > 0f)
                {
                    float theta = phase - k * shore.Metres;
                    float s = Mathf.Max((Mathf.Sin(theta) + 1f) * 0.5f, 1e-6f), shaped = Mathf.Pow(s, p);
                    height += amplitude * shore.Turned * (2f * shaped - 1f);
                    slope -= amplitude * shore.Turned * p * shaped / s * Mathf.Cos(theta) * k * shore.Offshore;
                }
            }
            return height;
        }
    }
}