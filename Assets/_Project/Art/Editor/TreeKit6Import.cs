using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace HiddenHarbours.Art.Editor
{
    /// <summary>
    /// <b>How a pass-6 tree sheet imports.</b> The canon floor first (<see cref="ArtImportPipeline.ApplyLockedSettings"/>:
    /// PPU 32, Point, no compression, no mips), then per sheet:
    /// <list type="bullet">
    /// <item>the colour sheet (<see cref="TreeKit6Catalog.SpriteChannel"/>): a Multiple sprite of the four variants,
    /// each with the trunk-foot pivot (<see cref="NormalizedPivot"/>) and a full-rect mesh, Alpha8 on the Standalone
    /// override (coverage only: the shader colours it from the ramp table);</item>
    /// <item>the shadow caster: sliced the same, a Tight mesh, alpha only (Alpha8 on the Standalone override);</item>
    /// <item>every data sheet (normal, form): a plain RGBA32 texture, sRGB off and alpha left as baked (the normal's
    /// alpha holds the snow byte; the mask and snow sheets are not imported);</item>
    /// <item>the ramp table: a plain colour texture.</item>
    /// </list>
    /// Run by the bake (<c>TreePass6Baker</c>) after it writes; running it again changes nothing (sprite ids are
    /// kept by name).
    /// </summary>
    public static class TreeKit6Import
    {
        /// <summary>Import-lock one sheet. False when the path has no texture importer.</summary>
        public static bool ImportLock(string path, TreeSpeciesDef def)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null || def == null) return false;
            string stem = Path.GetFileNameWithoutExtension(path);
            bool ramp = stem == TreeKit6Catalog.RampStem(def.SpeciesKey);
            TreeKit6Catalog.Channel channel = ramp ? TreeKit6Catalog.Channel.Albedo : ChannelOf(stem);
            bool shadow = !ramp && channel == TreeKit6Catalog.Channel.Shadow;
            bool sprite = !ramp && (channel == TreeKit6Catalog.SpriteChannel || shadow);
            bool colour = ramp || TreeKit6Catalog.RuleFor(channel).Colour;

            ArtImportPipeline.ApplyLockedSettings(imp, path);
            imp.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            imp.maxTextureSize = TreeKitCatalog.ImportSizeCap;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.crunchedCompression = false;
            imp.mipmapEnabled = false;
            imp.isReadable = false;

            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.sRGBTexture = colour;
            s.alphaIsTransparency = sprite;
            s.alphaSource = TextureImporterAlphaSource.FromInput;
            s.filterMode = FilterMode.Point;
            s.wrapMode = TextureWrapMode.Clamp;
            if (sprite)
            {
                s.spriteMode = (int)SpriteImportMode.Multiple;
                // The colour sheet is a full rect: the wind moves whole texels inside the cell, out to its wind pad,
                // which a tight mesh would cut off. The shadow caster never moves: tight.
                s.spriteMeshType = shadow ? SpriteMeshType.Tight : SpriteMeshType.FullRect;
                s.spriteAlignment = (int)SpriteAlignment.Custom;
            }
            imp.SetTextureSettings(s);

            // The Standalone override: set for a narrow format, CLEARED otherwise, so a sheet whose rule went back to
            // RGBA32 does not keep the format an earlier import gave it.
            {
                bool narrow = !ramp && TreeKit6Catalog.RuleFor(channel).Narrow;
                TextureImporterPlatformSettings p = imp.GetPlatformTextureSettings(TreeKitCatalog.SingleChannelPlatform);
                p.overridden = narrow;
                if (narrow) p.format = TreeKit6Catalog.RuleFor(channel).StandaloneFormat;
                p.maxTextureSize = TreeKitCatalog.ImportSizeCap;
                p.textureCompression = TextureImporterCompression.Uncompressed;
                p.crunchedCompression = false;
                imp.SetPlatformTextureSettings(p);
            }

            if (sprite)
            {
                TreeStageRow stage = def.Stages.First(r => stem.StartsWith(def.SpeciesKey + "_" + r.Stage + "_", StringComparison.Ordinal));
                imp.spriteImportMode = SpriteImportMode.Multiple;
                var factory = new SpriteDataProviderFactories();
                factory.Init();
                ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(imp);
                dp.InitSpriteEditorDataProvider();
                var existing = dp.GetSpriteRects().GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First().spriteID);
                var rects = new SpriteRect[def.Variants];
                Vector2 pivot = NormalizedPivot(stage);
                for (int v = 0; v < def.Variants; v++)
                {
                    string name = SpriteName(stem, v);
                    rects[v] = new SpriteRect
                    {
                        name = name,
                        spriteID = existing.TryGetValue(name, out GUID id) ? id : GUID.Generate(),
                        rect = new Rect(v * stage.CellW, 0, stage.CellW, stage.CellH),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        border = Vector4.zero,
                    };
                }
                dp.SetSpriteRects(rects);
                dp.GetDataProvider<ISpriteNameFileIdDataProvider>()
                  ?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
                dp.Apply();
            }
            imp.SaveAndReimport();
            return true;
        }

        /// <summary>A variant's sprite in a colour sheet: <c>&lt;stem&gt;_v&lt;variant&gt;</c>, as pass 4 names them.</summary>
        public static string SpriteName(string stem, int variant) =>
            stem + "_v" + variant.ToString(CultureInfo.InvariantCulture);

        /// <summary>The trunk-foot pivot, as pass 4 sets it: the foot column's left edge and the foot row's BOTTOM
        /// edge (<see cref="TreeStageRow.PadBelowPx"/> rows of near-root flare lie under it).</summary>
        public static Vector2 NormalizedPivot(TreeStageRow stage) =>
            new Vector2((float)stage.PivotX / stage.CellW, (float)stage.PadBelowPx / stage.CellH);

        /// <summary>A sheet's channel from its stem's suffix (the colour sheet has none).</summary>
        public static TreeKit6Catalog.Channel ChannelOf(string stem)
        {
            foreach (TreeKit6Catalog.ChannelRule r in TreeKit6Catalog.AllChannels)
                if (r.Suffix.Length > 0 && stem.EndsWith(r.Suffix, StringComparison.Ordinal)) return r.Channel;
            return TreeKit6Catalog.Channel.Albedo;
        }
    }
}
