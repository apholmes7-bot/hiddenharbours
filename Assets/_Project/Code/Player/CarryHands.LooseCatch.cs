using System;
using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// A fish set down on the ground. It is the same fish he was holding, and it keeps two rows the save
    /// already has room for: where it lies (a ground row, like a tool left on the beach) and what it is (a
    /// container row under the same id, holding the one fish with its freshness exact). Picked up, both go.
    /// </summary>
    public sealed partial class CarryHands : IFishCarrier
    {
        Vector2 IFishCarrier.Feet => transform.position;

        IInteractable IFishCarrier.FoodChoice => _foodChoice;

        CarryRefusal IFishCarrier.LiftFish(CarriableCatch fish) => TryPickUp(fish);

        CarryRefusal IFishCarrier.SetFishDown(CarriableCatch fish) => TryPlaceAhead(fish);

        private InteractChoiceList _fishActs;
        private bool _toldOfFishActs;
        private Func<bool> _actKeyDown;

        bool IFishCarrier.TryReachForFish(CarriableCatch fish, bool onDeck, out HandReach reach)
            => TryReachFor(fish, onDeck, out reach);

        InteractChoiceList IFishCarrier.FishActs => _fishActs ??= new InteractChoiceList();

        bool IFishCarrier.ActKeyDown => (_actKeyDown ??= DeviceActKey())();

        /// <summary>Stand in for the interact key (tests).</summary>
        public void UseActKey(Func<bool> isDown) => _actKeyDown = isDown;

        // The Interact action itself, so any device bound to it taps and holds alike.
        private static Func<bool> DeviceActKey()
        {
            UnityEngine.InputSystem.InputAction act =
                InputBindings.Action(InputBindings.Map(InputBindings.WalkMap), DeviceWalkIntentSource.InteractAction);
            return () => act != null && act.IsPressed();
        }

        void IFishCarrier.TellOfFishActs()
        {
            if (_toldOfFishActs) return;
            _toldOfFishActs = true;
            EventBus.Publish(new DevNotice(KeyNames.Pick(CarriableCatch.HoldForMoreLine, CarriableCatch.PadHoldForMoreLine)));
        }

        private const string LooseCatchPrefix = "catch.loose.";

        [Tooltip("How many loose fish may lie about at once, everywhere together. The save keeps a fixed number " +
                 "of things left on the ground, and tools and buckets must always find room among them.")]
        [SerializeField, Min(0)] private int _looseCatchLimit = 24;

        private readonly Dictionary<string, CarriableCatch> _looseCatch = new Dictionary<string, CarriableCatch>();

        private static bool IsLooseCatch(string id)
            => id != null && id.StartsWith(LooseCatchPrefix, StringComparison.Ordinal);

        private bool RoomForLooseCatch()
        {
            List<GroundItemDto> rows = _groundSave?.GroundItems;
            if (rows == null) return true;
            int fish = 0;
            for (int i = 0; i < rows.Count; i++) if (IsLooseCatch(rows[i].InstanceId)) fish++;
            return fish < _looseCatchLimit && rows.Count < GroundItemRows.Capacity;
        }

        private void NoteCatchSetDown(CarriableCatch fish, Vector2 at)
        {
            UnregisterFoodChoices();
            _catchMesh?.Hide();
            fish.SetSpriteVisible(true);
            if (_groundSave == null || string.IsNullOrEmpty(_groundRegion)) return;

            int n = 1;
            while (GroundItemRows.Find(_groundSave, LooseCatchPrefix + n) != null) n++;
            string id = LooseCatchPrefix + n;
            fish.LooseId = id;
            _looseCatch[id] = fish;
            StoredContainers.WriteCatch(_groundSave, id, fish.DefId, new[] { fish.Item });
            GroundItemRows.Put(_groundSave, new GroundItemDto
            {
                RegionId = _groundRegion, KindId = fish.DefId, InstanceId = id, X = at.x, Y = at.y,
                Bearing = DrawnHeadingDegrees,
            });
        }

        private void NoteCatchTakenUp(CarriableCatch fish)
        {
            RegisterFoodChoices();
            string id = fish.LooseId;
            fish.LooseId = null;
            if (string.IsNullOrEmpty(id)) return;
            _looseCatch.Remove(id);
            GroundItemRows.Remove(_groundSave, id);
            StoredContainers.WriteCatch(_groundSave, id, null, null);
        }

        // Another game was loaded: the fish lying about belong to the last one.
        private void ForgetLooseCatch()
        {
            foreach (CarriableCatch fish in _looseCatch.Values) if (fish != null) DestroyCatch(fish);
            _looseCatch.Clear();
        }

        // False only when the fish cannot be rebuilt yet; one from another region is laid when he gets there.
        private bool LayLooseCatch(SaveData save, GroundItemDto row, string here)
        {
            if (!string.Equals(row.RegionId, here, StringComparison.Ordinal)) return true;
            if (_looseCatch.TryGetValue(row.InstanceId, out CarriableCatch live) && live != null) return true;
            if (GameServices.CatchFactory == null) return false;
            var items = new List<CatchItem>(1);
            if (HoldCatchCodec.Restore(StoredContainers.CatchIn(save, row.InstanceId), GameServices.CatchFactory, items) == 0)
                return true;

            CarriableCatch fish = CarriableCatch.Create(items[0], null, EffectiveCatchArt);
            fish.OnLifted(this);
            if (_bodyRenderer != null) fish.RideSortingBand(_bodyRenderer.sortingLayerID, _bodyRenderer.sortingOrder);
            LeaveInThisRegion(fish.gameObject);
            fish.transform.position = new Vector3(row.X, row.Y, 0f);
            fish.ShowFacing(CarryMath.BakedFacingIndex(row.Bearing, Mathf.Max(1, fish.BakedFacings)));
            fish.OnPlaced();
            fish.LooseId = row.InstanceId;
            _looseCatch[row.InstanceId] = fish;
            return true;
        }

        /// <summary>Over the side it goes: out of his hand and into the water, kept nowhere.</summary>
        bool IFishCarrier.LetCatchGo(CarriableCatch fish)
        {
            if (_slots.SideOf(fish) == CarryHandSide.None || !fish.HasItem) return false;
            RemoveCatchFromHand(fish);
            return true;
        }

        [Tooltip("How near (m) the water must be for a fish to be let go into it.")]
        [SerializeField, Min(0f)] private float _letGoReachMeters = 2f;

        /// <summary>Is there water within reach to put a fish back into?</summary>
        bool IFishCarrier.WaterWithinReach()
        {
            Vector2 feet = transform.position;
            for (int ring = 1; ring <= 2; ring++)
                for (int turn = 0; turn < 360; turn += 45)
                    if (TidalWalkability.DepthNow(feet + CompassDirection(turn) * (_letGoReachMeters * ring * 0.5f)) > 0f)
                        return true;
            return false;
        }

        /// <summary>The container on him with room for this fish: the one in his hand, or the bucket on his
        /// belt when he carries none.</summary>
        IHold IFishCarrier.RoomOnHimFor(in CatchItem item)
        {
            if (!CatchKeep.MayKeep(in item)) return null;
            ICarriable carried = _slots.FirstOf(HandLoad.Container);
            IHold hold = carried as IHold;
            if (carried is CarriableBucket bucket && !bucket.Accepts(in item)) return null;
            if (carried == null && TryGetComponent(out ClamBucket belt)) hold = belt;
            return hold != null && hold.UsedUnits < hold.CapacityUnits ? hold : null;
        }
    }
}
