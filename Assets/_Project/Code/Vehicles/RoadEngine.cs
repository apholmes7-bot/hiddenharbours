using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    public sealed class RoadEngine : MonoBehaviour, IRoadEngine
    {
        ParkedVehicle _vehicle;
        ScheduledTrip _trip;
        bool Scheduled => _trip != null && _trip.isActiveAndEnabled && _trip.Plan != null;
        public RoadMotor Sound => _vehicle.Vehicle.EngineSound;
        public bool Paved => PavedRoads.Contains(gameObject);
        public Vector2 Position => transform.position;
        public bool Running => Scheduled ? _trip.Pose.DriverAboard : _vehicle.Door.RunningLights;
        public bool Moving => Scheduled ? _trip.Pose.Moving : _vehicle.Controller.SpeedMetersPerSecond != 0;

        void OnEnable()
        {
            _vehicle = GetComponent<ParkedVehicle>();
            _trip = GetComponent<ScheduledTrip>();
            RoadEngines.Register(this);
        }

        void OnDisable() => RoadEngines.Remove(this);
    }
}