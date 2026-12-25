namespace HiddenHarbours.Core
{
    /// <summary>
    /// The active hull's <b>instrument GLASS</b> seam (ADR 0025 S2): what is actually fitted in this
    /// boat's helm right now, what those instruments read from the live sim, and the player's per-hull
    /// display preferences. The sibling of <see cref="IHelmControl"/>, which stays what S1 made it —
    /// the piloting CONTROL (drive/steer + intents).
    ///
    /// <para><b>Why a second seam and not more members on <see cref="IHelmControl"/>.</b> S3–S5 add a
    /// fish finder, a radar and a chartplotter to this same dash. Piling every instrument's read onto
    /// the piloting interface would grow it into a god-interface that every consumer of the throttle
    /// has to see. Split at the honest joint: one seam moves the boat, one seam reports the glass. Both
    /// are produced by the same Boats-lane relay and both are read through
    /// <see cref="GameServices"/> — the UI assembly references only Core (rule 4).</para>
    ///
    /// <para><b>Recompute, never store.</b> <see cref="Fit"/> is
    /// <c>BoatEquipment.EffectiveFit</c> resolved fresh from the hull's console + the owned-per-hull
    /// set; <see cref="TryReadDepth"/> is <see cref="DepthSounder.DisplayDepth"/> over the one shared
    /// height map. Neither is ever serialized (rule 5). Only the OWNERSHIP and the
    /// <see cref="SounderPrefs"/> are save state.</para>
    ///
    /// <para><b>Pull, not push; optional and scene-scoped</b> — sampled on demand like
    /// <see cref="IActiveBoatService"/>/<see cref="IHelmControl"/>, self-registered by the Boats-lane
    /// producer, and null on foot / in EditMode. Consumers must null-check (ADR 0007).</para>
    /// FLAG lead-architect: new Core contract (the ADR 0025 S2 helm-instrument seam).
    /// </summary>
    public interface IHelmInstruments
    {
        /// <summary>Stable hull id the fitted instruments belong to (e.g. <c>"boat.skiff"</c>); empty
        /// when there is no piloted hull. Instruments are owned PER HULL, so this is the key every
        /// ownership and preference read is made against.</summary>
        string HullId { get; }

        /// <summary>Whose boat this is, by the owner's stable id (<c>owner.*</c>), or empty for the player's own and
        /// for a boat nobody is named for. A default interface member, so every existing implementation keeps
        /// its meaning.</summary>
        string OwnerId => "";

        /// <summary>The colour this hull wears now in one of her paint ramps (its lighter middle step), read from
        /// the paint she is drawn in, so a repainted boat answers with her new colour. False when nobody can
        /// say.</summary>
        bool TryReadHullPaint(int ramp, out UnityEngine.Color32 colour)
        {
            colour = default;
            return false;
        }

        /// <summary>
        /// The EFFECTIVE fit of this hull's helm right now — the console's authored default with the
        /// player's owned upgrades layered on, resolved fresh (never stored). <see cref="HelmFit.None"/>
        /// when there is no piloted hull or the hull has no console (the dory).
        /// </summary>
        HelmFit Fit { get; }

        /// <summary>
        /// The live water depth under the hull in metres (≥ 0, clamped at 0 aground). Returns
        /// <c>false</c> — and the instrument should show nothing rather than a stale or invented number
        /// — when there is no transducer read to be had: no piloted hull, no environment service, or no
        /// terrain height map registered for the region.
        ///
        /// <para>Implementations read on a THROTTLED tick (the tide moves in minutes, not frames —
        /// <c>DepthSounderSettings.ReadIntervalSec</c>, rule 7); callers may poll this every frame.</para>
        /// </summary>
        bool TryReadDepth(out float metres);

        /// <summary>
        /// WHERE those instruments are reading — the transducer's world position, which is the piloted
        /// hull's. Returns <c>false</c>, with <paramref name="worldPos"/> zeroed, when there is no piloted
        /// hull; a consumer must not read a stale position rather than showing nothing.
        ///
        /// <para><b>Why the glass needs a position at all (ADR 0025 S3).</b> The fish finder draws the
        /// schools in the water it is sitting over, and <see cref="IFishSchools.MarksAt"/> is a query at a
        /// point. Depth already comes from this seam <em>at</em> that point
        /// (<see cref="TryReadDepth"/>) — it simply never had to say where. Stating it once here is what
        /// keeps the UI a pure reader of Core: the finder never reaches into the Boats module for a
        /// transform (rule 4), and the sounding and the marks are guaranteed to be about the same patch of
        /// sea rather than two positions that could drift apart.</para>
        /// FLAG lead-architect: additive member on the ADR 0025 S2 helm-instrument seam.
        /// </summary>
        bool TryReadPosition(out UnityEngine.Vector2 worldPos);

        /// <summary>
        /// The wind as THIS hull's fitted wind instrument reports it: apparent wind (the boat's own
        /// velocity included) always, true wind only when the fitted grade measures it
        /// (<see cref="HelmWindReading.HasTrue"/>). Returns <c>false</c>, with
        /// <paramref name="reading"/> zeroed, when there is nothing to read: no piloted hull, no
        /// environment service, or no wind instrument in the fit
        /// (<see cref="WindInstrumentGrade.None"/>). A consumer then shows nothing.
        ///
        /// <para><b>One wind.</b> Implementations answer through <see cref="HelmWind.TryRead"/>, which
        /// is <see cref="SailDrive.ResolveWind"/> behind the grade gate, so the needle and the sails
        /// cannot disagree. Recomputed from the deterministic weather, never saved (rule 5).</para>
        ///
        /// <para>Implementations read on the same THROTTLED tick as <see cref="TryReadDepth"/>;
        /// callers may poll this every frame. A <i>default interface method</i> answering "nothing
        /// fitted" (the <see cref="IEnvironmentService.SeaState01At"/> precedent), so every existing
        /// implementation keeps compiling and keeps its meaning.</para>
        /// FLAG lead-architect: additive member on the ADR 0025 S2 helm-instrument seam.
        /// </summary>
        bool TryReadWind(out HelmWindReading reading)
        {
            reading = default;
            return false;
        }

        /// <summary>
        /// How full THIS hull's fuel tank is, 0 (empty) to 1 (brim-full): what the dash's fuel gauge
        /// draws. Returns <c>false</c>, with <paramref name="fraction01"/> zeroed, when there is no
        /// sender to read: no piloted hull, or a hull that carries no tank (the rowed dory). A consumer
        /// then shows an unread gauge, never an invented level.
        ///
        /// <para><b>One tank.</b> Implementations answer from the hull's own tank state, the same
        /// litres the burn drains and the pump fills (<see cref="IFuelVessel"/>), so the needle and the
        /// engine cannot disagree. The level itself is save state the tank owns; this read stores
        /// nothing.</para>
        ///
        /// <para>A cheap read; callers may poll it every frame. A <i>default interface method</i>
        /// answering "no sender" (the <see cref="TryReadWind"/> precedent), so every existing
        /// implementation keeps compiling and keeps its meaning.</para>
        /// FLAG lead-architect: additive member on the ADR 0025 S2 helm-instrument seam.
        /// </summary>
        bool TryReadFuel(out float fraction01)
        {
            fraction01 = 0f;
            return false;
        }

        /// <summary>This hull's persisted sounder preferences (set-point, armed, units, night). Falls
        /// back to <see cref="SounderPrefs.FromDefaults"/> for a hull that has never been touched.</summary>
        SounderPrefs SounderPrefs { get; }

        /// <summary>Write this hull's sounder preferences back (a button press on the glass). Persists
        /// through the save service when one is wired; a no-op with no hull.</summary>
        void SetSounderPrefs(in SounderPrefs prefs);
    }
}
