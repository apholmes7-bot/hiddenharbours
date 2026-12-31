using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>The slide itself: how far the nose stands off the way she is going, one step at a time. No chance in it.</summary>
    public static class SlideMath
    {
        public struct Step
        {
            /// <summary>Nose against path, degrees; positive when the nose is left of it.</summary>
            public float Degrees;
            /// <summary>What her body turns this step, degrees a second.</summary>
            public float YawDegreesPerSecond;
            public float Speed;
        }

        /// <param name="yaw">What the steering asks for, degrees a second.</param>
        /// <param name="holds">Sideways pull the ground holds under her, metres per second squared.</param>
        /// <param name="reach">Share of her furthest slide this ground allows.</param>
        /// <param name="strength">1 = as her data says; 1.5 = half as far again.</param>
        public static Step Next(float degrees, float speed, float yaw, float holds, float reach, VehicleSlideDef slide, float strength, float seconds)
        {
            float pull = Mathf.Max(0f, speed) * Mathf.Abs(yaw) * Mathf.Deg2Rad;
            float over = Mathf.Max(0f, pull / Mathf.Max(0.1f, holds) - 1f);
            float most = slide.MaxDegrees * strength;
            float wanted = Mathf.Sign(yaw) * Mathf.Min(most * reach, over * slide.DegreesPerOverload * strength);
            bool goingOut = Mathf.Abs(wanted) > Mathf.Abs(degrees) && wanted * degrees >= 0f;
            float next = Mathf.MoveTowards(degrees, wanted,
                (goingOut ? slide.StepOutDegreesPerSecond : slide.CatchDegreesPerSecond) * seconds);
            float turned = yaw * (1f - slide.PushWide * Mathf.Min(1f, over * strength)) + slide.TailShare * (next - degrees) / seconds;
            float scrub = most > 0f ? slide.ScrubMetersPerSecondSquared * Mathf.Abs(next) / most : 0f;
            return new Step { Degrees = next, YawDegreesPerSecond = turned, Speed = Mathf.MoveTowards(speed, 0f, scrub * seconds) };
        }

        /// <summary>The way she goes with her nose standing off it.</summary>
        public static Vector2 Travel(Vector2 nose, float degrees)
        {
            float turn = -degrees * Mathf.Deg2Rad, c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            return new Vector2(nose.x * c - nose.y * s, nose.x * s + nose.y * c);
        }
    }
}
