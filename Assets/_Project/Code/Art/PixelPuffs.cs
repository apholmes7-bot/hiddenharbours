using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Billows drawn in whole game pixels</b>, in many sizes: lumpy, flat tones, nothing blurred, no pixel left
    /// out of one. Each comes shaded in three tones (<see cref="Of"/>) and as its bare outline filled with one
    /// (<see cref="Flat"/>), so a plume can wear a paler step around its edge. Smoke thins by its billows getting
    /// smaller and fewer; it never fades and never breaks up into dots.
    ///
    /// <para>Drawn once and shared by everything that asks, so they all batch. Colour them; never turn or scale
    /// them.</para>
    /// </summary>
    public static class PixelPuffs
    {
        public const float PixelsPerMetre = 32f;
        public const int Shapes = 3;
        /// <summary>The smallest and the widest drawn, game pixels across; every even width between.</summary>
        public const int Narrowest = 4, Widest = 40;

        private const int Steps = (Widest - Narrowest) / 2 + 1;
        private static readonly byte[] Tones = { 210, 234, 255 };   // under, body, lit
        private static Sprite[] _puffs;

        /// <summary>The drawn billow nearest to a width in game pixels, shaded.</summary>
        /// <param name="shape">Any whole number: which of the few shapes.</param>
        public static Sprite Of(float pixelsWide, int shape) => Get(pixelsWide, shape, 0);

        /// <summary>The same billow's outline, filled with one tone.</summary>
        public static Sprite Flat(float pixelsWide, int shape) => Get(pixelsWide, shape, 1);

        /// <summary>The drawn width nearest to one asked for: even, so billows laid over each other share a middle.</summary>
        public static int WidthOf(float pixelsWide) =>
            Narrowest + 2 * Mathf.Clamp(Mathf.RoundToInt((pixelsWide - Narrowest) * 0.5f), 0, Steps - 1);

        /// <summary>Where to put the lower left corner of a billow so its middle is on the game's grid by
        /// <paramref name="middle"/>.</summary>
        public static Vector2 Snap(Vector2 middle, int width)
        {
            float half = width / 2;
            return new Vector2(Mathf.Round(middle.x * PixelsPerMetre) - half, Mathf.Round(middle.y * PixelsPerMetre) - half) / PixelsPerMetre;
        }

        private static Sprite Get(float pixelsWide, int shape, int flat)
        {
            if (_puffs == null || _puffs[0] == null) Draw();
            return _puffs[(WidthOf(pixelsWide) - Narrowest) / 2 * Shapes * 2 + (shape % Shapes + Shapes) % Shapes * 2 + flat];
        }

        private static void Draw()
        {
            const int columns = Shapes * 2;
            int high = 0;
            for (int n = Narrowest; n <= Widest; n += 2) high += n;
            var sheet = new Texture2D(Widest * columns, high, TextureFormat.RGBA32, false)
            {
                name = "PixelPuffs", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            var ink = new Color32[sheet.width * sheet.height];
            _puffs = new Sprite[Steps * columns];
            for (int n = Narrowest, y0 = 0, step = 0; n <= Widest; y0 += n, n += 2, step++)
                for (int cell = 0; cell < columns; cell++)
                {
                    int x0 = cell * n;
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            int tone = ToneAt(x, y, n, cell / 2);
                            if (tone < 0) continue;
                            byte v = cell % 2 == 1 ? (byte)255 : Tones[tone];
                            ink[(y0 + y) * sheet.width + x0 + x] = new Color32(v, v, v, 255);
                        }
                    Sprite made = Sprite.Create(sheet, new Rect(x0, y0, n, n), Vector2.zero, PixelsPerMetre, 0, SpriteMeshType.FullRect);
                    made.hideFlags = HideFlags.HideAndDontSave;
                    _puffs[step * columns + cell] = made;
                }
            sheet.SetPixels32(ink);
            sheet.Apply(false, true);
        }

        /// <summary>One pixel of a billow <paramref name="n"/> across: a middle and five lumps about it, each lit from
        /// the upper left. 0 under, 1 body, 2 lit; -1 outside it.</summary>
        public static int ToneAt(int px, int py, int n, int shape)
        {
            float r = n * 0.5f, dx = px + 0.5f - r, dy = py + 0.5f - r;
            if (n <= 6) return dx * dx + dy * dy < r * r ? Lit(dx, dy, r) : -1;   // too small for lumps: one round bit
            int tone = dx * dx + dy * dy < 0.36f * r * r ? Lit(dx, dy, 0.6f * r) : -1;
            for (int k = 0; k < 5; k++)
            {
                float a = (k + 0.37f * shape) * 1.2566f, size = r * (0.34f + 0.1f * ((k * 2 + shape) % 3) * 0.5f), out01 = r - size;
                float lx = dx - Mathf.Cos(a) * out01, ly = dy - Mathf.Sin(a) * out01 * 0.9f;
                if (lx * lx + ly * ly < size * size) tone = Mathf.Max(tone, Lit(lx, ly, size));
            }
            return tone;
        }

        private static int Lit(float dx, float dy, float r)
        {
            float up = (dy - 0.5f * dx) / Mathf.Max(r, 0.5f);
            return up > 0.35f ? 2 : up > -0.45f ? 1 : 0;
        }
    }
}