using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>A moved pallet survives a save</b> (save v31, owner-approved). Once forks have lifted a pallet, or goods
    /// have been loaded onto it, it holds state its scene cannot put back, and from then on it writes one
    /// <see cref="PalletRowDto"/> under its authored key: where it stands, its bearing, its kind, and its goods.
    /// A pallet that was never touched writes nothing and stands where its scene puts it.
    ///
    /// <para><b>When it writes.</b> On each lift and set-down, on each load of goods, and on the save's snapshot
    /// edge (<see cref="SaveSnapshotting"/>), into <see cref="ISaveService.Current"/>. So a save made while the
    /// pallet's region is not loaded still holds its last row.</para>
    ///
    /// <para><b>Still on the forks when the game is saved:</b> the row holds the spot and bearing the forks held
    /// it at, and no lift, so on the reload it stands on the ground at the machine's fork point (the machine
    /// comes back with empty forks). Simpler and safer than a carried load: nothing in another module has to
    /// be put back first.</para>
    ///
    /// <para><b>When it reads.</b> On <see cref="GameLoaded"/>, and on waking (a region loaded after the game
    /// was entered), once per loaded save blob: a pallet takes its row back, on its rated bed or on the ground, with its
    /// goods replaced by the saved ones. A row for another kind is ignored; a pallet that is on forks at that
    /// moment stays with the machine. A loaded save with no row for it leaves it as it is.</para>
    /// </summary>
    public sealed partial class Pallet
    {
        internal RoadBed Bed { get; set; }
        private PalletRowDto _pending;
        private bool _moved;
        private SaveData _restoredFrom;

        /// <summary>True once the pallet holds state its scene does not: lifted by forks, loaded with goods, or
        /// put back from a saved row. Only such a pallet writes a row.</summary>
        public bool HasSavedState => _moved;

        /// <summary>
        /// The row this pallet would write now, or null when it has nothing to save (never touched) or cannot be
        /// found again (no key, no kind). On the forks it is the spot the forks hold it at, with no lift.
        /// </summary>
        public PalletRowDto ToSaveRow()
        {
            if (!_moved || string.IsNullOrEmpty(_key) || _def == null || string.IsNullOrEmpty(_def.Id)) return null;
            Vector2 at = Position;
            var row = new PalletRowDto { PalletId = _key, KindId = _def.Id, X = at.x, Y = at.y, Bearing = HeadingDegrees };
            if (Bed != null) Bed.Describe(row);
            for (int i = 0; i < _goods.Count; i++)
            {
                GoodsLine line = _goods[i];
                if (line.Good == null || string.IsNullOrEmpty(line.GoodId) || !(line.Units > 0f)) continue;
                row.Goods.Add(new PalletGoodsDto(line.GoodId, line.Units));
            }
            return row;
        }

        /// <summary>Write this pallet's row into <paramref name="save"/> (nothing when it has none).</summary>
        public void WriteToSave(SaveData save)
        {
            if (save == null) return;
            PalletRowDto row = ToSaveRow();
            if (row != null) PalletRows.Write(save, row);
        }

        /// <summary>
        /// Put a saved row back: the pallet stands on the ground at the row's spot and bearing, carrying exactly
        /// the row's goods (a good the goods table no longer has is skipped and logged). Refused, with nothing
        /// changed, for a row under another key or of another kind, or while the pallet is on forks.
        /// </summary>
        public bool ApplySaveRow(PalletRowDto row)
        {
            if (row == null || _def == null || string.IsNullOrEmpty(_key)) return false;
            if (!string.Equals(row.PalletId, _key, System.StringComparison.Ordinal)) return false;
            if (!string.Equals(row.KindId, _def.Id, System.StringComparison.Ordinal)) return false;
            if (_support == LoadSupportKind.Forks) return false;
            if (Bed != null) Bed.ReleasePallet();
            _support = LoadSupportKind.Ground;
            _pending = null;

            var goods = new System.Collections.Generic.List<GoodsLine>();
            if (row.Goods != null)
                for (int i = 0; i < row.Goods.Count; i++)
                {
                    PalletGoodsDto saved = row.Goods[i];
                    if (saved == null || string.IsNullOrEmpty(saved.GoodId) || !(saved.Units > 0f)) continue;
                    IslandGoodDef good = GoodById(saved.GoodId);
                    if (good == null)
                    {
                        Debug.LogWarning($"[Pallet] {_key}: the saved good {saved.GoodId} is not in the goods table; left off.", this);
                        continue;
                    }
                    int at = goods.FindIndex(g => g.Good == good);
                    if (at >= 0) goods[at] = new GoodsLine(good, goods[at].Units + saved.Units);
                    else goods.Add(new GoodsLine(good, saved.Units));
                }

            _goods.Clear();
            _goods.AddRange(goods);
            _moved = true;
            SetPose(new Vector2(row.X, row.Y), row.Bearing, 0f);   // redraws
            if (row.SupportKind == (int)LoadSupportKind.VehicleBed)
            {
                _pending = row;
                ResolveBed();
            }
            return true;
        }

        // Scene pallets may enable before the truck. Retry after all OnEnable calls.
        private void Start() => ResolveBed();

        private void ResolveBed()
        {
            if (_pending == null || !RoadBed.RestoreSupport(this, _pending)) return;
            _pending = null;
            _support = LoadSupportKind.VehicleBed;
            Changed();
        }

        /// <summary>The good with <paramref name="id"/>: one already on this pallet first, else the goods table.</summary>
        private IslandGoodDef GoodById(string id)
        {
            for (int i = 0; i < _goods.Count; i++)
                if (_goods[i].Good != null && string.Equals(_goods[i].GoodId, id, System.StringComparison.Ordinal))
                    return _goods[i].Good;
            return IslandGoodsCatalog.Find(id);
        }

        /// <summary>Take this pallet's row from <paramref name="save"/>, once per save blob.</summary>
        private void RestoreFrom(SaveData save)
        {
            if (save == null || string.IsNullOrEmpty(_key) || ReferenceEquals(save, _restoredFrom)) return;
            _restoredFrom = save;
            PalletRowDto row = PalletRows.Find(save, _key);
            if (row != null) ApplySaveRow(row);
        }

        /// <summary>The player did something the scene cannot put back: from now on the pallet writes a row,
        /// and writes it now.</summary>
        private void MarkMoved()
        {
            _pending = null;
            _moved = true;
            WriteToSave(GameServices.Save?.Current);
        }

        private void JoinSave()
        {
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            EventBus.Subscribe<SaveSnapshotting>(OnSaveSnapshotting);
            RestoreFrom(GameServices.Save?.Current);   // a region loaded after the game was entered
        }

        private void LeaveSave()
        {
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            EventBus.Unsubscribe<SaveSnapshotting>(OnSaveSnapshotting);
        }

        private void OnGameLoaded(GameLoaded _)
        {
            _restoredFrom = null;   // a load is always read again, even into the same blob
            RestoreFrom(GameServices.Save?.Current);
        }

        private void OnSaveSnapshotting(SaveSnapshotting _) => WriteToSave(GameServices.Save?.Current);
    }
}
