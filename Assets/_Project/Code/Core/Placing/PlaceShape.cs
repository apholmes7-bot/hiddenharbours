using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core.Placing
{
    /// <summary>
    /// One kind of thing as the placing rules see it: the squares it fills and the squares it needs. It never
    /// changes, so every copy of the thing on every floor shares it. It turns about its first square.
    /// </summary>
    public sealed class PlaceShape
    {
        private readonly FreeSquare[] _free;
        private readonly FloorCell[] _covers;

        public string Id { get; }
        public int Length { get; }
        public int Depth { get; }
        public PassRule Pass { get; }
        public bool MendAlongLine { get; }
        public int FreeCount => _free.Length;
        public int CoverCount => _covers.Length;
        public FreeSquare Free(int index) => _free[index];

        public PlaceShape(string id, int length, int depth, PassRule pass = PassRule.Blocks, bool mendAlongLine = false,
            IReadOnlyList<FreeSquare> free = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A thing needs an id.", nameof(id));
            if (length < 1 || depth < 1) throw new ArgumentOutOfRangeException(nameof(length), id + " has no size.");
            Id = id; Length = length; Depth = depth; Pass = pass; MendAlongLine = mendAlongLine;
            _free = new FreeSquare[free?.Count ?? 0];
            var covers = new List<FloorCell>();
            for (int i = 0; i < _free.Length; i++)
            {
                _free[i] = free[i];
                bool on = Inside(_free[i].Along, _free[i].Side);
                if (_free[i].Use == FreeUse.Seat && !on) throw new ArgumentException(id + " has a seat that is not on it.");
            }
            for (int along = 0; along < length; along++)
                for (int side = 0; side < depth; side++)
                    if (!IsNotch(along, side)) covers.Add(new FloorCell(along, side));
            if (covers.Count == 0) throw new ArgumentException(id + " fills no square.");
            _covers = covers.ToArray();
        }

        /// <summary>The square this far along the arrow and to its right, once the thing stands here.</summary>
        public static FloorCell Square(FloorCell at, Facing facing, int along, int side)
            => at.Step(facing, along).Step(facing.Clockwise(), side);

        public FloorCell Cover(int index, FloorCell at, Facing facing) => Square(at, facing, _covers[index].Col, _covers[index].Row);
        public FloorCell FreeCell(int index, FloorCell at, Facing facing) => Square(at, facing, _free[index].Along, _free[index].Side);

        /// <summary>The first free square for this use, or -1.</summary>
        public int FirstFree(FreeUse use)
        {
            for (int i = 0; i < _free.Length; i++) if (_free[i].Use == use) return i;
            return -1;
        }

        private bool Inside(int along, int side) => along >= 0 && along < Length && side >= 0 && side < Depth;

        private bool IsNotch(int along, int side)
        {
            for (int i = 0; i < _free.Length; i++)
                if (_free[i].Use != FreeUse.Seat && _free[i].Along == along && _free[i].Side == side) return true;
            return false;
        }
    }
}
