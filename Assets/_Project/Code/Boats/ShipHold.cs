using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// The boat's cargo hold. Capacity comes from the hull (HU). Implements <see cref="IHold"/> so
    /// Fishing fills it and the market empties it, all through the Core contract.
    /// </summary>
    public class ShipHold : MonoBehaviour, IHold, IHoldRemove, IStorageContainer, ILoadAboardSource
    {
        [SerializeField] private BoatHullDef _hull;

        private readonly List<CatchItem> _items = new();

        // The catch's weight, re-summed whenever the contents change (event time, never per tick), so
        // the boat's load ledger reads it in O(1) every physics tick.
        private float _heldKg;

        /// <summary>What the catch in this hold weighs, kg (ILoadAboardSource): the boat's load ledger
        /// counts it, so a full hold slows her and sits her lower. Derived from the items; never saved.</summary>
        public float LoadAboardKg => _heldKg;

        private void RecountWeight()
        {
            float kg = 0f;
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].WeightKg > 0f) kg += _items[i].WeightKg;
            _heldKg = kg;
        }

        /// <summary>The fixed id of the player's boat hold (<see cref="StorageIds.BoatHold"/>). Only the
        /// region coordinator's persistent hold is listed in <see cref="PlayerStorage"/>; a region scene's
        /// dev boat answers the same id and is never listed.</summary>
        public string StorageId => StorageIds.BoatHold;

        /// <summary>The boat's hold sorts first (<see cref="PlayerStorage.PriorityBoatHold"/>).</summary>
        public int StoragePriority => PlayerStorage.PriorityBoatHold;

        /// <summary>Take out the one item at <paramref name="index"/> and nothing else (IHoldRemove).</summary>
        public bool TryRemoveAt(int index)
        {
            if (index < 0 || index >= _items.Count) return false;
            _items.RemoveAt(index);
            RecountWeight();
            SyncToSave();
            return true;
        }

        /// <summary>The hull this hold reads its capacity from. Same-module read for the deck container
        /// (the tray needs the hull's container Def + deck anchor); cross-module callers keep to
        /// <see cref="IHold"/>.</summary>
        public BoatHullDef Hull => _hull;

        private void Awake()
        {
            // The hold SHOWS its contents: the deck container (fish tray now, the blue totes up the
            // ladder in M2) is this hold's diegetic readout (owner canon — no HUD counter; the tray IS
            // the read). Runtime-spawned so every boat rig with a hold gets its tray without a builder
            // re-run; play mode only (EditMode tests add ShipHolds freely and must stay presentation-free).
            if (Application.isPlaying && GetComponent<DeckContainerPresenter>() == null)
                gameObject.AddComponent<DeckContainerPresenter>();
            // The hold's cold chain (M1 §7.3): ice + lid state and the melt maths ride the same
            // runtime-spawn pattern, so every boat with a hold can take ice with no builder re-run.
            if (Application.isPlaying && GetComponent<DeckIceBox>() == null)
                gameObject.AddComponent<DeckIceBox>();
            // The hold's freshness READ (M1 §7.3): the tray says how much and how far gone, but a tint
            // cannot say WHEN — the tag adds the countdown to a buyer's refusal, and stays hidden until
            // the catch actually starts to turn. Same runtime-spawn pattern, same no-builder-re-run rule.
            if (Application.isPlaying && GetComponent<DeckFreshnessTag>() == null)
                gameObject.AddComponent<DeckFreshnessTag>();
        }

        // The hold's catch persists (M1 §7.3, SaveData v5): every mutation pushes a snapshot into the
        // save blob (cheap — a handful of units, event-time only; the DISK write stays SaveService's
        // autosave), and the GameLoaded edge restores it — so freshness survives a reload exactly
        // (spoil is a pure function of the restored state + the restored clock).
        private void OnEnable() => EventBus.Subscribe<GameLoaded>(OnGameLoaded);
        private void OnDisable() => EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);

        private void OnGameLoaded(GameLoaded _)
        {
            if (LaidUp) return;   // whoever draws her at rest puts her own catch back
            _rowKey = "";          // the boat in use after a load is the one he sailed last
            SailedLast = null;
            ISaveService save = GameServices.Save;
            if (save == null || save.Current == null) return;
            var restored = new List<CatchItem>();
            var released = new List<CatchItem>();
            int units = HoldCatchCodec.Restore(save.Current.BoatHoldCatch, GameServices.CatchFactory,
                                               GameServices.FishConservation, restored, released);
            ReplaceAll(restored);   // capacity-exempt: the hold was legal when saved
            HoldCatchCodec.PublishReleased(released);
            if (released.Count > 0)
                Debug.Log($"[ShipHold] Released {released.Count} protected catch on load — that species " +
                          "is release-only now, so it went back over the side.", this);
            int saved = CountUnits(save.Current.BoatHoldCatch);
            if (units + released.Count < saved)
                Debug.LogWarning($"[ShipHold] Restored {units}/{saved} held catch — some species ids " +
                                 "no longer resolve (skipped, never a crash).", this);
            // After the catch, which may lie on it. The fleet answers the same signal and may not have changed the hull yet.
            BoatHullDef sailed = TryGetComponent(out OwnedFleet fleet) ? fleet.SavedHull(save.Current) : null;
            RestoreIce(save.Current, sailed != null ? sailed : _hull);
        }

        private void RestoreIce(SaveData save, BoatHullDef hull)
        {
            if (hull != null && TryGetComponent(out DeckIceBox ice)) ice.RestoreFromSave(save, hull.Id);
        }

        private void SyncToSave()
        {
            ISaveService save = GameServices.Save;
            if (save == null || save.Current == null) return;
            if (_rowKey.Length > 0) StoredContainers.WriteCatch(save.Current, _rowKey, _hull != null ? _hull.Id : "", _items);
            else HoldCatchCodec.Capture(_items, save.Current.BoatHoldCatch ??= new List<HeldCatchDto>());
        }

        // ---- a boat that is not in use ----------------------------------------------------------------

        private string _rowKey = "";

        /// <summary>True for the hold of a boat that is not the one in use: she stands where she was left, and
        /// whoever draws her there puts her catch back.</summary>
        public bool LaidUp { get; private set; }

        /// <summary>On a boat that is not in use: the hold of the one that is.</summary>
        public ShipHold InUse { get; set; }

        /// <summary>On the hull he can board, while he only stands beside her: the hold of the boat he sailed last.
        /// That one is his boat to a buyer, until he steps aboard this one. Null at any other time.</summary>
        public ShipHold SailedLast { get; set; }

        /// <summary>This is the hold of a boat not in use. <see cref="KeepIn"/> says where her catch is saved.</summary>
        public void LayUp(string key, BoatHullDef hull)
        {
            LaidUp = true;
            _rowKey = key ?? "";
            _hull = hull;
        }

        /// <summary>Empty the row of her own that her catch was in, before <see cref="KeepIn"/> names another: left there, it
        /// would be read back as more fish. All the holds that change rows let go first and are kept after, so that
        /// none empties a row another has just written.</summary>
        public void LetGoOfHerRow()
        {
            SaveData save = GameServices.Save?.Current;
            if (_rowKey.Length > 0 && save != null) StoredContainers.WriteCatch(save, _rowKey, "", null);
            _rowKey = "";
        }

        /// <summary>Which row of the save her catch is in: that of the boat he sailed last ("") or one of her own.
        /// The row is written at once.</summary>
        public void KeepIn(string key)
        {
            _rowKey = key ?? "";
            SyncToSave();
        }

        /// <summary>Read back the catch and the ice a boat not in use was saved with.</summary>
        public void RestoreLaidUp(SaveData save)
        {
            RestoreCatchLaidUp(save);
            RestoreIce(save, _hull);
        }

        private void RestoreCatchLaidUp(SaveData save)
        {
            IReadOnlyList<HeldCatchDto> rows = _rowKey.Length > 0 ? StoredContainers.CatchIn(save, _rowKey) : null;
            if (rows == null || rows.Count == 0) return;
            var restored = new List<CatchItem>();
            var released = new List<CatchItem>();
            HoldCatchCodec.Restore(rows, GameServices.CatchFactory, GameServices.FishConservation, restored, released);
            ReplaceAll(restored);
            HoldCatchCodec.PublishReleased(released);
        }

        private static int CountUnits(List<HeldCatchDto> records)
        {
            int n = 0;
            if (records != null)
                for (int i = 0; i < records.Count; i++) n += records[i].Quantity;
            return n;
        }

        public int CapacityUnits => _hull != null ? _hull.HoldUnits : 0;
        public int UsedUnits => _items.Count;
        public IReadOnlyList<CatchItem> Items => _items;

        public bool TryAdd(CatchItem item)
        {
            if (!CatchKeep.MayKeep(in item)) return false;   // protected: release-only, never held
            if (_items.Count >= CapacityUnits) return false;
            _items.Add(item);
            RecountWeight();
            SyncToSave();
            return true;
        }

        public void Clear()
        {
            _items.Clear();
            RecountWeight();
            SyncToSave();
        }

        /// <summary>
        /// SURGICAL replace of the hold's contents — the freshness restamp / save-restore write
        /// (M1 §7.3). Deliberately capacity-EXEMPT: callers replace like-for-like (a mode restamp of
        /// the same units) or restore a hold that was legal when saved, so refusing here could only
        /// lose catch. Never a gameplay "add" path — new catch still lands through <see cref="TryAdd"/>.
        /// </summary>
        public void ReplaceAll(IReadOnlyList<CatchItem> items)
        {
            _items.Clear();
            if (items != null)
                for (int i = 0; i < items.Count; i++)
                    _items.Add(items[i]);
            RecountWeight();
            SyncToSave();
        }

        /// <summary>
        /// Swap the hull so capacity tracks the active boat (VS-16, driven by OwnedFleet). Any catch
        /// already aboard is kept (buying up the ladder grows the hold, 6→14). A small public setter
        /// so the swapper doesn't reach into the private serialized field.
        /// </summary>
        public void SetHull(BoatHullDef hull)
        {
            _hull = hull;
            if (TryGetComponent(out DeckIceBox ice)) ice.WriteToSave();   // the ice aboard is this boat's now
        }
    }
}
