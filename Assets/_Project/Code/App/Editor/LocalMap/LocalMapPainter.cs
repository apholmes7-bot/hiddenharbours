using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Draws one sheet of the local map</b> from a <see cref="LocalMapPlan"/>, in the notebook's own ink and
    /// paper: land and shore, roads and paths, buildings, wharves, trees, and the signs with their words. The water
    /// is bare apart from the lines a map draws along a coast; nothing of what lies in it or under it is shown.
    ///
    /// <para>The same plan always gives the same picture. No engine type is used, so a check can draw a sheet
    /// without a graphics card.</para>
    /// </summary>
    public sealed class LocalMapPainter
    {
        // The notebook's own colours (NotebookPageInk), and a few mixed from them.
        const int Ink = 0x22303c, Pencil = 0x4d525a, Faint = 0x666c75, Paper = 0xe5dfcf, Edge = 0xd9d3c2,
                  Line = 0xa9b0ad, Shade = 0xb3ab98, Sand = 0xc8b98f, Wood = 0xb09e80, Red = 0xa8654c;
        static readonly int Water = Mix(Edge, Line, 0.45f), Beach = Mix(Paper, Sand, 0.45f), Leaf = Mix(Paper, Faint, 0.30f), Tidal = Mix(Water, Beach, 0.5f);

        /// <summary>The frame's width, and the bare margin inside it that no word may enter.</summary>
        const int Frame = 3, Margin = 3;
        /// <summary>A fall of this many metres from one pixel to the next is drawn as a cliff.</summary>
        const float CliffFallMetres = 1.6f;
        /// <summary>Ways at least this wide are drawn with two edges, narrower ones as a dashed line.</summary>
        const float LaneMetres = 2.2f;
        const int TreeSpacing = 6;
        /// <summary>Words nearer than this to a building that is not theirs, and what that costs a spot.</summary>
        const int Apart = 5;
        const float WrongHouse = 14f;
        /// <summary>What a sign's line costs for each path and each road it goes over, and for each pixel of another building.</summary>
        const float OverPath = 4f, OverLane = 20f, OverHouse = 40f;
        /// <summary>When a line would be longer than this, or a sign finds no room, the sheet is too full for words at
        /// every place: each sign whose line would be longer than the second gets a number and its words go in a list.</summary>
        const float LongestLine = 70f, LongLine = 26f;
        /// <summary>Ground lying no higher than this above the mean tide, and wide, is a flat the tide goes over.</summary>
        const float FlatMetres = 0.25f;
        const int LeastFlat = 60;
        /// <summary>A trodden patch smaller than this is wear on the ground, not a road or a field.</summary>
        const int LeastTrodden = 40;

        // What stands on a pixel.
        const byte Clear = 0, Way = 1, Building = 2, Named = 3, Deck = 4, Coast = 5, Cliff = 6, Lane = 7;

        readonly LocalMapPlan _p;
        readonly int _w, _h;
        readonly int[] _px, _flat;
        readonly bool[] _land, _tidal;
        readonly byte[] _holds;
        readonly List<Box> _kept = new List<Box>();
        readonly StringBuilder _report = new StringBuilder();

        struct Box
        {
            public int X, Y, W, H;                 // lower left corner
            public Box(int x, int y, int w, int h) { X = x; Y = y; W = w; H = h; }
            public bool Meets(Box o, int gap) =>
                X - gap < o.X + o.W && o.X - gap < X + W && Y - gap < o.Y + o.H && o.Y - gap < Y + H;
        }

        LocalMapPainter(LocalMapPlan plan)
        {
            _p = plan; _w = plan.Width; _h = plan.Height;
            _px = new int[_w * _h]; _flat = new int[_w * _h]; _land = new bool[_w * _h]; _tidal = new bool[_w * _h]; _holds = new byte[_w * _h];
        }

        /// <summary>The picture as 0xRRGGBB, bottom row first, and a line for each sign saying where it was put.</summary>
        public static int[] Paint(LocalMapPlan plan, out string report)
        {
            // Drawn with words at every place first; the places with no room for them then become numbers, the list
            // of them is laid before the keys, and the sheet is drawn afresh.
            var numbered = new List<int>();
            LocalMapPainter it;
            for (int again = 0; ; again++)
            {
                it = new LocalMapPainter(plan);
                it._numbered.AddRange(numbered);
                it.LandAndWater();
                it.CoastLines();
                it.Marks();
                it.Cliffs();
                it.Ways();
                it.Trodden();
                it.Shapes(plan.Decks, Deck);
                it.Shapes(plan.Buildings, Building);
                it.Spots();
                it.PlaceList();
                it.KeyAndScale();
                it.KeyOfSheets();
                it.PlaceTags();
                it.PlaceSigns();
                if (again == 6 || !it.TooFar(numbered)) break;
            }
            it.Report();
            it.Trees();
            it.DrawNumbers();
            it.DrawSigns(false);
            it.DrawFrame();
            it.LiveSigns();
            report = it._report.ToString();
            return it._px;
        }

        // ---- the ground ----

        void LandAndWater()
        {
            for (int i = 0; i < _land.Length; i++) _land[i] = _p.Rise[i] > 0f;
            Tidy(true, 6);
            Tidy(false, 5);
            Flats();
            for (int i = 0; i < _px.Length; i++)
            {
                LocalMapGround g = _p.Ground[i];
                _flat[i] = _tidal[i] ? Tidal : !_land[i] ? Water : g == LocalMapGround.Sand || g == LocalMapGround.Shingle ? Beach : Paper;
                _px[i] = _flat[i];
            }
        }

        /// <summary>Wide low ground at the shore that every high tide covers: neither land nor sea on the map.</summary>
        void Flats()
        {
            const int Across = 2;
            bool Low(int x, int y) => x < 0 || y < 0 || x >= _w || y >= _h || _land[y * _w + x] && _p.Rise[y * _w + x] < FlatMetres;
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    bool wide = true;
                    for (int dy = -Across; dy <= Across && wide; dy++)
                        for (int dx = -Across; dx <= Across && wide; dx++) wide = Low(x + dx, y + dy);
                    if (!wide) continue;
                    for (int dy = -Across; dy <= Across; dy++)
                        for (int dx = -Across; dx <= Across; dx++)
                            if (x + dx >= 0 && y + dy >= 0 && x + dx < _w && y + dy < _h) _tidal[(y + dy) * _w + x + dx] = true;
                }
            foreach (List<int> patch in Patches(_tidal, true))
                if (patch.Count < LeastFlat) foreach (int i in patch) _tidal[i] = false;
            for (int i = 0; i < _land.Length; i++) _land[i] &= !_tidal[i];
        }

        /// <summary>Specks of land or of water smaller than a pen can draw are left out.</summary>
        void Tidy(bool land, int least)
        {
            foreach (List<int> patch in Patches(_land, land))
                if (patch.Count < least) foreach (int i in patch) _land[i] = !land;
        }

        /// <summary>Every joined patch of pixels that are <paramref name="wanted"/>.</summary>
        List<List<int>> Patches(bool[] of, bool wanted)
        {
            var seen = new bool[of.Length];
            var patches = new List<List<int>>();
            List<int> patch = null;
            void Reach(int x, int y)
            {
                if (x < 0 || y < 0 || x >= _w || y >= _h) return;
                int i = y * _w + x;
                if (seen[i] || of[i] != wanted) return;
                seen[i] = true;
                patch.Add(i);
            }
            for (int s = 0; s < of.Length; s++)
            {
                if (seen[s] || of[s] != wanted) continue;
                patch = new List<int>();
                Reach(s % _w, s / _w);
                for (int n = 0; n < patch.Count; n++)
                {
                    int x = patch[n] % _w, y = patch[n] / _w;
                    Reach(x + 1, y); Reach(x - 1, y); Reach(x, y + 1); Reach(x, y - 1);
                }
                patches.Add(patch);
            }
            return patches;
        }
        bool Land(int x, int y) => _land[Within(y, _h) * _w + Within(x, _w)];
        bool Dry(int x, int y) { int i = Within(y, _h) * _w + Within(x, _w); return _land[i] || _tidal[i]; }
        float Rise(int x, int y) => _p.Rise[Within(y, _h) * _w + Within(x, _w)];

        /// <summary>The shore in ink, and three lines following it out over the water, each fainter.</summary>
        void CoastLines()
        {
            const int Far = 13;
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    int i = y * _w + x;
                    if (_land[i])
                    {
                        if (!Land(x - 1, y) || !Land(x + 1, y) || !Land(x, y - 1) || !Land(x, y + 1)) { _px[i] = Ink; _holds[i] = Coast; }
                        continue;
                    }
                    if (_tidal[i])
                    {
                        bool brink = !Dry(x - 1, y) || !Dry(x + 1, y) || !Dry(x, y - 1) || !Dry(x, y + 1);
                        if (brink ? (x + y) % 3 == 0 : Scatter(x, y) % 9 == 0) _px[i] = Faint;
                        continue;
                    }
                    int best = Far * Far;
                    for (int dy = -Far; dy <= Far; dy++)
                        for (int dx = -Far; dx <= Far; dx++)
                        {
                            int d = dx * dx + dy * dy;
                            if (d < best && Dry(x + dx, y + dy)) best = d;
                        }
                    double off = Math.Sqrt(best);
                    if (off >= 2.5 && off < 3.5) _px[i] = Mix(Water, Faint, 0.55f);
                    else if (off >= 6 && off < 7) _px[i] = Mix(Water, Faint, 0.32f);
                    else if (off >= 11 && off < 12) _px[i] = Mix(Water, Faint, 0.17f);
                }
        }

        /// <summary>Small pen marks for what the ground is: dots for sand, tufts for marsh, ticks for rock.</summary>
        void Marks()
        {
            for (int y = 1; y < _h - 1; y++)
                for (int x = 1; x < _w - 1; x++)
                {
                    int i = y * _w + x;
                    if (!_land[i] || _holds[i] == Coast) continue;
                    int n = Scatter(x, y);
                    switch (_p.Ground[i])
                    {
                        case LocalMapGround.Sand: if (n % 11 == 0) _px[i] = Wood; break;
                        case LocalMapGround.Shingle: if (n % 7 == 0) _px[i] = Faint; break;
                        case LocalMapGround.Mud: if (n % 13 == 0) _px[i] = Faint; break;
                        case LocalMapGround.Rock:
                            if (x % 4 == (y % 8 < 4 ? 0 : 2) && y % 4 < 2) _px[i] = Shade;
                            break;
                        case LocalMapGround.Marsh:
                            int cx = x + y / 5 % 2 * 4;
                            if (y % 5 == 0 && cx % 8 < 3 || y % 5 == 1 && cx % 8 == 1) _px[i] = Faint;
                            break;
                    }
                }
        }

        /// <summary>Short strokes down the fall of the ground where it drops like a cliff.</summary>
        void Cliffs()
        {
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    int i = y * _w + x;
                    if (!_land[i] || _holds[i] == Coast) continue;
                    float gx = (Rise(x + 1, y) - Rise(x - 1, y)) * 0.5f, gy = (Rise(x, y + 1) - Rise(x, y - 1)) * 0.5f;
                    if (gx * gx + gy * gy < CliffFallMetres * CliffFallMetres) continue;
                    bool across = Math.Abs(gx) > Math.Abs(gy);
                    if ((across ? y : x) % 2 == 0) { _px[i] = Pencil; _holds[i] = Cliff; }
                }
        }

        // ---- roads, decks and buildings ----

        void Ways()
        {
            foreach (LocalMapWay way in _p.Ways)
                if (Edged(way)) Trace(way, (x, y, along) => Dab(x, y, Radius(way) + 1f, Pencil));
            foreach (LocalMapWay way in _p.Ways)
                if (Edged(way)) Trace(way, (x, y, along) => Dab(x, y, Radius(way), way.Kind == LocalMapWayKind.Road ? Edge : Beach));
            foreach (LocalMapWay way in _p.Ways)
                if (!Edged(way))
                    Trace(way, (x, y, along) =>
                    {
                        int i = y * _w + x;
                        if (_holds[i] == Lane || !_land[i] && !_tidal[i]) return;
                        _px[i] = along % 5f < 3f ? Pencil : _flat[i];
                    });
            // One footpath does not stop another, so they are marked only once all of them are drawn.
            foreach (LocalMapWay way in _p.Ways)
                if (!Edged(way)) Trace(way, (x, y, along) => { int i = y * _w + x; if (_holds[i] != Lane && (_land[i] || _tidal[i])) _holds[i] = Way; });
        }

        /// <summary>
        /// A road or a dug field that is only painted on the ground, with no line in data: its patch in the road's
        /// tone, and its edges in thin ink except where a drawn way already runs along it.
        /// </summary>
        void Trodden()
        {
            var worn = new bool[_land.Length];
            for (int i = 0; i < worn.Length; i++) worn[i] = _land[i] && _p.Ground[i] == LocalMapGround.Trodden;
            foreach (List<int> patch in Patches(worn, true))
            {
                if (patch.Count < LeastTrodden) { foreach (int i in patch) worn[i] = false; continue; }
                foreach (int i in patch) if (_holds[i] == Clear) _px[i] = _flat[i] = Beach;
            }
            for (int y = 1; y < _h - 1; y++)
                for (int x = 1; x < _w - 1; x++)
                {
                    int i = y * _w + x;
                    if (!_land[i] || worn[i] || _holds[i] != Clear) continue;
                    if (!worn[i - 1] && !worn[i + 1] && !worn[i - _w] && !worn[i + _w]) continue;
                    bool drawn = false;
                    for (int dy = -3; dy <= 3 && !drawn; dy++)
                        for (int dx = -3; dx <= 3 && !drawn; dx++) { byte on = _holds[Within(y + dy, _h) * _w + Within(x + dx, _w)]; drawn = on == Way || on == Lane; }
                    if (!drawn) _px[i] = Pencil;
                }
            for (int i = 0; i < worn.Length; i++) if (worn[i] && _holds[i] == Clear) _holds[i] = Way;      // words and trees keep off it
        }

        static bool Edged(LocalMapWay way) => way.Width >= LaneMetres;
        float Radius(LocalMapWay way) => Math.Max(0.6f, way.Width / _p.MetresPerPixel * 0.5f);

        void Trace(LocalMapWay way, Action<int, int, float> at)
        {
            float along = 0f;
            int lastX = int.MinValue, lastY = 0;
            for (int n = 1; n < way.Points.Length; n++)
            {
                float ax = Px(way.Points[n - 1].X), ay = Py(way.Points[n - 1].Y), bx = Px(way.Points[n].X), by = Py(way.Points[n].Y);
                float length = (float)Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                int steps = Math.Max(1, (int)Math.Ceiling(length * 2f));
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    int x = (int)Math.Floor(ax + (bx - ax) * t), y = (int)Math.Floor(ay + (by - ay) * t);
                    if (x == lastX && y == lastY) continue;
                    lastX = x; lastY = y;
                    if (x >= 0 && y >= 0 && x < _w && y < _h) at(x, y, along + length * t);
                }
                along += length;
            }
        }

        void Dab(int cx, int cy, float r, int colour)
        {
            int reach = (int)Math.Ceiling(r);
            for (int dy = -reach; dy <= reach; dy++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (dx * dx + dy * dy > r * r || x < 0 || y < 0 || x >= _w || y >= _h) continue;
                    int i = y * _w + x;
                    if (!_land[i] && !_tidal[i]) continue;
                    _px[i] = colour;
                    _holds[i] = Lane;
                    if (colour != Pencil) _flat[i] = colour;
                }
        }

        void Shapes(List<LocalMapShape> shapes, byte holds)
        {
            foreach (LocalMapShape shape in shapes)
            {
                List<int> inside = Fill(shape.Corners);
                if (inside.Count == 0) continue;
                var set = new HashSet<int>(inside);
                bool walk = holds == Deck && Boardwalk(shape.Corners);
                // Only a place that has its name on this sheet is coloured.
                byte mark = holds == Building && shape.Named && _p.Signs.Exists(s => set.Contains((int)Py(s.At.Y) * _w + (int)Px(s.At.X))) ? Named : holds;
                if (holds == Building)
                    foreach (int i in inside)      // its shadow, one pixel down and to the right
                    {
                        int x = i % _w + 1, y = i / _w - 1;
                        if (x < _w && y >= 0 && !set.Contains(y * _w + x) && (_holds[y * _w + x] == Clear || _holds[y * _w + x] == Way || _holds[y * _w + x] == Lane)) _px[y * _w + x] = Shade;
                    }
                foreach (int i in inside)
                {
                    int x = i % _w, y = i / _w;
                    bool rim = x == 0 || y == 0 || x == _w - 1 || y == _h - 1 ||
                               !set.Contains(i - 1) || !set.Contains(i + 1) || !set.Contains(i - _w) || !set.Contains(i + _w);
                    _px[i] = walk ? Faint : rim ? Ink : holds == Deck ? (x % 3 == 0 ? Wood : Beach) : mark == Named ? Red : Wood;
                    _holds[i] = mark;
                }
            }
        }

        /// <summary>A long narrow deck that runs aslant would be nothing but its own outline.</summary>
        static bool Boardwalk(LocalMapPoint[] c)
        {
            const float Narrow = 3f;
            float twice = 0f, longest = 0f, aslant = 0f;
            for (int a = 0, b = c.Length - 1; a < c.Length; b = a++)
            {
                float dx = c[a].X - c[b].X, dy = c[a].Y - c[b].Y, length = (float)Math.Sqrt(dx * dx + dy * dy);
                twice += c[b].X * c[a].Y - c[a].X * c[b].Y;
                if (length > longest) { longest = length; aslant = Math.Min(Math.Abs(dx), Math.Abs(dy)); }
            }
            return longest > 0f && Math.Abs(twice) * 0.5f / longest < Narrow && aslant > 1f;
        }

        /// <summary>A named place that is no building and no deck (a counter in the open, a wreck) gets a small mark.</summary>
        void Spots()
        {
            foreach (LocalMapSign sign in _p.Signs)
            {
                int cx = (int)Px(sign.At.X), cy = (int)Py(sign.At.Y);
                Box own = OwnBox(sign);
                if (own.W != 5 || own.H != 5 || own.X != cx - 2 || _holds[Within(cy, _h) * _w + Within(cx, _w)] >= Building && _holds[Within(cy, _h) * _w + Within(cx, _w)] <= Deck) continue;
                for (int y = own.Y; y < own.Y + 5; y++)
                    for (int x = own.X; x < own.X + 5; x++)
                    {
                        bool rim = x == own.X || y == own.Y || x == own.X + 4 || y == own.Y + 4;
                        Set(x, y, rim ? Ink : Red);
                        if (x >= 0 && y >= 0 && x < _w && y < _h) _holds[y * _w + x] = Named;
                    }
            }
        }

        List<int> Fill(LocalMapPoint[] corners)
        {
            var found = new List<int>();
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (LocalMapPoint c in corners)
            {
                x0 = Math.Min(x0, Px(c.X)); x1 = Math.Max(x1, Px(c.X));
                y0 = Math.Min(y0, Py(c.Y)); y1 = Math.Max(y1, Py(c.Y));
            }
            // Nothing is drawn smaller than three pixels, or it would be only its own outline.
            bool small = x1 - x0 < 3f || y1 - y0 < 3f;
            if (small)
            {
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f;
                float rx = Math.Max(1.5f, (x1 - x0) * 0.5f), ry = Math.Max(1.5f, (y1 - y0) * 0.5f);
                x0 = mx - rx; x1 = mx + rx; y0 = my - ry; y1 = my + ry;
            }
            for (int y = Math.Max(0, (int)Math.Floor(y0)); y <= Math.Min(_h - 1, (int)Math.Floor(y1)); y++)
                for (int x = Math.Max(0, (int)Math.Floor(x0)); x <= Math.Min(_w - 1, (int)Math.Floor(x1)); x++)
                {
                    float cx = x + 0.5f, cy = y + 0.5f;
                    bool inside = small && cx >= x0 && cx < x1 && cy >= y0 && cy < y1;
                    if (!small)
                        for (int a = 0, b = corners.Length - 1; a < corners.Length; b = a++)
                        {
                            float ay = Py(corners[a].Y), by = Py(corners[b].Y), ax = Px(corners[a].X), bx = Px(corners[b].X);
                            if (ay > cy != by > cy && cx < (bx - ax) * (cy - ay) / (by - ay) + ax) inside = !inside;
                        }
                    if (inside) found.Add(y * _w + x);
                }
            return found;
        }

        static readonly string[] Spruce = { "..#..", ".#o#.", ".#o#.", "#ooo#", "#####", "..#.." };
        static readonly string[] Broadleaf = { ".###.", "#ooo#", "#ooo#", "#ooo#", ".###.", "..#.." };

        void Trees()
        {
            var put = new List<LocalMapPoint>();
            foreach (LocalMapTree tree in _p.Trees)
            {
                int x = (int)Px(tree.At.X), y = (int)Py(tree.At.Y);
                if (x < Frame + 4 || y < Frame + 4 || x >= _w - Frame - 4 || y >= _h - Frame - 7) continue;
                if (put.Exists(o => Math.Abs(o.X - x) < TreeSpacing && Math.Abs(o.Y - y) < TreeSpacing)) continue;
                var box = new Box(x - 2, y, 5, 6);
                if (_kept.Exists(k => k.Meets(box, 1))) continue;
                bool clear = true;
                for (int dy = 0; dy < 6 && clear; dy++)
                    for (int dx = -2; dx <= 2 && clear; dx++) clear = _holds[(y + dy) * _w + x + dx] == Clear && _land[(y + dy) * _w + x + dx];
                if (!clear) continue;
                put.Add(new LocalMapPoint(x, y));
                Stamp(tree.Pointed ? Spruce : Broadleaf, x - 2, y + 5, Faint, Leaf);
            }
        }

        // ---- the signs ----

        sealed class Spot
        {
            public Box Box;
            public float Cost, Gap;
            public int FromX, FromY, ToX, ToY;
            /// <summary>Far enough from its place that a line joins the two.</summary>
            public bool Led;
        }

        Spot[] _spots;

        static int TextWidth(string s) => string.IsNullOrEmpty(s) ? 0 : s.Length * 5 - 1;
        static int SignWidth(LocalMapSign s) => LocalMapSigns.Size + (s.Also >= 0 ? LocalMapSigns.Size + 2 : 0) + 3 + TextWidth(s.Name);

        // The signs that are numbers on the sheet and rows in its list.
        readonly List<int> _numbered = new List<int>();
        readonly Dictionary<int, Box> _tags = new Dictionary<int, Box>();
        readonly Dictionary<int, Spot> _tagLines = new Dictionary<int, Spot>();
        Box _list;

        /// <summary>Adds the places whose words found no room near enough. False when there is none to add.</summary>
        bool TooFar(List<int> numbered)
        {
            if (numbered.Count == 0 && Array.TrueForAll(_spots, s => s != null && s.Gap <= LongestLine)) return false;
            int before = numbered.Count;
            for (int n = 0; n < _spots.Length; n++)
                if (!numbered.Contains(n) && _p.Signs[n].Live == null && (_spots[n] == null || _spots[n].Gap > LongLine)) numbered.Add(n);
            // From the top of the sheet down, and from left to right, so a number is soon found.
            numbered.Sort((a, b) =>
            {
                int rowA = (int)Py(_p.Signs[a].At.Y) / 12, rowB = (int)Py(_p.Signs[b].At.Y) / 12;
                return rowA != rowB ? rowB.CompareTo(rowA) : _p.Signs[a].At.X.CompareTo(_p.Signs[b].At.X);
            });
            return numbered.Count > before;
        }
        const int ListRow = 11;

        void PlaceList()
        {
            if (_numbered.Count == 0) return;
            int widest = 0;
            foreach (int n in _numbered) widest = Math.Max(widest, SignWidth(_p.Signs[n]));
            Box box = BarePlace(widest + 13 + 8, _numbered.Count * ListRow + 5);
            _kept.Add(box);
            _list = box;
            for (int row = 0; row < _numbered.Count; row++)
            {
                LocalMapSign s = _p.Signs[_numbered[row]];
                s.Number = row + 1;
                s.WordsX = box.X + 4 + 13; s.WordsY = box.Y + box.H - 4 - LocalMapSigns.Size - row * ListRow;
                s.WordsWidth = SignWidth(s); s.WordsHeight = LocalMapSigns.Size;
            }
        }

        /// <summary>A number stands in its own building where that is large enough, or else on bare ground beside it.</summary>
        void PlaceTags()
        {
            var tags = new Box?[_numbered.Count];
            for (int row = 0; row < _numbered.Count; row++)
            {
                int n = _numbered[row], w = row >= 9 ? 9 : 4, h = 7;
                Box own = OwnBox(_p.Signs[n]);
                bool deck = _holds[Within(own.Y + own.H / 2, _h) * _w + Within(own.X + own.W / 2, _w)] == Deck;
                if (!deck && own.W >= w + 4 && own.H >= h + 2) { _tags[n] = new Box(own.X + (own.W - w) / 2, own.Y + (own.H - h) / 2, w, h); continue; }
                Spot best = null;
                int cx = own.X + own.W / 2, cy = own.Y + own.H / 2;
                for (int y = Math.Max(Frame + Margin, own.Y - 40); y <= Math.Min(_h - Frame - Margin - h, own.Y + own.H + 40); y++)
                    for (int x = Math.Max(Frame + Margin, own.X - 40); x <= Math.Min(_w - Frame - Margin - w, own.X + own.W + 40); x++)
                    {
                        var box = new Box(x, y, w, h);
                        if (Inked(x - 1, y - 1, w + 2, h + 2) || box.Meets(own, 1) || _kept.Exists(k => k.Meets(box, 2))) continue;
                        // Two numbers side by side would read as one.
                        if (Array.Exists(tags, t => t.HasValue && new Box(t.Value.X - 5, t.Value.Y, t.Value.W + 10, t.Value.H).Meets(box, 1))) continue;
                        int gapX = Math.Max(0, Math.Max(own.X - (x + w), x - (own.X + own.W))), gapY = Math.Max(0, Math.Max(own.Y - (y + h), y - (own.Y + own.H)));
                        float cost = (float)Math.Sqrt(gapX * gapX + gapY * gapY) + (Math.Abs(x + w / 2 - cx) + Math.Abs(y + h / 2 - cy)) * 0.1f;
                        if (best == null || cost < best.Cost)
                            best = new Spot { Box = box, Cost = cost, Gap = Math.Max(gapX, gapY), Led = gapX > 3 || gapY > 3, FromX = Math.Min(Math.Max(cx, x), x + w - 1), FromY = y > cy ? y - 2 : y + h + 1, ToX = cx, ToY = cy };
                    }
                if (best == null) { _report.Append("NO ROOM for the number of ").Append(_p.Signs[n].Name).Append('\n'); continue; }
                _tags[n] = best.Box;
                tags[row] = best.Box;
                _kept.Add(best.Box);
                if (best.Led) _tagLines[n] = best;
            }
        }

        /// <summary>Any line, wall or deck here? The plain ground of a yard or a road is free for a number.</summary>
        bool Inked(int x, int y, int w, int h)
        {
            for (int b = Math.Max(0, y); b < Math.Min(_h, y + h); b++)
                for (int a = Math.Max(0, x); a < Math.Min(_w, x + w); a++)
                {
                    byte on = _holds[b * _w + a];
                    int c = _px[b * _w + a];
                    if (on == Building || on == Named || on == Deck || c == Ink || c == Pencil || c == Faint) return true;
                }
            return false;
        }

        void DrawNumbers()
        {
            if (_numbered.Count == 0) return;
            for (int y = 0; y < _list.H; y++)
                for (int x = 0; x < _list.W; x++)
                    Set(_list.X + x, _list.Y + y, x == 0 || y == 0 || x == _list.W - 1 || y == _list.H - 1 ? Pencil : Paper);
            for (int row = 0; row < _numbered.Count; row++)
            {
                int n = _numbered[row];
                LocalMapSign s = _p.Signs[n];
                string number = (row + 1).ToString(CultureInfo.InvariantCulture);
                int top = s.WordsY + LocalMapSigns.Size - 1;
                Words(number, s.WordsX - 4 - TextWidth(number), top - 1, Ink);
                Row(s, s.WordsX, top);
                if (!_tags.TryGetValue(n, out Box tag)) continue;
                (s.TagX, s.TagY, s.TagWidth, s.TagHeight) = (tag.X, tag.Y, tag.W, tag.H);
                bool inside = tag.Meets(OwnBox(s), 0);
                if (_tagLines.TryGetValue(n, out Spot line))
                {
                    Box own = OwnBox(s);
                    Walk(line, (x, y) => { if (x <= own.X || y <= own.Y || x >= own.X + own.W - 1 || y >= own.Y + own.H - 1) _px[y * _w + x] = Ink; });
                }
                // The lines of the sea make way for a number; it stands on nothing else that is drawn.
                for (int y = -1; y <= tag.H && !inside; y++)
                    for (int x = -1; x <= tag.W; x++)
                        if (!Inked(tag.X + x, tag.Y + y, 1, 1)) Bare(tag.X + x, tag.Y + y);
                Words(number, tag.X, tag.Y + tag.H - 1, inside ? Paper : Ink);
            }
        }

        void Row(LocalMapSign s, int x, int top)
        {
            x = Icon(s.Kind, x, top) + 2;
            if (s.Also >= 0) x = Icon(s.Also, x, top) + 2;
            Words(s.Name, x + 1, top - 1, Ink);
        }

        void Report()
        {
            for (int n = 0; n < _spots.Length; n++)
            {
                LocalMapSign s = _p.Signs[n];
                if (_numbered.Contains(n)) { _report.AppendFormat(CultureInfo.InvariantCulture, "{0} at {1:0.0}, {2:0.0}; number {3}\n", s.Name, s.At.X, s.At.Y, s.Number); continue; }
                if (_spots[n] == null) { _report.Append("NO ROOM for ").Append(s.Name).Append('\n'); continue; }
                Box box = _spots[n].Box;
                s.WordsX = box.X; s.WordsY = box.Y; s.WordsWidth = box.W; s.WordsHeight = box.H;
                _report.AppendFormat(CultureInfo.InvariantCulture, "{0} at {1:0.0}, {2:0.0}; words at {3}, {4}{5}\n",
                                     s.Name, s.At.X, s.At.Y, box.X, box.Y, _spots[n].Led ? " with a line" : "");
            }
        }

        /// <summary>Finds each sign's words a bare spot near its place. The order matters, so many orders are tried
        /// (always the same ones) and the best whole sheet is kept.</summary>
        void PlaceSigns()
        {
            var spots = new List<Spot>[_p.Signs.Count];
            for (int n = 0; n < spots.Length; n++) spots[n] = _numbered.Contains(n) ? new List<Spot>() : SpotsFor(_p.Signs[n]);
            _spots = new Spot[spots.Length];
            var random = new Random(7);
            var order = new int[spots.Length];
            for (int n = 0; n < order.Length; n++) order[n] = n;
            float best = float.MaxValue;
            for (int attempt = 0; attempt < 600; attempt++)
            {
                for (int n = order.Length - 1; n > 0; n--)
                {
                    int k = random.Next(n + 1), t = order[n];
                    order[n] = order[k]; order[k] = t;
                }
                var chosen = new Spot[spots.Length];
                float total = 0f;
                foreach (int n in order)
                {
                    Spot pick = null;
                    float cost = float.MaxValue;
                    foreach (Spot spot in spots[n])
                    {
                        if (spot.Cost >= cost) break;
                        float c = spot.Cost;
                        foreach (Spot other in chosen)
                        {
                            if (other == null) continue;
                            if (spot.Box.Meets(other.Box, BetweenWords)) { c = float.MaxValue; break; }
                            if (spot.Led && Crosses(spot, other.Box) || other.Led && Crosses(other, spot.Box)) c += 400f;
                            if (spot.Led && other.Led) c += Cross(spot, other) ? 120f : Near(spot, other) ? 15f : 0f;
                        }
                        if (c < cost) { cost = c; pick = spot; }
                    }
                    chosen[n] = pick;
                    total += pick != null ? cost : _numbered.Contains(n) ? 0f : 1000f;
                    if (total >= best) break;
                }
                if (total < best) { best = total; _spots = chosen; }
            }
            foreach (Spot spot in _spots) if (spot != null) _kept.Add(spot.Box);
        }

        /// <summary>
        /// Every place this sign's words may stand. <b>Words never touch a road, a path, a building, a deck, the
        /// shore line or a cliff</b>, nor come nearer than <see cref="Bared"/> pixels to any of them; where there is no such place beside the
        /// thing itself, they stand further off, often over the sea, and a line joins the two.
        /// </summary>
        List<Spot> SpotsFor(LocalMapSign sign)
        {
            int w = SignWidth(sign), h = LocalMapSigns.Size;
            // The pixels of the thing the sign names: the words keep clear of it and the line reaches it.
            Box own = OwnBox(sign);
            int cx = own.X + own.W / 2, cy = own.Y + own.H / 2;
            var others = new List<Box>();
            foreach (LocalMapShape shape in _p.Buildings)
            {
                Box b = Around(Fill(shape.Corners));
                if (b.W > 0 && (b.X != own.X || b.Y != own.Y)) others.Add(b);
            }
            var found = new List<Spot>();
            int inset = Frame + Margin;
            for (int y = inset; y <= _h - inset - h; y += 2)
                for (int x = inset; x <= _w - inset - w; x += 2)
                {
                    if (Drawn(x - Bared, y - Bared, w + 2 * Bared, h + 2 * Bared) > 0) continue;
                    var box = new Box(x, y, w, h);
                    if (box.Meets(own, 1) || _kept.Exists(k => k.Meets(box, BetweenWords))) continue;
                    int gapX = Math.Max(0, Math.Max(own.X - (x + w), x - (own.X + own.W)));
                    int gapY = Math.Max(0, Math.Max(own.Y - (y + h), y - (own.Y + own.H)));
                    float gap = (float)Math.Sqrt(gapX * gapX + gapY * gapY);
                    var spot = new Spot { Box = box, Gap = gap, Cost = gap + Math.Abs(x + w * 0.5f - cx) * 0.06f, Led = gap > 4f };
                    if (spot.Led)
                    {
                        spot.FromX = gapY == 0 ? (x > cx ? x - 1 - Bared : x + w + Bared) : Math.Min(Math.Max(cx, x + 2), x + w - 3);
                        spot.FromY = gapY == 0 ? y + h / 2 : y > cy ? y - 1 - Bared : y + h + Bared;
                        spot.ToX = cx;
                        spot.ToY = cy;
                        spot.Cost += 4f;
                    }
                    // Words close to another building would seem to name that one.
                    foreach (Box b in others)
                        if (box.Meets(b, Apart)) spot.Cost += WrongHouse;
                    found.Add(spot);
                }
            found.Sort((a, b) => a.Cost.CompareTo(b.Cost));
            if (found.Count > MostSpots) found.RemoveRange(MostSpots, found.Count - MostSpots);
            foreach (Spot spot in found)
            {
                if (!spot.Led) continue;
                byte over = Clear;
                Walk(spot, (px, py) =>
                {
                    if (px >= own.X - 1 && py >= own.Y - 1 && px <= own.X + own.W && py <= own.Y + own.H) return;
                    byte on = _holds[py * _w + px];
                    if (on == Building || on == Named) spot.Cost += OverHouse;
                    if (on != over) spot.Cost += on == Way ? OverPath : on == Lane ? OverLane : 0f;
                    over = on;
                });
            }
            found.Sort((a, b) => a.Cost.CompareTo(b.Cost));
            return found;
        }

        public const int Bared = 2;
        const int MostSpots = 6000, BetweenWords = 5;
        int[] _sums;

        /// <summary>How many pixels in this rectangle something drawn stands on.</summary>
        int Drawn(int x, int y, int w, int h)
        {
            int W = _w + 1;
            if (_sums == null)
            {
                _sums = new int[W * (_h + 1)];
                for (int b = 0; b < _h; b++)
                    for (int a = 0; a < _w; a++)
                        _sums[(b + 1) * W + a + 1] = _sums[b * W + a + 1] + _sums[(b + 1) * W + a] - _sums[b * W + a] + (_holds[b * _w + a] != Clear ? 1 : 0);
            }
            return _sums[(y + h) * W + x + w] - _sums[y * W + x + w] - _sums[(y + h) * W + x] + _sums[y * W + x];
        }
        Box OwnBox(LocalMapSign sign)
        {
            int x = (int)Px(sign.At.X), y = (int)Py(sign.At.Y);
            foreach (List<LocalMapShape> shapes in new[] { _p.Buildings, _p.Decks })
                foreach (LocalMapShape shape in shapes)
                {
                    if (!shape.Named) continue;
                    List<int> pixels = Fill(shape.Corners);
                    if (!pixels.Contains(y * _w + x)) continue;
                    return Around(pixels);
                }
            return new Box(x - 2, y - 2, 5, 5);
        }

        Box Around(List<int> pixels)
        {
            int x0 = _w, x1 = -1, y0 = _h, y1 = -1;
            foreach (int i in pixels)
            {
                x0 = Math.Min(x0, i % _w); x1 = Math.Max(x1, i % _w);
                y0 = Math.Min(y0, i / _w); y1 = Math.Max(y1, i / _w);
            }
            return new Box(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        void Walk(Spot s, Action<int, int> at)
        {
            int steps = Math.Max(1, Math.Max(Math.Abs(s.ToX - s.FromX), Math.Abs(s.ToY - s.FromY)));
            for (int n = 0; n <= steps; n++)
            {
                int x = s.FromX + (int)Math.Round((s.ToX - s.FromX) * n / (double)steps);
                int y = s.FromY + (int)Math.Round((s.ToY - s.FromY) * n / (double)steps);
                if (x >= 0 && y >= 0 && x < _w && y < _h) at(x, y);
            }
        }

        bool Crosses(Spot line, Box box)
        {
            bool hit = false;
            Walk(line, (x, y) => hit |= x >= box.X - Bared && y >= box.Y - Bared && x < box.X + box.W + Bared && y < box.Y + box.H + Bared);
            return hit;
        }

        static bool Cross(Spot a, Spot b)
        {
            int Side(Spot s, int x, int y) => Math.Sign((long)(s.ToX - s.FromX) * (y - s.FromY) - (long)(s.ToY - s.FromY) * (x - s.FromX));
            return Side(a, b.FromX, b.FromY) != Side(a, b.ToX, b.ToY) && Side(b, a.FromX, a.FromY) != Side(b, a.ToX, a.ToY);
        }

        /// <summary>Two lines so close that one could be taken for the other.</summary>
        static bool Near(Spot a, Spot b)
        {
            const float Close = 8f;
            float Off(Spot s, int x, int y)
            {
                float rx = s.ToX - s.FromX, ry = s.ToY - s.FromY, long2 = rx * rx + ry * ry;
                float t = long2 > 0f ? Math.Max(0f, Math.Min(1f, ((x - s.FromX) * rx + (y - s.FromY) * ry) / long2)) : 0f;
                float dx = s.FromX + rx * t - x, dy = s.FromY + ry * t - y;
                return dx * dx + dy * dy;
            }
            return Math.Min(Math.Min(Off(a, b.FromX, b.FromY), Off(a, b.ToX, b.ToY)), Math.Min(Off(b, a.FromX, a.FromY), Off(b, a.ToX, a.ToY))) < Close * Close;
        }

        /// <summary>The signs that are not always true (where the player sleeps): their room is kept on the sheet, and
        /// each is a small picture of its own that the notebook lays on while it is true.</summary>
        void LiveSigns()
        {
            var sheet = (int[])_px.Clone();
            DrawSigns(true);
            foreach (LocalMapSign s in _p.Signs)
            {
                if (s.Live == null || _spots[_p.Signs.IndexOf(s)] is not { } spot) continue;
                Box own = OwnBox(s);
                int x0 = spot.Box.X, y0 = spot.Box.Y, x1 = x0 + spot.Box.W - 1, y1 = y0 + spot.Box.H - 1;
                if (spot.Led) { x0 = Math.Min(x0, own.X); y0 = Math.Min(y0, own.Y); x1 = Math.Max(x1, own.X + own.W - 1); y1 = Math.Max(y1, own.Y + own.H - 1); }
                s.LiveX = x0; s.LiveY = y0; s.LiveWidth = x1 - x0 + 1; s.LiveHeight = y1 - y0 + 1;
                s.LivePixels = new int[s.LiveWidth * s.LiveHeight];
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        s.LivePixels[(y - y0) * s.LiveWidth + x - x0] = _px[y * _w + x] == sheet[y * _w + x] ? -1 : _px[y * _w + x];
            }
            Array.Copy(sheet, _px, sheet.Length);
        }

        void DrawSigns(bool live)
        {
            for (int n = 0; n < _spots.Length; n++)
            {
                if (_spots[n] == null || !_spots[n].Led || _p.Signs[n].Live != null != live) continue;
                Box own = OwnBox(_p.Signs[n]);
                Walk(_spots[n], (x, y) =>
                {
                    if (x > own.X && y > own.Y && x < own.X + own.W - 1 && y < own.Y + own.H - 1) return;
                    _px[y * _w + x] = Ink;
                });
            }
            for (int n = 0; n < _spots.Length; n++)
            {
                if (_spots[n] == null || _p.Signs[n].Live != null != live) continue;
                LocalMapSign s = _p.Signs[n];
                Box box = _spots[n].Box;
                for (int dy = -1; dy <= box.H; dy++) for (int dx = -1; dx <= box.W; dx++) Bare(box.X + dx, box.Y + dy);
                Row(s, box.X, box.Y + LocalMapSigns.Size - 1);
            }
        }

        int Icon(int kind, int x, int top)
        {
            Stamp(LocalMapSigns.For(kind), x, top, Ink, Red);
            return x + LocalMapSigns.Size;
        }

        /// <summary>Rubs out whatever was drawn there, down to the paper or the water, so words stay readable.</summary>
        void Bare(int x, int y)
        {
            if (x >= 0 && y >= 0 && x < _w && y < _h) _px[y * _w + x] = _flat[y * _w + x];
        }

        void Words(string s, int x, int top, int colour)
        {
            for (int n = 0; n < s.Length; n++)
            {
                if (!_p.Letters.TryGetValue(s[n], out bool[] bits)) continue;
                for (int r = 0; r < 8; r++)
                    for (int c = 0; c < 4; c++)
                        if (bits[r * 4 + c]) Set(x + n * 5 + c, top - r, colour);
            }
        }
        void Stamp(string[] rows, int x, int top, int ink, int second)
        {
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length; c++)
                    if (rows[r][c] != '.') Set(x + c, top - r, rows[r][c] == '#' ? ink : second);
        }

        // ---- the key, the scale and the frame ----

        static readonly string[] NorthArrow =
            { "...#...", "..###..", ".#.#.#.", "#..#..#", "...#...", "...#...", "...#..." };

        void KeyAndScale()
        {
            var kinds = new List<int>();
            foreach (LocalMapSign s in _p.Signs)
            {
                if (!kinds.Contains(s.Kind)) kinds.Add(s.Kind);
                if (s.Also >= 0 && !kinds.Contains(s.Also)) kinds.Add(s.Also);
            }
            // A drawing whose signs all say the word themselves ("School", "Post office") needs no line in the key.
            kinds.RemoveAll(k => !_p.KindWords.ContainsKey(k) || _p.Signs.TrueForAll(s =>
                s.Also != k && (s.Kind != k || s.Name.IndexOf(_p.KindWords[k], StringComparison.OrdinalIgnoreCase) >= 0)));
            kinds.Sort();
            if (kinds.Count > 0)
            {
                // Two columns once there are more than five, each as wide as its own words.
                const int Row = 11, Gap = 7;
                int deep = kinds.Count > 5 ? (kinds.Count + 1) / 2 : kinds.Count;
                int WidthOf(int from)
                {
                    int widest = 0;
                    for (int n = from; n < Math.Min(from + deep, kinds.Count); n++) widest = Math.Max(widest, TextWidth(_p.KindWords[kinds[n]]));
                    return widest == 0 ? 0 : LocalMapSigns.Size + 4 + widest;
                }
                int first = WidthOf(0), second = WidthOf(deep);
                Box key = Corner(first + (second > 0 ? Gap + second : 0) + 8, deep * Row + 5, true);
                for (int y = key.Y; y < key.Y + key.H; y++)
                    for (int x = key.X; x < key.X + key.W; x++)
                        Set(x, y, x == key.X || y == key.Y || x == key.X + key.W - 1 || y == key.Y + key.H - 1 ? Pencil : Paper);
                for (int n = 0; n < kinds.Count; n++)
                {
                    int left = key.X + 4 + (n < deep ? 0 : first + Gap), top = key.Y + key.H - 5 - n % deep * Row;
                    Stamp(LocalMapSigns.For(kinds[n]), left, top, Ink, Red);
                    Words(_p.KindWords[kinds[n]], left + LocalMapSigns.Size + 4, top - 1, Ink);
                }
            }
            int metres = 10;
            foreach (int m in new[] { 20, 50, 100, 200, 500 }) if (m / _p.MetresPerPixel <= 70f) metres = m;
            int bar = (int)Math.Round(metres / _p.MetresPerPixel);
            Box scale = Corner(bar + 20, 21);
            int start = scale.X + 2, foot = scale.Y + 3;
            for (int x = 0; x <= bar; x++)
                for (int y = 0; y < 4; y++)
                    if (y == 0 || y == 3 || x == 0 || x == bar || x < bar / 2) Set(start + x, foot + y, Ink);
            Words(metres + " m", start, foot + 13, Ink);
            Words("N", start + bar + 8, foot + 16, Ink);
            Stamp(NorthArrow, start + bar + 6, foot + 8, Ink, Ink);
        }

        /// <summary>Where this sheet lies among the region's others: the whole shore, small, and every sheet's frame on
        /// it with its number, this one filled in.</summary>
        void KeyOfSheets()
        {
            if (_p.Sheets.Count < 2) return;
            int w = _p.WholeWidth, h = _p.WholeHeight;
            Box key = Corner(w + 4, h + 4);
            for (int y = 0; y < key.H; y++)
                for (int x = 0; x < key.W; x++)
                {
                    bool rim = x == 0 || y == 0 || x == key.W - 1 || y == key.H - 1;
                    bool land = !rim && x >= 2 && y >= 2 && x < w + 2 && y < h + 2 && _p.WholeLand[(y - 2) * w + x - 2];
                    Set(key.X + x, key.Y + y, rim ? Pencil : land ? Paper : Water);
                }
            for (int pass = 0; pass < 2; pass++)
                for (int n = 0; n < _p.Sheets.Count; n++)
                {
                    if (n == _p.Sheet != (pass == 1)) continue;
                    LocalMapPoint at = _p.Sheets[n];
                    int x0 = key.X + 2 + (int)Math.Round((at.X - _p.WholeOrigin.X) / _p.WholeScale), y0 = key.Y + 2 + (int)Math.Round((at.Y - _p.WholeOrigin.Y) / _p.WholeScale);
                    int across = (int)Math.Round(_w * _p.MetresPerPixel / _p.WholeScale), up = (int)Math.Round(_h * _p.MetresPerPixel / _p.WholeScale);
                    for (int y = 0; y < up; y++)
                        for (int x = 0; x < across; x++)
                        {
                            bool rim = x == 0 || y == 0 || x == across - 1 || y == up - 1;
                            if (x0 + x <= key.X || y0 + y <= key.Y || x0 + x >= key.X + key.W - 1 || y0 + y >= key.Y + key.H - 1) continue;
                            if (rim) Set(x0 + x, y0 + y, pass == 1 ? Ink : Faint);
                            else if (pass == 1) Set(x0 + x, y0 + y, Red);
                        }
                    // Its number stands where the fewest other frames run.
                    int bestX = x0 + across / 2 - 2, bestY = y0 + up / 2 - 3;
                    float least = float.MaxValue;
                    for (int y = y0 + 2; y <= y0 + up - 9 && pass == 0; y++)
                        for (int x = x0 + 2; x <= x0 + across - 6; x++)
                        {
                            if (x <= key.X + 1 || y <= key.Y + 1 || x + 5 >= key.X + key.W || y + 8 >= key.Y + key.H) continue;
                            float cost = 0.1f * (Math.Abs(x - (x0 + across / 2 - 2)) + Math.Abs(y - (y0 + up / 2 - 3)));
                            for (int o = 0; o < _p.Sheets.Count; o++)
                            {
                                if (o == n) continue;
                                int ox = key.X + 2 + (int)Math.Round((_p.Sheets[o].X - _p.WholeOrigin.X) / _p.WholeScale), oy = key.Y + 2 + (int)Math.Round((_p.Sheets[o].Y - _p.WholeOrigin.Y) / _p.WholeScale);
                                bool meets = x - 1 < ox + across && x + 5 > ox && y - 1 < oy + up && y + 8 > oy;
                                bool within = x - 1 > ox && x + 5 < ox + across - 1 && y - 1 > oy && y + 8 < oy + up - 1;
                                if (meets) cost += o == _p.Sheet ? 1000f : within ? 5f : 100f;
                            }
                            if (cost < least) { least = cost; bestX = x; bestY = y; }
                        }
                    Words((n + 1).ToString(CultureInfo.InvariantCulture), bestX, bestY + 6, pass == 1 ? Paper : Ink);
                }
        }

        /// <summary>A place for a key, taken at once.</summary>
        Box Corner(int w, int h, bool underTheList = false)
        {
            Box box = BarePlace(w, h);
            // Under the list of numbers it is read with it, wherever that hides no place.
            if (underTheList && _numbered.Count > 0)
                foreach (int x in new[] { _list.X, _list.X + _list.W - w })
                {
                    var under = new Box(x, _list.Y - h - 2, w, h);
                    if (under.X < Frame + Margin || under.Y < Frame + Margin || _kept.Exists(k => k.Meets(under, 0)) || Hides(under)) continue;
                    box = under;
                    break;
                }
            _kept.Add(box);
            return box;
        }

        bool Hides(Box box)
        {
            for (int y = box.Y; y < box.Y + box.H; y++)
                for (int x = box.X; x < box.X + box.W; x++)
                    if (_holds[y * _w + x] == Named || _holds[y * _w + x] == Building) return true;
            return false;
        }

        /// <summary>Where a box of this size covers the least of the drawing, near a corner of the sheet if it can be:
        /// open water before land, land before a road, and never a named place while there is anywhere else.</summary>
        Box BarePlace(int w, int h)
        {
            const int NearASign = 45;
            var busy = new List<Box>();
            foreach (LocalMapSign s in _p.Signs) busy.Add(new Box((int)Px(s.At.X) - NearASign, (int)Py(s.At.Y) - NearASign, 2 * NearASign, 2 * NearASign));
            int W = _w + 1;
            var sums = new long[W * (_h + 1)];
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    int i = y * _w + x;
                    byte on = _holds[i];
                    int worth = on == Named ? 4000 : on == Building || on == Deck ? 400 : on == Lane ? 40 : on == Way || on == Coast ? 25 : _land[i] ? 1 : 0;
                    // The ground round the named places is kept for their words.
                    if (worth < 3 && busy.Exists(b => x >= b.X && y >= b.Y && x < b.X + b.W && y < b.Y + b.H)) worth = 3;
                    sums[(y + 1) * W + x + 1] = sums[y * W + x + 1] + sums[(y + 1) * W + x] - sums[y * W + x] + worth;
                }
            int e = Frame + Margin, right = _w - e - w, top = _h - e - h;
            var best = new Box(e, e, w, h);
            float least = float.MaxValue;
            for (int y = e; y <= top; y++)
                for (int x = e; x <= right; x++)
                {
                    var box = new Box(x, y, w, h);
                    long under = sums[(y + h) * W + x + w] - sums[y * W + x + w] - sums[(y + h) * W + x] + sums[y * W + x];
                    float cost = under + 12f * (Math.Min(x - e, right - x) + Math.Min(y - e, top - y));
                    if (cost >= least || _kept.Exists(k => k.Meets(box, 2))) continue;
                    least = cost;
                    best = box;
                }
            return best;
        }
        void DrawFrame()
        {
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    int d = Math.Min(Math.Min(x, y), Math.Min(_w - 1 - x, _h - 1 - y));
                    if (d < Frame) _px[y * _w + x] = d == Frame - 1 ? Ink : Paper;
                }
        }

        // ---- small things ----

        float Px(float worldX) => (worldX - _p.Origin.X) / _p.MetresPerPixel;
        float Py(float worldY) => (worldY - _p.Origin.Y) / _p.MetresPerPixel;
        void Set(int x, int y, int colour) { if (x >= 0 && y >= 0 && x < _w && y < _h) _px[y * _w + x] = colour; }
        static int Within(int v, int n) => v < 0 ? 0 : v >= n ? n - 1 : v;

        static int Scatter(int x, int y)
        {
            unchecked
            {
                uint n = (uint)x * 374761393u + (uint)y * 668265263u;
                n = (n ^ (n >> 13)) * 1274126177u;
                return (int)((n ^ (n >> 16)) & 0x7fffffff);
            }
        }

        static int Mix(int a, int b, float t)
        {
            int Part(int s) => (int)Math.Round(((a >> s) & 255) * (1f - t) + ((b >> s) & 255) * t);
            return Part(16) << 16 | Part(8) << 8 | Part(0);
        }
    }
}
