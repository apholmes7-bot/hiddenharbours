#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    // The St Peters tavern (owner, 2026-12-03): ONE instance of the tavern prefab under IslandShops, and its
    // seats and door-yard junction appended to the island's routine tables. Two named patches; nothing else in
    // the scene is touched, and a second plan on the patched scene changes nothing.
    public static partial class StPetersLayerRefresh
    {
        public const string TavernStep = "Tavern";
        public const string TavernRoutinesStep = "TavernRoutines";

        /// <summary>The tavern prefab as its file holds it: the GUID and the root's documents' ids.</summary>
        public sealed class TavernPrefabFacts
        {
            public string Path, Guid;
            public long GameObject, Transform, Interior, Shell;
            public float BaseOrder, OrderPerUnit;
            public int MinOrder, MaxOrder;

            /// <summary>The shell's y-sorted order at <paramref name="worldY"/>, by the prefab's own
            /// <see cref="HiddenHarbours.Art.YSortSprite"/> settings (what the component writes when the
            /// instance first draws in the editor).</summary>
            public int OrderAt(float worldY) =>
                HiddenHarbours.Art.YSortSprite.OrderFor(worldY, BaseOrder, OrderPerUnit, MinOrder, MaxOrder);

            public static TavernPrefabFacts Read(string projectRoot, string path)
            {
                string file = System.IO.Path.Combine(projectRoot, path);
                if (!File.Exists(file)) throw new Refusal($"{path} is not on disk; build the tavern prefab first.");
                Match guid = Regex.Match(File.ReadAllText(file + ".meta"), @"(?m)^guid: ([0-9a-f]{32})\s*$");
                if (!guid.Success) throw new Refusal($"{path}.meta has no guid.");
                SceneYaml prefab = SceneYaml.Parse(File.ReadAllText(file).Replace("\r\n", "\n"));
                Doc rootTr = prefab.Docs.Single(d => d.ClassId == TransformClass && !d.Stripped && d.FieldRef("m_Father") == 0);
                Doc go = prefab.Require(rootTr.FieldRef("m_GameObject"), path + "'s root");
                List<Doc> comps = prefab.ComponentsOf(go);
                Doc interior = comps.SingleOrDefault(d => d.IsScript("HiddenHarbours.World.BuildingInterior"))
                               ?? throw new Refusal($"{path}'s root carries no BuildingInterior.");
                Doc shell = comps.SingleOrDefault(d => d.ClassId == SpriteRendererClass)
                            ?? throw new Refusal($"{path}'s root carries no SpriteRenderer.");
                Doc ysort = comps.SingleOrDefault(d => d.IsScript("HiddenHarbours.Art.YSortSprite"))
                            ?? throw new Refusal($"{path}'s root carries no YSortSprite.");
                return new TavernPrefabFacts
                {
                    Path = path, Guid = guid.Groups[1].Value,
                    GameObject = go.FileId, Transform = rootTr.FileId, Interior = interior.FileId, Shell = shell.FileId,
                    BaseOrder = ParseFloat(ysort.Field("_baseOrder")),
                    OrderPerUnit = ParseFloat(ysort.Field("_orderPerUnit")),
                    MinOrder = ParseInt(ysort.Field("_minOrder")),
                    MaxOrder = ParseInt(ysort.Field("_maxOrder")),
                };
            }
        }

        /// <summary>One seat as the routine table writes it.</summary>
        public struct TavernStationRow
        {
            public string Id;
            public Vector2 Position;
            public float Heading;
            public string Why;
            /// <summary>0 for the barroom and backroom; 1 for the flat, whose rows also carry the way up.</summary>
            public int Storey;
            public Vector2[] StairApproach;
            public Vector2 StairHead;
            /// <summary>Ground-floor seats: the way across the room from the door, door end first, or null.</summary>
            public Vector2[] InsideWay;
        }

        /// <summary>
        /// The tavern instance under <see cref="StPetersShops.RootName"/>: the PrefabInstance (its name, place,
        /// room occupant and y-sorted order), its stripped root transform, and the stripped
        /// <see cref="BuildingInterior"/> the seats point at; and IslandShops' child list with it added.
        /// </summary>
        public static LayerPatch PlanTavernInstance(SceneYaml scene, TavernPrefabFacts prefab, string name, Vector2 at)
        {
            Doc root = scene.RootNamed(StPetersShops.RootName);
            Doc rootTr = scene.TransformOf(root);
            RequireIdentity(rootTr, StPetersShops.RootName);
            var patch = new LayerPatch(TavernStep, StPetersShops.RootName, root.FileId);
            var ids = new IdAllocator(scene);
            List<long> children = rootTr.FieldRefs("m_Children");

            Doc pi = null, piTr = null;
            foreach (long c in children)
            {
                Doc t = scene.Require(c, "an IslandShops child");
                if (!t.Stripped || ObjRef.Parse(t.Field("m_CorrespondingSourceObject")).Guid != prefab.Guid) continue;
                if (pi != null) throw new Refusal($"two instances of {prefab.Path} under {StPetersShops.RootName}.");
                piTr = t;
                pi = scene.Require(t.FieldRef("m_PrefabInstance"), "the tavern's prefab instance");
            }
            Doc piBi = pi == null ? null : scene.Docs.SingleOrDefault(d =>
                d.Stripped && d.ClassId == MonoBehaviourClass && d.FieldRef("m_PrefabInstance") == pi.FileId &&
                ObjRef.Parse(d.Field("m_CorrespondingSourceObject")).FileId == prefab.Interior);

            long piId = pi?.FileId ?? ids.Next($"{TavernStep}/{name}/PrefabInstance");
            long trId = piTr?.FileId ?? ids.Next($"{TavernStep}/{name}/Transform");
            long biId = piBi?.FileId ?? ids.Next($"{TavernStep}/{name}/BuildingInterior");
            long occupant = ShopOccupant(scene, children);

            string instance = TavernInstance(piId, rootTr.FileId, prefab, name, at, occupant, prefab.OrderAt(at.y));
            if (pi == null) patch.Add(instance, name + " (PrefabInstance)"); else patch.Edit(pi, instance, name + " (PrefabInstance)");
            string stripped = TavernStrippedTransform(trId, piId, prefab);
            if (piTr == null) patch.Add(stripped, name + "/Transform (stripped)"); else patch.Edit(piTr, stripped, name + "/Transform (stripped)");
            string bi = TavernStrippedInterior(biId, piId, prefab);
            if (piBi == null) patch.Add(bi, name + "/BuildingInterior (stripped)"); else patch.Edit(piBi, bi, name + "/BuildingInterior (stripped)");

            if (!children.Contains(trId))
            {
                var after = new List<long>(children) { trId };
                patch.Edit(rootTr, SetRefList(rootTr.Text, "m_Children", after), StPetersShops.RootName + "/Transform (the tavern joins its children)");
            }
            if (pi == null)
            {
                // With the shops, not at the file's end: a block another step wrote after IslandShops keeps its place.
                HashSet<long> mine = scene.SubtreeOf(root.FileId);
                for (int i = scene.Docs.Count - 1; i >= 0; i--)
                    if (mine.Contains(scene.Docs[i].FileId)) { patch.AddAfter = scene.Docs[i].FileId; break; }
                patch.Note(name, "the village tavern", $"one instance of {prefab.Path} at {At(at)}, door facing the road");
            }
            return patch.Seal(scene);
        }

        /// <summary>The room occupant every shop under IslandShops already names (the post office's), so the
        /// tavern's room re-binds to the same player.</summary>
        static long ShopOccupant(SceneYaml scene, IEnumerable<long> children)
        {
            foreach (long c in children)
            {
                Doc t = scene.Require(c, "an IslandShops child");
                if (t.Stripped) continue;
                Doc go = scene.Require(t.FieldRef("m_GameObject"), "an IslandShops child");
                Doc bi = scene.ComponentsOf(go).SingleOrDefault(d => d.IsScript("HiddenHarbours.World.BuildingInterior"));
                if (bi == null) continue;
                long occupant = bi.FieldRef("_occupant");
                if (occupant != 0) return occupant;
            }
            throw new Refusal($"no shop under {StPetersShops.RootName} names a room occupant to copy.");
        }

        static string TavernInstance(long id, long parent, TavernPrefabFacts prefab, string name, Vector2 at, long occupant, int order)
        {
            var records = new List<(long target, string path, string value, string reference)>
            {
                (prefab.GameObject, "m_Name", Plain(name), "{fileID: 0}"),
                (prefab.Transform, "m_LocalPosition.x", F(at.x), "{fileID: 0}"),
                (prefab.Transform, "m_LocalPosition.y", F(at.y), "{fileID: 0}"),
                (prefab.Transform, "m_LocalPosition.z", "0", "{fileID: 0}"),
                (prefab.Transform, "m_LocalRotation.w", "1", "{fileID: 0}"),
                (prefab.Transform, "m_LocalRotation.x", "0", "{fileID: 0}"),
                (prefab.Transform, "m_LocalRotation.y", "0", "{fileID: 0}"),
                (prefab.Transform, "m_LocalRotation.z", "0", "{fileID: 0}"),
                (prefab.Transform, "m_LocalEulerAnglesHint.x", "0", "{fileID: 0}"),
                (prefab.Transform, "m_LocalEulerAnglesHint.y", "0", "{fileID: 0}"),
                (prefab.Transform, "m_LocalEulerAnglesHint.z", "0", "{fileID: 0}"),
                (prefab.Shell, "m_SortingOrder", Int(order), "{fileID: 0}"),
                (prefab.Interior, "_occupant", "", $"{{fileID: {Id(occupant)}}}"),
            };
            var lines = new List<string>
            {
                $"--- !u!1001 &{Id(id)}", "PrefabInstance:", "  m_ObjectHideFlags: 0", "  serializedVersion: 2",
                "  m_Modification:", "    serializedVersion: 3", $"    m_TransformParent: {{fileID: {Id(parent)}}}", "    m_Modifications:",
            };
            foreach (var r in records.OrderBy(r => r.target))
            {
                lines.Add($"    - target: {{fileID: {Id(r.target)}, guid: {prefab.Guid}, type: 3}}");
                lines.Add("      propertyPath: " + r.path);
                lines.Add(r.value.Length == 0 ? "      value: " : "      value: " + r.value);
                lines.Add("      objectReference: " + r.reference);
            }
            lines.Add("    m_RemovedComponents: []");
            lines.Add("    m_RemovedGameObjects: []");
            lines.Add("    m_AddedGameObjects: []");
            lines.Add("    m_AddedComponents: []");
            lines.Add($"  m_SourcePrefab: {{fileID: 100100000, guid: {prefab.Guid}, type: 3}}");
            return string.Join("\n", lines);
        }

        static string TavernStrippedTransform(long id, long instance, TavernPrefabFacts prefab) => string.Join("\n",
            $"--- !u!4 &{Id(id)} stripped",
            "Transform:",
            $"  m_CorrespondingSourceObject: {{fileID: {Id(prefab.Transform)}, guid: {prefab.Guid}, type: 3}}",
            $"  m_PrefabInstance: {{fileID: {Id(instance)}}}",
            "  m_PrefabAsset: {fileID: 0}");

        static string TavernStrippedInterior(long id, long instance, TavernPrefabFacts prefab) => string.Join("\n",
            $"--- !u!114 &{Id(id)} stripped",
            "MonoBehaviour:",
            $"  m_CorrespondingSourceObject: {{fileID: {Id(prefab.Interior)}, guid: {prefab.Guid}, type: 3}}",
            $"  m_PrefabInstance: {{fileID: {Id(instance)}}}",
            "  m_PrefabAsset: {fileID: 0}",
            "  m_GameObject: {fileID: 0}",
            "  m_Enabled: 1",
            "  m_EditorHideFlags: 0",
            "  m_Script: {fileID: 11500000, guid: 6da83cde81fa407ebce1a31687d6c87a, type: 3}",
            "  m_Name: ",
            "  m_EditorClassIdentifier: HiddenHarbours.World::HiddenHarbours.World.BuildingInterior");

        /// <summary>The stripped <see cref="BuildingInterior"/> of the tavern instance named
        /// <paramref name="name"/> under IslandShops, or 0 when there is none.</summary>
        public static long TavernInteriorId(SceneYaml scene, TavernPrefabFacts prefab, string name)
        {
            foreach (Doc pi in scene.Docs.Where(d => d.ClassId == PrefabInstanceClass &&
                                                     ObjRef.Parse(d.Field("m_SourcePrefab")).Guid == prefab.Guid))
            {
                if (!pi.Text.Contains("      propertyPath: m_Name\n      value: " + name + "\n")) continue;
                Doc bi = scene.Docs.SingleOrDefault(d => d.Stripped && d.ClassId == MonoBehaviourClass &&
                                                         d.FieldRef("m_PrefabInstance") == pi.FileId &&
                                                         ObjRef.Parse(d.Field("m_CorrespondingSourceObject")).FileId == prefab.Interior);
                if (bi != null) return bi.FileId;
            }
            return 0;
        }

        /// <summary>
        /// The tavern's seats appended to (or, on a re-plan, rewritten in) the island's
        /// <see cref="RoutineStations"/>, every one pointing at the tavern's room; and its door-yard junction
        /// appended to <see cref="RoutineLanes"/> as a child of the green with no bends. Every other row and node
        /// is left exactly as it stands.
        /// </summary>
        public static LayerPatch PlanTavernRoutines(SceneYaml scene, long interior, IReadOnlyList<TavernStationRow> rows,
                                                    string laneNode, Vector2 laneAt, string parentNode)
        {
            if (interior == 0 || scene.Get(interior) == null) throw new Refusal("the tavern's room is not in the scene; plan the instance first.");
            Doc root = scene.RootNamed(StPetersRoutines.RootName);
            Doc rootTr = scene.TransformOf(root);
            RequireIdentity(rootTr, StPetersRoutines.RootName);
            var patch = new LayerPatch(TavernRoutinesStep, StPetersRoutines.RootName, root.FileId);

            // --- the seats
            Doc stationGo = scene.ChildNamed(rootTr, RoutineStations.ObjectName);
            Doc stations = scene.ComponentsOf(stationGo).Single(d => d.IsScript(typeof(RoutineStations).FullName));
            string[] block = WallFieldBlock(stations.Text, "_stations").Split('\n');
            if (block[0] != "  _stations:") throw new Refusal("RoutineStations' _stations is not a list.");
            var order = new List<string>();
            var text = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 1; i < block.Length;)
            {
                if (!block[i].StartsWith("  - Id: ", StringComparison.Ordinal)) throw new Refusal($"an unexpected station line: '{block[i]}'.");
                int end = i + 1;
                while (end < block.Length && !block[end].StartsWith("  - Id: ", StringComparison.Ordinal)) end++;
                string id = block[i].Substring(8);
                if (text.ContainsKey(id)) throw new Refusal("a duplicated station: " + id);
                order.Add(id);
                text[id] = string.Join("\n", block, i, end - i);
                i = end;
            }
            foreach (TavernStationRow row in rows)
            {
                string entry = string.Join("\n",
                    "  - Id: " + Plain(row.Id),
                    "    Position: " + Vec2Yaml(row.Position),
                    "    StandHeadingDegrees: " + F(row.Heading),
                    $"    Interior: {{fileID: {Id(interior)}}}",
                    "    LaneNodeName: " + Plain(laneNode),
                    "    Why: " + Plain(row.Why));
                // Round 8: an upstairs row says its storey and its way up (RoutineStationEntry's own field order).
                if (row.Storey > 0)
                    entry += "\n" + string.Join("\n",
                        new[] { "    Storey: " + row.Storey, "    StairApproach:" }
                            .Concat((row.StairApproach ?? new Vector2[0]).Select(p => "    - " + Vec2Yaml(p)))
                            .Concat(new[] { "    StairHead: " + Vec2Yaml(row.StairHead) }));
                // Promo clip 2: a ground-floor seat is walked to by the barroom's aisle, not through the tables.
                else if (row.InsideWay != null && row.InsideWay.Length > 0)
                    entry += "\n" + string.Join("\n",
                        new[] { "    InsideWay:" }.Concat(row.InsideWay.Select(p => "    - " + Vec2Yaml(p))));
                if (!text.ContainsKey(row.Id)) order.Add(row.Id);
                text[row.Id] = entry;
            }
            string stationBlock = "  _stations:\n" + string.Join("\n", order.Select(id => text[id]));
            patch.Edit(stations, WithWallFieldBlock(stations.Text, "_stations", stationBlock),
                       $"RoutineStations: the tavern's {rows.Count} seats");

            // --- the junction
            Doc laneGo = scene.ChildNamed(rootTr, RoutineLanes.ObjectName);
            Doc lanes = scene.ComponentsOf(laneGo).Single(d => d.IsScript(typeof(RoutineLanes).FullName));
            List<string> names = WallFieldBlock(lanes.Text, "_nodeNames").Split('\n').Skip(1).Select(l => l.Substring(4)).ToList();
            List<string> positions = WallFieldBlock(lanes.Text, "_nodePositions").Split('\n').ToList();
            int[] parents = Ints(lanes.Field("_nodeParents")), viaStart = Ints(lanes.Field("_viaStart")), viaCount = Ints(lanes.Field("_viaCount"));
            if (positions.Count != names.Count + 1 || parents.Length != names.Count || viaStart.Length != names.Count || viaCount.Length != names.Count)
                throw new Refusal("RoutineLanes' parallel lists disagree.");
            int parent = names.IndexOf(parentNode);
            if (parent < 0) throw new Refusal("RoutineLanes has no node " + parentNode);
            int at = names.IndexOf(laneNode);
            // The junction's via start is where the OTHER nodes' bends end, as the lane table's own builder counts
            // it (StPetersRoutines.BuildLaneTable), and never the count of lines under _via: the landing step's
            // rewrite leaves a stale tail line there that no node points at, and counting it put this node one
            // past the builder, so the landing step always had one edit left. Only the nodes BEFORE it count, as the
            // builder adds them in order: a node appended after it (Basil's door yard, 2026-12-15) owns a later slice.
            int viaTotal = 0;
            for (int i = 0; i < names.Count; i++)
                if (at < 0 || i < at) viaTotal = Math.Max(viaTotal, viaStart[i] + viaCount[i]);
            string l = lanes.Text;
            if (at < 0)
            {
                names.Add(laneNode);
                positions.Add("  - " + Vec2Yaml(laneAt));
                parents = parents.Concat(new[] { parent }).ToArray();
                viaStart = viaStart.Concat(new[] { viaTotal }).ToArray();
                viaCount = viaCount.Concat(new[] { 0 }).ToArray();
            }
            else
            {
                // Its bends are the lane table's (StPetersRoutines.BuildLaneTable, written by the village-life step): kept
                // as they stand, always the last slice of _via, which is where viaTotal puts its start.
                if (parents[at] != parent) throw new Refusal($"RoutineLanes' {laneNode} is not a child of {parentNode}.");
                positions[at + 1] = "  - " + Vec2Yaml(laneAt);
                viaStart[at] = viaTotal;
            }
            l = WithWallFieldBlock(l, "_nodePositions", string.Join("\n", positions));
            l = WithWallFieldBlock(l, "_nodeNames", "  _nodeNames:\n" + string.Join("\n", names.Select(n => "  - " + Plain(n))));
            l = SetField(l, "_nodeParents", Hex(parents));
            l = SetField(l, "_viaStart", Hex(viaStart));
            l = SetField(l, "_viaCount", Hex(viaCount));
            patch.Edit(lanes, l, $"RoutineLanes: the {laneNode} junction off {parentNode}");
            if (at < 0) patch.Note(laneNode, "a lane junction", $"at {At(laneAt)}, a child of {parentNode}, no bends");
            return patch.Seal(scene);
        }

        static int[] Ints(string hex)
        {
            if (hex == null || hex.Length % 8 != 0) throw new Refusal($"not a packed int list: '{hex}'.");
            var values = new int[hex.Length / 8];
            for (int i = 0; i < values.Length; i++)
            {
                var bytes = new byte[4];
                for (int b = 0; b < 4; b++) bytes[b] = byte.Parse(hex.Substring(i * 8 + b * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                values[i] = BitConverter.ToInt32(bytes, 0);
            }
            return values;
        }

        static string Hex(IEnumerable<int> values)
        {
            var sb = new StringBuilder();
            foreach (int v in values)
                foreach (byte b in BitConverter.GetBytes(v)) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }
    }
}
#endif
