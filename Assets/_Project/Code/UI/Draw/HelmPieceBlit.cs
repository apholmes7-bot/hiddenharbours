using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// Draws a <see cref="HelmPieceDef"/>'s imported cells into a band piece's <see cref="DrawSurface"/>,
    /// pixel for pixel (the import list's path b: the band stays one texture per piece, and nothing is
    /// rotated or scaled at run time). A cell is copied where its alpha is set and leaves the surface
    /// alone where it is clear; the art's palette has only 0 and 255 alpha.
    ///
    /// <para>The sheets' pixels are read where Unity keeps them (<see cref="Texture2D.GetPixelData{T}(int, int)"/>,
    /// which needs Read/Write on), so a band repaint allocates nothing and no second copy is held; only a
    /// sheet in another format than RGBA32 is copied, once.
    /// <see cref="TryPrepare"/> is the gate: a piece whose sheets are missing, unreadable or smaller than
    /// its frame table says is refused, and the band keeps its rig-drawn piece.</para>
    /// </summary>
    public static class HelmPieceBlit
    {
        // The sheets that may be drawn from, and bottom-up copies of those that cannot be read in place.
        private static HashSet<Texture2D> s_held;
        private static Dictionary<Texture2D, Color32[]> s_copies;
        private static Color32[] s_line = new Color32[256];      // one line of a cell, grown to the widest drawn

        /// <summary>How many sheets have been made ready since the game started (test seam).</summary>
        public static int Reads { get; private set; }

        /// <summary>How many sheets are held ready.</summary>
        public static int Held => s_held != null ? s_held.Count : 0;

        /// <summary>How many of them had to be copied (test seam: the game's own sheets need none).</summary>
        public static int Copies => s_copies != null ? s_copies.Count : 0;

        /// <summary>Forget the cached pixels (domain reload off, or a test that made its own sheets).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetCache()
        {
            s_held = null;
            s_copies = null;
        }

        /// <summary>
        /// Can <paramref name="def"/> be drawn into a <paramref name="maxW"/>×<see cref="HelmBandGeometry.H"/>
        /// space? True when its size fits, its body and overlay hold a cell per state, and every part's sheet
        /// is readable and holds its frame table; the sheets' pixels are then cached. Allocates on the first
        /// call per sheet only: call it when the band's layout changes, never per frame.
        /// </summary>
        public static bool TryPrepare(HelmPieceDef def, int maxW)
        {
            if (def == null || def.Size.x < 1 || def.Size.x > maxW || def.Size.y != HelmBandGeometry.H) return false;
            Vector2Int stateSheet = new Vector2Int(def.Size.x * HelmPieceDef.StateCells, def.Size.y);
            if (!Holds(def.Body, stateSheet) || !Holds(def.Overlay, stateSheet)) return false;
            HelmPiecePart[] parts = def.Parts;
            if (parts != null)
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    HelmPiecePart p = parts[i];
                    if (p.Cell.x < 1 || p.Cell.y < 1 || p.Frames < 1 || p.Columns < 1 || p.LinesPerState < 1
                        || p.StateRows < 1 || p.Frames > p.Columns * p.LinesPerState)
                        return false;
                    if (!Holds(p.Sheet, p.SheetSizeNeeded)) return false;
                }
            }
            Cache(def.Body);
            Cache(def.Overlay);
            if (parts != null)
                for (int i = 0; i < parts.Length; i++) Cache(parts[i].Sheet);
            return true;
        }

        private static bool Holds(Texture2D t, Vector2Int need)
            => t != null && t.isReadable && t.width >= need.x && t.height >= need.y;

        private static void Cache(Texture2D t)
        {
            if (s_held == null) s_held = new HashSet<Texture2D>();
            if (!s_held.Add(t)) return;
            if (t.format != TextureFormat.RGBA32)
            {
                if (s_copies == null) s_copies = new Dictionary<Texture2D, Color32[]>();
                s_copies[t] = t.GetPixels32();
            }
            Reads++;
        }

        /// <summary>Let go of one sheet's pixels, when the sheet itself is about to be freed.</summary>
        public static void Forget(Texture2D sheet)
        {
            if (s_held == null || ReferenceEquals(sheet, null)) return;
            s_held.Remove(sheet);
            if (s_copies != null) s_copies.Remove(sheet);
        }

        /// <summary>Let go of every sheet the first <paramref name="count"/> pieces of <paramref name="art"/>
        /// do not draw from. For a new strip: it allocates.</summary>
        public static void KeepOnly(HelmPieceDef[] art, int count)
        {
            if (s_held == null) return;
            var drop = new HashSet<Texture2D>(s_held);
            for (int i = 0; i < count; i++)
            {
                HelmPieceDef def = art[i];
                if (def == null) continue;
                drop.Remove(def.Body);
                drop.Remove(def.Overlay);
                for (int p = 0; def.Parts != null && p < def.Parts.Length; p++) drop.Remove(def.Parts[p].Sheet);
            }
            foreach (Texture2D sheet in drop) Forget(sheet);
        }

        /// <summary>The body cell for <paramref name="state"/>, at <paramref name="dx"/> in the surface.</summary>
        public static void Body(DrawSurface dst, int dx, HelmPieceDef def, HelmPieceState state)
            => Copy(dst, dx, 0, def.Body, (int)state * def.Size.x, 0, def.Size.x, def.Size.y);

        /// <summary>The overlay cell for <paramref name="state"/>, at <paramref name="dx"/> in the surface.</summary>
        public static void Overlay(DrawSurface dst, int dx, HelmPieceDef def, HelmPieceState state)
            => Copy(dst, dx, 0, def.Overlay, (int)state * def.Size.x, 0, def.Size.x, def.Size.y);

        /// <summary>Part <paramref name="part"/>'s frame <paramref name="frame"/> on state row
        /// <paramref name="stateRow"/> (0 day, 1 night; a one-row part ignores it), placed at the frame's
        /// own offset in a piece whose left edge is <paramref name="dx"/> in the surface.</summary>
        public static void Part(DrawSurface dst, int dx, HelmPieceDef def, int part, int frame, int stateRow)
        {
            HelmPiecePart p = def.Parts[part];
            if (frame < 0) return;
            frame %= p.Frames;
            p.CellOrigin(frame, stateRow, out int sx, out int sy);
            Vector2Int at = p.AtFor(frame);
            Copy(dst, dx + at.x, at.y, p.Sheet, sx, sy, p.Cell.x, p.Cell.y);
        }

        /// <summary>Part <paramref name="part"/>'s frame <paramref name="frame"/> with its top-left at
        /// (<paramref name="x"/>, <paramref name="y"/>) in the surface: a frame placed by the host (a
        /// rocker at its socket) rather than at the part's own offset.</summary>
        public static void PartAt(DrawSurface dst, int x, int y, HelmPieceDef def, int part, int frame, int stateRow)
        {
            HelmPiecePart p = def.Parts[part];
            if (frame < 0) return;
            frame %= p.Frames;
            p.CellOrigin(frame, stateRow, out int sx, out int sy);
            Copy(dst, x, y, p.Sheet, sx, sy, p.Cell.x, p.Cell.y);
        }

        /// <summary>
        /// Copy a <paramref name="w"/>×<paramref name="h"/> cell from <paramref name="sheet"/> (top-down px)
        /// to (<paramref name="dx"/>, <paramref name="dy"/>) in the surface, clipped to both, where the
        /// cell's alpha is set. A sheet not prepared (<see cref="TryPrepare"/>) draws nothing.
        /// </summary>
        public static void Copy(DrawSurface dst, int dx, int dy, Texture2D sheet, int sx, int sy, int w, int h)
        {
            if (dst != null) CopyWithin(dst, new RectInt(0, 0, dst.Width, dst.Height), dx, dy, sheet, sx, sy, w, h);
        }

        /// <summary><see cref="Copy"/>, kept inside <paramref name="glass"/> (surface px): what a drawn screen
        /// shows never runs over its own rim.</summary>
        public static void CopyWithin(DrawSurface dst, RectInt glass, int dx, int dy, Texture2D sheet, int sx, int sy,
                                      int w, int h)
        {
            if (dst == null || sheet == null || s_held == null || !s_held.Contains(sheet)) return;
            int sw = sheet.width, sh = sheet.height;
            int from = Mathf.Max(Mathf.Max(0, -sx), Mathf.Max(0, glass.xMin) - dx);
            int count = Mathf.Min(Mathf.Min(w, sw - sx), Mathf.Min(dst.Width, glass.xMax) - dx) - from;
            if (count <= 0) return;
            int top = Mathf.Max(0, glass.yMin), bottom = Mathf.Min(dst.Height, glass.yMax);
            Color32[] copy = null;
            bool copied = s_copies != null && s_copies.TryGetValue(sheet, out copy);
            NativeArray<Color32> kept = copied ? default : sheet.GetPixelData<Color32>(0);
            if (s_line.Length < count) s_line = new Color32[count];
            Color32[] line = s_line;
            for (int y = 0; y < h; y++)
            {
                int ty = dy + y, fy = sy + y;
                if (ty < top || ty >= bottom || fy < 0 || fy >= sh) continue;
                int at = (sh - 1 - fy) * sw + sx + from;      // a texture's lines lie bottom up
                if (copied) System.Array.Copy(copy, at, line, 0, count);
                else NativeArray<Color32>.Copy(kept, at, line, 0, count);
                int d = ty * dst.Width + dx + from;
                for (int x = 0; x < count; x++) if (line[x].a != 0) dst.Pixels[d + x] = line[x];
            }
        }

        /// <summary>The state a piece draws for the panel lights (a manned helm is always powered).</summary>
        public static HelmPieceState StateFor(bool night) => night ? HelmPieceState.Night : HelmPieceState.Day;

        /// <summary>A needle's frame for a 0..1 reading: the art's own drive,
        /// <c>round(value01 · (frames − 1))</c>, half up.</summary>
        public static int NeedleFrame(float value01, int frames)
        {
            if (frames < 2) return 0;
            float v = value01 < 0f ? 0f : (value01 > 1f ? 1f : value01);
            return DrawSurface.JsRound(v * (frames - 1));
        }

        /// <summary>The wheel's stamp index for a wheel angle: <c>round(deg / step) mod stamps</c>, with
        /// one stamp per <c>360 / stamps</c> degrees (the king spoke's 192 = 1.875 degrees). The spokes
        /// frame is this index modulo the spokes strip's own frames (eight spokes repeat every 45).</summary>
        public static int WheelStamp(double deg, int stamps)
        {
            if (stamps < 1) return 0;
            int j = DrawSurface.JsRound(deg * stamps / 360.0) % stamps;
            return j < 0 ? j + stamps : j;
        }
    }
}
