using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Where a box standing on a deck is NEAREST the camera</b>: the one point of its footprint a sprite
    /// drawn on a mesh hull must publish as its depth, so the hull's planking UNDER the box does not cut it.
    ///
    /// <para><b>Why this exists.</b> The deck-occupant split (<see cref="IDeckOccupantSlots"/>) was built for a
    /// figure, whose sprite has nothing below her feet: the hull marks every pixel of hers that is nearer the
    /// camera than her feet, and her shader discards there. A crate is not a point. Publishing the middle of
    /// its footprint marks the planking under its NEAR half as "in front of" it, and that is exactly the part
    /// of the picture its near side covers, so the near side was discarded and only the lid was left: a flat
    /// rectangle with three lines (the project lead's note on the pot boats' deck crates). Every point of the
    /// deck inside the box's silhouette lies at or behind the footprint's nearest corner, so publishing that
    /// corner keeps the whole box while her bulwark and wheelhouse in front of it still cut it.</para>
    ///
    /// <para>Pure and allocation-free. Headings are compass degrees (0 = bow north, clockwise), the frame
    /// <c>DeckAreaMath.DeckToWorld</c> rotates through; hull-local metres are x = starboard, y = toward the bow,
    /// z = up from the keel. The camera looks north, so nearer means lower world y on the plan.</para>
    /// </summary>
    public static class DeckFootprintMath
    {
        /// <summary>
        /// The corner of a box's footprint nearest the camera, in the hull's rig metres, at the box's own
        /// height. <paramref name="footprint"/> is the box's size across the hull (x) and along it (y), the box
        /// standing square to her; a zero footprint returns <paramref name="centre"/> unchanged (the figure
        /// rule, and the picture before this existed).
        /// </summary>
        public static Vector3 NearestCorner(Vector3 centre, Vector2 footprint, float hullHeadingDegrees)
        {
            float hx = Mathf.Abs(footprint.x) * 0.5f, hy = Mathf.Abs(footprint.y) * 0.5f;
            if (hx <= 0f && hy <= 0f) return centre;

            float rad = hullHeadingDegrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(rad), cos = Mathf.Cos(rad);
            // World plan y of a hull-local offset (dx, dy) is -dx·sin + dy·cos; pick the signs that make it least.
            float sx = sin > 0f ? 1f : (sin < 0f ? -1f : 0f);
            float sy = cos > 0f ? -1f : (cos < 0f ? 1f : 0f);
            return new Vector3(centre.x + sx * hx, centre.y + sy * hy, centre.z);
        }

        /// <summary>The plan-view world y of a hull-local offset at a heading: smaller is nearer the camera.</summary>
        public static float PlanDepth(Vector2 hullLocal, float hullHeadingDegrees)
        {
            float rad = hullHeadingDegrees * Mathf.Deg2Rad;
            return -hullLocal.x * Mathf.Sin(rad) + hullLocal.y * Mathf.Cos(rad);
        }
    }
}
