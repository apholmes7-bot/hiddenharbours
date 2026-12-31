using UnityEngine;
using UnityEngine.InputSystem;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The BOAT SPOTLIGHT (ADR 0016) — the first concrete additive light: a warm CONE beam thrown forward off
    /// the bow onto the dark water, so the night becomes a thing you navigate BY YOUR LIGHT (the owner's M2/M3
    /// night-lighting vision, P1 "The Sea Has Moods" / P5 "Cozy but with Teeth"). Drop it on a boat and it
    /// configures + carries a <see cref="SceneLight"/> cone, anchored at/near the bow and oriented along the
    /// boat's HEADING, that follows and rotates with the hull and auto-gates to night (the gate is in the
    /// shader — see ADR 0016 / <see cref="LightMath"/>).
    ///
    /// <para><b>Reads the boat through Transform only (rule 4).</b> This component lives in the Art lane, which
    /// must NOT reference the Boats module. It is attached to the boat GameObject, so the boat's HEADING is
    /// simply its own <c>transform.up</c> (the bow, the same convention <see cref="BoatController"/> and the
    /// wake use) and the bow ANCHOR is a local offset forward along it — no cross-module reference at all. The
    /// optional "dim/off when not making way" gate measures the carrier's OWN speed frame-to-frame (so it works
    /// on the player boat AND NPC boats), again with zero coupling to Boats. (When a Core boat-kinematics seam
    /// is wired into the active boat, this can opt into it; today the transform-speed read is sufficient and
    /// dependency-free.)</para>
    ///
    /// <para><b>It is a SWITCH, and it starts OFF.</b> The owner's call: "spotlight should be a toggle button…
    /// the rowboat should not have one currently". Press <see cref="ToggleKey"/> (L, serialized) at the helm and
    /// the beam lights; press it again and it goes out. Deliberately NOT a per-hull data field — a button means
    /// ANY boat can light up when the player wants one, which is what was asked for. (It used to be
    /// unconditional: the builder bolted a spotlight onto the ONE persistent player boat at build time, and
    /// because the dev boat picker re-skins that same boat IN PLACE the component survived every swap — so every
    /// hull, the rowboat included, inherited a searchlight nobody asked for. Nothing about HOW the beam works
    /// changed; only WHEN it is on.)</para>
    ///
    /// <para><b>Composition, not duplication.</b> All the drawing/pooling/night-gating lives in
    /// <see cref="SceneLight"/>; this just owns one and pushes the boat-spotlight feel (warm, soft, forward) +
    /// the bow anchor + the way-gate. Mirrors the drop-on pattern (<see cref="SpriteShadow"/>). Visual-only:
    /// drives no sim, saves nothing (rule 5). Pooled, no per-frame alloc (rule 7).</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoatSpotlight : MonoBehaviour, IWaterLightEmitter,
                                        HiddenHarbours.Core.IVesselWayListener
    {
        [Header("The switch (the owner asked for a BUTTON, not a per-hull field)")]
        [Tooltip("Is the beam lit when the boat wakes? OFF by default — the owner's call: a spotlight is " +
                 "something you REACH FOR, not something that is simply on. (It used to be unconditional: the " +
                 "builder bolted one to the single persistent player boat, and because the boat picker re-skins " +
                 "that same boat IN PLACE, every hull inherited it — which is why the ROWBOAT had a searchlight.)")]
        [SerializeField] private bool _startOn = false;

        [Tooltip("The key that toggles the beam on/off. L for Light. AUDITED free of every other binding in the " +
                 "project: WASD/arrows helm, Space brace/haul, E interact, Q mooring, Enter/Esc (the UI map " +
                 "of HiddenHarbours.inputactions), F next-hull, G grant, H haul, T trap-drop/rotation-mode, " +
                 "Y auto-yaw, Esc close. Declared as Helm/Searchlight in HiddenHarbours.inputactions (ADR " +
                 "0043; the read moves there in the input lane's PR 1). Serialized so the owner can rebind " +
                 "it without touching code.")]
        [SerializeField] private Key _toggleKey = Key.L;

        [Tooltip("Let the toggle key work at all. Off = the beam is driven only through code/the Inspector " +
                 "(SetBeam). Note this is no longer what keeps an NPC's beam from answering the player's " +
                 "key — Core's helm slot is (see PlayerSwitchesThisBeam); this is just the master wire.")]
        [SerializeField] private bool _keyTogglesBeam = true;

        [Tooltip("Set by the hull-presentation service on a beam it minted from a HullMeshDef's Lamps. " +
                 "A def-minted beam belongs to the hull: she follows the rule of the road while nobody " +
                 "is aboard her (lit under way, out at her berth). A beam the builder bolted on belongs " +
                 "to the player and is switch-only, forever.")]
        [SerializeField] private bool _mintedFromDef = false;

        [Header("Bow anchor")]
        [Tooltip("How far FORWARD of the boat origin (along the bow / transform.up, metres) the spotlight sits — " +
                 "push it out to the bow so the beam starts at the front of the hull.")]
        [SerializeField] private float _bowOffset = 0.6f;

        [Tooltip("Sideways offset of the lamp from the centreline (metres, positive = starboard). Usually 0 for " +
                 "a single bow light.")]
        [SerializeField] private float _sideOffset = 0f;

        [Tooltip("How high the lamp sits ABOVE THE WATER (metres). This is the angle lever behind the beam's " +
                 "wave relief: a HIGH lamp shines nearly straight down and flattens the sea toward a disc, a LOW " +
                 "one rakes it so crests catch the light and troughs fall into shadow. It is the whole difference " +
                 "between a lamp and the sun (a direction at infinity), and it is what makes the owner's 'unless " +
                 "the proper light angle exposes them' fall out of the maths instead of being a special case. " +
                 "Default 2.5 m = a searchlight on a wheelhouse roof. 0 disables the relief (the flat ADR 0016 " +
                 "cone). Tune here, or the response curve on Water.mat (rule 6).")]
        [Min(0f)] [SerializeField] private float _lampHeightMeters = 2.5f;

        [Header("Beam feel (warm soft forward spotlight by default — all tunable, rule 6)")]
        [Tooltip("Beam colour. A warm low-amber reads as a ship's spotlight cutting the cold North-Atlantic dark.")]
        [ColorUsage(true, true)] [SerializeField] private Color _color = new Color(1f, 0.88f, 0.62f, 1f);

        [Tooltip("Beam brightness (master intensity, before the night-gate + flicker).")]
        [Min(0f)] [SerializeField] private float _intensity = 1.5f;

        /// <summary>
        /// The shipped throw, in metres. Named because it is not only a look: it is what decides which
        /// hulls in the fleet are given a searchlight at all. A beam mounted on the bridge of a sixty-
        /// metre packet, thirty metres abaft her stem, would end on her own foredeck — so
        /// <c>BoatLampAnchorProbe</c> measures the reach against each hull's stem and declines to
        /// declare a mount she cannot use. Retune here and the verdict moves with it.
        /// </summary>
        public const float DefaultRangeMetres = 9f;

        [Tooltip("How far the beam throws ahead of the bow (metres).")]
        [Min(0.5f)] [SerializeField] private float _range = DefaultRangeMetres;

        /// <summary>
        /// <b>The shipped fraction of Range the additive quad throws</b> — 0.3, so a 9 m beam wears a
        /// 2.7 m bloom at the lamp and the water's own relief term carries the rest of the throw.
        ///
        /// <para><b>⭐ It shipped at 1, and the owner ruled on what 1 looks like</b> (2026-09-04, the
        /// St Peters arrival at 06:13): <i>"spotlight doesnt read on water or enviroement its just a flat
        /// white"</i>. That is a literal description of the mechanism. #691 built the honest illumination —
        /// the water shader lights each pixel by N·L against the wave field's own normal, so crests catch
        /// the beam and troughs fall into shadow — and then the full-length quad lays a flat amber cone
        /// over the top of it, adding the same light again with no relief in it. The brighter, flatter
        /// layer wins, and the sea under the beam goes featureless.</para>
        ///
        /// <para>The dial has existed since #691 and has always named this number in its own tooltip; what
        /// it lacked was the owner's eye on a plate, which it now has. Nothing else about the beam moves:
        /// the WATER range is still the full <see cref="DefaultRangeMetres"/>, and the four relief dials on
        /// <c>Water.mat</c> ship exactly as they are.</para>
        ///
        /// <para><b>⚠ A scene that already serialized this keeps its own value.</b>
        /// <c>StPeters.unity</c> carries <c>_quadGlowScale: 1</c> on the arrival cape's spotlight, and a C#
        /// default cannot reach a serialized field — the owner's next St Peters Build is what lands 0.3
        /// there. Said out loud because the alternative is a PR that claims a fix the running game does
        /// not have.</para>
        /// </summary>
        public const float DefaultQuadGlowScale = 0.3f;

        [Tooltip("How far the beam's additive QUAD throws, as a fraction of Range. The quad is what lights " +
                 "LAND; the WATER is lit from inside the water shader, which keeps the full Range regardless " +
                 "of this. Since #686 raised the additive lights above the sea, a full-length quad also lays " +
                 "its flat amber cone OVER the water the shader is already lighting with wave relief -- two " +
                 "illuminations stacked, and the flat one washes the relief out. THE OWNER RULED ON THAT " +
                 "PICTURE (2026-09-04): 'spotlight doesnt read on water or enviroement its just a flat " +
                 "white'. So the shipped default is now 0.3 -- the quad pulled back to a source GLOW at the " +
                 "lamp, with the water channel carrying the throw: one illumination, on the surface that " +
                 "owns it. 1 = the look he refused (the quad throws the full Range). NOTE: the quad cannot " +
                 "tell water from land -- it has neither the seabed height map nor the water level -- so " +
                 "this shortens the beam over LAND too, and until a lamp lights the ground the land under " +
                 "the beam is darker for it. That is the trade.")]
        [Range(0.05f, 1f)] [SerializeField] private float _quadGlowScale = DefaultQuadGlowScale;

        [Tooltip("Cone HALF-angle (degrees): a tight searchlight (~15) to a broad floodlight (~50).")]
        [Range(0f, 90f)] [SerializeField] private float _coneHalfAngle = 26f;

        [Tooltip("Angular edge softness of the beam (0 = hard-edged cone, 1 = very soft-edged).")]
        [Range(0f, 1f)] [SerializeField] private float _angularSoftness = 0.45f;

        [Tooltip("Radial edge softness (how gently the beam fades to its far/round edge). Higher keeps the lit " +
                 "core from clipping to a hard disc — a searchlight pool that feathers out, not a stamped circle.")]
        [Range(0f, 1f)] [SerializeField] private float _edgeSoftness = 0.7f;

        [Tooltip("Subtle deterministic flicker (a lamp's living wobble). 0 = rock-steady searchlight.")]
        [Range(0f, 1f)] [SerializeField] private float _flickerAmount = 0f;

        [Header("Behaviour")]
        [Tooltip("Dim the beam toward off when the boat is barely moving (moored / aground / drifting), so the " +
                 "spotlight reads as a working searchlight while under way. Off = always on (at night).")]
        [SerializeField] private bool _dimWhenStationary = true;

        [Tooltip("Speed (m/s) at/above which the beam is at FULL brightness. Below it the beam dims toward off " +
                 "(linearly to zero at standstill). Ignored when 'Dim When Stationary' is off.")]
        [Min(0.01f)] [SerializeField] private float _fullBrightnessSpeed = 1.2f;

        [Tooltip("The least the beam dims to when stationary (0 = fully off when stopped, 1 = no dimming). A " +
                 "small floor keeps a faint glow at the bow even moored.")]
        [Range(0f, 1f)] [SerializeField] private float _stationaryFloor = 0.15f;

        [Header("Light the WATER from within the water shader (ADR 0016)")]
        [Tooltip("Also light the WATER (not just land). The additive QUAD lights land, but the URP 2D renderer " +
                 "draws the custom-shader water OVER the quad regardless of sorting order — so the water gets lit " +
                 "FROM WITHIN its own shader instead: this publishes the beam as GLOBAL shader uniforms " +
                 "(_BoatLight*) and the water fragment adds the cone to its own colour (no sorting dependency, " +
                 "composes with reflections/foam/palette). Off = the water term is disabled (intensity 0).")]
        [SerializeField] private bool _lightWater = true;

        [Tooltip("Water-side strength multiplier on the published beam intensity, so the owner can balance how " +
                 "strongly the beam reads on WATER vs LAND independently (land = the quad; water = this term). " +
                 "1 = the same intensity as land; higher = a stronger raking pool of light on the dark sea. " +
                 "Default 0.8 = a SEARCHLIGHT that reveals the waves, not a floodlamp that washes them flat — the " +
                 "water shader now MULTIPLY-brightens the sea's own colour by the cone weight (owner tunes the " +
                 "reveal strength/warmth via _BoatLightBrighten/_BoatLightTintAmount on Water.mat).")]
        [Min(0f)] [SerializeField] private float _waterStrength = 0.8f;

        [Tooltip("Frame DARKNESS (0 = bright noon .. 1 = pitch black) at/below which the WATER term is fully OFF " +
                 "(so the beam can't wash daylight water out). Mirrors SceneLight's night-gate; the water reads " +
                 "the same published day/night tint as the land quad does.")]
        [Range(0f, 1f)] [SerializeField] private float _gateThreshold = 0.12f;

        [Tooltip("Width of the WATER term's night-gate fade-in band above the threshold (small = a hard switch " +
                 "at dusk; wide = a slow ramp through twilight).")]
        [Range(0f, 1f)] [SerializeField] private float _gateSoftness = 0.35f;

        [Tooltip("What the WATER term shows when the day/night cycle ISN'T running (EditMode / a bare art scene / " +
                 "the demo before Play): 1 = fully show (so the beam reads for tuning), 0 = hidden. Mirrors how " +
                 "the water shader's other layers treat an unset day/night tint.")]
        [Range(0f, 1f)] [SerializeField] private float _gateFallback = 1f;

        [Header("Bounce with the hull (the lamp rocks on the rolling deck; ADR 0018 B2 read)")]
        [Tooltip("Let the beam BOB and SWAY with the boat's wave rock, like a lamp mounted on a rolling deck. " +
                 "The spotlight sits on the steady physics ROOT (correct for AIMING — the cone follows the bow), " +
                 "so on its own it does NOT share the visual rock. On, it reads the hull's current bob + roll off " +
                 "the boat's VISUAL child and nudges the published beam. Off = the beam sits rock-steady on the " +
                 "root (exactly today's behaviour). Glass calm ⇒ zero rock ⇒ zero sway either way.")]
        [SerializeField] private bool _bounceWithHull = true;

        [Tooltip("How much of the hull's visual BOB (its screen-vertical wave lift, world units) the lamp shares " +
                 "— 1 = the lamp bobs exactly with the deck, less = a stiffer mount. 0 disables the bob share.")]
        [Range(0f, 2f)] [SerializeField] private float _bounceBobScale = 1f;

        [Tooltip("How far the cone SWAYS per degree of the hull's visual ROLL (degrees of beam sway per degree " +
                 "of deck roll). Keep SMALL — a mounted lamp leans a LITTLE with the deck, it doesn't slew. 0 " +
                 "disables the sway. E.g. 0.5 = the cone leans half a degree for each degree the deck rolls.")]
        [Range(0f, 2f)] [SerializeField] private float _bounceSwayDegreesPerRoll = 0.5f;

        [Tooltip("The boat's VISUAL child transform the wave rock is applied to (e.g. FishingBoatVisual). The " +
                 "bounce reads its live bob + roll. Auto-found by name at runtime if left null; leaving it null on " +
                 "a boat with no such child simply means no bounce (the beam sits steady on the root).")]
        [SerializeField] private Transform _hullVisual;

        [Tooltip("Name of the visual child to auto-find when Hull Visual is null (the builder names it " +
                 "'FishingBoatVisual'). Reads the rock WITHOUT referencing the Boats module (rule 4 — Art stays " +
                 "decoupled): the bob is the child's world-Y deviation from its rest pose, the roll its renderer's " +
                 "world z-tilt.")]
        [SerializeField] private string _hullVisualName = "FishingBoatVisual";

        // ---- the published GLOBAL shader uniforms (the water shader reads these; ADR 0016) ----------------
        // ONE boat "water light" is published as a handful of globals (like _SunDir / _DayNightTint already are),
        // and the water fragment adds the cone illumination to its own col.rgb.
        //
        // ⭐ THE SECOND LIGHT ARRIVED, and it is not a boat. The note here used to end "nothing here needs
        // rethinking when a second light arrives" — world-lighting PR 3's walker headlamp is that light, and
        // what needed rethinking was not the packing but WHO WRITES IT. The five property ids and the one
        // packing now live in DecorLampGlobals so a boat and a walker cannot pack the same lamp differently;
        // which of them writes is WalkerLights.OwnsDecorLight, at the call site in PublishWaterLight.

        // Whether ANY BoatSpotlight has published a live water-light this frame, so a disabled/destroyed light
        // zeroes the global out (no stuck beam over the water). Set when a spotlight publishes; the publisher
        // that wrote last "owns" the global (single-light model). On disable we publish zero intensity.
        private SceneLight _light;

        // This frame's water light, cached for WaterLightBridge to collect (it ASKS; we never write the array).
        // Refreshed on the same rate-limited tick that publishes the legacy singleton, so the two agree.
        private WaterLightState _waterLight;
        private Vector3 _lastPos;
        private float _smoothedSpeed;
        private float _publishTimer;

        // ---- bounce-with-the-hull read state (decoupled from Boats — Transform/SpriteRenderer only, rule 4) ----
        // The hull visual (auto-found by name), its child whose local z-rotation carries the wave ROLL, and the
        // REST local pose we measure the live BOB against. BoatWaveMotion lifts the visual by (bob+pitch) in WORLD
        // Y off a FIXED base local pose (the builder parents FishingBoatVisual at local (0,0,0)); so the current
        // bob is the visual's world-Y deviation from where its rest local pose maps under the (possibly yawed +
        // moving) root — computed against the root's live transform, so it stays correct as the boat sails/turns.
        // We snapshot the rest local pose the first time we see the visual; any one-frame rock baked in is a tiny
        // constant bias, dwarfed by _bounceBobScale (and the builder's base is exactly zero anyway).
        private Transform _hullVisualCached;
        private Transform _rollSource;                 // the child whose local z-rotation carries the wave roll
        private bool _restCaptured;
        private Vector3 _restLocalPos;                 // the visual's rest LOCAL position (bob measured vs this)

        // How often (Hz) the water-light globals are re-published. The beam is slow; the sim throttles to a few
        // Hz elsewhere too (rule 7). The POSE the LAND quad follows every frame in SceneLight; the water globals
        // need only track the boat at a few Hz — cheap, no per-frame alloc.
        private const float PublishHz = 20f;

        // expose for the editor menu / tests to read the configured light
        public SceneLight Light => _light;

        // How the hull this beam is bolted to is lying (Core's IVesselWay, on this same root). Resolved
        // on wake beside every other cached reference (_rollSource, _hullVisualCached) and cleared the
        // same way, so a hull re-skinned or re-parented while disabled is re-asked rather than
        // remembered.
        private HiddenHarbours.Core.IVesselWay _waySource;

        // The way she was lying when the regime last acted, so it acts on the EDGE. Seeded at wake from
        // the same answer that seeded the beam, which is why waking never moves a switch.
        private HiddenHarbours.Core.VesselWay _lastWay;

        /// <summary>
        /// How she is lying — <see cref="HiddenHarbours.Core.VesselWay.UnderWay"/> when nothing on this
        /// root answers, which is what every hull in the game did before the regime existed and is
        /// therefore what "no opinion" has to mean.
        /// </summary>
        private HiddenHarbours.Core.VesselWay Way() =>
            WaySourceAlive ? _waySource.Way : HiddenHarbours.Core.VesselWay.UnderWay;

        /// <summary>
        /// Is the thing that answers for her still there?
        ///
        /// <para><b>⚠️ AN INTERFACE REFERENCE DOES NOT GET UNITY'S FAKE-NULL OPERATOR, and this cost a
        /// live plate.</b> <c>_waySource</c> is typed <see cref="HiddenHarbours.Core.IVesselWay"/>, so
        /// <c>_waySource != null</c> is a plain C# reference comparison: a destroyed MonoBehaviour is
        /// still a perfectly good managed reference through an interface, and it keeps answering with
        /// whatever it last held. Measured at Nine Mile Creek — twenty-five hulls let go, every set of
        /// lamps flipped to under way (they re-resolve through <c>GetComponent</c>, which does honour
        /// the operator), and every searchlight stayed out, because each beam was still asking a
        /// component that no longer existed and being told "moored".</para>
        ///
        /// <para>So the question is put to the <c>UnityEngine.Object</c> side where there is one, and
        /// left as an ordinary null check where there is not — a way-source need not be a component.</para>
        /// </summary>
        private bool WaySourceAlive
        {
            get
            {
                if (_waySource == null) return false;
                if (_waySource is Object unityObject) return unityObject != null;
                return true;
            }
        }

        /// <summary>
        /// The push half of the seam. The Update loop already acts on the EDGE, so this only has to
        /// make sure the edge is not missed: a hull that is let go and made fast again between two of
        /// this component's frames would otherwise look like no change at all.
        ///
        /// <para>A beam the PLAYER is switching is left alone, exactly as in Update — she is aboard,
        /// and the lamp is hers.</para>
        /// </summary>
        public void OnVesselWayChanged(HiddenHarbours.Core.VesselWay way)
        {
            _lastWay = way;
            if (!_mintedFromDef || PlayerSwitchesThisBeam) return;
            SetBeam(way == HiddenHarbours.Core.VesselWay.UnderWay);
        }

        // The switch state. Seeded ONCE from _startOn (in Awake) and then owned by the player: a re-enable —
        // stepping back aboard, a region hop, the boat picker re-skinning the hull under you — must NOT relight
        // a beam the player deliberately switched off, nor douse one they switched on. Hence the latch: OnEnable
        // re-APPLIES the remembered state rather than re-seeding it.
        private bool _beamOn;
        private bool _beamLatched;

        /// <summary>
        /// Is the beam lit? The player's switch, not the night-gate: <c>true</c> means "the lamp is ON", and the
        /// shader still decides whether that reads (a lit beam is ~invisible at noon by design, ADR 0016).
        /// Off by default (<see cref="_startOn"/>). Drive it with <see cref="SetBeam"/>/<see cref="ToggleBeam"/>.
        /// </summary>
        public bool BeamOn => _beamOn;

        /// <summary>The key that flips the beam, for a HUD hint / a test that wants to press the real thing.</summary>
        public Key ToggleKey => _toggleKey;

        /// <summary>
        /// <b>Is this lamp wired to the switch at all?</b> The authoring flag — leave it on for any
        /// beam a person could ever reach, off for one that must be driven only from code.
        ///
        /// <para><b>⭐ It is no longer the whole answer, and that is PR 2's fix.</b> The key read used
        /// to be unconditional: every live <see cref="BoatSpotlight"/> in the scene sees the same
        /// keyboard, so a second beam aboard an NPC boat would flip HER searchlight every time the
        /// player reached for their own — and this flag was the blunt instrument that stopped it, at
        /// the price that a hull the PLAYER stepped aboard could never answer her either. The honest
        /// question was always "is this the boat the player is on", and Core's helm slot has known the
        /// answer since #642. This flag now means only what it says; ownership is asked separately,
        /// every frame, of <see cref="HiddenHarbours.Core.HelmSlot.IsPlayersBoat(GameObject)"/> — see
        /// <see cref="PlayerSwitchesThisBeam"/>.</para>
        /// </summary>
        public bool KeyTogglesBeam
        {
            get => _keyTogglesBeam;
            set => _keyTogglesBeam = value;
        }

        /// <summary>
        /// <b>Was this beam minted from a hull DEF</b> (the presentation service, off
        /// <c>HullMeshDef.Lamps</c>), rather than bolted on by the builder?
        ///
        /// <para><b>Two things hang off the distinction, and neither can be inferred any other way.</b>
        /// A def-minted beam belongs to the HULL: it goes with her when she is re-skinned away, and
        /// while nobody is aboard it follows the rule of the road rather than a switch — lit when she
        /// is under way, out when she is lying still. A builder-bolted beam belongs to the PLAYER:
        /// it is hers to switch, it survives every re-skin, and it must never light itself because she
        /// happened to walk up the wharf and stop being aboard.</para>
        ///
        /// <para>This used to be read off <see cref="KeyTogglesBeam"/> — "does it answer the key" as a
        /// proxy for "is it the player's" — which stopped being sound the moment a boarded hull was
        /// allowed to answer her too.</para>
        /// </summary>
        public bool MintedFromDef
        {
            get => _mintedFromDef;
            set => _mintedFromDef = value;
        }

        /// <summary>
        /// <b>Is the player standing on the boat this beam is bolted to?</b> — and therefore, is this
        /// the lamp her switch reaches.
        ///
        /// <para><b>Her BOAT, not her HELM, and the difference is the boat she starts the game in.</b>
        /// <c>IsPlayerHelm</c> carries <c>HasHelm</c>, which is the ENGINE question — and the dory is
        /// ROWED. Gating the switch on the helm would have looked right, passed a fixture written
        /// against a powered hull, and killed the L key on the one boat the player owns at the
        /// opening. A searchlight is a boat's TACKLE, like her anchor, so it takes the wider
        /// declaration: at the wheel or on her deck, it is hers.</para>
        /// </summary>
        public bool PlayerSwitchesThisBeam =>
            _keyTogglesBeam && HiddenHarbours.Core.GameServices.Helm.IsPlayersBoat(gameObject);

        /// <summary>
        /// Where the lamp is mounted, in the boat's own plane: x to starboard, y toward the bow, in
        /// metres from her origin. This is the point the cone is thrown FROM, on land and on water
        /// alike. Height above the keel is deliberately not part of it — the beam is aimed in the
        /// boat's plane, and a searchlight one metre higher lights the same patch of sea.
        /// </summary>
        public Vector2 MountOffsetMetres
        {
            get => new Vector2(_sideOffset, _bowOffset);
            set { _sideOffset = value.x; _bowOffset = value.y; }
        }

        // ---- the hull mount: where the lamp's LENS is, on the hull she is bolted to ------------------
        // The beam used to start at MountOffsetMetres on the ROOT's flat plane: the lamp's x and y with
        // its height dropped and the ¾ projection ignored, so on a mesh hull it began metres below and
        // ahead of the lamp (the wheelhouse front, or the waterline under the bow). A hull mount names
        // the lamp's full rig point; her lamps (BoatLamps) push its posed world point here every
        // LateUpdate, and the beam's quad starts at it. The WATER term keeps MountOffsetMetres: the sea
        // is lit from the point on her plane under the lamp, which is what that offset is.
        private bool _hullMounted;
        private Vector3 _hullMountRig;
        private bool _lensPosed;
        private Vector2 _lensLocal;

        /// <summary>Is this beam bolted to a hull fitting (its lens posed by the hull's lamps)?</summary>
        public bool HullMounted => _hullMounted;

        /// <summary>The fitting's lens in the hull's rig metres (+x starboard, +y bow, +z up).</summary>
        public Vector3 HullMountRigMetres => _hullMountRig;

        /// <summary>Bolt the beam to a hull's searchlight fitting: its lens at this rig point.</summary>
        public void MountOnHull(Vector3 rigMetres)
        {
            _hullMounted = true;
            _hullMountRig = rigMetres;
            _lensPosed = false;
            MountOffsetMetres = new Vector2(rigMetres.x, rigMetres.y);
        }

        /// <summary>Unbolt it (the hull she is on has no searchlight fitting): the beam goes back to its
        /// plane offset.</summary>
        public void UnmountFromHull()
        {
            _hullMounted = false;
            _lensPosed = false;
        }

        /// <summary>The lens's world point this frame, from the hull's posed child. Called by the hull's
        /// lamps after she is posed and before the light quads are.</summary>
        public void PoseLensAt(Vector3 lensWorld)
        {
            if (!_hullMounted) return;
            _lensLocal = LensOffsetInRoot(transform.worldToLocalMatrix, lensWorld);
            _lensPosed = true;
            if (_light != null) _light.OriginOffset = _lensLocal;
        }

        /// <summary>A world point restated as the root-plane offset the beam's quad starts from. Pure, so
        /// the fitting tests ask the same question the game does.</summary>
        public static Vector2 LensOffsetInRoot(Matrix4x4 rootWorldToLocal, Vector3 lensWorld)
        {
            Vector3 l = rootWorldToLocal.MultiplyPoint3x4(lensWorld);
            return new Vector2(l.x, l.y);
        }

        /// <summary>Where the beam's quad starts, in this root's plane: the posed lens when hull-mounted.</summary>
        private Vector2 QuadOrigin => _hullMounted && _lensPosed ? _lensLocal : new Vector2(_sideOffset, _bowOffset);

        /// <summary>
        /// Throw the light switch. Turning the beam OFF must leave NOTHING lit, and the beam reaches the frame by
        /// TWO independent mechanisms (ADR 0016), so both are shut down here: the additive <see cref="SceneLight"/>
        /// quad lights LAND (disabling it pools the quad renderer off — <c>SceneLight.OnDisable</c>), and the
        /// published <c>_BoatLight*</c> globals light WATER from inside the water shader (zero intensity = the
        /// water term is skipped). Kill only one and the "off" beam still burns on the other surface.
        /// Idempotent and safe before Awake.
        /// </summary>
        public void SetBeam(bool on)
        {
            _beamOn = on;
            _beamLatched = true;
            ApplyBeamState();
        }

        /// <summary>Flip the beam — what the toggle key does. Public so tests/UI can drive it without the input loop.</summary>
        public void ToggleBeam() => SetBeam(!_beamOn);

        /// <summary>
        /// Push the switch state onto both light paths. Off ⇒ the land quad is disabled AND the water globals are
        /// zeroed. On ⇒ the quad is re-enabled; the water globals are re-published by the next <see cref="Update"/>.
        /// </summary>
        private void ApplyBeamState()
        {
            if (_light == null) _light = GetComponent<SceneLight>();
            if (_light != null) _light.enabled = _beamOn;

            if (!_beamOn) { PublishWaterLight(0f, Vector3.zero, Vector2.up); return; }

            // Relighting: publish on the VERY NEXT Update, not whenever the throttle happens to come round.
            // The water globals refresh at PublishHz (20 Hz), and that timer is mid-cycle when the switch is
            // thrown — so without this the land quad lights instantly while the sea stays dark for up to 50 ms
            // behind it. Small, but it is the difference between one beam and two lights that disagree.
            _publishTimer = 0f;
        }

        private void Awake()
        {
            _light = GetComponent<SceneLight>();
            if (_light == null) _light = gameObject.AddComponent<SceneLight>();
            ConfigureLight();
            _lastPos = transform.position;
            if (!_beamLatched) { _beamOn = _startOn; _beamLatched = true; }
            ApplyBeamState();
        }

        private void OnEnable()
        {
            if (_light == null) _light = GetComponent<SceneLight>();
            // Join the water-light array (many lamps light the sea). The legacy _BoatLight* singleton is still
            // published below for the OTHER lit path (SpriteLitDecor lights trees/shrubs from it) -- this
            // registration is purely additive and changes nothing about that.
            WaterLightBridge.Register(this);
            ConfigureLight();
            // Re-APPLY, never re-seed (see the latch note): a boat coming back to life keeps the switch the
            // player left it on.
            if (!_beamLatched) { _beamOn = _startOn; _beamLatched = true; }
            ApplyBeamState();
            _lastPos = transform.position;
            _smoothedSpeed = 0f;
            _publishTimer = 0f;
            // Re-resolve the hull visual + its rest pose on wake (the boat may have been re-skinned / re-parented
            // while disabled). A fresh find on the next bounce read; the rest is re-snapshotted then.
            _hullVisualCached = null;
            _rollSource = null;
            _restCaptured = false;
            // How she is lying (ADR 0016, the lamp regime). Re-asked on every wake for the same reason
            // as the two above: she may have been re-skinned or re-parented while she was dark.
            //
            // Latched WITHOUT applying, deliberately. Waking is not a change of way, and the beam's own
            // latch a few lines above exists precisely so a re-enable — stepping back aboard, a region
            // hop, the picker re-skinning the hull underneath her — re-applies the switch the player
            // left rather than re-seeding it. Applying the regime here would undo that every time.
            _waySource = GetComponent<HiddenHarbours.Core.IVesselWay>();
            _lastWay = Way();
        }

        private void OnDisable()
        {
            // The single-light model: a disabled/destroyed spotlight must turn the WATER term OFF, or the beam
            // would stick on the water with no boat. Publish zero intensity (the shader treats <= 0 as no light).
            WaterLightBridge.Unregister(this);
            _waterLight = default;
            PublishWaterLight(0f, Vector3.zero, Vector2.up);
        }

        /// <summary>Stamp the boat-spotlight feel onto the carried <see cref="SceneLight"/> (a forward warm cone at the bow).</summary>
        private void ConfigureLight()
        {
            _color = LightPresets.ColorFor(LightPresets.Kind.Worklight);
            _flickerAmount = 0f;
            if (_light == null) return;
            _light.Shape = SceneLight.LightShape.Cone;
            _light.ConeHalfAngle = _coneHalfAngle;
            // The quad lights LAND and is deliberately allowed to fall short of the water term's range -- see
            // _quadGlowScale. The WATER range published below is always the full _range.
            _light.Range = _range * Mathf.Clamp(_quadGlowScale, 0.05f, 1f);
            _light.Color = _color;
            _light.Intensity = _intensity;
            _light.FlickerAmount = _flickerAmount;
            _light.AngularSoftness = _angularSoftness;
            _light.EdgeSoftness = _edgeSoftness;
            // The searchlight's height reaches the LAND lamp too, so the shadows it throws (ADR 0016,
            // lights PR B) rake by the same 2.5 m the water's wave relief already lights it from.
            _light.LampHeightMeters = _lampHeightMeters;
            // ⭐ AND THE BEAM LIGHTS THE GROUND IT SWEEPS, at its FULL throw. This is the one place the
            // reach is not the bloom by a long way: the quad is pulled back to 0.3 of Range so it reads as
            // a source (#733), while the light itself still reaches nine metres — which is what the water's
            // own relief term has always used, and now what the ground pool uses too. Set from _range
            // rather than from _light.Range for exactly that reason: Range has the quad scale in it.
            _light.ReachMetres = _range;
            // The bow anchor: forward along the boat heading (transform.up) plus any side offset. SceneLight
            // throws the cone along this transform's up, so the beam already points along the bow.
            _light.OriginOffset = QuadOrigin;
        }

        private void Update()
        {
            _color = LightPresets.ColorFor(LightPresets.Kind.Worklight);
            _flickerAmount = 0f;
            if (_light == null) return;

            // --- WHOSE BEAM IS THIS, THIS FRAME? The answer changes underfoot — the player steps aboard a
            // working boat and her searchlight becomes hers; she steps back onto the wharf and it is the
            // skipper's again — so it is asked every frame rather than latched at install. Two cheap reads and
            // no allocation: a reference compare in the helm slot, and a property on a cached interface. ---
            bool playersBeam = PlayerSwitchesThisBeam;

            // --- THE SWITCH. New Input System only (Keyboard.current): legacy UnityEngine.Input compiles in this
            // project and then THROWS at runtime. Read BEFORE the off-gate below, or the key that turns the beam
            // back ON would itself be gated off by the beam being off. ---
            if (playersBeam)
            {
                var kb = Keyboard.current;
                if ((kb != null && kb[_toggleKey].wasPressedThisFrame)
                    || HiddenHarbours.Core.PadInput.Pressed(HiddenHarbours.Core.PadAct.Lamp)) ToggleBeam();
            }
            else if (_mintedFromDef && Way() != _lastWay)
            {
                // --- THE RULE OF THE ROAD, for a boat nobody is aboard. A searchlight is a working lamp:
                // her skipper has it going while he is running, and it is out while she lies at her berth.
                // Only for a beam this hull's own DEF declares — the player's own boat is never driven from
                // here, or walking up the wharf would light her dory behind her.
                //
                // ⚠️ ON THE TRANSITION, not every frame. The regime is a STATE and this is the edge, which
                // is both what the seam promises ("read on enable and on change, never polled") and what
                // keeps it from being a bully: re-asserting sixty times a second would stomp anything that
                // set the beam by hand — a laid-up boat, a fixture measuring her with the beam off — and
                // the stomp would be invisible, one frame later. Her state at wake is seeded where she is
                // minted, from this same answer. ---
                _lastWay = Way();
                SetBeam(_lastWay == HiddenHarbours.Core.VesselWay.UnderWay);
            }

            // Beam off = nothing to drive. The land quad is already disabled and the water globals already read
            // zero (ApplyBeamState), so there is no per-frame work and, crucially, no stale re-publish that would
            // relight the water from under a switched-off lamp.
            if (!_beamOn) return;

            // Re-apply the live-tunable feel so inspector edits show immediately (cheap, no alloc).
            _light.ConeHalfAngle = _coneHalfAngle;
            // The quad lights LAND and is deliberately allowed to fall short of the water term's range -- see
            // _quadGlowScale. The WATER range published below is always the full _range.
            _light.Range = _range * Mathf.Clamp(_quadGlowScale, 0.05f, 1f);
            _light.Color = _color;
            _light.FlickerAmount = _flickerAmount;
            _light.OriginOffset = QuadOrigin;

            float wayFactor = 1f;
            if (_dimWhenStationary)
            {
                // Measure the carrier's own speed (transform delta) — deterministic, no Boats reference, works
                // on any boat. Smooth it lightly so the beam doesn't strobe with per-frame jitter.
                float dt = Mathf.Max(Time.deltaTime, 1e-4f);
                float speed = (transform.position - _lastPos).magnitude / dt;
                _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, speed, 1f - Mathf.Exp(-dt * 6f));
                wayFactor = WayBrightness(_smoothedSpeed, _fullBrightnessSpeed, _stationaryFloor);
            }
            _lastPos = transform.position;

            float effectiveIntensity = _intensity * wayFactor;
            _light.Intensity = effectiveIntensity;   // the LAND quad

            // ---- publish the WATER light globals (throttled) ------------------------------------------------
            // The water shader lights ITSELF from these (ADR 0016) — sorting-independent, unlike the land quad.
            _publishTimer -= Time.deltaTime;
            if (_publishTimer <= 0f)
            {
                _publishTimer = PublishHz > 0f ? 1f / PublishHz : 0.05f;
                // The lamp WORLD position (the bow anchor) and WORLD beam axis (the boat heading = transform.up),
                // the SAME geometry SceneLight throws the land cone along — so land + water read one beam.
                Vector3 lampWorld = transform.TransformPoint(new Vector3(_sideOffset, _bowOffset, 0f));
                Vector2 beamDir = transform.up;

                // ---- BOUNCE WITH THE HULL (ADR 0018 B2 read): a lamp on a rolling deck bobs + sways ----------
                // The spotlight sits on the steady physics ROOT (correct for AIMING — the cone follows the bow),
                // so on its own it does NOT share the wave rock BoatWaveMotion gives the hull's VISUAL child. Read
                // that visual's live BOB (its world-Y wave lift) + ROLL (its child renderer's z-tilt) WITHOUT a
                // Boats reference (Transform/SpriteRenderer only, rule 4), and nudge the published beam: offset the
                // lamp up/down by the bob, sway the cone a touch by the roll. Glass calm ⇒ zero rock ⇒ zero nudge.
                if (_bounceWithHull)
                {
                    ReadHullRock(out float bob, out float rollDegrees);
                    lampWorld.y += LightMath.BounceLampYOffset(bob, _bounceBobScale);
                    beamDir = LightMath.BounceSwayDir(beamDir, rollDegrees, _bounceSwayDegreesPerRoll);
                }

                // The water term reuses the SAME deterministic flicker SceneLight applies to the land quad, so the
                // two surfaces wobble together (LightMath.Flicker is a pure hash of (seed, time) — rule 5). Use a
                // stable per-boat seed so it is reproducible. The water-side strength lets the owner balance the
                // beam's read on water vs land independently.
                int seed = (name.GetHashCode() * 397) ^ transform.GetSiblingIndex();
                float flicker = LightMath.Flicker(seed, Time.time, _flickerAmount, 1f);
                float waterIntensity = _lightWater
                    ? Mathf.Max(0f, effectiveIntensity) * Mathf.Max(0f, _waterStrength) * flicker
                    : 0f;
                PublishWaterLight(waterIntensity, lampWorld, beamDir);
            }
        }

        /// <summary>
        /// Push the ONE boat "water light" to the GLOBAL shader uniforms the water fragment reads (ADR 0016).
        /// <paramref name="intensity"/> &lt;= 0 (light off / not lighting water / disabled) publishes a zero
        /// intensity, which the shader treats as "no beam" (the water term is skipped). The cone HALF-angle is
        /// published as a COSINE (the shader tests the cone with a single dot, no per-pixel trig), with the
        /// inner (fully-lit) cone derived from the angular softness so the water cone's feathering matches the
        /// land cone's <see cref="LightMath.ConeFalloff"/>. Visual-only: it sets render globals, reads no sim,
        /// saves nothing (rule 5); the values come from the boat transform (rule 4 — no Boats reference).
        /// </summary>
        private void PublishWaterLight(float intensity, Vector3 lampWorld, Vector2 beamDir)
        {
            float half = Mathf.Clamp(_coneHalfAngle, 0f, 89.5f);          // a cone (never a full radial here)
            float cosHalf = LightMath.CosFromHalfAngleDeg(half);
            float innerAngle = half * (1f - Mathf.Clamp01(_angularSoftness));   // fully-lit out to here
            float cosInner = LightMath.CosFromHalfAngleDeg(innerAngle);

            // pos.z carries the lamp HEIGHT for the water's wave relief. SAFE for the other lit path:
            // SpriteLitDecor.hlsl reads _BoatLightPos.xy only, never .z (it takes its own elevation from the
            // per-material _LampElevation). A zero height reads as "unknown" and the relief is skipped.
            float lampHeight = intensity > 0f ? Mathf.Max(0f, _lampHeightMeters) : 0f;

            // ⭐ ONE PUBLISHER (world-lighting PR 3). These five globals ARE the lit-decor path's only lamp
            // — SpriteLitDecor.hlsl lights every tree, shrub and shore plant from them — and EVERY
            // BoatSpotlight in the scene writes them every frame, including one whose beam is off (which
            // writes zeros, above). That was harmless while boats were the only thing that owned a beam.
            // It stops being harmless the moment the WALKER has one: on foot in the woods her headlamp
            // would be blanked by a moored dory forty metres away on whichever frames its Update ran
            // last, and the trees in front of her would go unlit by script order alone — no error, and
            // nothing anywhere to say why.
            //
            // So while she is walking her own beam, the boats stand off this singleton and she writes it.
            // ⚠️ The ARRAY slot below is deliberately still filled: that is the water's four-nearest-lamps
            // bridge, which sums lamps properly and has no such conflict, so the sea is lit exactly as
            // before. And at the helm or on a deck — the only places this beam answers her switch —
            // WalkerLights.OwnsDecorLight is false BY CONSTRUCTION (it requires ControlMode.OnFoot), so
            // the searchlight's every published byte is unchanged.
            //
            // ⚠️ The ONE case where the sea does notice, stated so nobody has to rediscover it: the water
            // shader falls back to this singleton when _WaterLightCount is 0 — no bridge running, which
            // means a bare art scene, a legacy scene or an EditMode harness, never the running game. In
            // that fallback the sea would show HER beam rather than a moored boat's while she owns the
            // lamp. That is the right lamp of the two (she is the one that is lit and near), and in any
            // scene where the bridge IS running her headlamp holds a slot of its own, so the fallback is
            // unreachable there. It is named here because "the sea is lit exactly as before" is a claim
            // about a shader two files away, and claims like that rot silently.
            if (!WalkerLights.OwnsDecorLight)
            {
                DecorLampGlobals.Publish(
                    new Vector2(lampWorld.x, lampWorld.y), lampHeight, beamDir, _color,
                    intensity, _range, cosHalf, cosInner,
                    _edgeSoftness, _gateThreshold, _gateSoftness, _gateFallback);
                Headlamp.DecorPublishedByBoat();
            }

            // ...and the SAME numbers as one array-slot candidate, so the two publishing routes can never
            // disagree about where this lamp is or how hard it is burning.
            _waterLight = new WaterLightState
            {
                LampWorld = new Vector2(lampWorld.x, lampWorld.y),
                LampHeightMeters = lampHeight,
                BeamDir = beamDir,
                Color = _color,
                Intensity = Mathf.Max(0f, intensity),
                Range = Mathf.Max(0.01f, _range),
                CosHalfAngle = cosHalf,
                CosInnerAngle = cosInner,
                EdgeSoftness = Mathf.Clamp01(_edgeSoftness),
                GateThreshold = Mathf.Clamp01(_gateThreshold),
                GateSoftness = Mathf.Clamp01(_gateSoftness),
                GateFallback = Mathf.Clamp01(_gateFallback),
            };
        }

        /// <summary>
        /// This lamp's contribution to the water-light array, for <see cref="WaterLightBridge"/> to collect.
        /// Returns the state cached by the last publish tick, so the array and the legacy singleton always
        /// describe the same beam. False when the lamp is dark / not lighting water (it must not hold a slot).
        /// </summary>
        public bool TryGetWaterLight(out WaterLightState state)
        {
            state = _waterLight;
            return state.IsLive;
        }

        /// <summary>
        /// Read the hull's CURRENT wave rock off the boat's VISUAL child — the BOB (its screen-vertical wave
        /// lift, world units) and the ROLL (the renderer's WORLD z-tilt, degrees) — WITHOUT referencing the Boats
        /// module (Transform + SpriteRenderer only, rule 4 — the Art lane stays decoupled). BoatWaveMotion
        /// (ADR 0018 B2) lifts the visual by (bob+pitch) in WORLD Y off a fixed rest local pose and routes the
        /// roll through the renderer's WORLD z-rotation (screen-aligned + leant); so the bob is the visual's
        /// world-Y deviation from where its rest local pose maps under the live (yawed + moving) root, and the
        /// roll is the renderer's world euler z (heading-independent). Auto-finds + caches the visual (and its
        /// roll host) by name; if none is found the boat simply has no visual rock, so both are 0 (the beam sits
        /// steady — no bounce). Visual-only.
        /// </summary>
        private void ReadHullRock(out float bob, out float rollDegrees)
        {
            bob = 0f;
            rollDegrees = 0f;

            // Resolve (once, then cached) the visual child to read the rock from. Prefer the wired ref; else find
            // the named child (the builder names it "FishingBoatVisual"). No alloc on the cached path.
            if (_hullVisualCached == null)
            {
                _hullVisualCached = _hullVisual != null ? _hullVisual : FindChildByName(transform, _hullVisualName);
                _rollSource = null;
                _restCaptured = false;
                if (_hullVisualCached == null) return;    // no visual child on this boat -> no bounce
            }
            Transform visual = _hullVisualCached;

            // Snapshot the REST local pose once, so BOB is measured as a deviation from it (the un-rocked pose).
            if (!_restCaptured)
            {
                _restLocalPos = visual.localPosition;
                _restCaptured = true;
            }

            // BOB: the visual's world-Y minus where its REST local pose maps under the root's live transform.
            // Using world positions keeps it correct as the boat sails and yaws (a local-Y read would swing with
            // the hull). The builder's rest local is (0,0,0), so this is just the visual's world-Y lift.
            Vector3 restWorld = transform.TransformPoint(_restLocalPos);
            bob = visual.position.y - restWorld.y;

            // ROLL: the wave roll is composed onto the visual's renderer as a WORLD z-rotation each LateUpdate —
            // DirectionalBoatSprite.ApplySnap sets the renderer's world rotation to Euler(0,0,VisualTiltDegrees)
            // (it counter-rotates the root's heading yaw AWAY so the picture stays screen-aligned, then leans it
            // by the tilt) — so the renderer's WORLD z-euler IS the wave roll, independent of the boat's heading.
            // Read the visual's own SpriteRenderer transform (the tilt host); the world read stays correct as the
            // boat turns (a LOCAL read would fold the heading yaw back in). Cached after the first find.
            if (_rollSource == null)
            {
                var childSr = visual.GetComponentInChildren<SpriteRenderer>();
                _rollSource = childSr != null ? childSr.transform : visual;
            }
            rollDegrees = NormalizeSignedDegrees(_rollSource.eulerAngles.z);
        }

        /// <summary>Depth-first find a descendant Transform by exact name (no alloc beyond the recursion; runs
        /// once then the result is cached). Null if none matches — the boat then simply has no bounce source.</summary>
        private static Transform FindChildByName(Transform root, string childName)
        {
            if (string.IsNullOrEmpty(childName)) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name == childName) return c;
                Transform found = FindChildByName(c, childName);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>Map a 0..360 Euler angle to a signed [-180, 180] so a small negative roll reads as a small
        /// negative sway (a wrapped 359° reads as -1°, not +359°). Pure.</summary>
        private static float NormalizeSignedDegrees(float deg)
        {
            deg %= 360f;
            if (deg > 180f) deg -= 360f;
            else if (deg < -180f) deg += 360f;
            return deg;
        }

        /// <summary>
        /// PURE (testable): the way-gate brightness multiplier in <c>[floor, 1]</c> from the boat's speed — full
        /// (1) at/above <paramref name="fullSpeed"/>, ramping linearly down to <paramref name="floor"/> at a
        /// standstill. So the searchlight reads as "working" under way and fades (never fully snaps off, if the
        /// floor &gt; 0) when moored/aground/drifting. Deterministic; no scene. Defaults keep a faint moored glow.
        /// </summary>
        public static float WayBrightness(float speed, float fullSpeed, float floor)
        {
            float f = Mathf.Clamp01(floor);
            float t = Mathf.Clamp01(speed / Mathf.Max(fullSpeed, 1e-4f));
            return Mathf.Lerp(f, 1f, t);
        }
    }
}
