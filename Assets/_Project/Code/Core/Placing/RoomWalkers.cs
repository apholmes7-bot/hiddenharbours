using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core.Placing
{
    /// <summary>
    /// The feet of everybody who finds their own way about one room. They go from square to square with the
    /// corners rounded off, never through a thing, one body to a square: in a narrow way one waits and the
    /// other steps aside. It is for the picture only. Who gets where, and when, is decided from the room, so
    /// nothing is lost when nobody looks and none of this runs.
    /// </summary>
    public sealed class RoomWalkers
    {
        private const float Close = 0.001f;
        /// <summary>After this often it is the other's turn, or two in a dead end would make room for ever.</summary>
        private const int MostYields = 2;

        private sealed class Figure
        {
            public Goer Who;
            public FloorCell Goal, Cell, Next, Aside;
            public float Speed, X, Y, FromX, FromY, ByX, ByY, ToX, ToY, Length, Gone, LookX, LookY, Waited, AsideFor, Rested;
            public bool Busy, Moving, Leaving, Planned, StepsAside, Walks, Steered;
            public int Version = -1, At, YieldsTo, Yields;
            public readonly List<FloorCell> Way;
            public Figure(int squares) => Way = new List<FloorCell>(squares);
        }

        private readonly PlacingRoom _room;
        private readonly float _patience;
        private readonly List<Figure> _figures = new List<Figure>();
        private readonly int[] _holder, _queue;
        private readonly bool[] _seen;

        public int Count => _figures.Count;
        /// <summary>How often two had to squeeze past each other because neither had anywhere to go.</summary>
        public int Squeezes { get; private set; }

        /// <param name="patienceSeconds">How long somebody waits for a square that does not come free before slipping past.</param>
        public RoomWalkers(PlacingRoom room, float patienceSeconds)
        {
            _room = room ?? throw new ArgumentNullException(nameof(room));
            _patience = patienceSeconds;
            int size = room.Cols * room.Rows;
            _holder = new int[size]; _queue = new int[size]; _seen = new bool[size];
        }

        public int Add(FloorCell at, float speed, Goer who = Goer.Staff)
        {
            var f = new Figure(_holder.Length) { Who = who, Speed = speed, Goal = at, Cell = at, X = at.Col + 0.5f, Y = at.Row + 0.5f, LookY = -1f, YieldsTo = -1 };
            _figures.Add(f);
            Hold(at, _figures.Count);
            return _figures.Count - 1;
        }

        /// <summary>Where this one wants to be. Busy hands are not asked to step aside.</summary>
        public void Want(int index, FloorCell goal, bool busy)
        {
            Figure f = _figures[index];
            f.Busy = busy;
            if (f.Goal.Equals(goal)) return;
            f.Goal = goal; f.Planned = false; f.StepsAside = false; f.Waited = 0f; f.Yields = 0;
        }

        /// <summary>This one is steered by hand and stands here now. The others wait for the square, and nobody asks them aside.</summary>
        public void Steered(int index, float across, float down)
        {
            Figure f = _figures[index];
            f.Steered = true; f.X = across; f.Y = down;
            var cell = new FloorCell((int)Math.Floor(across), (int)Math.Floor(down));
            if (cell.Equals(f.Cell) || !_room.Has(cell)) return;
            FloorCell before = f.Cell;
            f.Cell = cell;
            Release(before, f);
            Hold(cell, index + 1);
        }

        public float Across(int index) => _figures[index].X;
        public float Down(int index) => _figures[index].Y;
        public float LookAcross(int index) => _figures[index].LookX;
        public float LookDown(int index) => _figures[index].LookY;
        public bool Walks(int index) => _figures[index].Walks;
        public bool Arrived(int index)
        {
            Figure f = _figures[index];
            return !f.Moving && f.Cell.Equals(f.Goal) && AtMiddle(f);
        }

        public void Step(float seconds)
        {
            for (int i = 0; i < _figures.Count; i++) Step(i, seconds);
        }

        private void Step(int index, float seconds)
        {
            Figure f = _figures[index];
            if (f.Steered) return;
            float left = f.Speed * seconds;
            f.Walks = false;
            if (f.Version != _room.Version) RoomChanged(f, index);
            for (int guard = 0; left > 0f && guard < 16; guard++)
            {
                if (f.Moving) { left = Go(f, left); continue; }
                if (f.StepsAside && f.Cell.Equals(f.Aside) && AtMiddle(f) && MayComeBack(f, seconds)) { f.StepsAside = false; f.Planned = false; }
                if (!f.Planned) Plan(f);
                bool there = f.At + 1 >= f.Way.Count;
                if (!there)
                {
                    FloorCell next = f.Way[f.At + 1];
                    int other = HolderOf(next, index);
                    if (other == 0 || f.Waited > _patience)
                    {
                        if (other != 0) Squeezes++;
                        f.Waited = 0f;
                        Leave(f, index, next);
                        continue;
                    }
                    if (AtMiddle(f))
                    {
                        // Whoever rests on the very square this one wants keeps it.
                        bool resting = other > 0 && _figures[other - 1].Busy && next.Equals(f.Goal);
                        if (!resting) f.Waited += seconds;
                        if (other > 0) MakeRoom(index, other - 1);
                        if (!f.Planned) continue;
                        return;
                    }
                }
                if (AtMiddle(f))
                {
                    f.Rested += seconds;
                    if (f.Rested > _patience * 4f) f.Yields = 0;
                    return;
                }
                Curve(f, f.X, f.Y, f.Cell.Col + 0.5f, f.Cell.Row + 0.5f);
            }
        }

        // ---- one stretch at a time ----

        private static bool AtMiddle(Figure f) => Math.Abs(f.X - f.Cell.Col - 0.5f) < Close && Math.Abs(f.Y - f.Cell.Row - 0.5f) < Close;

        /// <summary>From here to the edge of the next square, bending by the middle of this one.</summary>
        private void Leave(Figure f, int index, FloorCell next)
        {
            f.Next = next; f.Leaving = true;
            Hold(next, index + 1);
            Curve(f, f.Cell.Col + 0.5f, f.Cell.Row + 0.5f, (f.Cell.Col + next.Col + 1) * 0.5f, (f.Cell.Row + next.Row + 1) * 0.5f);
        }

        private static void Curve(Figure f, float byX, float byY, float toX, float toY)
        {
            f.FromX = f.X; f.FromY = f.Y; f.ByX = byX; f.ByY = byY; f.ToX = toX; f.ToY = toY;
            f.Length = Math.Max(0.01f, (Far(f.FromX, f.FromY, byX, byY) + Far(byX, byY, toX, toY) + Far(f.FromX, f.FromY, toX, toY)) * 0.5f);
            f.Gone = 0f; f.Moving = true;
        }

        private static float Far(float x0, float y0, float x1, float y1) => (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));

        private float Go(Figure f, float left)
        {
            float part = Math.Min(left, f.Length - f.Gone);
            f.Gone += part;
            float t = Math.Min(1f, f.Gone / f.Length), u = 1f - t;
            float x = u * u * f.FromX + 2f * u * t * f.ByX + t * t * f.ToX, y = u * u * f.FromY + 2f * u * t * f.ByY + t * t * f.ToY;
            float gone = Far(f.X, f.Y, x, y);
            if (gone > Close) { f.LookX = (x - f.X) / gone; f.LookY = (y - f.Y) / gone; }
            f.X = x; f.Y = y; f.Walks = true;
            if (f.Length - f.Gone > Close) return 0f;
            f.X = f.ToX; f.Y = f.ToY; f.Moving = false;
            if (f.Leaving)
            {
                f.Leaving = false;
                Release(f.Cell, f);
                f.Cell = f.Next;
                f.At++;
            }
            return Math.Max(left - part, Close * 0.01f);
        }

        // ---- plans ----

        private void Plan(Figure f)
        {
            FloorCell goal = f.StepsAside ? f.Aside : f.Goal;
            if (!_room.TryWay(f.Cell, goal, f.Who, f.Way) && !_room.TryWay(f.Cell, _room.NearestTo(goal, f.Cell, f.Who), f.Who, f.Way))
            {
                f.Way.Clear();
                f.Way.Add(f.Cell);
            }
            f.At = 0; f.Planned = true;
        }

        private void RoomChanged(Figure f, int index)
        {
            f.Version = _room.Version;
            if (f.Leaving && _room.Filled(f.Next))
            {
                Release(f.Next, f);
                f.Leaving = false;
                Curve(f, f.X, f.Y, f.Cell.Col + 0.5f, f.Cell.Row + 0.5f);
            }
            if (!f.Leaving) f.Planned = false;
            else if (!_room.TryWay(f.Next, f.StepsAside ? f.Aside : f.Goal, f.Who, f.Way)) f.Planned = false;
            else { f.Way.Insert(0, f.Cell); f.At = 0; f.Planned = true; }
            if (f.StepsAside && _room.Filled(f.Aside)) { f.StepsAside = false; f.Planned = false; }
            if (!_room.Filled(f.Cell)) return;
            // Something was put down right here: off it, by the shortest way.
            if (f.Leaving) Release(f.Next, f);
            Release(f.Cell, f);
            f.Leaving = false; f.Planned = false; f.StepsAside = false;
            f.Cell = _room.NearestFree(f.Cell);
            Hold(f.Cell, index + 1);
            Curve(f, (f.X + f.Cell.Col + 0.5f) * 0.5f, (f.Y + f.Cell.Row + 0.5f) * 0.5f, f.Cell.Col + 0.5f, f.Cell.Row + 0.5f);
        }

        // ---- making room for each other ----

        private void MakeRoom(int waits, int holds)
        {
            Figure a = _figures[waits], b = _figures[holds];
            if (b.Moving || b.Leaving || b.Steered) return;   // it is on its way out already
            bool rests = b.At + 1 >= b.Way.Count || !b.Planned;
            bool meet = !rests && b.Way[b.At + 1].Equals(a.Cell);
            if (rests ? !b.Busy : meet && holds > waits)
            {
                if (!b.StepsAside && !StepAside(b, holds, a) && meet) StepAside(a, waits, b);
            }
            else if (meet && !a.StepsAside && holds < waits && !StepAside(a, waits, b)) StepAside(b, holds, a);
        }

        /// <summary>The nearest square off the other's way. False if there is none to be had.</summary>
        private bool StepAside(Figure f, int index, Figure other)
        {
            if (f.Yields >= MostYields) return false;
            Array.Clear(_seen, 0, _seen.Length);
            int read = 0, write = 0, start = IndexOf(f.Cell);
            _queue[write++] = start;
            _seen[start] = true;
            // Squares on the other's way are walked over but not chosen.
            for (; read < write; read++)
            {
                int at = _queue[read];
                var cell = new FloorCell(at % _room.Cols, at / _room.Cols);
                if (at != start && !OnWay(other, cell) && _room.CanStand(cell))
                {
                    f.Aside = cell; f.StepsAside = true; f.Planned = false; f.YieldsTo = _figures.IndexOf(other); f.AsideFor = 0f; f.Waited = 0f; f.Rested = 0f; f.Yields++;
                    return true;
                }
                for (int way = 0; way < 4; way++)
                {
                    FloorCell to = cell.Step((Facing)way);
                    if (!_room.MayStep(cell, (Facing)way, f.Who) || HolderOf(to, index) != 0 || _seen[IndexOf(to)]) continue;
                    _seen[IndexOf(to)] = true;
                    _queue[write++] = IndexOf(to);
                }
            }
            return false;
        }

        private static bool OnWay(Figure other, FloorCell cell)
        {
            for (int i = other.At; i < other.Way.Count; i++) if (other.Way[i].Equals(cell)) return true;
            return false;
        }

        /// <summary>Back once the other has gone by, or after a while in any case.</summary>
        private bool MayComeBack(Figure f, float seconds)
        {
            f.AsideFor += seconds;
            Figure other = _figures[f.YieldsTo];
            if (other.Cell.Equals(f.Goal) && !other.Moving && other.Goal.Equals(f.Goal)) return false;   // they have taken over this place
            bool rests = !other.Moving && other.Planned && other.At + 1 >= other.Way.Count;
            if (rests || f.AsideFor > _patience * 2f) return true;   // it stays there: waiting longer is no use
            if (!other.Planned || !_room.TryWay(f.Cell, f.Goal, f.Who, _back) || _back.Count < 2) return true;
            return !OnWay(other, _back[1]) && !OnWay(other, f.Goal);
        }

        private readonly List<FloorCell> _back = new List<FloorCell>();

        // ---- one body to a square ----

        /// <summary>0: free. Otherwise the figure's number from 1.</summary>
        private int HolderOf(FloorCell cell, int asking)
        {
            int there = _holder[IndexOf(cell)];
            return there == asking + 1 ? 0 : there;
        }

        private void Hold(FloorCell cell, int number)
        {
            if (_holder[IndexOf(cell)] == 0) _holder[IndexOf(cell)] = number;
        }

        private void Release(FloorCell cell, Figure f)
        {
            int number = _figures.IndexOf(f) + 1;
            if (_holder[IndexOf(cell)] != number) return;
            _holder[IndexOf(cell)] = 0;
            for (int i = 0; i < _figures.Count; i++)   // whoever slipped in here holds it now
                if (_figures[i] != f && (_figures[i].Cell.Equals(cell) || (_figures[i].Leaving && _figures[i].Next.Equals(cell)))) { _holder[IndexOf(cell)] = i + 1; return; }
        }

        private int IndexOf(FloorCell cell) => cell.Row * _room.Cols + cell.Col;
    }
}
