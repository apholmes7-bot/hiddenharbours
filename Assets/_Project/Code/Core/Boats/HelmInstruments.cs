namespace HiddenHarbours.Core
{
    /// <summary>
    /// Which sounder is fitted in a helm's brow — the diegetic depth read. A boat carries the plain
    /// depth sounder OR the colour fish-finder, never both (they share one flush-mount cutout —
    /// <c>docs/art/rigs/ui/fish-finder/README.md</c>), or none at all on a bare helm. Maps to the
    /// rig <c>finder</c> signal (<c>depth</c>|<c>fish</c>).
    /// </summary>
    public enum SounderKind
    {
        None  = 0,   // no sounder fitted (blank brow)
        Depth = 1,   // DepthRig — flush-mount depth + shallow alarm (the basic instrument)
        Fish  = 2,   // FishRig — colour sonar upgrade (same cutout)
    }

    /// <summary>
    /// Which compass unit is fitted — maps to the rig <c>compass</c> signal. Dome sits on the crown
    /// (and slides the sounder aside); flush sinks into the dash (Novi &amp; Cape only). None = no compass.
    /// </summary>
    public enum CompassMount
    {
        None  = 0,
        Dome  = 1,
        Flush = 2,
    }

    /// <summary>
    /// Which wind instrument is fitted at the helm, in tier order (a higher value does everything a lower
    /// one does, so grades compare with <c>&gt;=</c>). The grade decides WHAT the instrument may report,
    /// not how it is drawn: <see cref="HelmWind.TryRead"/> is the one gate.
    /// </summary>
    public enum WindInstrumentGrade
    {
        None    = 0,   // no wind instrument: the helm reads no wind at all
        Dial    = 1,   // analog wind dial: APPARENT angle and speed only (instrument.wind_dial)
        Display = 2,   // digital wind display: apparent AND true wind (instrument.wind_display)
    }

    /// <summary>
    /// Which helm rig draws a hull's dash. Names the runtime RENDERER (the art director's
    /// <c>ConsoleRig</c>/<c>SportRig</c>/<c>NoviRig</c>/<c>CapeRig</c>) — it carries no baked art, because
    /// these instruments are continuous-state (how they render is ADR 0025). <see cref="None"/> = the hull
    /// has no console dash (the bare/rowed dory).
    /// </summary>
    public enum ConsoleRigKind
    {
        None    = 0,
        Console = 1,   // ConsoleRig — centre-console skiff
        Sport   = 2,   // SportRig   — polished sport skiff
        Novi    = 3,   // NoviRig    — modern downeast pilothouse (radar + gps brow slots)
        Cape    = 4,   // CapeRig    — 1982 wheelhouse
    }

    /// <summary>
    /// The EFFECTIVE equipment fit of a boat's helm right now — its console renderer plus which
    /// instruments are actually fitted (the hull's default fit with the player's owned upgrades layered
    /// on). Produced by <c>HiddenHarbours.Boats.BoatEquipment.EffectiveFit</c>; a pure value of Core enums
    /// (plus a reference to the helm's Core band layout Def) so any module (Boats to drive the sim, UI to draw the dash) can read it without a cross-module
    /// reference (rule 4). This is derived/recomputed data, not save state.
    /// </summary>
    public readonly struct HelmFit
    {
        public readonly ConsoleRigKind Rig;
        public readonly SounderKind Sounder;
        public readonly CompassMount Compass;
        public readonly bool Radar;
        public readonly bool Gps;

        /// <summary>The wind instrument fitted (helm instruments plan, slice 3).
        /// <see cref="WindInstrumentGrade.None"/> on every fit built without one.</summary>
        public readonly WindInstrumentGrade Wind;

        /// <summary>A fit with no wind instrument: the shape every caller had before the wind grade
        /// existed, kept so none of them changes meaning.</summary>
        public HelmFit(ConsoleRigKind rig, SounderKind sounder, CompassMount compass, bool radar, bool gps)
            : this(rig, sounder, compass, radar, gps, WindInstrumentGrade.None)
        {
        }

        public HelmFit(ConsoleRigKind rig, SounderKind sounder, CompassMount compass, bool radar, bool gps,
                       WindInstrumentGrade wind)
            : this(rig, sounder, compass, radar, gps, wind, false)
        {
        }

        /// <summary>The full fit, Loran included. The shorter shapes above leave the Loran off, so no
        /// caller written before it changes meaning.</summary>
        public HelmFit(ConsoleRigKind rig, SounderKind sounder, CompassMount compass, bool radar, bool gps,
                       WindInstrumentGrade wind, bool loran)
            : this(rig, sounder, compass, radar, gps, wind, loran, null)
        {
        }

        /// <summary>The full fit with the helm's band layout. The shorter shapes above name none, so the
        /// band falls back to the shipped layout for the rig (<see cref="HelmBandLayoutDef.ShippedFor"/>)
        /// and no caller written before the layout existed changes meaning.</summary>
        public HelmFit(ConsoleRigKind rig, SounderKind sounder, CompassMount compass, bool radar, bool gps,
                       WindInstrumentGrade wind, bool loran, HelmBandLayoutDef bandLayout)
        {
            Rig = rig; Sounder = sounder; Compass = compass; Radar = radar; Gps = gps; Wind = wind; Loran = loran;
            BandLayout = bandLayout;
        }

        /// <summary>The helm band's layout this console names (<c>HelmConsoleDef.BandLayout</c>), or null
        /// for the rig's shipped layout. A reference to authored data, carried so the UI can draw the
        /// band without reaching into the Boats module (rule 4); never saved.</summary>
        public readonly HelmBandLayoutDef BandLayout;

        /// <summary>This fit drawn with another band layout: a hull's own dash lays out the same instruments
        /// in its own places.</summary>
        public HelmFit WithBandLayout(HelmBandLayoutDef layout)
            => new HelmFit(Rig, Sounder, Compass, Radar, Gps, Wind, Loran, layout);

        /// <summary>A Loran-C receiver is fitted (instrument.loran): two time differences and the
        /// numbers it remembers, read through <see cref="LoranReceiver"/>. False on every fit built
        /// without one.</summary>
        public readonly bool Loran;

        /// <summary>A hull with no console at all (the dory): no renderer, nothing fitted.</summary>
        public static HelmFit None => new HelmFit(ConsoleRigKind.None, SounderKind.None, CompassMount.None, false, false);

        /// <summary>True if this hull shows a helm console dash at all.</summary>
        public bool HasConsole => Rig != ConsoleRigKind.None;
    }
}
