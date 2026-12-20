using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>What lies under a planted foot, as the Core registries report it (all read by the caller).</summary>
    public struct FootGround
    {
        /// <summary>The walker is on a boat's deck.</summary>
        public bool Aboard;
        /// <summary>A built walkway (a wharf, a footbridge) is under the foot (<c>StandableSurfaces</c>).</summary>
        public bool OnWalkway;
        /// <summary>The player is inside a building (<c>PlayerStorey.Indoors</c>): everyone heard is in with him.</summary>
        public bool Indoors;
        /// <summary>Metres of water over the foot (&lt;= 0 dry; -infinity when the region has no tide).</summary>
        public float WaterDepth;
        /// <summary>The painted terrain zone, or null where none is painted.</summary>
        public string Zone;
    }

    /// <summary>One step to start now: which take, how loud, at what pitch and pan.</summary>
    public struct FootstepVoice
    {
        public int Surface;
        public int Take;
        public float Gain;
        public float Pitch;
        public float Pan;
        public bool Player;
        /// <summary>Seconds after the plant to start (a small, deterministic looseness in the stride).</summary>
        public float Delay;
    }

    /// <summary>
    /// <b>Which footfalls are heard, on what ground, and how.</b> Pure and allocation-free; EditMode-tested.
    /// <see cref="FootstepPlayer"/> voices what it decides.
    /// </summary>
    public sealed class FootstepVoicing
    {
        private const int MaxSurfaces = 16;
        private readonly int[] _lastTake = new int[MaxSurfaces];
        private int _steps;
        private double _lastVillager = double.NegativeInfinity;

        public FootstepVoicing() => Reset();

        /// <summary>Forget the takes last played and the step count.</summary>
        public void Reset()
        {
            for (int i = 0; i < MaxSurfaces; i++) _lastTake[i] = -1;
            _steps = 0;
            _lastVillager = double.NegativeInfinity;
        }

        /// <summary>
        /// The ground a foot sounds on, by name (empty = silent). In order: a boat's deck; a building's floor
        /// (the player is inside); water over the foot; a built walkway; the painted zone through the map; and
        /// unpainted ground. A depth of <c>-infinity</c> (no tide here) is dry.
        /// </summary>
        public static string SurfaceFor(in FootGround g, FootstepTuning t)
        {
            if (t == null) return string.Empty;
            if (g.Aboard) return t.DeckSurface ?? string.Empty;
            if (g.Indoors) return t.FloorSurface ?? string.Empty;
            if (g.WaterDepth >= t.WadeDepthMetres && t.IndexOf(t.WadeSurface) >= 0) return t.WadeSurface;
            if (g.WaterDepth > t.SplashDepthMetres) return t.WaterSurface ?? string.Empty;
            if (g.OnWalkway) return t.WalkwaySurface ?? string.Empty;
            if (!string.IsNullOrEmpty(g.Zone)) return t.SurfaceForZone(g.Zone);
            return t.UnpaintedSurface ?? string.Empty;
        }

        /// <summary>
        /// Hear one footfall at <paramref name="now"/> (seconds, any steady clock) on the ground
        /// <paramref name="ground"/>. A villager's is heard only when <paramref name="onScreen"/>, within earshot
        /// of <paramref name="listener"/>, and spaced from the last villager step. True with the voice to start.
        /// </summary>
        public bool TryVoice(in FootPlanted e, in FootGround ground, bool onScreen, double now, Vector2 listener,
                             FootstepTuning t, out FootstepVoice voice)
        {
            voice = default;
            if (t == null) return false;
            bool player = e.Source == FootfallSource.Player;

            float reach = 1f;
            if (!player)
            {
                if (!onScreen || t.VillagerVoices <= 0) return false;
                reach = OarStrokeVoicing.DistanceGain(Vector2.Distance(e.Position, listener),
                                                      t.VillagerFullMetres, t.VillagerEarshotMetres);
                if (reach <= 0f) return false;
                if (now - _lastVillager < Mathf.Max(0f, t.VillagerMinSpacingSeconds)) return false;
            }

            int surface = t.IndexOf(SurfaceFor(in ground, t));
            if (surface < 0 || surface >= MaxSurfaces) return false;
            FootstepSurfaceSet set = t.Surfaces[surface];
            int takes = set.Steps != null ? set.Steps.Length : 0;
            if (takes <= 0) return false;

            if (!player) _lastVillager = now;
            _steps++;
            int take = PickTake(t.Seed, _steps, takes, _lastTake[surface]);
            _lastTake[surface] = take;

            float level = (player ? t.PlayerGain : t.VillagerGain) * (e.Running ? t.RunGain : 1f) * set.Gain * reach
                          * (e.Left ? 1f - Mathf.Clamp01(t.LeftRightGain) : 1f);
            float foot = e.Left ? -Mathf.Max(0f, t.LeftRightPitch) : Mathf.Max(0f, t.LeftRightPitch);
            voice = new FootstepVoice
            {
                Surface = surface,
                Take = take,
                Player = player,
                Pitch = 1f + foot + OarStrokeVoicing.Signed(t.Seed, _steps, 1) * Mathf.Max(0f, t.PitchJitter),
                Gain = Mathf.Clamp01(level * (1f + OarStrokeVoicing.Signed(t.Seed, _steps, 2) * Mathf.Max(0f, t.GainJitter))),
                Pan = player ? 0f : OarStrokeVoicing.Pan(e.Position.x - listener.x, t.VillagerEarshotMetres, t.PanWidth),
                Delay = (OarStrokeVoicing.Signed(t.Seed, _steps, 4) + 1f) * 0.5f * Mathf.Max(0f, t.TimingJitterSeconds),
            };
            return true;
        }

        /// <summary>
        /// The take for step <paramref name="step"/> of <paramref name="takes"/>: chosen by a hash, never
        /// <paramref name="last"/> again (with two or more takes). Deterministic.
        /// </summary>
        public static int PickTake(int seed, int step, int takes, int last)
        {
            if (takes <= 1) return 0;
            float u = (OarStrokeVoicing.Signed(seed, step, 3) + 1f) * 0.5f;   // 0..1
            bool avoid = last >= 0 && last < takes;
            int span = avoid ? takes - 1 : takes;
            int k = Mathf.Min(span - 1, (int)(u * span));
            if (avoid && k >= last) k++;
            return k;
        }

        /// <summary>True when a world point is inside the camera's view, widened by <paramref name="margin"/>
        /// (a viewport share). With no camera, nothing is on screen.</summary>
        public static bool OnScreen(Camera cam, Vector2 world, float margin)
        {
            if (cam == null) return false;
            Vector3 v = cam.WorldToViewportPoint(new Vector3(world.x, world.y, cam.transform.position.z + 1f));
            return v.x >= -margin && v.x <= 1f + margin && v.y >= -margin && v.y <= 1f + margin;
        }
    }
}
