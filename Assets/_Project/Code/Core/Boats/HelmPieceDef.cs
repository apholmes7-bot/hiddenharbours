using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>The four drawn states of a helm piece: the body and overlay sheets hold one cell of
    /// each, left to right, in this order. <b>Append-only.</b></summary>
    public enum HelmPieceState
    {
        Day = 0,        // panel lights off
        Night = 1,      // panel lights on
        Off = 2,        // no power
        Broken = 3,     // damaged (no model yet)
    }

    /// <summary>
    /// One moving part of a helm piece: a frame strip drawn at each value on the pixel grid (a needle
    /// at each angle, a card at each heading), stored as cells. Frame <c>i</c> of state row <c>r</c>
    /// sits at <c>x = (i % Columns) * Cell.x</c>, <c>y = (r * LinesPerState + i / Columns) * Cell.y</c>,
    /// top-down, in the sheet.
    /// </summary>
    [Serializable]
    public struct HelmPiecePart
    {
        [Tooltip("The part's name in the piece's authoring record (needle, card, spokes …).")]
        public string Name;

        [Tooltip("The frame strip (Read/Write on: the band copies its cells).")]
        public Texture2D Sheet;

        [Tooltip("Where a frame's top-left sits in the piece, px, y down (unless AtEach names one per frame).")]
        public Vector2Int At;

        [Tooltip("One frame's size, px.")]
        public Vector2Int Cell;

        [Min(1)] public int Frames;
        [Min(1)] public int Columns;

        [Tooltip("Sheet lines per state row (a long strip wraps onto further lines).")]
        [Min(1)] public int LinesPerState;

        [Tooltip("2 = a day row then a night row; 1 = one row for both (an emissive picture).")]
        [Min(1)] public int StateRows;

        [Tooltip("Per-frame placement (a stamp that moves with the frame); empty = At for every frame.")]
        public Vector2Int[] AtEach;

        [Tooltip("Per-frame pivot inside the frame's own cell (a tiller arm cut to its extent at each " +
                 "lean: this point sits on the clamp); empty = the part has no per-frame pivot.")]
        public Vector2Int[] PivotEach;

        [Tooltip("What each frame shows, by the art record's own index (e.g. anchor:off, anchor:on, cap); " +
                 "empty = the frames are steps of one value.")]
        public string[] FrameNames;

        [Tooltip("Where a frame's top-left lands at each socket of a bank (the switch bank's eight), px, " +
                 "y down; empty = the part has no sockets.")]
        public Vector2Int[] Sockets;

        [Tooltip("Colours the painter lays down itself beside this part, day's then night's (the chart's four, " +
                 "the radar's land returns); empty = none.")]
        public Color32[] Tones;

        /// <summary>The frame named <paramref name="name"/>, or −1 (ordinal compare, no allocation: call
        /// it on a layout change, not per frame).</summary>
        public int FrameNamed(string name)
        {
            if (FrameNames == null || name == null) return -1;
            for (int i = 0; i < FrameNames.Length; i++)
                if (string.Equals(FrameNames[i], name, StringComparison.Ordinal)) return i;
            return -1;
        }

        /// <summary>Frame <paramref name="frame"/>'s cell origin in the sheet, top-down px, on state row
        /// <paramref name="stateRow"/> (clamped to the rows the sheet has).</summary>
        public void CellOrigin(int frame, int stateRow, out int x, out int y)
        {
            int cols = Columns < 1 ? 1 : Columns;
            int row = stateRow < 0 ? 0 : (stateRow >= StateRows ? StateRows - 1 : stateRow);
            if (row < 0) row = 0;
            x = (frame % cols) * Cell.x;
            y = (row * LinesPerState + frame / cols) * Cell.y;
        }

        /// <summary>Where frame <paramref name="frame"/> is placed in the piece (top-left, px, y down).</summary>
        public Vector2Int AtFor(int frame)
            => AtEach != null && AtEach.Length > 0 ? AtEach[frame % AtEach.Length] : At;

        /// <summary>The sheet size the frame table needs: Columns cells across, every state's lines down.</summary>
        public Vector2Int SheetSizeNeeded
            => new Vector2Int(Columns * Cell.x, StateRows * LinesPerState * Cell.y);
    }

    /// <summary>
    /// <b>A helm piece's imported art, as data</b> (rule 2): the body and overlay sheets (one cell per
    /// <see cref="HelmPieceState"/>, left to right) and the frame strips of its moving parts. A piece is
    /// drawn as a stack: the body cell for the state, each part's frame at its offset, the overlay cell.
    /// Nothing is rotated or scaled at run time: the frames are the drawing at each value.
    ///
    /// <para>The sheets and the authoring record (<c>docs/art/helm-instruments/pieces/&lt;piece&gt;.json</c>,
    /// whose <c>id</c> this carries) come from the helm-instrument art set. A band slot names one of these
    /// (<see cref="HelmBandSlot.Art"/>); a slot that names none, or whose art cannot be read, keeps its
    /// rig-drawn piece. How each part's frame follows a reading (a needle from a 0..1 value, a card from
    /// the heading) is the piece kind's, in the UI that draws it.</para>
    ///
    /// <para>Create via Assets &gt; Create &gt; Hidden Harbours &gt; Helm Piece; the shipped ones live in
    /// <c>Data/Boats/HelmPieces</c>.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Helm Piece", fileName = "HelmPiece")]
    public sealed class HelmPieceDef : ScriptableObject
    {
        /// <summary>Cells across a body or overlay sheet: day, night, off, broken.</summary>
        public const int StateCells = 4;

        [Header("Identity")]
        [Tooltip("Stable id, helm_piece.snake_case (e.g. helm_piece.tach), the art record's own. Append-only.")]
        public string Id = "helm_piece.new";

        [Header("Art")]
        [Tooltip("The piece's size in rig px (band pieces are 144 tall).")]
        public Vector2Int Size;

        [Tooltip("The housing: one cell per state (day, night, off, broken), left to right.")]
        public Texture2D Body;

        [Tooltip("Drawn over the parts (glass glint, or the damage): one cell per state, left to right.")]
        public Texture2D Overlay;

        [Tooltip("The glass of a drawn screen in the piece, px, y down (empty = no screen).")]
        public RectInt Screen;

        [Tooltip("The moving parts, drawn in this order between the body and the overlay.")]
        public HelmPiecePart[] Parts = Array.Empty<HelmPiecePart>();

        /// <summary>The index of the part named <paramref name="name"/>, or −1 (ordinal compare, no
        /// allocation: call it on a layout change, not per frame).</summary>
        public int PartIndex(string name)
        {
            if (Parts == null) return -1;
            for (int i = 0; i < Parts.Length; i++)
                if (string.Equals(Parts[i].Name, name, StringComparison.Ordinal)) return i;
            return -1;
        }
    }
}
