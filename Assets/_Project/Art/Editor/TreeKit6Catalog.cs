using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace HiddenHarbours.Art.Editor
{
    /// <summary>
    /// <b>Tree rig pass 6, as the editor will bake and import it.</b> Where the rig and its harness live, the
    /// sheets the bake must write and how each imports, the species Defs and the tree set palette. Pass 4
    /// (<see cref="TreeKitCatalog"/>) is still the kit the game draws; nothing here switches it.
    ///
    /// <para>The bake is the rig's own harness, <c>TREE_BAKE6</c> in <see cref="BakeHarnessPath"/>, run after the
    /// three sources pass 6 reads (<see cref="Prerequisites"/>): pass 6 takes its tree forms and leaves from the
    /// live pass-4 rig and maps and edits neither. Per species, stage and shape it writes one sheet per
    /// <see cref="Channel"/>, a rest sheet of the four variants in one row, plus one ramp table per species and
    /// <see cref="ContractFileName"/>. Cells and pivots are the rig's; the Defs carry them
    /// (<see cref="TreeStageRow"/>) and <c>TreePass6IntakeTests</c> holds the Defs to the rig's sidecars.</para>
    ///
    /// <para>Ground contact: the sheets are named <c>&lt;Key&gt;_...</c>, so the sun-caster rules' <c>tree</c>
    /// class (<see cref="SunCasterClassId"/>) reaches them: no ground pool, the trunk-foot shade on. Pass 6
    /// bakes no shadow sheet; the current shape's alpha is the caster.</para>
    /// </summary>
    public static class TreeKit6Catalog
    {
        public const string RigScriptPath = "docs/art/rigs/treeIsoRig6.js";
        public const string RigGlobalName = "TreeRig6";
        public const string BakeHarnessPath = "docs/art/rigs/_treeBake6.js";
        public const string BakeHarnessGlobal = "TREE_BAKE6";

        /// <summary>Loaded, unmodified and in this order, before <see cref="RigScriptPath"/>.</summary>
        public static readonly string[] Prerequisites =
        {
            "docs/art/rigs/weatherSky.js",
            TreeKitCatalog.Pass4RigScriptPath,
            TreeKitCatalog.Pass4MapsScriptPath,
        };

        public const string KitFolder = "docs/art/tree-rig-kit-v6/";
        public const string SidecarFolder = "docs/art/rigs/gameplay/trees/";
        public static string SidecarPath(string speciesKey) => SidecarFolder + "treeIsoRig6." + speciesKey + ".gameplay.json";

        /// <summary>Where the bake writes. Never <see cref="TreeKitCatalog.TreesRoot"/>, the kit the game draws.</summary>
        public const string SheetsRoot = "Assets/_Project/Art/Foliage/Trees6/";
        public const string ContractFileName = "Trees6.json";

        public const string DefsFolder = "Assets/_Project/Data/Trees6";
        public const string TreeSetPalettePath = "Assets/_Project/Art/Palette/TreeSet.gpl";
        public const int TreeSetTones = 27;   // 25, and the apple blossom's bl1 and bl2

        /// <summary>The sun-caster class every pass-6 sheet must fall under (SunCasterRules.asset).</summary>
        public const string SunCasterClassId = "tree";

        public static readonly string[] StageKeys = { "sapling", "young", "pole", "mature" };

        /// <summary>The full-grown stage: the only one baked into Assets for now.</summary>
        public const string MatureStage = "mature";

        /// <summary>A tree kept to the size of a street: seven to nine metres, under a town's eaves. Baked on its own for
        /// <see cref="StreetSpecies"/> only.</summary>
        public const string StreetStage = "pole";
        public static readonly string[] StreetSpecies = { "RedMaple", "RedOak", "WhiteBirch" };

        /// <summary>The stages the bake writes into <see cref="SheetsRoot"/>. Mature only (about 106 MB of sheets
        /// instead of 184 for all four); the Defs keep every stage's rows, so adding one later is a bake, not a
        /// data change.</summary>
        public static readonly string[] BakeStages = { MatureStage };

        /// <summary>The synchronous glue the editor's script host runs in place of the async harness (it does the
        /// harness's work with no await; <c>tools/tree-pass-6/glue-check.mjs</c> holds the two byte-equal).</summary>
        public const string GlueScriptPath = "tools/tree-pass-6/glue6.js";
        public const string GlueGlobal = "TREE_GLUE6";
        public const int GlueVersion = 1;

        /// <summary>The shader that draws a pass-6 tree, and the component that binds its sheets.</summary>
        public const string ShaderName = "HiddenHarbours/TreeStepped";
        public const string ShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursTreeStepped.shader";
        /// <summary>The one material every planted pass-6 tree shares (<see cref="TreeKit6Plant"/> makes it with the
        /// shader's defaults the first time a tree is planted).</summary>
        public const string MaterialPath = "Assets/_Project/Art/Materials/TreeStepped.mat";

        /// <summary>The channel whose sheet a renderer draws (and sheds its shadow from): the colour sheet,
        /// imported as four variant sprites with a full-rect mesh (the wind moves whole texels inside the cell). Every
        /// other channel imports as a plain data texture, read with Load at the colour sheet's texel.</summary>
        public const Channel SpriteChannel = Channel.Albedo;
        public static readonly string[] ShapeKeys = { "full", "thin", "fall", "bare" };

        /// <summary>The ramp table's columns: four tones (<see cref="RampBands"/>) per material, in this order.</summary>
        public static readonly string[] RampMaterials = { "none", "folA", "folB", "bark", "twig", "snow" };
        public static readonly string[] RampBands = { "shade", "half", "lit", "key" };
        public static int RampTableWidth => RampMaterials.Length * RampBands.Length;
        /// <summary>One species' ramp table width: four tones a column it has (<see cref="TreeSpeciesDef.RampColumns"/>;
        /// the six, or the apple's seven with fruit).</summary>
        public static int RampTableWidthOf(TreeSpeciesDef def) => def.RampColumns.Length * RampBands.Length;
        public const string RampsSuffix = "_ramps";

        public enum Channel { Albedo, Mask, Normal, Form, Snow, Shadow }

        /// <summary>How one channel's sheet imports and what it costs. Every sheet: PPU 32, Point, no
        /// compression, no mips, binary alpha.</summary>
        public readonly struct ChannelRule
        {
            public readonly Channel Channel;
            public readonly string Suffix;
            /// <summary>Colour (sRGB on) or data (sRGB off).</summary>
            public readonly bool Colour;
            /// <summary>The rig's raw count a texel (its budget line: RGBA32 4 B, snow 1 B).</summary>
            public readonly int BytesPerTexel;
            /// <summary>Not needed once the engine colours from the ramp table (the kit's lean figure).</summary>
            public readonly bool DroppedWhenLean;
            /// <summary>Whether the bake writes this sheet into Assets. The mask sheet is not: the stepped shader
            /// never reads it.</summary>
            public readonly bool Imported;
            /// <summary>The Standalone override's format; RGBA32 means no override.</summary>
            public readonly TextureImporterFormat StandaloneFormat;
            /// <summary>Bytes a texel as the game holds it (the override's format).</summary>
            public readonly int ImportedBytesPerTexel;

            public ChannelRule(Channel channel, string suffix, bool colour, int bytesPerTexel, bool droppedWhenLean,
                               bool imported, TextureImporterFormat standaloneFormat, int importedBytesPerTexel)
            {
                Channel = channel; Suffix = suffix; Colour = colour; BytesPerTexel = bytesPerTexel;
                DroppedWhenLean = droppedWhenLean; Imported = imported; StandaloneFormat = standaloneFormat;
                ImportedBytesPerTexel = importedBytesPerTexel;
            }

            /// <summary>Whether the sheet imports with a narrower Standalone format than RGBA32.</summary>
            public bool Narrow => StandaloneFormat != TextureImporterFormat.RGBA32;
        }

        /// <summary>The rig's five channels. As the game holds them: the colour sheet is coverage only (Alpha8; the
        /// shader colours every texel from the ramp table, and every opaque texel is leaf or wood), the mask is not
        /// imported, the normal and the form stay RGBA32, and the snow byte rides in the normal's alpha (the bake's
        /// <see cref="TreeSheetCleanup.PackSnowIntoNormal"/>), so no snow sheet is imported. (The normal as RG16, z
        /// rebuilt, would save more but moved about 1,000 art pixels a band in the grove plate, so it stays whole.)</summary>
        public static readonly ChannelRule[] Channels =
        {
            new ChannelRule(Channel.Albedo, "", colour: true, bytesPerTexel: 4, droppedWhenLean: true,
                            imported: true, TextureImporterFormat.Alpha8, importedBytesPerTexel: 1),
            new ChannelRule(Channel.Mask, "_mask", colour: false, bytesPerTexel: 4, droppedWhenLean: false,
                            imported: false, TextureImporterFormat.RGBA32, importedBytesPerTexel: 0),
            new ChannelRule(Channel.Normal, "_normal", colour: false, bytesPerTexel: 4, droppedWhenLean: false,
                            imported: true, TextureImporterFormat.RGBA32, importedBytesPerTexel: 4),
            new ChannelRule(Channel.Form, "_form", colour: false, bytesPerTexel: 4, droppedWhenLean: false,
                            imported: true, TextureImporterFormat.RGBA32, importedBytesPerTexel: 4),
            new ChannelRule(Channel.Snow, "_snow", colour: false, bytesPerTexel: 1, droppedWhenLean: false,
                            imported: false, TextureImporterFormat.R8, importedBytesPerTexel: 0),
        };

        /// <summary>The one sheet the rig does not draw: the bake's clean-up (<see cref="TreeSheetCleanup.ShadowCaster"/>)
        /// makes it from the form sheet, the coverage in blocks, so the sun shadow of a twig is not a one-pixel sliver.
        /// It imports as four variant sprites like the colour sheet (the shadow traces it), alpha only.</summary>
        public static readonly ChannelRule ShadowRule =
            new ChannelRule(Channel.Shadow, "_shadow", colour: false, bytesPerTexel: 1, droppedWhenLean: false,
                            imported: true, TextureImporterFormat.Alpha8, importedBytesPerTexel: 1);

        /// <summary>The rig's channels, then the bake's own.</summary>
        public static IEnumerable<ChannelRule> AllChannels => Channels.Concat(new[] { ShadowRule });

        /// <summary>The ramp table imports as colour, like the pass-4 palette: sRGB on, Point, RGBA32.</summary>
        public const int RampBytesPerTexel = 4;

        public static ChannelRule RuleFor(Channel c) => AllChannels.First(r => r.Channel == c);

        public static string StemFor(string speciesKey, string stage, string shape, Channel c) =>
            speciesKey + "_" + stage + "_" + shape + RuleFor(c).Suffix;

        public static string RampStem(string speciesKey) => speciesKey + RampsSuffix;

        public static string SheetPath(string stem) => SheetsRoot + stem + ".png";

        /// <summary>Every sheet stem the bake writes for one species: each stage, each shape it has, each channel,
        /// then its ramp table.</summary>
        public static IEnumerable<string> SheetStems(TreeSpeciesDef def)
        {
            foreach (TreeStageRow stage in def.Stages)
                foreach (string shape in def.Shapes)
                    foreach (ChannelRule rule in Channels)
                        yield return StemFor(def.SpeciesKey, stage.Stage, shape, rule.Channel);
            yield return RampStem(def.SpeciesKey);
        }

        /// <summary>Every sheet stem the bake writes into Assets for one species: <see cref="BakeStages"/> only,
        /// each shape it has, each channel it imports (the rig's but the mask, and the shadow caster), then its ramp
        /// table.</summary>
        public static IEnumerable<string> BakeSheetStems(TreeSpeciesDef def) => BakeSheetStems(def, BakeStages);

        /// <summary>The same for the stages named.</summary>
        public static IEnumerable<string> BakeSheetStems(TreeSpeciesDef def, IReadOnlyList<string> stages)
        {
            foreach (string stage in stages)
                foreach (string shape in def.Shapes)
                    foreach (ChannelRule rule in AllChannels.Where(r => r.Imported))
                        yield return StemFor(def.SpeciesKey, stage, shape, rule.Channel);
            yield return RampStem(def.SpeciesKey);
        }
        /// <summary>Uncompressed runtime bytes of one species' sheets at the given stages (all four when null):
        /// rest sheets of every shape and channel, plus its ramp table. <paramref name="lean"/> leaves out the
        /// albedo, as the kit's lean figure does; <paramref name="withShadow"/> adds the bake's shadow caster.</summary>
        public static long TextureBytes(TreeSpeciesDef def, IEnumerable<string> stages = null, bool lean = false,
                                        bool withShadow = false)
        {
            int perTexel = (withShadow ? AllChannels : Channels).Where(r => !(lean && r.DroppedWhenLean)).Sum(r => r.BytesPerTexel);
            var wanted = stages == null ? null : new HashSet<string>(stages, StringComparer.Ordinal);
            long bytes = 0;
            foreach (TreeStageRow stage in def.Stages)
            {
                if (wanted != null && !wanted.Contains(stage.Stage)) continue;
                bytes += (long)stage.RestSheetW * stage.RestSheetH * perTexel * def.Shapes.Length;
            }
            return bytes + (long)RampTableWidthOf(def) * def.RampRows.Length * RampBytesPerTexel;
        }

        /// <summary>Runtime bytes of one species' sheets as the game holds them (<see cref="ChannelRule.ImportedBytesPerTexel"/>
        /// of every channel the bake imports) at the given stages (all four when null), plus its ramp table.</summary>
        public static long ImportedBytes(TreeSpeciesDef def, IEnumerable<string> stages = null)
        {
            int perTexel = AllChannels.Where(r => r.Imported).Sum(r => r.ImportedBytesPerTexel);
            var wanted = stages == null ? null : new HashSet<string>(stages, StringComparer.Ordinal);
            long bytes = 0;
            foreach (TreeStageRow stage in def.Stages)
            {
                if (wanted != null && !wanted.Contains(stage.Stage)) continue;
                bytes += (long)stage.RestSheetW * stage.RestSheetH * perTexel * def.Shapes.Length;
            }
            return bytes + (long)RampTableWidthOf(def) * def.RampRows.Length * RampBytesPerTexel;
        }

        /// <summary>The ten species Defs, in id order.</summary>
        public static TreeSpeciesDef[] LoadDefs() =>
            AssetDatabase.FindAssets("t:" + nameof(TreeSpeciesDef), new[] { DefsFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<TreeSpeciesDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(d => d != null)
                .OrderBy(d => d.Id, StringComparer.Ordinal)
                .ToArray();
    }
}
