using System;
using System.Collections.Generic;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The album</b>: his pictures newest first, stuck in with paper corners, one to a leaf with what it
    /// is, the day and the place written under it. A print has the size the camera keeps now; an older, smaller
    /// picture stands in the same print at a whole number of pixels, never blurred.
    /// </summary>
    public static class NotebookAlbumPages
    {
        private const int Corner = 6;
        private const int WidestScale = 3;
        private const int WideLetters = 28;

        public static List<NotebookPageDrawing> Draw(IReadOnlyList<NotebookPhotoEntry> photos, int pictureW, int pictureH,
                                                     int cols, int lines)
        {
            var spreads = new List<NotebookPageDrawing>();
            if (photos == null || photos.Count == 0 || pictureW <= 0 || pictureH <= 0) return spreads;

            int pitch = NotebookKit.Pitch, letters = NotebookKit.TitleColsFor(cols);
            // A wide leaf has the day and the place on one line; a low one has room for no more.
            int under = lines < 9 || letters >= WideLetters ? 2 : 3;
            int roomW = NotebookKit.PageWidthFor(cols) - 12, roomH = (lines - under) * pitch - 5;
            // As large as the leaf takes, in whole steps. A book too small for it has the print at a half, a third.
            int scale = Math.Max(1, Math.Min(WidestScale, Math.Min(roomW / pictureW, roomH / pictureH)));
            int less = Math.Max(1, Math.Max(Up(pictureW, roomW), Up(pictureH, roomH)));
            int w = Up(pictureW, less) * scale + 2, h = Up(pictureH, less) * scale + 2;
            int tall = Up(h + 3, pitch), top = Math.Max(0, (lines - tall - under) / 2);
            int x = (NotebookKit.PageWidthFor(cols) - w) / 2, y = NotebookPen.YOf(top) + 2;
            for (int i = 0; i < photos.Count; i++)
            {
                if (i % 2 == 0) spreads.Add(new NotebookPageDrawing(cols, lines) { Plain = true });
                NotebookPen pen = spreads[spreads.Count - 1].Leaf(i % 2);
                Print(pen, photos[i].Number, x, y, w, h);

                int line = top + tall;
                string caption = photos[i].Caption, pose = photos[i].Pose ?? "", day = photos[i].CaptionWhen, lead = "";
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
            return spreads;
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
