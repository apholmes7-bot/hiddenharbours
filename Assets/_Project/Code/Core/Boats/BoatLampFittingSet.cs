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

        /// <summary>A flush sidelight: a low housing with no post, its flat back bolted on the structure.</summary>
        [Serializable]
        public struct FlushFitting
        {
            [Tooltip("The baked housing (origin = lens centre, +x outboard to starboard, +y toward the bow).")]
            public HullPropMeshDef Mesh;

            [Tooltip("How far the housing's flat back stands inboard of the lens centre, metres (the rig's " +
                     "back(kind)). The back is what touches the structure.")]
            [Min(0f)] public float BackMetres;

            [Tooltip("Half the housing's length along the bow and half its height, metres (the rig's " +
                     "backHalfLength / backHalfHeight): the patch of structure it must sit on.")]
            public Vector2 BackHalfSizeMetres;

            public bool IsSet => Mesh != null && Mesh.Mesh != null;
        }

        [Tooltip("The port sidelight bolted flush on a structure: red lens outboard, no post.")]
        public FlushFitting FlushPort;

        [Tooltip("The starboard sidelight bolted flush on a structure: green lens outboard, no post.")]
        public FlushFitting FlushStarboard;

        /// <summary>
        /// <b>What a hull's sidelights are bolted to</b> (owner, 2026-12-15: "some can be mounted on the hull,
        /// some boats might have them on the sides of the mast head/roof rack"). Chosen per hull in
        /// <see cref="MountChoices"/>; where the fittings actually sit is MEASURED from her mesh at bake.
        /// </summary>
        public enum SidelightMount
        {
            /// <summary>Flush on the hull's outer side near the bow, following the topside's slope.</summary>
            Hull = 0,
            /// <summary>Flush on the outer side of the roof rail, arch leg or mast structure she draws.</summary>
            Rack = 1,
            /// <summary>Flush on the wheelhouse or bridge side (a large ship's wing).</summary>
            House = 2,
            /// <summary>Her own rig already draws the sidelight boxes: no fitting is added, the glow is hers.</summary>
            Rig = 3,
        }

        /// <summary>One hull's choice of sidelight mount, and why (the reason is for the owner's table).</summary>
        [Serializable]
        public struct MountChoice
        {
            public string HullId;
            public SidelightMount Mount;
            [Tooltip("All added lanterns and navigation lights are on the roof or its mast. Lift them with the cutaway.")]
            public bool LiftWithRoof;
            [Tooltip("With Lift With Roof: her sidelights and stern light stand on the hull, not on the roof. Their bodies and " +
                     "glows stay when the roof opens; only the mast and roof lights go with it.")]
            public bool HullLightsStay;
            [TextArea(1, 3)] public string Reason;
        }

        [Tooltip("Which structure each hull's sidelights are bolted to. A hull not listed takes Default Mount.")]
        public MountChoice[] MountChoices = Array.Empty<MountChoice>();

        [Tooltip("The mount a hull not listed in Mount Choices takes.")]
        public SidelightMount DefaultMount = SidelightMount.Hull;

        public bool LiftsWithRoof(string hullId)
        {
            if (MountChoices != null)
                foreach (var choice in MountChoices)
                    if (choice.HullId == hullId) return choice.LiftWithRoof;
            return false;
        }

        /// <summary>Do this hull's sidelights and stern light stay lit and drawn while her roof is open?</summary>
        public bool HullLightsStay(string hullId)
        {
            if (MountChoices != null)
                foreach (var choice in MountChoices)
                    if (choice.HullId == hullId) return choice.LiftWithRoof && choice.HullLightsStay;
            return false;
        }

        /// <summary>The kinds that can stand on the hull itself, clear of any roof: the two sidelights and the stern light.</summary>
        public static bool IsHullLight(HullLampKind kind) => IsSidelight(kind) || kind == HullLampKind.SternLight;

        /// <summary>The mount chosen for this hull's sidelights.</summary>
        public SidelightMount MountFor(string hullId)
        {
            if (MountChoices != null)
                for (int i = 0; i < MountChoices.Length; i++)
                    if (string.Equals(MountChoices[i].HullId, hullId, StringComparison.Ordinal))
                        return MountChoices[i].Mount;
            return DefaultMount;
        }

        /// <summary>One sidelight bolted flush: where its back touches the structure, which way that surface
        /// faces (outboard), and where its lens is. MEASURED against her mesh at bake, never typed.</summary>
        [Serializable]
        public struct FlushMount
        {
            public string HullId;
            public int Row;
            public SidelightMount Mount;
            [Tooltip("The point of the structure the housing's back is centred on, rig metres.")]
            public Vector3 SurfaceMetres;
            [Tooltip("The structure's outward normal there (unit, rig metres).")]
            public Vector3 NormalMetres;
            [Tooltip("The lens centre: the surface point plus the housing's back depth along the normal.")]
            public Vector3 LensMetres;
        }

        [Tooltip("Every sidelight bolted flush, as measured by the fitting bake.")]
        public FlushMount[] Mounts = Array.Empty<FlushMount>();

        /// <summary>The measured flush mount of this hull's lamp row, if it has one.</summary>
        public bool TryMount(string hullId, int row, out FlushMount mount)
        {
            if (Mounts != null)
                for (int i = 0; i < Mounts.Length; i++)
                    if (Mounts[i].Row == row && string.Equals(Mounts[i].HullId, hullId, StringComparison.Ordinal))
                    { mount = Mounts[i]; return true; }
            mount = default;
            return false;
        }

        /// <summary>Is this a sidelight (the lamps that take a flush mount)?</summary>
        public static bool IsSidelight(HullLampKind kind) =>
            kind == HullLampKind.PortSidelight || kind == HullLampKind.StarboardSidelight;

        /// <summary>The flush body for a sidelight kind.</summary>
        public bool TryFlushFor(HullLampKind kind, out FlushFitting fitting)
        {
            fitting = kind == HullLampKind.PortSidelight ? FlushPort
                    : kind == HullLampKind.StarboardSidelight ? FlushStarboard : default;
            return fitting.IsSet;
        }

        // ---- work lights: lamps that light her work, not her way ---------------------------------

        /// <summary>A lamp she carries to see by rather than to be seen by.</summary>
        public enum WorkLightKind
        {
            /// <summary>A flood under the after edge of her wheelhouse roof, aimed down at the working deck.</summary>
            DeckLight = 0,
            /// <summary>A small lantern on its own short post, standing on one of her thwarts (a dory's light).</summary>
            Lantern = 1,
            /// <summary>A flood head on its own pole, standing on her open working deck aft of her helm, lens aft:
            /// the deck light of a working boat with no roof to hang one under.</summary>
            PoleFlood = 2,
            /// <summary>Flood heads already modelled by the rig. Only their light is added.</summary>
            RigFlood = 3,
        }

        /// <summary>Which hulls carry which work light, and why (the owner's table; a re-bake keeps it).</summary>
        [Serializable]
        public struct WorkLightChoice
        {
            public string HullId;
            public WorkLightKind Kind;
            [TextArea(1, 3)] public string Reason;
            [Tooltip("How far this hull's work light reaches, metres: 0 = the glow look's own reach for its kind. " +
                     "A deck light hung high over a long working deck (an offshore hardtop) needs more to reach it.")]
            [Min(0f)] public float ReachMetres;
            [Tooltip("How strong this hull's work light is, against the night: 0 = the glow look's own strength for its kind. " +
                     "A dory's lantern stands two metres from the hand on her tiller and needs more to show him.")]
            [Min(0f)] public float Strength;
            [Tooltip("A pole flood only: where along her length its pole is looked for first (0 = her transom, 1 = her stem); " +
                     "the bake steps aft from there to the first clear spot on her deck. 0 = the set's own station. " +
                     "A lantern: the thwart nearest that far along her carries its post. 0 = her forward-most thwart.")]
            [Range(0f, 1f)] public float StationShare;
            [Tooltip("A boat with a drawn sail only: everything more than this far above the light's lens is cloth, which " +
                     "the light also shows through from behind. 0 = she carries no sail.")]
            [Min(0f)] public float ClothAboveMetres;
        }

        [Tooltip("Which hulls carry a work light, and why. Written once by the bake when empty; yours after that.")]
        public WorkLightChoice[] WorkLightChoices = Array.Empty<WorkLightChoice>();

        /// <summary>The reach this hull's work light of this kind is given in the table, metres; 0 when the
        /// table gives none (the glow look's own reach then).</summary>
        public float WorkReachFor(string hullId, WorkLightKind kind)
        {
            if (WorkLightChoices == null || hullId == null) return 0f;
            for (int i = 0; i < WorkLightChoices.Length; i++)
                if (WorkLightChoices[i].HullId == hullId && WorkLightChoices[i].Kind == kind)
                    return Mathf.Max(0f, WorkLightChoices[i].ReachMetres);
            return 0f;
        }

        /// <summary>The strength this hull's work light of this kind is given in the table; 0 when the table gives
        /// none (the glow look's own strength then).</summary>
        public float WorkStrengthFor(string hullId, WorkLightKind kind)
        {
            if (WorkLightChoices == null || hullId == null) return 0f;
            for (int i = 0; i < WorkLightChoices.Length; i++)
                if (WorkLightChoices[i].HullId == hullId && WorkLightChoices[i].Kind == kind)
                    return Mathf.Max(0f, WorkLightChoices[i].Strength);
            return 0f;
        }

        /// <summary>How far above this hull's work light of this kind her sail begins, metres; 0 when she carries none.</summary>
        public float WorkClothFor(string hullId, WorkLightKind kind)
        {
            if (WorkLightChoices == null || hullId == null) return 0f;
            for (int i = 0; i < WorkLightChoices.Length; i++)
                if (WorkLightChoices[i].HullId == hullId && WorkLightChoices[i].Kind == kind)
                    return Mathf.Max(0f, WorkLightChoices[i].ClothAboveMetres);
            return 0f;
        }

        /// <summary>Where one work light was measured onto her, rig metres.</summary>
        [Serializable]
        public struct WorkLight
        {
            public string HullId;
            public WorkLightKind Kind;
            [Tooltip("Where the fitting's back touches her (the roof's underside for a deck light; where a pole flood's pole is stepped on her deck).")]
            public Vector3 MountMetres;
            [Tooltip("The lens centre: where the light comes from.")]
            public Vector3 LensMetres;
        }

        [Tooltip("Measured by the bake from each hull's mesh: never typed.")]
        public WorkLight[] WorkLights = Array.Empty<WorkLight>();

        /// <summary>One hull's own size for one of her navigation lamps.</summary>
        [Serializable]
        public struct LampSize
        {
            public string HullId;
            public HullLampKind Kind;
            [Tooltip("Outer radius of her lamp's glow, metres. The lamp stays on its fitting; only the drawn glow changes.")]
            [Min(0f)] public float GlowRadiusMetres;
            [Tooltip("Radius of the bright middle, metres. Smaller than the glow.")]
            [Min(0f)] public float MiddleRadiusMetres;
        }

        [Tooltip("Hulls whose lamp is drawn at a size of its own. A hull or lamp with no row here takes the lamp look's " +
                 "size for its kind, like the rest of the fleet.")]
        public LampSize[] LampSizes = Array.Empty<LampSize>();

        /// <summary>This hull's own size for a lamp of this kind: x the glow's radius, y the bright middle's, metres;
        /// zero when the table gives none (the lamp look's own size then).</summary>
        public Vector2 LampSizeFor(string hullId, HullLampKind kind)
        {
            if (LampSizes == null || hullId == null) return Vector2.zero;
            for (int i = 0; i < LampSizes.Length; i++)
                if (LampSizes[i].HullId == hullId && LampSizes[i].Kind == kind)
                {
                    float glow = Mathf.Max(0f, LampSizes[i].GlowRadiusMetres);
                    return new Vector2(glow, Mathf.Clamp(LampSizes[i].MiddleRadiusMetres, 0f, glow));
                }
            return Vector2.zero;
        }

        [Tooltip("The deck light's fitting: lens facing down, its flat back on the roof's underside.")]
        public FlushFitting DeckLight;

        [Tooltip("The pole flood's fitting: its head on a short stub, the stub carried on down to her deck as its pole.")]
        public Fitting PoleFlood;

        [Tooltip("How high a pole flood's head stands above the deck its pole is stepped on, metres: over the heads of her crew.")]
        [Min(0.5f)] public float PoleFloodHeadMetres = 2.3f;

        [Tooltip("Where along her length a pole flood's pole is looked for first, when her row gives none (0 = her transom, " +
                 "1 = her stem): the bake steps aft from there to the first clear spot on her working deck.")]
        [Range(0f, 1f)] public float PoleFloodStationShare = 0.6f;

        [Tooltip("Which side of her house a pole flood stands at, when a house stands just forward of its step: +1 her " +
                 "starboard corner, -1 her port. The pole is stepped at that after corner so her door stays clear.")]
        [Range(-1, 1)] public int PoleFloodSide = 1;

        [Tooltip("How far in from her house's side wall the pole stands at that corner, metres: enough for the pole and " +
                 "its clamp, not so far that it crosses the door.")]
        [Min(0f)] public float PoleFloodCornerInsetMetres = 0.1f;

        /// <summary>Where this hull's pole flood is looked for first: her row's own station, else the set's.</summary>
        public float PoleStationFor(string hullId)
        {
            if (WorkLightChoices != null && hullId != null)
                for (int i = 0; i < WorkLightChoices.Length; i++)
                    if (WorkLightChoices[i].HullId == hullId && WorkLightChoices[i].Kind == WorkLightKind.PoleFlood
                        && WorkLightChoices[i].StationShare > 0f)
                        return Mathf.Clamp01(WorkLightChoices[i].StationShare);
            return Mathf.Clamp01(PoleFloodStationShare);
        }

        /// <summary>The fitting a work light of this kind burns in.</summary>
        public bool TryWorkFitting(WorkLightKind kind, out FlushFitting fitting)
        {
            if (kind == WorkLightKind.Lantern)
            {
                // The all-round lantern, its own short post under it: the post's foot is what stands on her.
                fitting = new FlushFitting { Mesh = Lantern.Mesh, BackMetres = Lantern.FootDepthMetres,
                                             BackHalfSizeMetres = new Vector2(Lantern.PostHalfWidthMetres, Lantern.PostHalfWidthMetres) };
                return fitting.IsSet;
            }
            if (kind == WorkLightKind.PoleFlood)
            {
                // The head on its stub; the stub's foot is where the pole the bake measures down to her deck begins.
                fitting = new FlushFitting { Mesh = PoleFlood.Mesh, BackMetres = PoleFlood.FootDepthMetres,
                                             BackHalfSizeMetres = new Vector2(PoleFlood.PostHalfWidthMetres, PoleFlood.PostHalfWidthMetres) };
                return fitting.IsSet;
            }
            fitting = kind == WorkLightKind.DeckLight ? DeckLight : default;
            return fitting.IsSet;
        }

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
