using UnityEngine;

namespace HiddenHarbours.World
{
    public enum ChatterIcon { None, Fish, Mug, Music, Heart, Boat, Cloud }

    public sealed class ChatterArt : ScriptableObject
    {
        public Sprite Panel, Tail;
        [Min(1)] public int ReferenceHeight = 300;
        [Min(0.01f)] public float PopSeconds = 0.12f;
        public Color Ink, Gold, Sea, Rose;
        [Tooltip("One 11x9 cell per icon, top to bottom. Dot is clear. K ink, G gold, S sea, R rose.")]
        public string[] Strip;
        public const int Width = 11, Height = 9;

        // Build the point-filtered strip once for the pool.
        internal Texture2D MakeStrip()
        {
            var texture = new Texture2D(Width * Strip.Length, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Chatter icons"
            };
            for (int i = 0; i < Strip.Length; i++)
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                char c = Strip[i][y * Width + x];
                Color colour = c switch
                {
                    'K' => Ink, 'G' => Gold, 'S' => Sea, 'R' => Rose, _ => default
                };
                texture.SetPixel(i * Width + x, Height - 1 - y, colour);
            }
            texture.Apply(false, true);
            return texture;
        }
    }
}
