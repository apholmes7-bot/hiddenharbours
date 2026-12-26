using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>Where a hull's picture is, when it is thrown off the place she really lies</b> (a boat jerking at her
    /// line in a hard wind, <see cref="MooredTug"/>). The one place to ask, and everything DRAWN aboard her asks
    /// it: her deck gear, a bucket set down, the crew's hands, the end of her line.
    ///
    /// <para>Whatever is not a picture keeps her root and <see cref="IBoatHullPresenter.DrawnHeadingDegrees"/>:
    /// where she can be boarded, where a cleat is reached for, how hard her line pulls. In an ordinary wind the two
    /// are the same number.</para>
    /// </summary>
    public static class DrawnHull
    {
        /// <summary>Her root as it is drawn: where she lies and the throw.</summary>
        public static Vector2 RootOf(Transform root)
        {
            if (root == null) return Vector2.zero;
            Vector2 at = root.position;
            return root.TryGetComponent(out MooredTug tug) ? at + tug.Offset : at;
        }

        /// <summary>The compass heading her picture points at: her drawn heading and the swing.</summary>
        public static float HeadingOf(IBoatHullPresenter hull, float without = 0f) =>
            hull != null ? hull.DrawnHeadingDegrees() + hull.ThrownYawDegrees : without;
    }
}