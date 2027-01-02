using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>The ground as it lies at every day's low water. That is the neap low, the highest of them; the spring
    /// low comes only every other week. Known: water he could stand in counts even where the deep lies all round it.</summary>
    internal static class LowWater
    {
        /// <summary>How deep the water is there then (zero and less is dry). False when there is nothing to ask.</summary>
        internal static bool TryDepth(Vector2 at, out float depth)
        {
            depth = 0f;
            ITidalTerrain ground = GameServices.TidalTerrain;
            IEnvironmentService sea = GameServices.Environment;
            GameConfig config = GameServices.Config;
            if (ground == null || sea == null || config == null) return false;
            TideProfile tide = sea.ActiveTideProfile;
            float low = tide.MeanLevel - Mathf.Abs(tide.Amplitude) * config.NeapAmplitudeFraction;
            IStillWater pond = GameServices.StillWater;
            float water = pond != null ? StillWaterLevels.Compose(low, pond.StillLevelAt(at)) : low;
            depth = TidalExposure.WaterDepth(water, StandableSurfaces.StandingElevationNow(ground.ElevationAt(at), at));
            return true;
        }

        /// <summary>Can somebody on foot come within <paramref name="reach"/> of it? Yes when there is nothing to ask.</summary>
        internal static bool OnFootNear(Vector2 what, float reach)
        {
            if (OnFootAt(what)) return true;
            const int turns = 16;
            for (int ring = 1; ring <= 2; ring++)
                for (int k = 0; k < turns; k++)
                {
                    float a = k * Mathf.PI * 2f / turns, r = reach * ring / 2f;
                    if (OnFootAt(what + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r)) return true;
                }
            return false;
        }

        private static bool OnFootAt(Vector2 at)
        {
            if (!TryDepth(at, out float depth)) return true;
            GameConfig config = GameServices.Config;
            return TidalExposure.IsOnFootTraversable(TidalExposure.BandForDepth(depth, config.WadeDepth, config.SwimLimit));
        }

        /// <summary>Is it dry, so that a truck can stand there? Yes when there is nothing to ask.</summary>
        internal static bool DryAt(Vector2 at) => !TryDepth(at, out float depth) || depth <= 0f;
    }
}
