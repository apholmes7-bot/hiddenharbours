using System;

namespace HiddenHarbours.Core
{
    /// <summary>The same change of slope drives the tide table and the bedside forecast.</summary>
    public static class TideTurningPoints
    {
        public static double? NextLow(IEnvironmentService sea, GameConfig config, double now)
        {
            if (sea == null || config == null) return null;
            var table = config.TideTable;
            double hour = config.SecondsPerHour;
            double slope = hour * table.SlopeStepHours;
            double step = hour * table.ScanStepHours;
            double horizon = hour * config.TidalPeriodHours;
            if (!(slope > 0 && step > 0 && horizon > 0)) return null;
            Func<double, float> height = sea.TideHeightAt;
            // Falling water has one turn ahead of it. Rising water has a high first.
            double cursor = now;
            for (int i = 0; i < 2; i++)
            {
                bool rising = LocalRising(height, cursor, slope);
                double dt = ScanForTurn(height, cursor, rising, step, horizon, slope);
                if (dt < 0) return null;
                if (!rising) return cursor + dt;
                cursor += dt + slope;
            }
            return null;
        }

        public static double ScanForTurn(Func<double, float> heightAt, double nowSeconds, bool risingNow,
                                          double scanStepSeconds, double horizonSeconds, double slopeDt)
        {
            if (scanStepSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(scanStepSeconds));
            // Walk forward; at each sample test the local slope sign. The first sample whose slope
            // sign disagrees with "now" brackets the turn. We then bisect for a tighter estimate.
            double prevT = nowSeconds;
            for (double t = nowSeconds + scanStepSeconds; t <= nowSeconds + horizonSeconds; t += scanStepSeconds)
            {
                bool slopeRising = LocalRising(heightAt, t, slopeDt);
                if (slopeRising != risingNow)
                {
                    // Turn lies in (prevT, t]. Bisect to refine.
                    double turnT = BisectTurn(heightAt, prevT, t, risingNow, slopeDt);
                    return turnT - nowSeconds;
                }
                prevT = t;
            }
            return -1.0; // no turn within the horizon
        }

        private static double BisectTurn(Func<double, float> heightAt, double lo, double hi,
                                         bool risingNow, double slopeDt)
        {
            // lo keeps the "now" slope sign; hi has flipped. Narrow the bracket.
            for (int i = 0; i < 24; i++) // ~24 halvings is far below float precision limits
            {
                double mid = 0.5 * (lo + hi);
                bool midRising = LocalRising(heightAt, mid, slopeDt);
                if (midRising == risingNow) lo = mid;
                else hi = mid;
            }
            return 0.5 * (lo + hi);
        }

        /// <summary>Local forward-difference slope sign at <paramref name="t"/>.</summary>
        private static bool LocalRising(Func<double, float> heightAt, double t, double slopeDt)
            => heightAt(t + slopeDt) > heightAt(t);
    }
}
