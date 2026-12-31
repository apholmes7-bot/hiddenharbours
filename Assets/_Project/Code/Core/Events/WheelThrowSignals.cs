using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>A wheel threw something up: dust off dry ground, spatter off wet. Whoever draws it listens.</summary>
    public readonly struct WheelThrew
    {
        public readonly Vector2 Position;
        /// <summary>Which way it flies, metres a second.</summary>
        public readonly Vector2 Velocity;
        /// <summary>How much, 0 to 1.</summary>
        public readonly float Amount01;
        /// <summary>Spatter, which falls back, rather than dust, which hangs.</summary>
        public readonly bool Wet;
        public readonly Color Tint;

        public WheelThrew(Vector2 position, Vector2 velocity, float amount01, bool wet, Color tint)
        {
            Position = position; Velocity = velocity; Amount01 = Mathf.Clamp01(amount01); Wet = wet; Tint = tint;
        }
    }
}
