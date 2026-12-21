using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>One pass-6 tree as it is drawn today.</b> It holds the tree's species, its variant and the sheets of each
    /// shape it can wear, and when <see cref="TreeSeasonBridge"/> says what day it is, it swaps to that day's
    /// shape and tells <c>HiddenHarbours/TreeStepped</c> which ramp rows to colour from and how far the turn
    /// has gone. Everything is per renderer, in one shared <see cref="MaterialPropertyBlock"/>: one material
    /// serves every species, as with pass 4.
    ///
    /// <para><b>No Update, nothing saved.</b> The look is recomputed from <c>(worldSeed, gameTime, placement)</c>
    /// once a day and when the tree comes into a scene. Applying allocates nothing: the block is static, the
    /// shape lookup is a loop over at most four rows, and only a shape change touches the sprite (a swap that
    /// <see cref="SpriteShadow"/> follows through its sprite-change callback, so the shadow is the new shape).</para>
    ///
    /// <para>Made by <c>TreeKit6Plant</c> (docs/art/tree-pass-6-intake.md). One stands in a scene today: the old
    /// apple in the St Peters tavern street; the replant of the island's woods is still to come.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TreeStateRenderer : MonoBehaviour
    {
        /// <summary>The sheets of one shape, for this tree's variant.</summary>
        [Serializable]
        public sealed class ShapeSheets
        {
            [Tooltip("full, thin, fall or bare.")]
            public string Shape;
            [Tooltip("This variant's cell of the shape's colour sheet: the sprite drawn and the shadow's caster.")]
            public Sprite Sprite;
            public Texture2D Form;
            public Texture2D Normal;
            [Tooltip("This variant's cell of the shape's shadow caster (the coverage in blocks): the sun shadow traces it, not the colour sheet, so a twig casts no one-pixel sliver. Empty traces the colour sheet.")]
            public Sprite Shadow;
            [Tooltip("The lowest leaf mass's centre height in true metres (form G / 8) in this variant: the lamp's high-crown test.")]
            [Min(0f)] public float LowestMassTrueM;
        }

        // ---- the shader's per-renderer rows (HiddenHarboursTreeStepped.shader) ----------------------------------
        public const string SteppedProperty = "_TreeStepped";
        public const string FormProperty = "_TreeFormTex";
        public const string NormalProperty = "_TreeNormalTex";
        public const string RampsProperty = "_TreeRampTex";
        /// <summary>x from row, y to row (counted from the ramp table's top), z turn 0..1, w the table's row count.</summary>
        public const string RampProperty = "_TreeRamp";
        /// <summary>x pale bark 0/1, y the state's wind share, z the share kept under full snow, w lowest mass (true m).</summary>
        public const string SheetProperty = "_TreeSheet";
        /// <summary>The sheet's size in texels (xy): the sprite's uv times this is the texel every sheet is read at. z is 1 for a
        /// broadleaf species, whose crown a night lamp may reach one step (owner ruling 12-08); w the tree's number.</summary>
        public const string SizeProperty = "_TreeSize";
        /// <summary>The drawn cell on its sheet in texels (x min, y min, x max, y max): the wind never reads past it
        /// into a neighbouring variant.</summary>
        public const string CellProperty = "_TreeCell";
        public const string AnchorProperty = "_TrunkAnchor";
        public const string RootProperty = "_SpriteRootWS";

        private static readonly int SteppedId = Shader.PropertyToID(SteppedProperty);
        private static readonly int FormId = Shader.PropertyToID(FormProperty);
        private static readonly int NormalId = Shader.PropertyToID(NormalProperty);
        private static readonly int RampsId = Shader.PropertyToID(RampsProperty);
        private static readonly int RampId = Shader.PropertyToID(RampProperty);
        private static readonly int SheetId = Shader.PropertyToID(SheetProperty);
        private static readonly int SizeId = Shader.PropertyToID(SizeProperty);
        private static readonly int CellId = Shader.PropertyToID(CellProperty);
        private static readonly int AnchorId = Shader.PropertyToID(AnchorProperty);
        private static readonly int RootId = Shader.PropertyToID(RootProperty);

        private static MaterialPropertyBlock s_block;

        [Tooltip("The species Def (Data/Trees6).")]
        public TreeSpeciesDef Species;
        [Tooltip("The growth stage these sheets are; only mature is baked for now.")]
        public string Stage = "mature";
        [Tooltip("Which of the species' four variants this tree is (0-3).")]
        [Min(0)] public int Variant;
        [Tooltip("The species' ramp table (<Key>_ramps.png).")]
        public Texture2D Ramps;
        public ShapeSheets[] Shapes = Array.Empty<ShapeSheets>();
        [Tooltip("A stable placement id written by the replant step; empty uses the foot's position in whole pixels.")]
        public string PlacementId;

        private SpriteRenderer _renderer;
        private SpriteShadow _shadow;
        private string _placementKey;
        private bool _hasLook;
        private TreeSeasonClock.TreeLook _look;

        /// <summary>The last look applied (for plates and tests).</summary>
        public TreeSeasonClock.TreeLook Look => _look;
        public bool HasLook => _hasLook;

        private void OnEnable()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _placementKey = null;
            TreeSeasonBridge.Register(this);
        }

        private void OnDisable() => TreeSeasonBridge.Unregister(this);

        /// <summary>The key this tree's number hashes: <see cref="PlacementId"/>, or where its foot stands.</summary>
        public string PlacementKey
        {
            get
            {
                if (!string.IsNullOrEmpty(PlacementId)) return PlacementId;
                if (_placementKey == null)
                {
                    Vector3 p = transform.position;
                    _placementKey = TreeSeasonClock.PlacementKey(p.x, p.y);
                }
                return _placementKey;
            }
        }

        /// <summary>The sheets of a shape, or null when this tree has none for it.</summary>
        public ShapeSheets SheetsFor(string shape)
        {
            if (Shapes == null) return null;
            for (int i = 0; i < Shapes.Length; i++)
                if (Shapes[i] != null && string.Equals(Shapes[i].Shape, shape, StringComparison.Ordinal)) return Shapes[i];
            return null;
        }

        /// <summary>
        /// Draw this tree as it is on <paramref name="dayOfYear"/> of a <paramref name="gameYearDays"/> year, its
        /// number from <paramref name="worldSeed"/>. Returns false (and changes nothing) when the species, the stage
        /// or the day's shape is missing: a tree with no sheets for a shape keeps the look it had.
        /// </summary>
        public bool Apply(int worldSeed, double dayOfYear, int gameYearDays)
        {
            if (Species == null) return false;
            double u = TreeSeasonClock.TreeNumber(worldSeed, PlacementKey);
            TreeSeasonClock.TreeLook look = TreeSeasonClock.LookAt(Species, dayOfYear, u, gameYearDays);
            ShapeSheets sheets = SheetsFor(look.Shape);
            TreeStageRow stage = Species.Stage(Stage);
            if (sheets == null || sheets.Sprite == null || stage == null || look.FromRow < 0 || look.ToRow < 0)
                return false;

            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_shadow == null) _shadow = GetComponent<SpriteShadow>();
            Draw(_renderer, _shadow, sheets, Species, Ramps, stage, look, u);
            _look = look;
            _hasLook = true;
            return true;
        }

        internal static void Draw(SpriteRenderer _renderer, SpriteShadow _shadow, ShapeSheets sheets,
            TreeSpeciesDef Species, Texture2D Ramps, TreeStageRow stage, TreeSeasonClock.TreeLook look, double u)
        {
            if (_renderer.sprite != sheets.Sprite) _renderer.sprite = sheets.Sprite;

            s_block ??= new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(s_block);
            s_block.SetFloat(SteppedId, 1f);
            if (sheets.Form != null) s_block.SetTexture(FormId, sheets.Form);
            if (sheets.Normal != null) s_block.SetTexture(NormalId, sheets.Normal);
            if (Ramps != null) s_block.SetTexture(RampsId, Ramps);
            int rows = Species.RampRows != null ? Species.RampRows.Length : 0;
            s_block.SetVector(RampId, new Vector4(look.FromRow, look.ToRow, look.Turn, rows));
            s_block.SetVector(SheetId, new Vector4(Species.PaleBark ? 1f : 0f, look.WindShare, Species.SnowWindShare,
                                                   sheets.LowestMassTrueM));
            Texture sheet = sheets.Sprite.texture;
            // w: the tree's own number, the wind's phase (deterministic from seed and placement)
            if (sheet != null) s_block.SetVector(SizeId, new Vector4(sheet.width, sheet.height, Species.Broadleaf ? 1f : 0f, (float)u));
            Rect cell = sheets.Sprite.rect;
            s_block.SetVector(CellId, new Vector4(cell.xMin, cell.yMin, cell.xMax, cell.yMax));
            s_block.SetFloat(AnchorId, stage.TrunkAnchor);
            Vector3 p = _renderer.transform.position;
            s_block.SetVector(RootId, new Vector4(p.x, p.y, 0f, 1f));
            _renderer.SetPropertyBlock(s_block);

            if (_shadow != null && _shadow.SilhouetteOverride != sheets.Shadow) _shadow.SilhouetteOverride = sheets.Shadow;
        }
    }
}
