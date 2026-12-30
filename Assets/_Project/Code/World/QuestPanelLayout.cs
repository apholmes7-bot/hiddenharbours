using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>The corner note's size, chosen for a screen. Kit pixels, integer scale.</summary>
    public readonly struct QuestPanelFit
    {
        /// <summary>Whole-number magnification. Never fractional — see <see cref="QuestPanelLayout"/>.</summary>
        public readonly int Scale;

        /// <summary>Characters across the writing area.</summary>
        public readonly int Cols;

        /// <summary>Ruled lines the note is tall — the rows the text actually needs, not a constant.</summary>
        public readonly int Lines;

        /// <summary>
        /// True when the text did not fit in <see cref="QuestPanelLayout.MaxLines"/> and rows were
        /// dropped. Reported rather than swallowed: a hint that silently loses its last line reads as a
        /// writing mistake, and the writing lane has no way to see it otherwise.
        /// </summary>
        public readonly bool Overflowed;

        public QuestPanelFit(int scale, int cols, int lines, bool overflowed)
        {
            Scale = scale; Cols = cols; Lines = lines; Overflowed = overflowed;
        }

        /// <summary>The note's width in KIT pixels (before <see cref="Scale"/>).</summary>
        public int WidthPx => NotebookKit.PageWidthFor(Cols);

        /// <summary>The note's height in KIT pixels (before <see cref="Scale"/>).</summary>
        public int HeightPx => NotebookKit.PageHeightFor(Lines);

        /// <summary>What it actually occupies on screen.</summary>
        public int ScreenWidthPx => WidthPx * Scale;

        /// <summary>What it actually occupies on screen.</summary>
        public int ScreenHeightPx => HeightPx * Scale;
    }

    /// <summary>
    /// <b>Where the current quest sits, and how big</b> — a leaf off the notebook, pinned in the
    /// LOWER-RIGHT corner (the owner's 2026-08-22 diegetic ruling).
    ///
    /// <para>It replaced a bottom-CENTRE banner of plain white text. The banner was the last thing on
    /// screen that told the player something in the game's own voice while pretending to be the game's
    /// own UI; drawn as a page in his hand, in the notebook's stock and ink, it says the same words as
    /// something he wrote down. The corner is chosen and not merely free: bottom-centre is the nav
    /// cluster's and the helm dash's, and the note must never be the thing sitting on the compass.</para>
    ///
    /// <para><b>Integer scale only</b>, for the same reason the book has it — a pixel face on a
    /// fractional scale shimmers, and the note is set in the book's baked face.</para>
    ///
    /// <para>Pure: no Unity objects, no screen reads. <see cref="QuestPanelPresenter"/> holds the
    /// drawing, so every number here is provable headlessly.</para>
    /// </summary>
    public static class QuestPanelLayout
    {
        /// <summary>
        /// Characters across. 30 holds the longest shipped nudge — "Walk the bared sandbar east to Nine
        /// Mile Creek before the tide floods it back.", 77 characters — in three lines, with a fourth in
        /// hand. Wider would start to read as a paragraph rather than a note.
        /// </summary>
        public const int Cols = 30;

        /// <summary>
        /// The most ruled lines the note may grow to. A corner note that runs past four lines has
        /// stopped being a glance and become something to read, which is what the book itself is for.
        /// </summary>
        public const int MaxLines = 4;

        /// <summary>How much of the screen the note may occupy, width and height. Small on purpose: the
        /// picture is the game.</summary>
        // A 179-pixel leaf needs 358 pixels at 2x on a 960-wide window.
        public const float RoomWidthFraction = 0.38f;
        public const float RoomHeightFraction = 0.30f;

        /// <summary>The inset from the screen corner, in the note's OWN pixels — so it sits eight of its
        /// own pixels off the edge at every scale, rather than drifting to the rim on a big screen.</summary>
        public const int MarginPx = 8;

        /// <summary>
        /// The note's lines for a hint, wrapped at <see cref="Cols"/> and capped at
        /// <see cref="MaxLines"/>. Empty (never null) for empty text — "nothing to say" is a real answer
        /// and the presenter draws nothing at all for it.
        /// </summary>
        public static List<string> Rows(string text)
        {
            if (string.IsNullOrEmpty(text)) return new List<string>();

            // Keep individual errands on separate ruled lines. The notebook wraps spaces only.
            List<string> rows;
            if (text.IndexOf('\n') < 0) rows = NotebookLayout.Wrap(text, Cols);
            else
            {
                rows = new List<string>();
                foreach (string line in text.Split('\n')) rows.AddRange(NotebookLayout.Wrap(line, Cols));
            }
            if (rows.Count > MaxLines) rows.RemoveRange(MaxLines, rows.Count - MaxLines);
            return rows;
        }

        /// <summary>
        /// The largest note that fits its corner of the screen at whole magnification.
        ///
        /// <para>Search order is the book's: biggest scale first, because at these sizes legibility is
        /// the scarce thing. A screen too small for even scale 1 still gets scale 1 — a note slightly
        /// over its allowance is better than no quest at all, and the fractions are a budget rather than
        /// a hard edge.</para>
        /// </summary>
        public static QuestPanelFit Fit(int rowCount, int screenW, int screenH)
        {
            bool overflowed = rowCount > MaxLines;
            int lines = Mathf.Clamp(rowCount, 1, MaxLines);

            int roomW = Mathf.FloorToInt(Mathf.Max(0, screenW) * RoomWidthFraction);
            int roomH = Mathf.FloorToInt(Mathf.Max(0, screenH) * RoomHeightFraction);

            int w = NotebookKit.PageWidthFor(Cols);
            int h = NotebookKit.PageHeightFor(lines);

            for (int scale = NotebookKit.MaxScale; scale > 1; scale--)
            {
                if (w * scale <= roomW && h * scale <= roomH)
                    return new QuestPanelFit(scale, Cols, lines, overflowed);
            }

            return new QuestPanelFit(1, Cols, lines, overflowed);
        }

        /// <summary>
        /// Where the note's LOWER-RIGHT corner goes, for a rect anchored and pivoted to the screen's
        /// lower-right: left by the margin, up by the margin. Both in screen pixels, so the margin
        /// scales with the note.
        /// </summary>
        public static Vector2 AnchoredPosition(in QuestPanelFit fit)
            => new Vector2(-MarginPx * fit.Scale, MarginPx * fit.Scale);

        /// <summary>
        /// <see cref="AnchoredPosition(in QuestPanelFit)"/>, kept out of what the helm's UI covers
        /// (ADR 0050, <see cref="HelmFootprint"/>): straight up out of its corner, its column kept,
        /// until it clears the covered area's top by its own margin (<see cref="MarginPx"/> of its own
        /// pixels) — above a full-width band, and above a card that reaches it. Exactly the corner with
        /// nothing covered, and whenever the covered area does not reach it.
        /// </summary>
        public static Vector2 AnchoredPosition(in QuestPanelFit fit, in HelmFootprintArea covered,
                                               float screenW, float screenH)
        {
            Vector2 home = AnchoredPosition(in fit);
            if (covered.IsNone) return home;
            float lift = covered.LiftToClear(NoteScreenRect(in fit, screenW, screenH), MarginPx * fit.Scale);
            return lift > 0f ? new Vector2(home.x, home.y + lift) : home;
        }

        /// <summary>The note's box in SCREEN pixels where it actually stands for what the helm covers:
        /// <see cref="NoteScreenRect(in QuestPanelFit, float, float)"/> lifted by the same rule as
        /// <see cref="AnchoredPosition(in QuestPanelFit, in HelmFootprintArea, float, float)"/>. This is
        /// what the note states through <see cref="QuestNoteFootprint"/> for the interaction prompt to
        /// stand clear of.</summary>
        public static Rect NoteScreenRect(in QuestPanelFit fit, in HelmFootprintArea covered,
                                          float screenW, float screenH)
        {
            Rect box = NoteScreenRect(in fit, screenW, screenH);
            box.y += AnchoredPosition(in fit, in covered, screenW, screenH).y - AnchoredPosition(in fit).y;
            return box;
        }

        /// <summary>The note's box in SCREEN pixels (bottom-left origin) at home in its corner, on a
        /// <paramref name="screenW"/>×<paramref name="screenH"/> screen. Its canvas is one screen pixel
        /// per unit, so the anchored position is already in pixels.</summary>
        public static Rect NoteScreenRect(in QuestPanelFit fit, float screenW, float screenH)
        {
            Vector2 a = AnchoredPosition(in fit);
            float right = screenW + a.x;
            return new Rect(right - fit.ScreenWidthPx, a.y, fit.ScreenWidthPx, fit.ScreenHeightPx);
        }

        // ---- the fold (owner ask 2026-11-16: "a way to minimize hide the current tasks ui") ----------

        /// <summary>
        /// The open note's HEAD, in screen pixels where the note actually stands: the strip the TASKS
        /// label is lettered on. A click here folds the note down to its chip. The head and not the whole
        /// leaf, so a click meant for the world that strays onto the step's words does not fold it.
        /// </summary>
        public static Rect HeadScreenRect(in QuestPanelFit fit, in HelmFootprintArea covered,
                                          float screenW, float screenH)
        {
            Rect box = NoteScreenRect(in fit, in covered, screenW, screenH);
            float head = NotebookKit.HeadHeight * fit.Scale;
            return new Rect(box.x, box.yMax - head, box.width, head);
        }

        /// <summary>
        /// Characters across the folded chip's writing: the head label, a space and a one-digit count
        /// ("TASKS 1"), then a space and the open mark. The chip is the note folded up to its head, so it
        /// is lettered exactly as the head is.
        /// </summary>
        public const int ChipCols = 9;

        /// <summary>The folded chip's width in KIT pixels (before scale): the leaf's own margins and
        /// cursor lane around <see cref="ChipCols"/> characters.</summary>
        public static int ChipWidthPx
            => NotebookKit.PadL + NotebookKit.CursorLane + NotebookKit.CellWidth * ChipCols + NotebookKit.PadR;

        /// <summary>The folded chip's height in KIT pixels: one head strip, the note folded to it.</summary>
        public static int ChipHeightPx => NotebookKit.HeadHeight;

        /// <summary>
        /// The folded chip's box in SCREEN pixels: in the note's own corner at the note's own scale (so
        /// folding never moves the corner or changes the pixel size of the face), kept out of what the
        /// helm covers by the same rule as the note.
        /// </summary>
        public static Rect ChipScreenRect(int scale, in HelmFootprintArea covered, float screenW, float screenH)
        {
            int s = Mathf.Max(1, scale);
            float w = ChipWidthPx * s, h = ChipHeightPx * s, margin = MarginPx * s;
            var home = new Rect(screenW - margin - w, margin, w, h);
            if (covered.IsNone) return home;
            home.y += covered.LiftToClear(home, margin);
            return home;
        }

        /// <summary>Where the chip's LOWER-RIGHT corner goes, for a rect anchored and pivoted to the
        /// screen's lower-right (the note's own rect, re-used).</summary>
        public static Vector2 ChipAnchoredPosition(int scale, in HelmFootprintArea covered,
                                                   float screenW, float screenH)
        {
            Rect box = ChipScreenRect(scale, in covered, screenW, screenH);
            return new Vector2(box.xMax - screenW, box.y);
        }

        /// <summary>
        /// The chip's flash: on for <paramref name="blinkSeconds"/>, off for as long, from the moment the
        /// signal started. <paramref name="elapsed"/> is time since it started. Starts ON, so the very
        /// frame a task changes is the frame the chip answers.
        /// </summary>
        public static bool SignalLit(float elapsed, float blinkSeconds)
        {
            if (!(blinkSeconds > 0f)) return true;
            return Mathf.FloorToInt(Mathf.Max(0f, elapsed) / blinkSeconds) % 2 == 0;
        }
    }

    /// <summary>
    /// <b>The folded chip's signal</b>: a short gold flash when a task is added or finished while the
    /// note is folded. It never re-opens the note (the owner's ask: the player folded it, it stays
    /// folded). Pure, so the whole rule is provable headlessly; the presenter only ticks and tints.
    /// </summary>
    public sealed class QuestChipSignal
    {
        private float _duration;
        private float _elapsed;

        /// <summary>True while the chip is flashing.</summary>
        public bool Active => _elapsed < _duration;

        /// <summary>Seconds since the flash began.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Does this change of the note's line call for a flash? Only as a chip (shown, the note
        /// says it; hidden, task changes are silent), and only for a real change: a task added (nothing
        /// to something), finished (something to nothing) or moved on (one step to the next).</summary>
        public static bool Calls(TasksNoteMode mode, string before, string after)
        {
            if (mode != TasksNoteMode.Chip) return false;
            if (string.IsNullOrEmpty(before) && string.IsNullOrEmpty(after)) return false;
            return !string.Equals(before, after, System.StringComparison.Ordinal);
        }

        public void Start(float seconds)
        {
            _duration = Mathf.Max(0f, seconds);
            _elapsed = 0f;
        }

        public void Stop()
        {
            _duration = 0f;
            _elapsed = 0f;
        }

        public void Tick(float deltaSeconds)
        {
            if (!Active) return;
            _elapsed = Mathf.Min(_duration, _elapsed + Mathf.Max(0f, deltaSeconds));
        }
    }
}
