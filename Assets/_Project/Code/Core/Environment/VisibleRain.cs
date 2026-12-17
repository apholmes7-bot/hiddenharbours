namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The rain the player sees, for whoever else needs it</b> (the Audio module's rain beds). The falling
    /// rain (Art's <c>RainEmitter</c>) reports the intensity it draws on each of its ticks: the rings' own law
    /// over the weather's visibility and sea state, with an authored local squall's rain over it
    /// (<see cref="LocalWeather.Rain"/>). So what is heard follows exactly what is drawn, and Audio never reaches
    /// into Art (rule 4).
    ///
    /// <para>Presentation only: it is never saved and drives no simulation. It is recomputed from
    /// <c>(worldSeed, gameTime)</c> every tick, so nothing here can drift (rule 5). With nothing reporting (no
    /// rain host, a test) it reads dry.</para>
    /// </summary>
    public static class VisibleRain
    {
        /// <summary>0 (dry) .. 1 (a full downpour): the intensity the falling rain was last drawn at.</summary>
        public static float Intensity01 { get; private set; }

        /// <summary>The rain host reports what it drew this tick (clamped to 0..1).</summary>
        public static void Report(float intensity01)
            => Intensity01 = intensity01 > 0f ? (intensity01 < 1f ? intensity01 : 1f) : 0f;

        /// <summary>Back to dry (service teardown, tests).</summary>
        public static void Clear() => Intensity01 = 0f;
    }
}
