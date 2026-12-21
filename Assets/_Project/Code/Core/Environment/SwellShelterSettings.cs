using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Authored glass basins, independent of tide and ocean bearing. Bounds are world metres:
    /// xy centre, zw half extents. Empty extents disable a basin. The outer feather is metres;
    /// zero gives a sharp boundary. Region data, separate from the shared ocean climate.</summary>
    [Serializable]
    public struct SwellShelterSettings
    {
        [Tooltip("Harbour glass bounds, world metres: xy centre, zw nonnegative half extents. Zero extents disable.")]
        public Vector4 Harbour;
        [Tooltip("Sheltered cove glass bounds, world metres: xy centre, zw nonnegative half extents. Zero extents disable.")]
        public Vector4 Cove;
        [Tooltip("Outer transition width, metres, 0..32. Zero gives a sharp edge; basins remain exactly glass inside.")]
        [Range(0f, 32f)] public float FeatherMeters;

        [Tooltip("The share of the sea's swell that still reaches INSIDE the harbour bounds, 0..1. 0 = glass, " +
                 "the basin's first meaning and what a region authored before this field reads. A wharf on an " +
                 "open coast keeps a little of the swell. It scales the swell the water draws AND the swell every " +
                 "hull rides and rocks to, so a waterline stays true. Outside the bounds and the feather the sea " +
                 "is untouched.")]
        [Range(0f, 1f)] public float HarbourSwellShare;

        [Tooltip("Width, metres, over which the harbour's shelter fades out to open water past its bounds, 0..96. " +
                 "0 uses FeatherMeters. A smoothstep: a boat crossing the mouth meets a ramp, never a step.")]
        [Range(0f, 96f)] public float HarbourFeatherMeters;

        /// <summary>The share of the swell that reaches this point through the authored basins (1 in open
        /// water, exactly).</summary>
        public float TransmissionAt(Vector2 position)
            => HarbourTransmissionAt(position) * BasinTransmission(position, Cove, FeatherMeters);

        /// <summary>The harbour's own term: <see cref="HarbourSwellShare"/> inside its bounds, rising over
        /// <see cref="HarbourFeather"/> to exactly 1 at open water. With the share 0 and no harbour feather it
        /// is the glass basin, bit for bit. Every hull's canned rock is scaled by it too.</summary>
        public float HarbourTransmissionAt(Vector2 position)
            => Shared(BasinTransmission(position, Harbour, HarbourFeather), HarbourSwellShare);

        /// <summary>The harbour's feather in metres: its own, or the basins' shared one when unset.</summary>
        public float HarbourFeather => HarbourFeatherMeters > 0f ? HarbourFeatherMeters : FeatherMeters;

        /// <summary>What the water shaders read as <c>_WaveSwellHarbourShelter</c>: x share, y feather metres.</summary>
        public Vector4 HarbourShelterVector => new Vector4(Mathf.Clamp01(HarbourSwellShare), HarbourFeather, 0f, 0f);

        /// <summary>The share a basin lets through: <paramref name="share"/> inside, rising with the basin's own
        /// smoothstep to exactly 1 (never 0.99999994) at open water.</summary>
        public static float Shared(float open01, float share)
        {
            share = Mathf.Clamp01(share);
            return share <= 0f || open01 >= 1f ? open01 : share + (1f - share) * open01;
        }

        public static float BasinTransmission(Vector2 position, Vector4 bounds, float feather)
        {
            if (bounds.z <= 0f || bounds.w <= 0f) return 1f;
            float distance = Mathf.Max(Mathf.Abs(position.x - bounds.x) - bounds.z,
                                       Mathf.Abs(position.y - bounds.y) - bounds.w);
            return WaveFetch.SmoothstepEdge(0f, Mathf.Max(0f, feather), distance);
        }
    }
}
