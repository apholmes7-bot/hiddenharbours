using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Where the hulls sit in the water this frame</b>, for the water shader: each live hull's
    /// waterline as an ellipse on the sea's own ground plane (the frame foam is laid in), so the sea's
    /// drawn foam can part around a boat instead of running straight under her (the 12-17 water audit:
    /// a storm foam lane crossed the dory's footprint as if she were not there).
    ///
    /// <para><b>Packing</b>, one slot per hull, <see cref="MaxHulls"/> slots, unused slots zeroed:
    /// <c>_HHHullFootprintA[i]</c> = (centre x, centre y, clear band m, clear band + soft edge m; w 0 =
    /// an unused slot) and <c>_HHHullFootprintB[i]</c> = the 2x2 matrix that takes a ground offset d from
    /// the centre to her waterline ellipse's unit frame (row 0 in xy, row 1 in zw). With r = |M d|, a
    /// point lies |d|(1 - 1/r) metres outside her waterline along the line from her middle; no foam
    /// survives within <see cref="HullFoamSettings.LaneClearMeters"/> of it and all of it is back
    /// <see cref="HullFoamSettings.LaneClearSoftMeters"/> further out. <c>_HHHullFootprintCount</c> is
    /// the live count.</para>
    ///
    /// <para><b>Drawn only.</b> Nothing but the water shader reads these: no hull, buoy or force can.
    /// The shader side is not in this change (the water shader belongs to the open-sea work); until it
    /// reads them these globals cost one small upload a frame and draw nothing.</para>
    ///
    /// <para><b>The ration</b>: slots fill in publish order; once full, a hull nearer the camera takes
    /// the slot of the farthest, so the boats you can see are the ones the foam parts around.</para>
    /// </summary>
    public static class HullFootprintRegistry
    {
        /// <summary>Slots. A compile-time bound of the shader's loop (HH_HULL_FOOTPRINT_MAX), so the two
        /// move together.</summary>
        public const int MaxHulls = 8;

        public static readonly int FootprintA = Shader.PropertyToID("_HHHullFootprintA");
        public static readonly int FootprintB = Shader.PropertyToID("_HHHullFootprintB");
        public static readonly int FootprintCount = Shader.PropertyToID("_HHHullFootprintCount");

        static readonly Vector4[] s_A = new Vector4[MaxHulls];
        static readonly Vector4[] s_B = new Vector4[MaxHulls];
        static readonly int Contact = Shader.PropertyToID("_HHHullContact");
        static readonly Vector4[] s_Contact = new Vector4[MaxHulls];
        static readonly float[] s_Rank = new float[MaxHulls];
        static int s_Count;
        static int s_Frame = -1;

        /// <summary>
        /// Publish one hull's waterline for this frame. <paramref name="centre"/> is her middle on the
        /// sea's ground plane; <paramref name="halfLength"/> and <paramref name="halfBeam"/> are the
        /// vectors from it to her stem and to her side on that plane (they need not be perpendicular: a
        /// foreshortened hull's are not). <paramref name="clearMeters"/> and <paramref name="softMeters"/>
        /// widen both semi-axes. <paramref name="rank"/> orders hulls when the slots are full: smaller
        /// keeps its slot. Returns false when she got no slot or her shape is degenerate.
        /// </summary>
        public static bool Publish(Vector2 centre, Vector2 halfLength, Vector2 halfBeam,
                                   float clearMeters, float softMeters, float rank, float rough = 0f, float bowRipple = 0f)
        {
            RollFrame();
            if (!Pack(centre, halfLength, halfBeam, clearMeters, softMeters, out Vector4 a, out Vector4 b))
                return false;
            int slot;
            if (s_Count < MaxHulls) slot = s_Count++;
            else
            {
                slot = -1;
                float worst = rank;
                for (int i = 0; i < MaxHulls; i++)
                    if (s_Rank[i] > worst) { worst = s_Rank[i]; slot = i; }
                if (slot < 0) return false;
            }
            s_A[slot] = a;
            s_B[slot] = b;
            s_Contact[slot] = new Vector4(rough, bowRipple, halfLength.magnitude, halfBeam.magnitude);
            s_Rank[slot] = rank;
            Upload();
            return true;
        }

        /// <summary>
        /// The packing for one hull, pure (the tests' entry): her waterline ellipse's inverse frame, and
        /// the clear band's inner and outer distance from that waterline in metres.
        /// </summary>
        public static bool Pack(Vector2 centre, Vector2 halfLength, Vector2 halfBeam, float clearMeters,
                                float softMeters, out Vector4 a, out Vector4 b)
        {
            a = default;
            b = default;
            if (!(halfLength.sqrMagnitude > 1e-8f) || !(halfBeam.sqrMagnitude > 1e-8f)) return false;
            float clear = Mathf.Max(0f, clearMeters), outer = clear + Mathf.Max(0f, softMeters);
            if (!(outer > 0f)) return false;
            // Columns are the semi-axes (beam, length); the inverse takes a ground offset to (u, v).
            float det = halfBeam.x * halfLength.y - halfLength.x * halfBeam.y;
            if (Mathf.Abs(det) < 1e-8f) return false;
            float inv = 1f / det;
            a = new Vector4(centre.x, centre.y, clear, outer);
            b = new Vector4(halfLength.y * inv, -halfLength.x * inv, -halfBeam.y * inv, halfBeam.x * inv);
            return true;
        }

        /// <summary>How much of the sea's foam survives at <paramref name="p"/> for one packed hull: 0 inside
        /// her waterline and the clear band, back to 1 at the band's soft outer edge. The distance is
        /// measured out from her waterline along the line from her middle, |d|(1 - 1/r), exact on that line.
        /// The C# twin of the shader's mask.</summary>
        public static float Keep(Vector2 p, in Vector4 a, in Vector4 b)
        {
            if (!(a.w > 0f)) return 1f;
            Vector2 d = p - new Vector2(a.x, a.y);
            float u = b.x * d.x + b.y * d.y, v = b.z * d.x + b.w * d.y;
            float r = Mathf.Sqrt(u * u + v * v);
            float outside = d.magnitude * (1f - 1f / Mathf.Max(r, 1e-4f));
            float s = Mathf.Clamp01((outside - a.z) / Mathf.Max(a.w - a.z, 1e-4f));
            return s * s * (3f - 2f * s);
        }

        /// <summary>The slots as the shader will read them this frame, copied out (tests, captures).</summary>
        public static int Read(Vector4[] a, Vector4[] b)
        {
            if (s_Frame != Time.frameCount) return 0;
            if (a != null) System.Array.Copy(s_A, a, Mathf.Min(a.Length, MaxHulls));
            if (b != null) System.Array.Copy(s_B, b, Mathf.Min(b.Length, MaxHulls));
            return s_Count;
        }

        static void RollFrame()
        {
            int frame = Time.frameCount;
            if (s_Frame == frame) return;
            s_Frame = frame;
            s_Count = 0;
            System.Array.Clear(s_A, 0, MaxHulls);
            System.Array.Clear(s_B, 0, MaxHulls);
            System.Array.Clear(s_Rank, 0, MaxHulls);
            Upload();
        }

        static void Upload()
        {
            Shader.SetGlobalVectorArray(Contact, s_Contact);
            Shader.SetGlobalVectorArray(FootprintA, s_A);
            Shader.SetGlobalVectorArray(FootprintB, s_B);
            Shader.SetGlobalFloat(FootprintCount, s_Count);
        }
    }
}
