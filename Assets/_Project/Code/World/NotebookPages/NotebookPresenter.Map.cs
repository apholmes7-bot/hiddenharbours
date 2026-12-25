using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The map page: the sheet pasted over both leaves, and the live mark on it.</b> The mark is one piece that is
    /// moved and turned as she goes; the page is not drawn again for it and nothing is allocated for a step.
    /// </summary>
    public sealed partial class NotebookPresenter
    {
        public const string MapSheetPieceName = "MapSheet";
        public const string MapMarkPieceName = "MapMark";

        private const int MarkPx = 15, Ways = 8, HollowMark = Ways + 1, MarkEdge = 7;

        private readonly RegionReachedNote _reachedNote = new RegionReachedNote();
        private readonly IFlagStore _reachedFlags = NotebookContentSource.Flags();
        private readonly LocalMapWhereabouts _whereabouts = new LocalMapWhereabouts(() => LocalMapPresentRegion.Id);
        private LocalMapView _mapShown;
        private RectTransform _mapMark;
        private Image _mapMarkImage, _mapWordsMark;
        private Text _mapWords;
        private Sprite[] _markSprites;             // facing each way round from the north, then without a way, then hollow
        private Texture2D _markTexture;

        /// <summary>Where the player is as the map knows it, for whoever draws or checks the page.</summary>
        public LocalMapWhereabouts Whereabouts => _whereabouts;

        /// <summary>The mark on the page, or null while no map is showing or she is not on this sheet.</summary>
        public RectTransform MapMark => _mapMark != null && _mapMark.gameObject.activeSelf ? _mapMark : null;

        /// <summary>The words beside the mark's likeness at the head of the page.</summary>
        public string MapWords => _mapWords != null ? _mapWords.text : "";

        private void DrawLocalMap(LocalMapView view, RectTransform right, int inset, int pageW)
        {
            _mapShown = view;
            LocalMapDef.Sheet paper = view.Paper;
            Sprite picture = PagePicture(paper.Picture, FromTop(view.Shown, paper.Height));
            if (picture == null) { _mapShown = null; return; }

            int wide = 2 * pageW + NotebookKit.Gutter;
            RectTransform sheet = AddPiece(_bookRect, MapSheetPieceName, picture, 0, 0, view.Shown.width, view.Shown.height, Color.white);
            // The sheet's own pixels are finer than the book's; whole screen pixels all the same.
            float left = Snapped(inset + (wide - view.Shown.width * view.Scale) * 0.5f), top = inset + NotebookKit.HeadHeight;
            sheet.anchoredPosition = new Vector2(left, -top);
            sheet.localScale = new Vector3(view.Scale, view.Scale, 1f);

            SleepPlace sleeps = RestLocker.Place(_pageSource != null ? _pageSource.Save() : null);
            foreach (LocalMapDef.Sign sign in paper.Signs)
            {
                if (string.IsNullOrEmpty(sign.BedId) || !LocalMapPages.IsHerBed(sign, view.Map.RegionId, sleeps)) continue;
                var seen = new RectInt();
                seen.SetMinMax(Vector2Int.Max(sign.Area.min, view.Shown.min), Vector2Int.Min(sign.Area.max, view.Shown.max));
                if (seen.width <= 0 || seen.height <= 0) continue;
                var part = new RectInt(seen.x - sign.Area.x, sign.Area.yMax - seen.yMax, seen.width, seen.height);
                Sprite words = PagePicture(sign.Picture, part);
                if (words != null)
                    AddPiece(sheet, PagePicturePieceName, words, seen.x - view.Shown.x, view.Shown.yMax - seen.yMax, seen.width, seen.height, Color.white);
            }

            EnsureMarks();
            _mapMark = AddPiece(sheet, MapMarkPieceName, _markSprites[0], 0, 0, MarkPx, MarkPx, Color.white);
            _mapMark.pivot = new Vector2(0.5f, 0.5f);
            _mapMarkImage = _mapMark.GetComponent<Image>();

            RectTransform likeness = AddPiece(right, MapMarkPieceName, _markSprites[0], 0, 0, MarkPx, MarkPx, Color.white);
            likeness.localScale = new Vector3(view.Scale, view.Scale, 1f);
            likeness.anchoredPosition = new Vector2(NotebookPen.TitleX - Snapped(MarkPx * view.Scale) - 1f, -1f);
            _mapWordsMark = likeness.GetComponent<Image>();
            _mapWords = AddText(right, " ", NotebookPen.TitleX, NotebookPen.HeadTextY, right != null ? pageW - NotebookPen.TitleX : 0, NotebookPageInk.Ink);
            FollowTheMark();
        }

        private float Snapped(float kitPixels) => Mathf.Round(kitPixels * Fit.Scale) / Fit.Scale;

        private static RectInt FromTop(RectInt part, int height) => new RectInt(part.x, height - part.yMax, part.width, part.height);

        /// <summary>Puts the mark where she is now. Called every frame the map is open; does nothing otherwise.</summary>
        public void FollowTheMark()
        {
            if (_mapShown == null || _mapMark == null) return;
            LocalMapSpot spot = _whereabouts.Now();
            bool here = _mapShown.Map.RegionId == LocalMapPresentRegion.Id;
            bool shown = here && spot.Known && _mapShown.Holds(spot.At);
            bool off = false;
            string words;
            if (!here) words = "";
            else if (spot.Aboard) words = spot.AtSea ? NotebookPageStrings.MapAtSea : NotebookPageStrings.MapAboard;
            else if (shown) words = NotebookPageStrings.MapHere;
            else if (OnAnotherPage(spot)) words = NotebookPageStrings.MapOtherSheet;
            else { words = NotebookPageStrings.MapOff; off = spot.Known; }

            if (_mapMark.gameObject.activeSelf != (shown || off)) _mapMark.gameObject.SetActive(shown || off);
            if (shown || off)
            {
                Vector2 at = _mapShown.ToShown(spot.At);
                // Whole pixels of the sheet, so the mark never swims; at the sheet's edge when she is past it.
                at.x = Mathf.Clamp(Mathf.Floor(at.x), MarkEdge, _mapShown.Shown.width - MarkEdge - 1) + 0.5f;
                at.y = Mathf.Clamp(Mathf.Floor(at.y), MarkEdge, _mapShown.Shown.height - MarkEdge - 1) + 0.5f;
                var place = new Vector2(at.x, at.y - _mapShown.Shown.height);
                if (_mapMark.anchoredPosition != place) _mapMark.anchoredPosition = place;
            }

            Sprite face = _markSprites[spot.Aboard ? HollowMark : WayOf(off ? spot.At - Middle(_mapShown) : spot.Facing)];
            if (_mapMarkImage.sprite != face) _mapMarkImage.sprite = face;
            if (_mapWordsMark.sprite != face) _mapWordsMark.sprite = face;
            bool likeness = words.Length > 0;
            if (_mapWordsMark.enabled != likeness) _mapWordsMark.enabled = likeness;
            if (_mapWords != null && !ReferenceEquals(_mapWords.text, words)) _mapWords.text = words;
        }

        private static Vector2 Middle(LocalMapView view) =>
            view.Paper.Origin + ((Vector2)view.Shown.min + (Vector2)view.Shown.size * 0.5f) * view.Paper.MetresPerPixel;

        private bool OnAnotherPage(in LocalMapSpot spot)
        {
            if (!spot.Known) return false;
            for (int n = 0; n < _drawings.Count; n++)
                if (_drawings[n].Map != null && _drawings[n].Map.Map == _mapShown.Map && _drawings[n].Map.Holds(spot.At)) return true;
            return false;
        }

        /// <summary>Which of the eight ways round from the north, clockwise; the mark without a way for none.</summary>
        public static int WayOf(Vector2 facing) => facing.sqrMagnitude < 0.0001f ? Ways
            : (Mathf.RoundToInt(Mathf.Atan2(facing.x, facing.y) * Ways / (2f * Mathf.PI)) + Ways) % Ways;

        // ---- the mark ------------------------------------------------------------------------------------

        private void EnsureMarks()
        {
            if (_markTexture != null) return;
            const int Kinds = Ways + 2;
            _markTexture = new Texture2D(MarkPx * Kinds, MarkPx, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[MarkPx * Kinds * MarkPx];
            _markSprites = new Sprite[Kinds];
            for (int kind = 0; kind < Kinds; kind++)
            {
                for (int y = 0; y < MarkPx; y++)
                    for (int x = 0; x < MarkPx; x++) px[y * MarkPx * Kinds + kind * MarkPx + x] = MarkPixel(kind, x - MarkPx / 2, y - MarkPx / 2);
                _markSprites[kind] = Sprite.Create(_markTexture, new Rect(kind * MarkPx, 0, MarkPx, MarkPx), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
                _markSprites[kind].hideFlags = HideFlags.DontSave;
            }
            _markTexture.SetPixels32(px);
            _markTexture.Apply(false, true);
        }

        /// <summary>A red arrow pointing the way she faces, round where that is not known, an ink line round it and bare paper round that;
        /// hollow, only the ring.</summary>
        private static Color32 MarkPixel(int kind, int x, int y)
        {
            bool Red(int px, int py)
            {
                if (kind >= Ways) return px * px + py * py <= 10;
                float angle = kind * 2f * Mathf.PI / Ways, along = px * Mathf.Sin(angle) + py * Mathf.Cos(angle);
                float aside = Mathf.Abs(px * Mathf.Cos(angle) - py * Mathf.Sin(angle));
                // A head and a shaft, so that it reads as an arrow whichever way she faces.
                return along >= -4.2f && along <= 5.2f && (along >= 0f ? aside <= (5.6f - along) * 0.75f : aside <= 1.2f);
            }
            bool Near(int reach)
            {
                for (int dy = -reach; dy <= reach; dy++)
                    for (int dx = -reach; dx <= reach; dx++)
                        if (Red(x + dx, y + dy)) return true;
                return false;
            }
            if (Red(x, y)) return kind == HollowMark && x * x + y * y <= 4 ? NotebookPageInk.PageLit : NotebookPageInk.RedDeep;
            return Near(1) ? kind == HollowMark ? NotebookPageInk.PageLit : NotebookPageInk.Ink
                 : Near(2) ? NotebookPageInk.PageLit : default(Color32);
        }

        private void ForgetTheMap()
        {
            _mapShown = null;
            _mapMark = null;
            _mapMarkImage = _mapWordsMark = null;
            _mapWords = null;
        }

        private void ReleaseMarks()
        {
            if (_markSprites != null) foreach (Sprite s in _markSprites) if (s != null) DestroyAsset(s);
            if (_markTexture != null) DestroyAsset(_markTexture);
            _markSprites = null;
            _markTexture = null;
        }
    }
}