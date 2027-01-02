using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// Who stands where the lot has things. Nothing is set down, pushed or shut on a machine, a trailer, a villager or the player.
    /// When the lot is laid out round them, a machine goes to the nearest clear spot off the lot, and he to the nearest square
    /// with a way to the door.
    /// </summary>
    public sealed partial class LotHere
    {
        private const float Brushes = 0.08f;       // as much as the solid of a thing stands back from its squares
        private const float WellInside = 0.25f;    // what only leans against a thing is left where it is

        private bool _anybody;
        private int _askedAt = -1;

        private Rect Whole => InWorld(new Rect(0f, 0f, Lot.Def.Cols, Lot.Def.Rows), 0f);

        // A rectangle of squares, drawn in by so many metres, as the ground it is in the world.
        private Rect InWorld(Rect squares, float drawnIn)
        {
            Vector2 a = ToWorld(squares.xMin, squares.yMax), b = ToWorld(squares.xMax, squares.yMin);
            return Rect.MinMaxRect(a.x + drawnIn, a.y + drawnIn, b.x - drawnIn, b.y - drawnIn);
        }

        private bool StoodOn(FloorCell cell)
        {
            Rect ground = InWorld(new Rect(cell.Col, cell.Row, 1f, 1f), Brushes);
            // A ghost asks for many squares a frame, and mostly there is nobody on the whole lot.
            if (_askedAt != Time.frameCount) { _askedAt = Time.frameCount; _anybody = GroundStanders.AnyOn(Whole); }
            return _anybody && GroundStanders.AnyOn(ground);
        }

        // Only what the lot itself puts there: the camper and its lamp stood in the world before.
        private bool IsInTheWay(LotThing thing) => thing.Def.Picture.IsDrawn && !thing.Piece.WalkedOver;

        private void MakeRoomForMachines()
        {
            Rect whole = Whole;
            for (int i = 0; i < GroundStanders.Count; i++)
            {
                IStandsOnGround who = GroundStanders.Get(i);
                if (!GroundStanders.IsOn(who, whole)) continue;
                for (int k = 0; k < Lot.Floor.PieceCount; k++)
                {
                    FactoryPiece piece = Lot.Floor.PieceAt(k);
                    LotThing thing = Lot.Find(piece.Id);
                    if (thing == null || !IsInTheWay(thing) || !GroundStanders.IsOn(who, InWorld(Ground(piece), WellInside))) continue;
                    who.StandOutside(whole);
                    break;
                }
            }
        }

        // Whoever can be put somewhere (a player) goes to the nearest square with a way to the door, unless he stands on one.
        private void MakeRoomForPlayers()
        {
            for (int i = 0; i < GroundStanders.Count; i++)
            {
                IStandsOnGround who = GroundStanders.Get(i);
                _feet.Clear();
                if (!who.TryOutline(_feet)) continue;
                Vector2 middle = Vector2.zero;
                foreach (Vector2 corner in _feet) middle += corner / _feet.Count;
                FloorCell at = CellAt(ToFloor(middle));
                if (!Lot.Floor.OnFloor(at)) continue;
                FactoryPiece under = Lot.Floor.On(at);
                LotThing thing = under != null ? Lot.Find(under.Id) : null;
                if (thing != null && !IsInTheWay(thing)) continue;
                if (Lot.NearestWithAWay(at, out FloorCell to) && !to.Equals(at)) who.StandAt(ToWorld(to.Col + 0.5f, to.Row + 0.5f));
            }
        }

        private readonly List<Vector2> _feet = new List<Vector2>();
    }
}
