using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>A way over a boat's deck from one place aboard to another</b>, for somebody who is not the player: out of
    /// the house, up on the washboard, along it to the foredeck. Found on the hull's own measured areas
    /// (<see cref="BoatDeckDef.Areas"/>), deck and washboard alike and around the holes in them, so a hull without
    /// washboards is simply crossed by her deck. Hull-local metres throughout (+x starboard, +y bow, +z up). It is
    /// worked out once, when somebody sets off.
    /// </summary>
    public static class DeckPath
    {
        private const float Cell = 0.12f;
        private const float StepOver = 0.4f;     // a coaming or the joint between two areas can be stepped over
        private const float ClimbFrom = 0.35f;   // more height than this between two places is a climb
        private const float HighestClimb = 1.4f;
        private const float SteepestWalk = 0.5f;
        private const float ClimbCost = 2f, StepOverCost = 3f;

        /// <summary>True when going from <paramref name="a"/> to <paramref name="b"/> is a climb and not a walk.</summary>
        public static bool IsClimb(Vector3 a, Vector3 b) 
        {
            float rise = Mathf.Abs(a.z - b.z);
            // A long way that ends higher is a sloping deck walked up, not one step.
            return rise > ClimbFrom && rise > Vector2.Distance(a, b) * SteepestWalk;
        }

        /// <summary>
        /// The corners of the way from <paramref name="from"/> to the nearest place aboard at least
        /// <paramref name="standOff"/> from <paramref name="to"/>, the start first. False, and nothing in
        /// <paramref name="path"/>, when the hull has no measured deck or there is no way.
        /// </summary>
        public static bool TryFind(BoatDeckDef deck, Vector3 from, Vector2 to, float standOff, List<Vector3> path)
        {
            path.Clear();
            if (deck == null || deck.Areas == null) return false;
            var grid = new Grid(deck);
            if (grid.Width == 0) return false;
            int start = grid.NearestFloor(from);
            if (start < 0) return false;

            int count = grid.Width * grid.Height;
            var cost = new float[count];
            var back = new int[count];
            for (int i = 0; i < count; i++) { cost[i] = float.PositiveInfinity; back[i] = -1; }
            var open = new SortedSet<(float Cost, int At)>();
            cost[start] = 0f;
            open.Add((0f, start));
            while (open.Count > 0)
            {
                var (c, at) = open.Min;
                open.Remove(open.Min);
                int x = at % grid.Width, y = at / grid.Width;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= grid.Width || ny >= grid.Height) continue;
                        int next = ny * grid.Width + nx;
                        if (grid.Floor[next] == Grid.None) continue;
                        float rise = Mathf.Abs(grid.Z[next] - grid.Z[at]);
                        if (rise > HighestClimb) continue;
                        float step = Cell * (dx != 0 && dy != 0 ? 1.4142f : 1f);
                        if (grid.Floor[next] == Grid.Gap) step *= StepOverCost;
                        float total = c + step + (rise > ClimbFrom ? ClimbCost : 0f);
                        if (total >= cost[next]) continue;
                        if (!float.IsPositiveInfinity(cost[next])) open.Remove((cost[next], next));
                        cost[next] = total;
                        back[next] = at;
                        open.Add((total, next));
                    }
            }

            int goal = -1;
            float least = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (grid.Floor[i] != Grid.Deck || float.IsPositiveInfinity(cost[i])) continue;
                float away = Vector2.Distance(grid.Centre(i), to);
                if (away < standOff) continue;
                float worth = away + cost[i] * 0.05f;      // of two places as near, the one sooner reached
                if (worth < least) { least = worth; goal = i; }
            }
            if (goal < 0) return false;

            var cells = new List<Vector3>();
            for (int i = goal; i >= 0; i = back[i])
                if (grid.Floor[i] == Grid.Deck) cells.Add(new Vector3(grid.Centre(i).x, grid.Centre(i).y, grid.Z[i]));
            cells.Reverse();

            path.Add(from);
            // Straight where he can walk straight: from each corner, the furthest place seen over one floor.
            int k = 0;
            if (Vector2.Distance(from, cells[0]) > 0.01f || cells.Count == 1) path.Add(cells[0]);
            while (k < cells.Count - 1)
            {
                int far = k + 1;
                for (int j = cells.Count - 1; j > far; j--)
                    if (grid.Straight(cells[k], cells[j])) { far = j; break; }
                path.Add(cells[far]);
                k = far;
            }
            return true;
        }

        private sealed class Grid
        {
            public const byte None = 0, Deck = 1, Gap = 2;
            public readonly int Width, Height;
            public readonly byte[] Floor;
            public readonly float[] Z;
            private readonly Vector2 _min;

            public Grid(BoatDeckDef deck)
            {
                Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
                foreach (DeckArea a in deck.Areas)
                {
                    if (a == null || !a.IsUsable()) continue;
                    foreach (Vector2 p in a.Outline) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                }
                if (min.x > max.x) { Floor = null; Z = null; return; }
                _min = min;
                Width = Mathf.CeilToInt((max.x - min.x) / Cell) + 1;
                Height = Mathf.CeilToInt((max.y - min.y) / Cell) + 1;
                Floor = new byte[Width * Height];
                Z = new float[Width * Height];
                for (int i = 0; i < Floor.Length; i++) Floor[i] = Read(deck, Centre(i), out Z[i]);
            }

            public Vector2 Centre(int i) => _min + new Vector2(i % Width, i / Width) * Cell;

            private static byte Read(BoatDeckDef deck, Vector2 at, out float z)
            {
                z = 0f;
                float best = StepOver * StepOver;
                byte found = None;
                bool hole = false;
                for (int i = 0; i < deck.Areas.Length; i++)
                {
                    DeckArea a = deck.Areas[i];
                    if (a == null || !a.IsUsable()) continue;
                    if (DeckAreaMath.Contains(a, at)) { z = DeckAreaMath.HeightAt(a.HeightPlane, at); return Deck; }
                    hole |= DeckAreaMath.InsideHole(a, at);
                    Vector2 near = DeckAreaMath.ClosestPointOnOutline(a.Outline, at, out float sqr);
                    if (sqr >= best) continue;
                    best = sqr;
                    found = Gap;
                    z = DeckAreaMath.HeightAt(a.HeightPlane, near);
                }
                return hole ? None : found;
            }

            public int NearestFloor(Vector2 at)
            {
                int best = -1;
                float least = float.PositiveInfinity;
                for (int i = 0; i < Floor.Length; i++)
                {
                    if (Floor[i] != Deck) continue;
                    float d = (Centre(i) - at).sqrMagnitude;
                    if (d < least) { least = d; best = i; }
                }
                return best;
            }

            public bool Straight(Vector3 a, Vector3 b)
            {
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) / (Cell * 0.5f));
                float z = a.z;
                for (int s = 1; s <= steps; s++)
                {
                    Vector2 p = Vector2.Lerp(a, b, s / (float)steps) - _min;
                    int i = Mathf.RoundToInt(p.y / Cell) * Width + Mathf.RoundToInt(p.x / Cell);
                    if (i < 0 || i >= Floor.Length || Floor[i] != Deck || Mathf.Abs(Z[i] - z) > ClimbFrom) return false;
                    z = Z[i];
                }
                return true;
            }
        }
    }
}
