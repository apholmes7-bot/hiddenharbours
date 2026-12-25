using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary><b>The how-to pages</b>: three drawings down a leaf, a step beside each. A small book gives each
    /// step a leaf of its own.</summary>
    public static class NotebookHowToPages
    {
        public const int DrawingW = 44, DrawingH = 34;
        private const int Steps = 3;

        public static List<NotebookPageDrawing> Draw(IReadOnlyList<NotebookHowToDef> pages, int cols, int lines)
        {
            var spreads = new List<NotebookPageDrawing>();
            if (pages == null) return spreads;
            int letters = NotebookKit.TitleColsFor(cols);
            bool stepALeaf = lines < 12 || cols < 17;
            int pitch = lines / Steps, scale = !stepALeaf && pitch >= 7 && letters >= 28 ? 2 : 1;
            int words = (DrawingW * scale + NotebookKit.CellWidth - 1) / NotebookKit.CellWidth + 1;
            int leaf = 0;

            NotebookPen NextLeaf()
            {
                if (leaf % 2 == 0) spreads.Add(new NotebookPageDrawing(cols, lines));
                return spreads[spreads.Count - 1].Leaf(leaf++ % 2);
            }

            foreach (NotebookHowToDef page in pages)
            {
                if (page == null || page.StepsText == null) continue;
                NotebookPen pen = null;
                for (int s = 0; s < Math.Min(Steps, page.StepsText.Length); s++)
                {
                    if (stepALeaf || s == 0)
                    {
                        pen = NextLeaf();
                        pen.Head(page.Heading);
                    }
                    int line = stepALeaf ? 0 : s * pitch;
                    if (page.Drawings != null && s < page.Drawings.Length)
                    {
                        var drawing = new NotebookPlate { Key = page.Drawings[s], Drawn = new RectInt(0, 0, DrawingW, DrawingH) };
                        pen.Picture(drawing, NotebookPen.XOf(0), NotebookPen.YOf(line), scale);
                    }
                    if (stepALeaf)
                    {
                        pen.Text(10, 0, NotebookNumbers.Format(NotebookPageStrings.Step, s + 1), NotebookPageInk.Pencil);
                        pen.Words(0, 4, letters, 2, page.StepsText[s], NotebookPageInk.Ink);
                    }
                    else pen.Words(words, line, letters - words, pitch, page.StepsText[s], NotebookPageInk.Ink);
                }
            }
            return spreads;
        }
    }
}
