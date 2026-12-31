using System;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.HallSquarePlan;

namespace HiddenHarbours.App.Editor
{
    // Overlay the village after the frozen terrain pass. The original height, water, slip and
    // bar road stay authoritative. Regeneration always starts with the same frozen source.
    public static class HallSquarePaint
    {
        public static byte[][] Splat(TerrainPlanResult terrain)
        {
            var plan = new HallSquarePlan();
            var grid = terrain.Grid;
            var zone = (byte[])terrain.Zone.Clone();
            var weight = (double[])terrain.PathWeight.Clone();
            // The tavern kit lays its own stone landing across the grass at the road edge.
            // Keep its route in the plan for clearance, without painting a second road under it.
            var paths = plan.Rows("paths")
                .Where(row => row.Get("id").Text != "walk_tavern")
                .Select(row => (Line: Line(row.Get("pts")), Width: row.Get("widthMetres").Float("width"),
                    Surface: row.Get("surface").Text)).ToArray();
            var spur = plan.Row("paths","walk_boathouse");
            var walk = Line(spur.Get("pts"));
            float margin = spur.Get("widthMetres").Float("width") / 2;
            var approach = new Rect(walk[0],Vector2.zero);
            foreach (var point in walk)
                approach = Rect.MinMaxRect(Mathf.Min(approach.xMin,point.x),Mathf.Min(approach.yMin,point.y),
                    Mathf.Max(approach.xMax,point.x),Mathf.Max(approach.yMax,point.y));
            var heart = Line(plan.Data.Get("square").Get("heart").Get("poly"));
            int Slot(string surface, string fallback)
            {
                int slot = TerrainPlanZones.IndexOf(surface);
                return slot < 0 ? TerrainPlanZones.IndexOf(fallback) : slot;
            }
            // The current palette has shingle, dirt and the stone path. Retain the requested
            // surface keys in the plan so a more specific palette takes priority.
            int gravel = Slot("gravel","path"), dirt = Slot("dirt","dirt");
            int flag = Slot("flag","path"), cobble = Slot("cobble","path");
            for (int r=0;r<grid.H;r++)
            for (int c=0;c<grid.W;c++)
            {
                int i = r*grid.W+c;
                var p = new Vector2((float)(grid.X0 + (c+.5)*grid.Mpp),(float)(grid.Y1 - (r+.5)*grid.Mpp));
                if ((p.x < -39 || p.x > 77 || p.y < 2 || p.y > 45) &&
                    (p.x < approach.xMin-margin || p.x > approach.xMax+margin || p.y < approach.yMin-margin || p.y > approach.yMax+margin)) continue;
                if (p.y >= 9 && p.y <= 30 && p.x >= -19 && p.x <= 36 && zone[i] == TerrainPlanZones.Path)
                {
                    zone[i] = (byte)TerrainPlanZones.IndexOf("grass");
                    weight[i] = 0;
                }
                foreach (var path in paths)
                {
                    for (int j=1;j<path.Line.Length;j++)
                    {
                        if (VillageGeometry.PointSegment(p,path.Line[j-1],path.Line[j]) > path.Width/2) continue;
                        int surface = path.Surface switch { "gravel" => gravel, "flag" => flag, _ => dirt };
                        zone[i] = (byte)surface;
                        weight[i] = 0;
                        break;
                    }
                }
                if (VillageGeometry.Contains(heart,p))
                {
                    zone[i] = (byte)cobble;
                    weight[i] = 0;
                }
            }
            DirtTrackPaint.Lay(grid,zone,weight);
            return TerrainPlanMaps.Splat(grid,zone,weight);
        }

        public static void Refresh()
        {
            var plan = StPetersTerrainPlan.LoadPlan();
            var src = StPetersTerrainPlan.LoadFrozen();
            var result = TerrainPlanDerivation.Derive(plan,src,TerrainPlanStage.Final);
            var x = TerrainPlanMapWriter.ExpectedOf(plan,result);
            var differences = TerrainPlanMapWriter.Differences(x);
            if (differences.Count == 0) return;
            for (int m=0;m<x.Splat.Length;m++)
            {
                string path = TerrainSplatAssets.PathOf(m);
                var image = TerrainPlanPng.ReadFile(path);
                var pixels = x.Splat[m];
                bool changed = false;
                for (int i=0;i<result.Grid.Count && !changed;i++)
                for (int ch=0;ch<4;ch++)
                    if (image.Samples[i*4+ch] != pixels[4*TerrainPlanMaps.Pixel(result.Grid,i)+ch]) { changed=true; break; }
                if (!changed) continue;
                var tex = new Texture2D(x.W,x.H,TextureFormat.RGBA32,false,true);
                try
                {
                    tex.LoadRawTextureData(pixels); tex.Apply();
                    File.WriteAllBytes(path,tex.EncodeToPNG());
                }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            differences = TerrainPlanMapWriter.Differences(x);
            if (differences.Count != 0) throw new InvalidDataException(string.Join(", ", differences.Take(3)));
            var manifest = TerrainPlanMapWriter.Manifest(plan,src,result,x);
            File.WriteAllText(StPetersTerrainPlan.ManifestPath,manifest.Write(result),new UTF8Encoding(false));
            AssetDatabase.ImportAsset(StPetersTerrainPlan.ManifestPath,ImportAssetOptions.ForceSynchronousImport);
        }
    }
}