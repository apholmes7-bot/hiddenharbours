using System;
using System.Collections.Generic;
using System.Globalization;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    public enum NotebookMarkKind { Text, Fill, Picture, Photo, Raster }

    /// <summary>A picture worked out in code (the tide's curve): one colour a pixel, the top row first. A clear
    /// pixel lets the ruled paper through.</summary>
    public sealed class NotebookRaster
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color32[] Pixels;

        public NotebookRaster(int width, int height)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            Pixels = new Color32[Width * Height];
        }

        public void Fill(int x, int y, int w, int h, Color32 c)
        {
            int x1 = Math.Min(Width, x + w), y1 = Math.Min(Height, y + h);
            for (int j = Math.Max(0, y); j < y1; j++)
                for (int i = Math.Max(0, x); i < x1; i++) Pixels[j * Width + i] = c;
        }
    }

    /// <summary>One thing on a drawn leaf, in the leaf's own pixels from its top left corner.</summary>
    public readonly struct NotebookMark
    {
        public readonly NotebookMarkKind Kind;
        public readonly int Leaf, X, Y, W, H;

        /// <summary>The line lettered, or the picture's Resources key.</summary>
        public readonly string Text;
        public readonly Color32 Ink;

        /// <summary>The part of the picture drawn, from its top left corner.</summary>
        public readonly RectInt Drawn;

        /// <summary>The kept photograph's number.</summary>
        public readonly int Photo;
        public readonly NotebookRaster Raster;

        public NotebookMark(NotebookMarkKind kind, int leaf, int x, int y, int w, int h, string text, Color32 ink,
                            RectInt drawn = default, int photo = 0, NotebookRaster raster = null)
        {
            Kind = kind;
            Leaf = leaf;
            X = x;
            Y = y;
            W = w;
            H = h;
            Text = text ?? "";
            Ink = ink;
            Drawn = drawn;
            Photo = photo;
            Raster = raster;
        }
    }

    /// <summary>A place on a leaf that opens another spread of the same tab when it is pressed.</summary>
    public readonly struct NotebookLink
    {
        public readonly int Leaf;
        public readonly RectInt Area;
        public readonly int Spread;

        public NotebookLink(int leaf, RectInt area, int spread)
        {
            Leaf = leaf;
            Area = area;
            Spread = spread;
        }
    }

    /// <summary>
    /// <b>One drawn spread</b>: everything on it as a list of marks, worked out with no canvas and no picture
    /// loaded, so what lands where is proven headless and the presenter only puts it on the screen.
    /// </summary>
    public sealed class NotebookPageDrawing
    {
        public readonly int Cols, Lines;
        public readonly List<NotebookMark> Marks = new List<NotebookMark>();
        public readonly List<NotebookLink> Links = new List<NotebookLink>();

        /// <summary>Unruled paper, for photographs.</summary>
        public bool Plain;

        /// <summary>A sheet of the local map pasted over both leaves, or null.</summary>
        public LocalMapView Map;

        /// <summary>The spread whose drawing depends on the hour: where its red line stands, pixels from the
        /// curve's left edge, or -1 for a spread that does not change while it is open.</summary>
        public int NowPixel = -1;

        public readonly NotebookPen Left, Right;

        public NotebookPageDrawing(int cols, int lines)
        {
            Cols = cols;
            Lines = lines;
            Left = new NotebookPen(this, 0);
            Right = new NotebookPen(this, 1);
        }

        public NotebookPen Leaf(int i) => i == 0 ? Left : Right;
    }

    /// <summary>
    /// Draws on one leaf. Places are counted the way the page layouts count them: in letters and ruled lines
    /// from the first letter of the title on the first ruled line, and line -1 is the strip above it.
    /// </summary>
    public sealed class NotebookPen
    {
        public const int TitleX = NotebookKit.PadL + NotebookKit.CursorLane;
        public const int HeadTextY = 3;
        public const int HeadRuleY = 11;

        private readonly NotebookPageDrawing _page;
        private readonly int _leaf;

        public NotebookPen(NotebookPageDrawing page, int leaf)
        {
            _page = page;
            _leaf = leaf;
        }

        /// <summary>Letters across a title line.</summary>
        public int Letters => NotebookKit.TitleColsFor(_page.Cols);

        /// <summary>The leaf's own width, pixels.</summary>
        public int Width => NotebookKit.PageWidthFor(_page.Cols);

        public static int XOf(int letter) => TitleX + letter * NotebookKit.CellWidth;
        public static int YOf(int line) => line < 0 ? HeadTextY : NotebookKit.HeadHeight + line * NotebookKit.Pitch;

        /// <summary>One line, never wider than <paramref name="room"/> letters (0: to the end of the line).</summary>
        public void Text(int letter, int line, string text, Color32 ink, int room = 0)
        {
            int cols = room > 0 ? room : Letters - letter;
            string fitted = NotebookLayout.FitLine(text, cols);
            if (fitted.Length == 0) return;
            _page.Marks.Add(new NotebookMark(NotebookMarkKind.Text, _leaf, XOf(letter), YOf(line),
                                             fitted.Length * NotebookKit.CellWidth - 1, NotebookKit.GlyphHeight,
                                             fitted, ink));
        }

        /// <summary>One line ending at the end of the title line, clear of the first <paramref name="after"/> letters.</summary>
        public void TextRight(int line, string text, Color32 ink, int after = 0)
        {
            string fitted = NotebookLayout.FitLine(text, Letters - after);
            Text(Letters - fitted.Length, line, fitted, ink);
        }

        /// <summary>One line in the middle of the leaf, for unruled paper.</summary>
        public void TextMiddle(int line, string text, Color32 ink)
        {
            string fitted = NotebookLayout.FitLine(text, Letters);
            if (fitted.Length == 0) return;
            int w = fitted.Length * NotebookKit.CellWidth - 1;
            _page.Marks.Add(new NotebookMark(NotebookMarkKind.Text, _leaf, (Width - w) / 2, YOf(line), w,
                                             NotebookKit.GlyphHeight, fitted, ink));
        }

        /// <summary>Whole words in a column. Returns the lines used, never more than <paramref name="lines"/>.</summary>
        public int Words(int letter, int line, int cols, int lines, string text, Color32 ink)
        {
            List<string> rows = NotebookLayout.Wrap(text, cols);
            int n = Math.Min(rows.Count, lines);
            for (int i = 0; i < n; i++) Text(letter, line + i, rows[i], ink, cols);
            return n;
        }

        /// <summary>The heading and the inked line under it, never shorter than the words.</summary>
        public void Head(string text)
        {
            Text(0, -1, text, NotebookPageInk.Ink);
            int rule = Math.Max(NotebookKit.PageWidthFor(_page.Cols) - 6 - TitleX, text.Length * NotebookKit.CellWidth);
            Fill(TitleX, HeadRuleY, rule, 1, NotebookPageInk.Ink);
        }

        public void Fill(int x, int y, int w, int h, Color32 c)
        {
            if (w <= 0 || h <= 0) return;
            _page.Marks.Add(new NotebookMark(NotebookMarkKind.Fill, _leaf, x, y, w, h, "", c));
        }

        public void Picture(in NotebookPlate plate, int x, int y, int scale = 1)
        {
            if (string.IsNullOrEmpty(plate.Key) || plate.Drawn.width <= 0) return;
            _page.Marks.Add(new NotebookMark(NotebookMarkKind.Picture, _leaf, x, y, plate.Drawn.width * scale,
                                             plate.Drawn.height * scale, plate.Key, default, plate.Drawn));
        }

        public void Photo(int number, int x, int y, int w, int h) =>
            _page.Marks.Add(new NotebookMark(NotebookMarkKind.Photo, _leaf, x, y, w, h, "", default, photo: number));

        public void Raster(NotebookRaster raster, int x, int y) =>
            _page.Marks.Add(new NotebookMark(NotebookMarkKind.Raster, _leaf, x, y, raster.Width, raster.Height, "",
                                             default, raster: raster));

        public void Link(int x, int y, int w, int h, int spread) =>
            _page.Links.Add(new NotebookLink(_leaf, new RectInt(x, y, w, h), spread));
    }

    /// <summary>Numbers as the drawn pages letter them, the same on every machine.</summary>
    public static class NotebookNumbers
    {
        public static string Format(string format, object a) => string.Format(CultureInfo.InvariantCulture, format, a);

        public static string Format(string format, object a, object b) =>
            string.Format(CultureInfo.InvariantCulture, format, a, b);

        public static string Whole(int n) => n.ToString(CultureInfo.InvariantCulture);

        /// <summary>"95 cm", "8.2 cm" for a small one, "2.3 m" from two metres up.</summary>
        public static string Length(float metres)
        {
            double cm = metres * 100d;
            if (cm >= 200d) return (cm / 100d).ToString("0.0", CultureInfo.InvariantCulture) + " m";
            if (cm >= 9.95d)
                return Math.Round(cm, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture) + " cm";
            return cm.ToString("0.0", CultureInfo.InvariantCulture) + " cm";
        }

        /// <summary>"08:20" for an hour of the day, to the nearest minute, as the clock everywhere else letters it.</summary>
        public static string Clock(double hour)
        {
            int m = (int)Math.Round(hour * 60d) % 1440;
            if (m < 0) m += 1440;
            return (m / 60).ToString("00", CultureInfo.InvariantCulture) + ":" +
                   (m % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>"-1.8 m"; a height that rounds to nothing carries no minus.</summary>
        public static string Height(float metres)
        {
            double tenths = Math.Round(metres * 10d, MidpointRounding.AwayFromZero);
            if (tenths == 0d) tenths = 0d;
            return (tenths / 10d + 0d).ToString("0.0", CultureInfo.InvariantCulture) + " m";
        }
    }
}