using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The PURE, deterministic maths of a LAMP-CAST SHADOW (ADR 0016, lights PR B) — the owner's
    /// <i>"the spotlights and headlights need to put shadows"</i>, made arithmetic.
    ///
    /// <para><b>A lamp is not the sun, and that is the whole feature.</b> The sun-shadow
    /// (<see cref="SpriteShadow"/>, ADR 0013 §7) is ONE direction at infinity: every caster in the
    /// world throws the same way, by the same length. A lamp is a POINT at a HEIGHT, so each caster
    /// throws its own way — radially AWAY from the lamp through its own feet — and its own length:
    /// the further from the lamp and the lower the lamp, the longer the rake. The sun's own
    /// elevation-to-length curve (<see cref="DayNightMath.ShadowLength"/>) is kept as the precedent,
    /// with the lamp's elevation AS SEEN FROM THE CASTER'S FEET in place of the sun's.</para>
    ///
    /// <para><b>The shear, and its inverse.</b> The shadow is the caster's own silhouette SHEARED
    /// along the ground: a point <c>h</c> metres above the feet lands <c>dir × L × h</c> away
    /// (<see cref="Shear"/>). The shader draws the shadow by running that map BACKWARDS per pixel
    /// (<see cref="Unshear"/>) and asking the silhouette whether the caster is opaque there — so the
    /// two must be exact inverses, and the HLSL copy of <see cref="Unshear"/> is pinned to this one
    /// by a source guard in the tests.</para>
    ///
    /// <para><b>Fold.</b> A shear pointing DOWN the screen (toward the viewer, in ¾ top-down)
    /// compresses the silhouette — that is the foreshortening a shadow thrown at the camera should
    /// have — but past <c>1 + dir.y × L = 0</c> it turns inside out. <see cref="ClampShearFold"/>
    /// bounds the length so the map stays invertible. The sun never meets this case (its shadow
    /// direction always leans north); a lamp can be anywhere.</para>
    ///
    /// <para>Everything here is a pure function of its arguments — no scene, no GPU, no
    /// time-of-call state (CLAUDE.md rule 5) — so it is unit-tested headless and the runtime
    /// <see cref="LampShadowSystem"/> is a thin shell over it.</para>
    /// </summary>
    public static class LampShadowMath
    {
        /// <summary>
        /// The ground-plane direction a caster's shadow runs from THIS lamp: radially away from the
        /// lamp, through the caster's feet (unit length). A caster standing exactly under the lamp
        /// has no radial direction, so it falls back to <paramref name="fallbackDir"/> — the beam's
        /// own axis for a cone, or straight down the screen for a round lamp.
        /// </summary>
        public static Vector2 ShadowDirection(Vector2 lampWorld, Vector2 footWorld, Vector2 fallbackDir)
        {
            Vector2 d = footWorld - lampWorld;
            if (d.sqrMagnitude > 1e-8f) return d.normalized;
            return fallbackDir.sqrMagnitude > 1e-8f ? fallbackDir.normalized : Vector2.down;
        }

        /// <summary>
        /// The lamp's ELEVATION as seen from the caster's feet, in the same <c>[0, 1]</c> the sun's
        /// <c>_SunElevation</c> uses (1 = straight overhead, 0 = on the horizon): the sine of the
        /// altitude angle, <c>h / sqrt(h² + d²)</c>. A higher lamp or a nearer caster reads higher; a
        /// far caster under a low lamp reads near the horizon and rakes long. The height is floored
        /// at <paramref name="minLampHeightMeters"/> so a lamp declared at ground level (or one that
        /// never declared a height) throws a bounded rake rather than an infinite one.
        /// </summary>
        public static float LampElevation(float lampHeightMeters, float groundDistanceMeters,
                                          float minLampHeightMeters)
        {
            float h = Mathf.Max(lampHeightMeters, Mathf.Max(minLampHeightMeters, 1e-3f));
            float d = Mathf.Max(groundDistanceMeters, 0f);
            return h / Mathf.Sqrt(h * h + d * d);
        }

        /// <summary>
        /// How long the shadow is, as a multiple of the caster's height — the sun's own curve
        /// (<see cref="DayNightMath.ShadowLength"/>: a stub at the zenith, a long clamped rake at the
        /// horizon) driven by the LAMP'S elevation instead of the sun's. Always positive: a lamp
        /// that is on at all throws something, so the elevation is floored just above the horizon
        /// rather than letting the sun's "sun is down ⇒ no shadow" branch fire.
        /// </summary>
        public static float ShadowLengthMultiple(float lampElevation, float lengthAtNoon,
                                                 float lengthAtHorizon, float maxLength)
            => DayNightMath.ShadowLength(Mathf.Clamp(lampElevation, 1e-4f, 1f),
                                         lengthAtNoon, lengthAtHorizon, maxLength);

        /// <summary>
        /// The length cap for one lamp: <paramref name="indoorMaxLength"/> for a lamp inside a room, else
        /// the outdoor <paramref name="maxLength"/> (the smaller of the two wins indoors, so the indoor cap
        /// can only shorten).
        ///
        /// <para><b>Why indoors is capped apart</b> (recording, 2026-12-13: thin dark diagonal streaks
        /// across the barroom at night). A room's lamps hang at about 2 m on the walls, at about the height
        /// of the people near them, and a sconce lights figures a couple of metres ALONG its wall, nearly
        /// abeam. The ground-shear model then lays a seated figure's silhouette over sideways by up to two
        /// of its own heights while keeping its full height on screen: a body-wide sliver running up the
        /// back wall and across the booths, which reads as a scratch, not a shadow. The outdoor cap is
        /// there for a searchlight raking a distant piling; a room needs the short shadow at the feet that
        /// a low lamp in a small room actually gives.</para>
        /// </summary>
        public static float MaxLengthFor(bool indoor, float maxLength, float indoorMaxLength)
            => indoor ? Mathf.Min(Mathf.Max(maxLength, 0f), Mathf.Max(indoorMaxLength, 0f)) : Mathf.Max(maxLength, 0f);

        /// <summary>
        /// Bound the shear length so the shear stays INVERTIBLE. The map's vertical scale is
        /// <c>1 + dir.y × L</c>; a shadow thrown down the screen (<c>dir.y &lt; 0</c>) compresses the
        /// silhouette, and past zero it folds inside out. The length is capped so that scale never
        /// falls below <paramref name="minDenominator"/>. A shadow thrown up or across the screen is
        /// returned unchanged.
        /// </summary>
        public static float ClampShearFold(Vector2 dir, float lengthMultiple, float minDenominator)
            => ClampShearFold(dir, lengthMultiple, minDenominator, 0f);

        /// <summary>
        /// <see cref="ClampShearFold(Vector2, float, float)"/> for a shadow that is also LAID DOWN by
        /// <paramref name="layDown"/> (<see cref="Shear(Vector2, Vector2, Vector2, float, float)"/>): the map's
        /// vertical scale is then <c>1 − layDown + dir.y × L</c>, and the same floor holds — it never falls
        /// below <paramref name="minDenominator"/>. The lay-down is bounded by <see cref="ClampLayDown"/>.
        /// </summary>
        public static float ClampShearFold(Vector2 dir, float lengthMultiple, float minDenominator, float layDown)
        {
            float len = Mathf.Max(lengthMultiple, 0f);
            float md = Mathf.Clamp(minDenominator, 0.05f, 1f);
            if (dir.y >= 0f) return len;
            float keep = 1f - ClampLayDown(layDown, md);
            float limit = Mathf.Max(keep - md, 0f) / -dir.y;
            return Mathf.Min(len, limit);
        }

        /// <summary>
        /// How much of a caster's standing height its shadow lays flat, bounded so the map stays invertible:
        /// <c>[0, 1 − minDenominator]</c>. 0 is the upright skewed silhouette every outdoor lamp throws.
        ///
        /// <para><b>Why a room lays its shadows down</b> (recordings 2026-12-13/14: dark diagonal streaks up
        /// the barroom's north wall while the band played). The shear keeps the WHOLE height of the caster on
        /// screen and only pushes it sideways, so a wall lamp beside a figure leans a body-wide sliver from
        /// its feet to past its head, and a lamp in front of it stands the shadow up behind it, over the head
        /// and up the wall. Under a lamp in a small room the shadow is a dark patch on the floor round the
        /// feet. Laying the silhouette down keeps its shape and its direction away from the lamp but squashes
        /// it toward the floor, where it belongs.</para>
        /// </summary>
        public static float ClampLayDown(float layDown, float minDenominator)
            => Mathf.Clamp(layDown, 0f, 1f - Mathf.Clamp(minDenominator, 0.05f, 1f));

        /// <summary>
        /// The lay-down for one lamp: <paramref name="indoorLayDown"/> for a lamp inside a room, 0 (the upright
        /// skewed silhouette) for every other lamp. Bounded by <see cref="ClampLayDown"/>.
        /// </summary>
        public static float LayDownFor(bool indoor, float indoorLayDown, float minDenominator)
            => indoor ? ClampLayDown(indoorLayDown, minDenominator) : 0f;

        /// <summary>
        /// The darkness share for one lamp: <paramref name="indoorShare"/> (0..1) for a lamp inside a room, 1 for
        /// every other lamp. A room's walls and ceiling throw the lamplight back into the shade, so a shadow
        /// under a wall lamp is softer than one under a lamp post on open ground.
        /// </summary>
        public static float StrengthFor(bool indoor, float indoorShare) => indoor ? Mathf.Clamp01(indoorShare) : 1f;

        /// <summary>
        /// Does a lamp throw this caster's shadow at all, as far as ROOMS go? Not when the caster stands inside
        /// the roofed room the player is in and the lamp is not one of that room's own lamps: a doorstep lantern
        /// or a window glow outside the walls cannot reach the floor inside them, and its shadow drawn there was
        /// a long streak thrown from the far side of a wall (the general store at night, 2026-12-14).
        /// </summary>
        public static bool ReachesThroughWalls(bool lampIndoor, bool casterInShownRoom) => lampIndoor || !casterInShownRoom;

        /// <summary>
        /// The art-pixel grid a shadow is drawn on, in pixels per metre, or 0 for none (the shader's
        /// <c>_ShadowDir.z</c>). Only a laid-down shadow takes it, and only with pixel snapping on: squashed toward
        /// the floor, a silhouette sampled per screen pixel breaks into slivers thinner than an art pixel (mixels).
        /// Every other lamp's shadow is drawn exactly as it was.
        /// </summary>
        public static float ArtGridFor(float layDown, bool pixelSnap, float pixelsPerUnit)
            => layDown > 0f && pixelSnap ? Mathf.Max(pixelsPerUnit, 1f) : 0f;

        /// <summary>
        /// Where a point on the CASTER lands in the SHADOW: pushed along <paramref name="dir"/> by
        /// <paramref name="lengthMultiple"/> times its height above the feet. The feet themselves
        /// (height 0) stay put; rows below the feet (a hull's planking under its waterline pivot) rake
        /// the other way, exactly as the sun shader's negative <c>upFrac</c> does.
        /// </summary>
        public static Vector2 Shear(Vector2 casterPoint, Vector2 foot, Vector2 dir, float lengthMultiple)
            => Shear(casterPoint, foot, dir, lengthMultiple, 0f);

        /// <summary>
        /// <see cref="Shear(Vector2, Vector2, Vector2, float)"/> with the silhouette also LAID DOWN: a point
        /// <c>h</c> above the feet is pulled <c>layDown × h</c> back toward the floor as well as pushed
        /// <c>L × h</c> along <paramref name="dir"/>. A lay-down of 0 is the plain shear.
        /// </summary>
        public static Vector2 Shear(Vector2 casterPoint, Vector2 foot, Vector2 dir, float lengthMultiple, float layDown)
        {
            float h = casterPoint.y - foot.y;
            return casterPoint + dir * (lengthMultiple * h) - new Vector2(0f, layDown * h);
        }

        /// <summary>
        /// The inverse of <see cref="Shear"/>: which point on the CASTER a shadow pixel is the
        /// shadow OF. This is the expression the fragment stage runs (<c>HHUnshear</c> in
        /// <c>HiddenHarboursLampShadow.shader</c>), and the tests pin the two together.
        /// </summary>
        public static Vector2 Unshear(Vector2 shadowPoint, Vector2 foot, Vector2 dir, float lengthMultiple)
            => Unshear(shadowPoint, foot, dir, lengthMultiple, 0f);

        /// <summary>The inverse of <see cref="Shear(Vector2, Vector2, Vector2, float, float)"/> — the shader's
        /// <c>HHUnshear</c>, pinned to it by the tests.</summary>
        public static Vector2 Unshear(Vector2 shadowPoint, Vector2 foot, Vector2 dir, float lengthMultiple, float layDown)
        {
            float denom = 1f - layDown + dir.y * lengthMultiple;
            float h = (shadowPoint.y - foot.y) / denom;
            return new Vector2(shadowPoint.x - dir.x * lengthMultiple * h, foot.y + h);
        }

        /// <summary>
        /// The axis-aligned box that contains the whole sheared silhouette of a caster whose image
        /// occupies <c>[rectMin, rectMax]</c> — the quad the shadow is rasterised into. The image is
        /// a rectangle and the shear is affine, so the box of its four sheared corners is exact.
        /// </summary>
        public static void ShearedBounds(Vector2 rectMin, Vector2 rectMax, Vector2 foot, Vector2 dir,
                                         float lengthMultiple, out Vector2 min, out Vector2 max)
            => ShearedBounds(rectMin, rectMax, foot, dir, lengthMultiple, 0f, out min, out max);

        /// <summary>The box of a LAID-DOWN sheared silhouette (<see cref="Shear(Vector2, Vector2, Vector2, float, float)"/>).</summary>
        public static void ShearedBounds(Vector2 rectMin, Vector2 rectMax, Vector2 foot, Vector2 dir,
                                         float lengthMultiple, float layDown, out Vector2 min, out Vector2 max)
        {
            Vector2 a = Shear(new Vector2(rectMin.x, rectMin.y), foot, dir, lengthMultiple, layDown);
            Vector2 b = Shear(new Vector2(rectMax.x, rectMin.y), foot, dir, lengthMultiple, layDown);
            Vector2 c = Shear(new Vector2(rectMin.x, rectMax.y), foot, dir, lengthMultiple, layDown);
            Vector2 d = Shear(new Vector2(rectMax.x, rectMax.y), foot, dir, lengthMultiple, layDown);
            min = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d));
            max = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
        }

        /// <summary>
        /// The lamp's own SHAPE at the caster's feet, <c>0..1</c> — the same radial × cone falloff
        /// the additive glow quad draws with (<see cref="LightMath.ShapeIntensity"/>), evaluated at
        /// one point. It is what makes a shadow exactly as strong as the light it blocks: a caster in
        /// the feathered edge of the cone throws a feathered shadow, and one outside the cone or
        /// beyond the range throws none. A round lamp (half-angle 180°) has no angular cut.
        /// </summary>
        public static float LampShapeAtFoot(Vector2 lampWorld, Vector2 beamDir, float range,
                                            float coneHalfAngleDeg, float angularSoftness,
                                            float edgeSoftness, Vector2 foot)
        {
            Vector2 to = foot - lampWorld;
            float dist = to.magnitude;
            float r = Mathf.Max(range, 1e-4f);
            if (dist >= r) return 0f;

            float angleDeg = 0f;
            if (dist > 1e-5f && coneHalfAngleDeg < 180f)
            {
                Vector2 axis = beamDir.sqrMagnitude > 1e-8f ? beamDir.normalized : Vector2.up;
                float cos = Mathf.Clamp(Vector2.Dot(to / dist, axis), -1f, 1f);
                angleDeg = Mathf.Acos(cos) * Mathf.Rad2Deg;
            }
            return LightMath.ShapeIntensity(dist / r, edgeSoftness, angleDeg, coneHalfAngleDeg, angularSoftness);
        }

        /// <summary>
        /// How much of the light at a shadow pixel THIS lamp accounts for, as a share of full
        /// brightness: the lamp's master intensity clamped to <c>[0, 1]</c>. A searchlight dimmed
        /// toward off at a standstill (<see cref="BoatSpotlight"/>'s way-gate) is a weak lamp beside
        /// whatever moon and twilight there is, so its shadow fades with it. Above 1 a lamp is simply
        /// "full": the multiply model removes a FRACTION of the light present, and a brighter lamp
        /// does not block a larger fraction of itself.
        /// </summary>
        public static float IntensityShare(float intensity) => Mathf.Clamp01(intensity);

        /// <summary>
        /// The shadow's ALPHA — the fraction of the light present at a pixel that the shadow
        /// removes: the owner's strength dial × the lamp's shape at the feet × the night-gate × the
        /// lamp's intensity share, clamped. <b>Strength 0 returns exactly 0f</b> — the passthrough
        /// the render fixture proves byte-identical — before any multiply that could leave a
        /// denormal behind.
        /// </summary>
        public static float ShadowAlpha(float strength, float shape, float nightGate, float intensityShare)
        {
            if (strength <= 0f) return 0f;
            return Mathf.Clamp01(Mathf.Clamp01(strength) * Mathf.Clamp01(shape)
                                 * Mathf.Clamp01(nightGate) * Mathf.Clamp01(intensityShare));
        }

        /// <summary>
        /// <b>How strong a lamp-to-caster pair is</b>, the number the pool is ranked by: the lamp's
        /// intensity × its falloff at the caster's feet × the night gate. Not distance: a bright lamp's
        /// caster ten metres out can matter more than a dim lamp's at three, and a caster at the edge of a
        /// beam throws less than one in its core. Unlike <see cref="IntensityShare"/> the intensity is not
        /// clamped at 1 here, so of two full lamps the brighter one ranks first. Never negative.
        /// </summary>
        public static float PairScore(float intensity, float shape, float nightGate) =>
            Mathf.Max(0f, intensity) * Mathf.Clamp01(shape) * Mathf.Clamp01(nightGate);

        /// <summary>
        /// <b>The eased fade at the budget's edge.</b> A pair at or under the cut-off score (the strongest
        /// pair the budget turned away) draws nothing; one <paramref name="fadeWidth"/> × the cut-off
        /// stronger draws in full, with a smoothstep between. So the pair that drops out of the pool as
        /// another enters was already faded to nothing, and the one taking its place fades in: no pop. A cut
        /// of 0 (nothing was turned away) fades nothing; a width of 0 is a hard edge.
        /// </summary>
        public static float BudgetFade(float score, float cutScore, float fadeWidth)
        {
            if (!(cutScore > 0f)) return 1f;
            if (!(score > cutScore)) return 0f;
            if (!(fadeWidth > 0f)) return 1f;
            float t = Mathf.Clamp01((score / cutScore - 1f) / fadeWidth);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// <b>Does this caster lie on the ground?</b> True when more than <paramref name="belowFootFraction"/>
        /// of its drawn height hangs below its own feet: a track, path or mat seen from above, whose pivot sits
        /// at one end with the rest of it drawn down the screen. A lamp shadow is thrown from the feet up; the
        /// part below them would fold back across the lamp. A hull is never ground art. 1 never skips.
        /// </summary>
        public static bool LiesOnTheGround(in LampShadowCasterState state, float belowFootFraction)
        {
            if (state.IsHull || belowFootFraction >= 1f) return false;
            float height = state.RectMax.y - state.RectMin.y;
            if (!(height > 0f)) return false;
            return state.Foot.y - state.RectMin.y > Mathf.Max(0f, belowFootFraction) * height;
        }

        /// <summary>
        /// The world-space rectangle a sprite's whole CELL occupies (not its tight mesh bounds — the
        /// silhouette lookup maps world → texture through this rect, so it must be the rect the
        /// texture cell fills), from the renderer's position, scale, cell rect, pivot and PPU. Flips
        /// mirror the cell about the pivot, exactly as <c>SpriteRenderer.flipX/flipY</c> draw it.
        /// </summary>
        public static void SpriteWorldRect(Vector2 position, Vector2 lossyScale, Rect cellPx, Vector2 pivotPx,
                                           float pixelsPerUnit, bool flipX, bool flipY,
                                           out Vector2 min, out Vector2 max)
        {
            float sx = Mathf.Abs(lossyScale.x), sy = Mathf.Abs(lossyScale.y);
            float ppu = Mathf.Max(pixelsPerUnit, 1e-3f);
            float left = flipX ? pivotPx.x - cellPx.width : -pivotPx.x;
            float bottom = flipY ? pivotPx.y - cellPx.height : -pivotPx.y;
            min = new Vector2(position.x + left / ppu * sx, position.y + bottom / ppu * sy);
            max = new Vector2(min.x + cellPx.width / ppu * sx, min.y + cellPx.height / ppu * sy);
        }

        /// <summary>
        /// The texture-uv rectangle of a sprite's cell as <c>(u0, v0, du, dv)</c>, so that a point at
        /// fraction <c>t</c> across the world rect samples <c>uv = (u0, v0) + t × (du, dv)</c>. A flip
        /// folds in as a NEGATIVE extent from the far edge — one expression in the shader either way.
        /// </summary>
        public static Vector4 SpriteUvRect(Rect cellPx, int textureWidth, int textureHeight, bool flipX, bool flipY)
        {
            float w = Mathf.Max(textureWidth, 1), h = Mathf.Max(textureHeight, 1);
            float u0 = cellPx.x / w, v0 = cellPx.y / h;
            float du = cellPx.width / w, dv = cellPx.height / h;
            if (flipX) { u0 += du; du = -du; }
            if (flipY) { v0 += dv; dv = -dv; }
            return new Vector4(u0, v0, du, dv);
        }

        /// <summary>Snap a world point to the pixel grid (crisp pixel art, no shimmer as a lamp moves).</summary>
        public static Vector2 SnapToPixels(Vector2 world, float pixelsPerUnit)
        {
            float ppu = Mathf.Max(pixelsPerUnit, 1e-3f);
            return new Vector2(Mathf.Round(world.x * ppu) / ppu, Mathf.Round(world.y * ppu) / ppu);
        }
    }
}
