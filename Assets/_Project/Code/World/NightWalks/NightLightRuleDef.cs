using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// How well a lived-in place is lit at night, as numbers. One asset for every place. The night itself is
    /// not changed by any of them: they say where lamps are missing, never how dark the dark is.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Night Light Rule", fileName = "NightLightRule")]
    public sealed class NightLightRuleDef : ScriptableObject
    {
        public string Id;
        [Tooltip("The evening hour the ground is measured at, with no moon.")]
        [Range(0f, 24f)] public float EveningHour = 23f;
        [Tooltip("The hour everyone is asleep: only what burns all night counts.")]
        [Range(0f, 24f)] public float SleepingHour = 2f;
        [Tooltip("Visibility of the fog it is measured in (1 = clear).")]
        [Range(0f, 1f)] public float FogVisibility = .15f;
        [Tooltip("Ground counts as lit from this share of its daylight brightness on screen. Bare moonless night is about 0.03.")]
        [Range(0f, 1f)] public float LitLevel = .14f;
        [Tooltip("The longest stretch of black between two lit spots on a lit way, metres.")]
        [Min(0f)] public float MaxBlackMetres = 8f;
        [Tooltip("How near its own spot a door, ladder or edge has to be lit, metres.")]
        [Min(0f)] public float SightMetres = 1.5f;
        [Tooltip("Lamps lighting the ground in one player's view, at most.")]
        [Min(1)] public int MaxPoolsInView = 20;
        [Tooltip("The player's view at 16:9, metres.")]
        public Vector2 ViewMetres = new Vector2(30f, 16.9f);
        [Tooltip("A post beside a way leaves at least this much of the way free to walk past it, metres.")]
        [Min(0f)] public float PassMetres = 1.1f;
        [Tooltip("A lamp's post stands at least this far from a door, metres.")]
        [Min(0f)] public float PostOffDoorMetres = 1.1f;
        [Tooltip("Ground sampled every so many metres along a way.")]
        [Min(.1f)] public float StepMetres = .5f;
        [TextArea] public string Why = "";
    }
}