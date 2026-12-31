using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>What a laid picture shows inside a container, for the items whose picture changes with
    /// what they hold (the bucket). Values are <b>append-only</b>.</summary>
    public enum LaidToolContents
    {
        /// <summary>The picture is the same whatever the item holds (a tool, the fuel can).</summary>
        Any = 0,
        /// <summary>Shown only while the container holds nothing.</summary>
        Empty = 1,
        /// <summary>Shown only while the container holds shellfish (clams spilling from the mouth).</summary>
        Shellfish = 2,
    }

    /// <summary>
    /// <b>ONE HAND TOOL LYING FLAT</b>, at the eight compass bearings: the picture a carried item takes when
    /// the player sets it down on the ground or a boat's deck. Cell <c>d</c> shows the tool's working end
    /// (a shovel's blade, a rod's tip, a bucket's mouth, a can's handles) pointing at compass bearing
    /// <c>45 × d</c>, clockwise from north (up the screen), from the tools art draft.
    ///
    /// <para><b>Found by the item it shows.</b> One asset per sheet in <c>Resources/LaidTools</c>, matched to
    /// a carried thing by its kind id (<see cref="ICarriable.DefId"/>) and, for a container, by what it holds.
    /// So an item gets a laid look by adding an asset: no scene, prefab or carriable field is edited, and an
    /// item with no asset (or a missing cell) keeps the look it has today.</para>
    ///
    /// <para>Presentation only: it moves no collider and changes no sorting rule.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Art/Laid Tool", fileName = "LaidTool")]
    public class LaidToolDef : ScriptableObject
    {
        /// <summary>Every laid-tool id starts with this.</summary>
        public const string IdPrefix = "laidtool.";

        /// <summary>The Resources folder the laid tools are loaded from.</summary>
        public const string ResourcesFolder = "LaidTools";

        [Header("Identity")]
        [Tooltip("Stable id, append-only (laidtool.snake_case).")]
        public string Id = "laidtool.example";

        [Tooltip("The kind id of the carried thing this picture shows (its ICarriable.DefId): tool.shovel, " +
                 "tool.rod, container.bucket, fuelstore.gas_jerry_s20.")]
        public string ForItem = "";

        [Tooltip("For a container: shown only while it holds this. Any for a tool or a can.")]
        public LaidToolContents Contents = LaidToolContents.Any;

        [Header("The picture")]
        [Tooltip("The eight cells, d0..d7 = the working end at compass bearing 0, 45 .. 315, clockwise from " +
                 "north. Pivot at the middle of the tool. A missing cell keeps today's look for that bearing.")]
        public Sprite[] Facings = new Sprite[LaidFlatMath.Facings];

        [Tooltip("The bearing it lies at in the world before anyone has moved it (compass degrees, 0 = up the screen, " +
                 "clockwise). Below 0 = it starts in its standing picture. What he sets down lies the way he faced.")]
        public float StartBearing = -1f;

        [TextArea] public string Why = "";

        /// <summary>The sprite for one cell, or null when it is missing or out of range.</summary>
        public Sprite SpriteAt(int cell)
            => Facings != null && cell >= 0 && cell < Facings.Length ? Facings[cell] : null;

        // ---- the lookup by item --------------------------------------------------------------------------

        static LaidToolDef[] _all;

        /// <summary>
        /// The laid picture for a kind of item holding <paramref name="contents"/>, or null when there is none.
        /// An asset for <see cref="LaidToolContents.Any"/> answers every contents. Loaded once and cached; the
        /// lookup itself is a scan of a handful of assets and allocates nothing.
        /// </summary>
        public static LaidToolDef Find(string itemId, LaidToolContents contents)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            LaidToolDef[] all = _all;
            if (all == null)
            {
                // Published once from a local: loading an asset runs its OnValidate in the editor, which clears
                // the cache, so filling the static in place could null it under the loop.
                all = Resources.LoadAll<LaidToolDef>(ResourcesFolder);
                _all = all;
            }
            return LaidFlatMath.Pick(all, itemId, contents);
        }

        /// <summary>Forget the cache (a test, or an edit to the assets).</summary>
        public static void ClearCache() => _all = null;

        private void OnValidate() => ClearCache();
    }

    /// <summary>
    /// <b>The laid-flat rules as pure maths</b>: which of the eight cells a compass heading draws, which asset
    /// answers an item and its contents, and what a bucket's contents read as. Scene-free and allocation-free.
    /// </summary>
    public static class LaidFlatMath
    {
        /// <summary>How many bearings the laid pictures are drawn at.</summary>
        public const int Facings = 8;

        /// <summary>The bearing of cell 0 (north, up the screen); the cells run clockwise.</summary>
        public const float ZeroHeadingDegrees = 0f;

        /// <summary>The bucket's catch group that has a laid picture (the bucket rig's shell group).</summary>
        public const string ShellGroup = "shell";

        /// <summary>The nearest of the eight cells to a compass heading (0 = N, clockwise). The shared iso
        /// rule, so a cell edge resolves the same way as every other baked turntable.</summary>
        public static int Cell(float compassDegrees)
            => IsoFacing.HeadingToFacingIndex(compassDegrees, Facings, ZeroHeadingDegrees, false);

        /// <summary>The first asset for <paramref name="itemId"/> whose contents match exactly, else the first
        /// for it marked <see cref="LaidToolContents.Any"/>, else null. Null-safe on every input.</summary>
        public static LaidToolDef Pick(LaidToolDef[] all, string itemId, LaidToolContents contents)
        {
            if (all == null || string.IsNullOrEmpty(itemId)) return null;
            LaidToolDef any = null;
            for (int i = 0; i < all.Length; i++)
            {
                LaidToolDef d = all[i];
                if (d == null || !string.Equals(d.ForItem, itemId, System.StringComparison.Ordinal)) continue;
                if (d.Contents == contents) return d;
                if (d.Contents == LaidToolContents.Any && any == null) any = d;
            }
            return any;
        }

        /// <summary>What a bucket's contents read as for its laid picture: empty when it holds nothing,
        /// shellfish when its catch group is the shell group. False for anything else (fish, crustaceans):
        /// there is no laid picture of those, and the bucket keeps today's look.</summary>
        public static bool BucketContents(bool empty, string group, out LaidToolContents contents)
        {
            if (empty) { contents = LaidToolContents.Empty; return true; }
            if (string.Equals(group, ShellGroup, System.StringComparison.Ordinal))
            {
                contents = LaidToolContents.Shellfish;
                return true;
            }
            contents = LaidToolContents.Any;
            return false;
        }

        /// <summary>The laid sprite for an item, its contents and a heading, or null (keep today's look).</summary>
        public static Sprite SpriteFor(LaidToolDef[] all, string itemId, LaidToolContents contents,
                                       float compassDegrees)
        {
            LaidToolDef def = Pick(all, itemId, contents);
            return def != null ? def.SpriteAt(Cell(compassDegrees)) : null;
        }
    }

    /// <summary>
    /// <b>A renderer's laid picture, and the held picture it replaced</b> — for an item whose sprite nobody
    /// else writes (a tool). Remembers the sprite it covered the first time it lays the item down and gives it
    /// back on <see cref="Restore"/>; writes the renderer only when the cell or the asset changes, so a deck
    /// host calling it every frame costs a compare (rule 7).
    /// </summary>
    public sealed class LaidFlatSprite
    {
        private Sprite _held;
        private LaidToolDef _def;
        private int _cell = -1;

        /// <summary>True while the laid picture is drawn.</summary>
        public bool IsLaid { get; private set; }

        /// <summary>The cell drawn, or -1 while not laid.</summary>
        public int Cell => IsLaid ? _cell : -1;

        /// <summary>
        /// Draw <paramref name="def"/> at the cell nearest <paramref name="compassDegrees"/>. False, with the
        /// held picture given back, when there is no asset or no sprite for that cell: the item keeps today's
        /// look rather than drawing nothing.
        /// </summary>
        public bool Show(SpriteRenderer renderer, LaidToolDef def, float compassDegrees)
        {
            if (renderer == null) return false;
            int cell = LaidFlatMath.Cell(compassDegrees);
            Sprite sprite = def != null ? def.SpriteAt(cell) : null;
            if (sprite == null)
            {
                Restore(renderer);
                return false;
            }
            if (!IsLaid)
            {
                _held = renderer.sprite;
                IsLaid = true;
            }
            if (cell != _cell || !ReferenceEquals(def, _def) || renderer.sprite != sprite)
            {
                renderer.sprite = sprite;
                _cell = cell;
                _def = def;
            }
            return true;
        }

        /// <summary>Give the held picture back (the item is lifted, or has no laid picture).</summary>
        public void Restore(SpriteRenderer renderer)
        {
            if (!IsLaid) return;
            if (renderer != null) renderer.sprite = _held;
            IsLaid = false;
            _held = null;
            _def = null;
            _cell = -1;
        }
    }
}
