using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Projected waterline rectangle of the hull declared by the helm.
    /// Independent of mesh readiness, shadows, spray and reflection renderers.</summary>
    public static class HelmHullView
    {
        public static Rect Outline(IHullPresence presence)
        {
            HullFootprint hull = presence.Footprint;
            Vector2 forward = hull.BowDirection * hull.HalfLength;
            Vector2 side = hull.StarboardDirection * hull.HalfBeam;
            float x = Mathf.Abs(forward.x) + Mathf.Abs(side.x);
            float y = (Mathf.Abs(forward.y) + Mathf.Abs(side.y)) * presence.PictureForeshortenY;
            Vector2 centre = hull.Center + Vector2.up * presence.PictureRise;
            return Rect.MinMaxRect(centre.x - x, centre.y - y, centre.x + x, centre.y + y);
        }

        public static bool TryScreenRect(Camera camera, int width, int height, out Rect rect)
        {
            rect = default;
            if (camera == null || !(GameServices.Helm.PilotedHull is Component pilot) || pilot == null ||
                !pilot.TryGetComponent<IHullPresence>(out var hull)) return false;
            Rect world = Outline(hull);
            var a = camera.WorldToViewportPoint(world.min);
            var b = camera.WorldToViewportPoint(world.max);
            rect = Rect.MinMaxRect(a.x * width, a.y * height, b.x * width, b.y * height);
            return rect.width > 0 && rect.height > 0;
        }
    }
}
