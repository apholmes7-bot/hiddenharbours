using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>The sea at the moment a tide page is drawn. The heights are always asked of the sea itself:
    /// the page keeps no table and no second sum of its own.</summary>
    public sealed class NotebookSea
    {
        public readonly Func<double, float> HeightAt;
        public readonly double Seconds;
        public readonly double SecondsPerDay;
        public readonly float Mean;
        public readonly float Reach;
        public readonly TideTableSettings Table;

        public NotebookSea(Func<double, float> heightAt, double seconds, double secondsPerDay, float mean, float reach,
                           TideTableSettings table)
        {
            HeightAt = heightAt;
            Seconds = seconds;
            SecondsPerDay = secondsPerDay > 0d ? secondsPerDay : 1d;
            Mean = mean;
            Reach = reach;
            Table = table;
        }

        /// <summary>Whole days since the start, the first one 0.</summary>
        public int Day => (int)Math.Floor(Seconds / SecondsPerDay);

        public double Hour => (Seconds / SecondsPerDay - Math.Floor(Seconds / SecondsPerDay)) * 24d;

        public float At(int day, double hour) => HeightAt((day + hour / 24d) * SecondsPerDay);
    }

    /// <summary>One high or low water of a day.</summary>
    public readonly struct NotebookTideTurn
    {
        public readonly double Hour;
        public readonly float Metres;
        public readonly bool High;

        public NotebookTideTurn(double hour, float metres, bool high)
        {
            Hour = hour;
            Metres = metres;
            High = high;
        }
    }

    /// <summary>One day of tide: its turns, and the hours the flats stand bare.</summary>
    public sealed class NotebookTideDay
    {
        private const int Halvings = 24;
        private const int MinutesPerDay = 1440;

        public readonly List<NotebookTideTurn> Turns = new List<NotebookTideTurn>();
        public readonly List<(double From, double To)> Bare = new List<(double, double)>();

        /// <summary>
        /// Read a day off the sea. A turn is where the water stops rising or stops falling, found with the tide
        /// table's own steps (<see cref="TideTableSettings"/>), so the book, the table and the gauge letter the
        /// same minute.
        /// </summary>
        public static NotebookTideDay Read(NotebookSea sea, int day, float bareBelow)
        {
            var result = new NotebookTideDay();
            double slope = Math.Max(0.001d, sea.Table.SlopeStepHours);
            double step = Math.Max(0.001d, sea.Table.ScanStepHours);

            bool Rising(double hour) => sea.At(day, hour + slope) > sea.At(day, hour);

            bool rising = Rising(0d);
            double before = 0d;
            for (double t = step; before < 24d && result.Turns.Count < sea.Table.MaxTurns; t += step)
            {
                if (Rising(t) != rising)
                {
                    double lo = before, hi = t;
                    for (int i = 0; i < Halvings; i++)
                    {
                        double mid = 0.5d * (lo + hi);
                        if (Rising(mid) == rising) lo = mid; else hi = mid;
                    }
                    double hour = 0.5d * (lo + hi);
                    if (hour < 24d) result.Turns.Add(new NotebookTideTurn(hour, sea.At(day, hour), rising));
                    rising = !rising;
                }
                before = t;
            }

            int open = -1;
            for (int m = 0; m < MinutesPerDay; m++)
            {
                bool bare = sea.At(day, m / 60d) < bareBelow;
                if (bare && open < 0) open = m;
                if (!bare && open >= 0)
                {
                    result.Bare.Add((open / 60d, m / 60d));
                    open = -1;
                }
            }
            if (open >= 0) result.Bare.Add((open / 60d, 24d));
            return result;
        }
    }

    /// <summary>
    /// <b>The tide page</b>: today's curve with the hours the flats are bare, the next three days small under
    /// it, and the turns in figures on the facing leaf. Water over sand: where the water falls under the flats
    /// the sand shows light, and that is the hour to dig.
    /// </summary>
    public static class NotebookTidePage
    {
        public const int DaysAhead = 3;
        private const int SmallBookLines = 9;
        private const int BareRows = 3;

        /// <summary>Pixels of the curve to an hour, on a book this wide.</summary>
        public static int PixelsAnHour(int cols) =>
            Math.Max(1, (NotebookKit.TitleColsFor(cols) * NotebookKit.CellWidth - 1) / 24);

        /// <summary>Where the red line stands at this moment, pixels from the curve's left edge. Read every frame
        /// the page is open, so it is one sum and makes nothing.</summary>
        public static int NowPixel(double seconds, double secondsPerDay, int cols)
        {
            double days = seconds / (secondsPerDay > 0d ? secondsPerDay : 1d);
            return (int)Math.Floor((days - Math.Floor(days)) * 24d * PixelsAnHour(cols));
        }

        public static List<NotebookPageDrawing> Draw(NotebookSea sea, NotebookTidePageDef def, int cols, int lines)
        {
            float bareBelow = def != null ? def.FlatsBareBelowMetres : 0f;
            float margin = def != null ? def.ReachMargin : 1f;
            var spreads = new List<NotebookPageDrawing>();
            var page = new NotebookPageDrawing(cols, lines);
            spreads.Add(page);

            bool small = lines < SmallBookLines;
            int letters = NotebookKit.TitleColsFor(cols), n = PixelsAnHour(cols), cell = NotebookKit.CellWidth;
            int mini = lines >= 16 ? 3 : 2;
            int curveLines = small ? 3 : Math.Min(10, lines - 5 - mini);
            NotebookPen left = page.Left, right = page.Right;

            int w = 24 * n, h = curveLines * NotebookKit.Pitch;
            int x = NotebookPen.TitleX + (letters * cell - 1 - w) / 2, y = NotebookPen.YOf(1) - 1;
            NotebookTideDay today = NotebookTideDay.Read(sea, sea.Day, bareBelow);

            left.Head(NotebookNumbers.Format(NotebookPageStrings.TideHead, sea.Day + 1));
            left.Raster(Curve(sea, sea.Day, bareBelow, margin, n, h, edge: true), x, y);
            foreach (NotebookTideTurn turn in today.Turns)
            {
                const int ClockLetters = 5;
                int at = (int)Math.Round((x + turn.Hour * n - NotebookPen.TitleX) / cell - ClockLetters / 2d);
                at = Math.Max(0, Math.Min(letters - ClockLetters, at));
                left.Text(at, turn.High ? 0 : 1 + curveLines, NotebookNumbers.Clock(turn.Hour), NotebookPageInk.Ink);
                left.Fill(x + (int)(turn.Hour * n), turn.High ? y - 1 : y + h - 1, 1, 2, NotebookPageInk.Ink);
            }

            int band = NotebookPen.YOf(curveLines + 2);
            left.Fill(x, band + 6, w, 1, NotebookPageInk.Pencil);
            for (int hour = 0; hour <= 24; hour += 6)
                left.Fill(x + Math.Min(w - 1, hour * n), band + 3, 1, 3, NotebookPageInk.Pencil);
            foreach ((double from, double to) in today.Bare)
            {
                int x0 = x + (int)Math.Round(from * n), x1 = x + (int)Math.Round(to * n);
                left.Fill(x0, band, x1 - x0, 6, NotebookPageInk.Sand);
                left.Fill(x0, band, 1, 6, NotebookPageInk.Ink);
                left.Fill(x1 - 1, band, 1, 6, NotebookPageInk.Ink);
            }

            page.NowPixel = NowPixel(sea.Seconds, sea.SecondsPerDay, cols);
            int now = x + page.NowPixel;
            left.Fill(now, y - 1, 1, h + 1, NotebookPageInk.Red);
            left.Fill(now, band - 1, 1, 8, NotebookPageInk.Red);
            left.Fill(now - 2, y - 2, 5, 1, NotebookPageInk.Red);
            left.Fill(now - 1, y - 1, 3, 1, NotebookPageInk.Red);

            // The hour lettered is the hour the line stands at, so the two agree until it moves again.
            double lineHour = page.NowPixel / (double)n;
            double slope = Math.Max(0.001d, sea.Table.SlopeStepHours);
            bool rising = sea.At(sea.Day, lineHour + slope) > sea.At(sea.Day, lineHour);
            right.Head(NotebookNumbers.Format(NotebookPageStrings.TideNow, NotebookNumbers.Clock(lineHour),
                                              rising ? NotebookPageStrings.Rising : NotebookPageStrings.Falling));
            int turnRows = small ? 4 : 5;
            for (int i = 0; i < today.Turns.Count && i < turnRows; i++)
            {
                NotebookTideTurn turn = today.Turns[i];
                right.Text(0, i, turn.High ? NotebookPageStrings.High : NotebookPageStrings.Low, NotebookPageInk.Pencil);
                right.Text(5, i, NotebookNumbers.Clock(turn.Hour), NotebookPageInk.Ink);
                right.TextRight(i, NotebookNumbers.Height(turn.Metres), NotebookPageInk.Ink, after: 11);
            }

            NotebookPageDrawing second = page;
            int daysLine = curveLines + 4, bareLine = 7;
            if (small)
            {
                second = new NotebookPageDrawing(cols, lines) { NowPixel = page.NowPixel };
                spreads.Add(second);
                second.Left.Head(NotebookPageStrings.NextDays);
                second.Right.Head(NotebookPageStrings.FlatsBare);
                daysLine = 1;
                bareLine = 0;
            }
            else
            {
                bareLine = Math.Min(bareLine, lines - BareRows);
                right.Text(0, bareLine - 1, NotebookPageStrings.FlatsBare, NotebookPageInk.Ink);
            }

            int dayLetters = letters / DaysAhead;
            int dayPixels = Math.Max(1, (dayLetters * cell - 4) / 24);
            for (int i = 0; i < DaysAhead; i++)
            {
                int day = sea.Day + 1 + i, at = i * letters / DaysAhead;
                second.Left.Raster(Curve(sea, day, bareBelow, margin, dayPixels, mini * NotebookKit.Pitch - 2, edge: false),
                                   NotebookPen.XOf(at), NotebookPen.YOf(daysLine));
                string named = NotebookNumbers.Format(NotebookPageStrings.Day, day + 1);
                second.Left.Text(at, daysLine + mini, named.Length < dayLetters ? named : NotebookNumbers.Whole(day + 1),
                                 NotebookPageInk.Pencil);
            }

            for (int i = 0; i < today.Bare.Count && i < BareRows; i++)
            {
                (double from, double to) = today.Bare[i];
                second.Right.Text(0, bareLine + i,
                                  NotebookNumbers.Format(NotebookPageStrings.BareSpan, NotebookNumbers.Clock(from),
                                                         to >= 24d ? NotebookPageStrings.Midnight : NotebookNumbers.Clock(to)),
                                  NotebookPageInk.Pencil);
            }
            if (today.Bare.Count == 0)
                second.Right.Text(0, bareLine, NotebookPageStrings.NotToday, NotebookPageInk.Pencil);
            return spreads;
        }

        /// <summary>One day of water, <paramref name="n"/> pixels an hour: water from the curve down to the level
        /// of the flats, sand under that, light where the water has left it.</summary>
        private static NotebookRaster Curve(NotebookSea sea, int day, float bareBelow, float margin, int n, int h, bool edge)
        {
            float hi = sea.Mean + sea.Reach * margin, lo = sea.Mean - sea.Reach * margin;
            float span = Mathf.Max(0.01f, hi - lo);
            int RowOf(float metres) => Mathf.Clamp(Mathf.RoundToInt((hi - metres) / span * (h - 1)), 0, h - 1);

            var picture = new NotebookRaster(24 * n, h);
            int bed = RowOf(bareBelow), before = -1;
            for (int c = 0; c < picture.Width; c++)
            {
                float metres = sea.At(day, (c + 0.5d) / n);
                int row = RowOf(metres);
                bool dry = metres < bareBelow;
                picture.Fill(c, 0, 1, h, NotebookPageInk.Page);
                if (dry)
                {
                    picture.Fill(c, bed, 1, h - bed, NotebookPageInk.Sand);
                    if (edge) picture.Fill(c, bed, 1, 1, NotebookPageInk.Cloth);
                }
                else
                {
                    picture.Fill(c, row, 1, bed - row, NotebookPageInk.Rule);
                    picture.Fill(c, bed, 1, h - bed, NotebookPageInk.Shadow);
                }

                // Joined to the last column, so a steep tide is one line and not a row of dots.
                int join = before < 0 ? row : before + Math.Sign(row - before);
                int top = Math.Min(join, row), foot = Math.Max(join, row);
                picture.Fill(c, top, 1, foot - top + 1, dry ? NotebookPageInk.Pencil : NotebookPageInk.Ink);
                before = row;
            }
            return picture;
        }
    }
}