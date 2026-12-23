using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>How uneven one renderer's emitter glow is</b>, set on that renderer alone. The lit-sprite shader shapes
    /// every emitter texel as house-window glass (the glass look, published once as globals by Art's GlassLook):
    /// a gradient in flat bands, plus a per-texel unevenness that reads as the grain of a lit pane through
    /// curtains. An open doorway is not a pane: its glow must be flat bands of warm colour. This overrides the
    /// unevenness (the y of <see cref="Property"/>) on one renderer's property block, keeping the other parts of the
    /// published look, so every window keeps its look and only that renderer changes.
    ///
    /// <para><b>Why Core.</b> A feature module (a door) may not reference Art (rule 4); this names the property
    /// once and writes it the safe way (get first, then set, so the light binder's sheets and the emitter gains
    /// survive). Visual only: nothing simulated or saved (rule 5).</para>
    /// </summary>
    public static class GlowUnevenness
    {
        /// <summary>The glass look's third vector: (across falloff, unevenness, tint variation, unused).</summary>
        public const string Property = "_HHWindowGlassC";

        private static readonly int Id = Shader.PropertyToID(Property);

        /// <summary>Give <paramref name="renderer"/>'s glow <paramref name="unevenness"/> (0 = flat bands), the rest
        /// of the look as published.</summary>
        public static void Apply(Renderer renderer, MaterialPropertyBlock block, float unevenness)
        {
            if (renderer == null || block == null) return;
            Vector4 look = Shader.GetGlobalVector(Id);
            renderer.GetPropertyBlock(block);
            block.SetVector(Id, new Vector4(look.x, Mathf.Max(0f, unevenness), look.z, look.w));
            renderer.SetPropertyBlock(block);
        }

        /// <summary>The unevenness <paramref name="renderer"/> will draw with: its own when one was written, else
        /// the published look's.</summary>
        public static float Read(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            if (renderer != null) renderer.GetPropertyBlock(block);
            return renderer != null && block.HasVector(Id) ? block.GetVector(Id).y : Shader.GetGlobalVector(Id).y;
        }
    }
}
