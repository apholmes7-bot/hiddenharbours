using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>The lot in the player's save: read when it opens, written whole into every save the game makes.</summary>
    public sealed partial class LotHere
    {
        private SaveData _game;   // the game this lot belongs to; another one is never written into
        private bool _wasRead;
        private int _dampSeed;
        private readonly List<LotLoad> _toLay = new List<LotLoad>();

        private void ReadSave()
        {
            _game = GameServices.Save?.Current;
            PlacedGroundDto line = PlacedGroundRows.Find(_game, Place.Id);
            _wasRead = line != null && line.LaidOut;
            if (line == null) { Lot = new Lot(Place.Lot, this, Damp); return; }
            Lot = Lot.Read(Place.Lot, line, PlacedGroundRows.Things(_game, Place.Id), this, Damp, Now);
            _toLay.AddRange(Lot.ReadLoads);
            Lot.ReadLoads.Clear();
        }

        // Boards he bought are counted with the lot's own as soon as he is on it. Both numbers go into one file.
        private void CountBoughtBoards()
        {
            SaveData save = GameServices.Save?.Current;
            if (Place.BoardSupply.Length == 0 || !IsHis || !ReferenceEquals(save, _game) || SupplyLocker.Count(save, Place.BoardSupply) == 0) return;
            if (!Lot.Floor.OnFloor(CellAt(ToFloor(Actor.Position)))) return;
            using IDisposable whole = OneFile();
            int bought = 0;
            while (SupplyLocker.TrySpend(save, Place.BoardSupply)) bought++;
            Lot.AddBoards(bought);
            GameServices.Save.Save();
        }

        private void OnSnapshot(SaveSnapshotting _)
        {
            SaveData save = GameServices.Save?.Current;
            if (Lot == null || save == null || !ReferenceEquals(save, _game)) return;
            if (!_wasRead && !IsHis) return;   // nobody has touched it: no line says so
            WriteTo(save);
        }

        private void WriteTo(SaveData save)
        {
            var loads = new List<LotLoad>();
            foreach (Armful it in _lying)
            {
                Vector2 at = ToFloor(it.Load.Transform.position);
                loads.Add(new LotLoad(it.Goods, it.Count, it.From, at.x, at.y, it.Row));
            }
            loads.AddRange(_toLay);
            var things = new List<PlacedThingDto>();
            PlacedGroundRows.Put(save, Lot.Write(Place.Id, things, loads), things);
            _wasRead = true;
        }

        // As soon as there are hands that know how a load looks: what lay about, what had no room, and what was in his arms.
        private void LayOutLoads(in InteractActor actor)
        {
            if (_toLay.Count == 0 && Lot.HadNoRoom.Count == 0 && (_held != null || Lot.Carrying == LotGoods.None)) return;
            ILoadHands hands = Hands;
            if (hands == null) return;
            foreach (LotPieceDef def in Lot.HadNoRoom) Say("No room for the " + def.Name.ToLowerInvariant() + " now. " + (def.CostBoards > 0 ? BoardsBackWords : HeapBackWords));
            Lot.HadNoRoom.Clear();
            foreach (LotLoad it in _toLay)
            {
                var lies = new Armful { Goods = it.Goods, Count = it.Count, From = it.From, Row = it.Row, Load = hands.LayLoad(LookOf(it.Goods, it.From), ToWorld(it.Across, it.Down)) };
                Listen(lies);
                _lying.Add(lies);
                lies.Load.Transform.SetParent(transform, true);
            }
            _toLay.Clear();
            if (_held == null && Lot.Carrying != LotGoods.None) Settle(actor.Position);
        }

        internal const string BoardsBackWords = "Its boards are yours again.", HeapBackWords = "What was in it is yours again.";

        private void Listen(Armful it)
        {
            it.Load.StandsBack = StandsBack;
            it.Load.Lifted += OnLifted;
            it.Load.Placed += OnPlaced;
        }
    }
}
