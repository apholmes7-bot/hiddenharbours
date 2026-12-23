using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    // Only the field asset referenced by the existing St Peters layer is written.
    public static class StPetersPlantClearancePatch
    {
        public const string Path = "Assets/_Project/Data/Plants5/StPetersPlantField.asset";
        public static void DryRun() => Apply(false);
        public static void Write() => Apply(true);

        public static void Refresh()
        {
            DryRun();
            Write();
            if (Apply(false)) throw new InvalidDataException("Plant clearance changed on the second pass");
        }

        static bool Apply(bool write)
        {
            var def = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(Path);
            string next = PlantClearance.Encode(Build(def));
            // Closing the preview scene can unload an unreferenced definition.
            def = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(Path);
            bool changed = next != def.Clearance.Mask;
            if (write && changed)
            {
                def.Clearance.Mask = next;
                EditorUtility.SetDirty(def);
                AssetDatabase.SaveAssetIfDirty(def);
            }
            Debug.Log($"Plant clearance write={write} changed={changed} characters={next.Length}");
            return changed;
        }

        public static byte[] Build(PlantFieldDefinition d)
        {
            var c = d.Clearance;
            var result = new byte[d.Width*d.Height];
            var plan = StPetersTerrainPlan.LoadPlan();
            var src = StPetersTerrainPlan.LoadFrozen();
            float halfDiagonal = d.CellSize * Mathf.Sqrt(.5f);

            void Stroke(Vector2 a, Vector2 b, float radius, PlantZone zone)
            {
                float reach = radius + halfDiagonal;
                Vector2 lo = (Vector2.Min(a,b) - Vector2.one*reach - d.Origin) / d.CellSize;
                Vector2 hi = (Vector2.Max(a,b) + Vector2.one*reach - d.Origin) / d.CellSize;
                Vector2 delta = b-a;
                for (int y = Mathf.Max(0,Mathf.FloorToInt(lo.y)); y <= hi.y && y < d.Height; y++)
                for (int x = Mathf.Max(0,Mathf.FloorToInt(lo.x)); x <= hi.x && x < d.Width; x++)
                {
                    Vector2 p = d.Origin + new Vector2(x+.5f,y+.5f)*d.CellSize;
                    float t = delta.sqrMagnitude == 0 ? 0 : Mathf.Clamp01(Vector2.Dot(p-a,delta)/delta.sqrMagnitude);
                    if ((p-a-t*delta).sqrMagnitude <= reach*reach) result[y*d.Width+x] |= (byte)zone;
                }
            }
            void Road(Vector2 a, Vector2 b, float radius)
            {
                Stroke(a,b,radius,PlantZone.Clear);
                Stroke(a,b,radius+c.Verge,PlantZone.Verge);
            }
            Vector2 Point(PlanPoint p) => new Vector2((float)p.X,(float)p.Y);
            foreach (var path in plan.Paths)
            {
                var line = TerrainPlanDerivation.PathLineOf(plan,src,path).R;
                for (int i = 1; i < line.Length; i++) Road(Point(line[i-1]),Point(line[i]),path.Width/2);
            }
            var village = new HallSquarePlan();
            foreach (var path in village.Rows("paths"))
            {
                if (path.Get("id").Text == "walk_boathouse") continue;
                var line = HallSquarePlan.Line(path.Get("pts"));
                for (int i = 1; i < line.Length; i++) Road(line[i-1],line[i],path.Get("widthMetres").Float("width")/2);
            }
            // A centre point misses both gables of a house. Rasterise the whole footprint,
            // including the front edge where tall flowers can project through the steps.
            foreach (var row in village.Rows("buildings"))
            {
                if (row.Get("id").Text == "boathouse" || row.Get("id").Text == "fog_bell") continue;
                var bounds = row.Get("footprint")?.Items;
                if (bounds == null) continue;
                float x0 = bounds[0].Float("west"), x1 = bounds[2].Float("east");
                float y0 = bounds[1].Float("south"), y1 = bounds[3].Float("north");
                for (float y = y0; y <= y1 + d.CellSize; y += d.CellSize)
                    Stroke(new Vector2(x0,y),new Vector2(x1,y),c.Fixture,PlantZone.Clear);
            }
            var outline = HallSquarePlan.Line(village.Data.Get("square").Get("outline"));
            for (int i = 0; i < result.Length; i++)
            {
                var p = d.Origin + new Vector2(i%d.Width+.5f,i/d.Width+.5f)*d.CellSize;
                if (VillageGeometry.Contains(outline,p)) result[i] |= (byte)PlantZone.Clear;
            }
            var lanes = StPetersRoutines.BuildLaneTable();
            for (int i = 0; i < lanes.Count; i++)
            {
                if (lanes.Parents[i] < 0) continue;
                Vector2 a = lanes.Positions[i];
                for (int v = 0; v < lanes.ViaCount[i]; v++)
                {
                    Vector2 b = lanes.Via[lanes.ViaStart[i]+v];
                    Road(a,b,c.Route);
                    a = b;
                }
                Road(a,lanes.Positions[lanes.Parents[i]],c.Route);
            }

            Color32[] Paint(string zone, out int channel)
            {
                int slot = TerrainPlanZones.IndexOf(zone);
                if (slot < 0) throw new InvalidDataException("Missing terrain zone " + zone);
                channel = slot % 4;
                char suffix = (char)('A' + slot / 4);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Data/Terrain/StPetersSplat"+suffix+".png");
                if (tex.width != d.Width || tex.height != d.Height) throw new InvalidDataException("Plant grid differs from terrain");
                return tex.GetPixels32();
            }
            var paths = Paint("path", out int pathChannel);
            var lawns = Paint("lawn", out int lawnChannel);
            for (int i = 0; i < paths.Length; i++)
            {
                if (lawns[i][lawnChannel] > byte.MaxValue/2) result[i] |= (byte)PlantZone.Yard;
                if (paths[i][pathChannel] <= byte.MaxValue/2) continue;
                var p = d.Origin + new Vector2(i%d.Width+.5f,i/d.Width+.5f)*d.CellSize;
                Road(p,p,halfDiagonal);
            }

            // These places already close the ground to their own outline. A fixture disc
            // also rejects every seasonal silhouette touching it, shaving off the ragged rim.
            var beds = StPetersPickingBedClearance.KeepOuts();
            var trolley = StPetersTrolleyStageClearance.Read();
            void Fixture(Vector2 p)
            {
                if (StPetersFlatsHeadClearance.Distance(p) <= 0 || trolley.Contains(p) ||
                    beds.Any(b => b.KeepOut.Contains(p))) return;
                Stroke(p,p,c.Fixture,PlantZone.Clear);
            }
            foreach (string root in new[] { "Yards","ClamHoles","Dory","IslandShops","Tools","GinnyPlot","StPetersWharf" })
                foreach (var item in src.ItemsOf(root)) Fixture(Point(item));

            // Read standing rooms (including prefab overrides) and the keepers' cottages.
            // Key-scene shells have no room. Their rig direction turns opposite to a room frame.
            var yaml = StPetersLayerRefresh.SceneYaml.Parse(File.ReadAllText(StPetersLayerRefresh.ScenePath));
            var buildings = StPetersBuildingClearance.ReadZones(yaml);
            var assets = new StPetersLayerRefresh.EditorKeySceneAssets();
            foreach (var ks in StPetersLayerRefresh.LoadStPetersKeyScenes())
            foreach (var piece in ks.Pieces)
            {
                if (piece.Kind != KeySceneDef.KindBuilding || !StPetersLayerRefresh.Places(ks, piece)) continue;
                if (!assets.TryBuilding(piece, out _, out var size))
                    throw new InvalidDataException("Missing building footprint " + piece.Id);
                var floor = new InteriorFootprint(piece.At, size.x, size.y, SetPieceDef.FrameForRigDir(piece.Dir),
                    SetPieceDef.Facings, IsoGround.GroundDepthScale);
                buildings.Add(new StPetersBuildingClearance.Zone { Path = piece.Id, Corners = floor.Corners() });
            }
            foreach (var building in buildings)
            {
                var lo = building.Corners.Aggregate(Vector2.Min);
                var hi = building.Corners.Aggregate(Vector2.Max);
                var centre = (lo + hi) * .5f;
                Stroke(centre,centre,c.Yard,PlantZone.Yard);
                lo = (lo - Vector2.one * halfDiagonal - d.Origin) / d.CellSize;
                hi = (hi + Vector2.one * halfDiagonal - d.Origin) / d.CellSize;
                for (int y = Mathf.Max(0,Mathf.FloorToInt(lo.y)); y <= hi.y && y < d.Height; y++)
                for (int x = Mathf.Max(0,Mathf.FloorToInt(lo.x)); x <= hi.x && x < d.Width; x++)
                {
                    var p = d.Origin + new Vector2(x+.5f,y+.5f)*d.CellSize;
                    if (building.DistanceTo(p) <= halfDiagonal) result[y*d.Width+x] |= (byte)PlantZone.Clear;
                }
            }

            int doors = 0, trees = 0, fixtures = 0;
            var prop = new Regex("bench|sign|step|workplace|dory|digspot|door|stair|noticeboard",RegexOptions.IgnoreCase);
            var scene = EditorSceneManager.OpenPreviewScene(StPetersTerrainPlan.ScenePath);
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    Vector2 p = t.position;
                    if (t.parent != null && t.parent.name == "IslandWoods")
                    {
                        Stroke(p,p,c.Canopy,PlantZone.Wood);
                        Stroke(p,p,c.Edge,PlantZone.Edge);
                        trees++;
                    }
                    if (t.TryGetComponent<BuildingInterior>(out var room))
                    {
                        Road(room.DoorWorld,room.DoorWorld,c.Fixture);
                        doors++;
                    }
                    // The picking host is at the scene origin. Tavern street has per-piece margins.
                    if (root.name == StPetersLayerRefresh.PickingBedsRootName ||
                        root.name == StPetersLayerRefresh.TavernStreetRootName) continue;
                    if (root.name == StPetersLayerRefresh.SquareRoot && t.parent != null || prop.IsMatch(t.name) || t.GetComponent<IInteractable>() != null)
                    {
                        Fixture(p);
                        fixtures++;
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            if (doors == 0 || trees < src.ItemsOf("IslandWoods").Count || fixtures == 0) throw new InvalidDataException("Incomplete St Peters census");
            Debug.Log($"Plant clearance paths={plan.Paths.Length} route nodes={lanes.Count} doors={doors} trees={trees} fixtures={fixtures}");
            return result;
        }
    }
}
