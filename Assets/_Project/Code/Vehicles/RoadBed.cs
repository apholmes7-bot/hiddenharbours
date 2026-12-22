using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    // A single, rear-accessible position. Only placements with a stable deck key participate.
    [DefaultExecutionOrder(150)]
    public sealed partial class RoadBed : MonoBehaviour, IDeckSetDown, IInteractable
    {
        ParkedVehicle _truck;
        VehicleMeshDriver _driver;
        string _key;
        IDeckSetDownItem _item;
        Transform _home;
        DeckItemDto _waiting;
        bool _restored;
        readonly IActorServices _actors = new SinglePlayerActorServices();
        VehicleDef Def => _truck.Vehicle;
        public int Count => _item == null ? 0 : 1;
        // Count is the hand-loaded item count. A pallet or pending restore also occupies the bed.
        public bool IsEmpty => Count == 0 && Pallet == null && _waiting == null;
        public string Id => _key;
        public string VerbLabel => Count == 0 ? "Load cargo" : "Unload cargo";
        public Vector2 WorldPosition => transform.TransformPoint(0, Def.Mesh.ColliderMinMeters.y, 0);
        public float ReachMeters => Def.LoadingReach;
        public int Priority => InteractPriority.ToolTarget;
        public InteractContext Contexts => InteractContext.OnFoot;
        public bool RequiresFacing => false;
        bool Parked => _truck != null && _truck.PlayerMayDrive && _truck.Controller != null &&
            Mathf.Approximately(_truck.Controller.SpeedMetersPerSecond, 0) && !_truck.Door.RunningLights;
        public bool IsAvailable => TryHands(InteractActorProbe.Current, out _);

        bool TryHands(in InteractActor actor, out IDeckLoadingHands hands)
        {
            hands = null;
            if (!Parked || Pallet != null || _waiting != null || !_actors.TryResolve(actor, out var services)) return false;
            hands = services.Hands as IDeckLoadingHands;
            return hands != null && (Count == 0 ? Def.Fits(hands.Carried?.DefId) : !hands.IsCarrying);
        }

        public void Configure(ParkedVehicle truck, string key)
        {
            _truck = truck;
            _key = key;
        }

        void OnEnable()
        {
            CarriedLoads.Register(this);
            Interactables.Register(this);
            EventBus.Subscribe<SaveSnapshotting>(Snapshot);
            EventBus.Subscribe<GameLoaded>(Loaded);
        }

        void OnDisable()
        {
            ReleaseSlot();
            CarriedLoads.Unregister(this);
            Interactables.Unregister(this);
            EventBus.Unsubscribe<SaveSnapshotting>(Snapshot);
            EventBus.Unsubscribe<GameLoaded>(Loaded);
        }

        public void Interact(in InteractActor actor)
        {
            if (actor.Context != Contexts || Vector2.Distance(actor.Position, WorldPosition) > ReachMeters ||
                !TryHands(actor, out var hands)) return;
            if (Count == 0) hands.LoadOnto(this, Def.CargoSpot);
            else hands.LiftFrom(_item);
        }

        public bool Holds(ICarriable thing) => thing != null && ReferenceEquals(thing, _item);

        public DeckSetDownRefusal CanPlace(Vector3 feet, out Vector3 spot)
        {
            spot = Def.CargoSpot;
            if (!Parked) return DeckSetDownRefusal.NoDeck;
            return IsEmpty ? DeckSetDownRefusal.None : DeckSetDownRefusal.DeckFull;
        }

        public DeckSetDownRefusal TryPlace(IDeckSetDownItem item, Vector3 feet, float bearing, Transform home)
        {
            var result = CanPlace(feet, out _);
            if (result != DeckSetDownRefusal.None) return result;
            if (item is not ISavedCarriable saved || string.IsNullOrEmpty(saved.SaveInstanceId) || !Def.Fits(item.DefId))
                return DeckSetDownRefusal.OffTheDeck;
            Stow(item, home);
            return DeckSetDownRefusal.None;
        }

        void Stow(IDeckSetDownItem item, Transform home)
        {
            _restored = true;
            _home = home;
            _item = item;
            item.Transform.SetParent(transform, true);
            item.OnSetDownOnDeck(this);
            Draw();
        }

        public bool TryTakeBack(ICarriable thing, out Transform home)
        {
            home = _home;
            if (!Holds(thing)) return false;
            if (_item.DeckRenderer != null) _item.DeckRenderer.forceRenderingOff = false;
            _item = null;
            _home = null;
            return true;
        }

        public bool TryGetSpot(ICarriable thing, out Vector3 spot)
        {
            spot = Def.CargoSpot;
            return Holds(thing);
        }

        public bool TryGetLevelPoint(ICarriable thing, out Vector2 world)
        {
            world = WorldPosition;
            return Holds(thing);
        }

        void Draw()
        {
            if (_driver == null) _driver = GetComponent<VehicleMeshDriver>();
            var spot = Def.CargoSpot;
            Vector2 plan = transform.TransformVector(new Vector3(spot.x, spot.y));
            _item.Transform.position = (Vector2)transform.position + ForkMath.ProjectRigOffset(plan, spot.z, Def.Mesh.ElevationDeg);
            _item.Transform.rotation = Quaternion.identity;
            _item.ShowDeckHeading(BoatKinematics.BearingDegrees(transform.up));
            var sr = _item.DeckRenderer;
            if (sr == null) return;
            sr.forceRenderingOff = Def.CoveredCargo;
            if (_driver != null) sr.sortingOrder = _driver.SortingOrder + 1;
        }

        void LateUpdate()
        {
            if (!_restored && ShellFlow.Phase == ShellPhase.Playing) Restore(GameServices.Save?.Current);
            if (Pallet != null) PosePallet();
            if (Pallet == null && _waiting != null && SavedCarriables.TryGet(_waiting.InstanceId, out ISavedCarriable saved)
                && saved is IDeckSetDownItem item && !saved.AwayFromItsSpot && item.DefId == _waiting.KindId)
            {
                saved.LoadContents(_waiting.Catch, _waiting.Litres);
                Stow(item, item.Transform.parent);
                _waiting = null;
            }
            if (_item is Object live && live != null) Draw();
        }

        void Loaded(GameLoaded _) => Restore(GameServices.Save?.Current);
        void Snapshot(SaveSnapshotting _) => WriteRows(GameServices.Save?.Current);

        public void Restore(SaveData save)
        {
            if (save == null || Count != 0) return;
            _restored = true;
            var rows = CarriedItemRows.OnDeck(save, _key);
            _waiting = rows.Count == 0 ? null : rows[0];
        }

        public void WriteRows(SaveData save)
        {
            if (save == null || _waiting != null || (!_restored && Count == 0)) return;
            DeckItemDto row = null;
            if (_item is ISavedCarriable saved)
            {
                var spot = Def.CargoSpot;
                row = new DeckItemDto { InstanceId = saved.SaveInstanceId, KindId = _item.DefId,
                    X = spot.x, Y = spot.y, Z = spot.z };
                saved.SaveContents(row.Catch, out row.Litres);
            }
            CarriedItemRows.WriteDeck(save, _key, row == null ? null : new[] { row });
        }
    }
}
