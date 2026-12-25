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
        /// <summary>The words for each drawing in the key, by kind.</summary>
        public readonly Dictionary<int, string> KindWords = new Dictionary<int, string>();
        /// <summary>The notebook's own letters: eight rows of four, by character.</summary>
        public readonly Dictionary<char, bool[]> Letters = new Dictionary<char, bool[]>();
    }
}