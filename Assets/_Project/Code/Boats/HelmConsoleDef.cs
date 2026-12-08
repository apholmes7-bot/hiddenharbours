using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// Data definition for a hull's HELM CONSOLE — the diegetic dashboard rig it carries and the
    /// equipment slots the player can upgrade. Content is data, not code (ADR 0003): a boat earns a
    /// console by pointing its <see cref="BoatHullDef.Helm"/> at one of these assets, never by a new class.
    /// Create via Assets &gt; Create &gt; Hidden Harbours &gt; Helm Console, save in Data/Boats/Helms.
    ///
    /// <para>Mirrors the existing <c>BoatVisualDef</c> / <c>DeckContainerDef</c> pointer pattern on
    /// <see cref="BoatHullDef"/>. Unlike <c>BoatVisualDef</c> (which carries a finite baked compass
    /// <c>Sprite[]</c>), this def carries NO baked art — it only NAMES the runtime renderer
    /// (<see cref="ConsoleRigKind"/>), because helm instruments are continuous-state and how they render is
    /// the open question of ADR 0025. The equipment fields are pure data the sim and UI read.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Helm Console", fileName = "HelmConsole")]
    public class HelmConsoleDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, type.snake_case (e.g. helm.console_skiff). Append-only & stable (rule 2).")]
        public string Id = "helm.console";

        [Header("Renderer")]
        [Tooltip("Which helm rig draws this dash (Console/Sport/Novi/Cape). Names the renderer only — " +
                 "carries no baked art (ADR 0025).")]
        public ConsoleRigKind Rig = ConsoleRigKind.Console;

        [Tooltip("The binnacle lever's housing finish on this console (LeverRig.SPECS): graphite = the " +
                 "matte centre-console housing, chrome = polished stainless (sport/novi/cape). Data, " +
                 "not code — the S1 lever overlay draws whichever this console says.")]
        public HelmLeverFinish Lever = HelmLeverFinish.Graphite;

        [Tooltip("The steering wheel's rim finish on this console (WheelRig.RIMS, S2a): rubber = the " +
                 "stock moulded rim with graphite knobs (centre-console), steel = the polished " +
                 "stainless destroyer wheel (sport), teak = turned teak. Data, not code.")]
        public HelmWheelRim Wheel = HelmWheelRim.Rubber;

        [Header("Default fit — what this hull ships with")]
        [Tooltip("The sounder fitted out of the box (Depth = the basic read; None = bare brow).")]
        public SounderKind DefaultSounder = SounderKind.Depth;
        [Tooltip("The compass fitted out of the box (usually None until the player buys one).")]
        public CompassMount DefaultCompass = CompassMount.None;
        public bool DefaultRadar = false;
        public bool DefaultGps = false;
        [Tooltip("The wind instrument fitted out of the box (None = no wind read at this helm). " +
                 "Capped by MaxWind below.")]
        public WindInstrumentGrade DefaultWind = WindInstrumentGrade.None;
        [Tooltip("A Loran-C receiver fitted out of the box (usually off until the player buys one). " +
                 "Ignored unless SupportsLoran is on.")]
        public bool DefaultLoran = false;

        [Header("Slot capabilities — what this helm CAN be upgraded to")]
        [Tooltip("This helm's brow can take the colour fish-finder upgrade (else depth sounder only).")]
        public bool SupportsFishFinder = true;
        [Tooltip("This helm can mount a bracket DOME compass on the crown.")]
        public bool SupportsDomeCompass = true;
        [Tooltip("This helm can sink a FLUSH Ritchie compass into the dash (Novi & Cape only, per the rig set).")]
        public bool SupportsFlushCompass = false;
        [Tooltip("This helm has a RADAR brow slot (Novi & Cape). Placeholder MFD until the radar rig ships.")]
        public bool SupportsRadar = false;
        [Tooltip("This helm has a GPS brow slot (Novi & Cape). Placeholder until the gps rig ships.")]
        public bool SupportsGps = false;
        [Tooltip("The BEST wind instrument this helm can take: None = no wind instrument fits here, " +
                 "Dial = the analog apparent-wind dial only, Display = the digital display with true wind.")]
        public WindInstrumentGrade MaxWind = WindInstrumentGrade.None;
        [Tooltip("This helm has room for a LORAN-C receiver (instrument.loran). Off by default: a " +
                 "console earns it in data. Drawing it is owed rig art; the read model is LoranReceiver.")]
        public bool SupportsLoran = false;

        [Header("Helm band")]
        [Tooltip("The band layout this helm draws: which pieces sit left and right of the wheel, and how " +
                 "wide. Empty = the shipped layout for this helm's rig (HelmBandLayoutDef.DefaultForRigs).")]
        public HelmBandLayoutDef BandLayout;

        /// <summary>Can this helm mount the given compass form? (None is always allowed.)</summary>
        public bool SupportsCompassMount(CompassMount mount)
            => mount == CompassMount.None
            || (mount == CompassMount.Dome  && SupportsDomeCompass)
            || (mount == CompassMount.Flush && SupportsFlushCompass);
    }
}
