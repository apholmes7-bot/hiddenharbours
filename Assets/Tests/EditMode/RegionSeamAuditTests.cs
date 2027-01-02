using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Reads committed Force Text and existing Defs; never opens, rebuilds or saves a scene.</summary>
    public class RegionSeamAuditTests
    {
        private static readonly string[] Scenes = { "EastWater", "Greywick", "NineMileCreek", "StPeters", "RicePoint", "Cumberland", "Greybox", "SouthWater", "FinnigansLanding" };
        private static readonly Dictionary<string, SceneYaml> Parsed = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> ScriptGuids = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> RegionScenes = Directory.GetFiles("Assets/_Project/Data/Regions", "*.asset")
            .ToDictionary(p => GuidOf(File.ReadAllText(p + ".meta")), p => AssetField(p, "SceneName"), StringComparer.Ordinal);

        private static SceneYaml Scene(string name)
        {
            if (!Parsed.TryGetValue(name, out var scene))
                Parsed[name] = scene = SceneYaml.Parse(File.ReadAllText($"Assets/_Project/Scenes/{name}.unity").Replace("\r\n", "\n"));
            return scene;
        }

        private static string AssetField(string path, string key)
            => Regex.Match(File.ReadAllText(path), @"^  " + Regex.Escape(key) + @":\s*([^\r\n]*)", RegexOptions.Multiline).Groups[1].Value.Trim();
        private static string GuidOf(string text) => Regex.Match(text ?? "", @"guid: ([0-9a-f]{32})").Groups[1].Value;
        private static string Value(Doc doc, string key) => (doc.Field(key) ?? "").Trim('"');
        private static string ScriptGuid(string name)
        {
            if (!ScriptGuids.TryGetValue(name, out var guid))
            {
                var files = Directory.GetFiles("Assets/_Project/Code", name + ".cs.meta", SearchOption.AllDirectories);
                Assert.That(files.Length, Is.EqualTo(1), name);
                ScriptGuids[name] = guid = GuidOf(File.ReadAllText(files[0]));
            }
            return guid;
        }
        private static bool IsScript(Doc doc, string name) => doc.ClassId == 114 && GuidOf(doc.Field("m_Script")) == ScriptGuid(name);
        private static Doc GameObject(SceneYaml scene, Doc component) => scene.Require(component.FieldRef("m_GameObject"), "component owner");
        private static IEnumerable<Doc> Scripts(string scene, string type) => Scene(scene).Docs.Where(d => IsScript(d, type));
        private static Doc Anchor(string scene) => Scripts(scene, "RegionAnchor").Single();

        private static bool Active(SceneYaml scene, Doc gameObject)
        {
            while (gameObject != null)
            {
                if (gameObject.Field("m_IsActive") != "1") return false;
                var transform = scene.TransformOf(gameObject);
                long parent = transform.FieldRef("m_Father");
                gameObject = parent == 0 ? null : GameObject(scene, scene.Require(parent, "parent transform"));
            }
            return true;
        }

        private static IEnumerable<Match> Named(Doc anchor) => Regex.Matches(anchor.Text,
            @"^  - Key: (.*?)\n    ArrivalPoint: (.*?)\n    DisembarkPoint: (.*?)$", RegexOptions.Multiline).Cast<Match>();

        private static List<RegionSeamEdge> ReadEdges()
        {
            var result = new List<RegionSeamEdge>();
            foreach (string name in Scenes)
            {
                var scene = Scene(name);
                foreach (var passage in Scripts(name, "RegionPassage"))
                {
                    var go = GameObject(scene, passage);
                    string objectName = Value(go, "m_Name"), key = Value(passage, "_arrivalKey");
                    RegionScenes.TryGetValue(GuidOf(passage.Field("_target")), out string target);
                    var policy = scene.Get(passage.FieldRef("_accessPolicy"));
                    var mode = objectName.Contains("route_91") ? RegionSeamMode.Road :
                        key == "bar" || (policy != null && IsScript(policy, "LandPassageAccess")) ? RegionSeamMode.Foot : RegionSeamMode.Sea;
                    var loader = scene.Get(passage.FieldRef("_loader"));
                    var bands = scene.ComponentsOf(go).Where(d => d.ClassId == 61).ToArray();
                    Assert.That(bands.Length, Is.EqualTo(1), name + "/" + objectName + " must have its audited box band");
                    bool enabled = Active(scene, go) && passage.Field("m_Enabled") == "1" &&
                        bands[0].Field("m_Enabled") == "1" && bands[0].Field("m_IsTrigger") == "1" &&
                        loader != null && IsScript(loader, "RegionSceneLoader");
                    result.Add(new RegionSeamEdge(name + "/" + objectName, name, target, key, mode, enabled));
                }
            }
            return result;
        }

        private static HashSet<string> BuildScenes() => new(Regex.Matches(File.ReadAllText("ProjectSettings/EditorBuildSettings.asset"),
            @"- enabled: 1\r?\n\s+path: Assets/_Project/Scenes/([^\r\n]+)\.unity").Cast<Match>().Select(m => m.Groups[1].Value), StringComparer.Ordinal);

        private static List<RegionSeamNode> ReadNodes()
        {
            var built = BuildScenes();
            var nodes = Scenes.Select(name => new RegionSeamNode(name, built.Contains(name),
                Named(Anchor(name)).Select(m => m.Groups[1].Value))).ToList();
            nodes.Add(new RegionSeamNode("WestWater", File.Exists("Assets/_Project/Scenes/WestWater.unity") && built.Contains("WestWater"), Array.Empty<string>()));
            return nodes;
        }
        private static RegionSeamGraph Graph() => new(ReadNodes(), ReadEdges());

        // Inventory, not permission to travel. Review the first-week design note before adding a route.
        private static readonly string[] DocumentedStPetersWaysOut =
        {
            "edge|West|region.nine_mile_creek",
            "edge|West|region.south_water",
            "edge|East|region.east_water",
            "passage|PassageToNineMileCreek|NineMileCreek|bar",
            "passage|PassageToWestWater|WestWater|st_peters",
            "passage|PassageToEastWater|EastWater|st_peters",
            "crossing|crossing.st_peters_nine_mile_creek_bar|region.nine_mile_creek",
            "opening|intro.arrival_sea|region.east_water",
        };

        [Test]
        public void StPetersWaysOut_EveryAuthoredRouteHasAFirstWeekAudit()
        {
            const string island = "region.st_peters";
            const string note = "docs/design/st-peters-ways-off-the-island.md";
            var actual = new List<string>();
            var map = WorldMap.LoadShipped();
            Assert.That(map, Is.Not.Null, "Cannot audit exits without the shipped world map");
            WorldFrame frame = map.BuildFrame();
            Assert.That(frame.TryGet(island, out RegionFrame home), Is.True, "St Peters must be in the map");
            foreach (RegionFrame other in frame.Regions)
                if (other.RegionId != island && WorldFrame.TryGetSeam(home, other, out RegionSeam seam))
                    actual.Add($"edge|{seam.EdgeOfA}|{other.RegionId}");

            // Include dormant legacy doors: an explicit Activate call bypasses their world-frame stand-down.
            foreach (Doc passage in Scripts("StPeters", "RegionPassage"))
            {
                RegionScenes.TryGetValue(GuidOf(passage.Field("_target")), out string target);
                actual.Add($"passage|{Value(GameObject(Scene("StPeters"), passage), "m_Name")}|" +
                           $"{target}|{Value(passage, "_arrivalKey")}");
            }

            // Crossings serve routines today, and can be traversed in either direction.
            foreach (string guid in AssetDatabase.FindAssets("t:RegionCrossingDef", new[] { "Assets" }))
            {
                var crossing = AssetDatabase.LoadAssetAtPath<RegionCrossingDef>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(crossing, Is.Not.Null, "Unreadable crossing " + guid);
                if (crossing.FromRegionId == island || crossing.ToRegionId == island)
                    actual.Add($"crossing|{crossing.Id}|" +
                               (crossing.FromRegionId == island ? crossing.ToRegionId : crossing.FromRegionId));
            }

            // The arrival is a direct scene load, outside the edge-crossing path.
            foreach (Doc opening in Scripts("StPeters", "ArrivalOpening"))
            {
                string path = AssetDatabase.GUIDToAssetPath(GuidOf(opening.Field("_seaOpening")));
                if (string.IsNullOrEmpty(path)) continue;
                var sea = AssetDatabase.LoadAssetAtPath<HiddenHarbours.App.ArrivalSeaDef>(path);
                Assert.That(sea, Is.Not.Null, "Unreadable arrival sea data " + path);
                Assert.That(sea.SeaRegion, Is.Not.Null, "Arrival sea data has no destination: " + path);
                actual.Add($"opening|{sea.Id}|{sea.SeaRegion.Id}");
            }

            // The text parser above sees scene components. Prefab-authored doors must also trigger review.
            foreach (string path in AssetDatabase.GetDependencies("Assets/_Project/Scenes/StPeters.unity", true)
                                                .Where(p => p.EndsWith(".prefab", StringComparison.Ordinal)))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, "Unreadable scene prefab " + path);
                foreach (var passage in prefab.GetComponentsInChildren<RegionPassage>(true))
                    actual.Add($"prefab-passage|{path}|{passage.name}");
                foreach (var opening in prefab.GetComponentsInChildren<HiddenHarbours.App.ArrivalOpening>(true))
                    actual.Add($"prefab-opening|{path}|{opening.name}");
            }

            string[] unknown = actual.Except(DocumentedStPetersWaysOut, StringComparer.Ordinal).ToArray();
            Assert.That(unknown, Is.Empty, "NEW way out of St Peters: " + string.Join(", ", unknown) +
                ". Audit its first-week gate in " + note + " before updating DocumentedStPetersWaysOut.");
            Assert.That(actual, Is.EquivalentTo(DocumentedStPetersWaysOut),
                "A documented St Peters route disappeared or was duplicated; reconcile " + note);
        }

        // Explicit expectations for the audited base; revise the design note with any accepted connection.
        private static readonly Dictionary<string, string[]> ExpectedEdges = new(StringComparer.Ordinal)
        {
            ["EastWater"] = new[] { "PassageToStPeters|StPeters|east_water|Sea|True" },
            ["Greywick"] = new[] { "PassageToCoddleCove|Greybox||Sea|True" },
            ["NineMileCreek"] = new[] { "PassageToWestWater|WestWater|nine_mile_creek|Sea|True", "PassageToStPeters|StPeters|bar|Foot|True", "PassageToCoddleCove|Greybox||Sea|True", "PassageToRicePointSea|RicePoint|nmc_sea|Sea|True", "PassageToRicePointStrand|RicePoint|nmc_strand|Foot|True" },
            ["StPeters"] = new[] { "PassageToNineMileCreek|NineMileCreek|bar|Foot|True", "PassageToWestWater|WestWater|st_peters|Sea|True", "PassageToEastWater|EastWater|st_peters|Sea|True" },
            ["RicePoint"] = new[] { "door.rpt_sea|NineMileCreek|rpt_sea|Sea|True", "door.rpt_route_91|NineMileCreek|rpt_route_91|Road|False", "door.rpt_strand|NineMileCreek|rpt_strand|Foot|True", "door.rpt_south_water|SouthWater|rice_point|Sea|True" },
            ["Cumberland"] = new[] { "door.cmb_route_91|NineMileCreek|cmb_route_91|Road|True", "door.cmb_north_beach|NineMileCreek|cmb_north_beach|Foot|True", "door.cmb_bay|NineMileCreek|cmb_bay|Sea|True" },
            ["Greybox"] = new[] { "PassageToPortGreywick|||Sea|True" },
            ["SouthWater"] = new[] { "PassageToRicePoint|RicePoint|south_water|Sea|True", "PassageToStPeters|StPeters|south_water|Sea|True", "PassageToEastWater|EastWater|south_water|Sea|True" },
            ["FinnigansLanding"] = Array.Empty<string>(),
        };

        private static readonly Dictionary<string, string[]> ExpectedKeys = new(StringComparer.Ordinal)
        {
            ["EastWater"] = new[] { "st_peters", "opening" },
            ["Greywick"] = Array.Empty<string>(),
            ["NineMileCreek"] = new[] { "bar", "rpt_sea", "rpt_strand" },
            ["StPeters"] = new[] { "east_water", "bar" },
            ["RicePoint"] = new[] { "nmc_sea", "nmc_strand", "nmc_route_91", "south_water" },
            ["Cumberland"] = new[] { "nmc_route_91", "nmc_north_beach", "nmc_bay" },
            ["Greybox"] = Array.Empty<string>(),
            ["SouthWater"] = new[] { "rice_point", "st_peters", "east_water" },
            ["FinnigansLanding"] = Array.Empty<string>(),
        };

        private static readonly Dictionary<string, string[]> ExpectedPoints = new(StringComparer.Ordinal)
        {
            ["EastWater"] = new[] { "default.boat|-316.0|0.0|0.0", "st_peters.boat|-316.0|0.0|0.0", "opening.boat|-220.0|0.0|0.0" },
            ["Greywick"] = new[] { "default.boat|7.0|0.0|0.0", "default.foot|2.0|0.0|0.0" },
            ["NineMileCreek"] = new[] { "default.boat|86.2|83.1|0.0", "default.foot|86.2|87.35|0.0", "bar.foot|338.0|-197.7|0.0", "rpt_sea.boat|-366.0|-262.5|0.0", "rpt_sea.foot|-366.0|-190.0|0.0", "rpt_strand.foot|-366.0|-196.0|0.0" },
            ["StPeters"] = new[] { "default.boat|234.35|-0.266548|0.0", "default.foot|232.35|3.633452|0.0", "east_water.boat|316.0|40.0|0.0", "bar.foot|-344.0|0.0|0.0" },
            ["RicePoint"] = new[] { "default.boat|-68.74|-126.4|0.0", "default.foot|-68.68|-122.6|0.0", "nmc_sea.boat|366.0|-162.5|0.0", "nmc_sea.foot|366.0|-90.0|0.0", "nmc_strand.foot|366.0|-96.0|0.0", "nmc_route_91.foot|366.0|-42.0|0.0", "south_water.boat|-46.0|-146.0|0.0", "south_water.foot|-56.0|-108.4|0.0" },
            ["Cumberland"] = new[] { "default.boat|210.25|-128.25|0.0", "default.foot|210.25|-125.25|0.0", "nmc_route_91.foot|-186.0|-266.0|0.0", "nmc_north_beach.foot|67.0|-266.0|0.0", "nmc_bay.boat|240.0|-266.0|0.0", "nmc_bay.foot|45.25|-266.0|0.0" },
            ["Greybox"] = new[] { "default.boat|-2.5|-13.5|0.0", "default.foot|0.0|-10.5|0.0" },
            ["SouthWater"] = new[] { "default.boat|250.0|536.0|0.0", "rice_point.boat|-900.0|536.0|0.0", "st_peters.boat|250.0|536.0|0.0", "east_water.boat|950.0|536.0|0.0" },
            ["FinnigansLanding"] = new[] { "default.boat|-180.0|-30.0|0.0", "default.foot|-402.0|-70.0|0.0" },
        };


        [TestCase("EastWater")]
        [TestCase("Greywick")]
        [TestCase("NineMileCreek")]
        [TestCase("StPeters")]
        [TestCase("RicePoint")]
        [TestCase("Cumberland")]
        [TestCase("Greybox")]
        [TestCase("SouthWater")]
        [TestCase("FinnigansLanding")]
        public void CommittedPassages_MatchTheDocumentedGraph(string name)
        {
            var actual = ReadEdges().Where(e => e.From == name).Select(e =>
                e.Id.Substring(name.Length + 1) + "|" + e.To + "|" + e.ArrivalKey + "|" + e.Mode + "|" + e.Enabled);
            Assert.That(actual.OrderBy(s => s, StringComparer.Ordinal), Is.EqualTo(ExpectedEdges[name].OrderBy(s => s, StringComparer.Ordinal)));
        }

        [TestCase("EastWater")]
        [TestCase("Greywick")]
        [TestCase("NineMileCreek")]
        [TestCase("StPeters")]
        [TestCase("RicePoint")]
        [TestCase("Cumberland")]
        [TestCase("Greybox")]
        [TestCase("SouthWater")]
        [TestCase("FinnigansLanding")]
        public void NamedArrivals_MatchTheDocumentedKeys(string name)
            => Assert.That(Named(Anchor(name)).Select(m => m.Groups[1].Value).OrderBy(s => s, StringComparer.Ordinal),
                Is.EqualTo(ExpectedKeys[name].OrderBy(s => s, StringComparer.Ordinal)));

        [TestCase("EastWater")]
        [TestCase("Greywick")]
        [TestCase("NineMileCreek")]
        [TestCase("StPeters")]
        [TestCase("RicePoint")]
        [TestCase("Cumberland")]
        [TestCase("Greybox")]
        [TestCase("SouthWater")]
        [TestCase("FinnigansLanding")]
        public void ArrivalTransforms_MatchTheDocumentedCoordinates(string name)
        {
            var scene = Scene(name);
            var anchor = Anchor(name);
            var points = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["default.boat"] = anchor.FieldRef("_arrivalPoint"), ["default.foot"] = anchor.FieldRef("_disembarkPoint")
            };
            foreach (var row in Named(anchor))
            {
                points[row.Groups[1].Value + ".boat"] = ParseRef(row.Groups[2].Value);
                points[row.Groups[1].Value + ".foot"] = ParseRef(row.Groups[3].Value);
            }
            Assert.That(points.Count(p => p.Value != 0), Is.EqualTo(ExpectedPoints[name].Length));
            foreach (string row in ExpectedPoints[name])
            {
                var cells = row.Split('|');
                Vector3 actual = WorldPosition(scene, points[cells[0]]);
                for (int axis = 0; axis < 3; axis++)
                    Assert.That(actual[axis], Is.EqualTo(float.Parse(cells[axis + 1], CultureInfo.InvariantCulture)).Within(0.0001f), name + "/" + cells[0]);
            }
        }

        private static float[] Numbers(string text) => Regex.Matches(text, @"[xyzw]: ([^,}]+)").Cast<Match>()
            .Select(m => float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).ToArray();
        private static Vector3 Vector(string text) { var n = Numbers(text); return new Vector3(n[0], n[1], n[2]); }
        private static Vector3 WorldPosition(SceneYaml scene, long id) => WorldPoint(scene, id, Vector3.zero);
        private static Vector3 WorldPoint(SceneYaml scene, long id, Vector3 local)
        {
            Vector3 result = local;
            for (long current = id; current != 0;)
            {
                var transform = scene.Require(current, "transform chain");
                var q = Numbers(transform.Field("m_LocalRotation"));
                result = Vector(transform.Field("m_LocalPosition")) + new Quaternion(q[0], q[1], q[2], q[3]) *
                    Vector3.Scale(Vector(transform.Field("m_LocalScale")), result);
                current = transform.FieldRef("m_Father");
            }
            return result;
        }

        [TestCase("EastWater")]
        [TestCase("Greywick")]
        [TestCase("NineMileCreek")]
        [TestCase("StPeters")]
        [TestCase("RicePoint")]
        [TestCase("Cumberland")]
        [TestCase("Greybox")]
        [TestCase("SouthWater")]
        [TestCase("FinnigansLanding")]
        public void ArrivalCentres_AreOutsideEveryEnabledPassageBand(string name)
        {
            var scene = Scene(name); var anchor = Anchor(name);
            var points = new List<long> { anchor.FieldRef("_arrivalPoint"), anchor.FieldRef("_disembarkPoint") };
            foreach (var arrival in Named(anchor))
            {
                points.Add(ParseRef(arrival.Groups[2].Value));
                points.Add(ParseRef(arrival.Groups[3].Value));
            }
            int checkedPairs = 0;
            foreach (var passage in Scripts(name, "RegionPassage"))
            {
                var go = GameObject(scene, passage);
                if (!Active(scene, go) || passage.Field("m_Enabled") != "1") continue;
                var transform = scene.TransformOf(go);
                foreach (var box in scene.ComponentsOf(go).Where(d => d.ClassId == 61 && d.Field("m_Enabled") == "1"))
                {
                    var size = Numbers(box.Field("m_Size")); var offset = Numbers(box.Field("m_Offset"));
                    var corners = (from x in new[] { -1, 1 } from y in new[] { -1, 1 }
                        select WorldPoint(scene, transform.FileId, new Vector3(offset[0] + x * size[0] / 2, offset[1] + y * size[1] / 2, 0))).ToArray();
                    float minX = corners.Min(p => p.x), maxX = corners.Max(p => p.x);
                    float minY = corners.Min(p => p.y), maxY = corners.Max(p => p.y);
                    foreach (long point in points.Where(id => id != 0))
                    {
                        var p = WorldPosition(scene, point);
                        Assert.That(p.x < minX || p.x > maxX || p.y < minY || p.y > maxY, Is.True,
                            name + "/" + go.Field("m_Name") + " contains arrival centre " + point);
                        checkedPairs++;
                    }
                }
            }
            Assert.That(checkedPairs, Is.EqualTo(ExpectedPoints[name].Length *
                ReadEdges().Count(e => e.From == name && e.Enabled)), "Every enabled band and authored centre was checked.");
        }

        [Test]
        public void NormalStart_OnlyReachesTheDocumentedSixBuiltScenes()
            => Assert.That(Graph().ReachableFrom("StPeters"), Is.EqualTo(new[] { "EastWater", "Greybox", "NineMileCreek", "RicePoint", "SouthWater", "StPeters" }));

        [Test]
        public void MissingNamedArrivals_AreCumberlandsKeysTheShutRicePointRoadAndTheSouthWatersTwoUnansweredDoors()
            => Assert.That(Graph().MissingNamedArrivals(), Is.EqualTo(new[] {
                "Cumberland/door.cmb_bay", "Cumberland/door.cmb_north_beach", "Cumberland/door.cmb_route_91", "RicePoint/door.rpt_route_91",
                "SouthWater/PassageToEastWater", "SouthWater/PassageToStPeters" }));

        [Test]
        public void UnavailableTargets_AreTwoWestWaterDoorsAndTheUnwiredGreyboxExit()
            => Assert.That(Graph().UnavailableTargets(), Is.EqualTo(new[] {
                "Greybox/PassageToPortGreywick", "NineMileCreek/PassageToWestWater", "StPeters/PassageToWestWater" }));

        [Test]
        public void UnpairedLiveEdges_AreCumberlandTheTwoCoveEntriesAndTheSouthWatersTwoUnansweredDoors()
            => Assert.That(Graph().UnpairedEdges(), Is.EqualTo(new[] {
                "Cumberland/door.cmb_bay", "Cumberland/door.cmb_north_beach", "Cumberland/door.cmb_route_91",
                "Greywick/PassageToCoddleCove", "NineMileCreek/PassageToCoddleCove",
                "SouthWater/PassageToEastWater", "SouthWater/PassageToStPeters" }));

        [Test]
        public void TheSouthWater_IsReachedThroughRicePointsChannelMouth_AndNoOtherDoorYet()
        {
            Assert.That(Graph().ReachableFrom("StPeters"), Does.Contain("SouthWater"));
            Assert.That(Graph().ReachableFrom("SouthWater"), Is.EqualTo(new[] {
                "EastWater", "Greybox", "NineMileCreek", "RicePoint", "SouthWater", "StPeters" }));
            // Rice Point opened its half; St Peters and the East Water have not, so one door leads in.
            Assert.That(ReadEdges().Where(e => e.To == "SouthWater").Select(e => e.Id + "|" + e.ArrivalKey + "|" + e.Mode + "|" + e.Enabled),
                Is.EqualTo(new[] { "RicePoint/door.rpt_south_water|rice_point|Sea|True" }));
        }

        [Test]
        public void BuildAndIdentityFacts_MatchTheAudit()
        {
            foreach (string scene in Scenes) Assert.That(BuildScenes().Contains(scene), Is.True, scene);
            Assert.That(BuildScenes().Contains("WestWater"), Is.False);
            Assert.That(File.Exists("Assets/_Project/Scenes/WestWater.unity"), Is.False);
            Assert.That(RegionScenes.Values.OrderBy(s => s, StringComparer.Ordinal), Is.EqualTo(new[] {
                "Cumberland", "EastWater", "FinnigansLanding", "Greybox", "NineMileCreek", "RicePoint", "SouthWater", "StPeters", "WestWater" }));
            Assert.That(Anchor("Greywick").Field("_regionId"), Is.EqualTo(SaveMigration.RenamedRegionFrom));
            Assert.That(Anchor("NineMileCreek").Field("_regionId"), Is.EqualTo(SaveMigration.RenamedRegionTo));
        }

        [Test]
        public void Opening_ReusesTheEastWaterAndHomeNamedArrivals()
        {
            const string path = "Assets/_Project/Data/Intro/ArrivalSea.asset";
            Assert.That(RegionScenes[GuidOf(AssetField(path, "SeaRegion"))], Is.EqualTo("EastWater"));
            Assert.That(RegionScenes[GuidOf(AssetField(path, "HomeRegion"))], Is.EqualTo("StPeters"));
            Assert.That(AssetField(path, "OpeningArrivalKey"), Is.EqualTo("opening"));
            Assert.That(AssetField(path, "HomeArrivalKey"), Is.EqualTo("east_water"));
            Assert.That(GuidOf(Scripts("StPeters", "ArrivalOpening").Single().Field("_seaOpening")), Is.EqualTo(GuidOf(File.ReadAllText(path + ".meta"))));
        }

        [Test]
        public void ReferencedPrefabs_CannotHideAdditionalTravelComponents()
        {
            var paths = Directory.GetFiles("Assets", "*.prefab.meta", SearchOption.AllDirectories)
                .ToDictionary(p => GuidOf(File.ReadAllText(p)), p => p.Substring(0, p.Length - 5), StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var pending = new Queue<string>(Scenes.SelectMany(s => Scene(s).Docs)
                .Where(d => d.ClassId == 1001).Select(d => GuidOf(d.Field("m_SourcePrefab"))));
            while (pending.Count > 0)
            {
                string guid = pending.Dequeue();
                if (!seen.Add(guid)) continue;
                Assert.That(paths.ContainsKey(guid), Is.True, "Resolve prefab before accepting the graph: " + guid);
                var prefab = SceneYaml.Parse(File.ReadAllText(paths[guid]).Replace("\r\n", "\n"));
                foreach (var doc in prefab.Docs)
                {
                    Assert.That(IsScript(doc, "RegionPassage") || IsScript(doc, "RegionAnchor") || IsScript(doc, "RegionSceneLoader"),
                        Is.False, "A new prefab travel component needs inclusion in the audit: " + paths[guid]);
                    if (doc.ClassId == 1001) pending.Enqueue(GuidOf(doc.Field("m_SourcePrefab")));
                }
            }
            // Named, not counted, so a new source shows up here by name. NMC H9 retired the old Route 91 forecourt
            // with every document under it, and with it the eight station kit prefab sources only that forecourt
            // instanced (sign, store, store interior, canopy, island, road dispenser, two fill ports); the new
            // forecourt is written as scene rows, not prefab instances. That left the nav buoy, the dock dispenser
            // and the three bridge and culvert prefabs. The first two wash stations (washrooms plan section 3) add
            // the washstand and the wharf shower: a sprite, a collider and a WashStationPoint, no travel component.
            // The NMC building shells add the community hall and the fish plant: seamless interiors (a
            // BuildingInterior, sprites, YSort, wall colliders, and on the plant the outside kit's set-piece
            // placements), no nested prefab and no travel component. The two wholesalers (ruling 11-16) are the
            // same kind of shell: a BuildingInterior, sprites, YSort and wall colliders. Ginny's ground-floor
            // bathroom (kitchens and bathrooms plan, R1) adds the indoor shower and the toilet (its basin is the
            // washstand again): greybox sprites, a collider on the toilet, and a WashStationPoint or a SitPoint,
            // no travel component. The player's storage (owner 11-17) adds Ginny's rod rack and gear locker (a
            // sprite, a collider, a YSortSprite and a StowageRack each) and the camper's shore power lead (sprites
            // and transforms only): no nested prefab and no travel component. The two wholesalers' staff fixtures
            // (N1a) nest the toilet, the washstand and the kitchen microwave in their shells: the microwave adds
            // a CookingStationFixture and its art, no travel component. The community hall's kitchen and washroom
            // (N1b) nest the fridge (a KitchenStoreFixture, its art and a cabinet collider), the kitchen sink (a
            // WashStationPoint, its art and a collider) and the cook stove (a CookingStationFixture and its art)
            // beside the toilet and the washstand: no travel component. Ginny's kitchen run adds the prep counter,
            // the stove and the microwave: sprites and a CookingStationFixture each, no collider, no travel component;
            // its kitchen sink (a WashStationPoint) and fridge (a KitchenStoreFixture) add art and a footprint collider.
            // Basil's dory on the St Peters slip (mend and launch) adds the slip dory: a SlipDory, a DoryMendingStation,
            // a sprite with a YSortSprite and a collider, no nested prefab and no travel component.
            // The St Peters tavern (owner 2026-12-03) is a seamless-interior shell like the NMC ones: a
            // BuildingInterior, sprites, YSort, wall colliders, its door, lamps and front, no nested prefab
            // and no travel component.
            // The creek's three houses for sale (the saltbox on Shore Lane, the centre-gable house, the hip-roof
            // bungalow) are the same kind of shell as the wholesalers: a BuildingInterior, sprites, YSortSprites, wall
            // colliders and a PropertyBoundary on the yard, no nested prefab and no travel component.
            // The St Peters island yard adds the hen yard (a HenRun and three sprites with a YSortSprite and a footprint
            // collider each), the fuel shed and the kitchen garden (a sprite, a YSortSprite and a footprint collider,
            // the garden also a GardenBed): no nested prefab and no travel component.
            // The St Peters light station stands its keepers' house and tower as walk-in rooms: seamless-interior
            // shells (a BuildingInterior, sprites, YSort, wall colliders, the house's shut side door), no travel
            // component. The house nests its kitchen and bathroom fixtures, which brings in the bath (a
            // WashStationPoint and its appliance art): no travel component. Re-counted: 29 sources to 32.
            // The keel-up dory in the Whelps cottage yard adds one source: a sprite, a YSortSprite and a polygon
            // collider, no nested prefab and no travel component. Re-counted: 33.
            // The main street's chandlery and post office (keyscene.nmc_main_street) are two more seamless-interior
            // shells like the wholesalers: a BuildingInterior, sprites, YSort and wall colliders, no nested prefab and
            // no travel component. Re-counted: 35.
            // The St Peters tavern street adds eight: the woodshed and the net loft (a sprite, a YSortSprite and a
            // footprint collider), the cedar (a tree: sprite, sorter, trunk anchor, reflection, shadow), four yard props
            // (a sprite and a YSortSprite) and the washroom kit's outhouse (a seat, its door art and a collider): no
            // nested prefab and no travel component. Re-counted: 43.
            // Its stage 2 adds three: Basil's house (the white gable's shell with its rooms, walls and his bed stood
            // under it: a BuildingInterior, sprites, YSort and wall colliders, like the light keepers' house), an anchor
            // and sawhorses (a sprite and a YSortSprite): no nested prefab and no travel component. Re-counted: 46.
            // Its stage 3 adds ten: Basil's stone walk (a floor sprite), two hedge runs (a sorted, shadowed sprite per
            // cell and one collider band), four flower clumps and the wall bed (a sprite), the apple tree (a sprite, a
            // sorter, a shadow and its season pictures) and the smokehouse (a sprite, a YSortSprite and a footprint
            // collider): no nested prefab and no travel component. Re-counted: 56.
            // The kit's apple tree is replaced by the pass-6 old apple (a sprite on the stepped material, a sorter, its
            // TreeStateRenderer, a shadow, a reflection and a trunk collider): no nested prefab and no travel
            // component. One for one: 56.
            // The tavern doorstep walk adds one floor sprite with no nested prefab or travel component (57).
            // The city is reached over the map's edge alone, so its scene has no passage. It adds its road bridge: a RoadBridge, two
            // sprites, their lamps and four edge colliders, no nested prefab and no travel component (58).
            // Its buildings stand a prefab to a street row: per building a sprite, a YSortSprite, a footprint collider, its lit
            // glass, window pools and lamps, no nested prefab and no travel component (61).
            // What stands in its streets is five more: lamps, market, square and waterside pieces (as the buildings), and its
            // trees (as the old apple). No nested prefab and no travel component (66).
            // The Big Pot at St Peters: a front, its room and furniture (sprites, sorters, footprint colliders), its lamps and
            // smoke, a BuildingInterior and a CafeHouse. No nested prefab and no travel component (67).
            Assert.That(seen.Select(g => paths[g].Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal), Is.EqualTo(new[] {
                "Assets/_Project/Prefabs/Boats/SlipDory.prefab",
                "Assets/_Project/Prefabs/Bridges/CampBrookBridge.prefab",
                "Assets/_Project/Prefabs/Bridges/CampPondCulvert.prefab",
                "Assets/_Project/Prefabs/Bridges/FinnigansRoadBridge.prefab",
                "Assets/_Project/Prefabs/Bridges/Route91RiverBridge.prefab",
                "Assets/_Project/Prefabs/Buildings/Finnigans/FinnigansBackRow.prefab",
                "Assets/_Project/Prefabs/Buildings/Finnigans/FinnigansFrontRow.prefab",
                "Assets/_Project/Prefabs/Buildings/Finnigans/FinnigansLamps.prefab",
                "Assets/_Project/Prefabs/Buildings/Finnigans/FinnigansMarket.prefab",
                "Assets/_Project/Prefabs/Buildings/Finnigans/FinnigansSquare.prefab",
                "Assets/_Project/Prefabs/Buildings/Finnigans/FinnigansTrees.prefab",
                "Assets/_Project/Prefabs/Buildings/Finnigans/FinnigansUpperStreet.prefab",
                "Assets/_Project/Prefabs/Buildings/Finnigans/FinnigansWaterside.prefab",
                "Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcBoatGearWholesaler.prefab",
                "Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcChandlery.prefab",
                "Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcCommunityHall.prefab",
                "Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcFishPlant.prefab",
                "Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcFishingGearWholesaler.prefab",
                "Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcHouseCentreGable.prefab",
                "Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcHouseHipBungalow.prefab",
                "Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcHouseShoreLaneSaltbox.prefab",
                "Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcPostOffice.prefab",
                "Assets/_Project/Prefabs/Buildings/StPeters/BigPot.prefab",
                "Assets/_Project/Prefabs/Buildings/StPeters/Tavern.prefab",
                "Assets/_Project/Prefabs/Decor/IslandYard/IslandYard_DoryKeelUp.prefab",
                "Assets/_Project/Prefabs/Decor/IslandYard/IslandYard_FuelShed.prefab",
                "Assets/_Project/Prefabs/Decor/IslandYard/IslandYard_HenYard.prefab",
                "Assets/_Project/Prefabs/Decor/IslandYard/IslandYard_KitchenGarden.prefab",
                // Hall Square grounds (58th source). Art, seasonal state and colliders only.
                // Reviewed with no nested prefab, passage, travel anchor or loader.
                "Assets/_Project/Prefabs/Decor/IslandYard/StPetersHallGrounds.prefab",
                "Assets/_Project/Prefabs/Decor/NavBuoy.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_basil_anchor.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_basil_house.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_basil_sawhorses.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_flower_bed_wall.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_flowers_basil_e.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_flowers_basil_w.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_flowers_smoke_e.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_flowers_smoke_w.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_hedge_road_e.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_hedge_road_w.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_menu_board.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_net_loft.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_old_apple.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_planter_corner.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_planter_door.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_smokehouse.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_walk_basil.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_walk_tavern.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_white_cedar.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_woodpile.prefab",
                "Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_woodshed.prefab",
                "Assets/_Project/Prefabs/GasStation/dispenser_sDock.prefab",
                "Assets/_Project/Prefabs/LightStation/LightKeepersHouse.prefab",
                "Assets/_Project/Prefabs/LightStation/LightTower.prefab",
                "Assets/_Project/Prefabs/Props/Kitchen/Fridge.prefab",
                "Assets/_Project/Prefabs/Props/Kitchen/KitchenSink.prefab",
                "Assets/_Project/Prefabs/Props/Kitchen/Microwave.prefab",
                "Assets/_Project/Prefabs/Props/Kitchen/PrepCounter.prefab",
                "Assets/_Project/Prefabs/Props/Kitchen/Stove.prefab",
                "Assets/_Project/Prefabs/Props/Storage/CamperShoreLead.prefab",
                "Assets/_Project/Prefabs/Props/Storage/GinnyGearLocker.prefab",
                "Assets/_Project/Prefabs/Props/Storage/GinnyRodRack.prefab",
                "Assets/_Project/Prefabs/Washrooms/Bath.prefab",
                "Assets/_Project/Prefabs/Washrooms/Outhouse.prefab",
                "Assets/_Project/Prefabs/Washrooms/Shower.prefab",
                "Assets/_Project/Prefabs/Washrooms/Toilet.prefab",
                "Assets/_Project/Prefabs/Washrooms/WashStand.prefab",
                "Assets/_Project/Prefabs/Washrooms/WharfShower.prefab",
            }), "Audit every referenced prefab, including nested sources.");
        }

        [Test]
        public void GraphResults_AreIndependentOfInputEnumerationOrder()
        {
            var nodes = ReadNodes(); var edges = ReadEdges();
            var first = new RegionSeamGraph(nodes, edges);
            nodes.Reverse(); edges.Reverse();
            var second = new RegionSeamGraph(nodes, edges);
            Assert.That(second.ReachableFrom("StPeters"), Is.EqualTo(first.ReachableFrom("StPeters")));
            Assert.That(second.MissingNamedArrivals(), Is.EqualTo(first.MissingNamedArrivals()));
            Assert.That(second.UnavailableTargets(), Is.EqualTo(first.UnavailableTargets()));
            Assert.That(second.UnpairedEdges(), Is.EqualTo(first.UnpairedEdges()));
        }

        [Test]
        public void MissingArrival_StillTransfersStructurallyButIsReported()
        {
            var nodes = new[] { new RegionSeamNode("a", true, new[] { "BACK" }), new RegionSeamNode("b", true, Array.Empty<string>()) };
            var edges = new[] { new RegionSeamEdge("out", "a", "b", "missing", RegionSeamMode.Foot, true),
                new RegionSeamEdge("back", "b", "a", "back", RegionSeamMode.Foot, true) };
            var graph = new RegionSeamGraph(nodes, edges);
            Assert.That(graph.ReachableFrom("a"), Is.EqualTo(new[] { "a", "b" }));
            Assert.That(graph.MissingNamedArrivals(), Is.EqualTo(new[] { "out" }));
            Assert.That(graph.UnpairedEdges(), Is.Empty);
        }

        [Test]
        public void ClosedAndUnavailableTargets_DoNotBecomeReachable()
        {
            var nodes = new[] { new RegionSeamNode("a", true, null), new RegionSeamNode("b", true, null), new RegionSeamNode("c", false, null) };
            var graph = new RegionSeamGraph(nodes, new[] {
                new RegionSeamEdge("closed", "a", "b", "", RegionSeamMode.Road, false),
                new RegionSeamEdge("unbuilt", "a", "c", "", RegionSeamMode.Sea, true) });
            Assert.That(graph.ReachableFrom("a"), Is.EqualTo(new[] { "a" }));
            Assert.That(graph.ReachableFrom("c"), Is.Empty);
            Assert.That(graph.ReachableFrom("unknown"), Is.Empty);
            Assert.That(graph.UnavailableTargets(), Is.EqualTo(new[] { "unbuilt" }));
        }
    }
}
