using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// How a region's authored weather clears: one played change, the same for a storm or a bank of fog. Every value
    /// is a pure function of how far through it is (0..1), so it holds in a pause, and a sleep or a load finds it done.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Weather Clearing", fileName = "WeatherClearing")]
    public sealed class WeatherClearingDef : ScriptableObject
    {
        [Tooltip("Stable id, append-only (weather_clearing.snake_case).")]
        public string Id = "weather_clearing.";
        public string RegionId = "region.";
        [Tooltip("Seconds from the first of it to the last.")]
        [Min(1f)] public float Seconds = 35f;
        [Tooltip("The morning the gate opens: play it when he first steps out, with the weather lying over the island until then.")]
        public bool PlayOnTheMorning = true;

        [Header("The fog lifting")]
        [Tooltip("Metres inside the edge the bank reaches at the start: more than half the region, so it lies on everything.")]
        [Min(0f)] public float FogFromMetres = 420f;
        [Tooltip("How far he sees at the start and at the end, metres.")]
        public Vector2 FogSees = new Vector2(9f, 60f);
        [Tooltip("How soft the bank's edge is as it draws off, metres.")]
        [Min(1f)] public float FogFeatherMetres = 60f;
        [Tooltip("Its colour once the light is in it.")]
        [ColorUsage(false)] public Color FogLit = new Color(1f, 0.95f, 0.84f, 1f);
        [Tooltip("How far through the bank starts to thin away to nothing.")]
        [Range(0f, 0.95f)] public float FogThinsFrom01 = 0.55f;

        [Header("The storm drawing off")]
        [Tooltip("How much of the storm's wind, sea and murk lies over the island at the start.")]
        [Range(0f, 1f)] public float StormFrom01 = 0.8f;
        [Tooltip("How far through the last of the rain falls; the wind and the sea take the whole of it.")]
        [Range(0.05f, 1f)] public float RainGoneBy01 = 0.45f;

        private static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>Where the bank's near side lies: from <paramref name="from"/> out past the edge.</summary>
        public float FogBankAt(float t, float from) => Mathf.Lerp(from, -FogFeatherMetres, Ease(t));
        public float FogSeesAt(float t, float from) => Mathf.Lerp(from, Mathf.Max(from, FogSees.y), Ease(t * 1.4f));
        public float FogLeftAt(float t) => 1f - Ease(Mathf.InverseLerp(FogThinsFrom01, 1f, t));
        public Color FogTintAt(float t, Color grey) => Color.Lerp(grey, FogLit, Ease(t * 1.6f));
        public float StormLeftAt(float t) => 1f - Ease(t);
        public float RainLeftAt(float t) => 1f - Ease(t / RainGoneBy01);
        public float FrontLeftAt(float t) => 1f - Ease(t * 1.25f);
    }
}
