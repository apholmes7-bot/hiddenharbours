using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>The player's deck stack</b>: a stack spot on his own boat (<see cref="IPotStackSpot"/>), holding what the
    /// deck's packer columns hold (<see cref="DeckPotPacker"/> off her deck and the pot stowage), and what it carries
    /// published as a Core <see cref="IDeckLoad"/> so the boat's load ledger weighs every pot aboard: she slows and
    /// sits lower as he loads. The count is read from <see cref="PlayerPotStacks.State"/>; nothing here is saved.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDeckPotStack : MonoBehaviour, IPotStackSpot, IDeckLoad
    {
        private string _spotId = "";
        private float _reach;
        private float _massPerPotKg;
        private bool _massIsAssumption = true;
        private List<PotColumn> _columns = new List<PotColumn>();
        private DeckPotStowageDef _stowage;

        /// <summary>The deck's packer columns, in the hull's deck metres.</summary>
        public IReadOnlyList<PotColumn> Columns => _columns;
        public DeckPotStowageDef Stowage => _stowage;

        /// <summary>
        /// Lay the stack out on <paramref name="deck"/> with <paramref name="pot"/>'s stowage, weigh each pot at
        /// <paramref name="massPerPotKg"/> (its own trap's mass), and mount the boat's load ledger for
        /// <paramref name="hull"/> with this stack as a source.
        /// </summary>
        public void Configure(string spotId, BoatDeckDef deck, BoatHullDef hull, PotStackDef pot, float massPerPotKg,
                              bool massIsAssumption, float reachMeters)
        {
            _spotId = spotId ?? "";
            _reach = Mathf.Max(0f, reachMeters);
            _massPerPotKg = Mathf.Max(0f, massPerPotKg);
            _massIsAssumption = massIsAssumption;
            _stowage = pot != null ? pot.StowageFor(deck) : null;
            _columns = _stowage != null ? DeckPotPacker.Pack(deck, _stowage, pot) : new List<PotColumn>();
            _step = pot != null ? pot.StepMeters : 0f;
            _placeIndex = -1;
            DeckLoadAboardSource.Mount(gameObject, hull);
            if (enabled && gameObject.activeInHierarchy) PotStackSpots.Register(this);
        }

        private void OnEnable() => PotStackSpots.Register(this);
        private void OnDisable() => PotStackSpots.Unregister(this);

        // ---- IPotStackSpot ------------------------------------------------------------------------------
        public string SpotId => _spotId;
        public bool IsDeck => true;
        public int Capacity => DeckPotPacker.Capacity(_columns);
        public Vector2 WorldPosition => transform.position;
        public float ReachMeters => _reach;
        public bool IsLive => this != null && enabled && gameObject.activeInHierarchy && !string.IsNullOrEmpty(_spotId) && _columns.Count > 0;

        private int _placeIndex = -1, _placeColumn, _placeTier;

        public bool TryPlace(int index, out Vector2 column, out Vector2 pot, out float heading)
        {
            column = pot = WorldPosition;
            heading = 0f;
            if (index < 0 || index >= Capacity || _stowage == null) return false;
            if (index != _placeIndex)   // the packer allocates: once for each pot asked about
            {
                int[] without = DeckPotPacker.Fill(_columns, _stowage.HaulerLocalMeters, index);
                int[] with = DeckPotPacker.Fill(_columns, _stowage.HaulerLocalMeters, index + 1);
                _placeColumn = 0;
                for (int i = 0; i < with.Length; i++) if (with[i] != without[i]) _placeColumn = i;
                _placeTier = without[_placeColumn];
                _placeIndex = index;
            }
            PotColumn c = _columns[_placeColumn];
            if (_presenters == null) _presenters = GetComponent<BoatHullPresenterHost>();
            heading = DrawnHull.HeadingOf(_presenters != null ? _presenters.Presenter : null, DirectionalBoatSprite.HeadingDegreesFromBow(transform.up));
            Vector2 plan = DeckContainerPresenter.DeckOffsetToWorld(c.BaseLocalMeters, heading);
            column = DrawnHull.RootOf(transform) + ForkMath.ProjectRigOffset(plan, c.BaseLocalMeters.z, IsoGround.CameraElevationDegrees);
            pot = column + Vector2.up * (_placeTier * _step * IsoGround.HeightScale);
            if (c.AlongHull) heading += 90f;   // held, its length lies across him
            return true;
        }

        private BoatHullPresenterHost _presenters;
        private float _step;

        // ---- IDeckLoad ----------------------------------------------------------------------------------
        public int PotsAboard => IsLive ? Mathf.Min(PlayerPotStacks.State.CountAt(_spotId), Capacity) : 0;
        public float DeckLoadKg => PotsAboard * _massPerPotKg;
        public bool MassIsAssumption => _massIsAssumption;
    }

    /// <summary>
    /// <b>A wharf spot for the player's pots</b>: a block laid out like another fisher's wharf stack, at a corner
    /// read from data (<see cref="WharfPotStackSpotEntry"/>), holding its rows of stacks
    /// (<see cref="PotStackDef.ShoreTiers"/> high).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WharfPotStackSpot : MonoBehaviour, IPotStackSpot
    {
        private WharfPotStackSpotEntry _entry;
        private int _tiers = 1;
        private Vector2 _middle;

        public WharfPotStackSpotEntry Entry => _entry;

        public void Configure(WharfPotStackSpotEntry entry, PotStackDef pot)
        {
            _entry = entry;
            _tiers = pot != null ? Mathf.Max(1, pot.ShoreTiers) : 1;
            transform.position = new Vector3(entry.Corner.x, entry.Corner.y, 0f);
            _middle = Middle(pot);
            _pot = pot;
            if (enabled && gameObject.activeInHierarchy) PotStackSpots.Register(this);
        }

        private void OnEnable() => PotStackSpots.Register(this);
        private void OnDisable() => PotStackSpots.Unregister(this);

        /// <summary>The middle of the full block: where he stands to reach it.</summary>
        public Vector2 Middle(PotStackDef pot)
        {
            if (pot == null) return _entry.Corner;
            Vector2 plan = new Vector2(pot.FootprintMeters.y, pot.FootprintMeters.x);
            Vector2 ax = _entry.RowRunsToward.normalized, ay = _entry.RowsStepToward.normalized;
            const float gap = PotStackDef.BlockCellGapMeters;
            float along = Mathf.Max(1, _entry.StacksPerRow) * (Mathf.Abs(ax.x) * plan.x + Mathf.Abs(ax.y) * plan.y + gap);
            float inland = Mathf.Max(1, _entry.Rows) * (Mathf.Abs(ay.x) * plan.x + Mathf.Abs(ay.y) * plan.y + gap);
            return _entry.Corner + 0.5f * (ax * along + ay * inland);
        }

        private PotStackDef _pot;

        public bool TryPlace(int index, out Vector2 column, out Vector2 pot, out float heading)
        {
            column = pot = _middle;
            heading = 90f;   // their length runs north and south
            if (_pot == null || index < 0 || index >= Capacity) return false;
            int stack = index / _tiers, row = stack / Mathf.Max(1, _entry.StacksPerRow), col = stack % Mathf.Max(1, _entry.StacksPerRow);
            Vector2 plan = new Vector2(_pot.FootprintMeters.y, _pot.FootprintMeters.x);
            Vector2 ax = _entry.RowRunsToward.normalized, ay = _entry.RowsStepToward.normalized;
            const float gap = PotStackDef.BlockCellGapMeters;
            Vector2 at = ax * ((col + 0.5f) * (Mathf.Abs(ax.x) * plan.x + Mathf.Abs(ax.y) * plan.y + gap))
                       + ay * ((row + 0.5f) * (Mathf.Abs(ay.x) * plan.x + Mathf.Abs(ay.y) * plan.y + gap));
            column = _entry.Corner + ForkMath.ProjectRigOffset(at, 0f, IsoGround.CameraElevationDegrees);
            pot = column + Vector2.up * (index % _tiers * _pot.StepMeters * IsoGround.HeightScale);
            return true;
        }

        public string SpotId => _entry.SpotId ?? "";
        public bool IsDeck => false;
        public int Capacity => Mathf.Max(1, _entry.StacksPerRow) * Mathf.Max(1, _entry.Rows) * _tiers;
        public Vector2 WorldPosition => _middle;
        public float ReachMeters => _entry.ReachMeters;
        public bool IsLive => this != null && enabled && gameObject.activeInHierarchy && !string.IsNullOrEmpty(_entry.SpotId);

    }
}
