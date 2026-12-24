using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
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

        /// <summary>
        /// Move a card whose picture never shrinks off the hull: to the starboard edge where it fits (the
        /// compass can move to the left), else to the side with more room. Its art leans inside the card,
        /// so nothing sweeps past its edges.
        /// </summary>
        public static Rect ClearHullWhole(Rect card, Rect hull, float width)
        {
            if (!card.Overlaps(hull)) return card;
            float right = width - hull.xMax;
            bool starboard = right >= card.width || right >= hull.xMin;
            return new Rect(starboard ? width - card.width : 0f, card.y, card.width, card.height);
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
