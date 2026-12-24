#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>One building of the common room form, as read. What each field means, and the frame it is in
    /// (house metres, +y the front door's side, +x to your left as you come in):
    /// <c>docs/art/rigs/room-plans-1/FORM.md</c>.</summary>
    public struct RoomPlan
    {
        public string Id, Place, Building, Name, Use, Record;

        /// <summary>The kit the plan came from, and which of the three old forms it was written in.</summary>
        public string Kit, Dialect;

        /// <summary>How it stands, and which house directions are right and down on the screen.</summary>
        public int Facing;
        public Vector2 ScreenRight, ScreenDown;

        public Vector2 Size, Ground;
        public float Floor;
        public List<Storey> Storeys;

        public struct Storey
        {
            public string Id;
            public float Rise;
            public List<Picture> Pictures;
            public List<Strip> Strips;
            public List<Vector2[]> Outline;
            public List<Room> Rooms;
            public List<Partition> Partitions;
            public List<Doorway> Doorways;
            public List<Door> Doors;
            public List<Window> Windows;
            public List<Stair> Stairs;
            public List<Hole> Holes;
            public List<Fixed> FixedThings;
            public List<Row> Rows;
            public List<Spot> Places;
            public List<Lamp> Lamps;
            public List<string> LitEvening, LitNight;
            public List<ExtraSet> Sets;

            /// <summary>What is added in the festive season. It takes nothing away.</summary>
            public ExtraSet Festive;
        }

        /// <summary>A room picture. <see cref="PivotZ"/> is how high its pivot is above the floor.</summary>
        public struct Picture
        {
            public string File, StripsFile;
            public Vector2Int Size;
            public Vector2 Pivot;
            public float PivotZ;
        }

        /// <summary>One partition once more by itself: its cell in the strips sheet (x, y, width, height).</summary>
        public struct Strip
        {
            public string Id;
            public int Picture;
            public RectInt Cell;
            public Vector2 Pivot;
            public float Near;
        }

        public struct Room
        {
            public string Id, Name, Kind, Floor, Wall;
            public List<Rect> Areas;
        }

        public struct Partition
        {
            public Rect Rect;
            public float High, Near;
            public string Strip;
        }

        /// <summary><see cref="AlongX"/>: the wall it is in runs along x. A hatch is not for walking.</summary>
        public struct Doorway
        {
            public Vector2 At;
            public float Clear;
            public bool AlongX, Hatch;
        }

        public struct Door
        {
            public string Wall, Room;
            public Vector2 At, From, To;
            public float Clear, Drawn;
            public bool Shut, Main;
        }

        /// <summary>A height that was measured nowhere is NaN.</summary>
        public struct Window
        {
            public string Wall;
            public float At, Width, Sill, Head;
            public bool Drawn;
        }

        public struct Stair
        {
            public Rect Rect;
            public Vector2 Foot;
            public float Rise;
            public string To;
        }

        public struct Hole
        {
            public Rect Rect;
            public Vector2 Arrive;
        }

        public struct Fixed
        {
            public string What;
            public Rect Rect;
            public float High;
            public bool Blocks;
        }

        /// <summary>Drawn in this order. Within <see cref="Stand"/> the smaller <see cref="Row.Near"/> first;
        /// <see cref="On"/> straight after the row it stands on.</summary>
        public enum Layer { Floor, Wall, Stand, On }

        /// <summary>One piece. <see cref="Options"/> is the kit's own text, unread.</summary>
        public struct Row
        {
            public string Id, Kit, Key, Name, Way, Options, Picture, Faces, Mount, On;
            public int Frame;
            public Vector2 At;
            public float Z, High, Near;
            public Rect Rect;
            public bool Blocks;
            public Layer Layer;
        }

        /// <summary>Where a person stands, sits or lies. <see cref="On"/> is the row, or null.</summary>
        public struct Spot
        {
            public string Use, On, Faces, Pillow, Room;
            public Vector2 At;
            public Vector2? Stand;
            public float Z;
        }

        /// <summary>A light. One that is not drawn hangs from a ceiling nobody sees, and has no row.</summary>
        public struct Lamp
        {
            public string Id;
            public Vector2 At;
            public float Z;
            public bool Drawn;
        }

        /// <summary>A supper, a shut shop: the rows to take away, and what to add.</summary>
        public struct ExtraSet
        {
            public string Name, Note;
            public List<string> TakeAway;
            public List<Row> Rows;
            public List<Spot> Places;
            public List<Lamp> Lamps;
        }

        /// <summary>The pixel a point lands on, right of and below the pivot of <paramref name="picture"/>.</summary>
        public Vector2 PixelOf(Vector2 at, float z, in Picture picture)
        {
            Vector2 v = at - Ground;
            return new Vector2(Vector2.Dot(ScreenRight, v) * PixelsPerMetre,
                (Vector2.Dot(ScreenDown, v) * DepthScale - (z - picture.PivotZ) * HeightScale) * PixelsPerMetre);
        }

        public const float PixelsPerMetre = 32f, DepthScale = 0.6427876f, HeightScale = 0.7660444f;
    }
}
#endif
