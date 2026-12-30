using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>One place on a hull's own strip.</summary>
    [Serializable]
    public struct HelmDashSlot
    {
        [Tooltip("What sits here.")]
        public HelmBandPieceKind Kind;

        [Tooltip("The place's width, px.")]
        [Min(1)] public int Width;

        [Tooltip("The art that draws it (empty = the shared drawing, or her end cap).")]
        public HelmPieceDef Piece;

        [Tooltip("The width of her own plate behind it, px (0 = none). An empty mount shows the blank one.")]
        [Min(0)] public int Plate;

        [Tooltip("Does her seat plate show behind a fitted instrument too?")]
        public bool Seat;

        [Tooltip("The drive place: the gear lamps' column beside the lever (empty = the letter).")]
        public HelmPieceDef Gear;

        [Tooltip("The switches place: what each socket holds, by the art's names. Sockets past the list are blank caps.")]
        public string[] Switches;
    }

    /// <summary>One width of her own plate: where its two cells start in the plate sheet.</summary>
    [Serializable]
    public struct HelmDashPlate
    {
        [Min(1)] public int Width;
        [Tooltip("The blank plate's left edge in the sheet, px.")]
        public int BlankX;
        [Tooltip("The seat plate's left edge in the sheet, px.")]
        public int SeatX;
    }

    /// <summary>The things on a ledge, and whose they are.</summary>
    [Serializable]
    public struct HelmDashLedge
    {
        [Tooltip("The owner whose things these are (owner.snake_case); empty = the plain ones, for everybody else.")]
        public string OwnerId;
        public HelmDashPicture Things;
    }

    /// <summary>
    /// One version of a hull's own strip: her panel, what stands on it, and which of the dash's hulls it is
    /// for. Sister hulls share a dash and differ here (a longer shell, another window post, one scope fewer).
    /// </summary>
    [Serializable]
    public sealed class HelmDashStrip
    {
        [Tooltip("The hulls this version is for; empty = every hull of the dash no other version names.")]
        public string[] HullIds = Array.Empty<string>();

        [Tooltip("Her panel: 1280 px, the wheel's hub on its middle.")]
        public HelmDashPicture Panel;

        [Tooltip("The window sill over the panel (empty for an open boat).")]
        public HelmDashPicture Sill;

        [Tooltip("Her trim, in her paint, over the panel.")]
        public HelmDashPicture Trim;

        [Tooltip("A thin line in her hull's own colour, drawn in greys and multiplied by the hull's paint as she wears it " +
                 "now (empty = none). It is left out where nobody can say what she is painted.")]
        public HelmDashPicture HullLine;

        [Tooltip("Which of the hull's paint ramps the line takes, by its place in her own table.")]
        [Min(0)] public int HullLineRamp;

        [Tooltip("What stands on the ledge: the plain one, and an owner's own things on that owner's boat alone.")]
        public HelmDashLedge[] Ledges = Array.Empty<HelmDashLedge>();

        [Tooltip("The places left of the wheel, left to right: her end cap first.")]
        public HelmDashSlot[] LeftOfWheel = Array.Empty<HelmDashSlot>();

        [Tooltip("The places right of the wheel, left to right: her end cap last.")]
        public HelmDashSlot[] RightOfWheel = Array.Empty<HelmDashSlot>();

        /// <summary>What stands on the ledge of <paramref name="ownerId"/>'s boat: his own things, else the plain
        /// ones (which are also the player's).</summary>
        public HelmDashPicture LedgeFor(string ownerId)
        {
            HelmDashPicture plain = default;
            for (int i = 0; Ledges != null && i < Ledges.Length; i++)
            {
                if (string.IsNullOrEmpty(Ledges[i].OwnerId)) plain = Ledges[i].Things;
                else if (string.Equals(Ledges[i].OwnerId, ownerId, StringComparison.Ordinal)) return Ledges[i].Things;
            }
            return plain;
        }

        internal bool Names(string hullId)
        {
            for (int i = 0; HullIds != null && i < HullIds.Length; i++)
                if (string.Equals(HullIds[i], hullId, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}