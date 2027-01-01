using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    // What her rider's pose reads, and how far a two-wheeler leans. Both are pictures: she drives the same without them.
    public partial class VehicleController : IRiddenMachine
    {
        private const float Gravity = 9.81f;

        public string RideClips => _vehicle != null ? _vehicle.RideClips : null;

        public Vector2 HardestPace => _vehicle != null
            ? new Vector2(_vehicle.AccelerationMetersPerSecondSquared, _vehicle.BrakingMetersPerSecondSquared) : Vector2.one;

        // Her own signs are left-positive; the rider's are right-positive.
        private float SlideRight => -Mathf.Sign(_slideDegrees) * Slide01;

        public RideNow Riding => new RideNow(-ShownSteer, InAir ? 0f : SlideRight, _speed, HeightMetres, MoundMetres, InAir);

        /// <summary>The lean the bend or the slide asks of her, degrees, positive to the right. A bend asks what balance
        /// asks, up to her most; standing with the bars over asks nothing.</summary>
        public float WantedLeanDegrees
        {
            get
            {
                if (_vehicle == null || _vehicle.LeanMostDegrees <= 0f || InAir) return 0f;
                float pull = _speed * -YawRateDegreesPerSecond * Mathf.Deg2Rad / Gravity;
                float bend = Mathf.Clamp(Mathf.Atan(pull) * Mathf.Rad2Deg, -_vehicle.LeanMostDegrees, _vehicle.LeanMostDegrees);
                return Mathf.Lerp(bend, Mathf.Sign(SlideRight) * _vehicle.LeanSlidingDegrees, Mathf.SmoothStep(0f, 1f, Slide01 * LeansFullyBy));
            }
        }
        private const float LeansFullyBy = 1.4f;   // the slide she is all the way down at is five sevenths of her most
    }
}
