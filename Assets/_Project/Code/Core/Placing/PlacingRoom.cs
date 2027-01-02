using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core.Placing
{
    public enum Ground : byte
    {
        Floor = 0,
        /// <summary>No floor here: the building has another shape.</summary>
        Wall = 1,
        /// <summary>Walked on, never built on: inside a door, the foot of a stair, before the switch box.</summary>
        KeptFree = 2
    }

    /// <summary>Whose feet. Guests do not go behind the counter.</summary>
    public enum Goer { Staff = 0, Guest = 1 }

    /// <summary>The only refusals there are. Everything else may be put down, and shows what is wrong with it.</summary>
    public enum MayStand { Yes = 0, NoFloor, OnAnother, KeptFree, OnPerson, ShutsPersonIn }

    /// <summary>
    /// One floor of any place people fit out: what stands where, who can get to it, and the way there. The
    /// same things in the same places always give the same answers and the same ways. Everything is worked out
    /// again only after something has moved; asking makes no garbage.
    /// </summary>
    public sealed class PlacingRoom
    {
        private const int Nothing = -1, Far = int.MaxValue, Goers = 2;
        /// <summary>Slipping past a chair takes as long as this many squares, so a free way round is chosen first.</summary>
        private const int SqueezeSteps = 3;

        private sealed class Thing
        {
            public int Id;
            public PlaceShape Shape;
            public FloorCell At;
            public Facing Facing;
            public bool[] Reached = Array.Empty<bool>();
            public PassRule Pass;
            public int Missing;
            public bool AlongLine;
        }

        private readonly List<Thing> _things = new List<Thing>();
        private readonly Stack<Thing> _spare = new Stack<Thing>();
        private readonly Ground[] _ground;
        private readonly int[] _map;
        private readonly List<int> _waysIn = new List<int>(), _wideWaysIn = new List<int>();
        private readonly bool[][] _reached = new bool[Goers][];
        private readonly bool[] _wide, _try;
        private readonly int[] _steps, _queue;
        private readonly List<int>[] _ring = new List<int>[SqueezeSteps + 1];
        private readonly List<int[]> _spots = new List<int[]>();
        private readonly HashSet<int> _before = new HashSet<int>();
        private bool _stale = true;

        public int Cols { get; }
        public int Rows { get; }
        /// <summary>Goes up with every change; a walker compares it to know that its way may be old.</summary>
        public int Version { get; private set; }
        public int ThingCount => _things.Count;

        public PlacingRoom(int cols, int rows)
        {
            if (cols < 1 || rows < 1) throw new ArgumentOutOfRangeException(nameof(cols), "The floor has no squares.");
            Cols = cols; Rows = rows;
            int size = cols * rows;
            _ground = new Ground[size]; _map = new int[size]; _wide = new bool[size]; _try = new bool[size];
            _steps = new int[size]; _queue = new int[size];
            for (int i = 0; i < size; i++) _map[i] = Nothing;
            for (int i = 0; i < Goers; i++) _reached[i] = new bool[size];
            for (int i = 0; i < _ring.Length; i++) _ring[i] = new List<int>(size);
        }

        // ---- the room itself ----

        public bool Has(FloorCell cell) => cell.Col >= 0 && cell.Col < Cols && cell.Row >= 0 && cell.Row < Rows;
        public Ground GroundAt(FloorCell cell) => Has(cell) ? _ground[IndexOf(cell)] : Ground.Wall;

        public void SetGround(FloorCell cell, Ground ground) { _ground[Inside(cell)] = ground; Touch(); }

        /// <summary>People come in here. Wide: goods doors, where a trolley comes in too.</summary>
        public void AddWayIn(FloorCell cell, bool wide = false)
        {
            int index = Inside(cell);
            if (!_waysIn.Contains(index)) _waysIn.Add(index);
            if (wide && !_wideWaysIn.Contains(index)) _wideWaysIn.Add(index);
            Touch();
        }

        /// <summary>A place of the room itself that people come to, a bed's door or a hook on the wall: one of these squares is enough.</summary>
        public int AddSpot(params FloorCell[] anyOf)
        {
            if (anyOf == null || anyOf.Length == 0) throw new ArgumentException("A spot has a square.", nameof(anyOf));
            var cells = new int[anyOf.Length];
            for (int i = 0; i < cells.Length; i++) cells[i] = Inside(anyOf[i]);
            _spots.Add(cells);
            return SpotId(_spots.Count - 1);
        }

        /// <summary>Spots are named by numbers below those of any thing.</summary>
        private static int SpotId(int index) => -2 - index;

        public bool SpotReached(int spot)
        {
            Refresh();
            foreach (int cell in _spots[-2 - spot]) if (_reached[(int)Goer.Staff][cell] && CanStand(CellOf(cell))) return true;
            return false;
        }

        // ---- things ----

        /// <summary>Set a thing down. Only what cannot be is refused here; people are asked about in <see cref="May"/>.</summary>
        public MayStand Put(int id, PlaceShape shape, FloorCell at, Facing facing)
        {
            if (shape == null) throw new ArgumentNullException(nameof(shape));
            if (IndexOfThing(id) >= 0) throw new ArgumentException("There is a thing with the number " + id + " already.", nameof(id));
            MayStand answer = Fits(shape, at, facing, Nothing);
            if (answer != MayStand.Yes) return answer;
            Thing thing = _spare.Count > 0 ? _spare.Pop() : new Thing();
            thing.Id = id; thing.Shape = shape; thing.Pass = shape.Pass; thing.At = at; thing.Facing = facing;
            if (thing.Reached.Length < shape.FreeCount) thing.Reached = new bool[shape.FreeCount];
            _things.Add(thing);
            Mark(_things.Count - 1, _things.Count - 1);
            Touch();
            return MayStand.Yes;
        }

        public MayStand Move(int id, FloorCell at, Facing facing)
        {
            int index = Known(id);
            Thing thing = _things[index];
            MayStand answer = Fits(thing.Shape, at, facing, index);
            if (answer != MayStand.Yes) return answer;
            Mark(index, Nothing);
            thing.At = at; thing.Facing = facing;
            Mark(index, index);
            Touch();
            return MayStand.Yes;
        }

        /// <summary>What feet may do on this one thing from now on: a stump that has been dug loose is walked over.</summary>
        public void SetPass(int id, PassRule pass)
        {
            Thing thing = _things[Known(id)];
            if (thing.Pass == pass) return;
            thing.Pass = pass;
            Touch();
        }

        public void Remove(int id)
        {
            int index = Known(id);
            Mark(index, Nothing);
            _spare.Push(_things[index]);
            _things.RemoveAt(index);
            for (int i = index; i < _things.Count; i++) Mark(i, i);
            Touch();
        }

        /// <summary>The number of the thing on this square, or -1.</summary>
        public int On(FloorCell cell) => Has(cell) && _map[IndexOf(cell)] != Nothing ? _things[_map[IndexOf(cell)]].Id : Nothing;

        /// <summary>Where a thing stands and which way it points.</summary>
        public bool TryStanding(int id, out FloorCell at, out Facing facing)
        {
            int index = IndexOfThing(id);
            at = index < 0 ? default : _things[index].At;
            facing = index < 0 ? default : _things[index].Facing;
            return index >= 0;
        }

        // ---- may it stand here? ----

        private MayStand Fits(PlaceShape shape, FloorCell at, Facing facing, int moving)
        {
            MayStand worst = MayStand.Yes;
            for (int i = 0; i < shape.CoverCount; i++)
            {
                FloorCell cell = shape.Cover(i, at, facing);
                if (GroundAt(cell) == Ground.Wall) return MayStand.NoFloor;
                int there = _map[IndexOf(cell)];
                if (there != Nothing && there != moving) worst = MayStand.OnAnother;
                else if (worst == MayStand.Yes && GroundAt(cell) == Ground.KeptFree) worst = MayStand.KeptFree;
            }
            return worst;
        }

        /// <summary>
        /// May this shape stand here now? <paramref name="moving"/> is the thing being moved, or -1 for a new one.
        /// People who could get out before must still be able to. Whoever steps along with the thing, as the one
        /// pushing it does, is named twice: where they stand in <paramref name="people"/>, where they will stand
        /// at the same place in <paramref name="peopleAfter"/>.
        /// </summary>
        public MayStand May(PlaceShape shape, FloorCell at, Facing facing, int moving = Nothing,
            IReadOnlyList<FloorCell> people = null, IReadOnlyList<FloorCell> peopleAfter = null)
        {
            peopleAfter ??= people;
            int index = moving == Nothing ? Nothing : Known(moving);
            MayStand answer = Fits(shape, at, facing, index);
            if (answer != MayStand.Yes || people == null || people.Count == 0) return answer;
            if (shape.Pass != PassRule.Open)
                for (int i = 0; i < shape.CoverCount; i++)
                {
                    FloorCell cell = shape.Cover(i, at, facing);
                    for (int j = 0; j < people.Count; j++) if (peopleAfter[j].Equals(cell)) return MayStand.OnPerson;
                }
            Refresh();
            int trial = BeginTrial(shape, at, facing, index);
            Flood(_try, Goer.Staff);
            bool shut = false;
            for (int j = 0; j < people.Count && !shut; j++)
                shut = Has(people[j]) && _reached[(int)Goer.Staff][IndexOf(people[j])] && Has(peopleAfter[j]) && !_try[IndexOf(peopleAfter[j])];
            EndTrial(trial, index);
            return shut ? MayStand.ShutsPersonIn : MayStand.Yes;
        }

        /// <summary>
        /// Which things and spots would lose somebody's place if this stood here: the ghost shows them. The new thing
        /// itself is named by <paramref name="itself"/>. Only a spot that <see cref="May"/> allows can be asked about.
        /// </summary>
        public void WouldCutOff(PlaceShape shape, FloorCell at, Facing facing, int moving, List<int> into, out bool itself)
        {
            into.Clear(); itself = false;
            int index = moving == Nothing ? Nothing : Known(moving);
            if (Fits(shape, at, facing, index) != MayStand.Yes) return;
            Refresh();
            _before.Clear();
            for (int i = 0; i < _things.Count; i++) if (_things[i].Missing > 0) _before.Add(_things[i].Id);
            for (int i = 0; i < _spots.Count; i++) if (!SpotReached(SpotId(i))) _before.Add(SpotId(i));
            int trial = BeginTrial(shape, at, facing, index);
            _stale = true;
            Refresh();
            for (int i = 0; i < _things.Count; i++)
                if (i == trial) itself = _things[i].Missing > 0;
                else if (i != index && _things[i].Missing > 0 && !_before.Contains(_things[i].Id)) into.Add(_things[i].Id);
            for (int i = 0; i < _spots.Count; i++) if (!SpotReached(SpotId(i)) && !_before.Contains(SpotId(i))) into.Add(SpotId(i));
            EndTrial(trial, index);
            _stale = true;
        }

        private int BeginTrial(PlaceShape shape, FloorCell at, Facing facing, int moving)
        {
            if (moving != Nothing) Mark(moving, Nothing);
            Thing thing = _spare.Count > 0 ? _spare.Pop() : new Thing();
            thing.Id = Nothing; thing.Shape = shape; thing.At = at; thing.Facing = facing;
            thing.Pass = moving == Nothing ? shape.Pass : _things[moving].Pass;
            if (thing.Reached.Length < shape.FreeCount) thing.Reached = new bool[shape.FreeCount];
            _things.Add(thing);
            _hidden = moving;
            Mark(_things.Count - 1, _things.Count - 1);
            return _things.Count - 1;
        }

        private void EndTrial(int trial, int moving)
        {
            Mark(trial, Nothing);
            _spare.Push(_things[trial]);
            _things.RemoveAt(trial);
            _hidden = Nothing;
            if (moving != Nothing) Mark(moving, moving);
        }

        private int _hidden = Nothing;

        // ---- who can be reached ----

        /// <summary>Can this person get here from a door? Somewhere to stand, not merely to pass.</summary>
        public bool CanReach(FloorCell cell, Goer who = Goer.Staff)
        {
            Refresh();
            return CanStand(cell) && _reached[(int)who][IndexOf(cell)];
        }

        /// <summary>Is there floor under the feet here, with nothing on it that is in the way?</summary>
        public bool CanStand(FloorCell cell)
        {
            if (GroundAt(cell) == Ground.Wall) return false;
            int there = _map[IndexOf(cell)];
            return there == Nothing || _things[there].Pass == PassRule.Open;
        }

        /// <summary>A trolley or a forklift, two squares wide, gets here from a goods door.</summary>
        public bool TrolleyReaches(FloorCell cell) { Refresh(); return Has(cell) && _wide[IndexOf(cell)]; }

        /// <summary>Everybody this thing needs can come to it.</summary>
        public bool Reached(int id) { Refresh(); return _things[Known(id)].Missing == 0; }

        /// <summary>Can the person of this one free square come? Where any one of several will do, each answers for itself.</summary>
        public bool FreeReached(int id, int free) { Refresh(); return _things[Known(id)].Reached[free]; }

        /// <summary>
        /// The square from which this is done, nearest first in the order of the data; false if nobody can come.
        /// A thing with no mending square of its own is mended from its work square, a belt without a free side
        /// from the next piece along the line.
        /// </summary>
        public bool TryPlaceFor(int id, FreeUse use, out FloorCell cell, out Facing looks)
        {
            Refresh();
            Thing thing = _things[Known(id)];
            if (Best(thing, use, out cell, out looks)) return true;
            if (use != FreeUse.Mend) return false;
            if (thing.Shape.FirstFree(FreeUse.Mend) < 0) return Best(thing, FreeUse.Work, out cell, out looks) || Best(thing, FreeUse.Keeper, out cell, out looks);
            return thing.AlongLine && (NextAlong(thing, Nothing, out Thing next) && AnyPlace(next, out cell, out looks) ||
                                       NextAlong(thing, thing.Shape.Length, out next) && AnyPlace(next, out cell, out looks));
        }

        private static bool AnyPlace(Thing thing, out FloorCell cell, out Facing looks)
            => Best(thing, FreeUse.Mend, out cell, out looks) || Best(thing, FreeUse.Work, out cell, out looks) ||
               Best(thing, FreeUse.Keeper, out cell, out looks);

        private static bool Best(Thing thing, FreeUse use, out FloorCell cell, out Facing looks)
        {
            for (int i = 0; i < thing.Shape.FreeCount; i++)
            {
                FreeSquare free = thing.Shape.Free(i);
                if (free.Use != use || !thing.Reached[i]) continue;
                cell = thing.Shape.FreeCell(i, thing.At, thing.Facing);
                looks = free.Looks.Turned(thing.Facing);
                return true;
            }
            cell = default; looks = default;
            return false;
        }

        private void Refresh()
        {
            if (!_stale) return;
            _stale = false;
            for (int who = 0; who < Goers; who++) Flood(_reached[who], (Goer)who);
            FloodWide();
            for (int i = 0; i < _things.Count; i++) if (i != _hidden) Judge(_things[i]);
            // A belt with no free side is mended from the next piece along, if somebody can stand by that one itself.
            for (int i = 0; i < _things.Count; i++)
            {
                Thing thing = _things[i];
                thing.AlongLine = i != _hidden && thing.Missing > 0 && thing.Shape.MendAlongLine &&
                    (NextAlong(thing, Nothing, out Thing next) && StandsByIt(next) ||
                     NextAlong(thing, thing.Shape.Length, out next) && StandsByIt(next));
            }
            for (int i = 0; i < _things.Count; i++) if (_things[i].AlongLine) _things[i].Missing = 0;
        }

        private static bool StandsByIt(Thing thing) => thing.Missing == 0 && !thing.AlongLine && AnyPlace(thing, out _, out _);

        private bool NextAlong(Thing thing, int along, out Thing next)
        {
            FloorCell cell = PlaceShape.Square(thing.At, thing.Facing, along, 0);
            int there = Has(cell) ? _map[IndexOf(cell)] : Nothing;
            next = there == Nothing ? null : _things[there];
            return next != null;
        }

        private void Judge(Thing thing)
        {
            PlaceShape shape = thing.Shape;
            thing.Missing = 0;
            for (int i = 0; i < shape.FreeCount; i++)
            {
                FreeSquare free = shape.Free(i);
                FloorCell cell = shape.FreeCell(i, thing.At, thing.Facing);
                Goer who = free.Use == FreeUse.Customer || free.Use == FreeUse.Seat ? Goer.Guest : Goer.Staff;
                thing.Reached[i] = Has(cell) && _reached[(int)who][IndexOf(cell)] && (free.Use == FreeUse.Seat || CanStand(cell));
            }
            for (int i = 0; i < shape.FreeCount; i++)
            {
                int group = shape.Free(i).AnyOf;
                bool first = true, any = thing.Reached[i];
                for (int j = 0; group != 0 && j < shape.FreeCount; j++)
                {
                    if (shape.Free(j).AnyOf != group) continue;
                    if (j < i) first = false;
                    any |= thing.Reached[j];
                }
                if (first && !any) thing.Missing++;
            }
        }

        // ---- feet ----

        /// <summary>Is this square filled, so that nobody can be on it even in passing?</summary>
        public bool Filled(FloorCell cell)
            => GroundAt(cell) == Ground.Wall || (_map[IndexOf(cell)] != Nothing && Stops(_things[_map[IndexOf(cell)]]));

        /// <summary>One step this way: true where the feet may go.</summary>
        public bool MayStep(FloorCell from, Facing way, Goer who)
        {
            FloorCell to = from.Step(way);
            return Has(from) && Has(to) && CanStep(IndexOf(from), IndexOf(to), (int)way, who);
        }

        /// <summary>May feet go from this square to the next one, side to side? Never aslant between two corners.</summary>
        private bool CanStep(int from, int to, int way, Goer who)
            => _ground[to] != Ground.Wall && Opens(from, to, way, who) && Opens(to, from, way, who);

        private bool Stops(Thing thing) => thing.Pass == PassRule.Blocks || (thing.Pass == PassRule.Gate && !LeafSwings(thing));

        /// <summary>A gate opens over the squares behind it, so nothing may stand on them.</summary>
        private bool LeafSwings(Thing gate)
        {
            for (int along = 0; along < gate.Shape.Length; along++)
            {
                FloorCell behind = PlaceShape.Square(gate.At, gate.Facing, along, -1);
                if (Has(behind) && (_ground[IndexOf(behind)] == Ground.Wall || _map[IndexOf(behind)] != Nothing)) return false;
            }
            return true;
        }

        private bool Opens(int cell, int other, int way, Goer who)
        {
            int there = _map[cell];
            if (there == Nothing) return true;
            Thing thing = _things[there];
            bool across = ((way - (int)thing.Facing) & 1) == 1;
            switch (thing.Pass)
            {
                case PassRule.Open: return true;
                case PassRule.StepOver: return across;
                case PassRule.Squeeze: return across || _map[other] != there;
                case PassRule.KeeperOnly: return across && who == Goer.Staff;
                case PassRule.Gate: return (across || _map[other] == there) && LeafSwings(thing);
                default: return false;
            }
        }

        private int Neighbour(int index, int way)
        {
            int col = index % Cols, row = index / Cols;
            switch (way)
            {
                case 0: return col + 1 < Cols ? index + 1 : Nothing;
                case 1: return row + 1 < Rows ? index + Cols : Nothing;
                case 2: return col > 0 ? index - 1 : Nothing;
                default: return row > 0 ? index - Cols : Nothing;
            }
        }

        private void Flood(bool[] into, Goer who)
        {
            Array.Clear(into, 0, into.Length);
            int read = 0, write = 0;
            for (int i = 0; i < _waysIn.Count; i++)
                if (_ground[_waysIn[i]] != Ground.Wall && !into[_waysIn[i]]) { into[_waysIn[i]] = true; _queue[write++] = _waysIn[i]; }
            while (read < write)
            {
                int at = _queue[read++];
                for (int way = 0; way < 4; way++)
                {
                    int to = Neighbour(at, way);
                    if (to == Nothing || into[to] || !CanStep(at, to, way, who)) continue;
                    into[to] = true;
                    _queue[write++] = to;
                }
            }
        }

        private bool Block(int index)
        {
            int col = index % Cols, row = index / Cols;
            return col + 1 < Cols && row + 1 < Rows && Clear(index) && Clear(index + 1) && Clear(index + Cols) && Clear(index + Cols + 1);
        }

        private bool Clear(int index)
            => _ground[index] != Ground.Wall && (_map[index] == Nothing || _things[_map[index]].Pass == PassRule.Open);

        /// <summary>The same for two squares by two, moving one square at a time. _try holds the block's upper left square.</summary>
        private void FloodWide()
        {
            Array.Clear(_wide, 0, _wide.Length);
            if (_wideWaysIn.Count == 0) return;
            Array.Clear(_try, 0, _try.Length);
            int read = 0, write = 0;
            for (int i = 0; i < _wideWaysIn.Count; i++)
            {
                int door = _wideWaysIn[i], col = door % Cols, row = door / Cols;
                for (int c = Math.Max(0, col - 1); c <= col; c++)
                    for (int r = Math.Max(0, row - 1); r <= row; r++)
                        if (!_try[r * Cols + c] && Block(r * Cols + c)) { _try[r * Cols + c] = true; _queue[write++] = r * Cols + c; }
            }
            while (read < write)
            {
                int at = _queue[read++];
                _wide[at] = _wide[at + 1] = _wide[at + Cols] = _wide[at + Cols + 1] = true;
                for (int way = 0; way < 4; way++)
                {
                    int to = Neighbour(at, way);
                    if (to == Nothing || _try[to] || !Block(to)) continue;
                    _try[to] = true;
                    _queue[write++] = to;
                }
            }
        }

        // ---- the way from here to there ----

        /// <summary>
        /// The shortest way, first square to last, both named. It goes straight on where it can and always takes
        /// the same turn, so the same room gives the same way. False and empty if there is none.
        /// </summary>
        public bool TryWay(FloorCell from, FloorCell to, Goer who, List<FloorCell> into)
        {
            into.Clear();
            if (!Has(from) || !Has(to) || GroundAt(from) == Ground.Wall || GroundAt(to) == Ground.Wall) return false;
            int start = IndexOf(from), goal = IndexOf(to);
            CountSteps(goal, start, who);
            if (_steps[start] == Far) return false;
            into.Add(from);
            for (int at = start, way = Nothing; at != goal;)
            {
                int next = Nothing, nextWay = Nothing;
                for (int i = 0; i < 4; i++)
                {
                    int turn = way == Nothing ? i : (way + (i == 0 ? 0 : i == 1 ? 1 : i == 2 ? 3 : 2)) & 3;
                    int to2 = Neighbour(at, turn);
                    if (to2 == Nothing || _steps[to2] == Far || _steps[to2] + Cost(at) != _steps[at] || !CanStep(at, to2, turn, who)) continue;
                    next = to2; nextWay = turn;
                    break;
                }
                into.Add(CellOf(next));
                at = next; way = nextWay;
            }
            return true;
        }

        /// <summary>How many steps the way is, a squeeze counting for more; -1 if there is none.</summary>
        public int StepsBetween(FloorCell from, FloorCell to, Goer who = Goer.Staff)
        {
            if (!Has(from) || !Has(to) || GroundAt(from) == Ground.Wall || GroundAt(to) == Ground.Wall) return -1;
            CountSteps(IndexOf(to), IndexOf(from), who);
            int steps = _steps[IndexOf(from)];
            return steps == Far ? -1 : steps;
        }

        /// <summary>The way from the door nearest to it. Of two just as near, the one named first in the rows.</summary>
        public bool TryWayFromDoor(FloorCell to, Goer who, List<FloorCell> into)
        {
            into.Clear();
            if (GroundAt(to) == Ground.Wall) return false;
            CountSteps(IndexOf(to), Nothing, who);
            int best = Nothing;
            for (int i = 0; i < _waysIn.Count; i++)
            {
                int door = _waysIn[i];
                if (_steps[door] == Far || (best != Nothing && (_steps[door] > _steps[best] || (_steps[door] == _steps[best] && door > best)))) continue;
                best = door;
            }
            return best != Nothing && TryWay(CellOf(best), to, who, into);
        }

        /// <summary>The nearest square with a way to a door for somebody a thing was just put down on.</summary>
        public FloorCell NearestFree(FloorCell cell)
        {
            Refresh();
            int best = Nothing, bestAway = Far;
            for (int i = 0; i < _ground.Length; i++)
            {
                int dx = i % Cols - cell.Col, dy = i / Cols - cell.Row, away = dx * dx + dy * dy;
                if (away >= bestAway || !_reached[(int)Goer.Staff][i] || !CanStand(CellOf(i))) continue;
                best = i; bestAway = away;
            }
            return best == Nothing ? cell : CellOf(best);
        }

        /// <summary>
        /// Where somebody ends up who wants to get there and cannot: the square nearest to it that they can walk
        /// to and stand on. Of two just as near, the one with the shorter walk.
        /// </summary>
        public FloorCell NearestTo(FloorCell target, FloorCell from, Goer who = Goer.Staff)
        {
            if (!Has(from)) return from;
            CountSteps(IndexOf(from), Nothing, who);
            int best = Nothing, bestAway = Far;
            for (int i = 0; i < _steps.Length; i++)
            {
                if (_steps[i] == Far || !CanStand(CellOf(i))) continue;
                int dx = i % Cols - target.Col, dy = i / Cols - target.Row, away = dx * dx + dy * dy;
                if (away > bestAway || (away == bestAway && _steps[i] >= _steps[best])) continue;
                best = i; bestAway = away;
            }
            return best == Nothing ? from : CellOf(best);
        }

        private int Cost(int index)
            => _map[index] != Nothing && _things[_map[index]].Pass == PassRule.Squeeze ? SqueezeSteps : 1;

        /// <summary>
        /// Steps from every square to this one, stopping early once the square asked about is known. Leaving a
        /// chair's square is what costs time, so steps[a] = steps[next] + cost(a).
        /// </summary>
        private void CountSteps(int goal, int enough, Goer who)
        {
            for (int i = 0; i < _steps.Length; i++) _steps[i] = Far;
            for (int i = 0; i < _ring.Length; i++) _ring[i].Clear();
            _steps[goal] = 0;
            _ring[0].Add(goal);
            int waiting = 1;
            for (int now = 0; waiting > 0; now++)
            {
                List<int> here = _ring[now % _ring.Length];
                for (int i = 0; i < here.Count; i++)
                {
                    int at = here[i];
                    waiting--;
                    if (_steps[at] != now) continue;   // found a shorter way meanwhile
                    if (at == enough) return;
                    for (int way = 0; way < 4; way++)
                    {
                        int to = Neighbour(at, way);
                        if (to == Nothing || !CanStep(at, to, way, who)) continue;
                        int steps = now + Cost(to);
                        if (steps >= _steps[to]) continue;
                        _steps[to] = steps;
                        _ring[steps % _ring.Length].Add(to);
                        waiting++;
                    }
                }
                here.Clear();
            }
        }

        // ---- small things ----

        private FloorCell CellOf(int index) => new FloorCell(index % Cols, index / Cols);
        private int IndexOf(FloorCell cell) => cell.Row * Cols + cell.Col;

        private int Inside(FloorCell cell)
        {
            if (!Has(cell)) throw new ArgumentOutOfRangeException(nameof(cell), cell + " is off the floor.");
            return IndexOf(cell);
        }

        private int IndexOfThing(int id)
        {
            for (int i = 0; i < _things.Count; i++) if (_things[i].Id == id) return i;
            return Nothing;
        }

        private int Known(int id)
        {
            int index = IndexOfThing(id);
            if (index < 0) throw new ArgumentException("There is no thing with the number " + id + ".", nameof(id));
            return index;
        }

        private void Mark(int index, int value)
        {
            Thing thing = _things[index];
            for (int i = 0; i < thing.Shape.CoverCount; i++) _map[IndexOf(thing.Shape.Cover(i, thing.At, thing.Facing))] = value;
        }

        private void Touch() { _stale = true; Version++; }
    }
}
