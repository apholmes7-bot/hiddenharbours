using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// How lightning and its thunder come (rule 6): one asset, <c>Resources/Weather/StormLightning</c>. Seen and
    /// heard only. It never strikes anything, and no price, catch, boat or person reads it.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Core/Storm Lightning", fileName = "StormLightning")]
    public sealed class StormLightningDef : ScriptableObject
    {
        public const string ResourcePath = "Weather/StormLightning";

        [Tooltip("Stable id, append-only (storm_lightning.snake_case).")]
        public string Id = "storm_lightning.";

        [Header("When: only in the worst of it")]
        [Tooltip("The rain he sees (0 dry .. 1 a downpour) at which lightning becomes possible, and at which it is all there.")]
        [Range(0f, 1f)] public float RainFrom = 0.55f;
        [Range(0f, 1f)] public float RainFull = 0.85f;
        [Tooltip("The wind (metres per second) at which it becomes possible, and at which it is all there.")]
        [Min(0f)] public float WindFrom = 11f;
        [Min(0f)] public float WindFull = 15f;
        [Tooltip("How much of a dark front must stand across his view before it flickers behind it (0 .. 1).")]
        [Range(0f, 1f)] public float FrontFrom = 0.15f;

        [Header("How often")]
        [Tooltip("Game seconds in one slot. A slot holds one strike at most.")]
        [Min(4f)] public float SlotSeconds = 16f;
        [Tooltip("The share of slots that hold a strike in the worst of a storm.")]
        [Range(0f, 1f)] public float StormChance = 0.55f;
        [Tooltip("The share of slots that flicker behind a front seen from outside it.")]
        [Range(0f, 1f)] public float FrontChance = 0.4f;
        [Tooltip("Real seconds from one flash to the next, at least. Never under one second, whatever is set here.")]
        [Min(1f)] public float LeastGapSeconds = 3f;

        [Header("How far off, metres")]
        [Min(100f)] public float NearestMetres = 700f;
        [Min(100f)] public float FarthestMetres = 5200f;
        [Tooltip("A flicker behind a front seen from outside it is at least this far off.")]
        [Min(100f)] public float FrontNearestMetres = 3200f;
        [Tooltip("Below 1: most strikes are far off and a near one is seldom.")]
        [Range(0.2f, 4f)] public float FarBias = 0.6f;
        [Tooltip("Degrees to either side of the weather a strike may stand.")]
        [Range(0f, 90f)] public float SpreadDegrees = 38f;

        [Header("The light")]
        [Tooltip("Seconds the light takes to come up, and to go. One swell each time, never a stutter.")]
        [Min(0.05f)] public float RiseSeconds = 0.09f;
        [Min(0.1f)] public float FallSeconds = 0.62f;
        [Tooltip("How much a near strike lifts the picture by day and at night (0.4 = four tenths brighter where it lies).")]
        [Range(0f, 1f)] public float DayLift = 0.38f;
        [Range(0f, 3f)] public float NightLift = 1.5f;
        [Tooltip("What the farthest strike keeps of that.")]
        [Range(0f, 1f)] public float FarShare = 0.35f;
        [Tooltip("What the side of the view away from the strike keeps of it.")]
        [Range(0f, 1f)] public float AwaySide = 0.3f;
        [Tooltip("The glow in the cloud itself, on the weather's side of the view.")]
        [Range(0f, 0.6f)] public float CloudGlow = 0.2f;
        [Tooltip("Metres across one lump of the lit cloud.")]
        [Min(0.5f)] public float CloudMetres = 5f;
        [Tooltip("What comes in under a roof.")]
        [Range(0f, 1f)] public float IndoorsShare = 0.25f;
        [Tooltip("What the player's 'soft' setting keeps.")]
        [Range(0f, 1f)] public float SoftShare = 0.4f;
        public Color Tint = new Color(0.78f, 0.86f, 1f, 1f);

        [Header("The drawn bolt")]
        [Tooltip("Share of the nearer strikes that show a bolt, when there is open water in view to stand it over.")]
        [Range(0f, 1f)] public float BoltShare = 0.6f;
        [Tooltip("A strike farther off than this never shows one.")]
        [Min(0f)] public float BoltWithinMetres = 2200f;
        [Tooltip("On: it stands on the far water and lights it where it lands. Off: it crosses the far corner of the view, in at the top and out at the side.")]
        public bool BoltLands = true;
        [Tooltip("Metres from the player a bolt's foot always keeps.")]
        [Min(1f)] public float BoltClearMetres = 6f;
        [Range(0f, 1f)] public float BoltAlpha = 0.85f;
        public Color BoltTint = new Color(0.86f, 0.92f, 1f, 1f);

        [Header("The thunder")]
        [Tooltip("Metres a second. Real air is about 340: a strike a kilometre off is heard three seconds later.")]
        [Min(50f)] public float SoundMetresPerSecond = 340f;
    }
}
