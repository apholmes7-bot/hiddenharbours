using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core.Placing
{
    /// <summary>Who stands on a free square, and what for. The numbers are kept in assets: add at the end only.</summary>
    public enum FreeUse
    {
        /// <summary>Works at it: feeds a machine, takes from a store.</summary>
        Work = 0,
        /// <summary>Clears, serves and mends it. Leave it out when that is done from the work square.</summary>
        Mend = 1,
        /// <summary>Buys, orders or looks.</summary>
        Customer = 2,
        /// <summary>Serves, on the staff's side.</summary>
        Keeper = 3,
        /// <summary>Sits. The one use whose square lies ON the thing: it is the chair's own square.</summary>
        Seat = 4
    }

    /// <summary>What walking feet may do where a thing stands. The numbers are kept in assets: add at the end only.</summary>
    public enum PassRule
    {
        /// <summary>Nobody walks through.</summary>
        Blocks = 0,
        /// <summary>Everybody walks over it: a mat, a path, an open gate.</summary>
        Open = 1,
        /// <summary>Steps over a belt: across the arrow, never along it.</summary>
        StepOver = 2,
        /// <summary>A table with its chairs: past a chair, slowly, one at a time; never through the table.</summary>
        Squeeze = 3,
        /// <summary>A flap or gap at a counter: staff pass across the arrow, guests do not.</summary>
        KeeperOnly = 4,
        /// <summary>A gate that anybody can open: across the arrow, as long as the squares behind it are free for its leaf.</summary>
        Gate = 5
    }

    /// <summary>
    /// One square that must be free and reachable for a thing to be of use. It is named on the thing as it
    /// points right: Along counts squares along the arrow from the first square, Side counts squares to the
    /// arrow's right, which is towards the front. So the square before a 2 x 1 table is (0, 1), the one
    /// behind it (0, -1). It turns with the thing.
    ///
    /// <para>A square inside the thing's own rectangle is a notch in it: the thing does not fill that square
    /// (the scale, where the weigher stands inside). Only a Seat lies on the thing itself.</para>
    /// </summary>
    [Serializable]
    public struct FreeSquare
    {
        public FreeUse Use;
        [Tooltip("Squares along the arrow, from the first square.")]
        public int Along;
        [Tooltip("Squares to the arrow's right. 0 is the thing's first row, its depth is the row in front of it, -1 the row behind.")]
        public int Side;
        [Tooltip("0: this square is needed by itself. Squares with the same other number stand in for each other: one of them is enough.")]
        public int AnyOf;
        [Tooltip("The way the person looks, on a thing that points right. Up looks from the front square at the thing.")]
        public Facing Looks;
        [Tooltip("Where the feet go, in metres from the middle of the square: x along the arrow, y to its right. For the picture only.")]
        public Vector2 Foot;

        public FreeSquare(FreeUse use, int along, int side, int anyOf = 0, Facing looks = Facing.Up, Vector2 foot = default)
        {
            Use = use; Along = along; Side = side; AnyOf = anyOf; Looks = looks; Foot = foot;
        }
    }

    /// <summary>
    /// What a thing asks of the floor round it. Put one field of this type in the thing's own definition, next
    /// to its length and depth: <c>public PlaceNeeds Needs = new PlaceNeeds();</c>
    /// </summary>
    [Serializable]
    public sealed class PlaceNeeds
    {
        public PassRule Pass;
        [Tooltip("A belt: with no free side of its own it is mended from the next piece along the line.")]
        public bool MendAlongLine;
        public List<FreeSquare> Free = new List<FreeSquare>();

        public PlaceShape Build(string id, int length, int depth) => new PlaceShape(id, length, depth, Pass, MendAlongLine, Free);
    }
}
