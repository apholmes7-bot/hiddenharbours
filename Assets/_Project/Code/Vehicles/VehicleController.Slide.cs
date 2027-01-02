using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    // The little slide of an off-road machine. Without a VehicleSlideDef nothing here runs.
    public partial class VehicleController
    {
        private static readonly IGroundPrintGround s_ground = new LiveGroundPrintGround();
        private VehicleSlideDef _slide;
        private float _slideDegrees, _thrownAt, _wet01;
        private double _wetAsked = double.NaN;

        /// <summary>How she slides; none (every machine as shipped) = she never does.</summary>
        public VehicleSlideDef Slide
        {
            get => _slide;
            set { _slide = value; _slideDegrees = 0f; SlideStrength = value != null ? value.Strength : 1f; }
        }

        /// <summary>How loose she is: her data's own <see cref="VehicleSlideDef.Strength"/> from the moment she is given a slide. Set it only for a trial.</summary>
        public float SlideStrength { get; set; } = 1f;

        /// <summary>For a trial: ground this wet, whatever the weather has been.</summary>
        public float? GroundWetForced { get; set; }

        /// <summary>Nose against path, degrees; positive when the nose is left of the way she goes.</summary>
        public float SlideDegrees => _slideDegrees;

        /// <summary>Share of the furthest she can slide, 0 to 1.</summary>
        public float Slide01 => _slide != null && _slide.MaxDegrees > 0f
            ? Mathf.Clamp01(Mathf.Abs(_slideDegrees) / _slide.MaxDegrees) : 0f;

        /// <summary>What the wheels and bars are drawn at: the steering, turned into the slide. She is not steered by it.</summary>
        public float ShownSteer => _slide == null || _slideDegrees == 0f ? EffectiveSteer
            : Mathf.Clamp(EffectiveSteer - Mathf.Sign(_slideDegrees) * Slide01 * _slide.SteersIntoIt, -1f, 1f);

        private bool Slides => _slide != null && _slide.Ground != null && !IsAfloat && !IsTowing && !IsSkidSteered
            && _vehicle.Mesh != null && !_vehicle.Mesh.SteersAtTheRear && Kind == VehicleKind.RoadVehicle;

        private void StepSlide(in DriveEnvelope envelope, float deltaTime, ref float yaw, ref Vector2 travel)
        {
            if (!Slides || (_speed <= 0f && _slideDegrees == 0f)) { _slideDegrees = 0f; return; }
            Vector2 at = _rb != null ? _rb.position : (Vector2)transform.position;
            if (!_slide.Ground.TryGet(s_ground.SurfaceAt(at), out SlideGroundDef.Hold hold)) { _slideDegrees = 0f; return; }
            float wet = GroundWetForced ?? WetNow();
            SlideMath.Step step = SlideMath.Next(_slideDegrees, _speed, yaw, hold.At(wet) * _slide.GripScale, hold.ReachAt(wet), _slide, SlideStrength, deltaTime);
            if (step.Degrees == 0f && _slideDegrees == 0f) return;
            Vector2 way = SlideMath.Travel(transform.up, step.Degrees);
            // The way she really goes is looked along too: a slide may not carry her where her nose could not go.
            VehicleMeshDef mesh = _vehicle.Mesh;
            float cap = VehicleGrounding.SpeedCapNow(Kind, at, way, step.Speed, mesh.FrontAxleY, mesh.RearAxleY,
                envelope.BrakingMetersPerSecondSquared, mesh.WheelRadiusMeters);
            float speed = Mathf.Clamp(step.Speed, -cap, cap);
            if (!StaysDry(at, transform.up, way * (speed * deltaTime))) { _slideDegrees = 0f; return; }
            _slideDegrees = step.Degrees;
            _speed = speed;
            yaw = step.YawDegreesPerSecond;
            travel = way;
            Throw(at, hold, wet);
        }

        /// <summary>The weather is read once an in-game step, not every tick.</summary>
        private float WetNow()
        {
            IGameClock clock = GameServices.Clock;
            if (clock == null || GameServices.Config == null) return 0f;
            double hour = GameServices.Config.SecondsPerDay / 24.0, now = clock.TotalSeconds;
            double every = hour * _slide.Ground.Wetness.StepHours * WetReadShare;
            if (!(System.Math.Abs(now - _wetAsked) < every))
            {
                _wetAsked = System.Math.Floor(now / every) * every;
                _wet01 = WetGround.At(GameServices.Environment, _wetAsked, hour, _slide.Ground.Wetness);
            }
            return _wet01;
        }
        private const double WetReadShare = 0.1;   // ten readings between two steps of the weather

        private void Throw(Vector2 at, in SlideGroundDef.Hold hold, float wet)
        {
            float share = Slide01;
            if (share < _slide.ThrowFrom || Mathf.Abs(_odometerMeters - _thrownAt) < _slide.ThrowEveryMetres) return;
            bool spatter = wet >= _slide.Ground.SpatterFrom;
            Color tint = spatter ? hold.Spatter : hold.Dust;
            _thrownAt = _odometerMeters;
            if (tint.a <= 0f) return;
            Vector2 nose = transform.up, side = new Vector2(-nose.y, nose.x) * Mathf.Sign(_slideDegrees);
            // Off the back wheels, out over the outside of the turn.
            EventBus.Publish(new WheelThrew(at + ForkMath.ProjectRigOffset(nose * _vehicle.Mesh.RearAxleY, 0f, _vehicle.Mesh.ElevationDeg), -side * (_speed * Mathf.Abs(Mathf.Sin(_slideDegrees * Mathf.Deg2Rad))), share, spatter, tint));
        }
    }
}
