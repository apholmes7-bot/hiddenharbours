using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using UnityEngine;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>A working floor as it stands when somebody first walks in.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Factory/Floor")]
    public sealed class FactoryFloorDef : ScriptableObject
    {
        /// <summary>One piece in its starting place. Squares count from 0 at the back wall's left corner.</summary>
        [Serializable]
        public struct StartingPiece
        {
            public FactoryPieceDef Piece;
            public int Col, Row;
            public Facing Facing;
        }

        [Tooltip("Stable id, factoryfloor.snake_case. Never changed once used.")]
        public string Id;
        [Min(1)] public int Cols = 1;
        [Min(1)] public int Rows = 1;
        [Tooltip("The floor's clock moves in steps of this many thousandths of a second.")]
        [Min(1)] public int StepMs = 1;
        [Tooltip("How many squares away a person can still reach a piece.")]
        [Min(1)] public int ReachSquares = 1;
        [Tooltip("How long a worker takes to walk to another job, in thousandths of a second.")]
        [Min(0)] public int ChangeJobMs;
        [Tooltip("How long a worker walks over one square, in thousandths of a second. 0: every way takes the time above.")]
        [Min(0)] public int WalkMsASquare;
        [Tooltip("How long somebody stands shaking their head before a thing they cannot get to, in thousandths of a second.")]
        [Min(0)] public int ShakeMs;
        [Tooltip("Do the things here need mending now and then?")]
        public bool Wears;
        [Tooltip("Finished crates the shipping corner has room for.")]
        [Min(0)] public int ShippingRoom;
        [Tooltip("With the clipboard in hand, a press shorter than this turns a piece; a longer one takes hold of it.")]
        [Min(0.01f)] public float HoldSeconds = 0.01f;
        [Tooltip("What a full tray weighs. The game's own rule for carried weight slows the walk by it.")]
        [Min(0f)] public float TrayKg;
        [Tooltip("What spilled goods are put in.")]
        public FactoryPieceDef Tote;
        public List<StartingPiece> Start = new List<StartingPiece>();
        [Tooltip("Squares inside doors, where nothing may stand.")]
        public List<Vector2Int> DoorMarks = new List<Vector2Int>();

        public FactoryFloor BuildFloor(int waiting)
        {
            var marks = new List<FloorCell>();
            foreach (Vector2Int mark in DoorMarks) marks.Add(new FloorCell(mark.x, mark.y));
            var floor = new FactoryFloor(new FactoryFloorSpec(Id, Cols, Rows, StepMs, ReachSquares, ChangeJobMs, ShippingRoom,
                Tote == null ? null : Tote.BuildSpec(), WalkMsASquare, ShakeMs, Wears), waiting, marks);
            foreach (StartingPiece start in Start)
                floor.Place(start.Piece.BuildSpec(), new FloorCell(start.Col, start.Row), start.Facing);
            return floor;
        }
    }
}
