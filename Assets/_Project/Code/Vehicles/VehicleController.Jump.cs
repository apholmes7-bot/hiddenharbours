using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    // Off a mound and down again. Without a VehicleJumpDef, or with no mounds about, nothing here runs.
    public partial class VehicleController
    {
        private VehicleJumpDef _jump;
        private JumpMath.State _air;
        private Vector2 _flightWay;
        private float _noseUp, _riderUp;

        /// <summary>How she leaves the ground; none (every machine as shipped) = she never does.</summary>
        public VehicleJumpDef Jump
        {
            get => _jump;
            set { _jump = value; Settle(); }
        }

        public bool InAir => _air.InAir;
        /// <summary>Metres over the level world, mound included.</summary>
        public float HeightMetres => _air.Height;
        /// <summary>Metres of the mound under her; the rest of <see cref="HeightMetres"/> is air.</summary>
        public float MoundMetres { get; private set; }
        public float NoseUpDegrees => _noseUp;
        /// <summary>How far the rider is off the seat.</summary>
        public float RiderUpMetres => _riderUp;

        private bool Jumps => _jump != null && MoundGround.Current != null && !IsAfloat && !IsTowing && Kind == VehicleKind.RoadVehicle;

        private void Settle() { _air = default; _noseUp = _riderUp = MoundMetres = 0f; }

        /// <summary>In the air she goes on the way she left, and only her nose still answers a little.</summary>
        private void Fly(ref float yaw, ref Vector2 travel)
        {
            yaw *= _jump.SteerShare;
            travel = _flightWay;
            _slideDegrees = Vector2.SignedAngle(_flightWay, transform.up);
        }

        /// <summary>After everything has had its say about where this step takes her: does she still touch the ground there?</summary>
        private void StepJump(Vector2 shift, float deltaTime)
        {
            if (!Jumps) { if (_air.Height != 0f || _noseUp != 0f || _riderUp != 0f) Settle(); return; }
            Vector2 to = (_rb != null ? _rb.position : (Vector2)transform.position) + shift;
            bool was = _air.InAir;
            float ground = MoundGround.HeightAt(to), before = MoundMetres;
            _air = JumpMath.Next(_air, ground, _jump, deltaTime, out float cameDown);
            MoundMetres = ground;
            if (_air.InAir && !was) _flightWay = shift.sqrMagnitude > 0f ? shift.normalized * (_speed < 0f ? -1f : 1f) : (Vector2)transform.up;
            if (cameDown > 0f) Land(to, cameDown);

            float along = shift.magnitude;
            float wanted = 0f;
            if (along > 1e-4f)
                wanted = Mathf.Atan2(_air.InAir ? _air.Rise * deltaTime : ground - before, along) * Mathf.Rad2Deg * (_speed < 0f ? -1f : 1f);
            _noseUp = Mathf.MoveTowards(_noseUp, Mathf.Clamp(wanted, -_jump.MostNoseDownDegrees, _jump.MostNoseUpDegrees),
                _jump.NoseDegreesPerSecond * deltaTime);
            _riderUp = Mathf.MoveTowards(_riderUp, _air.InAir ? _jump.RiderUpMetres : 0f,
                _jump.RiderUpMetres / _jump.RiderUpSeconds * deltaTime);
        }

        /// <summary>Straight, she rides on. Crooked, it costs her speed and she comes down sliding; no more than that.</summary>
        private void Land(Vector2 at, float cameDown)
        {
            _speed *= JumpMath.Kept(_slideDegrees, _jump);
            float most = Slides ? _slide.MaxDegrees * SlideStrength : 0f;
            _slideDegrees = Mathf.Clamp(_slideDegrees, -most, most);
            Color dust = default;
            bool wet = false;
            if (_slide != null && _slide.Ground != null && _slide.Ground.TryGet(s_ground.SurfaceAt(at), out SlideGroundDef.Hold hold))
            {
                wet = (GroundWetForced ?? WetNow()) >= _slide.Ground.SpatterFrom;
                dust = wet ? hold.Spatter : hold.Dust;
            }
            if (dust.a <= 0f) return;
            Vector2 side = new Vector2(-_flightWay.y, _flightWay.x);
            float amount = Mathf.Clamp01(cameDown / _jump.FullDustAtMetresPerSecond);
            Vector2 wheel = at + ForkMath.ProjectRigOffset((Vector2)transform.up * _vehicle.Mesh.RearAxleY, 0f, _vehicle.Mesh.ElevationDeg);
            EventBus.Publish(new WheelThrew(wheel, side + _flightWay * 0.5f, amount, wet, dust));
            EventBus.Publish(new WheelThrew(wheel, -side + _flightWay * 0.5f, amount, wet, dust));
        }
    }
}
