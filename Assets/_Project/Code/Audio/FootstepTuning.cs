using System;
using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>One ground's footsteps: its name, the single steps cut for it, and a level to match the rest.</summary>
    [Serializable]
    public sealed class FootstepSurfaceSet
    {
        [Tooltip("The ground's name, as the zone map and the fixed grounds below name it (dirt, gravel, grass...).")]
        public string Surface;

        [Tooltip("Single steps on this ground, one foot each, mono. Played in turn by a hash of the step count, " +
                 "never the same take twice running.")]
        public AudioClip[] Steps = new AudioClip[0];

        [Tooltip("This ground's level against the others. The clips are cut to one loudness between 200 Hz and 5 kHz; " +
                 "this evens out how far each stands out over the sea bed and the music (1 = as cut).")]
        [Range(0f, 2f)] public float Gain = 1f;
    }

    /// <summary>A terrain zone (a <c>TerrainPlanZones</c> name) and the ground it sounds as. Empty Surface = silent.</summary>
    [Serializable]
    public struct FootstepZoneSurface
    {
        public string Zone;
        public string Surface;
    }

    /// <summary>
    /// How footsteps are heard (rule 6), owner-editable on the clip set
    /// (<c>Assets/_Project/Audio/Resources/AudioClipSet.asset</c>, block <c>Footsteps</c>). A step sounds on
    /// the frame the drawn walk plants a foot (Core's <c>FootPlanted</c>), on the ground resolved under it from
    /// the same Core registries the print layer reads: a deck, the water's depth, the building the player is in,
    /// the painted terrain zone.
    ///
    /// <para>Nothing here is simulation: these numbers only shape what is heard.</para>
    /// </summary>
    [Serializable]
    public sealed class FootstepTuning
    {
        [Header("Level (on the sfx bus, giving way under a cue as the talk ticks do)")]
        [Tooltip("The player's own steps at a walk. The steps are cut to one loudness (-18 dBFS over their " +
                 "loudest 50 ms), so this is the whole of their level before the faders.")]
        [Range(0f, 1f)] public float PlayerGain = 0.3f;

        [Tooltip("A run's steps against a walk's (heavier feet).")]
        [Range(0f, 2f)] public float RunGain = 1.15f;

        [Tooltip("A villager's steps at full volume (close by), before distance.")]
        [Range(0f, 1f)] public float VillagerGain = 0.12f;

        [Tooltip("A villager's steps are at full volume within this many metres of the listener...")]
        [Min(0f)] public float VillagerFullMetres = 3f;

        [Tooltip("...and silent beyond this many: further off, a villager's feet are not voiced at all.")]
        [Min(0f)] public float VillagerEarshotMetres = 12f;

        [Tooltip("Seconds between any two villagers' steps: a crowd is a few feet heard, never a clatter.")]
        [Min(0f)] public float VillagerMinSpacingSeconds = 0.15f;

        [Tooltip("A villager walking outside the camera's view is not heard. Viewport margin (0 = the screen's " +
                 "own edge; 0.05 = 5% past it).")]
        [Range(0f, 0.5f)] public float OnScreenMargin = 0.05f;

        [Header("Per-step variation (deterministic, from the step's own count)")]
        [Tooltip("Each step's pitch, +/- this share.")]
        [Range(0f, 0.25f)] public float PitchJitter = 0.06f;

        [Tooltip("Each step's level, +/- this share.")]
        [Range(0f, 0.5f)] public float GainJitter = 0.15f;

        [Tooltip("The two feet differ: the left foot's pitch is lowered and the right's raised by this share.")]
        [Range(0f, 0.2f)] public float LeftRightPitch = 0.03f;

        [Tooltip("The two feet differ: the left foot is this share quieter than the right.")]
        [Range(0f, 0.5f)] public float LeftRightGain = 0.1f;

        [Tooltip("Each step starts up to this many seconds after its drawn plant (a human stride is never " +
                 "metronomic; well under a frame of the 10 fps walk, so it still lands with the foot).")]
        [Range(0f, 0.05f)] public float TimingJitterSeconds = 0.02f;

        [Tooltip("Seeds the per-step choice and variation. Audio is not simulation, but there is no global " +
                 "randomness either.")]
        public int Seed = 59;

        [Tooltip("The widest pan (0..1) for a villager to one side.")]
        [Range(0f, 1f)] public float PanWidth = 0.4f;

        [Tooltip("Player step voices (made once, at boot).")]
        [Range(1, 4)] public int PlayerVoices = 2;

        [Tooltip("Villager step voices. All busy, a further villager step is dropped (never steals the player's).")]
        [Range(0, 6)] public int VillagerVoices = 3;

        [Header("The ground underfoot")]
        [Tooltip("Metres of water over the feet from which a step splashes (the shallow-water set).")]
        [Min(0f)] public float SplashDepthMetres = 0.03f;

        [Tooltip("A boat's deck (the walker is aboard).")]
        public string DeckSurface = "boat_deck";

        [Tooltip("A built walkway with no boat under it: a wharf, a pier, a footbridge, a gangway (planks).")]
        public string WalkwaySurface = "boat_deck";

        [Tooltip("Inside a building (wooden floors).")]
        public string FloorSurface = "boat_deck";

        [Tooltip("Water over the feet.")]
        public string WaterSurface = "shallow_water";

        [Tooltip("Metres of water over the feet from which a step is a wade (a leg pushed through the water, the " +
                 "wading set) instead of a splash. The walkable band runs to GameConfig's WadeDepth.")]
        [Min(0f)] public float WadeDepthMetres = 0.25f;

        [Tooltip("Water this deep or deeper over the feet (WadeDepthMetres). Empty, or a ground with no steps, " +
                 "keeps the splash set at every depth.")]
        public string WadeSurface = "wading";

        [Tooltip("Ground with no painted zone (a road, a yard, a region whose ground is not painted).")]
        public string UnpaintedSurface = "gravel";

        [Tooltip("Each painted terrain zone and the ground it sounds as. An empty Surface is silent. A zone not " +
                 "listed is silent too.")]
        public FootstepZoneSurface[] Zones = new FootstepZoneSurface[0];

        [Tooltip("The grounds and their steps.")]
        public FootstepSurfaceSet[] Surfaces = new FootstepSurfaceSet[0];

        /// <summary>The ground a terrain zone sounds as: its listed Surface (possibly empty = silent), or empty.</summary>
        public string SurfaceForZone(string zone)
        {
            if (string.IsNullOrEmpty(zone) || Zones == null) return string.Empty;
            for (int i = 0; i < Zones.Length; i++)
                if (string.Equals(Zones[i].Zone, zone, StringComparison.Ordinal)) return Zones[i].Surface ?? string.Empty;
            return string.Empty;
        }

        /// <summary>The index of a ground in <see cref="Surfaces"/>, or -1 (no such ground, or none named).</summary>
        public int IndexOf(string surface)
        {
            if (string.IsNullOrEmpty(surface) || Surfaces == null) return -1;
            for (int i = 0; i < Surfaces.Length; i++)
                if (Surfaces[i] != null && string.Equals(Surfaces[i].Surface, surface, StringComparison.Ordinal)) return i;
            return -1;
        }

        public static FootstepTuning Default => new FootstepTuning();
    }
}
