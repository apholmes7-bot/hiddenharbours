using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>How much of each light SOURCE a building's emitter sheet shows</b>: the shared contract between a
    /// building that decides WHEN its rooms are lit (a feature module: the tavern's hours) and the lit-sprite
    /// shader that draws the glow (Art). The emitter byte's high three bits name the room light that feeds a
    /// texel (<c>SpriteLightResponse.hlsl</c>'s EMITTER section); the shader multiplies each texel's glow by
    /// the gain of its source, read from two per-renderer vectors: sources 0..3 in <see cref="LowProperty"/>
    /// and 4..7 in <see cref="HighProperty"/>.
    ///
    /// <para><b>Unset is fully lit.</b> Both vectors default to (1, 1, 1, 1) in the shader, so every house that
    /// never writes them glows exactly as it did before this contract: by the dark alone.</para>
    ///
    /// <para><b>Why Core.</b> A feature module may not reference Art (rule 4), yet it is the feature that
    /// knows the hours. This names the properties and the sources once, and writes them onto a renderer's
    /// property block the safe way (get first, then set, so the light binder's sheets survive). Visual only:
    /// nothing here is simulated or saved (rule 5).</para>
    /// </summary>
    public static class EmitterSourceGains
    {
        /// <summary>The shader property holding the gains of sources 0..3 (none, kitchen, parlour, upper).</summary>
        public const string LowProperty = "_EmitSourceGainLo";

        /// <summary>The shader property holding the gains of sources 4..7 (hall, porch, two unused).</summary>
        public const string HighProperty = "_EmitSourceGainHi";

        /// <summary>Set to 1 on a building that keeps hours of its own: its windows keep the one shared dusk ramp
        /// and do not take a staggered turn of their own (the village's dusk stagger, LightMath in Art). Written by
        /// <see cref="Apply"/>, because only such a building writes gains at all.</summary>
        public const string OwnHoursProperty = "_EmitOwnHours";

        /// <summary>The emitter byte's sources, as the village rigs bake them.</summary>
        public const int None = 0, Kitchen = 1, Parlour = 2, Upper = 3, Hall = 4, Porch = 5;

        /// <summary>The highest source the byte can carry (three bits).</summary>
        public const int Max = 7;

        private static readonly int LowId = Shader.PropertyToID(LowProperty);
        private static readonly int HighId = Shader.PropertyToID(HighProperty);
        private static readonly int OwnHoursId = Shader.PropertyToID(OwnHoursProperty);

        /// <summary>The gains for a building whose ground-floor rooms (kitchen, parlour, hall, porch) are lit
        /// at <paramref name="ground"/> and whose upper storey is lit at <paramref name="upper"/>, each 0..1.
        /// Pure, so a test reads it without a renderer.</summary>
        public static void ForStoreys(float ground, float upper, out Vector4 low, out Vector4 high)
        {
            float g = Mathf.Clamp01(ground), u = Mathf.Clamp01(upper);
            low = new Vector4(g, g, g, u);   // none (never a glowing texel), kitchen, parlour, upper
            high = new Vector4(g, g, g, g);  // hall, porch, and the two unused sources with the ground floor
        }

        /// <summary>The gain the shader gives a texel of <paramref name="source"/>: the twin of the HLSL's
        /// selection. A source outside 0..7 is clamped into it.</summary>
        public static float GainOf(int source, Vector4 low, Vector4 high)
        {
            int s = Mathf.Clamp(source, None, Max);
            return s < 4 ? low[s] : high[s - 4];
        }

        /// <summary>Writes the gains onto <paramref name="renderer"/>'s property block, keeping every other
        /// override on it (the sprite, the light sheets). <paramref name="block"/> is the caller's, reused.</summary>
        public static void Apply(Renderer renderer, MaterialPropertyBlock block, Vector4 low, Vector4 high)
        {
            if (renderer == null || block == null) return;
            renderer.GetPropertyBlock(block);
            block.SetVector(LowId, low);
            block.SetVector(HighId, high);
            block.SetFloat(OwnHoursId, 1f);   // its hours are its own: no staggered dusk turn on top of them
            renderer.SetPropertyBlock(block);
        }

        /// <summary>The gains <paramref name="renderer"/> will hand the shader; (1, 1, 1, 1) each when none
        /// were written, which is what the shader then uses.</summary>
        public static void Read(Renderer renderer, out Vector4 low, out Vector4 high)
        {
            low = high = Vector4.one;
            if (renderer == null || !renderer.HasPropertyBlock()) return;
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            if (block.HasVector(LowId)) low = block.GetVector(LowId);
            if (block.HasVector(HighId)) high = block.GetVector(HighId);
        }
    }
}
