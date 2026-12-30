using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The stubs down the fore-edge, folded into groups (<see cref="NotebookTabGroups"/>), and the presses of a
    /// mouse or a finger on the book.
    /// </summary>
    public sealed partial class NotebookPresenter
    {
        /// <summary>The bottom corner of a leaf that turns the page when it is pressed, kit pixels.</summary>
        public const int CornerPx = 22;

        private const int ChipWidth = NotebookKit.TabCol;
        private const int ChipTextX = 2;

        // The page each group was left at while the book is open: group -> (tab, spread).
        private readonly Dictionary<string, (string Tab, int Spread)> _places =
            new Dictionary<string, (string, int)>();

        private bool _touched;

        /// <summary>Stubs at a finger's size: on a phone, and from the first finger on the book anywhere.</summary>
        public bool TouchStubs => TouchStubsOverride ?? (_touched || Application.isMobilePlatform);

        /// <summary>For tests and plates. Null in the game.</summary>
        public bool? TouchStubsOverride { get; set; }

        /// <summary>The stubs as they stand now, top to bottom.</summary>
        public List<NotebookChip> Chips() => NotebookTabGroups.Chips(_tabs, TabIndex, Fit.Lines, TouchStubs);

        private void ForgetPlaces() => _places.Clear();

        private const int Opening = -1;            // the spread a page opens at by itself

        /// <summary>The first spread, except on a page that knows better: the map opens where the player is.</summary>
        private int OpeningSpread() =>
            TabIndex < _tabs.Count ? Mathf.Clamp(_tabs[TabIndex].OpensAt(), 0, Mathf.Max(0, _spreads.Count - 1)) : 0;

        private void OpenAt(int tab, int spread)
        {
            if (TabIndex < _tabs.Count)
                _places[NotebookTabGroups.GroupOf(_tabs[TabIndex])] = (_tabs[TabIndex].Key, SpreadIndex);
            TabIndex = tab;
            FlowTab();
            SpreadIndex = spread == Opening ? OpeningSpread() : Mathf.Clamp(spread, 0, Mathf.Max(0, _spreads.Count - 1));
            if (!IsOpen) return;
            Rebuild();
            EventBus.Publish(new NotebookPageTurned(true));
        }

        /// <summary>Open what a stub stands for: its page from the start, or, for a closed group, the page that
        /// group was left at while the book has been open (its first page if it has not been).</summary>
        public void OpenChip(in NotebookChip chip)
        {
            if (!chip.IsClosedGroup)
            {
                if (chip.Tab == TabIndex) TurnPage(OpeningSpread() - SpreadIndex);
                else OpenAt(chip.Tab, Opening);
                return;
            }

            if (_places.TryGetValue(chip.Group, out (string Tab, int Spread) place) && TabIndexOf(place.Tab) >= 0)
            {
                OpenAt(TabIndexOf(place.Tab), place.Spread);
                return;
            }
            for (int i = 0; i < _tabs.Count; i++)
                if (NotebookTabGroups.GroupOf(_tabs[i]) == chip.Group)
                {
                    OpenAt(i, Opening);
                    return;
                }
        }

        /// <summary>One stub up or down from the page showing, round the ends.</summary>
        public void StepChip(int step)
        {
            List<NotebookChip> chips = Chips();
            int at = chips.FindIndex(c => c.Tab == TabIndex);
            if (chips.Count < 2 || at < 0) return;
            OpenChip(chips[(at + step + chips.Count) % chips.Count]);
        }

        // ---- the mouse and the finger --------------------------------------------------------------------

        private void ReadPointer()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) PressOnScreen(mouse.position.ReadValue(), finger: false);

            Touchscreen glass = Touchscreen.current;
            if (glass != null && glass.primaryTouch.press.wasPressedThisFrame)
                PressOnScreen(glass.primaryTouch.position.ReadValue(), finger: true);
        }

        private void PressOnScreen(Vector2 screen, bool finger)
        {
            if (_bookRect == null ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(_bookRect, screen, null, out Vector2 at)) return;
            Rect book = _bookRect.rect;
            PressAt(Mathf.FloorToInt(at.x - book.xMin), Mathf.FloorToInt(book.yMax - at.y), finger);
        }

        /// <summary>
        /// A press on the book, kit pixels from its top left corner: a stub opens its page, a bottom corner turns
        /// the page, and a line of a list or a small photograph opens its own page. Anywhere else does nothing.
        /// </summary>
        public void PressAt(int x, int y, bool finger = false)
        {
            if (!IsOpen) return;

            int cover = CoverWidth, reach = ChipWidth + NotebookKit.TabPull;
            if (x >= cover)
            {
                // Read before the finger widens the stubs, so the press lands on what was showing.
                foreach (NotebookChip chip in Chips())
                    if (x < cover + reach + NotebookKit.TabGap && y >= chip.Y && y < chip.Y + chip.Pitch)
                    {
                        _touched |= finger;
                        OpenChip(chip);
                        return;
                    }
                return;
            }

            if (finger && !_touched)
            {
                _touched = true;
                Rebuild();
            }

            int inset = NotebookKit.CoverPad + NotebookKit.Edge;
            int pageW = NotebookKit.PageWidthFor(Fit.Cols), pageH = NotebookKit.PageHeightFor(Fit.Lines);
            int rightX = inset + pageW + NotebookKit.Gutter;
            if (y >= inset + pageH - CornerPx)
            {
                if (x < inset + CornerPx && HasPrevSpread) { TurnPage(-1); return; }
                if (x >= rightX + pageW - CornerPx && HasNextSpread) { TurnPage(1); return; }
            }

            NotebookPageDrawing drawing = Drawing;
            if (drawing == null) return;
            foreach (NotebookLink link in drawing.Links)
                if (link.Area.Contains(new Vector2Int(x - (link.Leaf == 0 ? inset : rightX), y - inset)))
                {
                    TurnPage(link.Spread - SpreadIndex);
                    return;
                }
        }

        // ---- the drawing -----------------------------------------------------------------------------------

        /// <summary>
        /// The open group's stubs in pale card, the one showing pulled out and lit with a red end; each closed
        /// group is one stub with more card showing behind it.
        /// </summary>
        private void DrawTabs()
        {
            foreach (NotebookChip chip in Chips())
            {
                bool on = chip.Tab == TabIndex;
                int w = ChipWidth + (on ? NotebookKit.TabPull : 0), h = chip.Height;
                RectTransform card = AddPiece(_bookRect, "Tab", null, CoverWidth, chip.Y, w, h,
                                              chip.IsClosedGroup ? NotebookPageInk.Tab
                                              : on ? NotebookPageInk.PageLit : NotebookPageInk.TabOpenGroup);
                if (chip.IsClosedGroup)
                {
                    AddPiece(card, "TabBehind", null, w, 2, 2, h - 3, NotebookPageInk.Cloth);
                    AddPiece(card, "TabBehindFoot", null, w, h - 2, 2, 1, NotebookPageInk.Shadow);
                }
                if (on) AddPiece(card, "TabOnEdge", null, w - 2, 0, 2, h, NotebookPageInk.Red);
                else AddPiece(card, "TabFoot", null, 0, h - 1, w, 1, NotebookPageInk.Shadow);

                string label = chip.Label.Length > NotebookKit.ChipChars
                    ? chip.Label.Substring(0, NotebookKit.ChipChars) : chip.Label;
                AddText(card, label, ChipTextX, (h - 6) / 2, w - ChipTextX,
                        on ? NotebookPageInk.Ink : chip.IsClosedGroup ? NotebookPageInk.TabInk : NotebookPageInk.Pencil);
            }
        }
    }
}
