using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// What stands behind the pieces of a hull's own strip, drawn from her <see cref="HelmDashDef"/>: her
    /// panel (tiled past its own width on a wide screen), her sill, trim and end caps, and the plates under
    /// her instruments, blank where a mount is empty. The pieces themselves are
    /// <see cref="HelmBandController"/>'s, which is handed her places as a layout (<see cref="Layout"/>).
    ///
    /// <para>There is no flat colour behind it: above an open boat's rail the sea shows. Everything is cut
    /// from its sheet where it lies and built again only when the screen, the panel lights or a mount
    /// changes (rule 7).</para>
    /// </summary>
    public sealed class HelmOwnStrip
    {
        private readonly SheetCuts _tile, _panel, _sill, _trim, _line, _ledge, _caps, _plates;
        private readonly SheetCuts[] _all;

        private HelmDashDef _dash;
        private HelmDashStrip _strip;
        private HelmBandLayoutDef _layout;
        private string _owner;
        private Color32 _paint;
        private int _w = -1, _h = -1, _night = -1, _empty = -1;

        /// <summary>Stand the strip's parts behind whatever <paramref name="band"/> holds from here on.</summary>
        public HelmOwnStrip(Transform band)
        {
            _tile = SheetCuts.New(band, "OwnTile");
            _panel = SheetCuts.New(band, "OwnPanel");
            _sill = SheetCuts.New(band, "OwnSill");
            _trim = SheetCuts.New(band, "OwnTrim");
            _line = SheetCuts.New(band, "OwnHullLine");
            _ledge = SheetCuts.New(band, "OwnLedge");
            _caps = SheetCuts.New(band, "OwnCaps");
            _plates = SheetCuts.New(band, "OwnPlates");
            _all = new[] { _tile, _panel, _sill, _trim, _line, _ledge, _caps, _plates };
            Show(false);
        }

        /// <summary>Her places as the strip's painter reads them (null = she has no strip of her own).</summary>
        public HelmBandLayoutDef Layout => _layout;

        /// <summary>The version drawn (null for none).</summary>
        public HelmDashStrip Strip => _strip;

        /// <summary>How often the parts were built (a steady frame builds none).</summary>
        public int Builds { get; private set; }

        /// <summary>Her plates' places on screen (test seam).</summary>
        public SheetCuts Plates => _plates;

        /// <summary>Her tiles' places on screen (test seam).</summary>
        public SheetCuts Tiles => _tile;

        /// <summary>The line in the hull's own colour (test seam: its colour and place).</summary>
        public SheetCuts HullLine => _line;

        /// <summary>The things on the ledge (test seam: whose sheet).</summary>
        public SheetCuts Ledge => _ledge;

        /// <summary>Take the strip <paramref name="hullId"/> draws from <paramref name="dash"/>; none leaves
        /// <see cref="Layout"/> null.</summary>
        public void Bind(HelmDashDef dash, string hullId)
        {
            Unbind();
            HelmDashStrip strip = dash != null ? dash.StripFor(hullId) : null;
            if (strip == null) return;
            _dash = dash;
            _strip = strip;
            _layout = LayoutOf(dash, strip);
        }

        /// <summary>Drop every picture, so the dash can be freed.</summary>
        public void Unbind()
        {
            Show(false);
            foreach (SheetCuts c in _all) c.Begin(null);
            if (_layout != null)
            {
                if (Application.isPlaying) Object.Destroy(_layout);
                else Object.DestroyImmediate(_layout);
            }
            _layout = null;
            _dash = null;
            _strip = null;
            _owner = null;
            _paint = default;
            _w = _h = _night = _empty = -1;
        }

        /// <summary>
        /// A version's places as a band layout, made in memory: the strip's painter, its presses and its
        /// limits are the shared strip's own. Her empty mounts are left clear, for her blank plates.
        /// </summary>
        public static HelmBandLayoutDef LayoutOf(HelmDashDef dash, HelmDashStrip strip)
        {
            var layout = ScriptableObject.CreateInstance<HelmBandLayoutDef>();
            layout.hideFlags = HideFlags.HideAndDontSave;
            layout.name = dash.Id;
            layout.Id = dash.Id;
            layout.WheelArt = dash.Wheel;
            layout.ClearEmptyMounts = true;
            layout.LeftOfWheel = Slots(strip.LeftOfWheel, layout);
            layout.RightOfWheel = Slots(strip.RightOfWheel, layout);
            return layout;
        }

        private static HelmBandSlot[] Slots(HelmDashSlot[] from, HelmBandLayoutDef layout)
        {
            var slots = new HelmBandSlot[from.Length];
            for (int i = 0; i < from.Length; i++)
            {
                HelmDashSlot s = from[i];
                bool drive = s.Kind == HelmBandPieceKind.Drive;
                slots[i] = new HelmBandSlot(s.Kind, s.Width, drive ? s.Gear : s.Piece) { Lever = drive ? s.Piece : null };
                if (s.Kind == HelmBandPieceKind.Switches && s.Switches != null) layout.SwitchBank = s.Switches;
            }
            return slots;
        }

        public void Show(bool on)
        {
            if (_panel == null || _panel.gameObject.activeSelf == on) return;
            foreach (SheetCuts c in _all) c.gameObject.SetActive(on);
        }

        /// <summary>Build what stands behind the pieces, if anything it shows has moved. <paramref name="seat"/> says
        /// whose boat she is and what she is painted (null = nobody's, and no line).</summary>
        public void Draw(HelmBandController band, in HelmFit fit, int screenW, int screenH, bool night, IHelmInstruments seat = null)
        {
            if (_strip == null) return;
            Show(true);
            int empty = EmptyMounts(band, in fit);
            int n = night ? 1 : 0;
            string owner = seat != null ? seat.OwnerId : null;
            Color32 paint = default;                // clear = nobody can say, so there is no line
            if (_strip.HullLine.IsSet && seat != null) seat.TryReadHullPaint(_strip.HullLineRamp, out paint);
            if (screenW == _w && screenH == _h && n == _night && empty == _empty
                && paint.r == _paint.r && paint.g == _paint.g && paint.b == _paint.b && paint.a == _paint.a
                && string.Equals(owner, _owner, System.StringComparison.Ordinal)) return;
            _w = screenW; _h = screenH; _night = n; _empty = empty; _paint = paint; _owner = owner;
            Builds++;

            int k = band.K;
            int x0 = Mathf.RoundToInt(band.PieceRect(band.Band.WheelIndex).x) - HelmBandGeometry.SideMaxW * k;
            Picture(_panel, in _strip.Panel, x0, k, n);
            Picture(_sill, in _strip.Sill, x0, k, n);
            Picture(_trim, in _strip.Trim, x0, k, n);
            HelmDashPicture line = paint.a != 0 ? _strip.HullLine : default, ledge = _strip.LedgeFor(owner);
            _line.color = paint;
            Picture(_line, in line, x0, k, n);
            Picture(_ledge, in ledge, x0, k, n);
            Tile(x0, screenW, k, n);

            HelmDashPicture caps = _dash.Caps;
            _caps.Begin(caps.Sheet);
            if (caps.IsSet)
            {
                _caps.Add(Place(0, 0, caps.Cell, k), 0, n * caps.Cell.y, caps.Cell);
                _caps.Add(Place(screenW - caps.Cell.x * k, 0, caps.Cell, k), caps.Cell.x, n * caps.Cell.y, caps.Cell);
            }

            _plates.Begin(_dash.PlateSheet);
            for (int i = 0; i < band.PieceCount; i++)
            {
                if (!band.Shows(i) || !TrySlot(band, i, out HelmDashSlot slot)) continue;
                bool blank = (empty & (1 << i)) != 0;
                if (!blank && !slot.Seat) continue;
                if (!_dash.TryPlate(slot.Plate, blank, out int x)) continue;
                var cell = new Vector2Int(slot.Plate, HelmBandGeometry.H);
                int at = Mathf.RoundToInt(band.PieceRect(i).x) + (slot.Width - slot.Plate) / 2 * k;
                _plates.Add(Place(at, 0, cell, k), x, n * cell.y, cell);
            }
        }

        // One bit per piece whose mount holds nothing.
        private static int EmptyMounts(HelmBandController band, in HelmFit fit)
        {
            int mask = 0;
            for (int i = 0; i < band.PieceCount; i++)
                if (HelmBandController.IsEmptyMount(band.Piece(i).Kind, in fit)) mask |= 1 << i;
            return mask;
        }

        // The band lists her left places, the wheel, then her right places.
        private bool TrySlot(HelmBandController band, int i, out HelmDashSlot slot)
        {
            slot = default;
            int wheel = band.Band.WheelIndex;
            if (i == wheel) return false;
            slot = i < wheel ? _strip.LeftOfWheel[i] : _strip.RightOfWheel[i - wheel - 1];
            return true;
        }

        private static void Picture(SheetCuts cuts, in HelmDashPicture p, int x0, int k, int row)
        {
            cuts.Begin(p.Sheet);
            if (p.IsSet) cuts.Add(Place(x0 + p.At.x * k, p.At.y, p.Cell, k), 0, row * p.Cell.y, p.Cell);
        }

        // Her panel carried on to the screen's edges, both ways from its own ends.
        private void Tile(int x0, int screenW, int k, int row)
        {
            HelmDashPicture t = _dash.Tile;
            _tile.Begin(t.Sheet);
            if (!t.IsSet) return;
            int step = t.Cell.x * k;
            for (int x = x0 - step; x > -step; x -= step)
                _tile.Add(Place(x, 0, t.Cell, k), 0, row * t.Cell.y, t.Cell);
            for (int x = x0 + HelmBandGeometry.SpanW * k; x < screenW; x += step)
                _tile.Add(Place(x, 0, t.Cell, k), t.Cell.x, row * t.Cell.y, t.Cell);
        }

        // A cell on the strip: x in screen px, y in strip px down from its top.
        private static Rect Place(int x, int y, Vector2Int cell, int k)
            => new Rect(x, (HelmBandGeometry.H - y - cell.y) * k, cell.x * k, cell.y * k);
    }
}