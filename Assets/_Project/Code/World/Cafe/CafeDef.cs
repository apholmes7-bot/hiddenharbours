using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>What stands on one square of a shop's floor.</summary>
    public enum CafeSquare { Free, Table, Fixed, Door }

    /// <summary>One place to sit at a table: metres from the table's middle, and the way the sitter faces.</summary>
    [Serializable]
    public struct CafeSeat
    {
        [Tooltip("Metres east and north of the table's middle.")]
        public Vector2 FromTable;
        [Tooltip("The way the sitter faces, degrees clockwise from north.")]
        public float HeadingDegrees;
    }

    /// <summary>One table of a shop's room, where it stands and who can sit at it.</summary>
    [Serializable]
    public struct CafeTable
    {
        [Tooltip("The table's name within its room (window, door, big).")]
        public string Id;
        [Tooltip("Metres east and north of the building's middle.")]
        public Vector2 Position;
        public CafeSeat[] Seats;
    }

    /// <summary>
    /// <b>A small eating place: its hours, its lamps and its floor plan.</b> Everything here is the owner's to tune
    /// (rule 6). The floor plan (squares, tables, seats) is written from the art's manifest by the building's own
    /// step, in metres from the building's middle. Whether it is open is worked out from the clock, never saved.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Cafe", fileName = "Cafe")]
    public sealed class CafeDef : ScriptableObject
    {
        [Tooltip("Stable id, `cafe.snake_case`.")]
        public string Id = "cafe.the_big_pot";
        [Tooltip("The name on the sign.")]
        public string DisplayName = "The Big Pot";

        [Header("Hours")]
        [Range(0f, 24f)] public float OpensHour = 7f;
        [Range(0f, 24f)] public float ClosesHour = 15f;
        [Tooltip("The days it stays shut all day.")]
        public Weekday[] ShutDays = { Weekday.Monday };
        [Tooltip("Someone works inside from this hour on a day it opens: the room's lamps may burn.")]
        [Range(0f, 24f)] public float WorkFromHour = 5.42f;
        [Tooltip("The tidying is done and everyone has left by this hour.")]
        [Range(0f, 24f)] public float WorkUntilHour = 16.5f;
        [Tooltip("The kitchen stove's smoke rises from this hour on a day it opens.")]
        [Range(0f, 24f)] public float SmokeFromHour = 5.5f;
        [Range(0f, 24f)] public float SmokeUntilHour = 15f;
        [Tooltip("Real seconds between looks at the clock.")]
        [Min(0.05f)] public float CheckRealSeconds = 0.5f;

        [Header("Going in")]
        [Tooltip("Real seconds the roof takes to lift off, then the street wall.")]
        [Min(0f)] public float RoofLiftSeconds = 0.22f;
        [Min(0f)] public float StreetLiftSeconds = 0.22f;

        [Header("Lamps")]
        [Tooltip("The bracket lamp by the door burns every night, open or shut.")]
        [Min(0f)] public float DoorLampReachMetres = 10f;
        [Min(0f)] public float DoorLampIntensityScale = 1.7f;
        [Min(0f)] public float RoomLampReachMetres = 4f;
        [Min(0f)] public float RoomLampIntensityScale = 0.35f;

        [Header("The floor (written from the art's manifest)")]
        [Tooltip("The south-west corner of the south-west square, metres from the building's middle.")]
        public Vector2 GridCorner;
        [Min(0.1f)] public float SquareMetres = 1f;
        [Min(1)] public int Columns = 1;
        [Tooltip("Row by row from the street, west to east.")]
        public CafeSquare[] Squares = Array.Empty<CafeSquare>();
        public CafeTable[] Tables = Array.Empty<CafeTable>();
        [Tooltip("The table by the door's first place, in the way of the queue, until it is moved to its place in Tables.")]
        public CafeTable TableInTheWay;

        [Header("Serving")]
        public CafeServing.Rules Serving = new CafeServing.Rules();
        public CafeServing.Stations ServingStations;
        public CafeWords Words = new CafeWords();
        public CafeLines Lines = new CafeLines();

        public int Rows => Columns > 0 ? Squares.Length / Columns : 0;

        public CafeSquare SquareAt(int column, int row) => Squares[row * Columns + column];

        public Vector2 SquareCentre(int column, int row) =>
            GridCorner + new Vector2(column + 0.5f, row + 0.5f) * SquareMetres;

        public int SeatCount
        {
            get
            {
                int n = 0;
                foreach (CafeTable t in Tables) n += t.Seats?.Length ?? 0;
                return n;
            }
        }

        /// <summary>True on a day it opens at all.</summary>
        public bool OpensOn(Weekday day) => Array.IndexOf(ShutDays, day) < 0;

        /// <summary>True while a guest may come in.</summary>
        public bool IsOpenAt(Weekday day, float hour) => OpensOn(day) && hour >= OpensHour && hour < ClosesHour;

        /// <summary>True while someone works inside, open or not.</summary>
        public bool IsWorkedAt(Weekday day, float hour) => OpensOn(day) && hour >= WorkFromHour && hour < WorkUntilHour;

        public bool SmokesAt(Weekday day, float hour) => OpensOn(day) && hour >= SmokeFromHour && hour < SmokeUntilHour;
    }
}
