using System;
using static System.Math;

namespace HiddenHarbours.Environment
{
    [Serializable]
    public struct LandPoint
    {
        public string key;
        public double x, y;

        public LandPoint(double x, double y) { key = null; this.x = x; this.y = y; }
        public double Distance(LandPoint b) => Sqrt((x - b.x) * (x - b.x) + (y - b.y) * (y - b.y));
        public LandPoint Towards(LandPoint b, double t) => new(x + (b.x - x) * t, y + (b.y - y) * t);
        public double FromSegment(LandPoint a, LandPoint b)
        {
            double dx = b.x - a.x, dy = b.y - a.y, l = dx * dx + dy * dy;
            double t = l == 0 ? 0 : Max(0, Min(1, ((x - a.x) * dx + (y - a.y) * dy) / l));
            return Distance(a.Towards(b, t));
        }
    }

    [Serializable]
    public sealed class LandRange
    {
        [Serializable] public struct Leg { public string a, b; }
        [Serializable] public struct Food { public string node; public int seasons; }
        [Serializable] public struct Lookout { public string[] nodes; }

        public string den, coat;
        public int heading;
        public string[] slots, bask, cover;
        public LandPoint[] nodes;
        public Leg[] legs;
        public Food[] roam;
        public Lookout[] lookouts;

        public int Index(string key)
        {
            for (int i = 0; i < nodes.Length; i++)
                if (nodes[i].key == key) return i;
            throw new ArgumentException("Missing land node " + key);
        }
    }

    /// <summary>All shortest paths baked at install. An escape keeps a reference into this table,
    /// with one extra segment from the animal's actual position to a reachable end of its leg.</summary>
    public sealed class LandRoutes
    {
        public readonly struct Path
        {
            public readonly LandPoint[] Points;
            public readonly double Metres;
            public Path(LandPoint[] points, double metres) { Points = points; Metres = metres; }
        }

        public struct Escape
        {
            public LandPoint Start;
            public LandPoint[] Points;
            public int First;
            public double Metres, Passes, Cost;
        }

        public readonly LandRange Range;
        private readonly Path[,] _paths;
        public Path Route(string a, string b) => _paths[Range.Index(a), Range.Index(b)];

        public LandRoutes(LandRange range)
        {
            Range = range;
            int count = range.nodes.Length;
            _paths = new Path[count, count];
            for (int i = 0; i < count; i++) Bake(i);
        }

        private void Bake(int src)
        {
            var nodes = Range.nodes;
            int n = nodes.Length;
            var dist = new double[n];
            var prev = new int[n];
            var closed = new bool[n];
            Array.Fill(dist, double.PositiveInfinity);
            dist[src] = 0;
            prev[src] = -1;
            for (int i = 0; i < n; i++)
            {
                int u = -1;
                for (int j = 0; j < n; j++)
                    if (!closed[j] && (u < 0 || dist[j] < dist[u] ||
                        dist[j] == dist[u] && string.CompareOrdinal(nodes[j].key, nodes[u].key) < 0)) u = j;
                if (double.IsInfinity(dist[u])) throw new ArgumentException("Unreachable node " + nodes[u].key);
                closed[u] = true;
                int length = 0;
                for (int j = u; j >= 0; j = prev[j]) length++;
                var points = new LandPoint[length];
                for (int j = u; j >= 0; j = prev[j]) points[--length] = nodes[j];
                _paths[src, u] = new Path(points, dist[u]);

                foreach (var leg in Range.legs)
                {
                    string key = nodes[u].key;
                    if (key != leg.a && key != leg.b) continue;
                    int v = Range.Index(key == leg.a ? leg.b : leg.a);
                    double d = dist[u] + nodes[u].Distance(nodes[v]);
                    if (d >= dist[v]) continue;
                    prev[v] = u;
                    dist[v] = d;
                }
            }
        }

        public Escape CoverFor(LandPoint start, LandPoint person, double leave)
        {
            var nodes = Range.nodes;
            double closest = double.PositiveInfinity;
            int a = -1, b = -1;
            foreach (var leg in Range.legs)
            {
                int i = Range.Index(leg.a), j = Range.Index(leg.b);
                double d = start.FromSegment(nodes[i], nodes[j]);
                if (d >= closest - 1e-9) continue;
                closest = d;
                a = i;
                b = j;
            }
            // A pounce can finish off the leg. Rejoin at the closest node.
            if (closest > 0.6)
            {
                b = -1;
                for (int i = 0; i < nodes.Length; i++)
                    if (a < 0 || start.Distance(nodes[i]) < start.Distance(nodes[a])) a = i;
            }
            var best = new Escape { Cost = double.PositiveInfinity };
            foreach (string cover in Range.cover)
            {
                int end = Range.Index(cover);
                for (int index = 0; index < (b < 0 ? 1 : 2); index++)
                {
                    var points = _paths[index == 0 ? a : b, end].Points;
                    int first = points.Length > 1 && points[1].Distance(start) < 1e-6 ? 1 : 0;
                    double length = 0, pass = start.Distance(person), room = pass, floor = Min(pass, leave);
                    LandPoint p = start;
                    for (int i = first; i < points.Length; i++)
                    {
                        double g = points[i].Distance(p);
                        // Sample pursuit at half-metre intervals, with the pursuer at 90% of flight speed.
                        for (double q = 0; q <= g; q += 0.5)
                            room = Min(room, person.Distance(p.Towards(points[i], g > 0 ? q / g : 0)) - (length + q) * 0.9);
                        pass = Min(pass, person.FromSegment(p, points[i]));
                        length += g;
                        p = points[i];
                    }
                    double cost = length + (pass < floor - 0.75 ? 300 + 100 * (floor - pass) : 0)
                        + (p.Distance(person) < leave ? 60 : 0) + (room < 1.2 ? 200 + 60 * (1.2 - room) : 0);
                    if (cost < best.Cost)
                        best = new Escape { Start = start, Points = points, First = first, Metres = length, Passes = pass, Cost = cost };
                }
            }
            return best;
        }
    }
}
