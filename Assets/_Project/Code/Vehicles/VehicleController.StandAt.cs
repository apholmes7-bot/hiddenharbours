using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    public partial class VehicleController
    {
        /// <summary>Put her here, facing this way, standing still: back to a start line. Not for a machine with something in tow.</summary>
        internal void StandAt(Vector2 place, Vector2 forward)
        {
            Quaternion turn = Quaternion.LookRotation(Vector3.forward, forward);
            transform.SetPositionAndRotation(new Vector3(place.x, place.y, transform.position.z), turn);
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (_rb != null)
            {
                _rb.position = place;
                _rb.rotation = turn.eulerAngles.z;
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
            }
            _speed = _steer = _slideDegrees = _edgeFor = 0f;
            Settle();
        }
    }
}
