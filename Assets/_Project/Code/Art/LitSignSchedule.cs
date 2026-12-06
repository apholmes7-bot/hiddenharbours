namespace HiddenHarbours.Art
{
    /// <summary>How a lit sign is lit (owner, 2026-12-05: lit signs vary by business, not all neon). Append-only.</summary>
    public enum LitSignStyle
    {
        /// <summary>Neon tubes: flat full-bright letters and frame, a coloured cast.</summary>
        Neon = 0,
        /// <summary>A box lit from inside: the whole face glows, softer, a whiter cast.</summary>
        BacklitBox = 1,
        /// <summary>A painted board lit by lamps over it: the board shows, the cast is the lamps' warm light.</summary>
        LampLitBoard = 2,
    }

    /// <summary>
    /// The era of the building a sign hangs on (owner, 2026-12-05: signs and lamps follow the building's age). Rustic
    /// and old places keep a painted board lit by one warm lamp; neon and backlit boxes are for contemporary places
    /// (the plaza, a gas station, a vehicle dealer). Append-only.
    /// </summary>
    public enum LitSignEra
    {
        /// <summary>Old and rustic: a painted board lit by a warm lamp only.</summary>
        Rustic = 0,
        /// <summary>Mid-century: a lamp-lit board or a backlit box, no neon.</summary>
        Mid = 1,
        /// <summary>Contemporary: any style, neon included.</summary>
        Contemporary = 2,
    }

    /// <summary>Which sign styles each era may use. Pure.</summary>
    public static class LitSignEraRules
    {
        /// <summary>May a sign of <paramref name="era"/> be drawn in <paramref name="style"/>?</summary>
        public static bool Allows(LitSignEra era, LitSignStyle style)
        {
            switch (era)
            {
                case LitSignEra.Rustic: return style == LitSignStyle.LampLitBoard;
                case LitSignEra.Mid: return style != LitSignStyle.Neon;
                default: return true;
            }
        }
    }

    /// <summary>When a lit sign is lit. Append-only.</summary>
    public enum LitSignScheduleKind
    {
        /// <summary>Lit around the clock (it only shows once it is dark enough to see).</summary>
        Always = 0,
        /// <summary>Lit from the sky's night hour to its day hour.</summary>
        Night = 1,
        /// <summary>Lit while the business is open, and only at night.</summary>
        OpeningHours = 2,
    }

    /// <summary>
    /// <b>Is the sign lit at this hour?</b> Pure, deterministic from game time (rule 5): the caller passes the clock's
    /// hour and whether the sky calls it night (<c>WatchFaceState.NightAt</c>), never a timer of its own.
    /// </summary>
    public static class LitSignSchedule
    {
        /// <summary>Is <paramref name="hour"/> in [open, close)? Wraps midnight when close is at or before open
        /// (open 18, close 2 = evening to 2 am). open == close = open all day.</summary>
        public static bool OpenAt(float hour, float openHour, float closeHour)
        {
            float h = Wrap(hour), o = Wrap(openHour), c = Wrap(closeHour);
            if (o == c) return true;
            return o < c ? h >= o && h < c : h >= o || h < c;
        }

        /// <summary>Is the sign lit? <paramref name="isNight"/> is the sky's verdict for the same hour.</summary>
        public static bool IsLit(LitSignScheduleKind kind, float hour, bool isNight, float openHour, float closeHour)
        {
            switch (kind)
            {
                case LitSignScheduleKind.Always: return true;
                case LitSignScheduleKind.OpeningHours: return isNight && OpenAt(hour, openHour, closeHour);
                default: return isNight;
            }
        }

        /// <summary>
        /// How far in front of the camera a glow picture (a lit sign's tubes, a string's bulbs) is pinned, metres.
        /// Not a look: it fixes the compositing order at the top sorting order. The ground pools sit at
        /// <see cref="LampPoolSystem.PoolDepthOffset"/> (0.14) and MULTIPLY whatever is under them, which would wash a
        /// flat neon colour to white; the lamps' own glows sit at <see cref="SceneLight.DefaultCameraDepthOffset"/>
        /// (0.1). Between the two, a glow draws after the pools (its colour stays its own) and before the lamps' glows.
        /// </summary>
        public const float GlowDepthOffset = 0.12f;

        /// <summary>Pin <paramref name="t"/>'s depth to <see cref="GlowDepthOffset"/> in front of
        /// <paramref name="camera"/>; its X/Y stay where they are. No allocation.</summary>
        public static void PinGlowDepth(UnityEngine.Transform t, UnityEngine.Camera camera)
        {
            if (t == null || camera == null) return;
            UnityEngine.Transform ct = camera.transform;
            UnityEngine.Vector3 p = t.position;
            p.z = LightMath.CameraDepthZ(ct.position.z, ct.forward.z, camera.nearClipPlane, GlowDepthOffset);
            t.position = p;
        }

        static float Wrap(float hour)
        {
            float h = hour % 24f;
            return h < 0f ? h + 24f : h;
        }
    }
}
