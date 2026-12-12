using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The hooked fish's dark shape under the water, while she fights deep.</b> Her MOUTH is where the line
    /// goes in: the shape's head sits straight under the line's water point, lowered by how deep she is drawn
    /// (the three-quarter view puts a point <c>d</c> under the water <c>d · cos 40°</c> lower on the screen),
    /// and her body trails away from the way she swims. She is as long as the fish the hands will hold up when
    /// she is landed, so the shape under the water is the catch that comes out of it.
    ///
    /// <para>One flat tone, drawn into a texture at the fish art's own pixels per metre and placed on that
    /// pixel grid, so no pixel is ever scaled or turned (no mixels): a turn is a new picture, made only when the
    /// length, the width or her heading cell changes, never per frame.</para>
    /// </summary>
    public sealed class HookedFishShade
    {
        /// <summary>How many headings the shape is drawn at (a cell is 22.5°).</summary>
        public const int HeadingCells = 16;

        private readonly SpriteRenderer _sr;
        private Texture2D _tex;
        private Sprite _sprite;
        private Color32[] _buf;
        private int _keyLength = -1, _keyWidth = -1, _keyCell = -1;
        private Color32 _keyColour;
        private float _keyPpu;

        public HookedFishShade(SpriteRenderer renderer) { _sr = renderer; }

        /// <summary>Where her head is drawn (world m): straight under <paramref name="lineEntry"/>, lowered by
        /// <paramref name="depthM"/> seen at <paramref name="heightScale"/> (IsoGround.HeightScale). Pure.</summary>
        public static Vector2 HeadPoint(Vector2 lineEntry, float depthM, float heightScale)
            => lineEntry + Vector2.down * (Mathf.Max(0f, depthM) * heightScale);

        /// <summary>
        /// The heading cell (0..<see cref="HeadingCells"/>-1, cell 0 = east, counter-clockwise) of a screen
        /// direction lying on the water: the screen's up is the ground's north seen at
        /// <paramref name="groundDepthScale"/> (IsoGround.GroundDepthScale), so it is undone before the angle is
        /// read. A zero direction is cell 0. Pure.
        /// </summary>
        public static int HeadingCell(Vector2 screenDir, float groundDepthScale)
        {
            float squash = groundDepthScale > 1e-4f ? groundDepthScale : 1f;
            float gx = screenDir.x, gy = screenDir.y / squash;
            if (gx * gx + gy * gy < 1e-12f) return 0;
            float a = Mathf.Atan2(gy, gx);
            int cell = Mathf.RoundToInt(a / (2f * Mathf.PI) * HeadingCells);
            return ((cell % HeadingCells) + HeadingCells) % HeadingCells;
        }

        /// <summary>
        /// Is the pixel whose centre is (<paramref name="px"/>, <paramref name="py"/>) pixels from her head inside
        /// her shape: <paramref name="lengthPx"/> long from the head back, <paramref name="widthPx"/> at her
        /// widest, the head end fuller than the tail, lying on the water along <paramref name="cell"/> and seen
        /// at <paramref name="groundDepthScale"/>. Pure.
        /// </summary>
        public static bool Inside(float px, float py, float lengthPx, float widthPx, int cell, float groundDepthScale)
        {
            if (lengthPx <= 0f || widthPx <= 0f) return false;
            float squash = groundDepthScale > 1e-4f ? groundDepthScale : 1f;
            float a = cell * (2f * Mathf.PI / HeadingCells);
            float ux = Mathf.Cos(a), uy = Mathf.Sin(a);
            float gx = px, gy = py / squash;          // back onto the water's own plane
            float along = gx * ux + gy * uy;          // + ahead of the head, − down her body
            float across = -gx * uy + gy * ux;
            if (along > 0f || along < -lengthPx) return false;
            float t = 1f + 2f * along / lengthPx;     // 1 at the head, −1 at the tail
            float half = 0.5f * widthPx * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) * (0.75f + 0.25f * t);
            return Mathf.Abs(across) <= half;
        }

        /// <summary>Hide the shape.</summary>
        public void Hide()
        {
            if (_sr != null) _sr.enabled = false;
        }

        /// <summary>
        /// Draw her: head at <paramref name="head"/> (world m), <paramref name="lengthM"/> long and
        /// <paramref name="widthM"/> wide, swimming along <paramref name="screenDir"/>, in one flat
        /// <paramref name="colour"/>, on the pixel grid of <paramref name="pixelsPerUnit"/>, at
        /// <paramref name="sortingOrder"/>.
        /// </summary>
        public void Draw(Vector2 head, float lengthM, float widthM, Vector2 screenDir, Color colour,
                         float pixelsPerUnit, int sortingOrder)
        {
            if (_sr == null || !(pixelsPerUnit > 0f)) { Hide(); return; }
            int lengthPx = Mathf.Max(2, Mathf.RoundToInt(lengthM * pixelsPerUnit));
            int widthPx = Mathf.Max(1, Mathf.RoundToInt(widthM * pixelsPerUnit));
            int cell = HeadingCell(screenDir, IsoGround.GroundDepthScale);
            Color32 c32 = colour;
            if (lengthPx != _keyLength || widthPx != _keyWidth || cell != _keyCell
                || !c32.Equals(_keyColour) || pixelsPerUnit != _keyPpu || _sprite == null)
                Build(lengthPx, widthPx, cell, c32, pixelsPerUnit);

            Vector2 at = RodPresenterMath.SnapToArtGrid(head, pixelsPerUnit);
            _sr.transform.position = new Vector3(at.x, at.y, 0f);
            _sr.transform.rotation = Quaternion.identity;
            _sr.transform.localScale = Vector3.one;
            _sr.sprite = _sprite;
            _sr.color = Color.white;
            _sr.sortingOrder = sortingOrder;
            _sr.enabled = true;
        }

        private void Build(int lengthPx, int widthPx, int cell, Color32 colour, float ppu)
        {
            _keyLength = lengthPx; _keyWidth = widthPx; _keyCell = cell; _keyColour = colour; _keyPpu = ppu;
            int half = lengthPx + 1;
            int size = 2 * half;   // the head at the texture's centre corner, room for any heading
            if (_tex == null || _tex.width != size)
            {
                if (_tex != null) Object.Destroy(_tex);
                _tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    name = "HookedFishShade",
                    hideFlags = HideFlags.DontSave
                };
                _buf = new Color32[size * size];
            }
            var clear = new Color32(0, 0, 0, 0);
            float squash = IsoGround.GroundDepthScale;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool inside = Inside(x + 0.5f - half, y + 0.5f - half, lengthPx, widthPx, cell, squash);
                _buf[y * size + x] = inside ? colour : clear;
            }
            _tex.SetPixels32(_buf);
            _tex.Apply(false, false);
            if (_sprite != null) Object.Destroy(_sprite);
            _sprite = Sprite.Create(_tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu, 0,
                                    SpriteMeshType.FullRect);
            _sprite.name = "HookedFishShade";
            _sprite.hideFlags = HideFlags.DontSave;
        }

        /// <summary>Free the drawn texture (the owner's OnDestroy).</summary>
        public void Dispose()
        {
            if (_sprite != null) Object.Destroy(_sprite);
            if (_tex != null) Object.Destroy(_tex);
            _sprite = null;
            _tex = null;
        }
    }
}
