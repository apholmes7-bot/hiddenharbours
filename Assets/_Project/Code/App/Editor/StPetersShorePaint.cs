using System;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The ground at the drawn shore</b>: the cells the drawn banks and cliffs repaint, laid over the plan's own paint and
    /// the village's. Grass runs out to each drawn edge, and stone or sand lies at its foot. The cells and their weights
    /// are data (<see cref="PaintPath"/>), written by the shore's drawing rig beside the banks they belong to, so the
    /// committed splat maps stay what <see cref="TerrainPlanMapWriter"/> derives.
    /// </summary>
    public static class StPetersShorePaint
    {
        public const string PaintPath = "Assets/_Project/Data/Terrain/StPetersShorePaint.json";

        /// <summary>The weights a cell carries: six maps of four channels, one channel a material.</summary>
        public const int Channels = TerrainPlanMaps.SplatMaps * 4;

        /// <summary>As written: for each cell its index (row 0 north), how many materials it has, then each one's channel
        /// and weight. A cell's weights add up to 255.</summary>
        [Serializable]
        public sealed class Paint
        {
            public int width, height, cells;
            public int[] values;
        }

        public static Paint Read()
        {
            var paint = JsonUtility.FromJson<Paint>(File.ReadAllText(PaintPath));
            if (paint?.values == null || paint.cells <= 0) throw new InvalidDataException(PaintPath + " holds no cells.");
            return paint;
        }

        /// <summary>The maps with the shore's cells laid on them, in place. Every other cell keeps its paint, and the dirt loop keeps its
        /// worn earth: where the track runs, the shore only takes what the earth leaves of a cell.</summary>
        public static byte[][] Over(TerrainPlanGrid grid, byte[][] splat) => Over(grid, splat, Read(), DirtTrackPaint.WornCells(grid));

        public static byte[][] Over(TerrainPlanGrid grid, byte[][] splat, Paint paint, ICollection<int> track = null)
        {
            if (paint.width != grid.W || paint.height != grid.H)
                throw new InvalidDataException(PaintPath + " is for " + paint.width + " by " + paint.height + ", not the grid's " + grid.W + " by " + grid.H + ".");
            int at = 0, laid = 0;
            while (at < paint.values.Length)
            {
                int cell = paint.values[at++], count = paint.values[at++], sum = 0;
                int pixel = 4 * TerrainPlanMaps.Pixel(grid, cell);
                int earth = track != null && track.Contains(cell) ? splat[Earth >> 2][pixel + (Earth & 3)] : 0;
                for (int m = 0; m < TerrainPlanMaps.SplatMaps; m++)
                    for (int ch = 0; ch < 4; ch++) splat[m][pixel + ch] = 0;
                for (int k = 0; k < count; k++)
                {
                    int channel = paint.values[at++], weight = paint.values[at++];
                    splat[channel >> 2][pixel + (channel & 3)] = (byte)weight;
                    sum += weight;
                }
                if (sum != 255) throw new InvalidDataException(PaintPath + ": cell " + cell + "'s weights add up to " + sum + ", not 255.");
                if (earth > splat[Earth >> 2][pixel + (Earth & 3)]) KeepEarth(splat, pixel, earth);
                laid++;
            }
            if (laid != paint.cells) throw new InvalidDataException(PaintPath + " says " + paint.cells + " cells and holds " + laid + ".");
            return splat;
        }

        /// <summary>The path slot (F.r, see <see cref="TerrainPlanMaps"/>), which the loop is laid in.</summary>
        private const int Earth = TerrainPlanZones.Path;

        /// <summary>Gives the earth its weight back and shrinks the rest to what is left, still 255 together.</summary>
        private static void KeepEarth(byte[][] splat, int pixel, int earth)
        {
            int rest = 255 - splat[Earth >> 2][pixel + (Earth & 3)], left = 255 - earth;
            for (int ch = 0; ch < Channels; ch++)
            {
                if (ch == Earth || splat[ch >> 2][pixel + (ch & 3)] == 0) continue;
                int had = splat[ch >> 2][pixel + (ch & 3)], keeps = (had * left + rest / 2) / rest;
                splat[ch >> 2][pixel + (ch & 3)] = (byte)keeps;
                rest -= had; left -= keeps;
            }
            splat[Earth >> 2][pixel + (Earth & 3)] = (byte)earth;
        }
    }
}
