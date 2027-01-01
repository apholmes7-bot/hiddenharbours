using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>Where the rain lands ashore (rule 6): puddles on bare paths, drips off the eaves of houses already
    /// standing, small splashes on planks and hard ground.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Art/Rain Landing", fileName = "RainLanding")]
    public sealed class RainLandingDef : ScriptableObject
    {
        public const string ResourcePath = "Weather/RainLanding";

        [Tooltip("Stable id, append-only (rain_landing.snake_case).")]
        public string Id = "rain_landing.";

        [Serializable]
        public struct Eave
        {
            [Tooltip("The drawn view of the house this edge is on.")] public Sprite House;
            [Tooltip("The two ends of the edge, pixels from the view's lower left corner.")] public Vector2 From, To;
            [Tooltip("Pixels a drop falls from it.")] public float Fall;
        }

        [Header("Puddles")]
        [Min(1f)] public float FillSeconds = 150f;
        [Min(1f)] public float DrySeconds = 700f;
        [Tooltip("Metres from one puddle's place to the next.")] [Min(0.5f)] public float PuddleMetres = 2.6f;
        [Tooltip("The shortest and the longest puddle, metres from its middle to its end.")]
        public Vector2 PuddleHalfLength = new Vector2(0.34f, 0.74f);
        [Tooltip("How many of the places hold a puddle at all.")] [Range(0f, 1f)] public float PuddleShare = 0.62f;
        [Tooltip("The sky in them, and how much of it over the deepest.")] public Color PuddleSky = new Color(0.5f, 0.6f, 0.66f, 0.38f);

        /// <summary>The most of a bare path that can stand under water, every puddle full and at its raggedest.</summary>
        public float MostUnderWater01
        {
            get
            {
                float a = PuddleHalfLength.x, b = PuddleHalfLength.y, meanSquare = (a * a + a * b + b * b) / 3f;
                return PuddleShare * Mathf.PI * 0.48f * meanSquare * 1.25f / (PuddleMetres * PuddleMetres * 0.72f);
            }
        }

        [Header("Drips")]
        public Eave[] Eaves = Array.Empty<Eave>();
        [Tooltip("Drops a second from each metre of eave in the hardest rain.")] [Min(0f)] public float DripsPerMetre = 2.2f;
        [Tooltip("How long a roof goes on dripping once the rain stops, seconds.")] [Min(0f)] public float DripOnSeconds = 45f;
        [Range(0, 128)] public int MostDrips = 64;

        [Header("Splashes")]
        [Tooltip("Splashes a second over the whole view in the hardest rain.")] [Min(0f)] public float SplashesPerSecond = 160f;
        [Range(0, 128)] public int MostSplashes = 48;
        [Tooltip("Ground hard enough to splash, by the ground's own zone names. Planks always do.")]
        public string[] HardZones = { "dirt", "path", "road", "mud" };
        public Color Drop = new Color(0.78f, 0.86f, 0.92f, 0.75f);
    }
}
