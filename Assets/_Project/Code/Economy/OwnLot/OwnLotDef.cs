using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>A piece of ground of one's own as it is first given, and every number that sets its pace.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lot/Lot")]
    public sealed class OwnLotDef : ScriptableObject
    {
        [Serializable]
        public struct StartingPiece
        {
            public LotPieceDef Piece;
            public int Col, Row;
            public Facing Facing;
        }

        [Serializable]
        public struct Price
        {
            public LotGoods Goods;
            [Min(0)] public int Coins;
        }

        [Serializable]
        public struct Neighbour
        {
            [Tooltip("For the notes only; nobody is named in the test.")]
            public string Name;
            public Color Coat;
            [Tooltip("When they come through the gate, in hours.")]
            [Range(0f, 24f)] public float Hour;
            [Tooltip("The dearest price they will pay, as a share of the plain one.")]
            [Min(0)] public int PaysPercent;
            [Tooltip("The most they carry home.")]
            [Min(1)] public int Most;
            [Tooltip("What they look for, best liked first.")]
            public LotGoods[] Wants;
        }

        [Tooltip("Stable id, ownlot.snake_case. Never changed once used.")]
        public string Id;
        [Header("The ground")]
        [Min(1)] public int Cols = 1;
        [Min(1)] public int Rows = 1;
        public List<StartingPiece> Start = new List<StartingPiece>();
        [Tooltip("Squares by the door where nothing may stand.")]
        public List<Vector2Int> DoorMarks = new List<Vector2Int>();
        [Tooltip("The square the clipboard hangs over, on the camper's side.")]
        public Vector2Int Nail;
        [Tooltip("The square one steps out onto.")]
        public Vector2Int Doorstep;
        [Tooltip("Squares either side of the doorstep from which the door is reached too.")]
        [Min(0)] public int DoorReach = 1;
        [Header("Rough grass")]
        [Tooltip("Nights after cutting until it sprouts, is thin, low, middling and tall again. Empty: a lot without grass.")]
        public int[] GrassNights = Array.Empty<int>();
        [Tooltip("Squares trodden bare, where nothing grows.")]
        public List<Vector2Int> Trodden = new List<Vector2Int>();
        [Tooltip("Squares of hay in one armful.")]
        [Min(1)] public int HayArmful = 1;
        [Header("The floor's own clock and reach")]
        [Min(1)] public int StepMs = 1;
        [Min(1)] public int ReachSquares = 1;
        [Min(0.01f)] public float HoldSeconds = 0.01f;
        public FactoryPieceDef Tote;
        [Header("The day")]
        [Tooltip("Real seconds for one hour.")]
        [Min(0.1f)] public float SecondsAnHour = 1f;
        [Range(0, 23)] public int WakeHour;
        [Range(1, 24)] public int LateHour = 24;
        [Tooltip("Nights with fog, counted from 0. In the game the weather answers this.")]
        public List<int> FoggyNights = new List<int>();
        [Tooltip("Days after which the test shows what has become of the place.")]
        [Min(1)] public int DaysShown = 1;
        [Header("What it takes")]
        [Tooltip("Strokes the arms have in them each day.")]
        [Min(1)] public int StrokesADay = 1;
        [Min(0.05f)] public float StrokeSeconds = 0.05f;
        [Tooltip("The most of one thing carried at a time.")]
        [Min(1)] public int Armful = 1;
        [Min(0)] public int FirstBoards, FirstCoins, FishEachMorning;
        [Header("The night's work")]
        [Tooltip("How dry a fish must be, and what a clear night and a foggy one add.")]
        [Min(1)] public int DryEnough = 1;
        [Min(0)] public int ClearNightDries, FoggyNightDries;
        [Tooltip("Watered nights from seed to pulling.")]
        [Min(1)] public int NightsToGrow = 1;
        [Min(1)] public int BunchesABed = 1;
        [Tooltip("Sown one after another. Empty: radishes.")]
        public List<LotGoods> Crops = new List<LotGoods>();
        [Header("The table at the gate")]
        public List<Price> Prices = new List<Price>();
        [Tooltip("The three prices to choose from, as shares of the plain one.")]
        public int[] PricePercents = { 100 };
        [Min(0)] public int FirstPrice;
        public List<Neighbour> Neighbours = new List<Neighbour>();
        [Tooltip("Hours a neighbour stops at the table. They make up their mind halfway.")]
        [Min(0.01f)] public float StopHours = 0.01f;
        [Header("What can be set down")]
        public List<LotPieceDef> ToSetDown = new List<LotPieceDef>();
        [Tooltip("Known, so that one in a save still stands, but not on the list.")]
        public List<LotPieceDef> NotOnTheList = new List<LotPieceDef>();

        public int PriceOf(LotGoods goods, int percent)
        {
            for (int i = 0; i < Prices.Count; i++)
                if (Prices[i].Goods == goods) return Math.Max(1, (Prices[i].Coins * percent + 50) / 100);
            return 0;
        }

        /// <summary>A piece that may stand here, by its id, or null.</summary>
        public LotPieceDef FindPiece(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (StartingPiece start in Start) if (start.Piece != null && start.Piece.Id == id) return start.Piece;
            foreach (LotPieceDef def in ToSetDown) if (def != null && def.Id == id) return def;
            foreach (LotPieceDef def in NotOnTheList) if (def != null && def.Id == id) return def;
            return null;
        }

        public FactoryFloor BuildFloor()
        {
            var marks = new List<FloorCell>();
            foreach (Vector2Int mark in DoorMarks) marks.Add(new FloorCell(mark.x, mark.y));
            var floor = new FactoryFloor(new FactoryFloorSpec(Id, Cols, Rows, StepMs, ReachSquares, 0, 0, Tote.BuildSpec()), 0, marks, true);
            floor.Room.AddSpot(new FloorCell(Doorstep.x, Doorstep.y));
            // The clipboard is taken from the square under its nail or the one on either side.
            var nail = new List<FloorCell>();
            for (int side = -1; side <= 1; side++)
            {
                var under = new FloorCell(Nail.x + side, Nail.y + 1);
                if (floor.OnFloor(under)) nail.Add(under);
            }
            if (nail.Count > 0) floor.Room.AddSpot(nail.ToArray());
            return floor;
        }
    }
}
