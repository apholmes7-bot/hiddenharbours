using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// A bank of fog that may stand round a region in place of its storm walls (<see cref="CampaignBarrierDef"/>). It
    /// takes the walls' own edges and the walls' own flags, so there is one answer to where the region ends and one to
    /// when it opens. <see cref="StandsInsteadOfStorm"/> is the switch; off, nothing here is read and the storms stand.
    ///
    /// <para>Distances are metres INSIDE the edge, as the walls' are. They run outward in this order: the view begins
    /// to close, she is given back, nothing can be seen.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Fog Bank", fileName = "FogBank")]
    public sealed class FogBankDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (fog_bank.snake_case).")]
        public string Id = "fog_bank.";
        [Tooltip("The region it lies round.")]
        public string RegionId = "region.";
        [Tooltip("THE SWITCH. Off = the storm walls stand as they always have. On = the fog stands wherever and for as " +
                 "long as they would, and they do not.")]
        public bool StandsInsteadOfStorm;

        [Header("The bank on the water")]
        [Tooltip("Metres inside the edge where the bank's near side begins, before its lumps and hollows.")]
        [Min(0f)] public float BankMetres = 124f;
        [Tooltip("How far out from there it takes to be solid.")]
        [Min(0.1f)] public float FeatherMetres = 26f;
        [Tooltip("Ground and water inside it that no wisp ever lies over (region metres; no size = none): the way " +
                 "home on the bar. A boat out there is still turned.")]
        public Rect KeptClear;
        [ColorUsage(false)] public Color Tint = new Color(0.78f, 0.82f, 0.84f, 1f);

        [Header("How it closes on him")]
        [Tooltip("Metres inside the edge where the view begins to close.")]
        [Min(0f)] public float CloseFromMetres = 122f;
        [Tooltip("Metres inside the edge where nothing at all can be seen.")]
        [Min(0f)] public float BlindMetres = 88f;
        [Tooltip("How far he sees as it begins to close: more than half the picture's width, so it starts unseen.")]
        [Min(1f)] public float SeeFromMetres = 20f;
        [Tooltip("The least seconds from clear to blind for a boat of ordinary speed; a faster one closes as fast as she comes.")]
        [Min(0.05f)] public float LeastCloseSeconds = 1.2f;
        [Tooltip("How far a boat lying to her anchor always sees, metres. On foot and on wheels nothing closes at all.")]
        [Min(1f)] public float LeastSeenMetres = 6f;

        [Header("How she comes about")]
        [Tooltip("Metres inside the edge where the helm is his again. The view is part open there.")]
        [Min(0f)] public float GivenBackMetres = 100f;
        [Tooltip("Metres inside the edge she never goes past, however fast she came: her way out is spent before it.")]
        [Min(0f)] public float NeverPastMetres = 60f;
        [Tooltip("Her way through the turn and out, m/s.")]
        [Min(0.5f)] public float SpeedMetresPerSecond = 4.5f;
        [Tooltip("The most seconds the way out may take from where she turned: further out, she goes faster.")]
        [Min(1f)] public float MostSecondsOut = 4f;
        [Tooltip("How fast her way changes to that, m/s per second.")]
        [Min(0.1f)] public float SpeedChange = 6f;
        [Tooltip("How fast she turns, degrees a second.")]
        [Min(1f)] public float TurnDegreesPerSecond = 80f;
        [Tooltip("How fast the turn itself comes on and goes off, degrees a second per second.")]
        [Min(1f)] public float TurnChange = 220f;
        [Tooltip("Degrees a sailing boat is laid outside the wind she cannot sail in, so she comes out drawing.")]
        [Min(0f)] public float SailClearDegrees = 8f;

        [Header("What she thinks")]
        [TextArea(2, 4)] public string Line = "";
        [Tooltip("How far the view has closed (0..1) when she thinks it.")]
        [Range(0f, 1f)] public float LineAtClose01 = 0.4f;
        [Tooltip("The least seconds between two of those times.")]
        [Min(0f)] public float LineCooldownSeconds = 600f;

        /// <summary>How far the fog has closed on somebody this far inside the edge: 0 clear, 1 blind.</summary>
        public float Close01At(float inside) =>
            CloseFromMetres <= BlindMetres ? (inside <= BlindMetres ? 1f : 0f)
                                           : Mathf.InverseLerp(CloseFromMetres, BlindMetres, inside);

        /// <summary>The seconds it takes to close on a boat making <paramref name="outward"/> metres a second for the edge:
        /// never so long that she is past the blind line before he is blind.</summary>
        public float CloseSeconds(float outward) =>
            outward <= 0f ? LeastCloseSeconds : Mathf.Min(LeastCloseSeconds, Mathf.Max(0.05f, (CloseFromMetres - BlindMetres) / outward));

        /// <summary>How far he sees at that much closed: the distance goes first, then the near water, then the bow.</summary>
        public float SeeMetresAt(float close01)
        {
            float left = 1f - Mathf.Clamp01(close01 / 0.9f);
            return SeeFromMetres * left;
        }

        /// <summary>The last of it: his own boat goes too.</summary>
        public static float Blind01At(float close01) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 1f, close01));

        /// <summary>
        /// The way out for a hull that must be <paramref name="offWind"/> degrees off the wind's eye to make way:
        /// straight inshore, or as near it as she can sail. <paramref name="windFrom"/> points into the wind.
        /// </summary>
        public static Vector2 WayOut(Vector2 inshore, Vector2 windFrom, float offWind)
        {
            if (offWind <= 0f || windFrom.sqrMagnitude < 1e-6f) return inshore;
            float off = Vector2.SignedAngle(windFrom, inshore);
            if (Mathf.Abs(off) >= offWind) return inshore;
            float a = (off >= 0f ? offWind : -offWind) * Mathf.Deg2Rad;
            Vector2 w = windFrom.normalized;
            return new Vector2(w.x * Mathf.Cos(a) - w.y * Mathf.Sin(a), w.x * Mathf.Sin(a) + w.y * Mathf.Cos(a));
        }
    }
}
