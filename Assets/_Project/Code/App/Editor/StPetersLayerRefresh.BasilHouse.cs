#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Basil's house in the island's routine tables</b> (the tavern street, stage 2): his home station inside the
    /// house, appended to <see cref="RoutineStations"/> and pointing at the house's stripped room, and his door-yard
    /// junction appended to <see cref="RoutineLanes"/> with its bends down to the road and along it. The second half of
    /// the tavern street step (<see cref="RunTavernStreet"/>), planned on the scene after the pieces stand.
    ///
    /// <para>Every value is <see cref="StPetersRoutines"/>' own: the row is the one <c>BuildStations</c> makes for
    /// <see cref="StPetersRoutines.StationHomeBasil"/>, the node and its bends are <c>BuildLaneTable</c>'s. Every other
    /// row and node is left exactly as it stands, and a second plan on the result is empty.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string BasilHouseRoutinesStep = "BasilHouseRoutines";

        /// <summary>The house instance's stripped room under the tavern street root, or 0 when it is not standing.</summary>
        public static long BasilHouseInteriorId(SceneYaml scene)
        {
            IslandYardSiteDef site = PlacedTavernStreetSites().SingleOrDefault(s => s.ObjectName == StPetersBasilHouse.Name);
            if (site == null) return 0;
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(site.Prefab));
            foreach (Doc pi in scene.Docs.Where(d => d.ClassId == PrefabInstanceClass &&
                                                     ObjRef.Parse(d.Field("m_SourcePrefab")).Guid == guid))
            {
                Doc bi = scene.Docs.SingleOrDefault(d => d.Stripped && d.ClassId == MonoBehaviourClass &&
                                                         d.FieldRef("m_PrefabInstance") == pi.FileId);
                if (bi != null) return bi.FileId;
            }
            return 0;
        }

        /// <summary>The patch over <paramref name="sceneText"/> that adds (or re-writes) his home row and his junction.</summary>
        public static LayerPatch PlanBasilHouseRoutines(string sceneText)
        {
            SceneYaml scene = SceneYaml.Parse(sceneText);
            long interior = BasilHouseInteriorId(scene);
            if (interior == 0) throw new Refusal($"{BasilHouseRoutinesStep}: Basil's house is not standing; plan the tavern street pieces first.");
            Doc root = scene.RootNamed(StPetersRoutines.RootName);
            Doc rootTr = scene.TransformOf(root);
            RequireIdentity(rootTr, StPetersRoutines.RootName);
            var patch = new LayerPatch(BasilHouseRoutinesStep, StPetersRoutines.RootName, root.FileId);

            // --- his home row
            InteriorFootprint room = StPetersBasilHouse.Footprint();
            Vector2 inside = StPetersBasilHouse.HomeStand;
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
            string homeId = StPetersRoutines.StationHomeBasil;
            if (!text.ContainsKey(homeId)) order.Add(homeId);
            text[homeId] = string.Join("\n",
                "  - Id: " + Plain(homeId),
                "    Position: " + Vec2Yaml(inside),
                "    StandHeadingDegrees: " + F(StPetersRoutines.HeadingTo(room.DoorWorld, inside)),
                $"    Interior: {{fileID: {Id(interior)}}}",
                "    LaneNodeName: " + Plain(StPetersRoutines.LaneBasilHouse),
                "    Why: " + Plain(StPetersBasilHouse.HomeWhy));
            patch.Edit(stations, WithWallFieldBlock(stations.Text, "_stations", "  _stations:\n" + string.Join("\n", order.Select(id => text[id]))),
                       "RoutineStations: Basil's home in his own house");

            // --- his junction, with the lane table's own bends
            StPetersRoutines.LaneTable table = StPetersRoutines.BuildLaneTable();
            int want = table.IndexOf(StPetersRoutines.LaneBasilHouse);
            if (want < 0) throw new Refusal("the lane table has no " + StPetersRoutines.LaneBasilHouse);
            string parentName = table.Names[table.Parents[want]];
            Vector2[] bends = table.Via.Skip(table.ViaStart[want]).Take(table.ViaCount[want]).ToArray();

            Doc laneGo = scene.ChildNamed(rootTr, RoutineLanes.ObjectName);
            Doc lanes = scene.ComponentsOf(laneGo).Single(d => d.IsScript(typeof(RoutineLanes).FullName));
            List<string> names = WallFieldBlock(lanes.Text, "_nodeNames").Split('\n').Skip(1).Select(l => l.Substring(4)).ToList();
            List<string> positions = WallFieldBlock(lanes.Text, "_nodePositions").Split('\n').ToList();
            List<string> via = WallFieldBlock(lanes.Text, "_via").Split('\n').ToList();
            int[] parents = Ints(lanes.Field("_nodeParents")), viaStart = Ints(lanes.Field("_viaStart")), viaCount = Ints(lanes.Field("_viaCount"));
            if (positions.Count != names.Count + 1 || parents.Length != names.Count || viaStart.Length != names.Count || viaCount.Length != names.Count)
                throw new Refusal("RoutineLanes' parallel lists disagree.");
            int parent = names.IndexOf(parentName);
            if (parent < 0) throw new Refusal("RoutineLanes has no node " + parentName);
            int at = names.IndexOf(StPetersRoutines.LaneBasilHouse);
            if (at >= 0 && at != names.Count - 1)
            {
                // Nodes appended after his (the households, 2026-12-19): the scene's tree must then be the table's own,
                // node for node, and his junction is re-written as the whole table writes it (VillageLifeLanes' way),
                // which leaves a settled scene byte for byte as it stands.
                if (!names.SequenceEqual(table.Names))
                    throw new Refusal($"RoutineLanes' {StPetersRoutines.LaneBasilHouse} is not its last node, and the nodes after it are not the lane table's.");
                string whole = DockVectorArray(lanes.Text, "_nodePositions", table.Positions);
                whole = DockVectorArray(whole, "_via", table.Via);
                whole = SetField(whole, "_nodeParents", Hex(table.Parents));
                whole = SetField(whole, "_viaStart", Hex(table.ViaStart));
                whole = SetField(whole, "_viaCount", Hex(table.ViaCount));
                patch.Edit(lanes, whole, $"RoutineLanes: the {StPetersRoutines.LaneBasilHouse} junction, as the lane table lays it");
                return patch.Seal(scene);
            }
            // As PlanTavernRoutines counts it: where the OTHER nodes' bends end. His slice is the tail of _via, so the
            // stale line the landing step leaves there is overwritten, and a re-plan writes the same tail again.
            int viaTotal = 0;
            for (int i = 0; i < names.Count; i++)
                if (at < 0 || i < at) viaTotal = Math.Max(viaTotal, viaStart[i] + viaCount[i]);
            if (via.Count - 1 < viaTotal) throw new Refusal("RoutineLanes' _via is shorter than its nodes' bends.");
            if (at < 0)
            {
                names.Add(StPetersRoutines.LaneBasilHouse);
                positions.Add("");
                parents = parents.Concat(new[] { parent }).ToArray();
                viaStart = viaStart.Concat(new[] { 0 }).ToArray();
                viaCount = viaCount.Concat(new[] { 0 }).ToArray();
                at = names.Count - 1;
            }
            else if (parents[at] != parent) throw new Refusal($"RoutineLanes' {StPetersRoutines.LaneBasilHouse} is not a child of {parentName}.");
            positions[at + 1] = "  - " + Vec2Yaml(table.Positions[want]);
            viaStart[at] = viaTotal;
            viaCount[at] = bends.Length;
            // The landing and village-life steps rewrite _via whole and keep one stale line after it (their pattern
            // leaves the block's last line, which has no newline in the doc). Keep that one line, so those steps stay
            // settled on this one's output and this one on theirs.
            var newVia = via.Take(1 + viaTotal).Concat(bends.Select(b => "  - " + Vec2Yaml(b))).ToList();
            if (via.Count - 1 > viaTotal) newVia.Add(via[via.Count - 1]);

            string l = lanes.Text;
            l = WithWallFieldBlock(l, "_nodePositions", string.Join("\n", positions));
            l = WithWallFieldBlock(l, "_nodeNames", "  _nodeNames:\n" + string.Join("\n", names.Select(n => "  - " + Plain(n))));
            l = WithWallFieldBlock(l, "_via", string.Join("\n", newVia));
            l = SetField(l, "_nodeParents", Hex(parents));
            l = SetField(l, "_viaStart", Hex(viaStart));
            l = SetField(l, "_viaCount", Hex(viaCount));
            patch.Edit(lanes, l, $"RoutineLanes: the {StPetersRoutines.LaneBasilHouse} junction off {parentName}");
            if (lanes.Text != l)
                patch.Note(StPetersRoutines.LaneBasilHouse, "Basil's door yard",
                           $"at {At(table.Positions[want])}, a child of {parentName}, {bends.Length} bends");
            return patch.Seal(scene);
        }
    }
}
#endif
