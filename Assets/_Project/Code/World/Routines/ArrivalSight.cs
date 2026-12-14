using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Can the player see this spot?</b> The one question a traveller stepping ashore from an off-stage
    /// <see cref="RegionPassageDef"/> asks before being drawn: someone who lands where the camera is looking is not
    /// drawn there out of nothing (<see cref="RegionPassageDef.ArriveOutOfSight"/>). Presentation only: where anybody
    /// IS stays the resolver's pure answer (rule 5); this decides only when a figure starts being drawn.
    ///
    /// <para>The view is the main camera's orthographic rectangle (the game's ¾ camera is orthographic). With no
    /// camera to ask, nothing is seen, so a headless run draws everyone exactly as the resolver says.</para>
    /// </summary>
    public static class ArrivalSight
    {
        /// <summary>The world rectangle <paramref name="cam"/> shows. False for no camera or a perspective one.</summary>
        public static bool TryViewOf(Camera cam, out Rect view)
        {
            view = default;
            if (cam == null || !cam.orthographic) return false;
            float halfHeight = cam.orthographicSize, halfWidth = halfHeight * cam.aspect;
            Vector3 c = cam.transform.position;
            view = new Rect(c.x - halfWidth, c.y - halfHeight, 2f * halfWidth, 2f * halfHeight);
            return true;
        }

        /// <summary>True when <paramref name="at"/> lies inside <paramref name="view"/> grown by
        /// <paramref name="marginMetres"/> on every side.</summary>
        public static bool Sees(in Rect view, Vector2 at, float marginMetres)
        {
            float m = Mathf.Max(0f, marginMetres);
            return at.x >= view.xMin - m && at.x <= view.xMax + m &&
                   at.y >= view.yMin - m && at.y <= view.yMax + m;
        }

        /// <summary>Does the main camera see <paramref name="at"/> (with <paramref name="marginMetres"/> round its
        /// view) right now?</summary>
        public static bool SeenNow(Vector2 at, float marginMetres) =>
            TryViewOf(Camera.main, out Rect view) && Sees(view, at, marginMetres);
    }
}
