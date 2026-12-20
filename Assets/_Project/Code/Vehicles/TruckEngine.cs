using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    public sealed class TruckEngine : MonoBehaviour, ITruckEngine
    {
        ParkedVehicle _vehicle;
        ScheduledTrip _trip;
        bool Scheduled => _trip != null && _trip.isActiveAndEnabled && _trip.Plan != null;
        public Vector2 Position => transform.position;
        public bool Running => Scheduled ? _trip.Pose.DriverAboard : _vehicle.Door.RunningLights;
        public bool Moving => Scheduled ? _trip.Pose.Moving : _vehicle.Controller.SpeedMetersPerSecond != 0;

        void OnEnable()
        {
            _vehicle = GetComponent<ParkedVehicle>();
            _trip = GetComponent<ScheduledTrip>();
            TruckEngines.Register(this);
        }

        void OnDisable() => TruckEngines.Remove(this);
    }
}