using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    // HelmBandPieceKind lives in Core (HelmBandLayoutDef.cs): the layouts that list the pieces are data.

    /// <summary>Which side of the wheel a piece packs on.</summary>
    public enum HelmBandSide
    {
        Left = -1,
        Centre = 0,
        Right = 1,
    }

    /// <summary>One piece of a band: its kind, its side, its width in rig px (every piece is
    /// <see cref="HelmBandGeometry.H"/> tall), and, for the three pieces cut from the dash's chrome,
    /// where the cut starts in the dash's own coordinates (dash-local: add the rig's TOPPAD for the
    /// chrome raster).</summary>
    public readonly struct HelmBandPiece
    {
        public readonly HelmBandPieceKind Kind;
        public readonly HelmBandSide Side;
        public readonly int W;
        public readonly int CropX;
        public readonly int CropY;

        /// <summary>The imported art the layout names for this piece (null = the rig-drawn piece). The
        /// painter still checks it can be read (<see cref="HelmPieceBlit.TryPrepare"/>).</summary>
        public readonly HelmPieceDef Art;

        /// <summary>The drive's own lever (null = the lever the rig draws).</summary>
        public readonly HelmPieceDef Lever;

        public HelmBandPiece(HelmBandPieceKind kind, HelmBandSide side, int w, int cropX = 0, int cropY = 0,
                             HelmPieceDef art = null, HelmPieceDef lever = null)
        {
            Kind = kind; Side = side; W = w; CropX = cropX; CropY = cropY; Art = art; Lever = lever;
        }

        /// <summary>True for the pieces cut out of the dash chrome raster.</summary>
        public bool IsCrop => Kind == HelmBandPieceKind.Switches || Kind == HelmBandPieceKind.Tach
                              || Kind == HelmBandPieceKind.Fuel;

        /// <summary>True for an instrument's housing: a named plate when fitted, blank when not.</summary>
        public bool IsPlate => Kind == HelmBandPieceKind.SounderPlate || Kind == HelmBandPieceKind.RadarPlate
                               || Kind == HelmBandPieceKind.GpsPlate;
    }

    /// <summary>
    /// One RESOLVED band: a <see cref="HelmBandLayoutDef"/> laid out for a rig, its pieces listed left to
    /// right with their sides and chrome cuts (<see cref="HelmBandGeometry.Build"/>). Immutable, so the
    /// shipped bands are shared; reads are plain array walks over at most
    /// <see cref="HelmBandGeometry.MaxPieces"/> pieces, with no allocation.
    /// </summary>
    public sealed class HelmBand
    {
        /// <summary>No band (no console, or no layout that can be drawn).</summary>
        public static readonly HelmBand Empty = new HelmBand(ConsoleRigKind.None, null, new HelmBandPiece[0]);

        private readonly HelmBandPiece[] _pieces;

        /// <summary>The rig the cuts were worked out for.</summary>
        public readonly ConsoleRigKind Rig;

        /// <summary>The layout this band was resolved from (null for <see cref="Empty"/>).</summary>
        public readonly HelmBandLayoutDef Layout;

        /// <summary>The wheel's index (−1 when the band has none).</summary>
        public readonly int WheelIndex;

        public HelmBand(ConsoleRigKind rig, HelmBandLayoutDef layout, HelmBandPiece[] pieces)
        {
            Rig = rig;
            Layout = layout;
            _pieces = pieces ?? new HelmBandPiece[0];
            WheelIndex = IndexOf(HelmBandPieceKind.Wheel);
        }

        /// <summary>How many pieces, end caps and wheel included.</summary>
        public int Count => _pieces.Length;

        /// <summary>The <paramref name="index"/>th piece, left to right.</summary>
        public HelmBandPiece this[int index] => _pieces[index];

        /// <summary>The index of the first piece of this kind (−1 when the band has none).</summary>
        public int IndexOf(HelmBandPieceKind kind)
        {
            for (int i = 0; i < _pieces.Length; i++)
                if (_pieces[i].Kind == kind) return i;
            return -1;
        }

        /// <summary>The width of one side of the wheel (or the wheel alone, for the centre), its end cap
        /// included.</summary>
        public int SideW(HelmBandSide side)
        {
            int w = 0;
            for (int i = 0; i < _pieces.Length; i++)
                if (_pieces[i].Side == side) w += _pieces[i].W;
            return w;
        }
    }

    /// <summary>
    /// The helm bands' PURE geometry (H2): which pieces each band is made of, how wide each is, where
    /// the chrome pieces are cut from the dash, and every piece's hit shape. This file is to the band
    /// rigs what <see cref="HelmDashGeometry"/> is to the dash rigs.
    ///
    /// <para><b>The pieces are data.</b> Which pieces a band has, in what order and how wide, is a
    /// <see cref="HelmBandLayoutDef"/> the helm asset names (rule 2), resolved here into a
    /// <see cref="HelmBand"/>. What stays code is the rig's own geometry: the wheel's width and hub,
    /// the drive window, and where the three chrome pieces are cut from each dash (centred on the
    /// authored gauge and switch-panel boxes, so a wider gauge slot stays centred on its gauge).</para>
    ///
    /// <para><b>Every housing is always drawn</b> (the brief: "draw each housing with its unfitted
    /// plate"), so a band's layout never changes with the fit; only what the plates say does.</para>
    ///
    /// <para>Piece space is rig px: origin top-left of the piece, y down, unscaled. The band shows each
    /// piece at the whole-number scale k (<see cref="HelmBandLayout.K"/>).</para>
    /// </summary>
    public static class HelmBandGeometry
    {
        /// <summary>The band's height in rig px (the ruling: 144·k on screen).</summary>
        public const int H = 144;

        /// <summary>The central span every piece but the end caps sits inside (helms-pass §5 H2:
        /// "every piece inside 1280 rig px"), so each side of the wheel has 512, its cap included.</summary>
        public const int SpanW = 1280;

        /// <summary>The room each side of the wheel has, its end cap included ((1280 − 256) / 2): a
        /// layout side wider than this is refused (<see cref="Build"/>).</summary>
        public const int SideMaxW = (SpanW - WheelW) / 2;

        // The stock slot widths the shipped layouts use. The layouts are the source of truth; these name
        // the rig-bound ones the pieces' own geometry depends on (the drive window, the flush compass).
        // The housings' widths are the layouts' alone (the imported art's: 112, 112, 120).
        public const int CapW = 16;
        public const int WheelW = 256;
        public const int CompassW = 112;
        public const int DriveW = 120;

        /// <summary>The most pieces a band may have, wheel and caps included (the buffers the band's
        /// painter and host size once). A layout with more is refused (<see cref="Build"/>).</summary>
        public const int MaxPieces = 11;

        /// <summary>The smallest hit a band control is given, each side (the brief's 24×24 floor).</summary>
        public const int HitFloorPx = 24;

        // ---- the wheel piece: the wheel cell's top half, its hub on the band's bottom edge ---------
        /// <summary>The hub in wheel-piece px: centred, on the bottom edge.</summary>
        public const int HubX = WheelW / 2, HubY = H;

        /// <summary>The rows above the wheel cell's top half (144 − 128): panel shows through.</summary>
        public const int WheelTopPad = HubY - WheelRigGeometry.PVY;

        // ---- the drive piece: the lever cell through a window, then the gear letter ----------------
        /// <summary>The lever window: 96×144 of the lever cell, from (68, 118). The grip moves
        /// vertically only (<see cref="LeverRigGeometry.HandleOffset"/> has dx = 0), 146.9 px above the
        /// pivot at full ahead and 58.7 at full astern, so the window shows the whole throw with the
        /// pivot 38 px below the band's edge.</summary>
        public const int DriveWindowW = 96, DriveWindowX = LeverRigGeometry.PX - DriveWindowW / 2, DriveWindowY = 118;

        /// <summary>The gear letter's column, right of the window.</summary>
        public const int GearX = DriveWindowW, GearW = DriveW - DriveWindowW;

        // ---- the compass piece ----------------------------------------------------------------------
        /// <summary>The flush unit's box in the compass piece: its own 80×80, centred.</summary>
        public const int FlushX = 16, FlushY = 32, FlushW = 80, FlushH = 80;

        // ---- the chrome cuts (the dash rig's geometry, not the layout's) ------------------------------
        // The skiffs (console and sport share their geometry by design) and the pilothouses (Novi and
        // Cape share theirs). The gauge cuts are centred on the authored gauge, whatever the slot's width,
        // and stop above and below the wheel's station (x 188-412) and the binnacle (from y 284). The
        // pilot switch cut holds the bank's rows 0-3 whole (DECK, BILGE, NAV, ANCH; SPOT, WIPE, CABIN,
        // INST) and stops at row 4's top.

        /// <summary>The rows of the pilot switch bank the switches cut holds whole.</summary>
        public const int PilotSwitchRowsShown = 4;

        /// <summary>Where a piece of <paramref name="kind"/>, <paramref name="w"/> px wide, is cut from
        /// <paramref name="rig"/>'s dash (dash-local: add the rig's TOPPAD for the chrome raster). Zero
        /// for every piece not cut from the chrome.</summary>
        public static void CropOf(ConsoleRigKind rig, HelmBandPieceKind kind, int w, out int cropX, out int cropY)
        {
            bool pilot = HelmDashGeometry.IsPilothouse(rig);
            switch (kind)
            {
                case HelmBandPieceKind.Switches:
                    cropX = pilot ? HelmDashGeometry.PilotBankX : HelmDashGeometry.SwX;
                    cropY = pilot
                        ? HelmDashGeometry.PilotRockRow0 + PilotSwitchRowsShown * HelmDashGeometry.PilotRockDy - H
                        : HelmDashGeometry.SwY;
                    return;
                case HelmBandPieceKind.Tach:
                    cropX = (pilot ? HelmDashGeometry.PilotRpmCx : HelmDashGeometry.RpmCx) - w / 2;
                    cropY = (pilot ? HelmDashGeometry.PilotRpmCy : HelmDashGeometry.RpmCy) - H / 2;
                    return;
                case HelmBandPieceKind.Fuel:
                    cropX = (pilot ? HelmDashGeometry.PilotFuelCx : HelmDashGeometry.FuelCx) - w / 2;
                    cropY = (pilot ? HelmDashGeometry.PilotFuelCy : HelmDashGeometry.FuelCy) - H / 2;
                    return;
                default:
                    cropX = 0;
                    cropY = 0;
                    return;
            }
        }

        // ---- resolving a layout into a band -----------------------------------------------------------

        // The shipped band per rig, resolved once (indexed by the rig's value; null = not yet resolved).
        private static HelmBand[] s_byRig;

        /// <summary>
        /// The band <paramref name="rig"/> draws with <paramref name="layout"/>: the layout's left
        /// slots, the wheel, then its right slots, each with its cut worked out from the rig. A null
        /// layout, or one that cannot be drawn (a side over <see cref="SideMaxW"/>, more than
        /// <see cref="MaxPieces"/> pieces, a slot narrower than 1 px or a second wheel), falls back to the
        /// rig's shipped layout; <see cref="HelmBand.Empty"/> when there is none, or for no rig at all.
        /// Allocates the band it returns: call it when the rig or the layout changes, never per frame.
        /// </summary>
        public static HelmBand Build(ConsoleRigKind rig, HelmBandLayoutDef layout)
        {
            if (rig == ConsoleRigKind.None) return HelmBand.Empty;
            if (layout != null && TryBuild(rig, layout, out HelmBand band)) return band;
            return For(rig);
        }

        /// <summary>The band <paramref name="rig"/> draws when its helm names no layout: the shipped
        /// layout whose <see cref="HelmBandLayoutDef.DefaultForRigs"/> lists it, resolved once and
        /// cached (<see cref="HelmBand.Empty"/> when none ships, or none can be drawn).</summary>
        public static HelmBand For(ConsoleRigKind rig)
        {
            int r = (int)rig;
            if (rig == ConsoleRigKind.None || r < 0) return HelmBand.Empty;
            if (s_byRig == null || r >= s_byRig.Length) s_byRig = new HelmBand[System.Math.Max(r + 1, 8)];
            HelmBand cached = s_byRig[r];
            if (cached != null) return cached;
            HelmBandLayoutDef shipped = HelmBandLayoutDef.ShippedFor(rig);
            cached = shipped != null && TryBuild(rig, shipped, out HelmBand band) ? band : HelmBand.Empty;
            s_byRig[r] = cached;
            return cached;
        }

        /// <summary>Forget the cached shipped bands (domain reload off, or a test that changes them).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetCache() => s_byRig = null;

        /// <summary>
        /// Can <paramref name="rig"/> draw <paramref name="layout"/> (see <see cref="Build"/>)? Each side
        /// inside <see cref="SideMaxW"/>, at most <see cref="MaxPieces"/> pieces, no slot under 1 px, no
        /// listed wheel (the wheel is always the centre), and every slot wide enough for what its piece
        /// paints into it: the drive's window and gear letter, the flush compass's box, and a chrome cut
        /// that stays on the rig's dash.
        /// </summary>
        public static bool CanDraw(ConsoleRigKind rig, HelmBandLayoutDef layout)
        {
            if (layout == null || rig == ConsoleRigKind.None) return false;
            HelmBandSlot[] left = layout.LeftOfWheel, right = layout.RightOfWheel;
            int nl = left != null ? left.Length : 0, nr = right != null ? right.Length : 0;
            if (nl + 1 + nr > MaxPieces) return false;
            if (HelmBandLayoutDef.SideWidth(left) > SideMaxW || HelmBandLayoutDef.SideWidth(right) > SideMaxW)
                return false;
            for (int i = 0; i < nl; i++)
                if (!SlotFits(rig, in left[i])) return false;
            for (int i = 0; i < nr; i++)
                if (!SlotFits(rig, in right[i])) return false;
            return true;
        }

        private static bool SlotFits(ConsoleRigKind rig, in HelmBandSlot slot)
        {
            if (slot.Width < 1 || slot.Kind == HelmBandPieceKind.Wheel) return false;
            switch (slot.Kind)
            {
                case HelmBandPieceKind.Drive:
                    if (slot.Lever != null)
                        return slot.Lever.Size.x + (slot.Art != null ? slot.Art.Size.x : 0) <= slot.Width;
                    return slot.Width >= DriveW;
                case HelmBandPieceKind.Compass:
                    return slot.Width >= FlushX + FlushW;
                case HelmBandPieceKind.Switches:
                case HelmBandPieceKind.Tach:
                case HelmBandPieceKind.Fuel:
                    // Art that fits its place needs no cut from the rig's dash.
                    if (slot.Art != null && slot.Art.Size.x <= slot.Width) return true;
                    CropOf(rig, slot.Kind, slot.Width, out int cx, out int cy);
                    int top = cy + HelmDashGeometry.Toppad(rig);
                    return cx >= 0 && top >= 0 && cx + slot.Width <= HelmDashGeometry.CanvasW(rig)
                           && top + H <= HelmDashGeometry.CanvasH(rig);
                default:
                    return true;
            }
        }

        private static bool TryBuild(ConsoleRigKind rig, HelmBandLayoutDef layout, out HelmBand band)
        {
            band = null;
            if (!CanDraw(rig, layout)) return false;
            HelmBandSlot[] left = layout.LeftOfWheel, right = layout.RightOfWheel;
            int nl = left != null ? left.Length : 0, nr = right != null ? right.Length : 0;
            var pieces = new HelmBandPiece[nl + 1 + nr];
            int n = 0;
            for (int i = 0; i < nl; i++) pieces[n++] = Make(rig, left[i], HelmBandSide.Left);
            pieces[n++] = new HelmBandPiece(HelmBandPieceKind.Wheel, HelmBandSide.Centre, WheelW, 0, 0, layout.WheelArt);
            for (int i = 0; i < nr; i++) pieces[n++] = Make(rig, right[i], HelmBandSide.Right);
            band = new HelmBand(rig, layout, pieces);
            return true;
        }

        private static HelmBandPiece Make(ConsoleRigKind rig, in HelmBandSlot slot, HelmBandSide side)
        {
            CropOf(rig, slot.Kind, slot.Width, out int cx, out int cy);
            return new HelmBandPiece(slot.Kind, side, slot.Width, cx, cy, slot.Art, slot.Lever);
        }

        // ---- the rig-keyed reads (the band a helm with no layout of its own draws) --------------------

        /// <summary>True when this rig draws a band at all (every console rig with a shipped layout).</summary>
        public static bool HasBand(ConsoleRigKind rig) => For(rig).Count > 0;

        /// <summary>How many pieces this rig's band has, end caps included (0 for none).</summary>
        public static int PieceCount(ConsoleRigKind rig) => For(rig).Count;

        /// <summary>The <paramref name="index"/>th piece of this rig's band, left to right.</summary>
        public static HelmBandPiece Piece(ConsoleRigKind rig, int index) => For(rig)[index];

        /// <summary>The index of the wheel in this rig's band (−1 for none).</summary>
        public static int WheelIndex(ConsoleRigKind rig) => For(rig).WheelIndex;

        /// <summary>The index of the first piece of this kind in this rig's band (−1 when it has none).</summary>
        public static int IndexOf(ConsoleRigKind rig, HelmBandPieceKind kind) => For(rig).IndexOf(kind);

        /// <summary>The width of one side of the wheel, its end cap included.</summary>
        public static int SideW(ConsoleRigKind rig, HelmBandSide side) => For(rig).SideW(side);

        // ---- hit shapes, in piece px (y down) -------------------------------------------------------

        /// <summary>
        /// The anchor switch's hit box in the SWITCHES piece: the dash's own box
        /// (<see cref="HelmDashGeometry.TryAnchorSwitchBox"/>) through the crop's offset, padded about
        /// its centre to the 24-px floor. The skiff bat (22×42) becomes 24×42; the pilot rocker
        /// (56×18) becomes 56×24, inside its 27-px row pitch. The cut is the rig's
        /// (<see cref="CropOf"/>), so the box holds for any layout that carries a switches piece.
        /// </summary>
        public static bool TryAnchorHitBox(ConsoleRigKind rig, out RectInt box)
        {
            box = default;
            if (rig == ConsoleRigKind.None
                || !HelmDashGeometry.TryAnchorSwitchBox(rig, out int x, out int y, out int w, out int h))
                return false;
            CropOf(rig, HelmBandPieceKind.Switches, 0, out int cropX, out int cropY);
            int lx = x - cropX;
            int ly = y - HelmDashGeometry.Toppad(rig) - cropY;
            if (w < HitFloorPx) { lx -= (HitFloorPx - w + 1) / 2; w = HitFloorPx; }
            if (h < HitFloorPx) { ly -= (HitFloorPx - h + 1) / 2; h = HitFloorPx; }
            box = new RectInt(lx, ly, w, h);
            return true;
        }

        /// <summary>A press on the anchor switch, in switches-piece px: plain point-in-box (a switch is
        /// aimed at, not grabbed).</summary>
        public static bool IsOnAnchorSwitch(ConsoleRigKind rig, Vector2 piecePx)
        {
            if (!TryAnchorHitBox(rig, out RectInt b)) return false;
            return piecePx.x >= b.xMin && piecePx.x < b.xMax && piecePx.y >= b.yMin && piecePx.y < b.yMax;
        }

        /// <summary>
        /// The wheel's grab, in wheel-piece px: the wheel's silhouette plus the data pad
        /// (<see cref="WheelRigGeometry.OUTER"/> + <c>RimGrabPadPx</c>) about the hub, the top half
        /// only (only it is on screen), and never outside the piece, so the pad cannot start eating
        /// presses aimed at the housings either side.
        /// </summary>
        public static bool IsOnWheel(Vector2 piecePx, float rimGrabPadPx)
        {
            if (piecePx.x < 0f || piecePx.x >= WheelW || piecePx.y < 0f || piecePx.y > H) return false;
            double dx = piecePx.x - HubX, dy = piecePx.y - HubY;
            if (dy > 0.0) return false;
            double r = WheelRigGeometry.OUTER + System.Math.Max(0f, rimGrabPadPx);
            return dx * dx + dy * dy <= r * r;
        }

        /// <summary>The pointer's angle about the band's hub, degrees, canvas convention
        /// (atan2(y, x), y down), the dash's own read (<see cref="HelmDashGeometry.WheelPointerAngleDeg"/>).</summary>
        public static double WheelPointerAngleDeg(Vector2 piecePx)
            => System.Math.Atan2(piecePx.y - HubY, piecePx.x - HubX) * 180.0 / System.Math.PI;

        /// <summary>A press in the drive piece's lever window (the gear letter's column is inert).</summary>
        public static bool IsInDriveWindow(Vector2 piecePx)
            => piecePx.x >= 0f && piecePx.x < DriveWindowW && piecePx.y >= 0f && piecePx.y <= H;

        /// <summary>Drive-piece px into the lever cell's own px, where the lone lever's grip test and
        /// signal read apply unchanged (<see cref="HelmOverlayLayout.IsOnGrip"/>,
        /// <see cref="HelmOverlayLayout.LeverSigAt"/>).</summary>
        public static Vector2 DriveToLeverCell(Vector2 piecePx)
            => new Vector2(piecePx.x + DriveWindowX, piecePx.y + DriveWindowY);
    }
}
