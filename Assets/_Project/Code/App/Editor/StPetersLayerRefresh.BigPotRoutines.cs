#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// The Big Pot in the routine tables: its places after the ones that stand, its door yard as the lane table lays it,
    /// and the footpath from Ginny's gate. Planned on the scene with the cafe already standing (<see cref="PlanBigPot"/>);
    /// a second plan over its own result is empty.
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string BigPotRoutinesStep = "BigPotRoutines";

        static long BigPotInteriorId(SceneYaml scene)
        {
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID(StPetersBigPot.PrefabPath);
            foreach (Doc pi in scene.Docs.Where(d => d.ClassId == PrefabInstanceClass && ObjRef.Parse(d.Field("m_SourcePrefab")).Guid == guid))
            {
                Doc bi = scene.Docs.SingleOrDefault(d => d.Stripped && d.ClassId == MonoBehaviourClass && d.FieldRef("m_PrefabInstance") == pi.FileId);
                if (bi != null) return bi.FileId;
            }
            throw new Refusal($"{BigPotRoutinesStep}: The Big Pot is not standing; plan its piece first.");
        }

        public static LayerPatch PlanBigPotRoutines(string sceneText)
        {
            SceneYaml scene = SceneYaml.Parse(sceneText);
            long interior = BigPotInteriorId(scene);
            Doc root = scene.RootNamed(StPetersRoutines.RootName), rootTr = scene.TransformOf(root);
            RequireIdentity(rootTr, StPetersRoutines.RootName);
            var patch = new LayerPatch(BigPotRoutinesStep, StPetersRoutines.RootName, root.FileId);

            Doc stations = scene.ComponentsOf(scene.ChildNamed(rootTr, RoutineStations.ObjectName)).Single(d => d.IsScript(typeof(RoutineStations).FullName));
            string[] block = WallFieldBlock(stations.Text, "_stations").Split('\n');
            var rows = new List<string>();
            foreach (string line in block.Skip(1))
                if (line.StartsWith("  - Id: ", StringComparison.Ordinal)) rows.Add(line);
                else rows[rows.Count - 1] += "\n" + line;
            foreach (StPetersBigPot.Place p in StPetersBigPot.Places())
            {
                string row = StationEntry(p.Id, p.Position, p.Heading, interior, StPetersRoutines.LaneBigPot, p.Why) +
                             "\n    InsideWay:\n" + string.Join("\n", p.Way.Select(w => "    - " + Vec2Yaml(w)));
                int at = rows.FindIndex(r => r.Split('\n')[0] == "  - Id: " + Plain(p.Id));
                if (at < 0) rows.Add(row);
                else rows[at] = row;
            }
            patch.Edit(stations, WithWallFieldBlock(stations.Text, "_stations", "  _stations:\n" + string.Join("\n", rows)),
                       "RoutineStations: The Big Pot's places");

            StPetersRoutines.LaneTable table = StPetersRoutines.BuildLaneTable();
            if (!RoutineLaneTree.IsTree(table.Parents, out int bad)) throw new Refusal($"{BigPotRoutinesStep}: the lanes loop at {bad}.");
            Doc lanes = scene.ComponentsOf(scene.ChildNamed(rootTr, RoutineLanes.ObjectName)).Single(d => d.IsScript(typeof(RoutineLanes).FullName));
            string[] names = WallFieldBlock(lanes.Text, "_nodeNames").Split('\n').Skip(1).Select(l => l.Substring(4)).ToArray();
            if (!names.SequenceEqual(table.Names.Take(names.Length))) throw new Refusal($"{BigPotRoutinesStep}: the scene's lanes are not a head of the table's.");
            if (table.Names.Skip(names.Length).Any(n => n != StPetersRoutines.LaneBigPot)) throw new Refusal($"{BigPotRoutinesStep}: the scene lacks lanes that are not the cafe's.");
            string Points(string key, IEnumerable<Vector2> at) => $"  {key}:\n" + string.Join("\n", at.Select(v => "  - " + Vec2Yaml(v)));
            string l = lanes.Text;
            l = WithWallFieldBlock(l, "_nodeNames", "  _nodeNames:\n" + string.Join("\n", table.Names.Select(n => "  - " + Plain(n))));
            l = WithWallFieldBlock(l, "_nodePositions", Points("_nodePositions", table.Positions));
            string footpath = Points("_footpath", StPetersBigPot.FootpathBends);
            if (l.Contains("\n  _footpath:"))
            {
                l = WithWallFieldBlock(l, "_via", Points("_via", table.Via));
                l = SetField(l, "_footpathFrom", StPetersRoutines.LaneGinnyPlot);
                l = SetField(l, "_footpathTo", StPetersRoutines.LaneBigPot);
                l = WithWallFieldBlock(l, "_footpath", footpath);
            }
            else
                l = WithWallFieldBlock(l, "_via", Points("_via", table.Via) + $"\n  _footpathFrom: {StPetersRoutines.LaneGinnyPlot}" +
                                                  $"\n  _footpathTo: {StPetersRoutines.LaneBigPot}\n" + footpath);
            l = SetField(l, "_nodeParents", Hex(table.Parents));
            l = SetField(l, "_viaStart", Hex(table.ViaStart));
            l = SetField(l, "_viaCount", Hex(table.ViaCount));
            patch.Edit(lanes, l, "RoutineLanes: The Big Pot's door yard and Ginny's footpath to it");
            return patch.Seal(scene);
        }
    }
}
#endif
