using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The player's walker as a moving or open-sided deck needs him: his body, and a restraint on his step
    /// (<see cref="IWalkMovementConstraint"/>) that goes on only into an empty slot and comes off again by the one that put it on.
    /// The water rule alone does not hold him there: it steps aside near any hull, so that a swimmer can climb aboard.
    /// </summary>
    internal sealed class WalkerHold
    {
        private Transform _player;
        private Rigidbody2D _body;
        private IConstrainedWalker _walker;
        private IWalkMovementConstraint _by;

        /// <summary>His body while he is on his feet, or null.</summary>
        public Rigidbody2D Find()
        {
            Transform player = GameServices.PlayerTransform;
            if (player != _player)
            {
                Release();
                _player = player;
                _body = player != null ? player.GetComponent<Rigidbody2D>() : null;
                _walker = player != null ? player.GetComponent<IConstrainedWalker>() : null;
            }
            return _body != null && _body.simulated && _body.gameObject.activeInHierarchy ? _body : null;
        }

        /// <summary>Restrain his step, or let it go.</summary>
        public void Set(IWalkMovementConstraint by, bool on)
        {
            if (!on) { Release(); return; }
            if (_by != null || !(_walker is Object o) || o == null || _walker.MovementConstraint != null) return;
            _walker.MovementConstraint = _by = by;
        }

        public void Release()
        {
            if (_by != null && _walker is Object o && o != null && ReferenceEquals(_walker.MovementConstraint, _by))
                _walker.MovementConstraint = null;
            _by = null;
        }

        /// <summary><paramref name="to"/> kept between two edges; one who already stands past an edge is not pulled back, only stopped.</summary>
        public static float Keep(float from, float to, float low, float high)
            => Mathf.Clamp(to, Mathf.Min(low, from), Mathf.Max(high, from));
    }
}
