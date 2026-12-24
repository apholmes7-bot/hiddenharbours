using System;
using System.Collections.Generic;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The album</b>: his pictures newest first, stuck in with paper corners, four to a leaf, and then each
    /// one large on a leaf of its own with everything written under it. Pressing a small one opens its large one.
    /// The pictures are the ones he kept, at a whole number of pixels, never blurred.
    /// </summary>
    public static class NotebookAlbumPages
    {
        private const int Corner = 6;

        public static List<NotebookPageDrawing> Draw(IReadOnlyList<NotebookPhotoEntry> photos, int pictureW, int pictureH,
                                                     int cols, int lines)
        {
            var spreads = new List<NotebookPageDrawing>();
            if (photos == null || photos.Count == 0 || pictureW <= 0 || pictureH <= 0) return spreads;

            int cell = NotebookKit.CellWidth, pitch = NotebookKit.Pitch;
            int down = lines < 12 ? 1 : 2, scale = 1;
            bool Fits(int k) => 2 * Up(pictureW * k + 2, cell) <= cols + 4 &&
                                down * (Up(pictureH * k + 3, pitch) + 2) <= lines;
            while (Fits(scale + 1)) scale++;

            int w = pictureW * scale + 2, h = pictureH * scale + 2;
            int wide = Up(w, cell), tall = Up(h + 1, pitch), free = cols + 4 - 2 * wide;
            int first = free < 1 ? -3 : -2 + free / 3, second = cols + 2 - wide - (free < 1 ? 0 : free / 3);
            int each = down * 2, block = lines / down;
            int smallSpreads = Up(photos.Count, 2 * each);

            for (int i = 0; i < photos.Count; i++)
            {
                if (i % (2 * each) == 0) spreads.Add(new NotebookPageDrawing(cols, lines) { Plain = true });
                NotebookPen pen = spreads[spreads.Count - 1].Leaf(i / each % 2);
                int n = i % each, letter = n % 2 == 1 ? second : first, line = n / 2 * block;
                int x = NotebookPen.XOf(letter), y = NotebookPen.YOf(line);
                Print(pen, photos[i].Number, x, y, w, h);
                pen.Link(x, y, w, (tall + 2) * pitch, smallSpreads + i / 2);
                int caption = n % 2 == 1 ? second : Math.Max(-2, first);
                int room = n % 2 == 1 || first > -3 ? wide : wide - 1;
                pen.Text(caption, line + tall, Shorter(photos[i].Caption, room), NotebookPageInk.Ink, room);
                pen.Text(caption, line + tall + 1, DayOf(photos[i].CaptionWhen), NotebookPageInk.Pencil, room);
            }

            DrawLarge(spreads, photos, pictureW, pictureH, cols, lines);
            return spreads;
        }

        private static void DrawLarge(List<NotebookPageDrawing> spreads, IReadOnlyList<NotebookPhotoEntry> photos,
                                      int pictureW, int pictureH, int cols, int lines)
        {
            const int WidestScale = 3;
            int cell = NotebookKit.CellWidth, pitch = NotebookKit.Pitch, letters = NotebookKit.TitleColsFor(cols);
            int under = lines < 9 ? 2 : 3;
            int scale = Math.Min((NotebookKit.PageWidthFor(cols) - 12) / pictureW,
                                 (lines * pitch - under * pitch - 5) / pictureH);
            scale = Math.Max(1, Math.Min(WidestScale, scale));
            int w = pictureW * scale + 2, h = pictureH * scale + 2;
            int tall = Up(h + 3, pitch), top = Math.Max(0, (lines - tall - under) / 2);
            int x = NotebookPen.TitleX + (letters * cell - 1 - w) / 2, y = NotebookPen.YOf(top) + 2;
            x = Math.Max(NotebookKit.PadL, Math.Min(x, NotebookKit.PageWidthFor(cols) - NotebookKit.PadR - w - 1));

            for (int i = 0; i < photos.Count; i++)
            {
                if (i % 2 == 0) spreads.Add(new NotebookPageDrawing(cols, lines) { Plain = true });
                NotebookPen pen = spreads[spreads.Count - 1].Leaf(i % 2);
                Print(pen, photos[i].Number, x, y, w, h);

                int line = top + tall;
                string caption = photos[i].Caption, pose = photos[i].StripPose ?? "", day = photos[i].CaptionWhen, lead = "";
                if (pose.Length > 0)
                {
                    // What it was doing goes after its name, or where that is too long before the day.
                    string both = caption + ", " + pose.ToLowerInvariant();
                    if (both.Length <= letters) caption = both;
                    else lead = day.Length > 0 ? pose + ", " : pose;
                }
                pen.TextMiddle(line, Shorter(caption, letters), NotebookPageInk.Ink);
                var when = new List<string>();
                if (lead.Length > 0 && day.Length > 0) day = char.ToLowerInvariant(day[0]) + day.Substring(1);
                NotebookPhotoGrid.WrapWords(lead + day, letters, when);
                if (when.Count > under - 1) when = new List<string> { lead + DayOf(day) };
                for (int k = 0; k < when.Count; k++) pen.TextMiddle(line + 1 + k, when[k], NotebookPageInk.Pencil);
            }
        }

        private static void Print(NotebookPen pen, int number, int x, int y, int w, int h)
        {
            pen.Fill(x + 1, y + h, w, 1, NotebookPageInk.Shadow);
            pen.Fill(x, y, w, h, NotebookPageInk.PageLit);
            pen.Photo(number, x + 1, y + 1, w - 2, h - 2);
            for (int j = 0; j < Corner; j++)
            {
                int run = Corner - j;
                pen.Fill(x, y + j, run, 1, NotebookPageInk.TabInk);
                pen.Fill(x + w - run, y + j, run, 1, NotebookPageInk.TabInk);
                pen.Fill(x, y + h - 1 - j, run, 1, NotebookPageInk.TabInk);
                pen.Fill(x + w - run, y + h - 1 - j, run, 1, NotebookPageInk.TabInk);
            }
        }

        /// <summary>The day alone, off "Day 3, St Peters".</summary>
        public static string DayOf(string when)
        {
            if (string.IsNullOrEmpty(when)) return "";
            int comma = when.IndexOf(',');
            return comma > 0 ? when.Substring(0, comma) : when;
        }

        /// <summary>The album's own rule for a caption that does not fit (whole words go from the front, the
        /// count stays), except that one whale alone keeps its kind: "Humpback", not "Whale".</summary>
        public static string Shorter(string caption, int cols)
        {
            if (string.IsNullOrEmpty(caption) || caption.Length <= cols) return caption ?? "";
            const string Whale = " whale";
            if (caption.EndsWith(Whale, StringComparison.Ordinal))
            {
                string kind = caption.Substring(0, caption.Length - Whale.Length);
                if (kind.Length > 0 && kind.IndexOf(' ') < 0 && !char.IsDigit(kind[0]) && kind.Length <= cols) return kind;
            }
            string cut = NotebookPhotoGrid.Shortened(caption, cols);
            return cut.Length == 0 ? "" : char.ToUpperInvariant(cut[0]) + cut.Substring(1);
        }

        private static int Up(int n, int by) => (n + by - 1) / by;
    }
}
