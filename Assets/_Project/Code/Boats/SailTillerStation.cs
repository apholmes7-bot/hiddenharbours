using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>The helm of a sailing dinghy</b>: sitting out on the windward side deck, one hand on the tiller
    /// extension, and crossing under the boom when she tacks. The sibling of
    /// <see cref="OutboardTillerStation"/> and in the same currency; the visual's
    /// <see cref="BoatVisualDef.Tiller"/> states the STARBOARD seat and the port one is its mirror.
    /// Presentation only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SailTillerStation : MonoBehaviour, ITillerStation, IMovingHelmSeat
    {
        /// <summary>He takes his hand off the extension within this share of mid-boat, to change hands.</summary>
        private const float ChangeHandsWithin = 0.35f;

        private SailMeshLayer _sail;
        private BoatController _boat;
        private TillerStationConfig _config;

        public void Configure(SailMeshLayer sail, BoatController boat, in TillerStationConfig config)
        {
            _sail = sail;
            _boat = boat;
            _config = config;
        }

        private bool Wired => _sail != null && _sail.Rig != null && _config.Enabled;

        public bool TryGetHelmSeat(out Vector3 floorOriginLocalMeters, out float facingDeckBearingDegrees)
        {
            floorOriginLocalMeters = default;
            facingDeckBearingDegrees = 0f;
            if (!Wired) return false;
            TillerStationConfig at = At(in _config, _sail.HelmSide, _sail.Rig.CrossCrouchMeters);
            floorOriginLocalMeters = at.FloorOriginLocalMeters;
            facingDeckBearingDegrees = at.FacingDeckBearingDegrees;
            return true;
        }

        public bool TryGetTillerTargets(out RowingTargets targets)
        {
            targets = default;
            if (!Wired) return false;
            targets = Targets(in _config, _sail.Rig, _sail.HelmSide, _sail.RudderDegrees,
                              _sail.Drawn.Hoist > SailRigMath.SailUpAt,
                              _boat != null && _boat.Hull != null && _boat.Hull.Visual != null &&
                              _boat.Hull.Visual.HelmBarMesh != null ? _boat.Hull.Visual.HelmBarMesh.MaxSteerDegrees : 0f);
            return true;
        }

        /// <summary>The station with the helm at <paramref name="side"/> (-1 port, +1 starboard). Mid-boat he
        /// faces the bow, crouched by <paramref name="crouch"/>.</summary>
        public static TillerStationConfig At(in TillerStationConfig starboard, float side, float crouch)
        {
            side = Mathf.Clamp(side, -1f, 1f);
            TillerStationConfig c = starboard;
            c.SeatLocalMeters.x *= side;
            c.SeatLocalMeters.z -= crouch * (1f - side * side);
            c.FloorOriginLocalMeters.x *= side;
            c.PortFootBraceLocalMeters.x *= side;
            c.StarboardFootBraceLocalMeters.x *= side;
            c.FacingDeckBearingDegrees *= side;
            return c;
        }

        /// <summary>Pure, so the tests can sweep it.</summary>
        public static RowingTargets Targets(in TillerStationConfig starboard, SailRigDef rig, float side,
                                            float rudderDegrees, bool sailUp, float maxRudderDegrees)
        {
            TillerStationConfig c = At(in starboard, side, rig.CrossCrouchMeters);
            Vector3 tiller = SailRigMath.TillerEnd(rig, rudderDegrees);
            // A lowered sail folds the extension, so he holds the tiller itself.
            c.TillerGripAtRestLocalMeters = sailUp
                ? SailRigMath.ExtensionEnd(rig, rudderDegrees, side, true) : tiller;
            RowingTargets t = OutboardTillerStation.Targets(in c, tiller, Vector3.zero, Quaternion.identity, 0f,
                                                            rudderDegrees, maxRudderDegrees);
            float letGo = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(side) / ChangeHandsWithin);
            t.PortLetGo = t.PortGripValid ? letGo : 0f;
            t.StarboardLetGo = t.StarboardGripValid ? letGo : 0f;
            return t;
        }
    }
}
