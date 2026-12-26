using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// The soft background worked into a kept picture, on the picture's own pixels. The subject's share of each
    /// pixel keeps its colour; the rest takes the soft colour, which is made from the background alone, so none of
    /// the subject's light runs out into it. Plain arithmetic: the same picture on every machine.
    /// </summary>
    public static class PhotoSoftBackground
    {
        /// <summary>
        /// Average <paramref name="source"/> down to <paramref name="into"/> as
        /// <see cref="PhotoThumbnail.Average"/> does, with everything but the subject soft. The source's alpha
        /// says how much of a pixel is in focus (0 to 255). <paramref name="amount"/> 0 is the plain picture;
        /// <paramref name="calm"/> is <see cref="PhotoFocus.Calm"/> at the press.
        /// False, with nothing written, when the sizes do not fit.
        /// </summary>
        public static bool Average(PhotoSoftBackgroundDef def, float amount, Vector3 calm, float pixelsPerMetre,
                                   Color32[] source, int sourceWidth, int sourceHeight,
                                   Color32[] into, int width, int height)
        {
            if (def == null || !def.IsOn || amount <= 0f)
                return PhotoThumbnail.Average(source, sourceWidth, sourceHeight, into, width, height);
            if (source == null || into == null || width < 1 || height < 1 || sourceWidth < 1 || sourceHeight < 1
                || source.Length < sourceWidth * sourceHeight || into.Length < width * height) return false;

            // What each pixel holds of the background and of the subject, by the area it covers.
            var ground = new Vector4[width * height];
            var animal = new Vector4[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int left = x * sourceWidth, right = left + sourceWidth, low = y * sourceHeight, high = low + sourceHeight;
                    Vector4 g = default, a = default;
                    for (int sy = low / height; sy * height < high; sy++)
                    {
                        float tall = Math.Min(high, (sy + 1) * height) - Math.Max(low, sy * height);
                        for (int sx = left / width; sx * width < right; sx++)
                        {
                            float area = tall * (Math.Min(right, (sx + 1) * width) - Math.Max(left, sx * width));
                            Color32 c = source[sy * sourceWidth + sx];
                            float mine = area * c.a / 255f, rest = area - mine;
                            a += new Vector4(c.r * mine, c.g * mine, c.b * mine, mine);
                            g += new Vector4(c.r * rest, c.g * rest, c.b * rest, rest);
                        }
                    }
                    ground[y * width + x] = g;
                    animal[y * width + x] = a;
                }

            float all = (float)sourceWidth * sourceHeight, on = Mathf.Clamp01(amount);
            Vector4[] soft = Blur(ground, width, height, def.Spread(pixelsPerMetre));
            float lighter = Mathf.Lerp(1f, calm.z, on);
            float apart = Apart(def, animal, soft, all, lighter, calm.y) * on;
            for (int i = 0; i < ground.Length; i++)
            {
                Vector3 colour = (Vector3)animal[i] * lighter;
                if (ground[i].w > 0f)
                {
                    Vector3 sharp = (Vector3)ground[i] / ground[i].w;
                    float open = soft[i].w / all;
                    Vector3 c = open > 0.0001f
                        ? Vector3.Lerp(sharp, (Vector3)soft[i] / soft[i].w, def.SoftnessWhere(open))
                        : sharp;
                    float grey = Light(c);
                    c = (new Vector3(grey, grey, grey) * (1f - calm.x) + c * calm.x) * calm.y;
                    c = Stepped(Moved(c, apart), def.LightSteps);
                    colour += Vector3.Lerp(sharp, c, on) * ground[i].w;
                }
                into[i] = new Color32(Byte(colour.x / all), Byte(colour.y / all), Byte(colour.z / all), 255);
            }
            return true;
        }

        /// <summary>
        /// How much lighter the whole ground is to be, 0 to 1, when much of the animal is as dark as what lies behind
        /// it: the fewest flat steps that leave least of it lost. The same for every pixel of the ground, so nothing is
        /// drawn round the animal.
        /// </summary>
        static float Apart(PhotoSoftBackgroundDef def, Vector4[] animal, Vector4[] soft, float all, float lighter, float kept)
        {
            int most = def.ApartStep > 0f ? def.ApartMostSteps : 0;
            if (most < 1) return 0f;
            var lost = new int[most + 1];
            int whole = 0;
            for (int i = 0; i < animal.Length; i++)
            {
                if (animal[i].w < all * 0.5f || soft[i].w < all * 0.0001f) continue;
                whole++;
                float mine = Mathf.Min(1f, Light((Vector3)animal[i] / animal[i].w) * lighter / 255f);
                float behind = Light((Vector3)soft[i] / soft[i].w) * kept / 255f;
                for (int k = 0; k <= most; k++)
                    if (Mathf.Abs(mine - Mathf.Clamp01(behind + k * def.ApartStep)) < def.LostWithin) lost[k]++;
            }
            if (whole == 0 || lost[0] < def.LostShare * whole) return 0f;
            int best = 0;
            float least = lost[0];
            for (int k = 1; k <= most; k++)
            {
                float left = lost[k] + k * def.ApartCosts * whole;
                if (left >= least) continue;
                least = left;
                best = k;
            }
            return best * def.ApartStep;
        }

        /// <summary>The colour so much lighter, its tint kept.</summary>
        static Vector3 Moved(Vector3 c, float by)
        {
            float light = Light(c);
            if (by == 0f || light < 1f) return c;
            return c * (Mathf.Clamp(light + by * 255f, 4f, 250f) / light);
        }

        static byte Byte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255);

        static float Light(Vector3 c) => c.x * 0.299f + c.y * 0.587f + c.z * 0.114f;

        /// <summary>The colour at the nearest step of light, so a soft ground lies in flat patches, as the nearest
        /// one the kept picture can hold (PhotoThumbnail). Its tint counts more than its light: cut off channel by
        /// channel, dark rock would come out of the album green and an even sea in patches.</summary>
        static Vector3 Stepped(Vector3 c, int steps)
        {
            float light = Light(c) / 255f;
            if (steps < 1 || light < 0.004f) return c;
            float flat = Mathf.Min(steps - 0.5f, Mathf.Floor(light * steps) + 0.5f) / steps * 255f;
            return Keepable(c * (flat / (light * 255f)));
        }

        const float TintCounts = 9f;

        /// <summary>The colour of the kept picture nearest to <paramref name="c"/>.</summary>
        static Vector3 Keepable(Vector3 c)
        {
            float light = Light(c);
            int r0 = Mathf.RoundToInt(c.x * 31f / 255f), g0 = Mathf.RoundToInt(c.y * 63f / 255f), b0 = Mathf.RoundToInt(c.z * 31f / 255f);
            Vector3 best = c;
            float least = float.MaxValue;
            for (int r = Math.Max(0, r0 - 1); r <= Math.Min(31, r0 + 1); r++)
                for (int g = Math.Max(0, g0 - 1); g <= Math.Min(63, g0 + 1); g++)
                    for (int b = Math.Max(0, b0 - 1); b <= Math.Min(31, b0 + 1); b++)
                    {
                        var at = new Vector3((r << 3) | (r >> 2), (g << 2) | (g >> 4), (b << 3) | (b >> 2));
                        float off = Light(at) - light;
                        float x = at.x - c.x - off, y = at.y - c.y - off, z = at.z - c.z - off;
                        float far = off * off + TintCounts * (x * x + y * y + z * z);
                        if (far >= least) continue;
                        least = far;
                        best = at;
                    }
            return best;
        }
        /// <summary>A smooth mean of the ground round each pixel, as shares of a whole pixel.</summary>
        static Vector4[] Blur(Vector4[] from, int w, int h, float spread)
        {
            int reach = PhotoSoftBackgroundDef.Reach(spread);
            var weights = new float[reach + 1];
            for (int i = 0; i <= reach; i++) weights[i] = Mathf.Exp(-i * i / (2f * spread * spread));
            var across = new Vector4[from.Length];
            var both = new Vector4[from.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float sum = 0f;
                    Vector4 v = default;
                    for (int d = Math.Max(-reach, -x); d <= reach && x + d < w; d++)
                    {
                        v += from[y * w + x + d] * weights[Math.Abs(d)];
                        sum += weights[Math.Abs(d)];
                    }
                    across[y * w + x] = v / sum;
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float sum = 0f;
                    Vector4 v = default;
                    for (int d = Math.Max(-reach, -y); d <= reach && y + d < h; d++)
                    {
                        v += across[(y + d) * w + x] * weights[Math.Abs(d)];
                        sum += weights[Math.Abs(d)];
                    }
                    both[y * w + x] = v / sum;
                }
            return both;
        }
    }
}