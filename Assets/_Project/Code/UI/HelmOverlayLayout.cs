using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// Where a hull's own tiller card draws, in the card's px, y down: a low strip along the bottom (the
    /// tank, the gear lamps and her stern) and the arm's sweep above the clamp. The card's upper corners
    /// are clear, so a boat may lie under them.
    /// </summary>
    public readonly struct TillerCardShape
    {
        public readonly Vector2Int Size;
        public readonly RectInt Low, Sweep;

        public TillerCardShape(Vector2Int size, RectInt low, RectInt sweep)
        {
            Size = size; Low = low; Sweep = sweep;
        }

        /// <summary>The shape of <paramref name="dash"/>'s card (it must have one,
        /// <see cref="HelmDashDef.HasTillerCard"/>).</summary>
        public static TillerCardShape Of(HelmDashDef dash)
        {
            int top = dash.CardSize.y;
            if (dash.Stern.IsSet) top = Mathf.Min(top, dash.Stern.At.y);
            if (dash.FuelTank != null) top = Mathf.Min(top, dash.FuelTankAt.y);
            if (dash.Gear != null) top = Mathf.Min(top, dash.GearAt.y);
            var low = new RectInt(0, top, dash.CardSize.x, dash.CardSize.y - top);

            HelmPiecePart arm = dash.Tiller.Parts[dash.Tiller.PartIndex(HelmDashDef.ArmPart)];
            Vector2Int min = dash.CardSize, max = Vector2Int.zero;
            for (int i = 0; i < arm.Frames; i++)
            {
                Vector2Int at = dash.Clamp - arm.PivotEach[i];
                min = Vector2Int.Min(min, at);
                max = Vector2Int.Max(max, at + arm.Cell);
            }
            min = Vector2Int.Max(min, Vector2Int.zero);
            max = Vector2Int.Min(max, dash.CardSize);
            return new TillerCardShape(dash.CardSize, low, new RectInt(min, max - min));
        }

        /// <summary>How much of <paramref name="hull"/> (screen px) lies under what is drawn, with the card
        /// at <paramref name="card"/> and scale <paramref name="k"/>. 0 = clear of her.</summary>
        public float Covers(Rect card, int k, Rect hull)
            => Shared(On(card, k, Low), hull) + Shared(On(card, k, Sweep), hull);

        private static Rect On(Rect card, int k, RectInt r)
            => new Rect(card.x + r.x * k, card.yMax - r.yMax * k, r.width * k, r.height * k);

        private static float Shared(Rect a, Rect b)
            => Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin))
               * Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
    }

    /// <summary>
    /// The helm overlay's PURE layout + pointer-mapping maths (ADR 0025 S1), split out of the host so
    /// the card geometry and the screen→rig mapping are EditMode-testable without a canvas. Since H2
    /// the card is only the tiller's and the lone lever's: a hull with a console draws the band
    /// (<see cref="HelmBandLayout"/>), and the dash card, its focus and its window chrome retired.
    /// All dimensions come from <see cref="HelmOverlaySettings"/> (rule 6 — scale factors and anchors
    /// are data, not literals). Screen space is Unity's: origin bottom-left, y up; RIG space is the
    /// rigs': origin top-left, y down.
    /// </summary>
    public static class HelmOverlayLayout
    {
        // Keep the instrument full size where possible. Reserve a card height to
        // either side of its pivot for the tiller's sweep. Prefer the right side
        // since the compass can move to the left.
        public static Rect ClearHull(Rect card, Rect hull, float width)
        {
            if (card.height <= 0 || hull.yMin >= card.yMax || hull.yMax <= card.yMin) return card;
            float reach = Mathf.Max(card.width * .5f, card.height);
            if (card.center.x - reach >= hull.xMax || card.center.x + reach <= hull.xMin) return card;
            float right = width - hull.xMax;
            bool starboard = right >= 2f * reach || right >= hull.xMin;
            float space = starboard ? right : hull.xMin;
            if (space <= 0) return default;
            float scale = Mathf.Min(1, space / (2f * reach));
            float x = starboard ? width - reach * scale : reach * scale;
            return new Rect(x - card.width * scale * .5f, card.y, card.width * scale, card.height * scale);
        }

        /// <summary>
        /// The card's screen rect, CENTRED AT THE BOTTOM of the screen (the owner's placement ruling,
        /// 2026-08-03, replacing S1's bottom-right placeholder): at <c>SmallCenterX01</c>, standing
        /// <c>MarginY</c> above the bottom edge, at <c>SmallScale</c>. Rig scale and bottom margin are
        /// HUD reference units, converted with the same factor as the nav cluster. The horizontal
        /// anchor is a screen fraction (rule 6).
        /// </summary>
        public static Rect CardRect(int rigW, int rigH, in HelmOverlaySettings s, float screenW, float screenH)
        {
            float hudScale = HudBandLayout.ScaleFactor(screenW, screenH);
            float scale = s.SmallScale * hudScale;
            float w = rigW * scale, h = rigH * scale;
            float cx = screenW * s.SmallCenterX01;
            return new Rect(cx - w * 0.5f, s.MarginY * hudScale, w, h);
        }

        /// <summary>
        /// A hull's own card (<see cref="HelmDashDef"/>): <paramref name="size"/> rig px at the band's
        /// whole-number scale <paramref name="k"/>, on the bottom edge (her stern runs off the screen),
        /// centred at <c>SmallCenterX01</c> and on whole pixels.
        /// </summary>
        public static Rect OwnCardRect(Vector2Int size, int k, in HelmOverlaySettings s, float screenW)
        {
            float w = size.x * k, h = size.y * k;
            return new Rect(Mathf.Round(screenW * s.SmallCenterX01 - w * 0.5f), 0f, w, h);
        }

        // Where no whole place is clear of her, the card keeps its place until another covers a quarter less
        // of her: two places that cover the same must not take turns as she rocks.
        private const float StayPut = 1.25f;

        /// <summary>
        /// Stand a hull's own card clear of her, its pixels always whole: at the bottom centre
        /// (<see cref="OwnCardRect"/>) where she is not under what it draws, else at the starboard edge (the
        /// compass can move to the left), else the port edge, and else the same places one whole step
        /// smaller, down to 1. Where she is too big for all of them the card covers as little of her as it
        /// can, at scale 1. <paramref name="hull"/> is her outline in screen px (empty = not in view),
        /// <paramref name="last"/> where the card stood.
        /// </summary>
        public static Rect PlaceOwnCard(in TillerCardShape shape, int maxK, in HelmOverlaySettings s, float screenW,
                                        Rect hull, Rect last, out int k)
        {
            for (k = Mathf.Max(1, maxK); ; k--)
            {
                Rect centre = OwnCardRect(shape.Size, k, in s, screenW);
                float atCentre = shape.Covers(centre, k, hull);
                if (atCentre <= 0f) return centre;

                var starboard = new Rect(screenW - centre.width, centre.y, centre.width, centre.height);
                float atStarboard = shape.Covers(starboard, k, hull);
                if (atStarboard <= 0f) return starboard;
                var port = new Rect(0f, centre.y, centre.width, centre.height);
                float atPort = shape.Covers(port, k, hull);
                if (atPort <= 0f) return port;
                if (k > 1) continue;

                float least = Mathf.Min(atCentre, Mathf.Min(atStarboard, atPort));
                bool stood = last.size == centre.size && last.xMin >= 0f && last.xMax <= screenW;
                if (stood && shape.Covers(last, k, hull) <= least * StayPut) return last;
                return least == atStarboard ? starboard : least == atPort ? port : centre;
            }
        }


        /// <summary>
        /// The tiller handle's Z rotation (deg, Unity CCW-positive) for a helm steer — the
        /// PHYSICAL tiller sense (owner fix 2026-08-03: "it should match the outboard tiller's
        /// position"): on a real outboard the whole motor pivots about the clamp, so steering to
        /// STARBOARD (+1) pushes the handle to PORT. The rig's own README
        /// (docs/art/rigs/ui/outboard-tiller/README.md, "Steering is not a render parameter":
        /// <c>ctx.rotate(steer * maxSteer)</c>, canvas clockwise-positive) swings the handle TOWARD
        /// the turn — a display-joystick convention its preview harness shares, which is exactly
        /// the backwards feel the owner flagged. So this deliberately INVERTS the harness's
        /// cosmetic sense: +steer → +Z (counter-clockwise on screen, y-up) → handle tip to port.
        /// Hardcoded, not a data knob — a tiller's geometry is physics, not taste; pinned by test.
        /// </summary>
        public static float TillerHandleAngleZDeg(float steer)
            => Mathf.Clamp(steer, -1f, 1f) * TillerRigRender.MaxSteerDeg;

        /// <summary>
        /// Map a screen point into RIG pixels (top-left origin, y down — the rigs' own space, so hit
        /// boxes and <c>sigFromOffset</c> apply unscaled). False when outside the card.
        /// </summary>
        public static bool ScreenToRig(Vector2 screen, Rect card, int rigW, int rigH, out Vector2 rigPx)
        {
            rigPx = default;
            if (card.width <= 0f || card.height <= 0f) return false;
            float u = (screen.x - card.xMin) / card.width;
            float v = (screen.y - card.yMin) / card.height;
            rigPx = new Vector2(u * rigW, (1f - v) * rigH);
            return u >= 0f && u <= 1f && v >= 0f && v <= 1f;
        }

        /// <summary>The lever drag decision: a press within <c>GrabRadiusPx</c> (rig px) of the grip
        /// starts a CONTINUOUS drag; a press further out on the card is a travel-guide click
        /// (jump-to-sig, no drag session). Rig-space, so the card's scale needs no special-casing.</summary>
        public static bool IsOnGrip(Vector2 rigPx, float drive, float grabRadiusPx)
        {
            LeverRigGeometry.HandleOffset(drive, out double gx, out double gy);
            double dx = rigPx.x - (LeverRigGeometry.PX + gx);
            double dy = rigPx.y - (LeverRigGeometry.PY + gy);
            return dx * dx + dy * dy <= (double)grabRadiusPx * grabRadiusPx;
        }

        /// <summary>The lever pointer→signal read: offset from the hub pivot into
        /// <see cref="LeverRigGeometry.SigFromOffset"/>.</summary>
        public static float LeverSigAt(Vector2 rigPx)
            => LeverRigGeometry.SigFromOffset(rigPx.x - LeverRigGeometry.PX, rigPx.y - LeverRigGeometry.PY);

        /// <summary>
        /// The tiller's throttle drag: a vertical screen drag sweeps the drive across its full range
        /// over <c>TillerDragFullDrivePx</c> RIG pixels (up = ahead). The screen delta is divided by
        /// the scale the card is drawn at, so the felt travel is the same at every screen size.
        /// </summary>
        public static float TillerDragDrive(float driveAtGrab, float screenDeltaY, float cardScale,
                                            float fullDrivePx)
        {
            if (cardScale <= 0f || fullDrivePx <= 0f) return driveAtGrab;
            float rigDelta = screenDeltaY / cardScale;
            return Mathf.Clamp(driveAtGrab + rigDelta * 2f / fullDrivePx, -1f, 1f);
        }
    }
}
