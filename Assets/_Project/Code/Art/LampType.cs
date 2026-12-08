namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>What kind of lamp a light is</b>, and so what colour it burns (owner, 2026-12-05: "i want the cool neon
    /// colours, and more colours to our nighttime lighting"). The colour of each kind lives in
    /// <see cref="LampPalette"/>, never here. A real town mixes them: mostly sodium on old streets, metal halide where
    /// work goes on at night, LED only where something is new.
    ///
    /// <para><b>Append-only.</b> The numbers are serialized into assets and records; never renumber, only add.
    /// <see cref="Unset"/> is zero so every light that names no type keeps exactly the look it had.</para>
    /// </summary>
    public enum LampType
    {
        /// <summary>No type named: the light keeps whatever its preset or scene gave it.</summary>
        Unset = 0,
        /// <summary>High-pressure sodium street lamp: orange.</summary>
        HighPressureSodium = 1,
        /// <summary>Metal halide work or yard light: bright blue-white.</summary>
        MetalHalide = 2,
        /// <summary>LED fitting: clean neutral to cool white. Only where something is new.</summary>
        Led = 3,
        /// <summary>Fluorescent tube: green-white (wash houses, sheds, a plant floor).</summary>
        Fluorescent = 4,
        /// <summary>Incandescent porch or shop lamp: warm.</summary>
        Incandescent = 5,
        /// <summary>Neon tube: its own colour, from the sign's record (the palette holds a default only).</summary>
        Neon = 6,
        /// <summary>Navigation or marker light: red, green or white, from the record (the palette's is red).</summary>
        Navigation = 7,
    }
}
