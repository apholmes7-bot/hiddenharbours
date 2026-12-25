using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// Paints the three drawn screens from their art and <see cref="HelmDashScreens"/>: no words, and no
    /// digits but the sounder's depth, every frame picked as the art's own record says. Between the body and the overlay, which the
    /// strip's painter draws.
    /// </summary>
    public static class HelmDashScreenPaint
    {
        // The records' own drives (docs/art/rigs/ui/helm-dashes-1/data/pieces): the art's geometry, not balance.
        private const int EchoTop = 3, EchoSpan = 78, EchoCrest = 8;    // the bottom stands at 3 + depth/range * 78 - 8
        private const float SweepStepDeg = 7.5f, HeadingStepDeg = 22.5f;
        private const int EchoPivot = 2, BoatPivot = 4, FlagFootX = 1, FlagFootY = 8, LandDotPx = 2, ScopeRim = 2;

        /// <summary>Has <paramref name="art"/> what its kind of screen is drawn from?</summary>
        public static bool Has(HelmBandPieceKind kind, HelmPieceDef art)
        {
            if (art.Screen.width < 1 || art.Screen.height < 1) return false;
            switch (kind)
            {
                case HelmBandPieceKind.SounderPlate:
                    return art.PartIndex("echo_sand") >= 0 && art.PartIndex("range_knob") >= 0;
                case HelmBandPieceKind.RadarPlate:
                    return art.PartIndex("sweep") >= 0 && TonesOf(art, "echo", 6) != null;
                case HelmBandPieceKind.GpsPlate:
                    return TonesOf(art, "own_boat", 8) != null;
                default:
                    return false;
            }
        }

        private static Color32[] TonesOf(HelmPieceDef art, string part, int count)
        {
            int i = art.PartIndex(part);
            Color32[] tones = i >= 0 ? art.Parts[i].Tones : null;
            return tones != null && tones.Length == count ? tones : null;
        }

        public static void Sounder(DrawSurface s, int x, HelmPieceDef art, HelmDashScreens on, bool alarm, string depth, int row)
        {
            float range = on.SounderRangeMetres;
            int step = range <= FishRigGeometry.RangeSteps[0] ? 0 : range <= FishRigGeometry.RangeSteps[1] ? 1 : 2;
            Frame(s, x, art, "range_knob", step, row);
            Frame(s, x, art, "range_lamp", step, row);
            if (on.HasDepth)
            {
                // The finder's own rule: the bottom never leaves the glass, however deep.
                double part = FishRigGeometry.DepthFrac(on.DepthMetres, range);
                int down = DrawSurface.JsRound(part * EchoSpan);
                switch (on.Bottom)
                {
                    case BottomType.Rock:
                        Echo(s, x, art, "echo_rock", down, on.Scroll);
                        Echo(s, x, art, "echo2_rock", 2 * down, on.Scroll);
                        break;
                    case BottomType.Mud:
                        Echo(s, x, art, "echo_mud", down, on.Scroll);
                        break;
                    default:      // sand, and the plain line where nobody has said what the bottom is
                        Echo(s, x, art, "echo_sand", down, on.Scroll);
                        if (on.Bottom == BottomType.Sand) Echo(s, x, art, "echo2_sand", 2 * down, on.Scroll);
                        break;
                }
                Depth(s, x, art, depth, part, alarm, row);
            }
            if (alarm) Frame(s, x, art, "alarm_lamp", 0, row);
        }

        private const int DepthInset = 8, DepthPx = 5 * HelmBandPlateRender.DigitScale;
        private const double DepthLowUnder = 0.4;       // a bottom higher than this on the glass has the digits under it

        /// <summary>The depth in digits on the sounder's glass, on the side of it the bottom leaves clear.</summary>
        private static void Depth(DrawSurface s, int x, HelmPieceDef art, string depth, double part, bool alarm, int row)
        {
            if (string.IsNullOrEmpty(depth)) return;
            int y = part < DepthLowUnder ? art.Screen.yMax - DepthInset - DepthPx : art.Screen.y + DepthInset;
            RigDrawUtil.TextC(s, depth, x + art.Screen.x + art.Screen.width / 2.0, y, HelmBandPlateRender.DigitScale,
                              alarm ? HelmBandPlateRender.Alarm : HelmBandPlateRender.Ink(row == 1));
        }

        // The strip runs round and round behind the glass.
        private static void Echo(DrawSurface s, int x, HelmPieceDef art, string part, int down, int scroll)
        {
            int i = art.PartIndex(part);
            if (i < 0) return;
            HelmPiecePart p = art.Parts[i];
            var glass = new RectInt(x + art.Screen.x, art.Screen.y, art.Screen.width, art.Screen.height);
            int left = glass.x - scroll % p.Cell.x, top = glass.y + EchoTop + down - EchoCrest;
            HelmPieceBlit.CopyWithin(s, glass, left, top, p.Sheet, 0, 0, p.Cell.x, p.Cell.y);
            HelmPieceBlit.CopyWithin(s, glass, left + p.Cell.x, top, p.Sheet, 0, 0, p.Cell.x, p.Cell.y);
        }

        public static void Radar(DrawSurface s, int x, HelmPieceDef art, HelmDashScreens on, int row)
        {
            Frame(s, x, art, "range_knob", on.RadarRangeStep, row);
            if (!on.Transmitting) return;
            Frame(s, x, art, "power_lamp", 0, row);
            Frame(s, x, art, "sweep", Mathf.FloorToInt(on.SweepDeg / SweepStepDeg), row);
            int echo = art.PartIndex("echo");
            Color32[] land = art.Parts[echo].Tones;
            int tones = land.Length / 2, frames = art.Parts[echo].Frames;
            int cx = x + art.Screen.x + art.Screen.width / 2, cy = art.Screen.y + art.Screen.height / 2;
            float rim = art.Screen.width / 2 - ScopeRim;
            for (int i = 0; i < on.Echoes.Count; i++)
            {
                HelmDashEcho e = on.Echoes[i];
                float a = e.BearingDeg * Mathf.Deg2Rad, age01 = NavMath.Norm360(on.SweepDeg - e.BearingDeg) / 360f;
                int px = cx + Mathf.RoundToInt(Mathf.Sin(a) * e.Range01 * rim), py = cy - Mathf.RoundToInt(Mathf.Cos(a) * e.Range01 * rim);
                if (e.Land)
                {
                    Color32 tone = land[row * tones + Mathf.Min(tones - 1, (int)(age01 * tones))];
                    for (int dy = 0; dy < LandDotPx; dy++)
                        for (int dx = 0; dx < LandDotPx; dx++) Dot(s, px + dx, py + dy, tone);
                }
                else HelmPieceBlit.PartAt(s, px - EchoPivot, py - EchoPivot, art, echo, Mathf.Min(frames - 1, (int)(age01 * frames)), row);
            }
        }

        public static void Plotter(DrawSurface s, int x, HelmPieceDef art, HelmDashScreens on, int row)
        {
            Frame(s, x, art, "range_pips", on.HasChart ? on.ChartRangeStep + 1 : 0, row);
            int boat = art.PartIndex("own_boat");
            Color32[] tones = art.Parts[boat].Tones;
            int half = tones.Length / 2, gx = x + art.Screen.x, gy = art.Screen.y;
            for (int y = 0; y < art.Screen.height; y++)
                for (int px = 0; px < art.Screen.width; px++)
                    Dot(s, gx + px, gy + y, tones[row * half + on.ChartAt(px, y)]);
            if (!on.HasChart) return;
            int flag = art.PartIndex("marks");
            var glass = new RectInt(gx, gy, art.Screen.width, art.Screen.height);
            for (int i = 0; flag >= 0 && i < on.Marks.Count; i++)
            {
                HelmPiecePart m = art.Parts[flag];
                m.CellOrigin(0, row, out int sx, out int sy);
                HelmPieceBlit.CopyWithin(s, glass, gx + on.Marks[i].x - FlagFootX, gy + on.Marks[i].y - FlagFootY, m.Sheet, sx, sy, m.Cell.x, m.Cell.y);
            }
            HelmPieceBlit.PartAt(s, gx + art.Screen.width / 2 - BoatPivot, gy + art.Screen.height / 2 - BoatPivot, art, boat,
                                 Mathf.RoundToInt(NavMath.Norm360(on.BoatDeg) / HeadingStepDeg), row);
        }

        // A stepped part, never past its last step.
        private static void Frame(DrawSurface s, int x, HelmPieceDef art, string part, int frame, int row)
        {
            int i = art.PartIndex(part);
            if (i >= 0) HelmPieceBlit.Part(s, x, art, i, Mathf.Clamp(frame, 0, art.Parts[i].Frames - 1), row);
        }

        private static void Dot(DrawSurface s, int x, int y, Color32 c)
        {
            if (x >= 0 && y >= 0 && x < s.Width && y < s.Height) s.Pixels[y * s.Width + x] = c;
        }
    }
}
