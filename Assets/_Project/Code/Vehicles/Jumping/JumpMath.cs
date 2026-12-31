using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>A machine's height over the level world, one step at a time: on the ground, off a lip, and down again. No chance in it.</summary>
    public static class JumpMath
    {
        public struct State
        {
            public bool InAir;
            /// <summary>Metres over the level world, the mound under her included.</summary>
            public float Height;
            /// <summary>Metres a second, up.</summary>
            public float Rise;
        }

        /// <param name="ground">The mound's height where this step takes her.</param>
        /// <param name="cameDown">How fast she met the ground, 0 unless this step landed her.</param>
        public static State Next(in State now, float ground, VehicleJumpDef jump, float seconds, out float cameDown)
        {
            cameDown = 0f;
            float rise = now.Rise;
            if (!now.InAir)
            {
                rise *= jump.LaunchShare;
                bool rolls = now.Rise < jump.LeavesFromMetresPerSecond || Fall(now.Height, rise, jump, seconds) <= ground;
                if (rolls) return new State { Height = ground, Rise = (ground - now.Height) / seconds };
            }
            float height = Fall(now.Height, rise, jump, seconds);
            rise -= jump.FallMetresPerSecondSquared * seconds;
            if (height > ground) return new State { InAir = true, Height = height, Rise = rise };
            cameDown = Mathf.Max(0.01f, -rise);
            return new State { Height = ground };
        }

        private static float Fall(float height, float rise, VehicleJumpDef jump, float seconds)
            => height + (rise - jump.FallMetresPerSecondSquared * seconds * 0.5f) * seconds;

        /// <summary>Share of her speed kept when she comes down with her nose this far off her path.</summary>
        public static float Kept(float crookedDegrees, VehicleJumpDef jump)
            => 1f - Mathf.Min(jump.MostLoss, Mathf.Max(0f, Mathf.Abs(crookedDegrees) - jump.StraightWithinDegrees) * jump.LossPerDegree);
    }
}
