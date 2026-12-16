using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>One tree species of tree rig pass 6</b> (<c>docs/art/rigs/treeIsoRig6.js</c>): its states and year,
    /// its growth stages with their sprite cells, and its peak colours. One asset per species under
    /// <c>Data/Trees6/</c>, id <c>tree.snake_case</c> (rule 2), written from the rig's gameplay sidecar
    /// (<c>docs/art/rigs/gameplay/trees/treeIsoRig6.&lt;Key&gt;.gameplay.json</c>) by
    /// <c>tools/tree-pass-6/defs.mjs</c>; <c>TreePass6IntakeTests</c> holds the two equal.
    ///
    /// <para>Nothing in the game reads these yet: the pass-4 kit (<c>Art/Foliage/Trees/</c>) is still what the
    /// scenes draw. The sheets these rows describe are baked into <c>Art/Foliage/Trees6/</c> in the editor.</para>
    ///
    /// <para>Snow is not a state. It is weather: the existing cover number against each sheet's snow channel,
    /// on any shape. A laden tree keeps <see cref="SnowWindShare"/> of its state's sway at full cover.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Art/Tree Species (pass 6)", fileName = "TreeSpecies")]
    public sealed class TreeSpeciesDef : ScriptableObject
    {
        [Tooltip("Stable id, `tree.snake_case` (tree.red_maple). Append-only.")]
        public string Id;

        [Tooltip("The rig's species key and every sheet's prefix (RedMaple). Matches the sun-caster `tree` class.")]
        public string SpeciesKey;

        public string DisplayName;
        public string Latin;

        [Tooltip("The rig's crown form (cone, round, vase, ...).")]
        public string Form;

        public bool Evergreen;

        [Header("True size of a full-grown tree (the bake draws 0.6 of it)")]
        [Min(0f)] public float TrueHeightM;
        [Min(0f)] public float TrueCrownM;
        [Min(0f)] public float TrueDbhM;

        [Header("Sheets")]
        [Tooltip("Variant columns in every rest sheet.")]
        [Min(1)] public int Variants = 4;

        [Tooltip("The shapes baked for this species: full, thin, fall, bare. An evergreen has full only.")]
        public string[] Shapes = Array.Empty<string>();

        [Tooltip("The ramp table's rows, top to bottom: one per state, then each extra peak colour (`peak/2`).")]
        public string[] RampRows = Array.Empty<string>();

        public TreeStageRow[] Stages = Array.Empty<TreeStageRow>();

        [Header("The year")]
        public TreeStateRow[] States = Array.Empty<TreeStateRow>();

        [Tooltip("The year table, in day order. The first row is on day 0.")]
        public TreeYearRow[] Year = Array.Empty<TreeYearRow>();

        [Tooltip("Days in the year the table is written in (four 28-day seasons).")]
        [Min(1)] public int YearDays = 112;

        [Tooltip("Days a colour turn inside one shape takes, ending on the next state's first day.")]
        [Min(0f)] public float TurnDays;

        [Tooltip("Days a hillside of this species spreads its year over (each tree by its own number).")]
        [Min(0f)] public float StaggerDays;

        [Header("Peak colour per tree")]
        [Tooltip("How many peak colours the species has: 1, or 3 for the maple, birch, oak and aspen.")]
        [Min(1)] public int PeakVariants = 1;

        [Tooltip("The pick: variant = floor(frac(u x this) x PeakVariants), u the tree's own number.")]
        public double PeakPickMultiplier = 4.618;

        [Header("Wind")]
        [Tooltip("The share of its state's sway a tree keeps at full snow cover.")]
        [Range(0f, 1f)] public float SnowWindShare = 0.5f;

        [Header("Light")]
        [Tooltip("Pale bark (birch, aspen): bark and twigs go one band darker while snow lies, so they read against it.")]
        public bool PaleBark;

        [Tooltip("A broadleaf (maple, oak, birch, aspen): a night lamp may reach its mature crown one step (the owner's ruling " +
                 "of 12-08 for the stepped light). Written from the rig by tools/tree-pass-6/defs.mjs.")]
        public bool Broadleaf;

        [Header("Provenance")]
        [Tooltip("SHA-256 of the rig source (LF line endings) the sidecar was written from.")]
        public string RigSha256;

        [Tooltip("The ramp table's columns, four tones each, when the species has more than the six every tree has " +
                 "(none, folA, folB, bark, twig, snow): the apple adds `fruit`. Empty means the six. Written from the " +
                 "sidecar's RAMPS.materials by tools/tree-pass-6/defs.mjs.")]
        public string[] RampMaterials = Array.Empty<string>();

        /// <summary>The six ramp columns every species has, in the rig's order (TreeRig6.MAT_KEYS).</summary>
        public static readonly string[] DefaultRampMaterials = { "none", "folA", "folB", "bark", "twig", "snow" };

        /// <summary>This species' ramp columns: <see cref="RampMaterials"/>, or the six.</summary>
        public string[] RampColumns => RampMaterials != null && RampMaterials.Length > 0 ? RampMaterials : DefaultRampMaterials;

        /// <summary>What a tree with number <paramref name="u"/> is on <paramref name="day"/>.</summary>
        public TreeSeasonSample SeasonAt(double day, double u, int gameYearDays = 0) =>
            TreeSeasonMath.At(Year, States, TurnDays, StaggerDays, YearDays, day, u, gameYearDays);

        /// <summary>The peak colour a tree with number <paramref name="u"/> wears.</summary>
        public int PeakVariant(double u) => TreeSeasonMath.PeakVariant(PeakVariants, PeakPickMultiplier, u);

        /// <summary>The stage row for <paramref name="stage"/> (sapling, young, pole, mature), or null.</summary>
        public TreeStageRow Stage(string stage)
        {
            foreach (var s in Stages)
                if (s != null && string.Equals(s.Stage, stage, StringComparison.Ordinal)) return s;
            return null;
        }
    }

    /// <summary>One growth stage of a species: its size and the sprite cell the bake gives it.</summary>
    [Serializable]
    public sealed class TreeStageRow
    {
        [Tooltip("sapling, young, pole or mature.")]
        public string Stage;

        [Tooltip("The stage's share of a full-grown tree.")]
        public float Size;

        public float SceneHeightM;
        public float TrueHeightM;

        [Header("Sprite (pixels, rest sheet of Variants columns x 1 row)")]
        public int CellW;
        public int CellH;

        [Tooltip("The trunk-foot column and row, from the cell's top-left. It is the sprite pivot.")]
        public int PivotX;
        public int PivotY;

        public int PadBelowPx;
        public int WindPadPx;

        [Tooltip("(CellH - PivotY) / CellH: the trunk foot's height in the cell, from the bottom.")]
        public float TrunkAnchor;

        public int RestSheetW;
        public int RestSheetH;

        [Header("Trunk (metres, scene)")]
        public float TrunkRadiusM;
        public float TrunkFootRadiusM;

        [Tooltip("The crown per shape: its height band and whether a walker passes under it.")]
        public TreeCanopyRow[] Canopy = Array.Empty<TreeCanopyRow>();
    }

    /// <summary>A stage's crown in one shape (metres, scene, from the trunk foot).</summary>
    [Serializable]
    public sealed class TreeCanopyRow
    {
        public string Shape;
        public bool Foliage;

        [Tooltip("Plan rectangle: west, east, north, south edge, metres from the trunk foot.")]
        public float PlanWestM, PlanEastM, PlanNorthM, PlanSouthM;

        public float BaseM;
        public float TopM;
        public bool WalkUnder;
    }
}
