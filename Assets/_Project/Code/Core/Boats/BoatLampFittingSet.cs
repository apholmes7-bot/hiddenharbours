using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The fittings a boat's lights are bolted into, one convention for every hull</b> — the
    /// searchlight on its pedestal, the two sidelight boxes with their screens, and the all-round
    /// lantern. Each is a hull fitting baked from <c>docs/art/rigs/boat-lamp-kit/boatLampRig.js</c>.
    ///
    /// <para><b>The convention.</b> A fitting's origin is its LENS. It is placed with that origin on the
    /// lamp point her hull data declares (<see cref="HullLamp.RigLocalMetres"/>), and that same point is
    /// where the glow is drawn and where a beam starts — so a light can only ever start at its fitting,
    /// on every hull, at every heading and under every heel. Where each kind of lamp gets its body is
    /// <see cref="TryFor"/>: one table for the fleet, never per hull.</para>
    ///
    /// <para>One asset in Resources, like the lamp look: fleet-wide data with no Def id, loaded with no
    /// scene wiring. A missing asset means no fittings are drawn (the shipped look before they existed),
    /// never an error at run time; the fitting tests fail instead.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Boats/Boat Lamp Fittings", fileName = "BoatLampFittings")]
    public sealed class BoatLampFittingSet : ScriptableObject
    {
        /// <summary>Where the shipped asset lives, under any Resources folder.</summary>
        public const string ResourcePath = "BoatLampFittings";

        /// <summary>One baked fitting and how far its post reaches below its lens.</summary>
        [Serializable]
        public struct Fitting
        {
            [Tooltip("The baked fitting (origin = lens centre, +y toward the bow).")]
            public HullPropMeshDef Mesh;

            [Tooltip("How far below the lens the fitting's post reaches, metres. Read off the rig's " +
                     "foot(kind) at bake; the post is what meets the hull.")]
            [Min(0f)] public float FootDepthMetres;

            [Tooltip("Half the width of the fitting's post, metres (the rig's postHalf(kind)): an extension " +
                     "carried down to the hull is this wide.")]
            [Min(0f)] public float PostHalfWidthMetres;

            public bool IsSet => Mesh != null && Mesh.Mesh != null;
        }

        [Tooltip("The searchlight: drum, lens facing the bow, yoke and pedestal.")]
        public Fitting Searchlight;

        [Tooltip("The port sidelight: box, red lens outboard, screen inboard, post.")]
        public Fitting SidelightPort;

        [Tooltip("The starboard sidelight: box, green lens outboard, screen inboard, post.")]
        public Fitting SidelightStarboard;

        [Tooltip("The all-round lantern: masthead, stern, anchor and range lights.")]
        public Fitting Lantern;

        [Tooltip("The unit post (1 m cube, top at its origin) an extension is scaled from.")]
        public HullPropMeshDef PostUnit;

        [Tooltip("How far an extended post is sunk into the hull it lands on, metres, so no gap shows.")]
        [Min(0f)] public float PostEmbedMetres = 0.02f;

        /// <summary>One lamp whose fitting stands clear of her hull (a searchlight just ahead of a roof's
        /// edge, a sidelight just outboard of a bridge wing): the bracket from the fitting's foot to the
        /// nearest point of her hull, rig metres. MEASURED at bake against her hull mesh, never typed.</summary>
        [Serializable]
        public struct PostDrop
        {
            public string HullId;
            public int Row;
            public Vector3 BracketMetres;
        }

        [Tooltip("The longest bracket a fitting is carried to her hull on, metres. A fitting further than " +
                 "this from any of her is not mounted, and the fitting test names it.")]
        [Min(0f)] public float MaxBracketMetres = 0.35f;

        [Tooltip("Lamps whose post is carried on down to the hull (measured by the fitting bake).")]
        public PostDrop[] Drops = Array.Empty<PostDrop>();

        /// <summary>The bracket from this lamp's fitting foot to her hull; zero for most (the post meets her).</summary>
        public Vector3 BracketFor(string hullId, int row)
        {
            if (Drops == null) return Vector3.zero;
            for (int i = 0; i < Drops.Length; i++)
                if (Drops[i].Row == row && string.Equals(Drops[i].HullId, hullId, StringComparison.Ordinal))
                    return Drops[i].BracketMetres;
            return Vector3.zero;
        }

        [Tooltip("How far a fitting's post may stand off the hull and still count as mounted on it, metres.")]
        [Min(0f)] public float MountToleranceMetres = 0.05f;

        [Tooltip("How far a light may start from its fitting's lens, metres, at any heading or heel.")]
        [Min(0f)] public float LightToleranceMetres = 0.02f;

        /// <summary>
        /// The fitting a lamp of this kind is bolted into. False for the CABIN glow, whose body is the
        /// room's own glazing (the windows her def publishes), not a lamp fitting.
        /// </summary>
        public bool TryFor(HullLampKind kind, out Fitting fitting)
        {
            switch (kind)
            {
                case HullLampKind.Spotlight:          fitting = Searchlight; break;
                case HullLampKind.PortSidelight:      fitting = SidelightPort; break;
                case HullLampKind.StarboardSidelight: fitting = SidelightStarboard; break;
                case HullLampKind.SternLight:
                case HullLampKind.Masthead:
                case HullLampKind.AnchorLight:
                case HullLampKind.RangeLight:         fitting = Lantern; break;
                default:                              fitting = default; return false;
            }
            return fitting.IsSet;
        }

        /// <summary>Lamps that carry no fitting of their own by the convention: the cabin glow (its body
        /// is the room's glass).</summary>
        public static bool IsRoomLight(HullLampKind kind) => kind == HullLampKind.CabinGlow;

        /// <summary>
        /// Does row <paramref name="index"/> share a fitting already placed by an EARLIER row at the same
        /// point? The anchor light hangs at the masthead (one lantern shows either, the regime decides
        /// which burns); two lanterns at one point would be one lamp drawn twice.
        /// </summary>
        public static bool SharesEarlierFitting(HullLamp[] lamps, int index, float toleranceMetres)
        {
            if (lamps == null || index <= 0 || index >= lamps.Length) return false;
            HullLampKind k = lamps[index].Kind;
            if (IsRoomLight(k)) return false;
            for (int i = 0; i < index; i++)
            {
                if (IsRoomLight(lamps[i].Kind)) continue;
                if (!SameBody(lamps[i].Kind, k)) continue;
                if (Vector3.Distance(lamps[i].RigLocalMetres, lamps[index].RigLocalMetres) <= toleranceMetres)
                    return true;
            }
            return false;
        }

        static bool SameBody(HullLampKind a, HullLampKind b) => Body(a) == Body(b);

        static int Body(HullLampKind k)
        {
            switch (k)
            {
                case HullLampKind.Spotlight: return 1;
                case HullLampKind.PortSidelight: return 2;
                case HullLampKind.StarboardSidelight: return 3;
                default: return 4;
            }
        }

        // ---- the one in force ------------------------------------------------------------------

        private static BoatLampFittingSet s_Current;
        private static bool s_Looked;

        /// <summary>The shipped <c>Resources/BoatLampFittings.asset</c>, or null when there is none. Loaded
        /// once. Set it to override (a test); set null to look again.</summary>
        public static BoatLampFittingSet Current
        {
            get
            {
                if (s_Current != null) return s_Current;
                if (s_Looked && !Application.isEditor) return null;
                s_Looked = true;
                s_Current = Resources.Load<BoatLampFittingSet>(ResourcePath);
                return s_Current;
            }
            set { s_Current = value; s_Looked = value != null; }
        }
    }
}
