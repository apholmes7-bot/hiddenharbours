using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>What is in his hands survives a save and a load</b> (save v30, <see cref="SaveData.HeldItems"/>).
    ///
    /// <para><b>Written</b> just before every save (<see cref="SaveSnapshotting"/>): one row per occupied hand,
    /// the kind, the placed thing's authored id (<see cref="ISavedCarriable.SaveInstanceId"/>) and what is in it
    /// (a pail's catch, a can's litres). A landed catch in the hand has no placed twin, so its row carries the
    /// catch itself and no id. The shopping bag keeps its own rows (<see cref="ShoppingBagContents"/>) and is
    /// not written here; neither is a thing with no authored id (it could not be found again). The rod or
    /// shovel on his back is a row with no hand.</para>
    ///
    /// <para><b>Put back</b> on <see cref="GameLoaded"/>: each row goes into the hand it was in. A placed thing
    /// is found by its id among the loaded ones (<see cref="SavedCarriables"/>) and lifted from its scene spot,
    /// so it is never in two places; its contents are put back first. A thing whose region is not loaded yet
    /// waits, and is lifted into his hand the moment its region loads, unless he has filled that hand since
    /// (then it stays at its scene spot, with everything that was in it). A waiting row is written again on every
    /// save, so nothing is lost by saving before its region loads.</para>
    ///
    /// <para><b>Per player.</b> The rows are keyed by <see cref="SaveKey"/>; with one player that is the local
    /// key. Co-op gives each player's hands his own key.</para>
    /// </summary>
    public sealed partial class CarryHands
    {
        [Tooltip("The save key these hands write their rows under (SavePlayerKeys). Empty = the local player, " +
                 "the only player a save holds today. Co-op gives each player's hands his own key.")]
        [SerializeField] private string _saveKey = "";

        private readonly List<HeldItemDto> _waitingHeld = new List<HeldItemDto>();

        /// <summary>The key these hands' rows are filed under.</summary>
        public string SaveKey => SavePlayerKeys.Normalise(_saveKey);

        /// <summary>How many saved hand rows are still waiting for their thing's region to load. For tests.</summary>
        public int WaitingRestores => _waitingHeld.Count;

        private void SubscribeSaveSignals()
        {
            EventBus.Subscribe<GameLoaded>(OnGameLoadedRestoreHeld);
            EventBus.Subscribe<SaveSnapshotting>(OnSaveSnapshottingWriteHeld);
        }

        private void UnsubscribeSaveSignals()
        {
            EventBus.Unsubscribe<GameLoaded>(OnGameLoadedRestoreHeld);
            EventBus.Unsubscribe<SaveSnapshotting>(OnSaveSnapshottingWriteHeld);
        }

        private void OnGameLoadedRestoreHeld(GameLoaded _)
        {
            if (_slots.Left is CarriableSupplyBag bag) Forget(bag);   // one of his supplies: it is among them again
            RestoreHeld(GameServices.Save?.Current);
        }

        private void OnSaveSnapshottingWriteHeld(SaveSnapshotting _)
        {
            WriteHeld(GameServices.Save?.Current);
            WriteGround(GameServices.Save?.Current);
        }

        // ---- write ---------------------------------------------------------------------------------

        /// <summary>
        /// Write what is in these hands into <paramref name="save"/> (replacing these hands' rows), plus any row
        /// still waiting for its region whose hand is still free. Public so a test drives it without a save
        /// service.
        /// </summary>
        public void WriteHeld(SaveData save)
        {
            if (save == null) return;
            var rows = new List<HeldItemDto>(2);
            int taken = 0;
            if (_slots.SpansBoth) taken |= AddRow(rows, _slots.Left, CarryHandSide.Both);
            else
            {
                taken |= AddRow(rows, _slots.Right, CarryHandSide.Right);
                taken |= AddRow(rows, _slots.Left, CarryHandSide.Left);
            }
            AddBackRow(rows);
            int used = HandsInUse();
            for (int i = 0; i < _waitingHeld.Count; i++)
            {
                int bits = CarriedItemRows.HandBits(_waitingHeld[i].Hand);
                if (CarriedItemRows.IsOnBack(_waitingHeld[i]))
                {
                    if (Slung == null) rows.Add(Copy(_waitingHeld[i]));
                    continue;
                }
                if (bits == 0 || (bits & (taken | used)) != 0)
                {
                    // No hand for it now: it will be at its scene spot, and its catch is filed under its own id,
                    // where it looks when it wakes.
                    StoredContainers.WriteCatchRows(save, _waitingHeld[i].InstanceId, _waitingHeld[i].KindId,
                                                    _waitingHeld[i].Catch);
                    continue;
                }
                taken |= bits;
                rows.Add(Copy(_waitingHeld[i]));
            }
            CarriedItemRows.WriteHeld(save, SaveKey, rows);
        }

        // On his back: a row with no hand.
        private void AddBackRow(List<HeldItemDto> rows)
        {
            if (Slung is not ISavedCarriable tool || string.IsNullOrEmpty(tool.SaveInstanceId)) return;
            var row = new HeldItemDto { Hand = (int)CarryHandSide.None, KindId = tool.DefId ?? "", InstanceId = tool.SaveInstanceId };
            if (!CarriedItemRows.IsOnBack(row)) return;   // WriteBackToolAshore, or the deck, has it
            tool.SaveContents(row.Catch, out row.Litres);
            rows.Add(row);
        }

        private static int AddRow(List<HeldItemDto> rows, ICarriable thing, CarryHandSide side)
        {
            if (thing == null) return 0;
            var row = new HeldItemDto { Hand = (int)side, KindId = thing.DefId ?? "" };
            if (thing is CarriableCatch held && held.HasItem)
            {
                HoldCatchCodec.Capture(new[] { held.Item }, row.Catch);
            }
            else if (thing is ISavedCarriable saved && !string.IsNullOrEmpty(saved.SaveInstanceId))
            {
                row.InstanceId = saved.SaveInstanceId;
                saved.SaveContents(row.Catch, out row.Litres);
            }
            else return 0;   // the bag (its own rows), or a thing that could not be found again
            if (string.IsNullOrEmpty(row.KindId)) return 0;
            rows.Add(row);
            return CarriedItemRows.HandBits(row.Hand);
        }

        // ---- restore -------------------------------------------------------------------------------

        /// <summary>
        /// Put back what <paramref name="save"/> says was in these hands. Only free hands are filled; a row that
        /// cannot go in (the hand is taken, the thing is elsewhere, its kind is gone) is let go and the thing
        /// stays where it is. A placed thing that is not loaded yet waits (<see cref="WaitingRestores"/>).
        /// Public so a test drives it without a load.
        /// </summary>
        public void RestoreHeld(SaveData save)
        {
            _waitingHeld.Clear();
            if (save == null) return;
            List<HeldItemDto> rows = CarriedItemRows.Held(save, SaveKey);
            for (int i = 0; i < rows.Count; i++)
                if (!TryRestoreRow(rows[i])) _waitingHeld.Add(Copy(rows[i]));
        }

        /// <summary>Try the waiting rows again (a region has loaded since). Called once a frame while any wait;
        /// a thing whose hand he has filled meanwhile stays at its scene spot, and still gets back what was in it.
        /// Public so a test settles it without a frame.</summary>
        public void KeepWaitingHeld()
        {
            if (_waitingHeld.Count == 0) return;
            for (int i = _waitingHeld.Count - 1; i >= 0; i--)
            {
                HeldItemDto row = _waitingHeld[i];
                if (!string.IsNullOrEmpty(row.InstanceId) && (CarriedItemRows.HandBits(row.Hand) & HandsInUse()) != 0)
                {
                    if (row.Catch == null || row.Catch.Count == 0) { _waitingHeld.RemoveAt(i); continue; }
                    row.Hand = (int)CarryHandSide.None;   // his hand is his; only the catch still waits
                }
                if (TryRestoreRow(row)) _waitingHeld.RemoveAt(i);
            }
        }

        /// <summary>True when the row is settled (restored, or let go for good); false when its thing is not
        /// loaded yet and the row should wait.</summary>
        private bool TryRestoreRow(HeldItemDto row)
        {
            var side = (CarryHandSide)row.Hand;
            bool hasCatch = row.Catch != null && row.Catch.Count > 0;
            if (hasCatch && GameServices.CatchFactory == null) return false;   // nothing could be rebuilt yet
            if (string.IsNullOrEmpty(row.InstanceId))
                return CarriedItemRows.HandBits(row.Hand) == 0 || RestoreCatchInHand(row, side);

            if (!SavedCarriables.TryGet(row.InstanceId, out ISavedCarriable thing)) return false;
            if (thing.Transform == null) return true;
            if (_slots.SideOf(thing) != CarryHandSide.None || thing.AwayFromItsSpot)
            {
                // Moved before its row was read: it stays where it went, and an empty one gets its catch back.
                if (hasCatch && thing is IHold hold && hold.UsedUnits == 0) thing.LoadContents(row.Catch, row.Litres);
                return true;
            }
            thing.LoadContents(row.Catch, row.Litres);
            if (side != CarryHandSide.None) LiftRestored(thing, side);
            else if (CarriedItemRows.IsOnBack(row)) SlingRestored(thing);
            return true;
        }

        /// <summary>TryPickUp's lift, into the SAVED hand rather than the rig's preferred one, with no line
        /// spoken. A refusal (the hand is taken) leaves the thing where it is.</summary>
        private bool LiftRestored(ISavedCarriable thing, CarryHandSide side)
        {
            bool bothHands = side == CarryHandSide.Both || HandSlots.NeedsBothHands(thing);
            CarryHandSide preferred = side == CarryHandSide.Left ? CarryHandSide.Left : CarryHandSide.Right;
            if (_slots.TryTake(thing, bothHands, preferred, out CarryHandSide actual) != HandSlotRefusal.None)
                return false;

            RememberParent(actual, thing.Transform.parent);
            _lastTaken = thing;
            thing.OnLifted(this);
            thing.Transform.SetParent(transform, worldPositionStays: false);
            ApplyCarriedPose();
            return true;
        }

        // The back taken since: it stays where it is.
        private void SlingRestored(ISavedCarriable tool)
        {
            if (Slung != null) return;
            _slungParent = tool.Transform.parent;
            tool.OnLifted(this);
            tool.Transform.SetParent(transform, worldPositionStays: false);
            _slung = tool;
            _tuckedForCatch = false;
            tool.Transform.gameObject.SetActive(false);
        }

        /// <summary>A landed catch back in the saved hand, rebuilt from its row with its freshness exact.
        /// Nothing is announced: it was landed before the save, so it is not landed again. True when it is settled:
        /// in the hand, or in a bucket when the hand is taken; false keeps the row waiting.</summary>
        private bool RestoreCatchInHand(HeldItemDto row, CarryHandSide side)
        {
            var items = new List<CatchItem>(1);
            if (HoldCatchCodec.Restore(row.Catch, GameServices.CatchFactory, items) == 0) return true;
            CatchItem item = items[0];

            // The hands it was saved in decide, never its length again: a save keeps the species and not the
            // weight, so a small fish carried beside the rod comes back at its kind's usual size, and measured
            // afresh it could ask for both hands and be refused.
            bool cradle = side == CarryHandSide.Both;
            if (_slots.CanTake(HandLoad.Catch, cradle) != HandSlotRefusal.None)
                return (_slots.FirstOf(HandLoad.Container) is IHold carried && carried.TryAdd(item)) ||
                       (TryGetComponent(out ClamBucket belt) && belt.TryAdd(item));

            CarriableCatch catchObject = CarriableCatch.Create(item, transform, EffectiveCatchArt);
            catchObject.OnLifted(this);
            CarryHandSide preferred = side == CarryHandSide.Left ? CarryHandSide.Left : CarryHandSide.Right;
            if (_slots.TryTake(catchObject, cradle, preferred, out CarryHandSide actual) != HandSlotRefusal.None)
            {
                DestroyCatch(catchObject);
                return false;
            }
            RememberParent(actual, null);
            _lastTaken = catchObject;
            ApplyCarriedPose();
            RegisterFoodChoices();
            return true;
        }

        private int HandsInUse()
        {
            if (_slots.SpansBoth) return 3;
            return (_slots.Right != null ? 1 : 0) | (_slots.Left != null ? 2 : 0);
        }

        private static HeldItemDto Copy(HeldItemDto r) => new HeldItemDto
        {
            PlayerKey = r.PlayerKey,
            Hand = r.Hand,
            KindId = r.KindId,
            InstanceId = r.InstanceId,
            Catch = r.Catch != null ? new List<HeldCatchDto>(r.Catch) : new List<HeldCatchDto>(),
            Litres = r.Litres,
        };
    }
}
