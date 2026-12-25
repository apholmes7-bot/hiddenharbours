using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// A flat scow that goes back and forth between two landings by the clock, carrying whoever stands on her.
    /// Where she is follows from the game's time alone, so nothing is saved.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Harbour Scow")]
    public sealed class HarbourScowDef : ScriptableObject
    {
        public string Id;
        [Tooltip("The deck a walker stands on as it is drawn when she points north, metres, about her middle.")] public Vector2 DeckSize = new(2.4f, 4.5f);
        [Tooltip("The stretch of a run in which she swings end for end, as shares of it: she backs off, swings, and comes in bow first.")]
        public Vector2 Swing = new(0.2f, 0.6f);
        [Min(0f), Tooltip("The deck's height over the water, metres.")] public float Freeboard = 0.45f;
        [Min(0.1f), Tooltip("Metres a second in the middle of a run.")] public float Speed = 2.5f;
        [Min(0f), Tooltip("How long she lies at each landing, seconds.")] public float WaitSeconds = 18f;

        /// <summary>Seconds one run takes: she gathers and loses way, so half as long again as at full speed.</summary>
        public float RunSeconds(float metres) => 1.5f * metres / Mathf.Max(0.1f, Speed);

        /// <summary>Her compass heading: 0 north, 180 south. She lies at a landing bow in.</summary>
        public float HeadingAt(double seconds, float metres)
        {
            float share = ShareAt(seconds, metres, out bool northbound), made = northbound ? share : 1f - share;
            float turned = 180f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Swing.x, Swing.y, made));
            return northbound ? 180f + turned : turned;
        }

        /// <summary>0 at the south landing, 1 at the north one. <paramref name="northbound"/> tells which way she heads or last came.</summary>
        public float ShareAt(double seconds, float metres, out bool northbound)
        {
            float run = RunSeconds(metres), half = run + WaitSeconds;
            double cycle = 2d * half, t = seconds % cycle;
            if (t < 0d) t += cycle;
            northbound = t < half;
            float u = Mathf.Clamp01(((float)(northbound ? t : t - half) - WaitSeconds) / Mathf.Max(0.01f, run));
            float eased = u * u * (3f - 2f * u);
            return northbound ? eased : 1f - eased;
        }
    }
}
