using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    public static partial class StPetersLayerRefresh
    {
        static LayerPatch SquareRoutes(SceneYaml scene)
        {
            var root = scene.RootNamed(StPetersRoutines.RootName);
            var tr = scene.TransformOf(root);
            var patch = new LayerPatch("SquareRoutes",StPetersRoutines.RootName,root.FileId);
            var table = StPetersRoutines.BuildLaneTable();
            if (!RoutineLaneTree.IsTree(table.Parents,out int bad)) throw new Refusal("Cycle at " + bad);
            var lanes = scene.ComponentsOf(scene.ChildNamed(tr,RoutineLanes.ObjectName)).Single(d => d.IsScript(typeof(RoutineLanes).FullName));
            string[] oldNames = WallFieldBlock(lanes.Text,"_nodeNames").Split('\n').Skip(1).Select(s=>s.Substring(4)).ToArray();
            if (!oldNames.SequenceEqual(table.Names.Take(oldNames.Length))) throw new Refusal("Unknown lane order");
            string l = WithWallFieldBlock(lanes.Text, "_nodeNames", "  _nodeNames:\n" + string.Join("\n", table.Names.Select(n => "  - " + Plain(n))));
            l = DockVectorArray(l, "_nodePositions", table.Positions);
            l = DockVectorArray(l, "_via", table.Via);
            l = SetField(l, "_nodeParents", Hex(table.Parents));
            l = SetField(l, "_viaStart", Hex(table.ViaStart));
            l = SetField(l, "_viaCount", Hex(table.ViaCount));
            patch.Edit(lanes,l,"Hall Square lanes");

            var stations = scene.ComponentsOf(scene.ChildNamed(tr,RoutineStations.ObjectName)).Single(d => d.IsScript(typeof(RoutineStations).FullName));
            var order = new List<string>();
            var rows = new Dictionary<string,string>();
            string[] lines = WallFieldBlock(stations.Text,"_stations").Split('\n');
            for(int i=1; i<lines.Length;)
            {
                int j = i+1;
                while(j<lines.Length && !lines[j].StartsWith("  - Id: ")) j++;
                string key = lines[i].Substring(8);
                order.Add(key);
                rows.Add(key,string.Join("\n",lines,i,j-i));
                i=j;
            }
            SquareStops(scene,table,rows,order);
            patch.Edit(stations, WithWallFieldBlock(stations.Text,"_stations","  _stations:\n" +
                string.Join("\n",order.Select(k=>rows[k]))),"Hall Square stations");
            return patch.Seal(scene);
        }

        static string SetRowField(string row, string field, string value)
        {
            var lines = row.Split('\n');
            int at = Array.FindIndex(lines, l => l.StartsWith("    " + field + ": ", StringComparison.Ordinal));
            if (at < 0) throw new Refusal("Station row has no " + field);
            lines[at] = "    " + field + ": " + value;
            return string.Join("\n", lines);
        }

        static void SquareStops(SceneYaml scene,StPetersRoutines.LaneTable table,
            Dictionary<string,string> rows,List<string> order)
        {
            void Move(string id, Vector2 at, string lane, float heading, long interior = 0)
            {
                string key = "station.st_peters."+id;
                if (table.IndexOf(lane)<0) throw new Refusal("No junction " + lane);
                if (!rows.ContainsKey(key)) order.Add(key);
                rows[key] = StationEntry(key,at,heading,interior,lane,"Hall Square " + id.Replace('_',' '));
            }
            void Inside(string key, string building, string lane, float lateral)
            {
                var room = SceneRoom(scene,building,out long id);
                Vector2 p = StPetersRoutines.InsideStandPoint(room,lateral);
                Move(key,p,lane,StPetersRoutines.HeadingTo(room.DoorWorld,p),id);
            }
            Inside("home_saltbox","redSaltbox","yard_saltbox",0);
            Inside("home_farmhouse","whiteFarmhouse","lane_farmhouse",0);
            Inside("home_farmhouse_b","whiteFarmhouse","lane_farmhouse",-StPetersRoutines.HousemateStrideMetres);
            Inside("home_farmhouse_c","whiteFarmhouse","lane_farmhouse",StPetersRoutines.HousemateStrideMetres);
            Inside("post_office_counter","postOffice","lane_post_office",0);
            // Ginny's garden stop keeps its row and follows the plot, as the opening in her rail does.
            Vector2 garden = StPetersGinnyPlot.GardenPos;
            rows[StPetersRoutines.StationCottageGarden] = SetRowField(rows[StPetersRoutines.StationCottageGarden],
                "Position", Vec2Yaml(garden));
            foreach (var item in HallSquarePlan.Stations)
                Move(item.Get("id").Text,HallSquarePlan.At(item),item.Get("node").Text,item.Get("heading").Float("heading"));
        }
    }
}