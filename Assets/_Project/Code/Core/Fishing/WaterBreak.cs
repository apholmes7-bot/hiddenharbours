using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Where gear or a catch breaks the water, and how a splash sits there in whole pixels.</b> Pure plan-view
    /// math shared by every presenter that throws a splash on the surface: the rod (a fish held out from the
    /// fisher's feet), the player's pot haul and the NPC pot boats (a pot coming up beside the hull at the hauler).
    /// The plan view has no height: a point here is on the water, at waterline height, by construction, until the
    /// tide carries the hull's picture up or down the screen; <see cref="OnHerDrawnWater"/> follows it there.
    ///
    /// <para>One implementation for all of them, so a splash is never drawn over a figure, a deck or a fish in the
    /// hand in one place and on the water in another. Presentation only: nothing here reads or writes sim state.</para>
    /// </summary>
    public static class WaterBreak
    {
        /// <summary>Below this an offset has no bearing (it is at the point it is measured from).</summary>
        private const float NoBearingM = 1e-4f;

        /// <summary>
        /// An offset held at least <paramref name="minOutM"/> out along its own bearing: an offset already that far
        /// out, a distance of 0 or less, or an offset with no bearing comes back as it was. Pure.
        /// </summary>
        public static Vector2 HeldOut(Vector2 offset, float minOutM)
        {
            float d = offset.magnitude;
            if (!(minOutM > 0f) || !(d < minOutM) || d < NoBearingM) return offset;
            return offset * (minOutM / d);
        }

        /// <summary>
        /// Where a pot hauled by a hand at <paramref name="hauler"/> breaks the water: <paramref name="outM"/> out
        /// from him along <paramref name="towardGear"/> (toward the buoy, or out over the side he works), beside the
        /// hull rather than out at the buoy, and never in under him on the deck: the clamp keeps it beside him, the
        /// <see cref="HeldOut"/> keeps it off him. No bearing, or a distance of 0 or less, gives his own point. Pure.
        /// </summary>
        public static Vector2 BesideTheHauler(Vector2 hauler, Vector2 towardGear, float outM)
        {
            if (!(outM > 0f)) return hauler;
            return hauler + HeldOut(Vector2.ClampMagnitude(towardGear, outM), outM);
        }

        /// <summary>
        /// A plan point carried onto the water her PICTURE is drawn on: <paramref name="pictureRise"/> up the screen
        /// (the tide ride, <see cref="IHullTideRide.ScreenRiseNow"/>; negative on the ebb). A hull drawn low at low
        /// water has her waterline there, so a splash beside her belongs there too, or it lands on the deck or the
        /// wharf she lies under (<see cref="IHullPresence.PictureRise"/>: anything drawn against her adds this). Pure.
        /// </summary>
        public static Vector2 OnHerDrawnWater(Vector2 plan, float pictureRise) => plan + Vector2.up * pictureRise;

        /// <summary>
        /// How far up-screen the hull carrying <paramref name="onHer"/> is drawn right now: the
        /// <see cref="IHullTideRide"/> on it or a parent, or 0 when nothing carries it (a test rig, a hull with no
        /// ride). Read once per splash, never per frame.
        /// </summary>
        public static float PictureRiseOf(Component onHer)
        {
            if (onHer == null) return 0f;
            IHullTideRide ride = onHer.GetComponentInParent<IHullTideRide>();
            return (ride as Object) != null ? ride.ScreenRiseNow() : 0f;
        }

        /// <summary>
        /// <paramref name="at"/> pushed out of her plan outline, grown by <paramref name="clearM"/>, along
        /// <paramref name="outward"/> (the rope toward the buoy, or out over the side she is worked from): a point
        /// already that clear comes back as it was. No outward bearing pushes straight out from her centre, and a
        /// point on her centre goes out to starboard. Never onto her deck. Pure.
        /// </summary>
        public static Vector2 ClearOfHull(Vector2 at, Vector2 outward, in HullFootprint hull, float clearM)
        {
            float clear = clearM > 0f ? clearM : 0f;
            float hx = hull.HalfBeam + clear, hy = hull.HalfLength + clear;
            Vector2 p = hull.ToHullFrame(at);
            if (Mathf.Abs(p.x) >= hx || Mathf.Abs(p.y) >= hy) return at;

            Vector2 starboard = hull.StarboardDirection, bow = hull.BowDirection;
            Vector2 way = outward.sqrMagnitude > NoBearingM * NoBearingM ? outward : at - hull.Center;
            Vector2 d = new Vector2(Vector2.Dot(way, starboard), Vector2.Dot(way, bow));
            d = d.sqrMagnitude > NoBearingM * NoBearingM ? d.normalized : Vector2.right;

            float t = float.MaxValue;
            if (Mathf.Abs(d.x) > NoBearingM) t = Mathf.Min(t, (Mathf.Sign(d.x) * hx - p.x) / d.x);
            if (Mathf.Abs(d.y) > NoBearingM) t = Mathf.Min(t, (Mathf.Sign(d.y) * hy - p.y) / d.y);
            Vector2 q = p + d * t;
            return hull.Center + starboard * q.x + bow * q.y;
        }

        /// <summary>
        /// A plan point beside her carried into her PICTURE: the north-south offset from her centre squashed by
        /// <paramref name="foreshortenY"/> as her art squashes her outline, then <paramref name="pictureRise"/> up
        /// the screen with her tide ride (<see cref="IHullPresence"/>: anything drawn against her waterline does
        /// both). A point outside her plan outline stays outside her drawn one. Pure.
        /// </summary>
        public static Vector2 ToHerPicture(Vector2 plan, in HullFootprint hull, float foreshortenY, float pictureRise)
        {
            Vector2 d = plan - hull.Center;
            return OnHerDrawnWater(hull.Center + new Vector2(d.x, d.y * foreshortenY), pictureRise);
        }

        /// <summary>
        /// ⭐ <b>Where a splash beside her is drawn.</b> <paramref name="plan"/> (from <see cref="BesideTheHauler"/>)
        /// kept clear of the outline of the hull carrying <paramref name="onHer"/> by <paramref name="clearM"/> along
        /// <paramref name="outward"/>, then carried into her picture (<see cref="ToHerPicture"/>). With no measured
        /// hull (<see cref="IHullPresence"/>) it still follows her tide ride (<see cref="PictureRiseOf"/>). Looked up
        /// once per splash, never per frame.
        /// </summary>
        public static Vector2 OnTheWaterBeside(Component onHer, Vector2 plan, Vector2 outward, float clearM)
        {
            IHullPresence hull = onHer != null ? onHer.GetComponentInParent<IHullPresence>() : null;
            if ((hull as Object) == null) return OnHerDrawnWater(plan, PictureRiseOf(onHer));
            HullFootprint outline = hull.Footprint;
            if (!(outline.HalfLength > 0f)) return OnHerDrawnWater(plan, hull.PictureRise);
            return ToHerPicture(ClearOfHull(plan, outward, outline, clearM), outline, hull.PictureForeshortenY,
                                hull.PictureRise);
        }

        /// <summary>
        /// <paramref name="world"/> rounded to the nearest point of an art grid of <paramref name="pixelsPerUnit"/>
        /// pixels per metre, so a sprite placed there puts its pixels on the grid's and never between them; unchanged
        /// for a grid of 0 or less. Pure.
        /// </summary>
        public static Vector2 SnapToArtGrid(Vector2 world, float pixelsPerUnit)
        {
            if (!(pixelsPerUnit > 0f)) return world;
            return new Vector2(Mathf.Round(world.x * pixelsPerUnit) / pixelsPerUnit,
                               Mathf.Round(world.y * pixelsPerUnit) / pixelsPerUnit);
        }
    }
}
