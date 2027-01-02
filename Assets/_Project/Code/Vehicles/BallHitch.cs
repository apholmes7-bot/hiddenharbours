using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    [DefaultExecutionOrder(-120)]
    public sealed class BallHitch : MonoBehaviour, IInteractable
    {
        ParkedVehicle _pickup;
        VehicleController _drive;
        RoadBed _bed;
        string _notice, _id;
        bool _asSaved;   // couple again what the game being played has coupled
        public BallTrailer Trailer { get; private set; }
        public Vector2 WorldPosition => transform.TransformPoint(_drive.Vehicle.Mesh.ReceiverBall);
        float Heading => BoatKinematics.BearingDegrees(transform.up);
        public string Id => _id;
        public float ReachMeters => _drive.Vehicle.BallTrailers[0].ReachMeters;
        public int Priority => InteractPriority.Fixture;
        public InteractContext Contexts => InteractContext.OnFoot;
        public bool RequiresFacing => false;

        void OnEnable()
        {
            _pickup = GetComponent<ParkedVehicle>();
            _drive = GetComponent<VehicleController>();
            _bed = GetComponent<RoadBed>();
            _drive.Ball = this;
            _id = _drive.Vehicle.Id + ".ball#" + GetEntityId();
            Interactables.Register(this);
            EventBus.Subscribe<GameLoaded>(LoadedAnother);
            _asSaved = true;
        }

        void OnDisable()
        {
            Interactables.Unregister(this);
            EventBus.Unsubscribe<GameLoaded>(LoadedAnother);
            Park();
            if (_drive != null) _drive.Ball = null;
        }

        void LoadedAnother(GameLoaded _)
        {
            Park();
            _asSaved = true;
        }

        // ---- kept in the save: which trailer hangs on her. Only his own hand on the latch changes it; a region
        // switched off parks the trailer but leaves the number, and both are joined again when it is switched on.

        const float RejoinMetres = 2f;

        string KeyFor(BallTrailer t) => string.IsNullOrEmpty(_pickup.InstanceId) || string.IsNullOrEmpty(t.InstanceId)
            ? null : SaveNumberKeys.Coupled(_pickup.InstanceId, t.InstanceId);

        void Keep(BallTrailer t, bool coupled)
        {
            SaveData save = GameServices.Save?.Current;
            string key = KeyFor(t);
            if (coupled) SaveNumbers.Set(save, key, 1);
            else SaveNumbers.Remove(save, key);
        }

        void CoupleAsSaved()
        {
            _asSaved = false;
            SaveData save = GameServices.Save?.Current;
            if (save == null || Trailer != null) return;
            foreach (var t in BallTrailer.Parked)
            {
                if (t.gameObject.scene != gameObject.scene || SaveNumbers.Get(save, KeyFor(t), 0) <= 0) continue;
                if (t.Owner == null && System.Array.IndexOf(_drive.Vehicle.BallTrailers, t.Rating) >= 0)
                {
                    // One of the two was moved on the way in (an edge, home): they are still one pair, where the truck is.
                    if (Vector2.Distance(WorldPosition, t.Socket) > RejoinMetres) t.transform.rotation = transform.rotation;
                    Couple(t);
                    t.SettleJack();
                    return;
                }
                if (ShellFlow.AtTitle) return;   // nothing is settled behind the title
                Keep(t, false);                  // she cannot draw that one, or another has it: a number that no longer holds
                return;
            }
        }

        /// <summary>The truck was put somewhere else: what hangs on her stands straight behind her there.</summary>
        internal void BringTrailer()
        {
            if (Trailer == null) return;
            Trailer.transform.rotation = transform.rotation;
            Trailer.Follow(WorldPosition, Heading, true);
        }

        void Couple(BallTrailer t)
        {
            Trailer = t;
            t.SetOwner(this);
            t.Follow(WorldPosition, Heading, true);
            _drive.SetTow(new VehicleKingpin { Published = true,
                KingpinToAxleCentreMeters = t.Rating.SocketY - t.Rating.AxleY });
            Notice(null, null);
        }

        BallTrailer Match()
        {
            if (!_pickup.PlayerMayDrive || !_pickup.Door.IsDrivable) return null;
            foreach (var t in BallTrailer.Parked)
            {
                var r = t.Rating;
                if (!t.JackDown || r == null || t.gameObject.scene != gameObject.scene ||
                    System.Array.IndexOf(_drive.Vehicle.BallTrailers, r) < 0) continue;
                if (Vector2.Distance(WorldPosition, t.Socket) <= r.CaptureMeters &&
                    Mathf.Abs(Mathf.DeltaAngle(Heading, t.Heading)) <= r.CaptureDegrees) return t;
            }
            return null;
        }

        string Check(BallTrailer t) => t.Check(_drive.Vehicle, _bed == null || _bed.IsEmpty);
        public bool IsAvailable => _drive != null && _drive.SpeedMetersPerSecond == 0 &&
            !_pickup.Door.RunningLights && (Trailer != null || Match() != null);
        public string VerbLabel => Trailer != null ? "Lower jack and unhitch" :
            Match() is BallTrailer t ? Check(t) ?? "Hitch and raise jack" : "";

        public void Interact(in InteractActor actor)
        {
            if (actor.Context != Contexts || !IsAvailable ||
                Vector2.Distance(actor.Position, WorldPosition) > ReachMeters) return;
            if (Trailer != null) { Keep(Trailer, false); Park(); return; }
            var t = Match();
            if (t == null || Check(t) != null) return;
            Couple(t);
            Keep(t, true);
        }

        internal void Park()
        {
            if (Trailer != null)
            {
                Trailer.SetOwner(null);
                Trailer = null;
                if (_drive != null) _drive.SetTow(default);
            }
            Notice(null, null);
        }

        internal bool Hold(float speed)
        {
            if (Trailer != null) return !Trailer.JackRaised || !_pickup.PlayerMayDrive || Check(Trailer) != null;
            // Stop at the socket when reversing. The driver still works the latch on foot.
            return speed < 0 && Match() != null;
        }

        void LateUpdate()
        {
            if (_asSaved) CoupleAsSaved();
            if (Trailer != null) Trailer.Follow(WorldPosition, Heading, false);
            var t = Trailer != null ? Trailer : Match();
            string message = t != null ? Check(t) : null;
            if (message == null && t != null && Trailer == null) message = "Ball aligned. Step out to hitch.";
            Notice(t, _pickup.Door.RunningLights ? message : null);
        }

        void Notice(BallTrailer t, string message)
        {
            if (_notice == message) return;
            _notice = message;
            EventBus.Publish(new TrailerCaptureChanged(_pickup.Vehicle.Id, t != null ? t.Rating.BodyId : null,
                message != null, message));
        }
    }
}