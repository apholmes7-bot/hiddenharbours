using System;
using System.Collections.Generic;

namespace HiddenHarbours.App.Editor
{
    /// <summary>What a map pixel's ground is, as far as a paper map says it.</summary>
    public enum LocalMapGround : byte { Grass, Sand, Shingle, Marsh, Rock, Mud, Trodden }

    public struct LocalMapPoint
    {
        public float X, Y;
        public LocalMapPoint(float x, float y) { X = x; Y = y; }
    }

    public enum LocalMapWayKind : byte { Footpath, Lane, Road }

    public sealed class LocalMapWay
    {
        public LocalMapWayKind Kind;
        public float Width;
        public LocalMapPoint[] Points;
    }

    public sealed class LocalMapShape
    {
        /// <summary>The object it was read from.</summary>
        public string Name;
        public LocalMapPoint[] Corners;
        /// <summary>A sign names it, so it is drawn in the second ink.</summary>
        public bool Named;
    }

    public struct LocalMapTree
    {
        public LocalMapPoint At;
        public bool Pointed;
    }

    public sealed class LocalMapSign
    {
        public int Kind;
        /// <summary>A second small drawing beside the first, or -1: the store that also buys fish.</summary>
        public int Also = -1;
        public string Name;
        public LocalMapPoint At;
        /// <summary>What must be so for the sign to be true, or null for one that always is: the id of the bed it names.</summary>
        public string Live;

        // Filled in by the drawing: the words' rectangle, lower left corner, and a live sign's own small picture,
        // bottom row first, -1 where the sheet shows through.
        public int WordsX, WordsY, WordsWidth, WordsHeight;
        /// <summary>Its number on a crowded sheet, with its words in the list; zero where they stand by the place itself.</summary>
        public int Number;
        /// <summary>Where that number stands on the picture.</summary>
        public int TagX, TagY, TagWidth, TagHeight;
        public int LiveX, LiveY, LiveWidth, LiveHeight;
        public int[] LivePixels;
    }

    /// <summary>
    /// <b>Everything one sheet of the local map is drawn from</b>, in world metres, with no engine type in it: the
    /// scene is read into this once, and the drawing is worked out from this alone.
    /// </summary>
    public sealed partial class LocalMapPlan
    {
        public int Width, Height;
        public float MetresPerPixel;
        /// <summary>World point of the lower left corner.</summary>
        public LocalMapPoint Origin;
        /// <summary>Metres above the mean tide at each pixel's middle, bottom row first.</summary>
        public float[] Rise;
        public LocalMapGround[] Ground;
        public readonly List<LocalMapWay> Ways = new List<LocalMapWay>();
        public readonly List<LocalMapShape> Buildings = new List<LocalMapShape>();
        public readonly List<LocalMapShape> Decks = new List<LocalMapShape>();
        public readonly List<LocalMapTree> Trees = new List<LocalMapTree>();
        public readonly List<LocalMapSign> Signs = new List<LocalMapSign>();
        /// <summary>Every sheet of the region by its lower left corner, all of one size and scale, and which this is.</summary>
        public readonly List<LocalMapPoint> Sheets = new List<LocalMapPoint>();
        public int Sheet;
        /// <summary>The whole region's land, small, for the key of the sheets.</summary>
        public bool[] WholeLand;
        public int WholeWidth, WholeHeight;
        public float WholeScale;
        public LocalMapPoint WholeOrigin;
        /// <summary>The words for each drawing in the key, by kind.</summary>
        public readonly Dictionary<int, string> KindWords = new Dictionary<int, string>();
        /// <summary>The notebook's own letters: eight rows of four, by character.</summary>
        public readonly Dictionary<char, bool[]> Letters = new Dictionary<char, bool[]>();

        /// <summary>One of <see cref="Sheets"/> as a plan of its own, still without its ground.</summary>
        public LocalMapPlan SheetAt(int n, float metresPerPixel)
        {
            var sheet = new LocalMapPlan
            {
                Width = Width, Height = Height, MetresPerPixel = metresPerPixel, Origin = Sheets[n], Sheet = n,
                WholeLand = WholeLand, WholeWidth = WholeWidth, WholeHeight = WholeHeight, WholeScale = WholeScale, WholeOrigin = WholeOrigin,
            };
            sheet.Sheets.AddRange(Sheets);
            sheet.Ways.AddRange(Ways);
            sheet.Trees.AddRange(Trees);
            sheet.Buildings.AddRange(Buildings);
            sheet.Decks.AddRange(Decks);
            foreach (KeyValuePair<int, string> k in KindWords) sheet.KindWords[k.Key] = k.Value;
            foreach (KeyValuePair<char, bool[]> k in Letters) sheet.Letters[k.Key] = k.Value;
            const float Edge = 8f;
            foreach (LocalMapSign s in Signs)
            {
                float x = (s.At.X - sheet.Origin.X) / metresPerPixel, y = (s.At.Y - sheet.Origin.Y) / metresPerPixel;
                if (x < Edge || y < Edge || x >= Width - Edge || y >= Height - Edge) continue;
                sheet.Signs.Add(new LocalMapSign { Kind = s.Kind, Also = s.Also, Name = s.Name, At = s.At, Live = s.Live });
            }
            // A full sheet leaves a place that stands nearer the middle of another sheet to that one: it is the
            // sheet the page opens at there. The building itself is drawn all the same.
            while (sheet.Signs.Count > MostOnASheet)
            {
                LocalMapSign leave = null;
                float least = float.MaxValue;
                foreach (LocalMapSign s in sheet.Signs)
                {
                    float here = Inside(Sheets[n], s.At, metresPerPixel);
                    if (here >= least || !Sheets.Exists(other => Inside(other, s.At, metresPerPixel) > here)) continue;
                    least = here;
                    leave = s;
                }
                if (leave == null) break;
                sheet.Signs.Remove(leave);
            }
            return sheet;
        }

        public const int MostOnASheet = 8;

        /// <summary>How far inside a sheet, in map pixels; below zero is outside. The page opens by the same measure.</summary>
        public float Inside(LocalMapPoint origin, LocalMapPoint at, float metresPerPixel)
        {
            float x = (at.X - origin.X) / metresPerPixel, y = (at.Y - origin.Y) / metresPerPixel;
            return Math.Min(Math.Min(x, Width - x), Math.Min(y, Height - y));
        }
    }
}