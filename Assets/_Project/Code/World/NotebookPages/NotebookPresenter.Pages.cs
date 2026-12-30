using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The book's drawn pages on the screen: the marks of a <see cref="NotebookPageDrawing"/> put on the two
    /// leaves, the pictures they need loaded while the book is open, and the tide's line moved on.
    /// </summary>
    public sealed partial class NotebookPresenter
    {
        /// <summary>The strip under the last ruled line, and the room its arrow takes at the fore-edge.</summary>
        private const int FootHeight = NotebookKit.PadB;
        private const int FootMarkLane = 12;

        /// <summary>What a test looks for.</summary>
        public const string PagePicturePieceName = "PagePicture";
        public const string PagePhotoPieceName = "PagePhoto";

        private NotebookPageSource _pageSource;
        private IReadOnlyList<NotebookPageDrawing> _drawings = Array.Empty<NotebookPageDrawing>();
        private bool _plain;                       // the spread being drawn is on unruled paper

        private int _tideDay, _tidePixel;          // where the red line stood when the tide was last drawn

        private readonly Dictionary<string, Texture2D> _pageTextures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<(string, RectInt), Sprite> _pageSprites = new Dictionary<(string, RectInt), Sprite>();
        private readonly List<Texture2D> _rasters = new List<Texture2D>();
        private readonly List<Sprite> _rasterSprites = new List<Sprite>();

        /// <summary>
        /// Tell the book where its drawn pages come from. Null puts the running game's back. Like the gear page
        /// and the album, <see cref="WireContent"/> alone leaves them off, so a book wired for an exact tab set
        /// keeps exactly that set.
        /// </summary>
        public void WirePages(NotebookPageSource source)
        {
            _pageSource = source ?? NotebookPageSource.Game();
            _pageSource.Spot = _whereabouts.Now;
        }

        /// <summary>The drawn spread showing, or null when the spread is written.</summary>
        public NotebookPageDrawing Drawing => SpreadIndex < _drawings.Count ? _drawings[SpreadIndex] : null;

        /// <summary>How many pictures the book holds loaded: none once it is shut.</summary>
        public int PagePicturesHeld => _pageTextures.Count + _pageSprites.Count + _rasters.Count + _polaroids.Count +
                                      (_markTexture != null ? 1 : 0);

        /// <summary>How many times a spread has been put on the screen. A test holds an open, still book to
        /// no change here.</summary>
        public int TimesDrawn { get; private set; }

        /// <summary>The cover without the tabs, which stand out past its edge.</summary>
        private int CoverWidth => NotebookKit.SpreadWidthFor(Fit.Cols) - NotebookKit.TabCol;

        /// <summary>The spreads of the tab showing: its drawings, then what is written on it.</summary>
        private void FlowTab()
        {
            NotebookTab tab = _tabs[TabIndex];
            _drawings = tab.Draw();
            if (_drawings.Count == 0) _spreads = NotebookLayout.Paginate(tab.Blocks, Fit.Cols, Fit.Lines);
            else
            {
                _spreads = new List<NotebookSpread>();
                for (int i = 0; i < _drawings.Count; i++) _spreads.Add(new NotebookSpread());
                if (tab.Blocks.Count > 0) _spreads.AddRange(NotebookLayout.Paginate(tab.Blocks, Fit.Cols, Fit.Lines));
            }

            if (_pageSource == null) return;
            double seconds = _pageSource.Seconds(), day = _pageSource.SecondsPerDay();
            _tideDay = (int)Math.Floor(seconds / day);
            _tidePixel = NotebookTidePage.NowPixel(seconds, day, Fit.Cols);
        }

        /// <summary>
        /// The tide page is drawn when it is turned to and again when its line has moved a pixel (some twenty
        /// minutes of the game's day), not every frame. In between this is two sums and makes nothing.
        /// </summary>
        public void FollowTheTide()
        {
            if (_pageSource == null || Drawing == null || Drawing.NowPixel < 0) return;
            double seconds = _pageSource.Seconds(), day = _pageSource.SecondsPerDay();
            if ((int)Math.Floor(seconds / day) == _tideDay &&
                NotebookTidePage.NowPixel(seconds, day, Fit.Cols) == _tidePixel) return;

            int spread = SpreadIndex;
            FlowTab();
            SpreadIndex = Mathf.Clamp(spread, 0, Mathf.Max(0, _spreads.Count - 1));
            Rebuild();
        }

        // ---- the paper ---------------------------------------------------------------------------------

        private const int MarginLineX = 5, RuleLeft = 1, RibbonTail = 8;

        /// <summary>
        /// One leaf of paper, drawn to the book's own size. The baked sheet is one size only, and stretched to
        /// another its lines doubled and thickened under the writing. Every ruled line is printed, whether or not
        /// anything sits on it; the album's paper has none.
        /// </summary>
        private RectTransform DrawPaper(int x, int y, int pageW, int pageH, int lines)
        {
            RectTransform page = AddPiece(_bookRect, "Leaf", null, x, y, pageW, pageH, NotebookPageInk.Shadow);
            AddPiece(page, "Paper", null, 1, 1, pageW - 2, pageH - 2, NotebookPageInk.Page);
            if (_plain) return page;
            for (int r = 0; r < lines; r++)
                AddPiece(page, "Rule", null, RuleLeft, NotebookKit.HeadHeight + r * NotebookKit.Pitch + NotebookKit.RuleRow,
                         pageW - 2 * RuleLeft, 1, NotebookPageInk.Rule);
            AddPiece(page, "MarginRule", null, MarginLineX, 3, 1, pageH - 5, NotebookPageInk.Red);
            return page;
        }

        /// <summary>The ribbon lies down the gutter and hangs out under the book, clear of both leaves.</summary>
        private void DrawRibbon(int x)
        {
            int length = NotebookKit.SpreadHeightFor(Fit.Lines) + RibbonTail;
            RectTransform ribbon = AddPiece(_bookRect, "Ribbon", null, x, 0, NotebookKit.RibbonWidth, length, NotebookPageInk.RedDeep);
            AddPiece(ribbon, "RibbonLight", null, 1, 0, 1, length, NotebookPageInk.Red);
        }

        /// <summary>The arrow in a leaf's bottom corner: there is another page that way.</summary>
        private void DrawArrow(string name, int x, int y, int way)
        {
            RectTransform arrow = AddPiece(_bookRect, name, null, x, y, 4, 7, Color.clear);
            for (int row = 0; row < 7; row++)
            {
                int along = row < 4 ? row : 6 - row;
                AddPiece(arrow, "Mark", null, way > 0 ? along : 3 - along, row, 1, 1, NotebookPageInk.Pencil);
            }
        }

        // ---- the tick boxes ----------------------------------------------------------------------------

        private const int BoxPx = 7;

        // The tick, two pixels thick, from its short stroke up and out of the box's top right corner.
        private static readonly (int X, int Y)[] TickStrokes = { (1, 3), (2, 4), (3, 4), (4, 3), (5, 1), (6, -1) };

        /// <summary>A step's box, whole on all four sides; done, it is paler and carries a tick.</summary>
        private void DrawBox(RectTransform page, int x, int y, bool ticked)
        {
            RectTransform box = AddPiece(page, ticked ? "BoxTicked" : "Box", null, x, y, BoxPx, BoxPx, Color.clear);
            Color line = ticked ? NotebookPageInk.PencilFaint : NotebookPageInk.Ink;
            AddPiece(box, "Side", null, 0, 0, BoxPx, 1, line);
            AddPiece(box, "Side", null, 0, BoxPx - 1, BoxPx, 1, line);
            AddPiece(box, "Side", null, 0, 1, 1, BoxPx - 2, line);
            AddPiece(box, "Side", null, BoxPx - 1, 1, 1, BoxPx - 2, line);
            if (!ticked) return;
            foreach ((int tx, int ty) in TickStrokes) AddPiece(box, "Tick", null, tx, ty, 1, 2, NotebookPageInk.RedDeep);
        }

        // ---- the marks ---------------------------------------------------------------------------------

        private void DrawMarks(NotebookPageDrawing drawing, RectTransform left, RectTransform right)
        {
            foreach (NotebookMark mark in drawing.Marks)
            {
                RectTransform leaf = mark.Leaf == 0 ? left : right;
                switch (mark.Kind)
                {
                    case NotebookMarkKind.Text:
                        AddText(leaf, mark.Text, mark.X, mark.Y, mark.W, mark.Ink);
                        break;
                    case NotebookMarkKind.Fill:
                        AddPiece(leaf, "Mark", null, mark.X, mark.Y, mark.W, mark.H, mark.Ink);
                        break;
                    case NotebookMarkKind.Picture:
                        Sprite picture = PagePicture(mark.Text, mark.Drawn);
                        // Right art or none: a picture that is not there leaves the paper bare.
                        if (picture != null)
                            AddPiece(leaf, PagePicturePieceName, picture, mark.X, mark.Y, mark.W, mark.H, Color.white);
                        break;
                    case NotebookMarkKind.Photo:
                        DrawPagePhoto(leaf, mark);
                        break;
                    case NotebookMarkKind.Raster:
                        AddPiece(leaf, PagePicturePieceName, RasterSprite(mark.Raster), mark.X, mark.Y, mark.W, mark.H, Color.white);
                        break;
                }
            }
        }

        /// <summary>A kept picture at a whole number of screen pixels to each of its own, in the middle of its
        /// room; one larger than a small book's print has whole squares of its pixels averaged into one. One that
        /// cannot be read leaves the print blank.</summary>
        private void DrawPagePhoto(RectTransform leaf, in NotebookMark mark)
        {
            if (!TryPhoto(mark.Photo, out NotebookPhotoEntry photo)) return;
            if (!PhotoThumbnail.TryReadSize(photo.Thumbnail, out int fullW, out int fullH)) return;
            int less = Mathf.Max(1, Mathf.CeilToInt(fullW / (float)mark.W), Mathf.CeilToInt(fullH / (float)mark.H));
            Sprite picture = PolaroidSprite(photo.Number, photo.Thumbnail, out int w, out int h, less);
            if (picture == null) return;
            int scale = Mathf.Min(mark.W / w, mark.H / h);
            if (scale < 1) return;
            AddPiece(leaf, PagePhotoPieceName, picture, mark.X + (mark.W - w * scale) / 2,
                     mark.Y + (mark.H - h * scale) / 2, w * scale, h * scale, Color.white);
        }

        private Sprite PagePicture(string key, RectInt drawn)
        {
            if (_pageSprites.TryGetValue((key, drawn), out Sprite held) && held != null) return held;
            if (!_pageTextures.TryGetValue(key, out Texture2D texture) || texture == null)
            {
                texture = Resources.Load<Texture2D>(key);
                if (texture == null) return null;
                _pageTextures[key] = texture;
            }
            if (drawn.xMax > texture.width || drawn.yMax > texture.height) return null;

            var rect = new Rect(drawn.x, texture.height - drawn.yMax, drawn.width, drawn.height);
            Sprite sprite = Sprite.Create(texture, rect, new Vector2(0f, 1f), 1f, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            _pageSprites[(key, drawn)] = sprite;
            return sprite;
        }

        private Sprite RasterSprite(NotebookRaster raster)
        {
            var texture = new Texture2D(raster.Width, raster.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            var rows = new Color32[raster.Pixels.Length];
            for (int y = 0; y < raster.Height; y++)
                Array.Copy(raster.Pixels, y * raster.Width, rows, (raster.Height - 1 - y) * raster.Width, raster.Width);
            texture.SetPixels32(rows);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, raster.Width, raster.Height), new Vector2(0f, 1f), 1f,
                                          0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            _rasters.Add(texture);
            _rasterSprites.Add(sprite);
            return sprite;
        }

        // ---- letting go ----------------------------------------------------------------------------------

        /// <summary>Take the last spread off the leaves, now rather than at the end of the frame, so a page turn
        /// never shows both.</summary>
        private void TakePiecesDown()
        {
            TimesDrawn++;
            ForgetTheMap();
            for (int i = _bookRect.childCount - 1; i >= 0; i--)
            {
                GameObject child = _bookRect.GetChild(i).gameObject;
                child.transform.SetParent(null, false);
                child.SetActive(false);
                // Deferred Destroy needs a frame to defer TO, and outside play mode there is not one: Unity
                // refuses the call by name.
                DestroyAsset(child);
            }
            ReleaseRasters();
        }

        /// <summary>The book is shut: its drawn pages come down and every picture they held is let go.</summary>
        private void LetPagesGo()
        {
            if (_pageSource == null) return;
            if (_bookRect != null) TakePiecesDown();
            _purseLabel = null;
            _registerLabel = null;
            _weightLabel = null;
            _coins = null;
            _drawings = Array.Empty<NotebookPageDrawing>();
            ReleasePagePictures();
            ReleasePolaroids();
        }

        private void ReleaseRasters()
        {
            foreach (Sprite s in _rasterSprites) if (s != null) DestroyAsset(s);
            foreach (Texture2D t in _rasters) if (t != null) DestroyAsset(t);
            _rasterSprites.Clear();
            _rasters.Clear();
        }

        private void ReleasePagePictures()
        {
            ReleaseRasters();
            ReleaseMarks();
            foreach (Sprite s in _pageSprites.Values) if (s != null) DestroyAsset(s);
            _pageSprites.Clear();
            foreach (Texture2D t in _pageTextures.Values) if (t != null) Resources.UnloadAsset(t);
            _pageTextures.Clear();
        }
    }
}
