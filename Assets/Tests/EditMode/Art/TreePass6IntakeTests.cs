using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// TREE RIG PASS 6, THE INTAKE CONTRACT (no sheet is baked yet). Holds the ten species Defs to the rig's own
    /// gameplay sidecars, the C# season function to the rig's own answers, the sheet names to the sun-caster
    /// <c>tree</c> class (no ground pool, the trunk-foot shade), the texture memory to the kit's budget, and the
    /// tree set to 27 tones apart from the master palette. Needs no V8 host and no graphics device.
    ///
    /// <para>The Defs and the golden file are written by <c>tools/tree-pass-6/defs.mjs</c>; after any rig or
    /// sidecar change run it, then these tests.</para>
    /// </summary>
    public class TreePass6IntakeTests
    {
        const string GoldenPath = "Assets/Tests/EditMode/Fixtures/TreePass6SeasonGolden.txt";
        const string BudgetPath = TreeKit6Catalog.KitFolder + "checks/out/budget.txt";
        const string MasterPalettePath = "Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl";
        const string SunCasterRulesPath = "Assets/_Project/Resources/SunCasterRules.asset";
        const int SpeciesCount = 11;   // the ten of pass 4 and the old dooryard apple, pass 6's own
        const double MiB = 1024.0 * 1024.0;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static string Repo(string relative) =>
            Path.Combine(Directory.GetParent(Application.dataPath).FullName, relative);

        static string ReadRepo(string relative) => File.ReadAllText(Repo(relative)).Replace("\r\n", "\n");

        static TreeSpeciesDef[] s_defs;
        static TreeSpeciesDef[] Defs => s_defs ??= TreeKit6Catalog.LoadDefs();

        static Dictionary<string, object> Sidecar(string key) =>
            (Dictionary<string, object>)MiniJson.Parse(ReadRepo(TreeKit6Catalog.SidecarPath(key)));

        static Dictionary<string, object> Obj(object o, string key) => (Dictionary<string, object>)((Dictionary<string, object>)o)[key];
        static List<object> Arr(object o, string key) => (List<object>)((Dictionary<string, object>)o)[key];
        static double Num(object o, string key) => (double)((Dictionary<string, object>)o)[key];
        static string Str(object o, string key) => (string)((Dictionary<string, object>)o)[key];
        static bool Bool(object o, string key) => (bool)((Dictionary<string, object>)o)[key];

        static string Snake(string key) => Regex.Replace(key, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();

        static string[] SidecarKeys() =>
            Directory.GetFiles(Repo(TreeKit6Catalog.SidecarFolder), "treeIsoRig6.*.gameplay.json")
                .Select(f => Path.GetFileName(f).Split('.')[1])
                .OrderBy(k => k, StringComparer.Ordinal).ToArray();

        // =====================================================================================
        // the Defs are the rig's
        // =====================================================================================

        [Test]
        public void TenSpecies_OneDefEach_IdIsTreeAndTheSnakeCaseKey()
        {
            string[] keys = SidecarKeys();
            Assert.That(keys.Length, Is.EqualTo(SpeciesCount), "pass 6 draws all ten of pass 4's species and the apple");
            CollectionAssert.AreEquivalent(keys, Defs.Select(d => d.SpeciesKey));
            foreach (TreeSpeciesDef d in Defs)
            {
                Assert.That(d.Id, Is.EqualTo("tree." + Snake(d.SpeciesKey)), d.SpeciesKey);
                Assert.That(d.Id, Does.Match("^tree\\.[a-z0-9_]+$"), d.SpeciesKey);
                Assert.That(d.name, Is.EqualTo(d.SpeciesKey), "the asset is named for its key");
            }
        }

        [Test]
        public void EveryDef_EqualsItsSidecar()
        {
            foreach (TreeSpeciesDef d in Defs)
            {
                var j = Sidecar(d.SpeciesKey);
                string who = d.SpeciesKey;
                var sp = Obj(j, "SPECIES");
                Assert.That(Str(j, "species"), Is.EqualTo(d.SpeciesKey), who);
                Assert.That(d.DisplayName, Is.EqualTo(Str(sp, "name")), who);
                Assert.That(d.Latin, Is.EqualTo(Str(sp, "latin")), who);
                Assert.That(d.Form, Is.EqualTo(Str(sp, "form")), who);
                Assert.That(d.Evergreen, Is.EqualTo(Bool(sp, "evergreen")), who);
                Assert.That(d.TrueHeightM, Is.EqualTo(Num(sp, "true_height_m")).Within(1e-4), who);
                Assert.That(d.TrueCrownM, Is.EqualTo(Num(sp, "true_crown_m")).Within(1e-4), who);
                Assert.That(d.TrueDbhM, Is.EqualTo(Num(sp, "true_dbh_m")).Within(1e-4), who);
                Assert.That(d.Variants, Is.EqualTo((int)Num(sp, "variants")), who);
                CollectionAssert.AreEqual(Arr(j, "SHAPES").Cast<string>(), d.Shapes, who + " shapes");
                CollectionAssert.AreEqual(Obj(Obj(j, "RAMPS"), "by_state").Keys, d.RampRows, who + " ramp rows");
                CollectionAssert.AreEqual(Arr(Obj(j, "RAMPS"), "materials").Cast<string>(), d.RampColumns, who + " ramp columns");
                Assert.That(d.PeakVariants, Is.EqualTo((int)Num(Obj(j, "RAMPS"), "peak_variants")), who);
                Assert.That(Str(Obj(j, "RAMPS"), "peak_pick"),
                    Does.Contain(d.PeakPickMultiplier.ToString(Inv)), who + ": the pick's multiplier is the rig's");
                Assert.That(d.SnowWindShare, Is.EqualTo(Num(Obj(j, "WIND"), "snow_share")).Within(1e-6), who);
                Assert.That(d.RigSha256, Is.EqualTo(Str(j, "derivedFromRigSha256")), who);

                var states = Obj(j, "STATES");
                CollectionAssert.AreEqual(states.Keys, d.States.Select(s => s.State), who + " states");
                foreach (TreeStateRow s in d.States)
                {
                    Assert.That(s.Shape, Is.EqualTo(Str(states[s.State], "shape")), who + " " + s.State);
                    Assert.That(s.WindShare, Is.EqualTo(Num(states[s.State], "wind_share")).Within(1e-6), who + " " + s.State);
                }

                var year = Obj(j, "YEAR");
                Assert.That(d.YearDays, Is.EqualTo((int)Num(year, "year_days")), who);
                Assert.That(d.TurnDays, Is.EqualTo(Num(year, "turn_days")).Within(1e-6), who);
                Assert.That(d.StaggerDays, Is.EqualTo(Num(year, "stagger_days")).Within(1e-6), who);
                var table = Arr(year, "table");
                Assert.That(d.Year.Length, Is.EqualTo(table.Count), who + " year rows");
                for (int i = 0; i < table.Count; i++)
                {
                    Assert.That(d.Year[i].State, Is.EqualTo(Str(table[i], "state")), who + " year " + i);
                    Assert.That(d.Year[i].FirstDay, Is.EqualTo(Num(table[i], "first_day")).Within(1e-6), who + " year " + i);
                }

                var stages = Obj(j, "STAGES");
                CollectionAssert.AreEqual(stages.Keys, d.Stages.Select(s => s.Stage), who + " stages");
                foreach (TreeStageRow st in d.Stages)
                {
                    string at = who + "/" + st.Stage;
                    var js = stages[st.Stage];
                    var sprite = Obj(js, "SPRITE");
                    Assert.That(st.Size, Is.EqualTo(Num(js, "size")).Within(1e-6), at);
                    Assert.That(st.SceneHeightM, Is.EqualTo(Num(js, "scene_height_m")).Within(1e-4), at);
                    Assert.That(st.TrueHeightM, Is.EqualTo(Num(js, "true_height_m")).Within(1e-4), at);
                    Assert.That(new[] { st.CellW, st.CellH }, Is.EqualTo(Arr(sprite, "cell_px").Select(v => (int)(double)v)), at + " cell");
                    Assert.That(new[] { st.PivotX, st.PivotY }, Is.EqualTo(Arr(sprite, "pivot_px").Select(v => (int)(double)v)), at + " pivot");
                    Assert.That(new[] { st.RestSheetW, st.RestSheetH }, Is.EqualTo(Arr(sprite, "rest_sheet_px").Select(v => (int)(double)v)), at + " sheet");
                    Assert.That(st.PadBelowPx, Is.EqualTo((int)Num(sprite, "pad_below_px")), at);
                    Assert.That(st.WindPadPx, Is.EqualTo((int)Num(sprite, "wind_pad_px")), at);
                    Assert.That(st.TrunkAnchor, Is.EqualTo(Num(sprite, "trunk_anchor")).Within(1e-6), at);
                    Assert.That(st.TrunkRadiusM, Is.EqualTo(Num(Obj(js, "TRUNK"), "r_m")).Within(1e-6), at);
                    Assert.That(st.TrunkFootRadiusM, Is.EqualTo(Num(Obj(js, "TRUNK"), "foot_r_m")).Within(1e-6), at);
                    var canopy = Obj(js, "CANOPY");
                    CollectionAssert.AreEqual(d.Shapes, st.Canopy.Select(c => c.Shape), at + " canopy shapes");
                    foreach (TreeCanopyRow c in st.Canopy)
                    {
                        var jc = canopy[c.Shape];
                        var rect = Arr(jc, "plan_rect_m").Select(v => (double)v).ToArray();
                        Assert.That(new double[] { c.PlanWestM, c.PlanEastM, c.PlanNorthM, c.PlanSouthM },
                            Is.EqualTo(rect).Within(1e-4), at + " " + c.Shape + " plan");
                        Assert.That(c.Foliage, Is.EqualTo(Bool(jc, "foliage")), at + " " + c.Shape);
                        Assert.That(c.BaseM, Is.EqualTo(Num(jc, "base_m")).Within(1e-4), at + " " + c.Shape);
                        Assert.That(c.TopM, Is.EqualTo(Num(jc, "top_m")).Within(1e-4), at + " " + c.Shape);
                        Assert.That(c.WalkUnder, Is.EqualTo(Bool(jc, "walk_under")), at + " " + c.Shape);
                    }
                }
            }
        }

        [Test]
        public void TheSidecars_WereWrittenFromTheRigOnDisk()
        {
            // Hash the rig with LF endings: a Windows checkout may hold it with CRLF.
            byte[] rig = Encoding.UTF8.GetBytes(ReadRepo(TreeKit6Catalog.RigScriptPath));
            string sha;
            using (var h = SHA256.Create())
                sha = string.Concat(h.ComputeHash(rig).Select(b => b.ToString("x2")));
            foreach (TreeSpeciesDef d in Defs)
                Assert.That(d.RigSha256, Is.EqualTo(sha), d.SpeciesKey + ": re-run the kit's `sidecars`, then tools/tree-pass-6/defs.mjs");
        }

        // =====================================================================================
        // the year
        // =====================================================================================

        [Test]
        public void SeasonFunction_AnswersAsTheRigDoes()
        {
            var byKey = Defs.ToDictionary(d => d.SpeciesKey, StringComparer.Ordinal);
            int seasons = 0, peaks = 0;
            foreach (string line in ReadRepo(GoldenPath).Split('\n'))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split(' ');
                TreeSpeciesDef d = byKey[p[1]];
                if (p[0] == "season")
                {
                    TreeSeasonSample s = d.SeasonAt(double.Parse(p[2], Inv), double.Parse(p[3], Inv));
                    Assert.That(s.State, Is.EqualTo(p[4]), line);
                    Assert.That(s.Shape, Is.EqualTo(p[5]), line);
                    Assert.That(s.From, Is.EqualTo(p[4]), line);
                    Assert.That(s.To, Is.EqualTo(p[6]), line);
                    Assert.That(s.Turn, Is.EqualTo(double.Parse(p[7], Inv)).Within(6e-5), line + " (the rig rounds to 4 places)");
                    Assert.That(s.WindShare, Is.EqualTo(double.Parse(p[8], Inv)).Within(1e-6), line);
                    seasons++;
                }
                else
                {
                    Assert.That(p[0], Is.EqualTo("peak"), line);
                    Assert.That(d.PeakVariant(double.Parse(p[2], Inv)), Is.EqualTo(int.Parse(p[3], Inv)), line);
                    peaks++;
                }
            }
            Assert.That(seasons, Is.EqualTo(SpeciesCount * Defs[0].YearDays * 5), "every species, every day, five trees");
            Assert.That(peaks, Is.GreaterThan(0));
        }

        [Test]
        public void YearTables_AreWellFormed()
        {
            foreach (TreeSpeciesDef d in Defs)
            {
                string who = d.SpeciesKey;
                Assert.That(d.Year.Length, Is.GreaterThan(0), who);
                Assert.That(d.Year[0].FirstDay, Is.EqualTo(0f), who + ": the table starts on day 0");
                for (int i = 1; i < d.Year.Length; i++)
                    Assert.That(d.Year[i].FirstDay, Is.GreaterThan(d.Year[i - 1].FirstDay), who + " row " + i);
                Assert.That(d.Year[d.Year.Length - 1].FirstDay, Is.LessThan(d.YearDays), who);
                foreach (TreeYearRow row in d.Year)
                    Assert.That(d.States.Any(s => s.State == row.State), Is.True, who + " names undeclared state " + row.State);
                foreach (TreeStateRow s in d.States)
                {
                    CollectionAssert.Contains(d.Shapes, s.Shape, who + " " + s.State);
                    CollectionAssert.Contains(d.RampRows, s.State, who + ": every state has its ramp row");
                    Assert.That(s.WindShare, Is.InRange(0f, 1f), who + " " + s.State);
                }
                foreach (string shape in d.Shapes) CollectionAssert.Contains(TreeKit6Catalog.ShapeKeys, shape, who);
                if (d.Evergreen) CollectionAssert.AreEqual(new[] { "full" }, d.Shapes, who + ": an evergreen has full only");
                Assert.That(d.PeakVariants == 1 || d.PeakVariants == 3, Is.True, who + " peak colours");
                Assert.That(d.RampRows.Count(r => r.Contains("/")), Is.EqualTo(d.PeakVariants == 1 ? 0 : 2 * (d.PeakVariants - 1)),
                    who + ": each extra peak colour adds a peak row and a fall row");
            }
        }

        // =====================================================================================
        // the sheets
        // =====================================================================================

        [Test]
        public void Stages_AreTheFourInOrder_PivotOnTheTrunkFoot_SheetsUnderTheImportCap()
        {
            foreach (TreeSpeciesDef d in Defs)
            {
                CollectionAssert.AreEqual(TreeKit6Catalog.StageKeys, d.Stages.Select(s => s.Stage), d.SpeciesKey);
                foreach (TreeStageRow s in d.Stages)
                {
                    string at = d.SpeciesKey + "/" + s.Stage;
                    Assert.That(s.RestSheetW, Is.EqualTo(s.CellW * d.Variants), at + ": four variants in one row");
                    Assert.That(s.RestSheetH, Is.EqualTo(s.CellH), at + ": the rest pose only");
                    Assert.That(Math.Max(s.RestSheetW, s.RestSheetH), Is.LessThanOrEqualTo(TreeKitCatalog.ImportSizeCap), at);
                    Assert.That(s.PivotY, Is.EqualTo(s.CellH - 1 - s.PadBelowPx), at + ": the pivot is a row above the pad, never the bottom row");
                    Assert.That(s.PivotX, Is.InRange(0, s.CellW - 1), at);
                    Assert.That(s.TrunkAnchor, Is.EqualTo((s.CellH - s.PivotY) / (double)s.CellH).Within(1e-4), at);
                }
            }
        }

        [Test]
        public void TheBake_Writes591Sheets_AndEveryOneFallsUnderTheTreeCasterClass()
        {
            var rules = AssetDatabase.LoadAssetAtPath<SunCasterRules>(SunCasterRulesPath);
            Assert.That(rules, Is.Not.Null, SunCasterRulesPath);
            var stems = Defs.SelectMany(TreeKit6Catalog.SheetStems).ToArray();
            int perShape = TreeKit6Catalog.Channels.Length * TreeKit6Catalog.StageKeys.Length;
            int expected = Defs.Sum(d => d.Shapes.Length * perShape + 1);
            Assert.That(stems.Length, Is.EqualTo(expected));
            Assert.That(stems.Length, Is.EqualTo(591), "the kit's own count: 580 sheets and eleven ramp tables");
            CollectionAssert.AllItemsAreUnique(stems);

            SunCasterClassRule tree = rules.Classes.Single(c => c.Id == TreeKit6Catalog.SunCasterClassId);
            Assert.That(tree.CastsGroundContact, Is.False, "trees throw no circular pool at the trunk");
            Assert.That(tree.CastsTrunkFoot, Is.True, "the narrow trunk-foot shade meets the ground");
            CollectionAssert.AreEquivalent(Defs.Select(d => d.SpeciesKey + "*"), tree.Names,
                "the tree class names exactly the pass 6 species");
            foreach (string stem in stems.Where(s => !s.EndsWith(TreeKit6Catalog.RampsSuffix, StringComparison.Ordinal)))
            {
                string sprite = stem + "_0";
                SunCasterClassRule first = rules.Classes.FirstOrDefault(
                    c => c.Names.Any(n => SunCasterRules.Matches(stem, n) || SunCasterRules.Matches(sprite, n)));
                Assert.That(first, Is.SameAs(tree), stem + " must fall under the tree class first");
            }
        }

        [Test]
        public void TextureMemory_IsTheKitsBudget()
        {
            string budget = ReadRepo(BudgetPath);
            // "11 species, mature: pass 4 132.87 MB (10 species)  ->  pass 6 ...": pass 4 has no apple
            Match mature = Regex.Match(budget, @"(\d+) species, mature: pass 4 ([0-9.]+) MB(?: \(\d+ species\))?\s+->\s+pass 6 ([0-9.]+) MB \(lean ([0-9.]+) MB\)");
            Match all = Regex.Match(budget, @"ALL FOUR STAGES[^:]*: pass 6 ([0-9.]+) MB \(lean ([0-9.]+) MB\)");
            Assert.That(mature.Success && all.Success, Is.True, BudgetPath + " changed its wording");
            Assert.That(int.Parse(mature.Groups[1].Value, Inv), Is.EqualTo(Defs.Length), "the budget counts every species");
            double Mb(Group g) => double.Parse(g.Value, Inv);
            // The kit prints two places, and its mature line leaves out the ramp tables (about 5.4 KB in all).
            const double printed = 0.01;

            var matureOnly = new[] { "mature" };
            double m = Defs.Sum(d => TreeKit6Catalog.TextureBytes(d, matureOnly)) / MiB;
            double mLean = Defs.Sum(d => TreeKit6Catalog.TextureBytes(d, matureOnly, lean: true)) / MiB;
            double a = Defs.Sum(d => TreeKit6Catalog.TextureBytes(d)) / MiB;
            double aLean = Defs.Sum(d => TreeKit6Catalog.TextureBytes(d, lean: true)) / MiB;
            Assert.That(m, Is.EqualTo(Mb(mature.Groups[3])).Within(printed), "mature, all channels");
            Assert.That(mLean, Is.EqualTo(Mb(mature.Groups[4])).Within(printed), "mature, lean");
            Assert.That(a, Is.EqualTo(Mb(all.Groups[1])).Within(printed), "all four stages");
            Assert.That(aLean, Is.EqualTo(Mb(all.Groups[2])).Within(printed), "all four stages, lean");
            Assert.That(m, Is.LessThan(Mb(mature.Groups[2])), "pass 6 at the stages the game imports costs less than pass 4");
        }

        // =====================================================================================
        // the colours
        // =====================================================================================

        static Dictionary<string, string> ReadGpl(string relative)
        {
            // "<r> <g> <b>\t<name ...> <HEX>": the hex is the last word, the rig key (tree set) the first.
            var tones = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in ReadRepo(relative).Split('\n'))
            {
                Match m = Regex.Match(line, @"^\s*(\d+)\s+(\d+)\s+(\d+)\s+(.+?)\s+([0-9A-Fa-f]{6})\s*$");
                if (!m.Success) continue;
                string hex = "#" + m.Groups[5].Value.ToUpperInvariant();
                string rgb = "#" + string.Concat(new[] { 1, 2, 3 }.Select(i => int.Parse(m.Groups[i].Value, Inv).ToString("X2")));
                Assert.That(rgb, Is.EqualTo(hex), relative + ": " + line);
                tones[m.Groups[4].Value.Split(' ')[0] + "|" + hex] = hex;
            }
            return tones;
        }

        [Test]
        public void TreeSet_IsTheRigs27Tones_ApartFromTheMaster_AndCoversEveryRamp()
        {
            var set = ReadGpl(TreeKit6Catalog.TreeSetPalettePath);
            var master = new HashSet<string>(ReadGpl(MasterPalettePath).Values, StringComparer.Ordinal);
            Assert.That(set.Count, Is.EqualTo(TreeKit6Catalog.TreeSetTones));

            string rig = ReadRepo(TreeKit6Catalog.RigScriptPath);
            Match ext = Regex.Match(rig, @"PALETTE_EXTENSION = \[([^\]]+)\]");
            Assert.That(ext.Success, Is.True, "the rig's tree set");
            string[] names = Regex.Matches(ext.Groups[1].Value, "'([a-z0-9]+)'").Cast<Match>().Select(x => x.Groups[1].Value).ToArray();
            Assert.That(names.Length, Is.EqualTo(TreeKit6Catalog.TreeSetTones));
            foreach (string n in names)
            {
                Match tone = Regex.Match(rig, "\\b" + n + ": '(#[0-9A-Fa-f]{6})'");
                Assert.That(tone.Success, Is.True, "rig tone " + n);
                string hex = tone.Groups[1].Value.ToUpperInvariant();
                Assert.That(set.ContainsKey(n + "|" + hex), Is.True, "the tree set holds " + n + " " + hex);
                Assert.That(master.Contains(hex), Is.False, n + " is a master tone, not a tree-set one");
            }

            var allowed = new HashSet<string>(set.Values.Concat(master), StringComparer.Ordinal);
            foreach (TreeSpeciesDef d in Defs)
            {
                var byState = Obj(Obj(Sidecar(d.SpeciesKey), "RAMPS"), "by_state");
                foreach (var row in byState)
                    foreach (var material in (Dictionary<string, object>)row.Value)
                        foreach (string tone in ((List<object>)material.Value).Cast<string>())
                            Assert.That(allowed.Contains(tone.ToUpperInvariant()), Is.True,
                                d.SpeciesKey + " " + row.Key + " " + material.Key + " uses " + tone + ", in neither palette");
            }
        }

        // =====================================================================================
        // pass 4 stays the kit the game draws
        // =====================================================================================

        [Test]
        public void Pass4_StaysTheLiveKit_Pass6BakesBesideIt()
        {
            Assert.That(TreeKitCatalog.RigScriptPath, Is.EqualTo(TreeKitCatalog.Pass4RigScriptPath));
            Assert.That(TreeKit6Catalog.SheetsRoot, Is.Not.EqualTo(TreeKitCatalog.TreesRoot));
            Assert.That(TreeKit6Catalog.SheetsRoot.StartsWith(TreeKitCatalog.TreesRoot, StringComparison.Ordinal), Is.False);
            foreach (string pre in TreeKit6Catalog.Prerequisites.Append(TreeKit6Catalog.RigScriptPath).Append(TreeKit6Catalog.BakeHarnessPath))
                Assert.That(File.Exists(Repo(pre)), Is.True, pre);
            StringAssert.Contains("globalThis." + TreeKit6Catalog.BakeHarnessGlobal, ReadRepo(TreeKit6Catalog.BakeHarnessPath));
            StringAssert.Contains("'" + TreeKit6Catalog.ContractFileName + "'", ReadRepo(TreeKit6Catalog.BakeHarnessPath));
        }
    }
}
