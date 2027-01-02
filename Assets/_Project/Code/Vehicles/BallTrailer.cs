using System.Collections;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    // A fixed, restrained load. Never registers as a fifth-wheel body.
    public sealed class BallTrailer : MonoBehaviour
    {
        internal static readonly List<BallTrailer> Parked = new();
        [SerializeField] TrailerRating _rating;
        [SerializeField] VehicleMeshDef _body;
        [SerializeField] string _load;
        VehicleDoors _jack;
        VehicleMeshDriver _driver;
        [SerializeField] int _units;
        [SerializeField] float _unitKg;
        [SerializeField] bool _secured;
        [Tooltip("Stable world key and home region: she stays where she was left. Blank: she starts at her spot.")]
        [SerializeField] string _instanceId;
        [SerializeField] string _region;
        KeptPlace _place;
        public string InstanceId => _instanceId;
        public TrailerRating Rating => _rating;
        internal VehicleMeshDef Body => _body;
        public BallHitch Owner { get; internal set; }
        public bool JackDown => Owner == null && _jack != null && _jack.Openness("gear") == 0;
        public bool JackRaised => _jack != null && _jack.Openness("gear") >= 1;
        internal void SetOwner(BallHitch owner)
        {
            Owner = owner;
            if (_jack != null) _jack.SetGroupTarget("gear", owner == null ? 0 : 1);
        }
        /// <summary>The jack is where it belongs at once: she was coupled, or not, before he looked.</summary>
        internal void SettleJack() { if (_jack != null) _jack.Advance(SettleSeconds); }
        const float SettleSeconds = 600f;
        public Vector2 Socket => transform.TransformPoint(0, _rating.SocketY, 0);
        public float Heading => BoatKinematics.BearingDegrees(transform.up);

        internal MachineOnGround Ground => _ground ??= new MachineOnGround(this, () => _body,
            () => Owner != null && Owner.TryGetComponent(out ParkedVehicle truck) ? truck.Ground : null, null);
        MachineOnGround _ground;

        void OnEnable()
        {
            GroundStanders.Join(Ground);
            _driver = VehicleSkinner.ApplyTowed(gameObject, _body).Driver;
            _jack = GetComponent<VehicleDoors>();
            if (KeptPlace.Keeps(_instanceId, _region))
            {
                _place ??= new KeptPlace(transform, _instanceId, _region);
                EventBus.Subscribe<GameLoaded>(RestorePlace);
                EventBus.Subscribe<SaveSnapshotting>(WritePlace);
                if (GameServices.Save?.Current != null) Place(fromASave: !_place.IsFromTheGamePlayed);
            }
            ProjectFrom(transform.up);
            Parked.Add(this);
        }

        void RestorePlace(GameLoaded _)
        {
            if (Owner != null) Owner.Park();
            Place(fromASave: true);
            ProjectFrom(transform.up);
            SettleJack();
        }

        bool _askReach;

        /// <summary>Put her where the game has her. <paramref name="fromASave"/>: this game is being read, and not only
        /// walked back into; then she is also asked whether anybody can fetch her.</summary>
        void Place(bool fromASave)
        {
            bool here = _place.Restore();
            _askReach = here && (fromASave || _askReach);
            if (_askReach && Application.isPlaying) StartCoroutine(HomeIfOutOfReach());
        }

        /// <summary>Standing loose past an edge of her region she is brought inside it. Where no truck could be backed
        /// to her, or nobody could work the latch, at every day's low water, she stands at home again. One that hangs on
        /// a truck goes where the truck goes. Known: she is not kept off what stands there by then.</summary>
        IEnumerator HomeIfOutOfReach()
        {
            yield return new WaitForFixedUpdate();   // the region's ground is there
            yield return null;                       // and the truck she hung on has taken her again
            if (!_askReach) yield break;
            _askReach = false;
            if (Owner != null) yield break;
            if (GameServices.WorldFrame != null && RegionDriveBounds.TryGet(GameServices.WorldFrame, _region, out Rect bounds))
            {
                Vector2 inside = VehicleEdgeHold.Inside(VehicleEdgeHold.RootRoom(_body, transform.up, bounds), transform.position);
                transform.position = new Vector3(inside.x, inside.y, transform.position.z);
            }
            if (!LowWater.DryAt(Socket) || !LowWater.OnFootNear(Socket, _rating.ReachMeters)) _place.PutHome();
            ProjectFrom(transform.up);
        }

        void WritePlace(SaveSnapshotting _) => _place.Write();

        void OnDisable()
        {
            Parked.Remove(this);
            GroundStanders.Leave(Ground);
            if (_place != null)
            {
                _place.WriteOnLeaving();
                EventBus.Unsubscribe<GameLoaded>(RestorePlace);
                EventBus.Unsubscribe<SaveSnapshotting>(WritePlace);
            }
            VehicleSkinner.Remove(gameObject);
            if (Owner != null) Owner.Park();
        }

        internal string Check(VehicleDef truck, bool empty) =>
            _rating.Refusal(truck, _body.Id, _load, _units, _unitKg, _secured, empty);

        internal void Follow(Vector2 ball, float bearing, bool seating)
        {
            // The rear overhang swings opposite the cab. Project the actual ball displacement
            // onto the trailer's lateral axis, including that swing and reverse travel.
            float angle = Heading;
            if (!seating)
            {
                Vector2 axle = transform.TransformPoint(0, _rating.AxleY, 0);
                angle = BoatKinematics.BearingDegrees(ball - axle);
                if (_driver != null)
                    _driver.TrailerTravelMeters += Vector2.Dot(ball - Socket, transform.up);
            }
            angle = bearing + VehicleCouplingMath.ClampArticulation(
                Mathf.DeltaAngle(bearing, angle), _rating.MaxFoldDegrees);
            transform.rotation = Quaternion.Euler(0, 0, -angle);
            transform.position = ball - (Vector2)transform.up * _rating.SocketY;
            ProjectFrom(Owner.transform.up);
        }

        // Project the two drawbars together about the pickup origin. Keep metres for
        // the axle solve and leave the last drawing offset in place when released.
        void ProjectFrom(Vector2 truckUp)
        {
            if (_driver == null) return;
            Vector2 span = truckUp * _rating.BallY - (Vector2)transform.up * _rating.SocketY;
            _driver.TrailerProjectionOffset = ForkMath.ProjectRigOffset(span, 0, _body.ElevationDeg) - span;
        }
    }
}