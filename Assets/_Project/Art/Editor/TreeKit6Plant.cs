using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Art.Editor
{
    /// <summary>
    /// <b>One pass-6 tree, made into a scene object.</b> The renderer on the stepped material
    /// (<see cref="TreeKit6Catalog.MaterialPath"/>), a <see cref="YSortSprite"/> at the trunk foot (the sheets' pivot), a
    /// <see cref="TreeStateRenderer"/> holding the species, the variant, the ramp table and each mature shape's sheets
    /// (the season driver swaps them), the sun shadow the sun-caster rules' <c>tree</c> class gives a tree (no round
    /// pool, the trunk-foot shade), a <see cref="ReflectiveObject"/> as every island tree has, and a solid circle the size
    /// of the trunk at the foot, so a person walks round the trunk and under the crown. No <see cref="TreeTrunkAnchor"/>:
    /// the stepped shader reads the anchor from the renderer's own block.
    ///
    /// <para>The pass-4 trees are planted through <see cref="AcadianTreeCatalog.Configure"/>; this is the same object
    /// for pass 6, read from the species Def (Data/Trees6) and the baked sheets only.</para>
    /// </summary>
    public static class TreeKit6Plant
    {
        /// <summary>Make <paramref name="go"/> the mature <paramref name="def"/> tree, variant
        /// <paramref name="variant"/>. Throws when a sheet the tree needs is missing.</summary>
        public static TreeStateRenderer Configure(GameObject go, TreeSpeciesDef def, int variant, string stageKey = TreeKit6Catalog.MatureStage)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (variant < 0 || variant >= def.Variants) throw new ArgumentOutOfRangeException(nameof(variant), $"{def.Id} has {def.Variants} variants");
            TreeStageRow stage = def.Stage(stageKey)
                                 ?? throw new InvalidOperationException($"{def.Id} has no {stageKey} stage.");
            Material material = LoadOrCreateMaterial();

            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = material;
            sr.sortingOrder = AcadianTreeCatalog.SortingOrder;
            go.transform.localScale = Vector3.one;
            if (go.GetComponent<YSortSprite>() == null) go.AddComponent<YSortSprite>();

            var tree = go.GetComponent<TreeStateRenderer>();
            if (tree == null) tree = go.AddComponent<TreeStateRenderer>();
            tree.Species = def;
            tree.Stage = stageKey;
            tree.Variant = variant;
            tree.Ramps = AssetDatabase.LoadAssetAtPath<Texture2D>(TreeKit6Catalog.SheetPath(TreeKit6Catalog.RampStem(def.SpeciesKey)))
                         ?? throw new InvalidOperationException($"{def.Id} has no ramp table: bake the pass-6 sheets first.");
            tree.Shapes = def.Shapes.Select(shape => Sheets(def, shape, variant, stageKey)).ToArray();
            // The rest pose is the summer one: what the tree draws before the driver's first day.
            TreeStateRenderer.ShapeSheets rest = tree.SheetsFor("full") ?? tree.Shapes[0];
            sr.sprite = rest.Sprite;

            SpriteShadow caster = go.GetComponent<SpriteShadow>();
            if (caster == null) caster = go.AddComponent<SpriteShadow>();
            caster.CastsGroundContact = false;
            caster.CastsTrunkFoot = true;
            caster.SilhouetteOverride = rest.Shadow;

            if (go.GetComponent<ReflectiveObject>() == null) go.AddComponent<ReflectiveObject>();

            var trunk = go.GetComponent<CircleCollider2D>();
            if (trunk == null) trunk = go.AddComponent<CircleCollider2D>();
            trunk.radius = stage.TrunkRadiusM;
            trunk.offset = Vector2.zero;
            return tree;
        }

        /// <summary>The stepped material every pass-6 tree shares (one material serves every species), made once with
        /// the shader's own defaults.</summary>
        public static Material LoadOrCreateMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(TreeKit6Catalog.MaterialPath);
            if (material != null) return material;
            Shader shader = Shader.Find(TreeKit6Catalog.ShaderName)
                            ?? throw new InvalidOperationException("no shader " + TreeKit6Catalog.ShaderName);
            material = new Material(shader) { name = Path.GetFileNameWithoutExtension(TreeKit6Catalog.MaterialPath) };
            AssetDatabase.CreateAsset(material, TreeKit6Catalog.MaterialPath);
            return AssetDatabase.LoadAssetAtPath<Material>(TreeKit6Catalog.MaterialPath);
        }

        [MenuItem("Hidden Harbours/Art/Bind seasonal grove")]
        public static void BindSeasonalGrove()
        {
            const string path = "Assets/_Project/Art/Resources/SeasonalGrove.asset";
            var grove = AssetDatabase.LoadAssetAtPath<SeasonalGrove>(path);
            if (grove == null) grove = ScriptableObject.CreateInstance<SeasonalGrove>();
            grove.Material = LoadOrCreateMaterial();
            grove.Entries = TreeKit6Catalog.LoadDefs().OrderBy(d => d.SpeciesKey, StringComparer.Ordinal)
                .Where(d => d.Shapes.Contains("bare") && d.SpeciesKey != "AppleTree")
                .SelectMany(def => Enumerable.Range(0, def.Variants).Select(v => new SeasonalGrove.Entry
                {
                    Species = def, Variant = v,
                    Ramps = AssetDatabase.LoadAssetAtPath<Texture2D>(
                        TreeKit6Catalog.SheetPath(TreeKit6Catalog.RampStem(def.SpeciesKey))),
                    Shapes = def.Shapes.Select(shape => Sheets(def, shape, v)).ToArray()
                })).ToArray();
            if (!AssetDatabase.Contains(grove)) AssetDatabase.CreateAsset(grove, path);
            EditorUtility.SetDirty(grove);
            AssetDatabase.SaveAssetIfDirty(grove);
        }

        static TreeStateRenderer.ShapeSheets Sheets(TreeSpeciesDef def, string shape, int variant, string stage = TreeKit6Catalog.MatureStage)
        {
            string P(TreeKit6Catalog.Channel c) =>
                TreeKit6Catalog.SheetPath(TreeKit6Catalog.StemFor(def.SpeciesKey, stage, shape, c));
            string suffix = "_v" + variant;
            Sprite Cell(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                                            .FirstOrDefault(s => s.name.EndsWith(suffix, StringComparison.Ordinal))
                                        ?? throw new InvalidOperationException($"{path} has no variant {variant}.");
            string form = P(TreeKit6Catalog.Channel.Form);
            return new TreeStateRenderer.ShapeSheets
            {
                Shape = shape,
                Sprite = Cell(P(TreeKit6Catalog.Channel.Albedo)),
                Form = AssetDatabase.LoadAssetAtPath<Texture2D>(form) ?? throw new InvalidOperationException("no " + form),
                Normal = AssetDatabase.LoadAssetAtPath<Texture2D>(P(TreeKit6Catalog.Channel.Normal))
                         ?? throw new InvalidOperationException("no " + P(TreeKit6Catalog.Channel.Normal)),
                Shadow = Cell(P(TreeKit6Catalog.Channel.Shadow)),
                LowestMassTrueM = LowestMassTrueM(form, variant, def.Stage(stage).CellW),
            };
        }

        /// <summary>The lowest leaf mass's centre height in true metres in one variant's cell: the least form G over its
        /// leaf texels, over the form's height step (the lamp's high-crown test).</summary>
        public static float LowestMassTrueM(string formPath, int variant, int cellW)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(formPath))) throw new InvalidOperationException("cannot read " + formPath);
                Color32[] px = tex.GetPixels32();
                int least = int.MaxValue, x0 = variant * cellW, x1 = x0 + cellW;
                for (int y = 0; y < tex.height; y++)
                    for (int x = x0; x < x1 && x < tex.width; x++)
                    {
                        Color32 c = px[y * tex.width + x];
                        int material = c.b >> 4;
                        if (c.a > 0 && (material == TreeSteppedLightMath.MatFolA || material == TreeSteppedLightMath.MatFolB) && c.g < least)
                            least = c.g;
                    }
                return least == int.MaxValue ? 0f : (float)(least * TreeSteppedLightMath.FormStepTrueM);
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }
    }
}
