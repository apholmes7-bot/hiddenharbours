using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>One picture of a helm dash: a cell at its place, with one row per
    /// <see cref="HelmPieceState"/> down the sheet (rows past those are not drawn).</summary>
    [Serializable]
    public struct HelmDashPicture
    {
        [Tooltip("The sheet: one row per state (day, night, off, broken), top down. Drawn as an image, so " +
                 "Read/Write can stay off.")]
        public Texture2D Sheet;

        [Tooltip("Where the cell's top-left sits in the card, px, y down.")]
        public Vector2Int At;

        [Tooltip("One row's size, px.")]
        public Vector2Int Cell;

        /// <summary>Is there a picture to draw?</summary>
        public bool IsSet => Sheet != null && Cell.x > 0 && Cell.y > 0;
    }

    /// <summary>
    /// <b>One hull's own dash, as data</b> (rule 2): what stands at the bottom of the screen while she is
    /// steered. An outboard boat's is a CARD: her tiller, drawn at each lean about its clamp, with the gear
    /// lamps beside it and her stern behind it. A boat with a wheel has a STRIP: her panel across the whole
    /// width, with her own places either side of the wheel (<see cref="HelmDashStrip"/>).
    ///
    /// <para>One hull, one dash. The shipped ones live in <c>Data/Resources/Boats/HelmDashes</c> and are
    /// found by hull id through <see cref="HelmDashLibrary"/>, one at a time: a dash's pictures are large,
    /// so neither the hull nor her helm asset holds a reference to it. A hull with no dash keeps the shared
    /// strip or the shared tiller card.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Helm Dash", fileName = "HelmDash")]
    public sealed class HelmDashDef : ScriptableObject
    {
        /// <summary>The tiller art's part that leans: one frame per lean, each with its own pivot.</summary>
        public const string ArmPart = "arm";
        /// <summary>The tiller art's throttle steps: a run of stamps per lean, lowest first.</summary>
        public const string ThrottlePart = "throttle_seg";
        /// <summary>The tiller art's lamps that burn while the motor runs: one stamp per lean.</summary>
        public const string RunLampsPart = "run_lamps";
        /// <summary>The gear art's lamps: ahead, neutral, astern.</summary>
        public const string GearLampPart = "lit";
        /// <summary>The fuel tank art's needle: empty to full.</summary>
        public const string FuelNeedlePart = "needle";

        [Header("Identity")]
        [Tooltip("Stable id, helm_dash.snake_case (e.g. helm_dash.outboard_dory), the art record's own. Append-only.")]
        public string Id = "helm_dash.new";

        [Tooltip("The hulls that wear this dash. A hull appears in one dash only.")]
        public string[] HullIds = Array.Empty<string>();

        [Header("Tiller card (outboard boats)")]
        [Tooltip("The card's size in rig px, shown at the band's whole-number scale.")]
        public Vector2Int CardSize;

        [Tooltip("Where the tiller's clamp sits in the card, px, y down: every lean turns about it.")]
        public Vector2Int Clamp;

        [Tooltip("The tiller, drawn at each lean.")]
        public HelmPieceDef Tiller;

        [Tooltip("Her stern, behind the tiller (empty = the tiller alone).")]
        public HelmDashPicture Stern;

        [Tooltip("Her stern's trim, in her paint, over the stern (day and night rows alone).")]
        public HelmDashPicture SternTrim;

        [Tooltip("The gear lamps beside the tiller: the arm itself has no lit ahead or astern sign.")]
        public HelmPieceDef Gear;

        [Tooltip("Where the gear lamps' top-left sits in the card, px, y down.")]
        public Vector2Int GearAt;

        [Tooltip("The portable fuel tank on her floor, its needle at the litres she holds (empty = none drawn).")]
        public HelmPieceDef FuelTank;

        [Tooltip("Where the fuel tank's top-left sits in the card, px, y down.")]
        public Vector2Int FuelTankAt;

        [Header("Strip (boats with a wheel)")]
        [Tooltip("The strip, one version per group of sister hulls.")]
        public HelmDashStrip[] Strips = Array.Empty<HelmDashStrip>();

        [Tooltip("Her wheel (empty = the shared wheel).")]
        public HelmPieceDef Wheel;

        [Tooltip("Her panel past its own width: two cells across, the left one repeats to port of the panel " +
                 "and the right one to starboard. Cell = one of them.")]
        public HelmDashPicture Tile;

        [Tooltip("Her end caps, at the screen's edges: two cells across, port then starboard. Cell = one of them.")]
        public HelmDashPicture Caps;

        [Tooltip("Her plate sheet: one row per state, a strip's height each.")]
        public Texture2D PlateSheet;

        [Tooltip("Where each width of her plates lies in the plate sheet.")]
        public HelmDashPlate[] Plates = Array.Empty<HelmDashPlate>();

        /// <summary>The strip <paramref name="hullId"/> draws: the version that names her, else the one that
        /// names nobody; null when the dash has none for her, or that one has no panel.</summary>
        public HelmDashStrip StripFor(string hullId)
        {
            if (Strips == null) return null;
            HelmDashStrip any = null;
            for (int i = 0; i < Strips.Length; i++)
            {
                HelmDashStrip s = Strips[i];
                if (s == null) continue;
                if (s.Names(hullId)) return s.Panel.IsSet ? s : null;
                if (any == null && (s.HullIds == null || s.HullIds.Length == 0)) any = s;
            }
            return any != null && any.Panel.IsSet ? any : null;
        }

        /// <summary>Where the plate of <paramref name="width"/> px starts in the plate sheet; false when she
        /// has none that wide.</summary>
        public bool TryPlate(int width, bool blank, out int x)
        {
            x = 0;
            if (PlateSheet == null || Plates == null || width < 1) return false;
            for (int i = 0; i < Plates.Length; i++)
            {
                if (Plates[i].Width != width) continue;
                x = blank ? Plates[i].BlankX : Plates[i].SeatX;
                return true;
            }
            return false;
        }

        /// <summary>Does <paramref name="hullId"/> wear this dash?</summary>
        public bool Serves(string hullId)
        {
            if (HullIds == null || string.IsNullOrEmpty(hullId)) return false;
            for (int i = 0; i < HullIds.Length; i++)
                if (string.Equals(HullIds[i], hullId, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>
        /// Can the tiller card be drawn from this dash? It needs a size, and a tiller whose arm has a sheet
        /// and a pivot for every lean. False = the hull keeps the shared tiller card, never an empty one.
        /// </summary>
        public bool HasTillerCard
        {
            get
            {
                if (CardSize.x < 1 || CardSize.y < 1 || Tiller == null) return false;
                int arm = Tiller.PartIndex(ArmPart);
                if (arm < 0) return false;
                HelmPiecePart p = Tiller.Parts[arm];
                return p.Sheet != null && p.Frames > 1 && p.PivotEach != null && p.PivotEach.Length == p.Frames;
            }
        }
    }
}