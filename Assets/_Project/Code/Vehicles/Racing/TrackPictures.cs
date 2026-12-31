using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>Plain pictures for a track, drawn once on the game's own pixel grid until somebody draws proper ones: straw
    /// bales, stakes with a board, earth mounds and the shade under a machine in the air.</summary>
    internal static class TrackPictures
    {
        public const int PixelsPerMetre = 32;
        public const float RisePerMetre = 0.766f;       // the camera's 40 degrees: how much of a height is seen
        private const float DepthPerMetre = 0.643f;

        private static float Grain(int x, int y)
        {
            uint n = (uint)(x * 374761393 + y * 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 1023) / 1023f;
        }

        /// <summary>A block lying along <paramref name="along"/> (its length is kept, so blocks laid end to end meet), pivot at its
        /// middle on the ground.</summary>
        private static void Block(Color32[] ink, int w, int h, Vector2 pivot, Vector2 middle, Vector2 along, float length, float width,
            float from, float to, Color top, Color side, bool straw)
        {
            Vector2 across = new Vector2(-along.y, along.x);
            across.y *= DepthPerMetre;
            float det = along.x * across.y - along.y * across.x;
            if (Mathf.Abs(det) < 1e-3f) return;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / PixelsPerMetre, (y + 0.5f) / PixelsPerMetre) - pivot - middle;
                    int face = 0;
                    float seenAlong = 0f;
                    // From the camera side up: the first level at which this pixel lies over the block is what is seen.
                    for (float z = to; z >= from - 1e-4f; z -= 0.5f / PixelsPerMetre)
                    {
                        Vector2 q = new Vector2(p.x, p.y - z * RisePerMetre);
                        float a = (q.x * across.y - q.y * across.x) / det, b = (along.x * q.y - along.y * q.x) / det;
                        if (Mathf.Abs(a) > length * 0.5f || Mathf.Abs(b) > width * 0.5f) continue;
                        face = z > to - 1e-4f ? 1 : 2;
                        seenAlong = a;
                        break;
                    }
                    if (face == 0) continue;
                    Color c = face == 1 ? top : side;
                    float light = 1f;
                    if (straw)
                    {
                        light = Grain(x, y / 2) < 0.3f ? 0.86f : 1f;
                        if (Mathf.Abs(Mathf.Abs(seenAlong) - length * 0.24f) < 0.6f / PixelsPerMetre) light = 0.62f;   // the twine
                        if (Mathf.Abs(seenAlong) > length * 0.5f - 0.7f / PixelsPerMetre) light *= 0.8f;
                    }
                    ink[y * w + x] = new Color(c.r * light, c.g * light, c.b * light, 1f);
                }
        }

        public static Sprite Bale(float degrees, float length, float width, float height, Color top, Color side)
        {
            Vector2 along = Along(degrees);
            Canvas(length, height, out Color32[] ink, out int w, out int h, out Vector2 pivot);
            Block(ink, w, h, pivot, Vector2.zero, along, length, width, 0f, height, top, side, true);
            return Finish(ink, w, h, pivot, "straw bale");
        }

        /// <summary>One stake and the board that runs from it to the next.</summary>
        public static Sprite Board(float degrees, float length, float from, float to, float stake, Color board, Color wood)
        {
            Vector2 along = Along(degrees);
            Canvas(length, stake, out Color32[] ink, out int w, out int h, out Vector2 pivot);
            Color shade = wood * 0.75f, under = board * 0.78f;
            Block(ink, w, h, pivot, along * (length * 0.5f), new Vector2(1f, 0f), 0.09f, 0.09f, 0f, stake, wood, shade, false);
            Block(ink, w, h, pivot, Vector2.zero, along, length + 0.04f, 0.08f, from, to, board, under, false);
            return Finish(ink, w, h, pivot, "track board");
        }

        /// <summary>The shade right under a machine in the air.</summary>
        public static Sprite Shade(float across)
        {
            int w = Mathf.CeilToInt(across * PixelsPerMetre), h = Mathf.CeilToInt(w * DepthPerMetre);
            var ink = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = (x + 0.5f) / w * 2f - 1f, b = (y + 0.5f) / h * 2f - 1f;
                    if (a * a + b * b < 1f) ink[y * w + x] = new Color32(255, 255, 255, 255);
                }
            return Finish(ink, w, h, new Vector2(w, h) * (0.5f / PixelsPerMetre), "jump shade");
        }

        /// <summary>A mound as it stands on the track, raised pixel by pixel from its own heights and shaded by its slope.</summary>
        public static Sprite Mound(DirtTrack track, DirtMounds mounds, in DirtMound mound, Color[] tones, out Vector2 place)
        {
            const float Fine = 0.5f / PixelsPerMetre, Shown = 0.03f;
            Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
            for (float s = 0f; s <= mound.LengthMetres; s += 0.25f)
            {
                DirtTrack.Place p = track.At(mound.AtMetres + s);
                Vector2 reach = Vector2.one * p.HalfWidth;
                low = Vector2.Min(low, p.Middle - reach);
                high = Vector2.Max(high, p.Middle + reach + Vector2.up * mound.HeightMetres);
            }
            low = new Vector2(Mathf.Floor(low.x * PixelsPerMetre), Mathf.Floor(low.y * PixelsPerMetre)) / PixelsPerMetre;
            int w = Mathf.CeilToInt((high.x - low.x) * PixelsPerMetre), h = Mathf.CeilToInt((high.y - low.y) * PixelsPerMetre);
            var ink = new Color32[w * h];
            var front = new float[w * h];
            for (int i = 0; i < front.Length; i++) front[i] = float.PositiveInfinity;
            var sun = new Vector3(-0.45f, 0.5f, 0.74f);
            for (float s = 0f; s <= mound.LengthMetres; s += Fine)
            {
                DirtTrack.Place p = track.At(mound.AtMetres + s);
                for (float b = -p.HalfWidth; b <= p.HalfWidth; b += Fine)
                {
                    p.Across = b;
                    float z = mounds.HeightAt(in p);
                    if (z < Shown) continue;
                    Vector2 ground = p.Middle + p.Left * b;
                    int x = Mathf.FloorToInt((ground.x - low.x) * PixelsPerMetre);
                    int y = Mathf.FloorToInt((ground.y + z * RisePerMetre - low.y) * PixelsPerMetre);
                    if (x < 0 || y < 0 || x >= w || y >= h || front[y * w + x] <= ground.y) continue;
                    DirtTrack.Place on = p, over = p;
                    on.Along += 0.1f; over.Across += 0.1f;
                    float up = (mounds.HeightAt(in on) - z) * 10f, tilt = (mounds.HeightAt(in over) - z) * 10f;
                    Vector2 fall = p.Way * up + p.Left * tilt;
                    float light = Vector3.Dot(new Vector3(-fall.x, -fall.y, 1f).normalized, sun);
                    float tone = Mathf.InverseLerp(0.35f, 1f, light) * (tones.Length - 1) + (Grain(x, y) - 0.5f) * 0.9f;
                    front[y * w + x] = ground.y;
                    ink[y * w + x] = tones[Mathf.Clamp(Mathf.RoundToInt(tone), 0, tones.Length - 1)];
                }
            }
            place = low;
            return Finish(ink, w, h, Vector2.zero, "earth mound");
        }

        private static Vector2 Along(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        private static void Canvas(float length, float height, out Color32[] ink, out int w, out int h, out Vector2 pivot)
        {
            float half = length * 0.5f + 0.35f;
            w = Mathf.CeilToInt(half * 2f * PixelsPerMetre);
            h = Mathf.CeilToInt((half * 2f + height) * PixelsPerMetre);
            ink = new Color32[w * h];
            pivot = Vector2.one * half;
        }

        private static Sprite Finish(Color32[] ink, int w, int h, Vector2 pivot, string name)
        {
            var sheet = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            sheet.SetPixels32(ink);
            sheet.Apply(false, true);
            Sprite made = Sprite.Create(sheet, new Rect(0, 0, w, h), new Vector2(pivot.x * PixelsPerMetre / w, pivot.y * PixelsPerMetre / h),
                PixelsPerMetre, 0, SpriteMeshType.FullRect);
            made.name = name;
            made.hideFlags = HideFlags.HideAndDontSave;
            return made;
        }

        public static void Drop(Sprite made)
        {
            if (made == null) return;
            Object.Destroy(made.texture);
            Object.Destroy(made);
        }
    }
}
