using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>Drawing the pass-6 trees, without the editor's eyes.</b> The per-pixel light (TreeSteppedLightMath) against
    /// what the rig's own lighter answers for sampled pixels (TreePass6LightGolden.txt, written by
    /// tools/tree-pass-6/light-golden.mjs), its constants against the shader include's defines, the shader's
    /// published rows against the component that binds them, the season driver's maths (the day of the year, the
    /// tree's number, the ramp rows), and the bake's plan (mature only) and import rules. The bake itself and the
    /// grove plates are an editor turn (docs/art/tree-pass-6-intake.md).
    /// </summary>
    public class TreePass6DrawTests
    {
        private const string GoldenPath = "Assets/Tests/EditMode/Fixtures/TreePass6LightGolden.txt";
        private const string IncludePath = "Assets/_Project/Art/Shaders/Include/TreeSteppedLight.hlsl";

        // ---- the light ------------------------------------------------------------------------------------------

        private sealed class Sky { public double Lx, Ly, Lz, SunI, SkyI; }

        private sealed class Px
        {
            public string Key, Shape, Sky;
            public double Snow;
            public byte[] N = new byte[4], F = new byte[4];
            public int SnowByte;
            public double Nx, Ny, Nz;
            public int Base, Band;
        }

        private static double D(string s) => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        private static void ReadGolden(out Dictionary<string, Sky> skies, out Dictionary<string, bool> pale, out List<Px> px)
        {
            skies = new Dictionary<string, Sky>();
            pale = new Dictionary<string, bool>();
            px = new List<Px>();
            Assert.IsTrue(File.Exists(GoldenPath), GoldenPath + " is missing: node tools/tree-pass-6/light-golden.mjs");
            foreach (string line in File.ReadAllLines(GoldenPath))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                string[] t = line.Split(' ');
                if (t[0] == "sky") skies[t[1]] = new Sky { Lx = D(t[2]), Ly = D(t[3]), Lz = D(t[4]), SunI = D(t[5]), SkyI = D(t[6]) };
                else if (t[0] == "species") pale[t[1]] = t[2] == "1";
                else if (t[0] == "px")
                {
                    var p = new Px { Key = t[1], Shape = t[2], Sky = t[3], Snow = D(t[4]) };
                    for (int i = 0; i < 4; i++) { p.N[i] = byte.Parse(t[5 + i]); p.F[i] = byte.Parse(t[9 + i]); }
                    p.SnowByte = int.Parse(t[13]);
                    p.Nx = D(t[14]); p.Ny = D(t[15]); p.Nz = D(t[16]);
                    p.Base = int.Parse(t[17]); p.Band = int.Parse(t[18]);
                    px.Add(p);
                }
            }
        }

        private static bool PaleOnSnow(Dictionary<string, bool> pale, Px p) => pale[p.Key] && TreeSteppedLightMath.SnowLies(p.Snow);

        [Test]
        public void Light_FromTheRigsOwnNormals_GivesTheRigsBands()
        {
            ReadGolden(out var skies, out var pale, out var px);
            Assert.That(skies.Count, Is.EqualTo(6));
            Assert.That(pale.Count, Is.EqualTo(11));   // the ten of pass 4 and the old apple
            Assert.That(px.Count, Is.GreaterThan(4000));
            var bad = new List<string>();
            int bands = 0;
            foreach (Px p in px)
            {
                Sky s = skies[p.Sky];
                var f = TreeSteppedLightMath.DecodeForm(p.F[0], p.F[1], p.F[2], p.F[3]);
                bool snowed = TreeSteppedLightMath.Snowed(p.SnowByte, p.Snow);
                int b = TreeSteppedLightMath.BaseBand(p.Nx, p.Ny, p.Nz, f, snowed, s.Lx, s.Ly, s.Lz, s.SunI, s.SkyI, PaleOnSnow(pale, p));
                if (b != p.Base) bad.Add($"{p.Key} {p.Shape} {p.Sky} snow {p.Snow}: base {b}, rig {p.Base}");
                if (p.Band >= 0)
                {
                    bands++;
                    int fb = TreeSteppedLightMath.PixelBand(p.Nx, p.Ny, p.Nz, f, snowed, s.Lx, s.Ly, s.Lz, s.SunI, s.SkyI, PaleOnSnow(pale, p));
                    if (fb != p.Band) bad.Add($"{p.Key} {p.Shape} {p.Sky} snow {p.Snow}: band {fb}, rig {p.Band}");
                }
            }
            Assert.That(bands, Is.GreaterThan(2000));
            Assert.IsEmpty(bad, string.Join("\n", bad.Take(30)));
        }

        /// <summary>The game reads the normal from a byte sheet, not the rig's float: a face right on a band cut can
        /// land one band over. Rare, and never more than one band.</summary>
        [Test]
        public void Light_FromTheSheetBytes_IsAtMostOneBandOff_AndRarely()
        {
            ReadGolden(out var skies, out var pale, out var px);
            int off = 0;
            foreach (Px p in px)
            {
                Sky s = skies[p.Sky];
                var f = TreeSteppedLightMath.DecodeForm(p.F[0], p.F[1], p.F[2], p.F[3]);
                TreeSteppedLightMath.DecodeNormal(p.N[0], p.N[1], p.N[2], p.N[3], out double nx, out double ny, out double nz);
                bool snowed = TreeSteppedLightMath.Snowed(p.SnowByte, p.Snow);
                int b = TreeSteppedLightMath.BaseBand(nx, ny, nz, f, snowed, s.Lx, s.Ly, s.Lz, s.SunI, s.SkyI, PaleOnSnow(pale, p));
                Assert.That(Math.Abs(b - p.Base), Is.LessThanOrEqualTo(1), $"{p.Key} {p.Shape} {p.Sky}");
                if (b != p.Base) off++;
            }
            Assert.That(off, Is.LessThanOrEqualTo(px.Count / 100), $"{off} of {px.Count} pixels a band off from the bytes");
        }

        [Test]
        public void Light_StepAndSnowAndTurn_FollowTheRig()
        {
            // a step up never lifts a leaf into the key band, and never applies under snow; a step down always does
            Assert.AreEqual(2, TreeSteppedLightMath.StepBand(2, 3, foliage: true, snowed: false));
            Assert.AreEqual(3, TreeSteppedLightMath.StepBand(2, 3, foliage: false, snowed: false));
            Assert.AreEqual(1, TreeSteppedLightMath.StepBand(1, 3, foliage: false, snowed: true));
            Assert.AreEqual(0, TreeSteppedLightMath.StepBand(1, 2, foliage: true, snowed: false));
            // snow: the byte against cover x 254; 255 never
            Assert.IsFalse(TreeSteppedLightMath.Snowed(64, 0));
            Assert.IsTrue(TreeSteppedLightMath.Snowed(64, 0.26));
            Assert.IsFalse(TreeSteppedLightMath.Snowed(128, 0.26));
            Assert.IsFalse(TreeSteppedLightMath.Snowed(255, 1));
            // the turn: wood always wears the next ramp, a mass once its order is reached
            Assert.IsTrue(TreeSteppedLightMath.WearsTo(0, 0));
            Assert.IsFalse(TreeSteppedLightMath.WearsTo(1, 0));
            Assert.IsTrue(TreeSteppedLightMath.WearsTo(128, 0.5));
            Assert.IsFalse(TreeSteppedLightMath.WearsTo(129, 0.5));
            Assert.IsTrue(TreeSteppedLightMath.WearsTo(254, 1));
            // the key band needs the sun: none at night whatever the face
            var leaf = new TreeSteppedLightMath.FormTexel(TreeSteppedLightMath.MatFolA, 0, 0, 10, 0, 40);
            Assert.That(TreeSteppedLightMath.BaseBand(0, TreeSteppedLightMath.UpY, TreeSteppedLightMath.UpZ, leaf, false,
                                                      0, 0.5, 0.87, 0, 0.9, false), Is.LessThan(3));
        }

        [Test]
        public void Lamp_LiftsByMassDistance_AndNotAboveTheHead()
        {
            // a leaf mass 3 true m up (1.8 game m) on the trunk, a lamp 1 m east at 2.4 m, range 7 m
            var near = new TreeSteppedLightMath.FormTexel(TreeSteppedLightMath.MatFolA, 0, 0, 10, 0, 3);
            Assert.AreEqual(2, TreeSteppedLightMath.LampSteps(near, false, 0, 0, 1, 1, 0, 2.4, 7, 1, 3));
            // out of reach
            Assert.AreEqual(0, TreeSteppedLightMath.LampSteps(near, false, 0, 0, 1, 6, 0, 2.4, 7, 1, 3));
            // a mass whose bottom is more than a metre over the head: nothing (a low crown)
            var high = new TreeSteppedLightMath.FormTexel(TreeSteppedLightMath.MatFolA, 0, 0, 10, 0, 9);
            Assert.AreEqual(0, TreeSteppedLightMath.LampSteps(high, false, 0, 0, 1, 1, 0, 2.4, 7, 1, 3));
            // above the head, one step at most
            var over = new TreeSteppedLightMath.FormTexel(TreeSteppedLightMath.MatFolA, 0, 0, 10, 0, 6.5);
            Assert.That(TreeSteppedLightMath.LampSteps(over, false, 0, 0, 1, 1, 0, 2.4, 7, 1, 3), Is.LessThanOrEqualTo(1));
            // no lamp, no lift
            Assert.AreEqual(0, TreeSteppedLightMath.LampSteps(near, false, 0, 0, 1, 1, 0, 2.4, 7, 0, 3));
        }

        [Test]
        public void Lamp_ReachesABroadleafCrown_OneStep_ButNotAConifers()
        {
            // owner ruling 12-08. The same high mass the rig leaves dark (9 true m up, a lamp 1 m east at 2.4 m, range
            // 7 m), its face turned to the lamp below it.
            var high = new TreeSteppedLightMath.FormTexel(TreeSteppedLightMath.MatFolA, 0, 0, 10, 0, 9);
            double ny = -TreeSteppedLightMath.SinElev, nz = TreeSteppedLightMath.CosElev;   // facing down and toward us
            Assert.AreEqual(0, TreeSteppedLightMath.LampSteps(high, false, 0, ny, nz, 1, 1, 2.4, 7, 1, 3));
            Assert.AreEqual(1, TreeSteppedLightMath.LampSteps(high, false, 0, ny, nz, 1, 1, 2.4, 7, 1, 3, broadleaf: true));
            // never two steps, never beyond the ground reach, never on wood by this rule
            Assert.AreEqual(0, TreeSteppedLightMath.LampSteps(high, false, 0, ny, nz, 6, 1, 2.4, 7, 1, 3, broadleaf: true));
            var bark = new TreeSteppedLightMath.FormTexel(TreeSteppedLightMath.MatBark, 0, 0, 0, 0, 9);
            Assert.AreEqual(TreeSteppedLightMath.LampSteps(bark, false, 0, ny, nz, 1, 1, 2.4, 7, 1, 3),
                            TreeSteppedLightMath.LampSteps(bark, false, 0, ny, nz, 1, 1, 2.4, 7, 1, 3, broadleaf: true));
            // a mass facing away (straight up, the lamp below it) stays dark
            Assert.AreEqual(0, TreeSteppedLightMath.LampSteps(high, false, 0, 1, 0, 1, 1, 2.4, 7, 1, 3, broadleaf: true));
            // the Defs say which species are broadleaves
            var broad = TreeKit6Catalog.LoadDefs().Where(d => d.Broadleaf).Select(d => d.SpeciesKey).OrderBy(k => k).ToArray();
            CollectionAssert.AreEqual(new[] { "AppleTree", "RedMaple", "RedOak", "TremblingAspen", "WhiteBirch" }, broad);
        }

        /// <summary>Every TREE_STEP_ define in the include is the twin's constant of the same name.</summary>
        [Test]
        public void ShaderInclude_Defines_EqualTheTwinsConstants()
        {
            string hlsl = File.ReadAllText(IncludePath);
            var defs = Regex.Matches(hlsl, @"^#define TREE_STEP_([A-Z0-9_]+) ([-0-9.]+)\s*$", RegexOptions.Multiline);
            Assert.That(defs.Count, Is.GreaterThanOrEqualTo(40));
            var bad = new List<string>();
            foreach (Match m in defs)
            {
                string name = string.Concat(m.Groups[1].Value.Split('_')
                    .Select(w => w.Length == 0 ? w : w[0] + w.Substring(1).ToLowerInvariant()));
                FieldInfo f = typeof(TreeSteppedLightMath).GetField(name, BindingFlags.Public | BindingFlags.Static);
                if (f == null) { bad.Add("no twin constant " + name); continue; }
                double twin = Convert.ToDouble(f.GetValue(null), CultureInfo.InvariantCulture);
                if (Math.Abs(twin - D(m.Groups[2].Value)) > 1e-7) bad.Add($"{name}: hlsl {m.Groups[2].Value}, C# {twin}");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void Shader_PublishesEveryRowTheComponentBinds_AndKeepsTheCautions()
        {
            string shader = File.ReadAllText(TreeKit6Catalog.ShaderPath);
            StringAssert.Contains("Shader \"" + TreeKit6Catalog.ShaderName + "\"", shader);
            StringAssert.Contains(IncludePath, shader);
            foreach (string p in new[]
                     {
                         TreeStateRenderer.SteppedProperty, TreeStateRenderer.FormProperty, TreeStateRenderer.NormalProperty,
                         TreeStateRenderer.RampsProperty, TreeStateRenderer.RampProperty,
                         TreeStateRenderer.SheetProperty, TreeStateRenderer.SizeProperty, TreeStateRenderer.AnchorProperty,
                         TreeStateRenderer.RootProperty,
                     })
                StringAssert.Contains(p + " (", shader, p + " is not a property of the shader");
            // one per-material layout, shared by both passes from HLSLINCLUDE
            Assert.AreEqual(1, Regex.Matches(shader, "CBUFFER_START\\(UnityPerMaterial\\)").Count);
            // no operator characters in a Header label (the magenta class)
            foreach (Match m in Regex.Matches(shader, @"\[Header\((.*)\)\]"))
                Assert.IsFalse(Regex.IsMatch(m.Groups[1].Value, @"[+\-*/=<>&|!%^]"), "Header label: " + m.Groups[1].Value);
            // no ground-contact pool here: that is SpriteShadow's, and the tree class keeps it off
            StringAssert.DoesNotContain("ContactShade", shader);
        }

        [Test]
        public void Shader_CompilesBothPasses_NoErrors()
        {
            LogAssert.ignoreFailingMessages = true;
            AssetDatabase.ImportAsset(TreeKit6Catalog.ShaderPath,
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(TreeKit6Catalog.ShaderPath);
            Assert.IsNotNull(shader, TreeKit6Catalog.ShaderPath + " did not load");
            var errors = new StringBuilder();
            var mat = new Material(shader);
            try
            {
                for (int pass = 0; pass < Math.Max(1, mat.passCount); pass++) ShaderUtil.CompilePass(mat, pass, true);
                foreach (ShaderMessage msg in ShaderUtil.GetShaderMessages(shader))
                    if (msg.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                        errors.AppendLine($"{msg.file}:{msg.line} {msg.message}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mat);
            }
            Assert.AreEqual(2, shader.passCount, "the lit pass and the reflection pass");
            Assert.IsEmpty(errors.ToString(), "TreeStepped has compiler errors (the magenta class):\n" + errors);
        }

        // ---- the season driver ----------------------------------------------------------------------------------

        [Test]
        public void SeasonClock_DayOfYear_StartsAtEarlySpring_AndRunsTheYear()
        {
            Assert.AreEqual(112, TreeSeasonClock.YearDays(28));
            Assert.AreEqual(0.0, TreeSeasonClock.DayOfYear(Season.EarlySpring, 1, 0, 28), 1e-9);
            Assert.AreEqual(28.5, TreeSeasonClock.DayOfYear(Season.HighSummer, 1, 0.5, 28), 1e-9);
            Assert.AreEqual(111.0, TreeSeasonClock.DayOfYear(Season.HardWinter, 28, 0, 28), 1e-9);
            Assert.Less(TreeSeasonClock.DayOfYear(Season.HardWinter, 28, 1.0, 28), 112.0);
            Assert.AreEqual(56.0, TreeSeasonClock.DayOfYear(Season.TheTurn, 1, 0, 28), 1e-9);
        }

        [Test]
        public void SeasonClock_TreeNumber_IsFixed_InRange_AndSpread()
        {
            Assert.AreEqual(TreeSeasonClock.TreeNumber(7, "32,64"), TreeSeasonClock.TreeNumber(7, "32,64"));
            Assert.AreNotEqual(TreeSeasonClock.TreeNumber(7, "32,64"), TreeSeasonClock.TreeNumber(8, "32,64"));
            Assert.AreNotEqual(TreeSeasonClock.TreeNumber(7, "32,64"), TreeSeasonClock.TreeNumber(7, "33,64"));
            Assert.AreEqual("32,-64", TreeSeasonClock.PlacementKey(1f, -2f));
            double sum = 0; int lowHalf = 0; const int n = 4000;
            for (int i = 0; i < n; i++)
            {
                double u = TreeSeasonClock.TreeNumber(12345, TreeSeasonClock.PlacementKey(i * 0.5f, i % 7));
                Assert.That(u, Is.GreaterThanOrEqualTo(0.0).And.LessThan(1.0));
                sum += u; if (u < 0.5) lowHalf++;
            }
            Assert.AreEqual(0.5, sum / n, 0.03, "a hillside's numbers are spread, not bunched");
            Assert.AreEqual(n / 2, lowHalf, n / 20);
        }

        [Test]
        public void SeasonClock_LooksUp_ARampRowForEveryStateAndPeakColour_AllYear()
        {
            TreeSpeciesDef[] defs = TreeKit6Catalog.LoadDefs();
            Assert.AreEqual(11, defs.Length);   // the ten of pass 4 and the old apple
            foreach (TreeSpeciesDef def in defs)
            {
                foreach (TreeStateRow st in def.States)
                    for (int v = 0; v < def.PeakVariants; v++)
                        Assert.That(TreeSeasonClock.RampRow(def.RampRows, st.State, v), Is.GreaterThanOrEqualTo(0), def.Id + " " + st.State);
                if (def.PeakVariants > 1)
                {
                    Assert.AreEqual(Array.IndexOf(def.RampRows, "peak/2"), TreeSeasonClock.RampRow(def.RampRows, "peak", 1), def.Id);
                    Assert.AreEqual(Array.IndexOf(def.RampRows, "summer"), TreeSeasonClock.RampRow(def.RampRows, "summer", 1), def.Id);
                }
                foreach (double u in new[] { 0.0, 0.37, 0.5, 0.99 })
                    for (int day = 0; day < 112; day++)
                    {
                        TreeSeasonClock.TreeLook look = TreeSeasonClock.LookAt(def, day + 0.5, u, 112);
                        Assert.Contains(look.Shape, def.Shapes, $"{def.Id} day {day}");
                        Assert.That(look.FromRow, Is.GreaterThanOrEqualTo(0));
                        Assert.That(look.ToRow, Is.GreaterThanOrEqualTo(0));
                        Assert.That(look.Turn, Is.InRange(0f, 1f));
                        Assert.That(look.WindShare, Is.InRange(0f, 1f));
                    }
            }
        }

        [Test]
        public void SeasonClock_TheSameWorld_DrawsTheSameHillside_OnALongerYear()
        {
            TreeSpeciesDef maple = TreeKit6Catalog.LoadDefs().First(d => d.SpeciesKey == "RedMaple");
            double u = TreeSeasonClock.TreeNumber(99, "10,20");
            // a calendar twice as long runs the same table at half speed: the same fraction of the year, the same look
            for (int day = 0; day < 112; day++)
            {
                var a = TreeSeasonClock.LookAt(maple, day, u, 112);
                var b = TreeSeasonClock.LookAt(maple, day * 2, u, 224);
                Assert.AreEqual(a.State, b.State, "day " + day);
                Assert.AreEqual(a.Shape, b.Shape, "day " + day);
            }
            // mid HighSummer, the look with no clock, is summer for the maple whatever its number
            double mid = TreeSeasonClock.DayOfYear(Season.HighSummer, 28 / 2 + 1, 0, 28);
            foreach (double v in new[] { 0.0, 0.5, 0.999 })
                Assert.AreEqual("summer", TreeSeasonClock.LookAt(maple, mid, v, 112).State);
        }

        // ---- the bake's plan and the import rules ---------------------------------------------------------------

        [Test]
        public void Bake_WritesTheMatureSheetsOnly_127Sheets11Ramps_About68MBAsImported()
        {
            Assert.That(TreeKit6Catalog.BakeStages, Is.EqualTo(new[] { "mature" }));
            TreeSpeciesDef[] defs = TreeKit6Catalog.LoadDefs();
            var stems = defs.SelectMany(TreeKit6Catalog.BakeSheetStems).ToList();
            Assert.AreEqual(127, stems.Count);   // 29 shapes x (colour, normal, form, shadow caster), eleven ramps
            Assert.AreEqual(29, stems.Count(s => s.EndsWith(TreeKit6Catalog.ShadowRule.Suffix, StringComparison.Ordinal)));
            Assert.AreEqual(0, stems.Count(s => s.EndsWith("_mask", StringComparison.Ordinal)), "the mask is not imported");
            Assert.AreEqual(0, stems.Count(s => s.EndsWith("_snow", StringComparison.Ordinal)), "snow rides in the normal's alpha");
            Assert.AreEqual(stems.Count, stems.Distinct().Count());
            Assert.AreEqual(11, stems.Count(s => s.EndsWith(TreeKit6Catalog.RampsSuffix, StringComparison.Ordinal)));
            Assert.IsTrue(stems.Where(s => !s.EndsWith(TreeKit6Catalog.RampsSuffix, StringComparison.Ordinal))
                               .All(s => s.Contains("_mature_")));
            long rig = defs.Sum(d => TreeKit6Catalog.TextureBytes(d, TreeKit6Catalog.BakeStages));
            long bytes = defs.Sum(d => TreeKit6Catalog.TextureBytes(d, TreeKit6Catalog.BakeStages, withShadow: true));
            long lean = defs.Sum(d => TreeKit6Catalog.TextureBytes(d, TreeKit6Catalog.BakeStages, lean: true, withShadow: true));
            // the apple adds 8.90 MB, 9.42 with its shadow caster (948 x 138 a shape, four shapes, a 28 x 7 ramp table)
            Assert.AreEqual(119.94, rig / 1e6, 0.01);     // the rig's five channels, measured off the baked sheets
            Assert.AreEqual(126.99, bytes / 1e6, 0.02);   // and the shadow caster, one byte a texel
            Assert.AreEqual(98.77, lean / 1e6, 0.02);
            // as the game holds them: colour Alpha8, normal (snow in its alpha) and form RGBA32, shadow Alpha8 (10 B)
            long imported = defs.Sum(d => TreeKit6Catalog.ImportedBytes(d, TreeKit6Catalog.BakeStages));
            Assert.AreEqual(70.55, imported / 1e6, 0.02);
            // the ten that replace a pass-4 tree are under what today's planted trees bind; the apple (5.23 MB) has no
            // pass-4 tree to replace, it is a new one
            long replacing = defs.Where(d => Directory.GetFiles(Path.Combine(Directory.GetParent(Application.dataPath).FullName, TreeKitCatalog.TreesRoot),
                                                                d.SpeciesKey + "_mature_*.png").Length > 0)
                                 .Sum(d => TreeKit6Catalog.ImportedBytes(d, TreeKit6Catalog.BakeStages));
            Assert.AreEqual(65.32, replacing / 1e6, 0.02);
            Assert.Less(replacing / 1e6, TodayTreesMB, "the ten that replace today's trees are under what those trees bind");
        }

        [Test]
        public void Import_FormSheetsAreData_RampsAndColourAreNot_PivotIsTheTrunkFoot()
        {
            Assert.IsTrue(ArtImportPipeline.IsDataChannel(TreeKit6Catalog.SheetPath("RedMaple_mature_full_form")));
            Assert.IsTrue(ArtImportPipeline.IsDataChannel(TreeKit6Catalog.SheetPath("RedMaple_mature_full_snow")));
            Assert.IsFalse(ArtImportPipeline.IsDataChannel(TreeKit6Catalog.SheetPath("RedMaple_mature_full")));
            Assert.IsFalse(ArtImportPipeline.IsDataChannel(TreeKit6Catalog.SheetPath("RedMaple_ramps")));
            foreach (TreeKit6Catalog.ChannelRule r in TreeKit6Catalog.Channels)
            {
                string stem = TreeKit6Catalog.StemFor("RedMaple", "mature", "full", r.Channel);
                Assert.AreEqual(r.Channel, TreeKit6Import.ChannelOf(stem), stem);
                Assert.AreEqual(!r.Colour, ArtImportPipeline.IsDataChannel(TreeKit6Catalog.SheetPath(stem)), stem);
            }
            foreach (TreeSpeciesDef def in TreeKit6Catalog.LoadDefs())
            {
                TreeStageRow m = def.Stage(TreeKit6Catalog.MatureStage);
                Vector2 pivot = TreeKit6Import.NormalizedPivot(m);
                // the foot row's bottom edge sits exactly one row under the trunk anchor's edge
                Assert.AreEqual(m.TrunkAnchor, pivot.y + 1f / m.CellH, 0.0011, def.Id);
                Assert.That(pivot.x, Is.InRange(0f, 1f), def.Id);
            }
        }

        /// <summary>What the ten planted pass-4 trees bind, from size and format (the grove plate measures it).</summary>
        private const double TodayTreesMB = 66.15;

        // ---- the bake's clean-up ----------------------------------------------------------------------------------

        // A tiny sheet: rows top first, four bytes a texel, every texel of the given material (0 = empty).
        static byte[] Sheet(int w, int h, Func<int, int, int> material, int step = 0)
        {
            var b = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int m = material(x, y), i = (y * w + x) * 4;
                if (m == 0) continue;
                b[i] = 128; b[i + 1] = 40; b[i + 2] = (byte)(m << 4 | step << 2); b[i + 3] = 10;
            }
            return b;
        }

        static byte[] Filled(int n, byte v) { var b = new byte[n]; for (int i = 0; i < n; i++) b[i] = v; return b; }

        [Test]
        public void CleanUp_ClearsALonePixel_InEverySheet()
        {
            const int w = 8, h = 8;
            byte[] form = Sheet(w, h, (x, y) => (x == 5 && y == 5) || (x < 3 && y > 4) ? TreeSheetCleanup.MatFolA : 0);
            byte[] colour = (byte[])form.Clone(), normal = (byte[])form.Clone(), mask = (byte[])form.Clone();
            byte[] snow = Filled(w * h * 4, 255);
            TreeSheetCleanup.Counts n = TreeSheetCleanup.Apply(colour, mask, normal, form, snow, w, h);
            Assert.AreEqual(1, n.Lone);
            int i = (5 * w + 5) * 4;
            for (int k = 0; k < 4; k++)
            {
                Assert.AreEqual(0, form[i + k]); Assert.AreEqual(0, colour[i + k]); Assert.AreEqual(0, normal[i + k]);
            }
            Assert.AreNotEqual(0, form[(6 * w + 1) * 4 + 2], "the clump is kept");
        }

        [Test]
        public void CleanUp_IsolatedStepTakesItsNeighbours_AndSnowCapsALimbsUpperEdge()
        {
            const int w = 7, h = 7;
            // a bark block, one texel of another tone step in its middle
            byte[] form = Sheet(w, h, (x, y) => x >= 1 && x <= 5 && y >= 2 && y <= 5 ? TreeSheetCleanup.MatBark : 0, step: 1);
            int mid = (3 * w + 3) * 4;
            form[mid + 2] = (byte)(TreeSheetCleanup.MatBark << 4 | 3 << 2);
            byte[] normal = Filled(w * h * 4, 200), snow = Filled(w * h * 4, 255);
            TreeSheetCleanup.Counts n = TreeSheetCleanup.Apply(null, null, normal, form, snow, w, h);
            Assert.AreEqual(1, n.Steps);
            Assert.AreEqual(1, (form[mid + 2] >> 2) & 3);
            // the top row of the block caps, the rows under it do not
            Assert.AreEqual(TreeSheetCleanup.BarkCapCover, snow[(2 * w + 3) * 4]);
            Assert.AreEqual(255, snow[(3 * w + 3) * 4]);
            Assert.AreEqual(5, n.Caps);
            // so 100 % snow lies on every capped texel and 50 % on none of them
            Assert.IsTrue(TreeSteppedLightMath.Snowed(TreeSheetCleanup.BarkCapCover, 1.0));
            Assert.IsFalse(TreeSteppedLightMath.Snowed(TreeSheetCleanup.BarkCapCover, 0.5));
            Assert.IsFalse(TreeSteppedLightMath.Snowed(TreeSheetCleanup.TwigCapCover, 0.5));
        }

        [Test]
        public void PackSnow_PutsTheSnowByteInTheNormalsAlpha_AndKeepsItACoverageGate()
        {
            const int w = 3, h = 1;
            byte[] form = Sheet(w, h, (x, y) => x == 0 ? 0 : TreeSheetCleanup.MatBark);
            byte[] normal = Filled(w * h * 4, 200), snow = new byte[w * h * 4];
            snow[4] = 0; snow[8] = 160;
            Assert.AreEqual(1, TreeSheetCleanup.PackSnowIntoNormal(form, normal, snow, w, h));
            Assert.AreEqual(0, normal[3], "empty stays uncovered");
            Assert.AreEqual(1, normal[7], "a snow byte of 0 is written 1");
            Assert.AreEqual(160, normal[11]);
            foreach (double cover in new[] { 0.0, 0.01, 0.5, 1.0 })
                Assert.AreEqual(TreeSteppedLightMath.Snowed(0, cover), TreeSteppedLightMath.Snowed(1, cover), $"cover {cover}");
            Assert.AreEqual(200, normal[4], "the normal itself is untouched");
        }

        [Test]
        public void ShadowCaster_IsTheCoverageInWholeBlocks_FromTheCellBottom()
        {
            const int w = 8, h = 6, cell = 4;
            // one twig texel in each cell
            byte[] form = Sheet(w, h, (x, y) => (x == 1 && y == 3) || (x == 6 && y == 0) ? TreeSheetCleanup.MatTwig : 0);
            byte[] s = TreeSheetCleanup.ShadowCaster(form, w, h, cell);
            int On(int x, int y) => s[(y * w + x) * 4 + 3] > 0 ? 1 : 0;
            int b = TreeSheetCleanup.ShadowBlockPx;
            int total = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) total += On(x, y);
            Assert.AreEqual(2 * b * b, total, "two whole blocks");
            // blocks are laid from the bottom row (h = 6: rows 4-5, 2-3, 0-1) and each cell's left edge
            Assert.AreEqual(1, On(0, 2)); Assert.AreEqual(1, On(1, 3)); Assert.AreEqual(0, On(2, 3));
            Assert.AreEqual(1, On(6, 1)); Assert.AreEqual(1, On(7, 0)); Assert.AreEqual(0, On(5, 0));
        }

        [Test]
        public void Bake_GlueIsTheVersionTheBakerReads()
        {
            string glue = File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), TreeKit6Catalog.GlueScriptPath));
            StringAssert.Contains("globalThis." + TreeKit6Catalog.GlueGlobal + " =", glue);
            StringAssert.Contains("const VERSION = " + TreeKit6Catalog.GlueVersion + ";", glue);
            foreach (TreeKit6Catalog.ChannelRule r in TreeKit6Catalog.Channels)
                StringAssert.Contains("'" + r.Channel.ToString().ToLowerInvariant() + "'", glue);
        }
    }
}
