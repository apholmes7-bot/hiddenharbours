using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// Where everything on the title page stands, in screen pixels from the top left of the window (y down).
    /// Arithmetic only, so every window size can be measured without a canvas.
    ///
    /// <para>Two whole numbers rule it. <see cref="Paper"/> is how many screen pixels one paper pixel
    /// covers and <see cref="Letter"/> is the same for a letter; nothing is ever drawn at a fraction. The
    /// distances are the title art kit's own (<c>docs/art/rigs/ui/menu-kit-1</c>), counted in paper pixels.</para>
    /// </summary>
    public readonly struct TitleLayout
    {
        // Below this many screen pixels in height the page folds to its small shape: letters at 2, rows a
        // thumb can hit, the smaller wordmark and no wave line.
        private const int SmallBelow = 480, SmallScale = 2, TouchRow = 44, TouchStep = 48;

        // Letters on one line of a tag: more would reach the lighthouse.
        private const int TagColumns = 20;

        // The letters' cell, in letter pixels.
        public const int Advance = 5, Line = 10, Tall = 8;

        public readonly int W, H, Paper, Letter;
        public readonly bool Small;

        public TitleLayout(int width, int height)
        {
            W = Mathf.Max(1, width);
            H = Mathf.Max(1, height);
            Small = H < SmallBelow;
            Paper = Small ? SmallScale : Mathf.Max(SmallScale, ShellScale(W, H));
            Letter = Paper;
        }

        /// <summary>The size the other shell pages draw a paper pixel at in this window.</summary>
        private static int ShellScale(int w, int h)
        {
            const int kit = DialogueBubbleKit.ArtScale;
            float raw = PixelCanvasScale.MatchWidthOrHeight(w, h, PaperUi.ReferenceResolution.x, PaperUi.ReferenceResolution.y, 0.5f);
            return Mathf.RoundToInt(PixelCanvasScale.ScreenPixelsPerKitPixel(PixelCanvasScale.Snap(raw, kit), kit));
        }

        // ---- words ------------------------------------------------------------------------------

        /// <summary>The width of one line of words at <paramref name="letter"/>, without the gap after the last.</summary>
        public static int WordsWidth(string words, int letter)
            => string.IsNullOrEmpty(words) ? 0 : (words.Length * Advance - 1) * letter;

        /// <summary>How many letters fit on a line <paramref name="width"/> wide.</summary>
        public static int Columns(int width, int letter) => Mathf.Max(1, (width + letter) / (Advance * letter));

        /// <summary>How many lines the words take when they are folded between words, and the letters in the
        /// longest of them.</summary>
        public static int LineCount(string words, int columns, out int longest)
        {
            int lines = 1, used = 0;
            longest = 0;
            foreach (string word in words.Split(' '))
            {
                if (used == 0) used = word.Length;
                else if (used + 1 + word.Length <= columns) used += 1 + word.Length;
                else { lines++; used = word.Length; }
                longest = Mathf.Max(longest, used);
            }
            return lines;
        }

        // ---- the page ---------------------------------------------------------------------------

        public int MarginX => (Small ? 22 : 37) * Paper;
        public int BarHeight => 17 * Paper;
        public int BarTop => H - BarHeight;

        /// <summary>Which drawing of the wordmark: its letters are 4 paper pixels thick, or 3 on a small page.</summary>
        public string WordmarkName => Small ? "title_words_3" : "title_words_4";
        private int WordmarkRows => Small ? 54 : 72;
        private int RowStep => Small ? TouchStep : 21 * Paper;

        public Vector2Int Wordmark => new Vector2Int(MarginX - 2 * Paper,
            Small ? 6 * Paper : Round((BarTop - (WordmarkRows + 14) * Paper - 4 * RowStep) * 0.44f));

        public Vector2Int Wave => new Vector2Int(MarginX, Wordmark.y + (WordmarkRows + 3) * Paper);

        /// <summary>One line of the menu, counted from the top.</summary>
        public RectInt Row(int row) => new RectInt(MarginX - 20 * Paper,
            Wordmark.y + (WordmarkRows + (Small ? 1 : 13)) * Paper + row * RowStep,
            (Small ? 100 : 106) * Paper, Small ? TouchRow : 18 * Paper);

        /// <summary>The tag beside a menu line, folded so it stays on the dark water left of the light.</summary>
        public RectInt Tag(RectInt row, string words)
        {
            int h = (LineCount(words, TagColumns, out int longest) * Line + 2) * Letter;
            return new RectInt(row.xMax + 5 * Paper, row.y + (row.height - h) / 2 + Letter / 2,
                               (longest * Advance + 9) * Letter, h);
        }

        // ---- the foot of the page -----------------------------------------------------------------

        public int FootTextY => BarTop + (BarHeight - 11 * Letter) / 2 + Letter;

        public RectInt Key(int x, string key) => new RectInt(x, FootTextY - 2 * Letter,
            WordsWidth(key, Letter) + 7 * Letter, 13 * Letter);

        public int StampX(string stamp) => W - MarginX - WordsWidth(stamp, Letter);

        // ---- the "Start again?" card ----------------------------------------------------------------

        public readonly struct CardRects
        {
            public readonly RectInt Card, Title, Body, Saved, Keep, Overwrite;
            public readonly Vector2Int Tape;
            public readonly int TitleLetter;

            internal CardRects(TitleLayout at, string body)
            {
                int k = at.Paper, t = at.Letter;
                TitleLetter = at.Small ? t : t + 2;
                int x = at.Small ? 14 * k : 29 * k;
                int w = at.Small ? at.W - 28 * k : 232 * k;
                int inset = (at.Small ? 10 : 18) * k, inner = w - inset - 14 * k;
                int titleH = Tall * TitleLetter, columns = Columns(inner, t);
                int bodyH = LineCount(body, columns, out _) * Line * t - 2 * t;
                int buttonW = at.Small ? (inner - 14 * k) / 2 : 150 * k;
                int buttonH = at.Small ? TouchRow : 18 * k;
                int buttons = at.Small ? buttonH : 46 * k;
                int h = 39 * k + titleH + bodyH + Tall * t + buttons;
                int y = Mathf.Max(3 * k, Round((at.H - h) / 2f));
                h = CeilDiv(h, k) * k;   // the sheet is whole paper pixels

                Card = new RectInt(x, y, w, h);
                Tape = new Vector2Int(x + w / 2 - 18 * k, y - (at.Small ? 2 : 5) * k);
                int left = x + inset, down = y + 10 * k;
                Title = new RectInt(left, down, inner, titleH);
                down += titleH + 6 * k;
                Body = new RectInt(left, down, columns * Advance * t + t, bodyH + 2 * t);
                down += bodyH + 7 * k;
                Saved = new RectInt(left, down, inner, Tall * t);
                down += Tall * t + 7 * k;
                Keep = new RectInt(left, down, buttonW, buttonH);
                Overwrite = at.Small
                    ? new RectInt(left + buttonW + 14 * k, down, buttonW, buttonH)
                    : new RectInt(left, down + 25 * k, buttonW, buttonH);
            }
        }

        public CardRects Card(string body) => new CardRects(this, body);

        // ---- the window on the painting ---------------------------------------------------------------

        /// <summary>The part of the painting the window shows, in picture pixels, and the whole number it is enlarged by.</summary>
        public readonly struct PictureWindow
        {
            public readonly int Scale;
            public readonly RectInt Shown;
            /// <summary>False where the moored boat would only peep over the foot bar: she is left out then.</summary>
            public readonly bool Boat;
            public PictureWindow(int scale, RectInt shown, bool boat) { Scale = scale; Shown = shown; Boat = boat; }
        }

        /// <summary>The smallest whole scale at which the painting covers the window with its spare edge to
        /// slide in, the safe middle held in the middle. If that would show only a scrap of the moored boat,
        /// the window slides down until a good part of her stands over the foot bar; if the lighthouse has no
        /// room for that, she is left out.</summary>
        public PictureWindow Window(int pictureW, int pictureH, TitlePictureDef def)
        {
            int spare = def.SpareEdge;
            RectInt safe = def.SafeMiddle;
            int roomW = Mathf.Max(1, pictureW - 2 * spare), roomH = Mathf.Max(1, pictureH - 2 * spare);
            int scale = Mathf.Max(CeilDiv(W, roomW), CeilDiv(H, roomH));
            int w = CeilDiv(W, scale), h = CeilDiv(H, scale);
            int x = Mathf.Clamp(Round(safe.x + safe.width / 2f - w / 2f), spare, pictureW - spare - w);
            int y = Mathf.Clamp(Round(safe.y + safe.height / 2f - h / 2f), spare, pictureH - spare - h);

            int lowest = Mathf.Min(def.LightTop, pictureH - spare - h), enough = def.BoatLine - BarTop / scale;
            if (y + h > def.BoatTop && y < enough && enough <= lowest) y = enough;
            return new PictureWindow(scale, new RectInt(x, y, w, h), y >= enough);
        }

        private static int CeilDiv(int a, int b) => (a + b - 1) / b;
        private static int Round(float v) => Mathf.FloorToInt(v + 0.5f);
    }
}