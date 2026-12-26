using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>One spread of the local map: a sheet, or on a small screen as much of it as can be read at once.</summary>
    public sealed class LocalMapView
    {
        public LocalMapDef Map;
        public int Sheet;
        /// <summary>The part of the picture that is shown, from its lower left corner.</summary>
        public RectInt Shown;
        /// <summary>Notebook pixels to one pixel of the picture; always a whole number of screen pixels.</summary>
        public float Scale;

        public LocalMapDef.Sheet Paper => Map.Sheets[Sheet];
        public Vector2 ToShown(Vector2 world) => Paper.ToPicture(world) - (Vector2)Shown.min;

        public bool Holds(Vector2 world)
        {
            Vector2 p = ToShown(world);
            return p.x >= 0f && p.y >= 0f && p.x < Shown.width && p.y < Shown.height;
        }

        /// <summary>How far inside the shown part a place lies, in pixels; less than zero outside it.</summary>
        public float Inside(Vector2 world)
        {
            Vector2 p = ToShown(world);
            float x = Mathf.Min(p.x, Shown.width - p.x), y = Mathf.Min(p.y, Shown.height - p.y);
            return x >= 0f && y >= 0f ? Mathf.Min(x, y) : -new Vector2(Mathf.Min(x, 0f), Mathf.Min(y, 0f)).magnitude;
        }
    }

    /// <summary>
    /// <b>The notebook's map pages.</b> Each sheet of each region reached is one spread, pasted over both leaves, and
    /// they are leafed left and right like any other. It opens at the sheet the player stands on.
    /// </summary>
    public static class LocalMapPages
    {
        /// <summary>A pixel of the map is never less than this many screen pixels, or its words could not be read.</summary>
        public const int LeastScreenPixels = 2;
        /// <summary>Kit pixels left for the arrows at the foot, and at the sides of the pasted sheet.</summary>
        public const int FootPx = 10, SidePx = 1;

        public static List<LocalMapView> Views(IReadOnlyList<string> reached, Func<string, LocalMapDef> map, NotebookFit fit)
        {
            var views = new List<LocalMapView>();
            int across = (2 * (NotebookKit.PageWidthFor(fit.Cols) - SidePx) + NotebookKit.Gutter) * fit.Scale;
            int up = (NotebookKit.PageHeightFor(fit.Lines) - NotebookKit.HeadHeight - FootPx) * fit.Scale;
            foreach (string region in reached)
            {
                LocalMapDef def = map(region);
                if (def == null) continue;
                for (int n = 0; n < def.Sheets.Length; n++)
                {
                    LocalMapDef.Sheet sheet = def.Sheets[n];
                    int k = Mathf.Max(LeastScreenPixels, Mathf.Min(across / sheet.Width, up / sheet.Height));
                    int w = Mathf.Min(sheet.Width, across / k), h = Mathf.Min(sheet.Height, up / k);
                    int cols = (sheet.Width + w - 1) / w, rows = (sheet.Height + h - 1) / h;
                    for (int r = rows - 1; r >= 0; r--)
                        for (int c = 0; c < cols; c++)
                            views.Add(new LocalMapView
                            {
                                Map = def, Sheet = n, Scale = k / (float)fit.Scale,
                                Shown = new RectInt(Part(c, cols, sheet.Width - w), Part(r, rows, sheet.Height - h), w, h),
                            });
                }
            }
            return views;
        }

        private static int Part(int n, int of, int room) => of < 2 ? 0 : n * room / (of - 1);

        public static List<NotebookPageDrawing> Draw(IReadOnlyList<LocalMapView> views, int cols, int lines)
        {
            var pages = new List<NotebookPageDrawing>();
            foreach (LocalMapView view in views)
            {
                var page = new NotebookPageDrawing(cols, lines) { Plain = true, Map = view };
                // The small key on the sheet itself says which sheet this is.
                page.Left.Head(view.Map.Title);
                page.Right.Fill(NotebookPen.TitleX, NotebookPen.HeadRuleY, page.Right.Width - 6 - NotebookPen.TitleX, 1, NotebookPageInk.Ink);
                pages.Add(page);
            }
            return pages;
        }

        /// <summary>The spread the map opens at: of the region she last stood ashore in, the one with that place farthest
        /// from its edge, or else nearest to it; where the place is not known, the one with the wharf.</summary>
        public static int OpensAt(IReadOnlyList<LocalMapView> views, in LocalMapSpot spot)
        {
            int best = 0;
            float most = float.MinValue;
            for (int n = 0; n < views.Count; n++)
            {
                if (views[n].Map.RegionId != spot.Region) continue;
                float worth = spot.Known ? views[n].Inside(spot.At) : 0f;
                if (!spot.Known)
                    foreach (LocalMapDef.Sign sign in views[n].Paper.Signs)
                        if (sign.Kind == LocalPlaceKind.Wharf && views[n].Holds(sign.At)) worth = 1f;
                if (worth <= most) continue;
                most = worth;
                best = n;
            }
            return best;
        }

        /// <summary>Is this the bed she sleeps in now? The last bed she slept in, or before her first night the one
        /// the region keeps for her; none ashore while she sleeps aboard.</summary>
        public static bool IsHerBed(in LocalMapDef.Sign sign, string region, in SleepPlace place)
        {
            if (!place.IsSet) return true;
            if (place.Aboard) return false;
            if (!string.IsNullOrEmpty(place.BedId)) return place.BedId == sign.BedId;
            const float Reach = 6f;      // a save from before beds had names
            return place.Anchor.Region == region && Vector2.Distance(place.Anchor.Position, sign.At) <= Reach;
        }
    }
}