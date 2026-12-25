using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.World;

namespace HiddenHarbours.App.Editor
{
    public static partial class GroundFileIntake
    {
        public const string FinnigansSchema = "hidden-harbours/finnigans-ground-plan@1";

        /// <summary>The city's committed ground (tools/finnigans-landing/ground.cjs), read back and checked against its own record.</summary>
        public sealed class FinnigansRaster
        {
            public int Width, Height;
            public double[] Size, Range;
            public double Street;
            public ushort[] Heights;
            public byte[][] Paint;
            public Dictionary<string, object> Document;
            public double Decode(ushort code) => Range[0] + (Range[1] - Range[0]) * code / ushort.MaxValue;
            /// <summary>The bed or ground height at a place in the region's own metres.</summary>
            public double At(double x, double y)
            {
                int col = Math.Clamp((int)Math.Floor((x + Size[0] / 2) * Width / Size[0]), 0, Width - 1);
                int row = Math.Clamp((int)Math.Floor((Size[1] / 2 - y) * Height / Size[1]), 0, Height - 1);
                return Decode(Heights[row * Width + col]);
            }
        }

        /// <summary>Validate every committed source byte before CREATE or REFRESH can write.</summary>
        public static FinnigansRaster ReadFinnigansFolder(string folder)
        {
            var doc = TerrainPlanSourcesJson.ParseDocument(File.ReadAllText(Path.Combine(folder, "plan.json"))) as Dictionary<string, object>;
            if (doc == null || Str(doc, "schema") != FinnigansSchema || Str(doc, "id") != "terrain_plan.finnigans_landing")
                throw Bad("not the city's ground plan");
            var region = Obj(doc, "region");
            var texels = Nums(region, "texels", 2);
            var result = new FinnigansRaster {
                Size = Nums(region, "size", 2), Range = Nums(region, "range", 2), Street = Num(doc, "street"),
                Width = (int)texels[0], Height = (int)texels[1], Document = doc
            };
            double per = Num(region, "perMetre");
            if (Str(region, "id") != "region.finnigans_landing" || Nums(region, "centre", 2).Any(n => n != 0) ||
                result.Width != result.Size[0] * per || result.Height != result.Size[1] * per || result.Range[0] >= result.Range[1])
                throw Bad("the city's frame or range is wrong");
            var textures = Obj(doc, "textures");
            result.Heights = FinnigansSheet(folder, textures, "height", result, 16).Channel(0);
            if (RasterCodeHash(result.Heights) != Str(Obj(textures, "height"), "pixelsSha256")) throw Bad("the city's heights differ from their record");
            if (FinnigansSheet(folder, textures, "still", result, 16).Channel(0).Any(c => c != 0)) throw Bad("the city has no still water");
            foreach (var letter in "ABCDEF") FinnigansSheet(folder, textures, "splat" + letter, result, 8);
            return result;
        }

        static TerrainPlanPng.Image FinnigansSheet(string folder, Dictionary<string, object> textures, string key, FinnigansRaster frame, int bits)
        {
            var record = Obj(textures, key);
            byte[] png = File.ReadAllBytes(Path.Combine(folder, Str(record, "file")));
            if (Sha(png) != Str(record, "fileSha256")) throw Bad("the city's " + key + " file differs from its record");
            var image = TerrainPlanPng.Read(png);
            if (image.BitDepth != bits || image.Width != frame.Width || image.Height != frame.Height)
                throw Bad("the city's " + key + " sheet has the wrong size");
            return image;
        }
    }
}
