using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Billows drawn in whole game pixels</b>: lumpy, three flat tones, in a few sizes, nothing blurred. They are
    /// thinned by leaving pixels out in a fixed two by two pattern, never by fading, and the pattern stands still on
    /// the game's grid when a billow is put down with <see cref="Snap"/>. So puffs lying over one another join into
    /// one plume of one tone instead of showing where they cross.
    ///
    /// <para>Drawn once and shared by everything that asks, so they all batch. Colour them; never turn or scale
    /// them.</para>
    /// </summary>
    public static class PixelPuffs
    {
        public const float PixelsPerMetre = 32f;
        public const int Shapes = 3;
        /// <summary>The thickest cover: every pixel. 1 leaves one pixel in four.</summary>
        public const int Whole = 4;

        private static readonly int[] Sizes = { 4, 6, 8, 12, 16, 20, 26, 34, 42 };
        private static readonly byte[] Tones = { 188, 222, 255 };   // under, body, lit
        private static Sprite[] _puffs;

        /// <summary>The drawn billow nearest to a width in game pixels.</summary>
        /// <param name="shape">Any whole number: which of the few shapes.</param>
        /// <param name="cover">1 to <see cref="Whole"/>.</param>
        public static Sprite Of(float pixelsWide, int shape, int cover)
        {
            if (_puffs == null || _puffs[0] == null) Draw();
            int size = 0;
            while (size < Sizes.Length - 1 && pixelsWide > 0.5f * (Sizes[size] + Sizes[size + 1])) size++;
            return _puffs[(size * Shapes + (shape % Shapes + Shapes) % Shapes) * Whole + Mathf.Clamp(cover, 1, Whole) - 1];
        }

        /// <summary>Where to put a billow's lower left corner so its middle is as near <paramref name="middle"/> as
        /// the grid allows: every second pixel, which is where the thinning pattern repeats.</summary>
        public static Vector2 Snap(Vector2 middle, Sprite puff)
        {
            const float two = 2f / PixelsPerMetre;
            Vector2 low = middle - (Vector2)puff.bounds.size * 0.5f;
            return new Vector2(Mathf.Round(low.x / two) * two, Mathf.Round(low.y / two) * two);
        }

        private static void Draw()
        {
            int columns = Shapes * Whole, high = 0;
            foreach (int s in Sizes) high += s;
            var sheet = new Texture2D(Sizes[Sizes.Length - 1] * columns, high, TextureFormat.RGBA32, false)
            {
                name = "PixelPuffs", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            var ink = new Color32[sheet.width * sheet.height];
            _puffs = new Sprite[Sizes.Length * columns];
            for (int size = 0, y0 = 0; size < Sizes.Length; y0 += Sizes[size++])
                for (int shape = 0; shape < Shapes; shape++)
                    for (int cover = 1; cover <= Whole; cover++)
                    {
                        int n = Sizes[size], cell = shape * Whole + cover - 1, x0 = cell * n;
                        for (int y = 0; y < n; y++)
                            for (int x = 0; x < n; x++)
                            {
                                int order = (x & 1) == (y & 1) ? (x & 1) : 2 + (x & 1);   // 0 1 on one diagonal, 2 3 on the other
                                int tone = order < cover ? ToneAt(x + 0.5f, y + 0.5f, n, shape) : -1;
                                if (tone < 0) continue;
                                byte v = Tones[tone];
                                ink[(y0 + y) * sheet.width + x0 + x] = new Color32(v, v, v, 255);
                            }
                        Sprite made = Sprite.Create(sheet, new Rect(x0, y0, n, n), Vector2.zero, PixelsPerMetre, 0, SpriteMeshType.FullRect);
                        made.hideFlags = HideFlags.HideAndDontSave;
                        _puffs[size * columns + cell] = made;
                    }
            sheet.SetPixels32(ink);
            sheet.Apply(false, true);
        }

        /// <summary>One pixel of a billow: a middle and five lumps about it, each lit from the upper left. -1 outside.</summary>
        private static int ToneAt(float x, float y, int n, int shape)
        {
            float r = n * 0.5f, dx = x - r, dy = y - r;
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