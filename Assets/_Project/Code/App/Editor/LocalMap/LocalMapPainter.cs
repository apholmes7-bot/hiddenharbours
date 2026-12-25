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
        static readonly int Water = Mix(Edge, Line, 0.45f), Beach = Mix(Paper, Sand, 0.45f), Leaf = Mix(Paper, Faint, 0.30f);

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
        /// <summary>A trodden patch smaller than this is wear on the ground, not a road or a field.</summary>
        const int LeastTrodden = 40;

        // What stands on a pixel.
        const byte Clear = 0, Way = 1, Building = 2, Named = 3, Deck = 4, Coast = 5;

        readonly LocalMapPlan _p;
        readonly int _w, _h;
        readonly int[] _px, _flat;
        readonly bool[] _land;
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
            _px = new int[_w * _h]; _flat = new int[_w * _h]; _land = new bool[_w * _h]; _holds = new byte[_w * _h];
        }

        /// <summary>The picture as 0xRRGGBB, bottom row first, and a line for each sign saying where it was put.</summary>
        public static int[] Paint(LocalMapPlan plan, out string report)
        {
            var it = new LocalMapPainter(plan);
            it.LandAndWater();
            it.CoastLines();
            it.Marks();
            it.Cliffs();
            it.Ways();
            it.Trodden();
            it.Shapes(plan.Decks, Deck);
            it.Shapes(plan.Buildings, Building);
            it.KeyAndScale();
            it.PlaceSigns();
            it.Trees();
            it.DrawSigns();
            it.DrawFrame();
            report = it._report.ToString();
            return it._px;
        }

        // ---- the ground ----

        void LandAndWater()
        {
            for (int i = 0; i < _land.Length; i++) _land[i] = _p.Rise[i] > 0f;
            Tidy(true, 6);
            Tidy(false, 5);
            for (int i = 0; i < _px.Length; i++)
            {
                LocalMapGround g = _p.Ground[i];
                _flat[i] = !_land[i] ? Water : g == LocalMapGround.Sand || g == LocalMapGround.Shingle ? Beach : Paper;
                _px[i] = _flat[i];
            }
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
                    int best = Far * Far;
                    for (int dy = -Far; dy <= Far; dy++)
                        for (int dx = -Far; dx <= Far; dx++)
                        {
                            int d = dx * dx + dy * dy;
                            if (d < best && Land(x + dx, y + dy)) best = d;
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
                    if ((across ? y : x) % 2 == 0) _px[i] = Pencil;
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
                        if (_holds[i] == Way || !_land[i]) return;
                        _px[i] = along % 5f < 3f ? Pencil : _flat[i];
                    });
            // One footpath does not stop another, so they are marked only once all of them are drawn.
            foreach (LocalMapWay way in _p.Ways)
                if (!Edged(way)) Trace(way, (x, y, along) => { int i = y * _w + x; if (_holds[i] == Clear && _land[i]) _holds[i] = Way; });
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
                        for (int dx = -3; dx <= 3 && !drawn; dx++) drawn = _holds[Within(y + dy, _h) * _w + Within(x + dx, _w)] == Way;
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
                    if (!_land[i]) continue;
                    _px[i] = colour;
                    _holds[i] = Way;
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
                byte mark = shape.Named && holds == Building ? Named : holds;
                if (holds == Building)
                    foreach (int i in inside)      // its shadow, one pixel down and to the right
                    {
                        int x = i % _w + 1, y = i / _w - 1;
                        if (x < _w && y >= 0 && !set.Contains(y * _w + x) && _holds[y * _w + x] < Building) _px[y * _w + x] = Shade;
                    }
                foreach (int i in inside)
                {
                    int x = i % _w, y = i / _w;
                    bool rim = x == 0 || y == 0 || x == _w - 1 || y == _h - 1 ||
                               !set.Contains(i - 1) || !set.Contains(i + 1) || !set.Contains(i - _w) || !set.Contains(i + _w);
                    _px[i] = rim ? Ink : holds == Deck ? (x % 3 == 0 ? Wood : Beach) : mark == Named ? Red : Wood;
                    _holds[i] = mark;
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
            public float Cost;
            public int FromX, FromY, ToX, ToY;
            /// <summary>Far enough from its place that a line joins the two.</summary>
            public bool Led;
        }

        Spot[] _spots;

        static int TextWidth(string s) => string.IsNullOrEmpty(s) ? 0 : s.Length * 5 - 1;
        static int SignWidth(LocalMapSign s) => LocalMapSigns.Size + (s.Also >= 0 ? LocalMapSigns.Size + 2 : 0) + 3 + TextWidth(s.Name);

        /// <summary>Finds each sign's words a bare spot near its place. The order matters, so many orders are tried
        /// (always the same ones) and the best whole sheet is kept.</summary>
        void PlaceSigns()
        {
            var spots = new List<Spot>[_p.Signs.Count];
            for (int n = 0; n < spots.Length; n++) spots[n] = SpotsFor(_p.Signs[n]);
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
                            if (spot.Box.Meets(other.Box, 2)) { c = float.MaxValue; break; }
                            if (spot.Led && Crosses(spot, other.Box) || other.Led && Crosses(other, spot.Box)) c += 60f;
                            if (spot.Led && other.Led && Cross(spot, other)) c += 60f;
                        }
                        if (c < cost) { cost = c; pick = spot; }
                    }
                    chosen[n] = pick;
                    total += pick == null ? 1000f : cost;
                    if (total >= best) break;
                }
                if (total < best) { best = total; _spots = chosen; }
            }
            for (int n = 0; n < _spots.Length; n++)
            {
                LocalMapSign s = _p.Signs[n];
                if (_spots[n] == null) { _report.Append("NO ROOM for ").Append(s.Name).Append('\n'); continue; }
                Box box = _spots[n].Box;
                _kept.Add(box);
                _report.AppendFormat(CultureInfo.InvariantCulture, "{0} at {1:0.0}, {2:0.0}; words at {3}, {4}{5}\n",
                                     s.Name, s.At.X, s.At.Y, box.X, box.Y, _spots[n].Led ? " with a line" : "");
            }
        }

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
            for (int y = Math.Max(inset, cy - 90); y <= Math.Min(_h - inset - h, cy + 90); y += 2)
                for (int x = Math.Max(inset, cx - 150); x <= Math.Min(_w - inset - w, cx + 150); x += 2)
                {
                    var box = new Box(x, y, w, h);
                    if (box.Meets(own, 1) || _kept.Exists(k => k.Meets(box, 2))) continue;
                    int gapX = Math.Max(0, Math.Max(own.X - (x + w), x - (own.X + own.W)));
                    int gapY = Math.Max(0, Math.Max(own.Y - (y + h), y - (own.Y + own.H)));
                    float gap = (float)Math.Sqrt(gapX * gapX + gapY * gapY);
                    var spot = new Spot { Box = box, Cost = gap + Math.Abs(x + w * 0.5f - cx) * 0.06f, Led = gap > 4f };
                    if (spot.Led)
                    {
                        spot.FromX = gapY == 0 ? (x > cx ? x - 2 : x + w + 1) : Math.Min(Math.Max(cx, x + 2), x + w - 3);
                        spot.FromY = gapY == 0 ? y + h / 2 : y > cy ? y - 2 : y + h + 1;
                        spot.ToX = cx;
                        spot.ToY = cy;
                        spot.Cost += 4f;
                    }
                    for (int dy = -1; dy <= h; dy++)
                        for (int dx = -1; dx <= w; dx++)
                        {
                            byte on = _holds[(y + dy) * _w + x + dx];
                            if (on != Clear) spot.Cost += on == Way ? 0.25f : on == Coast ? 0.45f : on == Named ? 4f : 1.6f;
                        }
                    // Words close to another building would seem to name that one.
                    foreach (Box b in others)
                        if (box.Meets(b, Apart)) spot.Cost += WrongHouse;
                    if (spot.Led)
                        Walk(spot, (px, py) =>
                        {
                            foreach (Box b in others)
                                if (px >= b.X - 2 && py >= b.Y - 2 && px <= b.X + b.W + 1 && py <= b.Y + b.H + 1) spot.Cost += 4f;
                        });
                    found.Add(spot);
                }
            found.Sort((a, b) => a.Cost.CompareTo(b.Cost));
            if (found.Count > 1500) found.RemoveRange(1500, found.Count - 1500);
            return found;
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
            return new Box(x - 1, y - 1, 3, 3);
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
            Walk(line, (x, y) => hit |= x >= box.X - 1 && y >= box.Y - 1 && x <= box.X + box.W && y <= box.Y + box.H);
            return hit;
        }

        static bool Cross(Spot a, Spot b)
        {
            int Side(Spot s, int x, int y) => Math.Sign((long)(s.ToX - s.FromX) * (y - s.FromY) - (long)(s.ToY - s.FromY) * (x - s.FromX));
            return Side(a, b.FromX, b.FromY) != Side(a, b.ToX, b.ToY) && Side(b, a.FromX, a.FromY) != Side(b, a.ToX, a.ToY);
        }

        void DrawSigns()
        {
            for (int n = 0; n < _spots.Length; n++)
            {
                if (_spots[n] == null || !_spots[n].Led) continue;
                Box own = OwnBox(_p.Signs[n]);
                Walk(_spots[n], (x, y) =>
                {
                    if (x > own.X && y > own.Y && x < own.X + own.W - 1 && y < own.Y + own.H - 1) return;
                    _px[y * _w + x] = Ink;
                });
            }
            for (int n = 0; n < _spots.Length; n++)
            {
                if (_spots[n] == null) continue;
                LocalMapSign s = _p.Signs[n];
                int x = _spots[n].Box.X, top = _spots[n].Box.Y + LocalMapSigns.Size - 1;
                x = Icon(s.Kind, x, top) + 2;
                if (s.Also >= 0) x = Icon(s.Also, x, top) + 2;
                Words(s.Name, x + 1, top - 1, Ink, true);
            }
        }

        int Icon(int kind, int x, int top)
        {
            for (int dy = -LocalMapSigns.Size; dy <= 1; dy++)
                for (int dx = -1; dx <= LocalMapSigns.Size; dx++) Bare(x + dx, top + dy);
            Stamp(LocalMapSigns.For(kind), x, top, Ink, Red);
            return x + LocalMapSigns.Size;
        }

        /// <summary>Rubs out whatever was drawn there, down to the paper or the water, so words stay readable.</summary>
        void Bare(int x, int y)
        {
            if (x >= 0 && y >= 0 && x < _w && y < _h) _px[y * _w + x] = _flat[y * _w + x];
        }

        void Words(string s, int x, int top, int colour, bool rubOut)
        {
            for (int pass = rubOut ? 0 : 1; pass < 2; pass++)
                for (int n = 0; n < s.Length; n++)
                {
                    if (!_p.Letters.TryGetValue(s[n], out bool[] bits)) continue;
                    for (int r = 0; r < 8; r++)
                        for (int c = 0; c < 4; c++)
                        {
                            if (!bits[r * 4 + c]) continue;
                            int px = x + n * 5 + c, py = top - r;
                            if (pass == 1) Set(px, py, colour);
                            else for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) Bare(px + dx, py + dy);
                        }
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
                Box key = Corner(first + (second > 0 ? Gap + second : 0) + 8, deep * Row + 5);
                for (int y = key.Y; y < key.Y + key.H; y++)
                    for (int x = key.X; x < key.X + key.W; x++)
                        Set(x, y, x == key.X || y == key.Y || x == key.X + key.W - 1 || y == key.Y + key.H - 1 ? Pencil : Paper);
                for (int n = 0; n < kinds.Count; n++)
                {
                    int left = key.X + 4 + (n < deep ? 0 : first + Gap), top = key.Y + key.H - 5 - n % deep * Row;
                    Stamp(LocalMapSigns.For(kinds[n]), left, top, Ink, Red);
                    Words(_p.KindWords[kinds[n]], left + LocalMapSigns.Size + 4, top - 1, Ink, false);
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
            Words(metres + " m", start, foot + 13, Ink, false);
            Words("N", start + bar + 8, foot + 16, Ink, false);
            Stamp(NorthArrow, start + bar + 6, foot + 8, Ink, Ink);
        }

        /// <summary>The corner with the least of the drawing under it.</summary>
        Box Corner(int w, int h)
        {
            int e = Frame + Margin;
            Box best = new Box(e, e, w, h);
            int least = int.MaxValue;
            foreach (Box box in new[] { best, new Box(_w - e - w, e, w, h), new Box(e, _h - e - h, w, h), new Box(_w - e - w, _h - e - h, w, h) })
            {
                if (_kept.Exists(k => k.Meets(box, 2))) continue;
                int cost = 0;
                for (int y = box.Y; y < box.Y + h; y++)
                    for (int x = box.X; x < box.X + w; x++)
                    {
                        int i = y * _w + x;
                        cost += _holds[i] > Way ? 40 : _land[i] ? 2 : 0;
                    }
                if (cost < least) { least = cost; best = box; }
            }
            _kept.Add(best);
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
