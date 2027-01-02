using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The worn dirt of a loop, laid over the island's painted ground.</b> The same path ground the footpaths have, with an
    /// uneven edge, along the riding line in the loop's own data. The frozen terrain and the scene are not touched:
    /// <see cref="HallSquarePaint"/> adds this last, and <see cref="Refresh"/> writes the splat maps, the plants' clearing and
    /// the ground cells the machines read. A second run changes nothing.
    /// </summary>
    public static class DirtTrackPaint
    {
        public const string LoopPath = "Assets/_Project/Data/Racing/StPetersHeath.asset";
        private const string TurfPath = "Assets/_Project/Art/Resources/GroundPaint/StPetersSplatA.bytes";
        private const float RaggedMetres = 0.45f, RaggedEveryMetres = 1.6f, SoftMetres = 0.5f;

        /// <summary>How much of the ground is worn to dirt at a point, 0 to 1.</summary>
        public static float WornAt(DirtTrack track, Vector2 at)
        {
            DirtTrack.Place place = track.Near(at);
            float inside = place.HalfWidth - Mathf.Abs(place.Across) + (Patchy(at / RaggedEveryMetres) - 0.5f) * 2f * RaggedMetres;
            return Mathf.Clamp01(inside / SoftMetres + 0.5f);
        }

        private static DirtLoopDef Loop() =>
            AssetDatabase.LoadAssetAtPath<DirtLoopDef>(LoopPath) ?? throw new FileNotFoundException("No loop to lay dirt for", LoopPath);

        /// <summary>Every cell near the track with what it is worn to, row 0 at the north as the plan has it.</summary>
        private static IEnumerable<(int Cell, float Worn)> Cells(double x0, double y1, double metres, int wide, int high)
        {
            DirtLoopDef loop = Loop();
            var track = new DirtTrack(loop);
            float reach = loop.WidestHalf + RaggedMetres + SoftMetres;
            var seen = new HashSet<int>();
            int around = Mathf.CeilToInt((float)(reach / metres));
            for (int i = 0; i < track.Count; i++)
            {
                Vector2 middle = track.At(i * track.LengthMetres / track.Count).Middle;
                int c0 = (int)Math.Floor((middle.x - x0) / metres), r0 = (int)Math.Floor((y1 - middle.y) / metres);
                for (int r = Math.Max(0, r0 - around); r <= Math.Min(high - 1, r0 + around); r++)
                    for (int c = Math.Max(0, c0 - around); c <= Math.Min(wide - 1, c0 + around); c++)
                    {
                        if (!seen.Add(r * wide + c)) continue;
                        float worn = WornAt(track, new Vector2((float)(x0 + (c + .5) * metres), (float)(y1 - (r + .5) * metres)));
                        if (worn > 0f) yield return (r * wide + c, worn);
                    }
            }
        }

        /// <summary>The cells the track is worn into at all, for whoever paints beside it.</summary>
        public static HashSet<int> WornCells(TerrainPlanGrid grid)
        {
            var cells = new HashSet<int>();
            foreach (var (cell, _) in Cells(grid.X0, grid.Y1, grid.Mpp, grid.W, grid.H)) cells.Add(cell);
            return cells;
        }

        internal static void Lay(TerrainPlanGrid grid, byte[] zone, double[] weight)
        {
            foreach (var (cell, worn) in Cells(grid.X0, grid.Y1, grid.Mpp, grid.W, grid.H))
                if (zone[cell] != TerrainPlanZones.Unpainted) weight[cell] = Math.Max(weight[cell], Math.Round(worn, 2));
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Dirt Loop Ground")]
        public static void Refresh()
        {
            HallSquarePaint.Refresh();
            StPetersPlantClearancePatch.Refresh();
            int changed = Ground(true);
            int turf = ClearTurf(true);
            if (Ground(false) != 0 || ClearTurf(false) != 0) throw new InvalidDataException("The dirt loop's ground changed on the second run");
            Debug.Log("[DirtTrackPaint] ground cells changed=" + changed + ", turf cells cleared=" + turf);
        }

        /// <summary>Where the track is worn through the plants' ground is closed, as on every footpath. The track itself says it is dirt.</summary>
        public static int Ground(bool write)
        {
            var data = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            byte[] cells = data.Decode();
            int changed = 0;
            double north = data.Origin.y + data.Height * (double)data.CellSize;
            foreach (var (cell, worn) in Cells(data.Origin.x, north, data.CellSize, data.Width, data.Height))
            {
                if (worn < 0.5f) continue;
                int at = (data.Height - 1 - cell / data.Width) * data.Width + cell % data.Width;
                if (cells[at] == TerrainPlanZones.Unpainted) continue;
                cells[at] = (byte)TerrainPlanZones.Unpainted;
                changed++;
            }
            if (write && changed > 0)
            {
                data.Payload = StPetersBuildingClearance.Encode(cells);
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssetIfDirty(data);
            }
            return changed;
        }

        /// <summary>The turf laid over the splats (one packed byte a cell, row 0 in the south) would grow through the dirt:
        /// it goes wherever the track is worn at all, and the splats' own soft edge shows.</summary>
        public static int ClearTurf(bool write)
        {
            var data = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            var cells = new byte[data.Width * data.Height];
            using (var source = new MemoryStream(Convert.FromBase64String(File.ReadAllText(TurfPath))))
            using (var unzip = new GZipStream(source, CompressionMode.Decompress))
            {
                int at = 0, read;
                while (at < cells.Length && (read = unzip.Read(cells, at, cells.Length - at)) > 0) at += read;
                if (at != cells.Length || unzip.ReadByte() != -1) throw new InvalidDataException("The turf layer does not fit the ground grid");
            }
            int cleared = 0;
            double north = data.Origin.y + data.Height * (double)data.CellSize;
            foreach (var (cell, _) in Cells(data.Origin.x, north, data.CellSize, data.Width, data.Height))
            {
                int at = (data.Height - 1 - cell / data.Width) * data.Width + cell % data.Width;
                if (cells[at] == 0) continue;
                cells[at] = 0;
                cleared++;
            }
            if (!write || cleared == 0) return cleared;
            using var packed = new MemoryStream();
            using (var zip = new GZipStream(packed, System.IO.Compression.CompressionLevel.Optimal, true)) zip.Write(cells, 0, cells.Length);
            File.WriteAllText(TurfPath, Convert.ToBase64String(packed.ToArray()));
            AssetDatabase.ImportAsset(TurfPath);
            return cleared;
        }

        private static float Patchy(Vector2 at)
        {
            int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
            float u = Mathf.SmoothStep(0f, 1f, at.x - x), v = Mathf.SmoothStep(0f, 1f, at.y - y);
            return Mathf.Lerp(Mathf.Lerp(Chance(x, y), Chance(x + 1, y), u), Mathf.Lerp(Chance(x, y + 1), Chance(x + 1, y + 1), u), v);
        }

        private static float Chance(int x, int y)
        {
            uint n = unchecked((uint)(x * 374761393 + y * 668265263));
            n = unchecked((n ^ (n >> 13)) * 1274126177u);
            return ((n ^ (n >> 16)) & 1023) / 1023f;
        }
    }
}
