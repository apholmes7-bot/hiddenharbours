using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// What one piece of a helm band is (H2's greybox band, the owner's 2026-09-24 ruling). Lives in
    /// Core because the band's layout is data (<see cref="HelmBandLayoutDef"/>) that the Boats module's
    /// helm assets point at and the UI module draws. <b>Append-only:</b> the values are serialized in
    /// the layout assets, so never renumber or reuse one.
    /// </summary>
    public enum HelmBandPieceKind
    {
        Cap = 0,            // an end cap, at the screen's edge
        Switches = 1,       // the dash's switch panel, cut from the chrome (ANCH is live)
        Tach = 2,           // the rpm gauge, cut from the chrome
        SounderPlate = 3,   // the sounder's or the finder's housing (the pilot bands add the depth)
        RadarPlate = 4,     // the radar's housing
        Wheel = 5,          // the grabbable wheel, its top half, hub on the band's bottom edge
        Compass = 6,        // the fitted compass, or a blank plate
        GpsPlate = 7,       // the chartplotter's housing
        Fuel = 8,           // the fuel gauge, cut from the chrome
        Drive = 9,          // the lever through its window, and the gear letter
        WindDial = 10,      // the apparent wind's angle off the bow (IHelmInstruments.TryReadWind)
        WindSpeed = 11,     // the apparent wind's speed, knots
        SpeedLog = 12,      // the hull's speed over the ground, knots
    }

    /// <summary>
    /// How a band's dial instruments turn a reading into one of their baked frames. Frame counts and
    /// full scales are the art's, so they are data: an angle dial's frames step evenly round the full
    /// circle (72 frames = 5 degrees each), a speed dial's frames step evenly from zero to its full
    /// scale (41 frames over 0..full).
    /// </summary>
    [Serializable]
    public struct HelmBandDialSpec
    {
        [Tooltip("Frames round the wind dial's full circle, frame 0 = wind dead ahead, clockwise.")]
        [Min(1)] public int WindDialFrames;

        [Tooltip("Frames round the compass dial's full circle, frame 0 = north, clockwise.")]
        [Min(1)] public int CompassFrames;

        [Tooltip("Frames of the wind-speed dial, frame 0 = calm, the last = WindSpeedFullScaleKn.")]
        [Min(2)] public int WindSpeedFrames;

        [Tooltip("The wind speed, knots, the wind-speed dial's last frame shows (and anything above).")]
        [Min(0.1f)] public float WindSpeedFullScaleKn;

        [Tooltip("Frames of the speed log, frame 0 = stopped, the last = SpeedLogFullScaleKn.")]
        [Min(2)] public int SpeedLogFrames;

        [Tooltip("The speed over the ground, knots, the speed log's last frame shows (and anything above).")]
        [Min(0.1f)] public float SpeedLogFullScaleKn;

        [Tooltip("The fuel gauge's low-fuel lamp lights below this tank fraction (the dash rigs' telltale).")]
        [Range(0f, 1f)] public float LowFuel01;

        /// <summary>The stock dials: 72-frame wind and compass dials, 41-frame speed dials. The two full
        /// scales are placeholders until the instrument art is imported and are tuned in the layout.</summary>
        public static HelmBandDialSpec Default => new HelmBandDialSpec
        {
            WindDialFrames = 72,
            CompassFrames = 72,
            WindSpeedFrames = 41,
            WindSpeedFullScaleKn = 40f,
            SpeedLogFrames = 41,
            SpeedLogFullScaleKn = 20f,
            LowFuel01 = 0.13f,
        };
    }

    /// <summary>One slot of a band side: which piece, how wide it is in rig px (every piece is the
    /// band's full height), and, optionally, the imported art that draws it.</summary>
    [Serializable]
    public struct HelmBandSlot
    {
        [Tooltip("Which piece sits in this slot.")]
        public HelmBandPieceKind Kind;

        [Tooltip("The slot's width in rig px, unscaled. The band shows it at its whole-number scale.")]
        [Min(1)] public int Width;

        [Tooltip("The imported piece art that draws this slot (empty = the rig-drawn piece). For the " +
                 "drive slot this is the gear lamps' column, right of the lever window.")]
        public HelmPieceDef Art;

        /// <summary>The drive place's own lever (null = the lever the rig draws). A hull's own strip sets it
        /// in memory; the shared layouts have none.</summary>
        [NonSerialized] public HelmPieceDef Lever;

        public HelmBandSlot(HelmBandPieceKind kind, int width) : this(kind, width, null) { }

        public HelmBandSlot(HelmBandPieceKind kind, int width, HelmPieceDef art)
        {
            Kind = kind;
            Width = width;
            Art = art;
            Lever = null;
        }
    }

    /// <summary>
    /// <b>A helm band's layout, as data</b> (rule 2, ADR 0003): which pieces sit left and right of the
    /// wheel, in order, and how wide each slot is. The wheel itself is not listed: it is always the
    /// band's centre piece, at the wheel rig's own width. The end caps ARE listed, as the first slot of
    /// <see cref="LeftOfWheel"/> and the last of <see cref="RightOfWheel"/>, so a band with no caps is
    /// expressible.
    ///
    /// <para>A helm console (<c>HelmConsoleDef.BandLayout</c>) points at one of these, and the effective
    /// fit carries it to the UI (<see cref="HelmFit.BandLayout"/>). A fit that names none falls back to
    /// the shipped layout whose <see cref="DefaultForRigs"/> lists the fit's rig
    /// (<see cref="ShippedFor"/>), which is also how a rig-only caller (a test, an editor proof) finds
    /// its band.</para>
    ///
    /// <para>Where the three chrome pieces (switches, tach, fuel) are cut from the dash is the dash
    /// rig's own geometry, not the layout's: the UI derives the cut from the rig and the slot's width,
    /// so widening a gauge's slot keeps it centred on the gauge.</para>
    ///
    /// <para>Create via Assets &gt; Create &gt; Hidden Harbours &gt; Helm Band Layout; the shipped ones
    /// live in <c>Data/Resources/Boats/HelmBands</c>.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Helm Band Layout", fileName = "HelmBand")]
    public sealed class HelmBandLayoutDef : ScriptableObject
    {
        /// <summary>The Resources folder the shipped layouts load from.</summary>
        public const string ResourcesFolder = "Boats/HelmBands";

        [Header("Identity")]
        [Tooltip("Stable id, helm_band.snake_case (e.g. helm_band.skiff). Append-only & stable (rule 2).")]
        public string Id = "helm_band.new";

        [Header("Fallback")]
        [Tooltip("The console rigs this layout is the default band for, when a helm names no layout of " +
                 "its own. Each rig should appear in at most one shipped layout.")]
        public ConsoleRigKind[] DefaultForRigs = Array.Empty<ConsoleRigKind>();

        [Header("Pieces")]
        [Tooltip("The pieces left of the wheel, listed LEFT TO RIGHT: the left end cap first, the piece " +
                 "that touches the wheel last.")]
        public HelmBandSlot[] LeftOfWheel = Array.Empty<HelmBandSlot>();

        [Tooltip("The pieces right of the wheel, listed LEFT TO RIGHT: the piece that touches the wheel " +
                 "first, the right end cap last.")]
        public HelmBandSlot[] RightOfWheel = Array.Empty<HelmBandSlot>();

        [Tooltip("The imported art that draws the wheel (the centre piece, never listed); empty = the " +
                 "rig-drawn wheel.")]
        public HelmPieceDef WheelArt;

        [Header("Switch bank")]
        [Tooltip("What each socket of the switch art holds, in the art's socket order, by the art's own " +
                 "names (anchor, spot, nav, inst, deck, cabin, bilge, horn, wipe, vhf, hauler, glow; cap = a " +
                 "blank cap). Read only when the switches slot names its art. Only the anchor is live; every " +
                 "other rocker is drawn off, as the dash crop drew it.")]
        public string[] SwitchBank = Array.Empty<string>();

        [Header("Dials")]
        [Tooltip("How this band's dial pieces (wind dial, wind speed, speed log) map a reading to a frame. " +
                 "Read only when the band carries such a piece.")]
        public HelmBandDialSpec Dials = HelmBandDialSpec.Default;

        /// <summary>Leave an empty mount clear, because what stands behind the strip shows its blank plate.
        /// Set only on a layout made in memory from a hull's own dash; never authored.</summary>
        [NonSerialized] public bool ClearEmptyMounts;

        /// <summary>Does this layout name <paramref name="rig"/> as one it is the default band for?</summary>
        public bool IsDefaultFor(ConsoleRigKind rig)
        {
            if (DefaultForRigs == null) return false;
            for (int i = 0; i < DefaultForRigs.Length; i++)
                if (DefaultForRigs[i] == rig) return true;
            return false;
        }

        /// <summary>The sum of one side's slot widths (rig px), its end cap included.</summary>
        public static int SideWidth(HelmBandSlot[] side)
        {
            if (side == null) return 0;
            int w = 0;
            for (int i = 0; i < side.Length; i++) w += side[i].Width;
            return w;
        }

        // ---- the loaded layouts ----------------------------------------------------------------------

        private static readonly List<HelmBandLayoutDef> s_loaded = new List<HelmBandLayoutDef>();

        /// <summary>Every layout in memory now, made ones included. Loads nothing: for telling which art a
        /// shared strip holds.</summary>
        public static IReadOnlyList<HelmBandLayoutDef> Loaded => s_loaded;

        private void OnEnable()
        {
            Delist(this);
            s_loaded.Add(this);
        }

        private void OnDisable() => Delist(this);

        // Told apart by reference, never by Contains or Remove. The engine can drop a layout without a word
        // to it, and its dead entry then equals the same asset loaded again and would keep that one out.
        private static void Delist(HelmBandLayoutDef layout)
        {
            for (int i = s_loaded.Count - 1; i >= 0; i--)
                if (ReferenceEquals(s_loaded[i], layout) || s_loaded[i] == null) s_loaded.RemoveAt(i);
        }

        // ---- the shipped layouts ---------------------------------------------------------------------

        private static HelmBandLayoutDef[] s_shipped;

        /// <summary>Every shipped layout, loaded once from Resources and ordered by id so the
        /// rig fallback never depends on load order.</summary>
        public static HelmBandLayoutDef[] Shipped
        {
            get
            {
                if (s_shipped == null)
                {
                    HelmBandLayoutDef[] found = Resources.LoadAll<HelmBandLayoutDef>(ResourcesFolder)
                                                ?? Array.Empty<HelmBandLayoutDef>();
                    Array.Sort(found, (a, b) => string.CompareOrdinal(a != null ? a.Id : null, b != null ? b.Id : null));
                    s_shipped = found;
                }
                return s_shipped;
            }
        }

        /// <summary>The shipped layout that is the default band for <paramref name="rig"/>, or null when
        /// none is (and always for <see cref="ConsoleRigKind.None"/>).</summary>
        public static HelmBandLayoutDef ShippedFor(ConsoleRigKind rig)
        {
            if (rig == ConsoleRigKind.None) return null;
            HelmBandLayoutDef[] all = Shipped;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].IsDefaultFor(rig)) return all[i];
            return null;
        }

        /// <summary>Forget the loaded layouts (domain reload off, or a test that adds one).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetShipped() => s_shipped = null;
    }
}
