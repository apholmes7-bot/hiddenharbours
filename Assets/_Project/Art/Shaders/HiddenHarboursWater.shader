// HiddenHarboursWater.shader — the layered, SIM-DRIVEN water surface (ADR 0010 / design/water-rendering.md).
//
// A custom URP 2D unlit ShaderLab/HLSL shader (NOT a Shader Graph — authored as text so it builds headless).
// It draws the hero water look as PIXEL ART (every layer pixelizes world coords to the PPU grid) and reads the
// SAME deterministic water level + seabed height the gameplay reads, so the visible waterline == the physical
// waterline (the P1 integrity rule). The runtime feeds it the sim each throttled tick (HiddenHarbours.Art.WaterSurface):
//
//   _WaterLevel   <- IEnvironmentService.WaterLevelAt(t)   (metres above chart datum; the moving shoreline)
//   _FlowDir/_Flow <- EnvironmentSample.CurrentVector       (tidal set -> surface scroll dir/speed)
//   _Roughness    <- EnvironmentSample.WindVector           (wind -> surface roughness / whitecaps)
//   _Chop         <- EnvironmentSample.SeaState             (sea-state -> swell amplitude / choppiness)
//   _HeightTex    <- ITidalTerrain.ElevationAt baked over the plane (the first-pass DEPTH source)
//
// EVERY colour / scroll-speed / foam-width / threshold is a material property so the owner art-directs in the
// Inspector with no graph editing (CLAUDE.md rule 6). Visual-only: drives no sim, saves nothing (rule 5).
Shader "HiddenHarbours/Water"
{
    Properties
    {
        [Header(Depth gradient (layer 1))]
        _ShallowColor   ("Shallow water", Color)        = (0.35, 0.62, 0.66, 0.95)
        _DeepColor      ("Deep water", Color)           = (0.06, 0.16, 0.24, 1.0)
        _ShallowDepth   ("Shallow depth (m)", Float)    = 0.15
        _DeepDepth      ("Deep depth (m)", Float)       = 3.0
        _DepthBands     ("Depth posterize bands (0=off)", Float) = 5
        // The band edges are dithered on the world-locked Bayer cell (no hard contour rings). 0 = the old
        // hard rounding, bit for bit.
        _DepthBandDitherWin ("Depth band edge dither window (0..1 of a band)", Range(0,1)) = 0.5
        _PondDepthSoftening ("Cut-off water depth edge contrast reduction (0 = unchanged)", Range(0,1)) = 0
        _StillBandWander ("Cut-off water: how far its depth bands wander (metres of depth, 0 = unchanged)", Range(0,0.5)) = 0
        // PondShadow reads these once per camera, after the caustic mask.
        _PondShadowRelief ("Still water cast shadow reduction (0 = unchanged)", Range(0,1)) = 0
        _PondShadowWeather ("Still water shadow clear sky exponent (0 = unchanged)", Float) = 0
        _CreekShadowKeep ("Cast shade retained below spring high water (0 = unchanged)", Range(0,1)) = 0
        _PondRainShadowKeep ("Local shade retained in pond rain (0 = unchanged)", Range(0,1)) = 0
        _PondRainShadowReach ("Wet canopy projection scale (0 = unchanged)", Range(0,1)) = 0
        _PondTuftDensity ("Cut-off floor tuft probability (0 = original marram)", Range(0,1)) = 0
        _PondTuftVariation ("Share of pond tufts with independent shoots (0 = original tufts)", Range(0,1)) = 0
        _CreekDepthSoftening ("Tidal creek depth edge contrast reduction (0 = unchanged)", Range(0,1)) = 0
        _CreekBankReach ("Distance to probe for opposite banks (m)", Float) = 0
        _CreekBankLevel ("Creek bank elevation above datum (m, 0 = off)", Float) = 0

        [Header(DEEP BLUE enrichment (bounded pull toward a rich navy in DEEP water   col.rgb only))]
        // The owner's "deep blues" ask (2026-07-08). The shipped material reads its base colour from his
        // HAND-PAINTED _DepthRamp (_USE_DEPTHRAMP is ON), whose deep end lands on a muted slate-teal — so
        // this pulls the settled BASE colour toward a rich navy as the water deepens WITHOUT repainting his
        // art. Keyed to the READ-ONLY deep fraction (dt), applied BEFORE every additive layer (the #182
        // swell-read, the swell bands, spec and foam all ride on top at FULL amplitude — nothing is washed
        // out) and BEFORE the palette guard-rail (ADR 0015), which stays the final colour owner and bounds
        // the result like every other layer. Pre-grade water colour (not light content), so it dims with
        // the night overlay like the rest of the sea. col.rgb ONLY — never depth/clip()/dt/_WaterLevel/the
        // sim (P1 integrity, CLAUDE.md rule 5). _DeepBlueStrength = 0 is an EXACT passthrough.
        _DeepBlueStrength ("Deep blue strength (0 = the painted ramp as-is)", Range(0,1)) = 0.45
        _DeepBlueColor    ("Deep blue target (rich navy)", Color) = (0.02, 0.09, 0.30, 1)
        _DeepBlueStart    ("Deep blue onset (fraction of the deep ramp)", Range(0,1)) = 0.25

        [Header(Pixelization (all layers))]
        _PixelsPerUnit  ("Pixels per unit", Float)      = 32
        // THE ART GRID (owner ruling 2026-11-26, "no mixels"): every fragment is shaded at the centre of the
        // art cell it lies in, so the whole sea (the shore band, the foam, the swell) changes colour only on
        // art-pixel edges. 0 = each screen pixel shaded where it is (the old read).
        [Toggle] _ArtGridSnap ("Shade on the art pixel grid", Float) = 1
        // x 1: the art grid is the SCREEN's, where the wave has lifted the sea to, so a lifted cell never draws
        // in part cells (0 = the ground's grid, as before). y, z, w unused.
        _ArtCellSnap    ("Art cells where shown (x 1 = on the lifted sea's screen cells)", Vector) = (0, 0, 0, 0)
        // x 1: each shown cell reads the centre of its nearest ground cell, so a cell split by the mesh's triangles
        // cannot read two grounds (0 = off).
        _ArtCellGround  ("Art cells read whole ground cells (x 1 = on)", Vector) = (0, 0, 0, 0)

        [Header(Surface distortion (layer 2))]
        _NoiseScale     ("Surface noise scale", Float)  = 0.35
        _Flow           ("Flow speed (scroll)", Float)  = 0.06
        _FlowDir        ("Flow direction (xy)", Vector) = (1, 0, 0, 0)
        _Chop           ("Choppiness (0..1)", Range(0,1)) = 0.25
        _SurfaceTint    ("Surface tint strength", Range(0,1)) = 0.18

        [Header(Wind chop and syncopation (multi rate multi direction surface))]
        // Layer-2 used to scroll EVERY noise octave along _FlowDir (the tidal CURRENT, a fixed axis), so
        // the surface read as one marching grid. These break that: a wind-driven chop octave scrolled
        // along the WIND, plus a slow cross-swell on a perpendicular axis, mixed by per-octave weights.
        // _WindDir is pushed by WaterSurface.cs from EnvironmentSample.WindVector (sim-driven, varies over
        // time); the default is the calm-wind fallback (+Y) so the look is sane before the sim feeds it.
        _WindDir        ("Wind direction (xy, sim-driven)", Vector) = (0, 1, 0, 0)
        _WindChop       ("Wind chop weight (0..1)", Range(0,1)) = 0.4
        _WindChopScale  ("Wind chop noise scale", Float) = 0.7
        _WindChopSpeed  ("Wind chop scroll speed", Float) = 0.09
        _CrossSwellDir  ("Cross-swell dir (xy; 0,0 = auto perpendicular)", Vector) = (0, 0, 0, 0)
        _CrossSwellSpeed("Cross-swell scroll speed", Float) = 0.025
        _CrossSwellScale("Cross-swell noise scale (big = long swell)", Float) = 0.16
        _Octave2Weight  ("Octave 2 (wind chop) mix weight", Range(0,1)) = 0.35
        _Octave3Weight  ("Octave 3 (cross swell) mix weight", Range(0,1)) = 0.3

        // ---- ADR 0027 #4 + #9: band wavelengths scale with SEA STATE; speeds DERIVED by dispersion ----
        // (both default OFF = today's fixed wavelengths + hand-set speeds EXACTLY — the passthrough
        // contract; C# twin: WaterDispersion, change one change BOTH in the same PR).
        // #4 — real seas grow in WAVELENGTH as they build, not only amplitude: each visual noise band's
        // spatial frequency divides by (1 + response * _Chop), so its wavelength grows linearly in the
        // already-pushed sea state. Applies to the VISUAL octaves only (_NoiseScale / _WindChopScale /
        // _CrossSwellScale and the legacy _OceanSwellScale band): the wave-field trains already carry
        // this law at the sim level (WaveMath grows the dominant wavelength with wind), and the field's
        // freqScale mapping moves drawn geometry the interior-mask/clamp stack guards — deliberately
        // untouched (see the PR's consumer audit + the _OceanSwellScale incident).
        _BandScaleResponse ("Band wavelength growth with sea state (0 = fixed / today)", Float) = 0.0
        // #9 — each octave carried an independent hand-tuned speed with NO relation to its wavelength
        // (the legacy set is ANTI-dispersive: the 40 m swell band scrolls slower than the 1.4 m chop) —
        // a large part of why the sea reads as stacked layers sliding over each other. The master blends
        // each band from its legacy speed toward bandMult * sqrt(g*lambda/2pi); the per-band multipliers
        // keep the owner's art direction (their 0.06 default anchors the WIND-CHOP band on its legacy
        // 0.09 m/s at full dispersion, so the master re-ties the slower bands to physics around an
        // unchanged fastest band). Shallow water: the bounded static shoal drift below bunches + slows
        // wavefronts off the SAME read-only depth every other layer consumes.
        // ⚠️ The PROPERTY DEFAULT below is 0, but the SHIPPED materials carry 0.5 (#382 turned this on).
        // Read every "at _DispersionScale = 0" note in this file as describing the PASSTHROUGH CONTRACT,
        // never the live sea. Three comments used to say "(the shipped value)" beside that 0 and were
        // simply wrong; the gap cost real time, because it is what silently un-froze three rendering
        // acceptance guards — they zero the hand-set speeds, which stops mattering the moment this master
        // blends half of each band's rate toward the derived one (see MakeStatic in
        // WaterWhiteoutShoreSwirlAcceptanceTests).
        _DispersionScale     ("Dispersion blend (0 = hand-set speeds EXACTLY, 1 = derived; SHIPPED 0.5)", Range(0,1)) = 0.0
        _DispersionChopMult  ("Dispersion feel mult: wind chop band", Float) = 0.06
        _DispersionCrossMult ("Dispersion feel mult: cross-swell band", Float) = 0.06
        _DispersionSwellMult ("Dispersion feel mult: legacy ocean-swell band", Float) = 0.06
        _DispersionShoalBunch ("Shoal bunching (x wavelength of drift at zero depth)", Range(0,4)) = 1.0

        [Header(FBM low freq variance (organic patches and sparkle scatter))]
        // A big-scale, slow-drifting fractal field that breaks the even grid two ways (both col.rgb-only,
        // never touching depth/clip/the gameplay waterline): a soft brightness/tint patchwork, and a GATE
        // on the specular so sparkles CLUSTER organically instead of an even posterized lattice.
        _FbmScale       ("FBM scale (big = broad patches)", Float) = 0.05
        _FbmDriftSpeed  ("FBM drift speed", Float) = 0.012
        _FbmStrength    ("FBM tint strength (0..1)", Range(0,1)) = 0.18
        _FbmTint        ("FBM tint color", Color) = (0.55, 0.72, 0.78, 1.0)
        _FbmGateLo      ("FBM spec gate low (sparkles start)", Range(0,1)) = 0.35
        _FbmGateHi      ("FBM spec gate high (sparkles full)", Range(0,1)) = 0.7
        _SpecBands      ("Specular posterize bands", Float) = 4

        [Header(Rolling ocean swell (large scale cohesion   col.rgb only))]
        // The KEYSTONE of the cohesion pass. ONE big, long-wavelength swell field over worldXY that
        // modulates the BASE-COLOUR brightness (crests lighter, troughs darker) so broad light/dark bands
        // roll across the WHOLE surface — the small variance rides on top, and the sea reads as ONE
        // connected body. col.rgb ONLY: never touches depth/clip/the deep tint/the caustic gate/_WaterLevel.
        // Direction is derived in-shader from _WindDir when _OceanSwellDir is auto (0,0) — no C# change.
        _OceanSwellDir      ("Ocean swell dir (xy; 0,0 = auto from wind)", Vector) = (0, 0, 0, 0)
        _OceanSwellScale    ("Ocean swell scale (SMALL = long wavelength)", Float) = 0.025
        _OceanSwellSpeed    ("Ocean swell scroll speed (slow)", Float) = 0.018
        _OceanSwellStrength ("Ocean swell brightness amplitude (0..1)", Range(0,1)) = 0.16
        _OceanSwellSharpness("Ocean swell crest sharpness (1 = round; higher = narrow crest over broad trough)", Float) = 2.2

        [Header(Swell READ legibility (crest trough VALUE contrast   time the heave))]
        // THE lever for "I can see the swell rise and pass under the boat." The passing swell IS the
        // shared deterministic wave field the hull rocks on and the trap-haul times against
        // (WaveFieldSample reads the trains WaveFieldBridge publishes from the sim — ADR 0018). The stock
        // crest/trough brightness (_OceanSwell*) is tuned SUBTLE (and pinched sharp), so a rising swell is
        // nearly invisible — you cannot time a heave to a wave you cannot read. This is a dedicated,
        // ON-by-default legibility knob that AMPLIFIES the crest->trough VALUE contrast of that SAME crest
        // signal so a swell reads as a raised, MOVING band of light over dark that lifts and passes under
        // the boat. Value contrast is the single biggest readability win and it works on calm water too.
        // It keys the BROAD normalized crest (not the pinched spike) so the swell reads as the water
        // RISING, not a thin line. Keyed to the REAL advancing crest -> SEE == FEEL (P1). Its own gate,
        // INDEPENDENT of _OceanSwellStrength, so it reads even where the owner dialed the stock swell down.
        // GLASS STAYS GLASS: it inherits the wave field's amplitude gate, so a dead-flat sea shows no band —
        // and the CALM GATE below (_SwellReadSeaStateLo/Hi) melts the read away over the whole glass-to-calm
        // range, because the amplitude gate alone engages at ~0.025 m and let a calm day read banded.
        // col.rgb ONLY: it ADDS to the colour like every water layer and NEVER touches depth/clip/the deep
        // tint/_WaterLevel/the sim wave field (P1 integrity, CLAUDE.md rule 5) — the waterline the player
        // wades and the crest the haul samples are byte-identical. _SwellReadStrength = 0 = EXACT passthrough.
        //   _SwellReadStrength — master contrast amount (0 = off; .2 = the shipped read, the owner's d20, 2026-10-07).
        //   _SwellReadBands    — posterize the moving band into N discrete VALUE steps for a crisp pixel-art
        //                        marching-contour read (0 = smooth). Mirrors _DepthBands / _SpecBands.
        _SwellReadStrength ("Swell read contrast (0 = off, 0.2 = shipped d20)", Range(0,1)) = 0.2
        _SwellReadBands    ("Swell read posterize bands (0 = smooth)", Float) = 0
        // W1 owner policy, held still across moods. ToggleUI adds no keyword/variant.
        // Off retains the absolute read; on bounds it by the positive colour already beneath it.
        [ToggleUI] _SwellReadRelative ("Swell read relative contrast (experimental; 0 = today's look)", Float) = 0

        [Header(Swell FACE SHADING (lit face   shaded back   the modelled wave))]
        // The owner's "better looking waves" ask (2026-07-08). The shared wave field's ANALYTIC slope
        // (waveSlope — already computed by WaveFieldSample, previously unused in the composite) tilts each
        // swell face toward or away from the ONE implied sun (_SunDir, falling back to the material's
        // _LightDir — the ADR 0006 single-light discipline, the same fallback the specular uses). A face
        // whose downhill side looks at the sun is LIT; the back of the crest is SHADED. Where the #182
        // swell-read band is SYMMETRIC (crest bright / trough dark), this is ANTISYMMETRIC (lit face vs
        // shaded back) — the two COMPOSE into a modelled, directional wave instead of doubling one band
        // into glare. Self-gating: dead glass publishes zero amplitude => zero slope => zero term, and the
        // legacy no-trains path leaves waveSlope at 0 (the pre-B1 look is untouched there). col.rgb ONLY —
        // never depth/clip()/the deep tint/_WaterLevel/the sim wave field (P1 integrity, CLAUDE.md
        // rule 5). _SwellFaceShade = 0 is an EXACT passthrough.
        _SwellFaceShade ("Swell face shading (0 = off / flat bands)", Range(0,1)) = 0.22
        // Faces that read from Moderate up: x = extra swing at a full sea (0 = off, exact), y = roughness
        // where it starts, z = roughness where it is full. w unused.
        _FaceRead ("Face read in a building sea (x gain, y onset roughness, z full roughness)", Vector) = (0, 0.3, 0.9, 0)
        _FaceReadLow ("Face read in ordinary weather (x gain, y onset roughness, z full roughness, w low sun gain)", Vector) = (0, 0.1, 0.3, 0)
        _FaceReadLift ("Face read lift (x ceiling multiplier, 1 = the face shade's own; y share of the low sun gain kept)", Vector) = (1, 1, 0, 0)

        [Header(Sun SIDE (the low sun colours the faces it rakes))]
        // Water-fidelity register row 11 — the owner: "the light needs to affect the environment".
        // Golden hour multiplied the WHOLE frame orange (ADR 0013) over a sea whose only sun terms were
        // _SwellFaceShade and the glitter: surf band, mirror stripes and beach all took the same orange,
        // so there was no warm/cool split and no face turned to the low sun. This term is that split, and
        // it is a COLOUR where _SwellFaceShade above is a VALUE — the two compose on the SAME signed
        // facing (one field slope, one normal, computed once): the shading models the wave, this paints
        // the light on it. Its two colours are not authored — they are the published _DayNightTint's own
        // deviation from grey and that deviation NEGATED, so the sunward face takes the light's hue and
        // the lee face takes its complement (warm sun / cool shadow, the physics of a low sun) with NO new
        // palette constant a preset could forget, and a colourless light self-cancels to nothing.
        // Gated by _SunElevation: a high sun has no side. col.rgb ONLY — never depth/clip()/_WaterLevel/
        // the sim field (P1 integrity, CLAUDE.md rule 5). _SunSideStrength = 0 is an EXACT passthrough.
        _SunSideStrength ("Sun side warm/cool split (0 = off)", Range(0,2)) = 1.7

        [Header(Crest GLOW (light through a thin crest at low sun))]
        // Gains 3 (ADR 0027 #7 amendment). When the sun is low and BEHIND a swell, its light crosses the thin
        // top of the crest to the eye: the back of the wave glows in the sun's colour seen through the water
        // (jade through the open sea, warmer through a stain). On the sea's one facing and under the sun
        // side's own elevation gate: the face shade darkens the back (value), the sun side cools it (hue),
        // and this lights only its thin top. Light, not foam. A mood float, so the fog anchor (which carries
        // none, so reads the 0 below) takes it away. col.rgb ONLY — never depth/clip()/_WaterLevel/the sim
        // field (P1 integrity, CLAUDE.md rule 5). _CrestGlowStrength = 0 is an EXACT passthrough, and it
        // ships at 0: the dial is picked by eye in Phase B.
        _CrestGlowStrength ("Crest glow at low sun (0 = off)", Range(0,2)) = 0
        _CrestGlowTop ("Crest glow onset (envelope-relative height; above it = the thin top)", Range(0,1)) = 0.55
        _CrestGlowThickness ("Crest glow sheet (metres of water the light crosses)", Range(0,4)) = 1.5
        _CrestGlowBands ("Crest glow posterize bands (0 = smooth)", Range(0,8)) = 3

        [Header(Modelled swell CALM gate (melts the read away toward glass))]
        // Owner playtest (2026-07-08): "i can definitely notice the swells now better. although i still do
        // see them at calm." The wave field's own amplitude gate (swellLive) fully engages at ~0.025 m, so a
        // small-but-real calm-day swell still earns the full ~3x legibility contrast — a calm sea read as
        // moving bands, not glass. This gate melts BOTH modelled-swell reads (the #182 legibility band AND
        // the #185 face shading — they are one modelled swell, so one shared pair) away as the sea flattens:
        // a smoothstep RISE over _Chop (== EnvironmentSample.SeaState01, the same axis the drift-line window
        // keys — the _DriftLineSeaStateLo/Hi precedent). MONOTONE, not the drift-line BELL: drift lines are
        // delicate texture a storm erases, but the swell read must SURVIVE a heavy sea — the haul is timed
        // against the swell precisely when the sea is up. Hi 0.45 keys the canon sea-state bands (SeaState01
        // equals enum/7 at every band edge): it sits just past the Light-to-Moderate edge (3/7), so a moderate
        // sea keeps today's full read (gate ~0.96 at the Moderate onset).
        //
        // >> Lo SHIPS AT 0.10 — OWNER RULING 2026-09-09, register row 25. The superseded value was 0.28. <<
        // 0.28 shipped from 2026-07-08 to 2026-09-09 because it sits just under the Calm-to-Light band edge
        // (2/7), so all of Glass + Calm read nothing. Two facts retired it. (a) THE GLASS IT PROTECTED CANNOT
        // HAPPEN: the wind law is 3 + strN*1.3 + gustN*1.2 with both noises bottoming at -1, so wind never
        // falls below 0.50 m/s and _Chop never below 0.143 — a glassy 0.05 sea is unreachable under the
        // shipped WindProfile (water-rendering.md 45). (b) THE OWNER PLAYED THE GATE SHUT: 2026-09-08 13:12,
        // sea state 0.181, gate 0.000 — "it just still doesnt feel like one coherent surface, it feels like
        // layers"; same beach 15:51, sea 0.341, gate 0.294 — "it actually looks really good". At 0.10 his
        // midday moment reads 0.136 and his evening one 0.769, and the calmest sea the game can draw (0.143)
        // carries a faint 0.041 — a real, RULED change to row 5's mirror, not an oversight.
        // Set BOTH to 0 to disable the gate (the pre-gate look on any non-glass sea).
        // col.rgb ONLY: it merely scales the two existing pre-grade adds — never depth/clip/the deep tint/
        // _WaterLevel/the sim wave field (P1 integrity, CLAUDE.md rule 5); the stock _OceanSwellStrength
        // band is NOT gated (that is the owner's tuned-subtle base look, not the amplified read).
        _SwellReadSeaStateLo ("Swell read sea-state rise (_Chop; at or below = glassy)", Range(0,1)) = 0.10
        _SwellReadSeaStateHi ("Swell read sea-state full (_Chop; above = today's read)", Range(0,1)) = 0.45

        [Header(Foam fringe (layer 3))]
        _FoamColor      ("Foam color", Color)           = (0.92, 0.96, 0.98, 1.0)
        _FoamWidth      ("Foam band width (m)", Float)  = 0.45
        // _FoamWidth is metres of water DEPTH, so on a near-flat shelf the band spans metres of GROUND (depth / slope:
        // 0.45 m over a 0.02 m/m shelf is a 22 m sheet). This caps it in PLAN metres, read through the local painted
        // slope the shore cosmetics already sample (SeabedSlopeMag): the band's depth is never more than
        // _FoamBandMaxMetres x slope. Steep coasts keep today's band to the bit; 0 = the old depth-only band.
        _FoamBandMaxMetres  ("Foam band max width on the ground (m, 0 = depth only)", Float) = 0
        _FoamBandSlopeFloor ("Foam band slope floor (m/m) - a flat texel run still keeps a thin line", Range(0,1)) = 0.03
        _FoamSoftness   ("Foam edge softness (m)", Float) = 0.18
        _FoamNoise      ("Foam churn noise scale", Float) = 1.2
        _Roughness      ("Roughness / whitecaps (0..1)", Range(0,1)) = 0.2

        [Header(Wind streaked foam and swell coupling (whitecaps ride the swell))]
        // Open-water whitecaps stretched into long thin streaks ALONG the wind (anisotropic: sample the
        // whitecap noise at a coord COMPRESSED perpendicular to the wind so features elongate along it),
        // and preferentially placed on swell CRESTS (gate the cap mask by the swell field's high values)
        // so the foam rides the rolling swell instead of speckling evenly. All col.rgb-only dressing.
        _FoamStreakStretch  ("Foam streak stretch (1 = round, higher = streaks)", Float) = 3.5
        _FoamCrestGate      ("Whitecaps on swell crests (0 = even, 1 = crest-only)", Range(0,1)) = 0.6
        _SpecSwellBias      ("Specular bias toward lit swell faces (0..1)", Range(0,1)) = 0.35
        // The foam churn / whitecap scroll used to counter-move on a fixed diagonal (against the surface).
        // Now it drifts WITH the body along a BLEND of the wind (_WindDir) and the tidal current (_FlowDir)
        // — both sim-driven and time-wandering — so the foam flows with the one connected surface and
        // reorients as the weather shifts. 0 = pure current-led, 1 = pure wind-led; default a sensible mix.
        _FoamDriftWindVsCurrent ("Foam drift wind vs current (0 = current, 1 = wind)", Range(0,1)) = 0.6

        [Header(Living foam (evolving field   merge separate   not just scroll))]
        // The whitecaps + foam-fringe churn used to sample ONE ValueNoise that only TRANSLATED — a fixed-shape
        // stamp sliding across the surface, so it read as a REPEATING pattern whose blobs never changed shape.
        // These make the underlying field EVOLVE IN PLACE: bright spots appear, grow, drift, shrink and vanish.
        //   _FoamEvolveSpeed   — how fast the foam field BOILS / morphs (0 = frozen shapes, just drift).
        //   _FoamBlobScale     — the foam-blob size for the evolving field (smaller = larger blobs).
        //   _FoamThreshold     — the SOFT-THRESHOLD level on the evolving field: above it = foam. Higher = less foam.
        //   _FoamThresholdSoft — the smoothstep width around the threshold. This is what makes blobs MERGE (the
        //                        valley between two rising maxima crosses the threshold) and SEPARATE (it dips
        //                        back below) and fade in/out — metaball-like, organic, instead of a hard edge.
        _FoamEvolveSpeed    ("Foam evolve / boil speed (0 = frozen)", Float) = 0.25
        _FoamBlobScale      ("Foam blob scale (smaller = bigger blobs)", Float) = 2.2
        _FoamThreshold      ("Foam soft-threshold level (higher = less foam)", Range(0,1)) = 0.55
        _FoamThresholdSoft  ("Foam threshold softness (merge / separate band)", Range(0,1)) = 0.18

        [Header(Foam DENSITY (dual zone   solid white core plus milky soft edge))]
        // The SOFT (metaball) threshold made the foam MILKY EVERYWHERE — even at high field values the
        // smoothstep only gives partial coverage, so the owner's painted solid-white _FoamTex never reads
        // dense. These RESTORE a SOLID-WHITE CORE where the evolving field is WELL above threshold (full
        // opacity, the painted solid white showing through), keeping the milky smoothstep ONLY as the soft
        // edge near the threshold boundary. Result: a dense solid heart with soft milky edges.
        //   _FoamSolidThreshold — the field level ABOVE _FoamThreshold at which foam becomes SOLID (full
        //                         opacity). Between _FoamThreshold and here = the milky soft band; above = dense.
        //   _FoamDensity        — master: how strongly the solid core lifts opacity to full (0 = always milky
        //                         like before, 1 = full dense core). Drives calm(milky) to rough(solid).
        //   _FoamDensityWind    — how much wind/roughness RAISES density plus widens the solid zone, so a
        //                         building sea automatically gets denser, more widespread whitecaps (the
        //                         owner's milky-for-some-conditions, dense-for-others happens with the weather).
        _FoamSolidThreshold ("Foam SOLID-core level (above the soft band = dense white)", Range(0,1)) = 0.78
        _FoamDensity        ("Foam density master (0 = milky like before, 1 = solid core)", Range(0,1)) = 0.6
        _FoamDensityWind    ("Foam density wind coupling (rough means denser, wider)", Range(0,1)) = 0.5

        [Header(Whitecap LIFECYCLE (form on crest   peak   collapse to milky residual))]
        // A natural wave lifecycle for the OPEN-WATER whitecaps, keyed off the rolling-swell CREST factor
        // (SwellField, reused). Foam FORMS as the swell crest builds, PEAKS into a dense solid whitecap near
        // the crest MAXIMUM (the breaking crest), then COLLAPSES into milky residual (fading plus spreading
        // downwind via _FoamStreakStretch) as the crest passes. All col.rgb-only dressing (P1, rule 5).
        //   _WhitecapFormSharpness — how ABRUPTLY foam breaks at the crest top (0 = forms gradually across the
        //                            whole crest, 1 = a sharp narrow breaking band only at the very crest).
        //   _WhitecapPeakDensity   — the opacity of a NEWBORN whitecap on the breaking crest (the dense peak;
        //                            also the open-water cap opacity ceiling, replacing the old hard 0.6).
        //   _WhitecapCollapseRate  — how fast the cap AGES to milky residual as the crest drops away from the
        //                            peak (higher = collapses faster, more milky residual off the crests).
        _WhitecapFormSharpness ("Whitecap form sharpness at crest (0 = soft, 1 = sharp break)", Range(0,1)) = 0.5
        _WhitecapPeakDensity   ("Whitecap peak density (newborn crest opacity)", Range(0,1)) = 0.95
        _WhitecapCollapseRate  ("Whitecap collapse rate (age to milky off-crest)", Range(0,4)) = 1.5

        [Header(Foam CLUMPING (windrows and rafts   foam gathers in patches   col.rgb only))]
        // The owner's "better clumping of foam" ask (2026-07-08): the open-water whitecaps read as an EVEN
        // SPRINKLE — statistically uniform speckle however organic each fleck is. Real foam GATHERS: wind
        // rows (long lanes of foam down the wind) and rafts shed by breaking crests, with stretches of
        // bare water between. This is a second, much BROADER and SLOWER evolving field — stretched along
        // the wind like the caps and drifting with the same foam drift, so the patches travel with the
        // weather — that REDISTRIBUTES the cap coverage: inside a patch the caps read a touch denser,
        // between patches they thin toward bare water. The same foam, gathered instead of sprinkled.
        // Reuses EvolvingField + Pixelize (no new noise machinery; pixel-art faithful, §3). col.rgb/col.a
        // foam dressing ONLY — never depth/clip()/the deep tint/_WaterLevel/the sim (P1 integrity,
        // CLAUDE.md rule 5). _FoamClumpStrength = 0 is an EXACT passthrough (today's even sprinkle).
        //   _FoamClumpStrength — master: how strongly the foam gathers (0 = even sprinkle, 1 = fully
        //                        patch-gated with bare lanes between rafts).
        //   _FoamClumpScale    — the patch frequency (patches/unit). SMALLER = broader rafts and wider
        //                        clear lanes; larger = tighter, busier patchwork.
        //   _FoamClumpStretch  — anisotropy along the WIND (1 = round rafts; higher = long thin windrows).
        _FoamClumpStrength ("Foam clump strength (0 = even sprinkle / today)", Range(0,1)) = 0.55
        _FoamClumpScale    ("Foam clump scale (patches/unit; smaller = broader rafts)", Float) = 0.10
        _FoamClumpStretch  ("Foam clump wind stretch (1 = round rafts, higher = windrows)", Float) = 2.5

        [Header(Shared wave field (ADR 0018   trains published by WaveFieldBridge))]
        // When HiddenHarbours.Art.WaveFieldBridge publishes live wave trains (the shared deterministic
        // wave field — the SAME field the seakeeping sim samples), the swell brightness + whitecap
        // lifecycle re-key onto the REAL ADVANCING CRESTS (see WaveFieldSample below). The legacy
        // noise-swell path stays intact behind the "no trains published" fallback (edit mode / a bare
        // art scene / cycle off), and the owner's tuned _OceanSwell* values map onto the field (§(6)
        // of the ADR): _OceanSwellStrength = the brightness amplitude (unchanged role),
        // _OceanSwellSharpness = the crest-shaping exponent on the 0..1 crest signal (unchanged role),
        // _OceanSwellScale = a VISUAL wavelength scale normalized to its shipped default 0.025 (0.025
        // renders the field's TRUE wavelengths; bigger = shorter waves, the knob's legacy sense).
        //   _WhitecapOnsetAmp — the total train amplitude (m) at which whitecaps reach FULL presence
        //       (first foam from ~10% of it). This is the sea-state coupling of the reworked caps:
        //       glass = zero amplitude = zero foam, automatically; a gale = full marching whitecaps.
        _WhitecapOnsetAmp ("Whitecap onset amplitude (m of total wave amplitude for full caps)", Float) = 0.5

        // ---- ADR 0027 #3: CONVERGENCE (Jacobian) foam gate (default OFF = today) ----------------------
        // Foam today is tall-wave only (_FoamCrestGate + the whitecap lifecycle above), so CROSSING
        // trains never foam at their intersections. Where the surface PINCHES — the Jacobian of the
        // Gerstner-style drift toward crests dropping below 1 — an ADDITIONAL placement driver opens
        // ALONGSIDE the crest factor, never replacing it (the confused-sea read). The convergence term
        // is finite differences of the SAME WaveFieldSample the crests ride (C# twin:
        // WaterFoam.Convergence — change one, change BOTH in the same PR); its output is textured by
        // the existing thresholded/banded cap field, so it inherits the existing quantization.
        _FoamConvergenceStrength ("Convergence foam strength (0 = off / today)", Range(0,1)) = 0.0
        _FoamConvergencePinch    ("Convergence pinch (m; ~Gerstner Q/k — drift toward crests)", Float) = 4.0
        _FoamConvergenceStep     ("Convergence sample step (m)", Float) = 0.5

        [Header(Shoreward swell and foam bias (waves roll IN near the coast))]
        // The rolling swell + the foam drift used to follow ONLY the wandering WIND (and the tidal current),
        // and the wind blows OFFSHORE part of the time — so near the beach the wave trains and foam streamed
        // OUT to sea ("foam blowing out of the sand"). Real swell is generated far offshore and rolls
        // SHOREWARD regardless of the local wind. These BIAS the swell + foam-drift direction toward the
        // shore NEAR the coast, fading back to the wind/current direction in deep water (the open sea keeps
        // its existing wind-driven cohesion). The shore direction is derived per-pixel from the SEABED HEIGHT
        // GRADIENT (shallower = toward land), so it reads the SAME baked height map the depth/foam already
        // use — a purely VISUAL direction; it NEVER touches depth/clip/the deep tint/_WaterLevel (P1, rule 5).
        //   _ShorewardBias      — master strength (0 = old wind-led behaviour, 1 = full roll-in at the shore).
        //   _ShorewardFalloff   — the depth (m) over which the bias fades from full (at the wet edge) to none
        //                         (deep water). Smaller = the roll-in hugs the very edge; larger = it reaches
        //                         further out before the open-sea wind cohesion takes over.
        //   _ShoreSampleStep    — the world-space step (m) the gradient is sampled over. Larger = a smoother,
        //                         broader shore direction (less sensitive to height-texel noise); smaller =
        //                         it follows finer coast shape. A few decimetres reads well over the coarse bake.
        _ShorewardBias    ("Shoreward bias strength (0 = wind-led, 1 = roll in)", Range(0,1)) = 0.7
        _ShorewardFalloff ("Shoreward falloff depth (m, fades to wind out at sea)", Float) = 2.5
        _ShoreSampleStep  ("Shore gradient sample step (m)", Float) = 0.4
        //   _ShorewardDryFull / _ShorewardDryReach — the steer only acts where dry land (ground at or over
        //                         the water level at this tide) lies uphill within reach: full strength while
        //                         it is within _ShorewardDryFull metres, easing to none by _ShorewardDryReach.
        //                         A real beach keeps its roll-in exactly; the foot of a submerged bank far from
        //                         any shore (where the steer's drift offset tore a pale line through the water
        //                         at a low tide) is left on the wind. Reach 0 = steer wherever the bed slopes.
        _ShorewardDryFull  ("Shoreward steer: full while dry land is within (m)", Float) = 0
        _ShorewardDryReach ("Shoreward steer: none once dry land is past (m, 0 = off)", Float) = 0

        [Header(Shore waves   the wave trains turn to meet each beach face on)]
        // Inside a band of distance offshore (the field WaterSurface builds once from the seabed) every
        // wave train cross-fades into a copy of itself whose crests follow the shoreline, so waves arrive
        // face-on at every beach, whichever way it faces. VISUAL only. Bend 0 = the straight trains exactly.
        _ShoreWaveBend    ("Shore waves: how fully they turn to meet the beach (0 = straight)", Range(0,1)) = 0.75
        _ShoreWaveReach   ("Shore waves: how far out the turn starts (m)", Range(2,160)) = 40
        [HideInInspector] _ShoreWaveOn ("Shore wave field bound (WaterSurface sets it)", Float) = 0
        [HideInInspector][NoScaleOffset] _ShoreWaveTex ("Shore wave field (R metres offshore, GB gradient)", 2D) = "black" {}

        [Header(Shore whitecaps   the wind caps and streaks thin out and follow the turned crests near the shore)]
        // Inside the same shore band the trains turn in (_ShoreWaveReach), the wind whitecaps and the storm
        // streaks keep less of their opacity as the water shallows, and their streaks swing from the wind's
        // axis onto the turned crest line, parallel to the shore. VISUAL only. Both 0 = exactly as before.
        _ShoreCapFade     ("Shore whitecaps: how much they thin out toward the shoreline (0 = off)", Range(0,1)) = 0.6
        _ShoreCapAlign    ("Shore whitecaps: how fully their streaks follow the turned crests (0 = the wind)", Range(0,1)) = 0.75

        [Header(Beach swash   always on shoreline wash   the water runs IN and OUT)]
        _SwashAmplitude    ("Swash amplitude (m of contour excursion)", Float)   = 0.3
        _SwashSpeed        ("Swash speed (run-ups per sec; 0.16 ~ one every 6 s)", Float) = 0.5
        _SwashWavelength   ("Swash shoreward wave spacing (per m depth)", Float) = 1.2
        _SwashAlongShoreVary ("Swash along-shore desync (0..1, subtle)", Range(0,1)) = 0.35
        // How much of the swash reaches the DRAWN water edge rather than only the foam band.
        // 0 = the pre-2026-08-01 behaviour exactly (foam moves, the water's edge does not, so nothing
        // reads as water running in and out — the owner's report). Above 0 the wet edge itself advances
        // and recedes, BOUNDED by _SwashMaxEdgeShift metres of equivalent level. This is a deliberate,
        // bounded SEE != FEEL divergence: gameplay never reads the fragment, and the cap sits well inside
        // the standing "wade ~0.5 m" tolerance, so nowhere the player can stand changes meaning.
        _SwashEdgeShift    ("Swash moves the DRAWN edge (0 = foam only)", Range(0,1)) = 0.6
        _SwashMaxEdgeShift ("Swash drawn-edge cap (m of level; keep under the wade tolerance)", Range(0,1)) = 0.35
        // Glass should be near-still. Fades the swash toward this floor as the sea-state falls, reusing
        // the swell-read gate's axis (_SwellReadSeaStateLo/Hi) rather than inventing a second one.
        // 0 = no calm fade (swash identical at every sea-state); 1 = dead-still on glass.
        _SwashCalmGate     ("Swash calm fade (0 = same at all seas, 1 = still on glass)", Range(0,1)) = 0.7

        [Header(BREAKING WAVES (ADR 0040)   surf where the painted bottom and the tide say so)]
        // WHERE the surf is, is not tunable here and deliberately so: it is decided by the painted
        // seabed and the tide (depth = _WaterLevel - seabed) through the contour BreakerMath solves on
        // the sim tick. These knobs are the LOOK only — how the surf reads once physics has put it
        // somewhere. Widening or shifting the band from here would be painting surf on, which is the
        // one thing this arc exists not to do.
        _SurfStrength      ("Surf strength (0 = OFF, the exact passthrough)", Range(0,1)) = 1
        _SurfColor         ("Surf / whitewater colour", Color) = (1,1,1,1)
        // ---- ONE FOAM LANGUAGE (water-fidelity register row 2) ---------------------------------
        // _SurfColor is (1,1,1) on all nine water materials and no preset has ever moved it, so the
        // surf drew a NEUTRAL white on a sea whose own foam is (0.86,0.84,0.74) in StirredBrown and
        // (0.86,0.88,0.89) in FoggySmother — a second white, and one that never aged. At 1 the surf's
        // whitewater is born at the sea's OWN foam anchor and walks the sea's OWN blues as the bore
        // ages, through FoamAgedColor: the same function, the same _WakeFoam* knots and the same
        // palette anchors the wake buffer and the whitecaps use. 0 is the exact passthrough — the
        // flat _SurfColor, bit for bit — and is the A/B a reviewer takes. col.rgb ONLY (P1, rule 5).
        _SurfAgeStrength   ("Surf ageing (0 = one flat white; 1 = the sea's own foam walk)", Range(0,1)) = 1
        // The break line itself is denser than the whitewater trailing off it — a spilling crest
        // crumbles white at the top and thins as the bore runs in. 1 = flat (no crest emphasis).
        _SurfCrestBoost    ("Break-line density boost (1 = flat band)", Range(1,3)) = 1.6
        _SurfCrestWidth    ("Break-line width (m past the break the boost fades over)", Float) = 3
        _SurfNoiseScale    ("Surf churn blob scale", Float) = 0.9
        _SurfEvolveSpeed   ("Surf churn boil rate", Float) = 0.5
        _SurfThreshold     ("Surf churn threshold (metaball merge point)", Range(0,1)) = 0.42
        _SurfThresholdSoft ("Surf churn soft band", Range(0.001,0.5)) = 0.16
        // Posterize like every other band in this shader, with the same world-Bayer dither at the
        // edges — surf that ramps smoothly reads as airbrushed 3D, not this game.
        _SurfBands         ("Surf posterize bands (0 = smooth)", Float) = 4
        _SurfBandDither    ("Surf band dither (0 = hard steps)", Range(0,1)) = 0.7
        // THE RUN-UP WASH (owner clip review 2026-11-15): where the bore's run-up has carried the drawn
        // edge onto the sand, the wash is a thin, see-through sheet with ONE foam line on its leading
        // edge, not the opaque posterized whitewater sheet with the fringe stranded ahead of it.
        // On such a shore the fringe yields to the wash and the bore's residue is read smooth (no lattice).
        _WashSheetOpacity  ("Run-up wash: whitewater opacity on the sand (1 = opaque sheet)", Range(0,1)) = 0.2
        _WashLineWidth     ("Run-up wash: leading foam line width (m of ground up the shore normal)", Range(0,0.5)) = 0.1
        _WashLineOpacity   ("Run-up wash: leading foam line opacity (0 = no line)", Range(0,1)) = 0.85
        _WashSeawardDepth  ("Run-up wash: depth (m) seaward of the still line where the wash hands back to the surf", Range(0.01,2)) = 0.8
        _WashPresenceRamp  ("Run-up wash: bore edge blend over which the wash takes the shore from the fringe", Range(0.001,1)) = 0.1
        // The wash's look on the stretch of the SAME beach the bore does not break on (a lee), in a sea that
        // breaks somewhere: 1 = one shore language (line + see-through sheet) all along it, 0 = the fringe there.
        _WashLeeShare      ("Run-up wash: its look on the beach beside the bore, in a breaking sea (0 = fringe there)", Range(0,1)) = 1
        // The foam a wave LEAVES on the sand (owner clip review 2026-11-15, "the return/pull is jarring"): where the
        // bore's run-up reached and the edge has since drawn back, its foam stays put and thins, breaks up and fades
        // over this many seconds since the crest passed, instead of riding the edge back to the sea. 0 = none.
        _WashLeftFoamSeconds ("Run-up wash: seconds the foam left on the sand takes to fade (0 = none)", Range(0,10)) = 2
        _WashLeftFoamOpacity ("Run-up wash: opacity of the foam left on the sand", Range(0,1)) = 0.6
        // THE DRAIN (owner, 11-28: the foam "vanishes then just appears quickly, its like theres two foam bands"):
        // the foam left on the sand steps down through up to three flat tones as it fades instead of one tone cut to
        // bare, the previous crest's foam keeps draining under the new one, the bore's sheet builds over a moment
        // instead of popping on, and the left foam shares the sheet's edge tone so the two read as one body.
        // Every dial at 0 = the single tone and the instant sheet, bit for bit.
        _WashLeftFoamDrainTones ("Run-up wash: flat tones the left foam drains through (0 = one tone, as before)", Range(0,3)) = 0
        _WashLeftFoamDrainCuts  ("Run-up wash: left foam drain cuts (x,y,z of its cover)", Vector) = (0.5, 0.3, 0.15, 0)
        _WashLeftFoamDrainLevels ("Run-up wash: left foam drain tones (x,y,z of its top tone)", Vector) = (1, 0.66, 0.36, 0)
        _WashLeftFoamBreakup ("Run-up wash: how far the churn spreads each drain step in time (0 = whole band at once)", Range(0,2)) = 0
        _WashLeftFoamCarry ("Run-up wash: the previous crest's left foam keeps draining under the new one (0 = none)", Range(0,1)) = 0
        _WashLeftFoamJoin  ("Run-up wash: left foam top tone moves to the sheet's edge tone (0 = the wet film's)", Range(0,1)) = 0
        // THE LEFT FOAM'S OWN CHURN (the beach audit of 12-17: the same rounded bites, the same size, back every wave):
        // x = share of the left foam's own churn (0 = the surf's churn, bit-exact): a finer lattice turned off the
        // world axes, frozen at its crest's time so each wave leaves its own remnant and it never moves while it fades;
        // y = its detail over _SurfNoiseScale; z = metres of the broad survival field along the shore; w = its strength
        // (long stretches that hold and others that drain away).
        _WashLeftFoamForm  ("Run-up wash: left foam churn (x share, y detail, z survival metres, w survival)", Vector) = (0, 2, 8, 0.5)
        _WashDrainPatches  ("Wash drain: x sand contrast, y water share, z patch metres, w warp", Vector) = (0, 0, 0, 0)
        _WashDrainDetail   ("Wash drain: x medium, y fine, z bend (metres), w fine warp (x 0 = original)", Vector) = (0, 0, 0, 0)
        _SurfSheetBuildSeconds ("Surf: seconds the bore's sheet takes to build after its front passes (0 = instant)", Range(0,2)) = 0
        _SurfSheetSweepMps ("Surf: metres per second the sheet's front sweeps in to the waterline (0 = born over the band at once)", Range(0,10)) = 0
        _SurfSheetSweepFromMetres ("Surf: metres seaward of the waterline the sheet's sweep starts", Range(0,10)) = 0
        _SurfSheetSweepUpMps ("Surf: metres per second the sheet's front runs up the sand (0 = the sweep's speed)", Range(0,10)) = 0
        _SurfDepositSweepFromMetres ("Surf: metres seaward of the waterline the deposited foam's sweep starts, at the sheet's speed (read by the foam pass)", Range(0,10)) = 0
        // The bore's residue is read through a tent this wide (m), so the foam buffer's cells never draw a stair.
        _WashResidueSoften ("Run-up wash: residue read softening width (m; ~ the foam buffer's cell)", Range(0,0.5)) = 0.125
        // v7 (the editor look of 11-15): the breaker's lip and barrel are a crest over WATER; above the still line
        // they give way to the wash over this many metres of level, so the run-up never wears the lip as a slab.
        _WashAnatomyFade   ("Run-up wash: metres of level above the still line over which the lip and barrel give way", Range(0.001,0.5)) = 0.05
        // The most of the sand the surf's layers may hide together (the leading line aside), so the ground always
        // reads through the wash, peak or not. Also bounds the foam left on the sand. 1 = no cap.
        _WashMaxCover      ("Run-up wash: most of the sand its foam may hide, the line aside (1 = no cap)", Range(0,1)) = 0.6
        // v8 (the editor look of f07a839): the breaker's band in the water beside a beach. Where the ground this many
        // metres shoreward stands above the run-up's reach, the surf there wears the wash's language: smooth (no
        // Bayer bands), broken by its churn, capped at _WashMaxCover. A bar with water behind it keeps the open
        // breaker's look. 0 = off (the open breaker's look on every shore).
        _WashSurfReach     ("Shore surf: metres of ground shoreward that must stand above the run-up (0 = off)", Range(0,30)) = 10
        // How far the bore's energy lifts the shore surf's churn over its threshold (1 = the open breaker's lift, a
        // solid sheet at the crest; 0 = the churn alone decides, so water shows between its patches).
        _WashSurfLift      ("Shore surf: lift of the bore's energy over the churn threshold (1 = the open breaker's)", Range(0,1)) = 0
        // v9 (the fix3 editor look): the shore surf's churn is read this many times finer than the open
        // breaker's (_SurfNoiseScale), so it breaks into foam lace, not metre-wide blobs with lattice-straight edges.
        _WashSurfDetail    ("Shore surf: churn detail over the open breaker's (1 = the same scale)", Range(1,8)) = 3
        // THE ONE SURF LOOK (the beach audit of 12-17: a ruler-straight cut across the band where the shore zone ended,
        // and opaque slabs on the bars at low tide): the shore surf's look is worn by every breaker at least this much,
        // so the two looks cannot meet on a seam. Only the look: the shore zone still decides the gate's box and the
        // envelope reads. 0 = the shore zone alone, bit-exact.
        _SurfShoreLook     ("Shore surf: its look on every breaker, not only beside a beach (0 = the shore zone alone)", Range(0,1)) = 0
        // THE SHORE SURF BY AGE (the same audit: one flat white veil, front and back alike): x = seconds behind its
        // front the shore surf in the water keeps its top tone (the bright lip; 0 = off, bit-exact), y = the share of
        // its weight it keeps once older (so it steps down to the edge tone), z = the cap the fresh lip may reach over
        // _WashMaxCover, w = seconds over which the older sheet falls on from y (it drains through the flat tones to
        // bare water, holes first where the churn is low). The run-up on the sand is not touched.
        _SurfShoreAge      ("Shore surf by age: x fresh seconds, y older share, z fresh cap, w drain seconds", Vector) = (0, 1, 0, 1)
        // THE SHORE LIP (the same audit, proved by the layer captures: the solid white band was the LIP, drawn 1
        // across its whole _SurfLipWidth and broken only on the churn _WashSurfEven had already evened): x = its width
        // under the surf look worn off the beach (bars, ledges; beside a beach it keeps its width) over _SurfLipWidth
        // (1 = as wide), y = how much of the churn's own tear it keeps, read
        // before the evening (0 = the evened break alone, bit-exact), z = the share of a
        // bank below which its tears are one thin tone (0 = off, bit-exact), w = how far the small bites out of the crest's
        // leading edge (_SurfRafts) keep to the crest and spare the foam already on the water (0 = they cut both, bit-exact).
        _SurfShoreLip      ("Shore surf lip: x width share, y tear (0 = the evened break alone), z bank share below which a tear is one thin tone (0 off), w leading bites spare the older foam (0 off)", Vector) = (1, 0, 0, 0)
        // THE SHORE SURF'S OPENINGS (the blind verdict of 12-17: the torn lip's holes were round soft grey stains, the
        // sheet behind an even milky veil): water opens through the shore surf where a ragged churn read falls under a
        // threshold that grows with the foam's age, as a hard step on the art grid, so the holes are irregular, flat
        // and change with the water. x = the share open at the lip's leading edge and in the fresh sheet, y = at the
        // lip's back edge, z = in the oldest sheet (growing from x with the age dial's fall), w = the weight of the finer second read that rags the
        // edges. y 0 = off, bit-exact. Twins: WaterSurface.ShoreSurfOpenThreshold / ShoreSurfOpenField.
        _SurfShoreOpen     ("Shore surf openings: x open at the front, y at the lip's back, z in the oldest sheet, w rag", Vector) = (0, 0, 0, 0)
        // Keep the lip's full reach. On its opening field the cut for white rises towards the back.
        // Below white use the shore edge tone for z, then the thinner w tone. Requires the shore openings.
        _SurfLipTones      ("Breaker lip: x front cut, y back cut (0 = off), z edge interval, w thin cover", Vector) = (0, 0, 0, 0)
        // The lip projected onto flooded sand shares a crest along the whole normal. Drain it in patches.
        _SurfLipDrain      ("Flooded sand lip: x opening cut (0 = off), y age gain, z inland gain, w edge cover", Vector) = (0, 0, 0, 0)
        // All zero keeps the existing lip and residue. z draws from the local deposit up to one broad
        // freshness footprint seaward. With z enabled, w limits double coverage at this join.
        _SurfJoin          ("Surf joins: x shore reach m, y freshness variation, z deposit share, w lip overlap", Vector) = (0, 0, 0, 0)
        _SurfOverlap       ("Surf overlap: x trailing cut (0 off), y start behind lip, z full cut behind lip, w freshness recovery", Vector) = (0, 0, 0, 0)
        _SurfContrast      ("Beach surf: x deposit cut (0 off), y thin share, z crest cap, w front tear relief", Vector) = (0, 0, 0, 0)
        _SurfWeakCrest ("Steep beach, no lip: x crest size that lays no sheet, y size that lays it whole (0 off)", Vector) = (0,0,0,0)
        _WashSandFade ("Flooded sand: start share, attenuation, patch metres, onset variation", Vector) = (0,0,0,0)
        _SurfRafts ("Beach foam: spacing m, warp, torn margin, opening strength", Vector) = (0,0,0,0)
        _SurfUndertone ("Beach foam: x opening cut, y extra cut behind lip, z feather, w drain mix", Vector) = (0,0,0,0)
        _SurfEdgeBend ("Beach breaker edge: x bend m (0 off), y main cell m, z small cell m, w slide m/s", Vector) = (0,0,0,0)
        _WashLipLobes ("Wash lip in lobes: x widest lobe over the line width (0 off), y edge stands up m, z broad lobe m, w small lobe m", Vector) = (0,0,0,0)
        _SurfArrivalCover  ("Incoming beach foam: minimum tone in the crest and new wash (0 off)", Range(0,1)) = 0
        _SurfBank          ("Bank foam: x seaward reach m (0 = off), y clear depth m, z lip width share, w lip and left foam cut", Vector) = (0, 0, 0, 0)
        _WashBend          ("Wash line bends: x alongshore reach m (0 = off), y thin turn, z cut turn, w thin cap", Vector) = (0, 0, 0, 0)
        _WashHighWater     ("High wash: x full tide above datum m (0 off), y patch m, z outer sand loss, w white cut", Vector) = (0, 0, 0, 0)
        _SurfBankTaper     ("Bank tips: x lip cut floor, y left foam recovery, z back probe m, w turn to start narrowing (0 off)", Vector) = (0, 0, 0, 0)
        _SurfLipTravel     ("Breaker lip travel: x share (0 = off), y lead in steps, z distance scale, w inner share", Vector) = (0, 0, 1, 0)
        // THE SHORE SURF'S OLDER FOAM (the same verdict: an even milky veil with soft edges, small bright round dots in
        // it): under the surf look the bore's residue opens on the same field as the surf, from _SurfShoreOpen.x while
        // fresh to x here as it ages (0 = no openings, bit-exact), and its colour walks in y flat tones (0 = the smooth
        // walk, bit-exact), its freshness read over z metres so a lone fresh buffer cell (the dots) cannot lift a tone
        // on its own (0 = the residue's own read). w = the least wash share where a wave breaks. Twins: WaterSurface.ShoreResidueOpenThreshold /
        // ShoreResidueFreshTone.
        _SurfShoreResidue  ("Shore surf older foam: x open when oldest, y colour tones, z freshness read metres, w least share where a wave breaks (0 off)", Vector) = (0, 0, 0, 0)
        // THE SHORE FOAM'S MARBLING (the owner, 11-25: "the shoreline foam still exhibits marbling ... smoother and
        // less distracting"). The shore surf's whitewater is its churn thresholded, patches with water between them,
        // and the wash and the shore line then tear what is left with the one foam sheet's fine lace: together a
        // veined, marbled band. These two dials calm it without moving it: where the foam is and when it comes and
        // goes are still the bore's (its energy, its age, the swash), only the pattern inside the band evens out.
        //   _WashSurfEven      - how far the shore surf's churn, and the breaker's own churn by the shore share beside a
        //                        beach, is flattened toward its middle before the threshold (0 = the broken patches,
        //                        bit-exact; 1 = an even sheet that is as dense as the bore's energy, so it thins
        //                        smoothly shoreward as the bore ages). Behind a bar and on the open sea nothing moves.
        //   _ShoreLaceContrast - how much of the one foam sheet's lace the shore's own foam (the wash, its leading
        //                        line and the shore line, and the breaker beside a beach by the shore share) still
        //                        shows (1 = the full torn lace, bit-exact; 0 = none: the sheet thins evenly with its
        //                        age instead of breaking into veins).
        //   _ShoreLaceSize     - how much broader that remaining lace is than the open water's (1 = the same, bit-exact;
        //                        higher = slower, softer variation).
        _WashSurfEven      ("Shore surf: churn flattened toward an even sheet (0 = broken patches)", Range(0,1)) = 0
        _ShoreLaceContrast ("Shore foam: share of the one foam lace it shows (1 = full lace)", Range(0,1)) = 1
        _ShoreLaceSize     ("Shore foam: lace size over the open water's (1 = the same)", Range(1,8)) = 1
        // On the art grid, the shore lace is read as the max over the art cell's four corners (1) instead of its
        // centre (0), so a vein thinner than a cell stays a continuous stroke. Off the art grid it does nothing.
        [Toggle] _ShoreLaceCellMax ("Shore foam: lace read over the art cell's corners", Float) = 1
        // The break gate beside a beach reads the depth averaged over this many metres ALONG the shore: the 8-bit
        // painted height holds one code for ~3 texels along a shore and steps 0.047 m, so its break contour stood in
        // square steps (one texel run, ~20 px of rise at 96 px/m). Averaged over a run, the contour is smooth. 0 = off.
        _WashSurfSmooth    ("Shore surf: metres along the shore the break gate's depth is averaged over (0 = off)", Range(0,4)) = 1.5
        // The wash's ground frame (the beach projection's normal and slope, and the line's tap) is read over this many
        // metres either side, so a gravel mound smaller than that no longer turns the shore normal round.
        _WashGroundScale   ("Run-up wash: metres either side the ground's normal and slope are read over", Range(0.1,4)) = 1.5
        // Inside the surf zone the swell has BROKEN: what runs up the beach is the bore, refracted to the shore.
        // The unbroken swell's light (its height, slope and crest shading) yields to it by this much there, so
        // an oblique offshore crest no longer slides ALONG the wash. 0 = the swell draws through the surf.
        _SurfSwellYield    ("Surf: how far the swell's light yields to the bore inside the surf zone (0 = none)", Range(0,1)) = 1
        // The swell refracts before it breaks: over the last metres of depth its crests swing to the shore, so an
        // offshore heading drawn there slides ALONG the beach (the 2026-11-15 clip: the shallows' caustics and
        // swell shading ran alongshore at 8-9 m/s). Over this depth band (m) the swell's light yields to the
        // shore-normal surf by _SurfSwellYield, as it does inside the break. 0 = only the break gate yields.
        _SwellShoalDepth   ("Surf: depth (m) over which the offshore swell's light yields to the shore-normal surf (0 = off)", Float) = 1.5
        // Owner ruling 2026-08-28: where the sea is actually breaking, the computed whitewater takes the
        // shore fringe's place — the fringe was always the geometric stand-in for it. 0 = keep both
        // (today's look exactly, the passthrough); 1 = physics wins wherever the whitewater is alive.
        // B1 FRINGE PROPERTY BEGIN
        _SurfFringeSequenceStrength ("Fringe follows bore (0 = previous look)", Range(0,1)) = 0
        // B1 FRINGE PROPERTY END
        _SurfSupersedeFringe ("Surf supersedes the shore fringe (0 = keep both)", Range(0,1)) = 1

        [Header(PLUNGING anatomy   the lip the barrel the pocket   ONLY where the slope earns it)]
        // These dress a break the SEABED has already classified as plunging (Iribarren, Battjes'
        // thresholds, published in _BreakerAnatomy). None of them can put a barrel anywhere: at
        // spilling slopes the plunging weight is 0 and every term below multiplies out. That is the
        // claim ADR 0040 makes and these knobs must never be able to relax it.
        _SurfPlungeStrength ("Plunging anatomy strength (0 = spilling look everywhere)", Range(0,1)) = 1
        // The crest of a plunging breaker outruns its own base and lands AHEAD of it. Metres of throw
        // per metre of (depth-limited) wave height.
        _SurfLipThrow      ("Lip throw (m of forward throw per m of wave height)", Range(0,3)) = 1.1
        _SurfLipWidth      ("Lip width (m)", Float) = 1.2
        _SurfLipColor      ("Lip colour (the thrown crest, brightest thing in the surf)", Color) = (1,1,1,1)
        // The BARREL is the hollow the thrown lip encloses — it is dark because it is in the lip's
        // shadow, which is the whole reason a tube reads as a tube.
        _SurfBarrelShade   ("Barrel shading (how dark the hollow under the lip goes)", Range(0,1)) = 0.55
        _SurfBarrelColor   ("Barrel colour (the shadow inside the curl)", Color) = (0.16,0.26,0.34,1)
        // A shadow is the water it falls on, darker: a fixed barrel colour read as a cool blue stripe on a
        // warm dusk shore. The barrel is drawn toward its own water darkened to _SurfBarrelBodyDark of its
        // brightness, by this share (0 = the fixed _SurfBarrelColor, the older barrel exactly).
        _SurfBarrelBodyShare ("Barrel: share taken from the water under it (0 = the fixed colour)", Range(0,1)) = 0
        _SurfBarrelBodyDark  ("Barrel: brightness of its water kept in the hollow", Range(0,1)) = 0.6
        // The POCKET is the powerful peeling zone beside the curl: breaking hard, broken JUST now.
        _SurfPocketWidth   ("Pocket width (m past the break it stays powerful)", Float) = 4
        _SurfPocketBoost   ("Pocket density boost", Range(1,3)) = 1.7

        [Header(THE BORE   ADR 0040 rev 3   one crest at a time   all three ship at 0 which is today)]
        // The surf's CLOCK (BreakerMath's bore: the field's published phase at the break line, carried
        // inshore by the march's own travel time) exists per pixel whether or not these dials use it.
        // Each dial is an exact passthrough at 0 — the steady boil, today's look — and the check-in
        // plates were shot with all three at 1. The physics (pulse sharpness, sets, Hunt's run-up and
        // its cap) are GameConfig.Breakers, published in _BreakerBore; these are the look only.
        _SurfBeatStrength  ("Bore beat: the sheet and the lip/barrel/pocket pulse with the crest (0 = steady)", Range(0,1)) = 0
        _SurfRunUpStrength ("Bore run-up moves the drawn wet edge where a bore is alive (0 = the cosmetic swash only)", Range(0,1)) = 0
        _SurfFrontSlope    ("Bore front relief: the breaking face for the lamp and the sun (0 = no face)", Range(0,2)) = 0
        // Read by C# only (WaterSurface mirrors it to the foam registry like _WakeFoamStrength): the
        // ADVECTED wake buffer gains a source under every bore front, so a wash leaves foam BEHIND it
        // that ages, drifts and dies on the buffer's own clocks. Needs _WakeFoamStrength > 0 to draw.
        _SurfDepositStrength ("Bore foam DEPOSIT into the advected wake buffer (0 = none)", Range(0,2)) = 0

        [Header(Shore band quantization   the 8 bit height map is why the foam edge draws LINES)]
        // The foam band's edge is an ISO-CONTOUR of a depth that inherits the seabed height texture's
        // 8-bit quantization (3.91 cm per code over the -4..+6 m range, bilinear at ~2 px/m). Where the
        // seabed is near-flat — the sandbar flats, exactly where the owner photographed the defect — one
        // code step spans METRES, so an entire texel row crosses the smoothstep at once and the edge
        // snaps to the texel lattice as a straight line. Offsetting the contour per Bayer cell scatters
        // the crossing depth across the row, which is the same instrument every OTHER band in this shader
        // already uses. In metres of depth; ~half a height code is the natural size. 0 = the old contour.
        _FoamEdgeDither    ("Foam edge dither (m of depth; 0 = the old lattice-locked contour)", Float) = 0.02
        // The shore cosmetics (fringe wiggle + swash) scale their depth offsets by the LOCAL seabed slope
        // so the authored amplitudes read as CONTOUR metres on any coast (the 2026-07-23 swirl fix). On
        // the flats the measured gradient is ~0 — the height map is literally flat across whole texel
        // runs — which multiplied both to nothing precisely where they were needed. This floors the slope
        // the cosmetics scale by, so a flat beach behaves like a flat beach (long, low run-up) instead of
        // a dead one. Deliberately below the 0.18 m/m reference coast the swirl guard renders, so every
        // slope that guard measures is untouched. 0 = the old slope-blind-on-flats behaviour.
        _ShoreSlopeFloor   ("Shore cosmetic slope floor (m/m; flats keep breakup + swash)", Range(0,1)) = 0.15

        [Header(Organic shore fringe (LOOK ONLY prototype   default OFF   ADR 0012))]
        // A revertible, defaults-off COSMETIC prototype (ADR 0012 exploration) so the owner can SEE an
        // organic, wiggly coast on the glassy-calm St Peters bar and judge it by feel. It perturbs a
        // LOCAL, foam-only "cosmetic depth" (depthC) near the waterline with pixel-grid-quantized noise,
        // and feeds THAT into the VISIBLE shore read ONLY — the see-through-shallows alpha fringe + the
        // foam/shallow band. It NEVER touches the real `depth`/`clip()` (the gameplay waterline where the
        // player wades), the deep tint, the caustic gate, or _WaterLevel — so the sim/walkability edge is
        // untouched by construction (P1 integrity, CLAUDE.md rule 5). Unlike the chop-gated `warp`, the
        // wiggle is ALWAYS-ON (not sea-state-gated) so it reads even on dead-calm glass — that is the point.
        // Sim-true promotion (mirroring this into the real clip contour / PaintedHeightField) is a SEPARATE
        // owner-gated decision (ADR 0012), deliberately NOT done here.
        //   _ShoreNoise      — cosmetic fringe amplitude (m). 0 = byte-identical to today's clean iso-contour.
        //   _ShoreNoiseScale — the pixel-grid noise frequency (bigger = finer, busier wiggle; smaller = broad lobes).
        //   _ShoreNoiseBand  — the depth (m) half-band around the waterline the fringe lives in (0 outside it).
        _ShoreNoise        ("Shore fringe amount (m, 0 = off / today's clean edge)", Float) = 0
        _ShoreNoiseScale   ("Shore fringe noise scale (bigger = finer wiggle)", Float)      = 0.6
        _ShoreNoiseBand    ("Shore fringe depth band (m around the waterline)", Float)      = 0.8

        [Header(Specular glints (layer 4))]
        _SpecColor      ("Specular color", Color)       = (1.0, 0.98, 0.86, 1.0)
        _SpecAmount     ("Specular amount (0..1)", Range(0,1)) = 0.35
        // x how fast (m/s, downwind) the sparkles' tilt field runs with the waves (0 = still, as before).
        _SpecRide       ("Specular sparkles ride (x m/s downwind)", Vector) = (0, 0, 0, 0)
        _SpecSharpness  ("Specular sharpness", Float)   = 18
        _LightDir       ("Implied light dir (xy)", Vector) = (-0.6, 0.8, 0, 0)

        [Header(Caustics (layer 5  shallows))]
        _CausticColor   ("Caustic color", Color)        = (0.75, 0.95, 0.92, 1.0)
        _CausticAmount  ("Caustic amount (0..1)", Range(0,1)) = 0.3
        _CausticShelter ("Caustic reduction in cut-off water", Range(0,1)) = 0
        _CausticShadow  ("Caustic reduction in projected sun shadows", Range(0,1)) = 0
        _CausticScale   ("Caustic scale", Float)        = 0.9
        _CausticDepth   ("Caustic max depth (m)", Float) = 1.4

        [Header(Sky reflections (sea state driven   STRONG sharp on CALM   gone in a storm))]
        // A FAKED reflection layer (single-pass, in-shader — NO reflection camera / extra render pass, which
        // would need wiring we cannot verify and blow the perf budget). On CALM/glassy water it adds a clean,
        // mirror-like sheen: it reflects the CURRENT SKY colour (the day/night _DayNightTint global — warm at
        // dusk, dark at night, bright at noon) smeared down the surface as a vertical-ish band (the stylized
        // mirror cue), plus a BRIGHTER sun streak/glitter sitting where the global sun is (_SunDir/_SunElevation).
        // As the sea-state (_Chop) rises the reflection SHARPNESS drops (it smears/scatters across the chop) and
        // its STRENGTH falls, reaching ~0 by _ReflectionFadeChop (a storm doesn't mirror); wind (_Roughness)
        // additionally dims + scatters it. So calm => strong+sharp, lively => broken+dim, gale => gone. col.rgb
        // ONLY: it adds to the colour like every other water layer and NEVER touches depth/clip/the deep tint/
        // the caustic gate/_WaterLevel (P1 integrity, CLAUDE.md rule 5). Master 0 = off = today's look.
        //   _ReflectionStrength   — master opacity dial (0 = OFF / today's look, 1 = full strong mirror at calm).
        //   _ReflectionFadeChop   — the _Chop sea-state at which the reflection has fully faded to nothing.
        //   _ReflectionWindFade   — how much wind/_Roughness ADDITIONALLY dims the reflection (a breezy sea).
        //   _ReflectionChopScatter/_ReflectionWindScatter — how much chop / wind SMEAR (soften) the reflection.
        //   _ReflectionSkyTint    — how much of the reflection is the current SKY colour (the _DayNightTint).
        //   _ReflectionColor      — the base reflected-sky colour used when the day/night cycle is not running.
        //   _ReflectionSmear      — the vertical smear length of a SHARP (calm) reflection, in metres.
        //   _ReflectionSunStreak  — intensity of the brighter sun glitter/streak that sits toward the sun.
        //   _ReflectionSunSharp   — how tight the sun streak reads at calm (higher = a narrower hotter streak).
        _ReflectionStrength    ("Reflection strength (master; 0 = off)", Range(0,1)) = 0.6
        _ReflectionFadeChop    ("Reflection fade-out sea-state (_Chop where it is gone)", Range(0,1)) = 0.6
        _ReflectionWindFade    ("Reflection wind dim (0 = wind ignored, 1 = wind kills it)", Range(0,1)) = 0.5
        _ReflectionChopScatter ("Reflection chop scatter (chop smears it)", Range(0,4)) = 1.5
        _ReflectionWindScatter ("Reflection wind scatter (wind smears it)", Range(0,4)) = 0.8
        _ReflectionSkyTint     ("Reflection sky tint weight (use the day/night sky)", Range(0,1)) = 0.85
        _ReflectionColor       ("Reflection base sky color (cycle-off fallback)", Color) = (0.62, 0.74, 0.86, 1.0)
        _ReflectionSmear       ("Reflection vertical smear length (m, at calm)", Float) = 1.6

        // ---- THE MIRROR'S FORM (owner ruling 2026-09-02: "we need reflections on water") ---------------
        // The reflected CONTENT was never the problem — the sky colour, the clouds, the moon's disc and its
        // glitter path, the stars, the object reflections are all what he means by reflections, and they
        // stay. The FORM was: at calm the sheen above is a sin() of world-Y at a FIXED 1.6 m wavelength,
        // cubed — a striped rug, and the plate diagnostic showed the stripes ARE the reflection (zeroing
        // _ReflectionStrength took the glass sea's mean luma from 0.46 to 0.05; register row 5).
        //
        // A mirror does not have a wavelength. It has a SURFACE: a level facet returns the sky to the eye,
        // a tilted one returns something else, so the mirror breaks up exactly where the water TILTS. That
        // is what these drive it off — the shared wave field's OWN analytic slope, the same one the swell
        // face shading and the lamp's relief read (ADR 0018: one field, one slope, one computation), at the
        // drawn frequency scale and already pixelized in world space. A dead calm has no tilt anywhere and
        // reads as a sheet of sky; a light air puts a slow, broad, organic shimmer on it; chop dissolves it
        // without any need for a chop RAMP, because chop IS tilt (register row 13).
        //
        // _MirrorForm 0 = today's stripe, EXACTLY. col.rgb ONLY (P1, rule 5).
        _MirrorForm      ("Mirror form (0 = the shipped 1.6 m stripe; 1 = the surface's own tilt)", Range(0,1)) = 1
        _MirrorSheen     ("Mirror sheen (how much sky a LEVEL facet returns)", Range(0,2)) = 0.3125
        _MirrorTiltScale ("Mirror tilt break-up (how fast a tilted facet stops returning the sky)", Range(0,40)) = 6
        // The break-up's knee: 0 = 1/(1 + k|s|), whose cusp at zero slope drew a thin bright line along every
        // crest and trough of the fine trains (the open-sea audit's calm-water scratches); 1 = 1/(1 + (k|s|)^2),
        // a round peak. 0 is the older read, bit-exact.
        _MirrorTiltSoft  ("Mirror tilt knee (0 = sharp cusp, 1 = soft round)", Range(0,1)) = 0
        _ReflectionSunStreak   ("Reflection sun streak intensity", Range(0,2)) = 0.9
        _ReflectionSunSharp    ("Reflection sun streak sharpness", Float) = 6.0
        // The streak's glints were the contour lines of two noises: long thin loops over a breeze. x the share of
        // the broken form (0 = the loops, bit-exact), y the piece size (m), z the share of pieces dropped, w the
        // level a glint must reach to light: above it a flat crisp highlight, below it nothing.
        _SunStreakBreak        ("Sun streak pieces (x share, y piece size m, z dropped, w crisp level)", Vector) = (0, 0.5, 0.5, 0.5)
        // x the cloud bands' cross-wind squeeze (0 = 2.5, as before). y, z, w unused.
        _CloudForm             ("Cloud bands (x cross-wind squeeze; 0 = 2.5)", Vector) = (0, 0, 0, 0)
        // The broken glints read too faint and a breeze read as fog. x how much brighter a kept glint shines where
        // its facet faces the sun (0 = off), y how squarely it must face it (the cosine), z the least sun it keeps
        // when the sun is low (golden hour), w the light and dark the small faces take from the surface.
        _SunGlintCrisp        ("Sun glints, crisp (x gain, y facing, z low-sun floor, w face light/dark)", Vector) = (0, 0.3, 0.3, 0)
        // x the sea state (_Chop) where the crisp glints and face light begin, y where they are whole: a calm keeps
        // its mirror and a fog its grey; y 0 = no gate.
        _SunGlintSea          ("Sun glints, crisp, need a sea (x chop where they start, y chop where whole)", Vector) = (0, 0, 0, 0)
        // x the share of the glints' sun-facing test taken from a fixed hash instead of the swell (the swell swung
        // the whole frame from bare to covered), y the art cells of the cut that shortens the strokes and breaks
        // their loops and big chips, z the share of cut cells kept, w the most a crisp glint adds (0 = no cap).
        _SunGlintTame         ("Sun glints, tamed (x steady facing, y cut cells, z cut kept, w brightness cap)", Vector) = (0, 2, 1, 0)
        // x 0 keeps the old cut exactly. y is the spacing in art cells before empty groups are dropped.
        // z scales the capped light on the grouped strokes, w lifts warm ripple tips within RIPPLE_ADD_CEIL.
        _SunGlintGroups       ("Sun glint groups (x share, y spacing, z light gain, w low sun ripple gain)", Vector) = (0, 18, 1, 0)

        [Header(Object reflections (ADR 0027 num 8)   the HHReflect list warped by the wave field)]
        // Boats, wharf and bankside trees REFLECT in the water. _HHReflectTex is a fourth filtered
        // renderer list (LightMode HHReflect, gated on ReflectionRegistry.RenderingLayer) drawn
        // MIRRORED about each renderer's published ground-contact pivot (ADR 0026) by
        // IsoFacetHullFeature; this shader samples it with the lookup WARPED by the SAME
        // WaveFieldSample() the hull rides, so a reflection wobbles on the very crests the boat is
        // riding. No new sim uniform: the warp reuses the shared field (ADR 0018).
        //   ⚠️ THE LOOKUP SNAPS IN WORLD SPACE, never screen/RT space. The RT is screen-space by
        //   nature, and with CameraFollow panning behind the boat a screen-snapped lookup CRAWLS on
        //   every pan — the one artefact that would make this read as a screen filter instead of a
        //   reflection. Twin: WaterReflectionWarp.WarpedSampleWorld (and ScreenSnappedSampleWorld,
        //   which exists only so the tests can measure the crawl it causes).
        //   Sea-state response is INHERITED, not re-invented: ReflectionStrength()/Sharpness() above.
        //   Zero cost when idle: with no ReflectiveObject alive the feature enqueues no pass, the
        //   fallback 1x1 clear texture is bound, and the block below is skipped at strength 0.
        _ObjectReflectStrength ("Object reflection strength (0 = off / today)", Range(0,1)) = 0.0
        _ObjectReflectWarp     ("Object reflection wave warp (m per unit slope)", Float) = 0.35
        _ObjectReflectSink     ("Object reflection sink with depth (0 = no fade)", Range(0,1)) = 0.35
        // A boat's reflection outlasts the sky mirror on a gentle sea (it breaks up, it does not vanish):
        // its own chop fade, used only when LONGER than _ReflectionFadeChop (0 = inherit, today).
        // And it holds its read in low light: the frame is multiplied by the day/night tint after this
        // shader, so a dusk reflection is lifted by (1 + this x darkness), darkness = 1 - tint luma
        // (0 at full day, so noon is unchanged; 0 = no lift, today). Twin: WaterReflection.ObjectReflectionWeight.
        _ObjectReflectFadeChop ("Object reflection chop fade (0 = inherit the sky mirror's)", Range(0,1)) = 0.0
        _ObjectReflectLowLight ("Object reflection low-light lift (0 = none)", Range(0,6)) = 0.0

        [Header(Sky CONTENT reflection (clouds   moon glitter   stars   day night driven))]
        // This is a three-quarter top-down game: the player never sees the sky directly, so the WATER's reflection is the
        // ONLY place the sky appears. On top of the sky-COLOUR mirror + sun glint above, this reflects SKY
        // CONTENT — drifting CLOUDS (day + night), the MOON with a shimmering vertical glitter PATH (night), and
        // faint STAR sparkle (night). All of it INHERITS the existing sea-state fade (strong on CALM/glassy
        // water, gone in chop/storm — a storm doesn't mirror) and rides the surface ripple; the moon/stars
        // additionally GATE ON by night (darkness from the day/night _DayNightTint), clouds read day and night.
        // The clouds DRIFT along the shared sim wind (_WindWorld, the SAME global the grass + water read) so the
        // sky moves cohesively with the scene. col.rgb ONLY: it ADDS to the colour like every other water layer
        // and NEVER touches depth/clip/the deep tint/the caustic gate/_WaterLevel (P1 integrity, CLAUDE.md
        // rule 5); _SkyReflectionStrength = 0 returns the exact pre-feature (sky-colour + sun) look.
        //   _SkyReflectionStrength — master for ALL sky-content (clouds + moon + stars); 0 = today's look.
        //   _CloudStrength/_CloudScale/_CloudDriftSpeed/_CloudSoftness/_CloudColor — the drifting cloud bands.
        //   _MoonStrength/_MoonSize/_MoonGlitter/_MoonGlitterLength/_MoonColor — the moon disc + glitter path.
        //   _StarStrength/_StarDensity/_StarTwinkleSpeed — the faint twinkling star sparkle (night).
        //   _NightStart/_NightSoftness — the darkness (from _DayNightTint) at which the moon/stars fade in.
        //   _SunGlitterStrength/_SunGlitterColor — the SUN glitter path (the moon column's golden-hour twin):
        //       a warm glitter column toward the LOW sun at dawn/dusk, gone by high noon and below the horizon
        //       (SunGlitterGate over _SunElevation). Shares the moon's geometry knobs (_MoonGlitterLength =
        //       reach, _MoonSize = column width basis) so the two paths stay visually consistent (rule 6).
        _SkyReflectionStrength ("Sky content reflection master (0 = off / today's look)", Range(0,1)) = 0.7
        _CloudStrength    ("Cloud reflection strength", Range(0,1)) = 0.5
        _CloudScale       ("Cloud reflection scale (small = bigger clouds)", Float) = 0.06
        _CloudDriftSpeed  ("Cloud drift speed (along the wind)", Float) = 0.06
        _CloudSoftness    ("Cloud edge softness (0 = crisp, 1 = wispy)", Range(0,1)) = 0.6
        // How much of the camera's ground position the cloud reflection is anchored to: 1 = fixed to the screen
        // (the older look, bit-exact), 0 = fixed to the water; between, a distant sky's slower slide.
        _CloudCameraShare ("Cloud anchor: share of the camera (1 = screen, 0 = water)", Range(0,1)) = 1
        // The clouds in flat tones on the art grid: the soft cover rounded by hard thresholds to this many flat tones
        // above clear (no dither, no ripple), so the reflection never draws a smooth ramp. Twin:
        // WaterReflection.CloudToneFlat. 0 = the soft, rippled cover as before, bit for bit.
        _CloudTones       ("Cloud reflection flat tones above clear (0 = smooth)", Range(0,4)) = 0
        _CloudColor       ("Cloud color (pale; tinted warm at dusk by the sky)", Color) = (0.86, 0.88, 0.92, 1.0)
        // The clouds' NIGHT share is MOONLIT (owner playtest 2026-07-23: the compensated full-strength night
        // clouds veiled the dimmed sea white). Scaled by the moon's presence x brightness; this dials the
        // faint moonlit remainder. 1 = the pre-fix full-strength night clouds EXACTLY; 0 = clouds gone at night.
        _CloudMoonlitVis  ("Cloud night visibility under a lit moon (1 = legacy full)", Range(0,1)) = 0.35
        _MoonStrength     ("Moon reflection strength (night)", Range(0,2)) = 0.9
        _MoonSize         ("Moon reflected disc size (m)", Float) = 1.2
        _MoonGlitter      ("Moon glitter path intensity", Range(0,2)) = 1.0
        _MoonGlitterLength("Moon glitter path length (m, descending column)", Float) = 9.0
        _MoonColor        ("Moon color (cool silver)", Color) = (0.78, 0.84, 0.95, 1.0)
        _StarStrength     ("Star sparkle strength (night, faint)", Range(0,1)) = 0.18
        _StarDensity      ("Star sparkle density (higher = more, smaller stars)", Float) = 7.0
        _StarGlint        ("Star glints (x share, y art px per m, z facet sharpness, w brightness)", Vector) = (0, 32, 3, 1)
        _MoonFacet        ("Moon facets (x share, y art px per m, z facet sharpness, w facet length px)", Vector) = (0, 32, 3, 3)
        _StarTwinkleSpeed ("Star twinkle speed", Float) = 1.4
        _NightStart       ("Night content start (darkness 0..1 where moon/stars fade in)", Range(0,1)) = 0.35
        _NightSoftness    ("Night content dusk ramp width", Range(0,1)) = 0.3
        // The moon/stars must not draw while the sun is still up: darkness alone let a dim dusk tint raise
        // them at 20:00 (grey star squares, a pale moon blob). Fades night content to 0 as the sun's
        // elevation climbs from 0 to this value. 0 = off (darkness-only gate, the old look).
        _NightSunCutoff   ("Sun elevation above which no moon or stars draw (0 = off)", Range(0,0.5)) = 0.1
        _SunGlitterStrength ("Sun glitter path intensity (golden hour; 0 = off)", Range(0,2)) = 0.6
        _SunGlitterColor  ("Sun glitter color (warm gold)", Color) = (1.0, 0.82, 0.55, 1.0)
        // The sun path's FORM. 0 = the shipped ridged-noise lanes, exactly. 1 = sparkles: short level dashes
        // that are born, flare and die on a world-fixed grid, thick in a lane through the viewer toward the
        // sun and thin everywhere else. The lanes are metres wide at this scale and read as orange loops on
        // open water; a sun path is made of small glints. Twin: WaterLowSun.Sparkle*.
        _SunGlitterForm   ("Sun glitter form (0 = lanes, 1 = sparkles)", Range(0,1)) = 0
        _SunGlitterCell   ("Sun sparkle grid (x,y = cell metres, z = share of cells lit in the lane, w = lives per second)", Vector) = (0.5, 0.25, 0.35, 1.2)
        _SunGlitterDash   ("Sun sparkle dash (x = half length m, y = half thickness m, z = lane half width m, w = share lit outside the lane)", Vector) = (0.09, 0.016, 3.0, 0.15)
        _SunGlitterSpark  ("Sun sparkle brightness (a gain on the sparkle form only)", Range(0,16)) = 1
        // The most light one glint adds (x share, 0 = off, exact; y the ceiling, kept under the grade's bloom
        // threshold so a glint stays a crisp art pixel instead of a soft blot).
        _SunGlitterCeil   ("Sun glint ceiling (x share, y most light one glint adds)", Vector) = (0, 0.6, 0, 0)
        // The sparkles' grid read at a position carried along the wind at the wind chop's own speed, so the glints
        // ride the ripples that make them instead of blinking on a grid nailed to the world (the dusk clip's
        // "fixed yellow dashes"). 0 = the world-fixed grid exactly. Twin: WaterLowSun.SparkleDrift.
        _SunGlitterDrift  ("Sun sparkle drift (0 = a world-fixed grid, 1 = they ride the wind chop)", Range(0,4)) = 0

        [Header(LOW SUN (the sea at sunrise and sunset))]
        // The whole frame is multiplied by _DayNightTint after this shader (ADR 0013). Two things go wrong for
        // the sea when that tint is strongly coloured, and both are answered inside one window over the sun's
        // elevation (LowSunWeight: 0 below _LowSunWindow.x, 1 from the horizon up to .y, 0 again from .z up, so
        // the high-sun day and the night are untouched, bit for bit). Twin: WaterLowSun.
        //   _LowSunSheen: a multiply can only darken, so under a red-gold tint the sea was the noon sea made
        //       dark and brown, with no light on it. At low sun the sea is lit by the glowing sky it mirrors:
        //       this adds that glow, gold toward the sun (_LowSunSkyNear) and dusk-rose away from it
        //       (_LowSunSkyFar), brighter on faces tipped to the sun and in the sun's lane. It is laid under
        //       the foam like the sky mirror, takes the hull waves' shade, and fades with the tint's own
        //       colour, so an overcast evening (a grey tint) has none.
        //   _LowSunHueHold: how far the sea keeps its own hue under the coloured light. Water seen from above
        //       mirrors the sky overhead, which is not the colour of the low sun; 0 = it takes the light's
        //       colour whole (the shipped look), 1 = it takes only the light's brightness.
        // Both ship at 0 here: an exact passthrough. col.rgb ONLY (P1, rule 5).
        _LowSunWindow     ("Low sun window (x = elevation below the horizon where it ends, y = high-sun fade start, z = fade end, w = tint saturation for a full sheen)", Vector) = (-0.2, 0.35, 0.5, 0.4)
        _LowSunSheen      ("Low sun sheen (x = strength, 0 = off; y = wave relief; z = view half-heights from the viewer to full near or far; w = lift in the sun's lane)", Vector) = (0, 0.5, 3, 0.5)
        _LowSunSkyNear    ("Low sun sky toward the sun (gold)", Color) = (1.0, 0.72, 0.42, 1.0)
        _LowSunSkyFar     ("Low sun sky away from the sun (dusk rose)", Color) = (0.62, 0.40, 0.50, 1.0)
        _LowSunHueHold    ("Low sun: the sea keeps its own hue (0 = off)", Range(0,1)) = 0
        _LowSunWakeHold   ("Low sun: hull waves keep their low-light shade as a share of the sheen-lit sea (0 = in levels, 1 = as a share)", Range(0,1)) = 0
        // WARM LIGHT ABOVE THE LOW SUN (twin: WaterLowSun.WarmLight*). The tint turns gold well before the sun
        // enters the low-sun window (the warm key starts ~2 h before sunset, at a sun elevation near 0.55), and
        // in that gap nothing held the sea's own colour: the mirror reflected the LIGHT's colour (0.85 of the
        // tint) as if it were the sky's, the overlay multiplied the blue out of the body, and deep water came
        // out the flat orange-brown of the lit sand beside it. Seen from above, a sea mirrors the high sky,
        // which is still blue while the sun is up. Weighted by how coloured the light is (smoothstep of the
        // tint's saturation from .z to .w) and handed over to the low-sun dials inside their window, so noon,
        // an overcast evening, the night and the approved low-sun look are all exact passthroughs.
        //   x: the share of its own hue the sea keeps under the warm light (the hue hold, outside the window).
        //   y: the share of the mirror's sky that is its own colour rather than the light's.
        _WarmLight        ("Warm light above the low sun (x = the sea keeps its hue, y = the mirror keeps its sky colour, z = light saturation where it starts, w = where it is full; x = y = 0 is off)", Vector) = (0, 0, 0.1, 0.4)

        [Header(Depth source)]
        _WaterLevel     ("Water level (m, sim-driven)", Float) = 0.0
        [NoScaleOffset] _HeightTex ("Seabed height map (R=elevation)", 2D) = "black" {}
        _HeightMin      ("Height map min (m)", Float)   = -4.0
        _HeightMax      ("Height map max (m)", Float)   = 6.0
        _HeightWorldMin ("Height map world min (xy)", Vector) = (-80, -60, 0, 0)
        _HeightWorldSize("Height map world size (xy)", Vector) = (160, 120, 0, 0)
        [Toggle(_USE_HEIGHTTEX)] _UseHeightTex ("Use baked height map", Float) = 0

        // ---------------------------------------------------------------------------------------------
        // OWNER-PAINTED TEXTURE SLOTS (optional art-direction over the procedural look).
        // Every slot is OFF by default (its _Use* toggle = 0), so an EMPTY material renders the shipped
        // first-pass PROCEDURAL look unchanged. Assign a texture AND tick its toggle to blend with /
        // override the matching procedural layer. Every slot samples on the PIXEL grid (PPU-snapped
        // world coords) with Repeat wrap + POINT (no-AA) filtering — set the texture import settings to
        // match (Filter Mode = Point, Wrap Mode = Repeat). Each carries a [0..1] strength/blend so the
        // owner dials procedural<->painted. Spec + suggested dims: design/water-rendering.md
        // "Owner-painted texture slots".
        [Header(Painted textures   optional   blend or override procedural)]
        _PaintScale      ("Painted texture scale (tiles/unit)", Float) = 0.25
        // Anti-tiling: hide the painted tile's repeat grid (IQ-style hash-untile + domain warp). 0 = raw
        // tiling (the grid reads at CALM), 1 = full break-up. Applied to every scrolling painted slot.
        _UntileStrength  ("Untile strength (0=raw grid, 1=broken up)", Range(0,1)) = 0.6

        [Toggle(_USE_SURFACETEX)] _UseSurfaceTex ("Use surface ripple texture", Float) = 0
        [NoScaleOffset] _SurfaceTex ("Surface ripple/detail (grayscale, seamless ~64)", 2D) = "gray" {}
        _SurfaceTexStrength ("Surface tex blend (0=proc, 1=painted)", Range(0,1)) = 1.0

        [Toggle(_USE_FOAMTEX)] _UseFoamTex ("Use foam texture", Float) = 0
        [NoScaleOffset] _FoamTex ("Foam pattern (white-on-transparent, seamless ~64)", 2D) = "white" {}
        _FoamTexStrength ("Foam tex blend (0=proc churn, 1=painted)", Range(0,1)) = 1.0

        [Toggle(_USE_CAUSTICTEX)] _UseCausticTex ("Use caustic texture", Float) = 0
        [NoScaleOffset] _CausticTex ("Caustics (grayscale, seamless ~64)", 2D) = "black" {}
        _CausticTexStrength ("Caustic tex blend (0=proc, 1=painted)", Range(0,1)) = 1.0

        [Toggle(_USE_SPARKLETEX)] _UseSparkleTex ("Use sparkle texture", Float) = 0
        [NoScaleOffset] _SparkleTex ("Specular glint pattern (white-on-black, seamless ~32)", 2D) = "black" {}
        _SparkleTexStrength ("Sparkle tex blend (0=proc, 1=painted)", Range(0,1)) = 1.0
        _SparkleTexScale ("Sparkle texture scale (tiles/unit)", Float) = 0.5

        [Toggle(_USE_DEPTHRAMP)] _UseDepthRamp ("Use depth colour ramp", Float) = 0
        [NoScaleOffset] _DepthRamp ("Depth ramp (1D, shallow u=0 -> deep u=1)", 2D) = "white" {}

        [Toggle(_USE_WHITECAPTEX)] _UseWhitecapTex ("Use whitecap texture", Float) = 0
        [NoScaleOffset] _WhitecapTex ("Whitecap STAMP SHEET (white-on-transparent, seamless 256)", 2D) = "white" {}
        // OWNER RULING 2026-09-02: *"let the procedural field replace the caps."* This slot USED to be
        // 0.865 on every shipped material, and at that strength it does not decorate the cap field, it
        // REPLACES it — painted slots PLACE, they do not decorate. The sheet is 16 mirrored copies of one
        // mark, so it gave 1.35 % coverage in a blow where the field gives 9.95 %, and its hard mirrored
        // silhouette is the "dark shards" the gale plates show cut into the foam lanes (register row 7).
        //
        // ⚠️ `Whitecaps.png` is the OWNER's art and is NOT deleted; neither is this slot. Both stay
        // reachable — the toggle, the sheet, the scale, the untiler — and 1 still hands the caps back to
        // the sheet exactly as before. What changed is which one SHIPS.
        _WhitecapTexStrength ("Whitecap tex blend (0=proc, 1=painted)", Range(0,1)) = 0
        // ⚠️ The whitecap slot has its OWN scale, and it is not a mood — it is what stops the caps
        // being a GRID (owner, 2026-08-05: "some of the whitecaps have a square pattern I recognize
        // from earlier builds"). At _WhitecapTexStrength 0.865 this slot, not the procedural evolving
        // field, is what PLACES open-water caps; the art in it used to be ONE mark in a 64 px tile on
        // the shared _PaintScale 0.25 grid, i.e. one identical whitecap every 4 m, in rows. Untiling
        // cannot fix that — UntileSampleW hides a repeat by TRANSLATING whole cells, which moves a
        // lattice rather than breaking it (it works on _FoamTex because that tile is busy and varied;
        // a tile whose whole content is one dot has nothing to hide behind). The slot now samples a
        // 256 px SHEET of 16 scattered stamps, and this scale is the value that keeps the owner's
        // mark exactly the size it already was: 256 x 0.0625 = 64 x 0.25 = 16 texels per metre, the
        // SAME pixel grid and the same coverage — only the placement stops being periodic.
        // Twin: WhitecapStampSheetMath.SheetScale / .TexelsPerMetre (WhitecapStampSheetTests pins the
        // equality, so changing _PaintScale or the sheet size without the other fails headless).
        _WhitecapTexScale ("Whitecap sheet scale (tiles/unit; 0.0625 = one 16 m sheet)", Float) = 0.0625

        // ---- the caps AGE like every other foam (register row 2's direction, not row 2 itself) --------
        // The owner on foam, 2026-08-27: it should churn *"through different shades of blue, distort and
        // fade into the ambient ocean over time."* The advected wake buffer walks that ramp already
        // (WakeFoamAgedColor); the whitecaps composited a single flat _FoamColor, so the sea had two
        // whites in it. The cap's own lifecycle already knows which end of the walk a pixel is on — a
        // breaking crest tip against the milky residual behind it — so the caps now take the SAME ramp
        // through the SAME knots the wake uses. Born into the palette, so the row-2 unification inherits
        // them rather than having to convert them.
        //
        // ⭐ SHIPPED AT 0 by #719 (the mechanism, not the value: that instrument could not show a
        // colour walk on foam sitting at 0.02–0.09 luma) and turned UP by row 2, which judges wake,
        // surf, fringe and caps against ONE palette and can. Deliberately the SAME strength as the
        // surf's and the wake's: one language means one walk at one strength, not three tuned
        // fractions of it. 0 = the shipped flat white, exactly. col.rgb ONLY (P1, rule 5).
        _CapAgeStrength ("Whitecap ageing (0 = one flat white; 1 = the sea's own foam walk)", Range(0,1)) = 1

        [Header(Palette guard rail (final soft grade   col.rgb only   ADR 0015))]
        // THE LAST STAGE before return: a SOFT guard-rail that keeps the composited water colour inside an
        // art-directed palette so it can never wash out (too bright) or go muddy (too dark), while preserving
        // the dynamic, sea-state-driven diversity. The owner chose SOFT rails — bound the extremes and gently
        // PULL toward the palette, NOT a hard lock. Three coupled ops, all on col.rgb ONLY (never depth/clip/
        // _WaterLevel/the sim — P1 integrity, CLAUDE.md rule 5), scaled by the master so 0 = exactly today.
        //   (1) VALUE floor + ceiling  — no mud, no blowout. The FLOOR is DAY/NIGHT-AWARE: it pre-compensates
        //       for the day/night overlay's downstream MULTIPLY so daylight never goes muddy while true night
        //       still goes genuinely dark (it reads the global _DayNightTint; see WaterPaletteGrade.cs + ADR 0015).
        //   (2) SATURATION cap         — pull chroma toward grey only above the cap.
        //   (3) ANCHOR pull            — gently lerp toward the nearest palette anchor (deep/mid/shallow/foam,
        //                                chosen by luminance) at a soft strength (a rail, not a cage).
        // _PaletteGradeStrength = 0 is an EXACT passthrough (opt-in, revertible). The four anchors + the bounds
        // are per-material, so a Water variant carries its palette (North Atlantic / Stirred Brown / Deep Blue /
        // Tropical / the mood variants). Mirrored headless by WaterPaletteGrade for the determinism guard.
        _PaletteGradeStrength ("Palette grade strength (master; 0 = today's look)", Range(0,1)) = 0.35
        _PaletteValueFloor    ("Palette value floor (daylight; no mud)", Range(0,1)) = 0.10
        _PaletteValueCeil     ("Palette value ceiling (no blowout)", Range(0,1)) = 0.85
        _PaletteSatCap        ("Palette saturation cap", Range(0,1)) = 0.55
        _PalettePullStrength  ("Palette anchor pull (soft; 0.3..0.4 is a rail)", Range(0,1)) = 0.35
        _PaletteNightFloor    ("Palette night floor (on-screen; 0 = night goes dark)", Range(0,1)) = 0.0
        // The floor's DAY KNEE (owner playtest 2026-07-23: the saturating pre-compensation held the dusk sea
        // at daylight-floor brightness and clamped its value structure flat — the "whole sea becomes white"
        // defect). At/above this day/night luma the floor pre-compensates exactly as ADR 0015 shipped; below
        // it the on-screen floor rides DOWN with the scene. 0 = the pre-fix saturating curve EXACTLY.
        _PaletteFloorKnee     ("Palette floor day knee (dnLuma; below it the floor dims with the scene)", Range(0,1)) = 0.45
        _PaletteDeep    ("Palette anchor   deep", Color)    = (0.05, 0.135, 0.205, 1)
        _PaletteMid     ("Palette anchor   mid", Color)     = (0.14, 0.30, 0.38, 1)
        _PaletteShallow ("Palette anchor   shallow", Color) = (0.34, 0.60, 0.62, 1)
        _PaletteFoam    ("Palette anchor   foam", Color)    = (0.92, 0.96, 0.98, 1)

        [Header(Day gated caustics (Arc C   col.rgb only))]
        // DAY-GATED CAUSTICS multiplies the existing shallow caustic add by a DAY factor
        // (saturate(_SunElevation): peaks at noon, naturally 0 at night) so the sun-dappled light nets
        // only show by day. When the day/night cycle is NOT running (_DayNightTint sum ~ 0: editor /
        // bare art scene) it treats the world as full day — the same "unset" convention NightFactor /
        // the palette grade use (NOT _SunElevation == 0, which is a real horizon value at sunrise/sunset).
        // NOTE (ADR 0027 num 7): the Arc C SEE-THROUGH SHALLOWS that used to sit here are RETIRED, not
        // revived. _ShallowTranslucency / _ShallowSeeThroughDepth / _ShallowMinAlpha faked the bottom by
        // LOWERING col.a so an ungraded sprite bled through the alpha blend; a scalar alpha cannot carry
        // per-channel transmission, and the lowered alpha partly CANCELLED these caustics (the old §17.3
        // tune-around). Seabed absorption below composites the bottom in the shader instead, so col.a
        // stays opaque and that cancellation is gone BY CONSTRUCTION.
        _CausticDayGate       ("Caustic day gate (0 = off / always on, 1 = day only)", Range(0,1)) = 0.0
        _CausticShallowBias   ("Caustic band deepen bias (m; push dapple off the very edge)", Float) = 0.0
        _CausticClarity       ("Caustic clarity (0 = off, 1 = seabed transmission)", Range(0,1)) = 1.0

        [Header(Seabed absorption (ADR 0027 num 7)   the bottom seen THROUGH the column   col.rgb only)]
        // The painted _DepthRamp stays the colour authority for the WATER BODY (ADR 0027 finding 1: a
        // hand-painted LUT is strictly more general than any closed-form e^(-sigma d), and
        // _DeepBlueStrength 0.45 is standing evidence the physical answer was already overridden by hand).
        // Absorption applies ONLY to the bottom seen through the column, which the LUT cannot express at
        // all (finding 3). Hand the shader the bottom's ALBEDO in _SeabedTex, baked over the SAME world
        // rect as _HeightTex (_HeightWorldMin / _HeightWorldSize, ADR 0014's pattern, so NO new uniform),
        // then transmit it by per-channel Beer-Lambert T = exp(-sigma_rgb * 2d) — path 2d because light
        // descends and returns. Red dies first, so the depth-colour shift comes free.
        //   PASSTHROUGH, twice over: the toggle is OFF (the whole block compiles out = byte-identical), and
        //   inside it _Turbidity = 0 skips the block anyway. sigma = 0 means "no absorption model", NOT
        //   "perfectly clear water" (which would show the bottom at full strength everywhere) — clear water
        //   is not a sea state; useful sigma starts near 0.05 (design doc §17.7).
        //   _Turbidity is MOOD-EASED (ADR 0017), so its per-weather values live in the eight
        //   Art/Materials/WaterPresets materials, not here — that is what makes a murky sea a DERIVED
        //   state instead of a hand-picked colour. The per-channel RATIO stays authored art here.
        // Twin: WaterAbsorption (Sigma / Transmission / BandTransmission / Composite) — change one,
        // change BOTH in the same PR. col.rgb only, never depth/clip/_WaterLevel/the height read/the sim.
        [Toggle(_USE_SEABEDTEX)] _UseSeabedTex ("Use baked seabed texture", Float) = 0
        [NoScaleOffset] _SeabedTex ("Seabed albedo over the height world rect (A equals coverage)", 2D) = "black" {}
        _Turbidity        ("Turbidity sigma (1 per m; 0 = off / today)", Range(0,5)) = 0.0
        _AbsorptionRatio  ("Per channel extinction ratio (rgb, red = 1)", Vector) = (1, 0.18, 0.08, 0)
        _AbsorptionBands  ("Transmission posterize bands (0 = smooth; ON by default)", Range(0,32)) = 6
        // The bed fades as ONE value: the least of the column's three banded transmissions, so no channel shows more
        // of the bed than it did and the red never leaves a step ahead of the green and the blue (the cold band
        // outside a red bed). The bed dims toward the water's own colour in the column's existing flat steps; the
        // per-channel order is kept only as a faint tint (_FloorFadeTint). Twin: WaterAbsorption.FloorFadeWeight.
        // _FloorFadeOneTone 0 = each channel fades on its own as before, bit for bit.
        _FloorFadeOneTone ("Bed fades as one banded value (0 per channel, 1 one value)", Range(0,1)) = 0
        _FloorFadeTint    ("Bed fade: share of the per-channel fade kept as a tint", Range(0,1)) = 0
        // Inside the run-up wash the floor in the shallows (the ground's kit read through the water, W4-4b) is not
        // read: the bed there is the painted bake, one quiet flat tone of the wet sand. At the rock foot the kit's
        // dark, wet-tinted rock texels came out of the grade as a saturated, pixel-noisy teal strip each backwash.
        // 1 = the painted bed inside the wash band; 0 = the floor as elsewhere, bit for bit.
        _WashFloorPainted ("Wash: the painted bed, not the floor in the shallows, inside the run-up wash (0 = as elsewhere)", Range(0,1)) = 0
        // The depth bands' Bayer edge window inside the run-up wash: this share of _DepthBandDitherWin is taken off
        // there, so the thin backwash sheet steps by hard band edges instead of a checker. 0 = the window as elsewhere.
        _DepthDitherWashMute ("Depth bands: share of the dither window muted inside the run-up wash (0 = as elsewhere)", Range(0,1)) = 0

        // ---- ADR 0027 #2: caustics DRIVEN BY THE SHARED WAVE FIELD (default OFF = today) ---------------
        // The seabed shimmer derives from the local CURVATURE of WaveFieldSample() — brightest where the
        // surface is locally CONVEX toward the sun (a dome focuses light) — instead of scrolling an
        // independent noise, so the dapple finally belongs to the swell rolling above it. The blend
        // replaces only the vein VALUE inside the existing _CausticDepth gate, _CausticDayGate sun gate,
        // _CausticAmount/_CausticColor multipliers and the pixelized world grid (all kept). Gated by the
        // field's amplitude (the swellLive idiom): no live trains (edit mode / bare art scene) or dead
        // glass eases back to the noise, so a bare scene never loses its dapple. NO new sim-pushed
        // uniform — the curvature needs no new data; these three are material props (rule 6).
        _CausticCurvatureBlend ("Caustic curvature blend (0 = independent noise / today, 1 = wave-field driven)", Range(0,1)) = 0.0
        _CausticCurvatureStep  ("Caustic curvature sample step (m)", Float) = 0.5
        _CausticCurvatureGain  ("Caustic curvature gain (contrast of the field-driven veins)", Float) = 12.0

        [Header(Current drift lines (Arc C   col.rgb only   reads the tidal set   default OFF))]
        // Faint foam STREAKS aligned with the tidal CURRENT so the player can READ which way the sea is
        // setting (P1 Sea Has Moods). Built from the SAME _FlowDir/_Flow the surface scroll uses — those are
        // pushed from EnvironmentSample.CurrentVector (the tide's SMOOTHED set), so the lines "read the tide"
        // for FREE (no new C# uniform push). Thin ridged-noise lanes ACROSS the flow, stretched ALONG it and
        // advanced downstream over time, tinted toward the foam colour, faint. Added in the same pre-grade
        // dressing zone the foam + whitecaps occupy so the palette guard-rail bounds them. col.rgb ONLY:
        // never depth/clip/_WaterLevel/the height read/the sim (P1 integrity, CLAUDE.md rule 5).
        // SEA-STATE WINDOW (a BELL, not a fade): the lines PEAK on calm-to-moderate water and are ZERO on dead
        // glass (a mirror stays a mirror) AND ZERO in a storm's chaos — a band over _Chop (rises from Lo, holds,
        // falls to 0 by Hi). They also fade DOWN as wind roughness (_Roughness) rises so they don't fight foam.
        // _DriftLineStrength = 0 is an EXACT passthrough (opt-in, revertible — rule 6): today's look byte-identical.
        _DriftLineStrength   ("Drift line strength (0 = off / today)", Range(0,1)) = 0.0
        _DriftLineSpeed      ("Drift line downstream speed (x _Flow)", Float) = 0.5
        _DriftLineStretch    ("Drift line along-flow stretch (thin lanes)", Float) = 5.0
        // Broken drift lines: x share (0 = the whole lanes, exact), y piece length (m along the lane), z the
        // share of the lane cut away (noise level under which it is gone). Whole lanes close into long loops.
        _DriftLineBreak      ("Drift line pieces (x share, y piece length m, z cut level)", Vector) = (0, 2, 0.5, 0)
        _DriftLineScale      ("Drift line scale (lanes/unit)", Float) = 0.3
        // ---- the Arc C UPGRADE: the lines join the SHARED drift + the SHARED field ------------------
        // Three knobs, each defaulting to the SHIPPED behaviour bit-for-bit. Twin: WaterDriftLines.
        //  (1) _DriftLineFoamDrift  — the streak basis, dialled from today's raw current toward the
        //      SAME FoamDriftDir() the foam and whitecaps already drift along (a wind/current blend
        //      that also carries the shoreward bias). §18.1 keyed this to the current ALONE and said so
        //      deliberately; that was right about wind-vs-current and still left the lines reading a
        //      different direction from the foam they are made of. Now a dial, not a hard choice.
        //  (2) _DriftLineConvergence — a drift line is floating material COLLECTED on a convergence
        //      line, which is why real ones sit in bands with clean water between them. Reuses ADR
        //      0027 num 3's ConvergenceGate off the shared field — no second opinion about the same
        //      physics. Costs 4 WaveFieldSample taps, and only above 0.
        //  (3) _DriftLineGrid — the layer's own pixel cell, as a multiple of the PPU cell (ADR 0027's
        //      scale-hierarchy note: deliberately DIFFERENT grids, not one shared lattice). A drift
        //      lane is metres long, so a coarser cell reads as lane texture rather than pixel noise.
        _DriftLineFoamDrift  ("Drift line follows shared foam drift (0 = current only / today)", Range(0,1)) = 0.0
        _DriftLineConvergence("Drift line gathers on convergence lines (0 = off / today)", Range(0,1)) = 0.0
        _DriftLineGrid       ("Drift line pixel grid (multiples of the PPU cell; 1 = today)", Range(1,8)) = 1.0
        _DriftLineSeaStateLo ("Drift line sea-state rise (_Chop; 0 = glass has none)", Range(0,1)) = 0.05
        _DriftLineSeaStateHi ("Drift line sea-state gone (_Chop; storm has none)", Range(0,1)) = 0.6
        _DriftLineColor      ("Drift line colour (a=0 reuses foam colour)", Color) = (0.92, 0.96, 0.98, 0.0)
        // The lanes in flat tones on the art grid, by hard thresholds (no dither): 1 = one tone (full at or above
        // the cut, else clear), 2 = a full core and one softer edge tone. Twin: WaterDriftLines.LaneTone.
        // 0 = the smooth ridged lanes as before, bit for bit.
        _DriftLineTones      ("Drift line flat tones (0 smooth, 1 one tone, 2 core + edge)", Float) = 0
        _DriftLineCut        ("Drift line core cut (0..1 of a lane)", Range(0,1)) = 0.5
        _DriftLineEdgeCut    ("Drift line edge cut (0..1 of a lane)", Range(0,1)) = 0.25
        _DriftLineEdgeTone   ("Drift line edge tone (0..1 of the core)", Range(0,1)) = 0.5

        [Header(Surface RAIN RINGS (dimple rings   night visible   Arc C   default OFF))]
        // Surface impacts (P1 Sea Has Moods). Positive span draws one expanding art-pixel oval per strike.
        // Intensity sets the strike count. At zero span the legacy concentric rings keep their original
        // brightness response. Both paths use _RainIntensity (DERIVED in C# from sea-state + visibility
        // via AmbientParticleMath.RainIntensity and pushed as the _RainIntensity uniform — NOT re-derived here,
        // NOT hand-tuned). Masked to open water via the READ-ONLY depth key. col.rgb ONLY: never depth/clip/
        // _WaterLevel/the height read/the sim (P1 integrity, CLAUDE.md rule 5). OWNER RULING (2026-07-05): the
        // rings are added in the POST-GRADE OVERLAY-COMPENSATED block (beside the boat beam / moon glitter) and
        // divided by max(_DayNightTint.rgb) so the downstream night MULTIPLY (ADR 0013) cancels — a night squall
        // still shows rain on black water. _RainRingStrength = 0 is an EXACT passthrough (opt-in, revertible).
        _RainIntensity     ("Rain intensity (0..1; DERIVED in C# — not hand-tuned)", Range(0,1)) = 0.0
        _RainRingStrength  ("Rain ring strength (0 = off / today)", Range(0,2)) = 0.0
        _RainRingScale     ("Rain ring cell scale (cells/unit; BIGGER = smaller rings)", Float) = 6.0
        _RainRingDensity   ("Rain ring density (fraction of cells that ring)", Range(0,1)) = 0.35
        _RainRingSeaBoost  ("Extra single strikes at sea (fraction, 0 = unchanged)", Range(0,1)) = 0
        _RainRingSpeed     ("Rain ring expansion speed (rings/sec)", Float) = 1.5
        _RainRingSpan      ("Single drop span in ring cells (0 = legacy rings)", Range(0,6)) = 0
        _RainRingAspect    ("Single drop height / width", Range(0.1,1)) = 1
        _RainRingGlint     ("Single drop peak light", Range(0,1)) = 1
        _RainRingTones     ("Single drop fade tones", Range(1,8)) = 1
        _RainRingArcSpread ("Last arc direction spread (turns, 0 = near arc)", Range(0,1)) = 0
        _RainRingColor     ("Rain ring colour (pale cool white)", Color) = (0.86, 0.92, 0.98, 1.0)

        [Header(STORM FOAM LANES (downwind foam streaks in a blow   Arc C   default OFF))]
        // Long downwind foam streaks that come up in a building sea (P1) — the storm sibling of the drift
        // lines, but keyed to the WIND (the _WindDir aniso basis, reused from the whitecaps) not the current,
        // and gated by _Roughness so they are STRONG in a blow and GONE on calm (not a bell — a monotone rise).
        // Reuse the EvolvingField + the ridged-lane streak idiom, stretched ALONG the wind so a round cell
        // reads as a long thin lane. Placed PRE-grade next to the whitecaps so they DIM with the night like the
        // rest of the foam (opposite of the night-visible rain rings). col.rgb ONLY: never depth/clip/
        // _WaterLevel/the height read/the sim (P1 integrity, rule 5). _StormFoamLaneStrength = 0 = today.
        _StormFoamLaneStrength ("Storm foam lane strength (0 = off / today)", Range(0,2)) = 0.0
        _StormFoamLaneStretch  ("Storm foam lane along-wind stretch (thin lanes)", Float) = 6.0
        _StormFoamLaneScale    ("Storm foam lane scale (lanes/unit)", Float) = 0.3
        // The lane FORM (the open-sea audit's foam tracks): x = share of the never-joining, broken, tapered lanes
        // (0 = the ridged noise, bit-exact), y = pieces per lane-along unit, z = how broken (piece noise level),
        // w = the blow's exponent over _Roughness (2 = the older ease-in). See StormFoamLaneRidge.
        _StormFoamLaneForm     ("Storm foam lane form (x share, y pieces, z broken, w blow exp)", Vector) = (0, 5, 0.55, 2)
        _HullBreak ("Rough contact: reach m, lace cut, slope gain, contrast", Vector) = (0,0,0,0)
        _SurfaceBreak ("Surface: sea depth blend, ripple warp scale, phase gain, moon core breakup", Vector) = (0,1,1,0)
        _SlowBow ("Harbour bow: arm tangent, reach in lengths, crest width m, light gain", Vector) = (0,0,0,0)
        _SlowBowBreak ("Harbour bow, bigger hulls: x crest half-width per m of size (0 off), y size it starts m, z size it is full m, w crest height", Vector) = (0,0,0,0)
        _ShelteredGrain ("Calm water: contrast, frequency per m, cross stretch, chop cutoff", Vector) = (0,0,0,0)
        _StormLaneVary         ("Storm lanes left by the caps (x share, y width swell, z age spread, w dropped)", Vector) = (0, 0.6, 0.3, 0.6)
        _StormLaneTrim         ("Storm lane trim (x pieces multiplier, y extra broken)", Vector) = (1.8, 0.1, 0, 0)
        // The lanes AGE ON THE WATER: x = how far a slow field adds to their age (0 = off, bit-exact), y = that
        // field's size (m), z = its change rate against the foam's boil. See the storm-lane compose.
        _StormLaneAge          ("Storm lanes age on the water (x ageing reach, y field size m, z rate x the foam boil)", Vector) = (0, 3, 2, 0)

        [Header(BOAT SPOTLIGHT REVEAL (searchlight not floodlamp   owner tunes here or on BoatSpotlight))]
        // The boat beam REVEALS the water rather than painting an amber slab on it: inside the cone the water's
        // OWN colour is multiply-brightened (col.rgb *= 1 + weight*brighten, so crests/foam/troughs scale up
        // TOGETHER, still readable, merely lit), plus a FAINT warm additive tint. See BoatLightTerm + the
        // composite (ADR 0016). All three are per-material so the owner can dial the look on Water.mat directly.
        // col.rgb ONLY (P1, rule 5).
        _BoatLightBrighten   ("Beam brighten (multiply-lift of the water inside the cone)", Range(0,8)) = 2.5
        _BoatLightTintAmount ("Beam warm tint (faint additive warmth inside the cone)", Range(0,2)) = 0.25
        _BoatLightGain       ("Beam cone weight gain (shapes the cone weight before the lift)", Range(0,4)) = 0.5

        // ---- LIT WATER: the lamp ADDS light to the sea it finds, it does not only scale it -------------
        // Owner ruling 2026-09-02: *"dark enough at night that the player feels the need to use radar and
        // the lighting."* The reveal above is a MULTIPLY of the water's own colour — and the frame is
        // multiplied AGAIN by the day/night tint downstream (ADR 0013), which at 02:00 is ~(0.016, 0.020,
        // 0.040). A dark sea times 3.5 times 0.02 is still a dark sea: the shipped 1.5 / 9 m searchlight
        // "lights nothing you can name" (register row 12). A lamp has to ADD.
        //
        // So the cone also lays the lamp's colour ON the water's own albedo — the composited sea BEFORE the
        // palette grade, so foam, whitecaps and the surf's white keep the contrast the sea authored — and
        // that term rides the post-grade, overlay-COMPENSATED bucket beside the moon's glitter (#143's
        // precedent). Surf and caps therefore LIGHT UP inside the beam while the open body takes a faint
        // sheen, and the whole thing survives the multiply instead of being crushed by it.
        //
        // 0 is the pre-PR look EXACTLY (the multiply-only reveal). col.rgb ONLY (P1, rule 5).
        // MEASURED, not guessed (the plate instrument's night column, the shipped 1.5 x 0.8 / 9 m lamp on a
        // moonless clear midnight): the term adds about 0.08 of luma inside the cone per unit of this dial,
        // so 0.06 moved the lit pool by 9 % — still "lights nothing you can name". 1.6 carries it to roughly
        // the luma a MOONLIT sea reads at, which is the bar the ruling sets for a lamp on a black night.
        _BeamLitStrength     ("Beam LIT water (additive: the lamp on the sea's own albedo; 0 = the shipped multiply-only reveal)", Range(0,4)) = 1.6

        [Header(BEAM WAVE RELIEF (the beam lights the SEAS SHAPE   owner mandate 2026 08 28))]
        // "it should highlight the water at crests and be shadowed at the valleys of waves unless the proper
        // light angle exposes them." The cone weight above is radial x angular and blind to the sea under it;
        // these scale it by the wave field's own relief (N.L against the SAME analytic waveSlope the swell
        // FACE SHADING rides). Strength 0 is an EXACT passthrough — the shipped ADR 0016 cone, unchanged.
        // col.rgb ONLY (P1, rule 5).
        _BeamReliefStrength     ("Beam wave relief (0 = the flat shipped cone; 1 = full physical relief)", Range(0,2)) = 1.0
        _BeamReliefMaxGain      ("Beam relief max gain (bounds crest sparkle on a face turned into the beam)", Range(1,6)) = 2.5
        _BeamReliefMinElevation ("Beam relief grazing floor (min normalized lamp elevation; lower = harder rake)", Range(0.02,1)) = 0.15
        [Header(DISPLACED SURFACE (ADR 0023   the sea as real geometry))]
        // Read by the HHWater pass's vertex stage only — the flat Universal2D pass ignores them.
        // Exaggeration and band are PUSHED per tick by DisplacedWaterSurface (band is DERIVED via
        // ShoreFadeMath.RecommendedBandMeters — rule 6: never a free magic number), so the defaults
        // here matter to harnesses and bare materials only. GameConfig exposure is arc step 3.
        _WaveExaggeration ("Displacement exaggeration (1 = sim true, 1.5 = ADR 0023 default)", Float) = 1.5
        _ShoreFadeBand    ("Shore fade band (m of depth, derived and pushed)", Float) = 0.5
        _WaterIsoDepth    ("Iso depth factors (cos elev, sin elev)", Vector) = (0.766, 0.643, 0, 0)

        [Header(ENVELOPE SALIENCE (ADR 0023 step 2   the big wave wears the foam and the shade))]
        // The whitecap-salience retune + the envelope-relative value bands (ADR 0023 §(3)-(4) and
        // §"Whitecap salience retune") — shared by BOTH passes (flat and displaced; one fragment).
        // Yesterday's caps marked EVERY crest with equal salience, which is exactly what hid the
        // big one (the spike's control image: the 100%-envelope event sits in uniform speckle).
        // Now cap CORE SOLIDITY keys on the crest factor — height relative to the field's envelope
        // (_WaveFieldParams.z), not absolute height: ordinary chop wears thin dithered/milky
        // streaks; only near-envelope crests wear the solid foam core. The VALUE BANDS mark the
        // same axis by shade (posterized to the owner's palette anchors, Bayer-dithered at band
        // EDGES only on world-locked PPU cells — the style law). Defaults are the SPIKE-TUNED
        // values (spike/3d-water VERDICT.md: cap threshold 0.62, solid margin 0.3, dither fringe
        // 0.25, bands 7, edge window 0.4), pinned by WhitecapSalienceMathTests against the C#
        // twin (WhitecapSalienceMath). GameConfig plumbing is arc step 3 — material-level here.
        // Every term is col.rgb-only dressing — never depth/clip()/_WaterLevel/the height read/
        // the sim (P1 integrity, CLAUDE.md rule 5). Both masters at 0 = today's look EXACTLY.
        _CapSalienceStrength   ("Cap envelope salience (0 = legacy even salience)", Range(0,1)) = 1.0
        _CapEnvelopeThreshold  ("Cap envelope threshold (crest factor where cores begin)", Range(0,1)) = 0.62
        _CapSolidMargin        ("Cap solid core margin (above threshold = fully solid)", Range(0,1)) = 0.3
        _CapDitherBand         ("Cap dither fringe width (crest factor above threshold)", Range(0.01,1)) = 0.25
        // CAPS ON EACH WAVE'S OWN CREST (open-sea audit, second pass). The lifecycle above asks for a crest
        // near the ENVELOPE of all trains summed, which a 40 m swell under three shorter trains reaches only
        // where they all line up, and what it does draw is mostly residual, which the one-foam age walk ends
        // on the water's own colour: no cap could be seen at Moderate or in a storm. This places a torn cap
        // on the crests of the steepest waves (WaveCapCrest), born fresh on the crest and ageing down its
        // back, with the wind deciding how many crests break and how far down them.
        //   _CapCrest: x share (0 = off, exact), y crest onset in a sea just breaking (0..1 of the steepest
        //              train's crest), z roughness at which the first caps break, w roughness of a full storm.
        //   _CapCrestStorm: the crest onset in a full storm (lower: a storm breaks far down its crests).
        //   _CapTear:  x tear threshold in a sea just breaking (fewer, smaller caps), y the same at full storm,
        //              z residual share left behind a crest, w the residual's age on the one-foam walk (keep it
        //              inside the white-to-blue reach; past it old foam turns darker than the water).
        //   _CapCrestSpan: how far above the onset (in the same units) a cap reaches full size.
        //   _CapCrestBreak: x how far a slow noise lowers the crest where it is high (0 = off, exact), y its
        //              cell in metres: one train's crest is a long line, and this breaks it into uneven runs.
        // At full share these REPLACE the envelope lifecycle's caps.
        _CapCrest              ("Caps on wave crests (x share, y crest onset, z first roughness, w full roughness)", Vector) = (0, 0.35, 0.4, 0.95)
        _CapTear               ("Cap tear (x threshold first caps, y threshold full storm, z residual share, w residual age)", Vector) = (0.8, 0.5, 0.5, 0.6)
        _CapCrestSpan          ("Cap crest span (height over the onset for a full cap)", Range(0.01,1)) = 0.5
        _CapCrestStorm         ("Cap crest onset in a full storm", Range(0,1)) = 0.35
        _CapCrestBreak         ("Cap crest breaks (x depth, y noise cell metres)", Vector) = (0, 6, 0, 0)
        // Crest lips: x share (0 = the torn flakes, exact), y how much longer a lip runs along the crest than
        // across it, z the lip field's cell scale against the cap field's, w how far the tear's threshold drops
        // in a building sea (none at a full storm).
        _CapLip                ("Cap lips (x share, y along-crest length, z cell scale, w threshold drop)", Vector) = (0, 3, 1, 0)
        // x the crest band's width against _CapCrestSpan, y the wind field's share that tears the lip's edges,
        // z the age at a lip's foot (its core is fresh white), w the extra age once the crest has passed.
        _CapLipShape           ("Cap lip shape (x band width, y torn edges, z foot age, w passed age)", Vector) = (2, 0.35, 0.4, 0.25)
        // x ages a lip's inside where the wind field is low (0 = white through), y the freshest age a lip keeps,
        // z the storm's old torn remnants between the caps (0 = none), w how far down the crest they reach.
        _CapLipAge             ("Cap lip ageing (x inside age, y age floor, z storm remnants, w remnant reach)", Vector) = (0, 0, 0, 0.5)
        // x how much of a lip's height up the band is cut at a flake's end (0 = the even lip), y how far above the
        // tear its field must stand for the lip's full thickness: so a lip thins to a point at its ends.
        _CapLipTaper           ("Cap lip taper (x height cut at the ends, y field span to full thickness)", Vector) = (0, 0.15, 0, 0)
        // x the share of torn foam left down a storm crest's back (0 = none), y how far down (a share of the
        // onset), z how far under the tear the wind field may stand and still hold it.
        _CapTrail             ("Cap trail (x share behind a storm's crests, y reach of the onset, z field drop under the tear)", Vector) = (0, 0.5, 0.15, 0)
        // x how much of a lip's height is cut toward its ends (0 = off), y how far along the field that reaches,
        // z how much the lip grows first (field) so the ends cost it no foam, w the reach over which its last
        // cells break into flecks (0 = none).
        _CapLipEnds            ("Cap lip ends (x cut, y reach, z growth, w break reach)", Vector) = (0, 0.15, 0, 0)
        // x the share of the rain rings' brightness taken away so close up they stop reading as snow (0 = off).
        _RainSpeckSoft         ("Rain specks softened (x share of their brightness taken away)", Vector) = (0, 0, 0, 0)
        // x how far a moderate sea's crest is raised in small patches so it breaks in short separate sections
        // (0 = off), y the patch noise's cell in metres, z the share of that noise under which nothing is raised,
        // w the share of the onset height added to the local height there, so a lull between groups can break.
        _CapCrestLift          ("Cap crest lift (x raise, y patch metres, z noise floor, w local height added)", Vector) = (0, 4, 0.7, 0)
        // A CAP'S LIFE (twins: WhitecapCrestMath.HeldCrest, LifeField). A cap was cut whole: its tearing
        // field turned with whichever wave stood highest at the pixel, so it was swapped for another the moment a
        // second wave did, and the crest's passing took it through its onset in two or three frames.
        // x 1 = every lip is torn along one line, the first wave's (0 = the highest wave's, as before; use 0 or 1 only),
        // y how much slower the foam falls behind its crest (0 = with the crest; none in a full storm),
        // z how far (field) the tear closes in from the lip's edges as its height goes, w its growth in the middle.
        _CapLife               ("Cap life (x one tear line, y slower fall, z break-up, w growth)", Vector) = (0, 0, 0, 0)
        // x the reach over the tear within which a lip's last cells fray away (0 = off), y how steeply the kept
        // share rises toward the middle (2 = the square), z how much of the lip's height those cells lose, w how
        // much the lip grows first (field) so the fray costs it no foam.
        _CapEndsFray           ("Cap ends fray (x reach, y steepness, z narrowing, w growth)", Vector) = (0, 2, 0, 0)
        _CapTipStrands         ("Cap tip strands (x strength, y length cells, z width cells, w field bias)", Vector) = (0, 6, 2, 0)
        _EnvelopeBandStrength  ("Envelope band strength (0 = off / today)", Range(0,1)) = 0.35
        _EnvelopeBands         ("Envelope value bands (solid steps)", Float) = 7
        // x the share of a step a dark band's rim is lifted toward the next (0 = off), y how wide that rim is
        // (a share of one band).
        _EnvelopeTroughEase    ("Envelope trough edge eased (x share of a step, y rim width in bands)", Vector) = (0, 0.25, 0, 0)
        // x the width (in bands) of a dark band's top rim, y the width of the next band's foot, z how many tones
        // the step is split into: the rim rises one tone and the foot falls one, so a dark face meets the water
        // above it through tones a few art cells wide. x and y both 0 = off (then the ease above holds).
        _EnvelopeTroughRim     ("Envelope trough rim (x dark rim width, y next foot width, z tones per step)", Vector) = (0, 0, 3, 0)
        // A long calm swell carried each tone's edge across the sea as one clean curve, like a line on a map. 0 = off.
        _EnvelopeEdgeLap       ("Envelope tone edges lap (x reach in value, y length m, z height m, w fine share)", Vector) = (0, 2.6, 0.35, 0.5)
        _SwellFaceEdge         ("Swell face edge (x strength, y luma half-width, z steps, w ripple share excluded)", Vector) = (0, 0.01, 6, 1)
        _EnvelopeBandDitherWin ("Envelope band edge dither window (0..1 of a band)", Range(0,1)) = 0.4
        // ---- DE-REGULARIZING THE BANDS (owner judge pass 2026-08-01: "the large white bands are too
        // regular like a pattern"). The wave field is <=4 sine trains sharing one downwind axis at FIXED
        // angular offsets and FIXED wavelength ratios — a deterministic quasi-periodic interference whose
        // envelope repeats at evenly spaced diagonals. FOUR features read that same envelope and reinforce
        // into one band set, and the only randomization anywhere in the chain is edge Bayer. #382 raised
        // the band strength to 0.35, which is what made the ruler legible.
        //
        // ⚠️ The FIELD is not touched — the owner locked that spectrum (#372/#382) and the hulls ride it.
        // De-regularizing happens at the cosmetic band READ, which is why both knobs below are pure
        // col.rgb and both are exact passthroughs at their off value.
        //   _EnvelopeBandPatchScale — cycles per metre of the patch mask (0.025 ~ 40 m patches). Bands then
        //                             surface in PATCHES instead of wall-to-wall, the way a real sea shows
        //                             its structure in some places and not others.
        //   _EnvelopeBandPatchMin   — how much band survives BETWEEN patches. 1 = no patchiness (today).
        //   _EnvelopeBandWarp       — wanders the band VALUE axis by a low-frequency amount, so the band
        //                             boundaries meander instead of running as parallel rulers. Deliberately
        //                             a warp of the value axis and NOT a second WaveFieldSample at a warped
        //                             position: that would double the field cost per pixel to move contours
        //                             that this moves for one noise read. 0 = today's exact boundaries.
        _EnvelopeBandPatchScale ("Band patch scale (cycles/m; 0.025 ~ 40 m patches)", Range(0.002,0.2)) = 0.025
        // ⚠️ The floor is NOT free to go as low as it looks. ShoreSwirl_EnvelopeBands_FadeWithTheSeam
        // measures that open water still CARRIES its envelope bands (the §23 marked-wave style is owner
        // approved), and it caught 0.35 taking the open-water imprint under its bar — de-regularizing had
        // quietly started deleting the feature instead of breaking up its spacing. 0.5 keeps a 2:1 contrast
        // between patch and gap, which is plenty of irregularity, while the bands stay present everywhere.
        _EnvelopeBandPatchMin   ("Band patch floor (1 = wall-to-wall, today)", Range(0,1)) = 0.5
        _EnvelopeBandWarp       ("Band boundary wander (0 = ruler-straight, today)", Range(0,0.5)) = 0.18

        [Header(CAPILLARY RIPPLES (ADR 0027 num 10)   the finest band   col.rgb only   default OFF)]
        // The finest thing this shader drew was _WindChopScale 0.7 -- a 1.4 m band, which is CHOP, not
        // ripples. This is the ~0.08-0.15 m octave riding ON the larger waves: what makes water read as
        // water close up. TIER A PERMANENTLY -- col.rgb only, never depth/clip()/_WaterLevel/the height
        // read/_WaveFieldParams/anything the hulls ride. A ripple is surface texture, not a force.
        // C# twin: HiddenHarbours.Art.WaterRipple (change one, change BOTH in the same PR).
        //
        // THREE GATES, each with an explicit off end:
        //   (1) WIND      -- _Roughness (sim-pushed, never authored) between onset and full. No wind, no
        //                    ripples; glass stays glass.
        //   (2) WINDWARD  -- the shared field's slope projected on the wind. Going DOWNWIND you climb the
        //                    windward face, so dot(slope, wind) > 0 IS that face; ripples sit there and
        //                    thin out in the lee behind a crest. No new uniform (the slope is already
        //                    sampled). Gate 0 = ripples everywhere.
        //   (3) FRAMING   -- the anti-DENSITY guard. See the block comment on RippleFramingFade below:
        //                    the ADR's per-zoom-tier amplitude fade DOES NOT EXIST and must not be built.
        //
        // _RippleStrength = 0 is an EXACT passthrough (the whole block is skipped) -- the shipped look is
        // byte-identical until the owner dials it in, the discipline every ADR-0010 addendum has kept.
        _RippleStrength      ("Ripple strength (0 = OFF / today exactly)", Range(0,1)) = 0.0
        // ⚠️ CORRECTED 2026-08-01 (owner: "too regular like a pattern"). The GRID THIS BAND IS QUANTIZED TO
        // is the shader's own _PixelsPerUnit. When this note was written it shipped at 24 (a 4.17 cm cell),
        // so 0.12 m bought only 2.88 cells per cycle, under the ~4-cells-per-cycle moire floor, and 0.17 m
        // (4.08 cells) was chosen to clear it. Since the no-mixels ruling of 11-26 every sea material ships
        // _PixelsPerUnit 32 (the art's 3.125 cm cell), so 0.17 m is 5.4 cells per cycle. The value ships on
        // the materials rather than relying on this default.
        _RippleWavelength    ("Ripple wavelength (m; 0.17 = 5.4 cells at the shipped PPU 32)", Range(0.04,0.4)) = 0.17
        // World m/s ALONG the wind. Default 0.09 = the wind-chop band's own speed, so the ripple sits in
        // the sea's established (deliberately slow) feel family at ~0.75 wavelengths/sec. The PHYSICAL
        // deep-water speed for 0.12 m is 0.43 m/s -- ~5x this, which at 3.8 px/cycle reads as temporal
        // shimmer rather than ripple. The dispersion master re-ties it like every other band (below).
        _RippleSpeed         ("Ripple scroll speed (m per sec along the wind)", Float) = 0.09
        // The #9 per-band feel multiplier, same 0.06 convention as the chop/cross/swell bands, so
        // dialling _DispersionScale up does not leave the ripple as the one band ignoring dispersion.
        // At _DispersionScale = 0 this is bit-exact _RippleSpeed — the PASSTHROUGH contract, not the
            // shipped sea: the materials carry 0.5, so the live ripple speed is already half-derived.
        _DispersionRippleMult("Dispersion feel mult: ripple band", Float) = 0.06
        _RippleWindOnset     ("Wind (_Roughness) at or below which there are NO ripples", Range(0,1)) = 0.05
        _RippleWindFull      ("Wind at or above which the ripple gate is fully open", Range(0,1)) = 0.45
        _RippleWindwardGate  ("Windward face bias (0 = everywhere, 1 = windward faces only)", Range(0,1)) = 0.7
        _RippleLeeFloor      ("Lee floor (how much ripple survives behind a crest)", Range(0,1)) = 0.15
        // The layer's OWN quantization, DEFAULT ON (ADR 0027's condition). Matters most here because
        // _DepthBands is 0, so the base ramp lends no pixel character and a smooth ripple would read as
        // airbrushed shimmer. Dither at the band EDGE only -- full-range dither dissolves the steps.
        _RippleBands         ("Ripple posterize steps (below 2 = smooth)", Float) = 3
        _RippleDitherWin     ("Ripple step edge dither window (0..1 of a step)", Range(0,1)) = 0.5
        // The FRAMING fade, in metres of sea on screen (_SeaFramingHeight). The tightest framing the game
        // has is 5.625 m and the widest 33.75 m; 16 -> 30 holds the band full through the small-boat
        // tiers and eases it toward the floor as the trawler/packet framings pile on cycles.
        _RippleFadeNear      ("Framing (m of sea on screen) at or below which ripples are FULL", Float) = 16
        _RippleFadeFar       ("Framing at or above which ripples reach the floor", Float) = 30
        _RippleFadeFloor     ("Floor the framing fade never goes below (0 = gone when wide)", Range(0,1)) = 0.2
        // THE PATCHES (the open-sea audit's ribs: one even grating of fine stripes over the whole sea,
        // "too regular like a pattern" again). Real wind ripples come in cat's-paw patches with quiet water
        // between, travelling with the wind. x = how much of that patching is applied (0 = the even band,
        // bit-exact: the read is skipped), y = patches per metre, z = the patch noise level below which the
        // water is quiet (higher = more quiet water), w = the soft half-width of a patch's edge. The noise is
        // the foam lattice (no short period). Twin: WaterRipple.PatchMask01.
        _RipplePatch         ("Ripple patches (x share, y per m, z quiet level, w edge)", Vector) = (0, 0.15, 0.5, 0.12)
        // Broken ripples: x share (0 = the one even train, exact), y the cell (m) over which spacing and
        // direction change, z the turn of the two side trains (radians), w their spacing spread (0..0.6).
        _RippleBreak         ("Broken ripples (x share, y cell m, z turn rad, w spacing spread)", Vector) = (0, 1.2, 0.45, 0.3)

        [Header(ADVECTED FOAM BUFFER (ADR 0027 num 6)   wake as a mark on the sea   default OFF)]
        // IsoFacetHullFeature keeps a persistent single-channel buffer of "how much churned foam is on
        // this patch of sea": scrolled in WHOLE WORLD CELLS, decayed exponentially, and injected
        // wherever a hull works against the water. This block reads it as a coverage mask that ADDS to
        // the foam already computed above -- it never replaces the fringe foam, the whitecaps, or the
        // BoatWakeEmitter's sprite trail.
        //
        // What it adds that nothing else can: foam that PERSISTS and DRIFTS after the boat has gone,
        // and churn around a hull that is merely BOBBING -- the owner's 2026-08-01 ask, which the
        // emitter has no signal for (it keys on speed, and a moored dory has none).
        //
        // ⚠️ Zero crawl BY CONSTRUCTION: the lookup is a WORLD position mapped through the buffer's
        // own cell-snapped window (_HHFoamBufferWorld), and the target is point-filtered, so a foam
        // cell belongs to a place on the water and stays there under any pan. There is no screen-space
        // step anywhere in this read -- see the crawl law in the ADR's Pixelation section.
        //
        // ⚠️ 0 is an EXACT passthrough (the whole block is skipped). It SHIPPED at 0 through #383 --
        // step one of a deliberate two-step dial-in -- and 2026-08-05 is step two: the owner asked for
        // "another pass" on the foam, and step one had left the persistent foam invisible AND
        // unsourced (no prefab carried a FoamInjector either). Both ends are now live, so the sea
        // actually keeps a mark. This is the ONE value in this PR the owner may simply want lower.
        _WakeFoamStrength  ("Wake foam strength (0 = OFF)", Range(0,2)) = 0.85
        // ADR 0027 F2: CPU-read owner policy. Zero leaves the existing history path untouched.
        _FoamTransportStrain ("Foam transport strain (m/s)", Float) = 0
        _FoamTransportCurl ("Foam transport curl (m/s)", Float) = 0
        _FoamTransportCollection ("Foam transport collection (m/s)", Float) = 0
        // Coverage below this is bare water: a trail's fringe holds a lot of very faint foam, and
        // drawing all of it reads as a grey wash rather than as churn.
        _WakeFoamThreshold ("Wake foam threshold (buffer value where foam begins)", Range(0,1)) = 0.12
        _WakeFoamSoftness  ("Wake foam edge softness", Range(0.01,1)) = 0.18
        // The layer's OWN quantization, DEFAULT ON (ADR 0027's condition). The buffer's cells are
        // already 4 screen px, so this posterizes VALUE rather than position: churn reads as a few
        // solid tones instead of an airbrushed gradient.
        _WakeFoamBands     ("Wake foam posterize steps (below 2 = smooth)", Float) = 3
        // THE SHORE FOAM'S TONES on the art grid (owner ruling 2026-11-26, "no mixels"): the shore line, the
        // wash's residue, the foam left on the sand and the wet film keep their lace SHAPE, extent and motion,
        // read at the art cell's centre, and are drawn in flat tones chosen by a HARD threshold, never a dither
        // pattern, so a lace stroke stays a continuous stroke of whole art pixels.
        // 0 = the smooth coverage, bit for bit; 1 = one tone (full at or above the cut, else clear);
        // 2 = a full core at or above the cut and one softer edge tone at or above the edge cut.
        _ShoreFoamTones    ("Shore foam tones (0 smooth, 1 core, 2 core + edge)", Float) = 2
        _ShoreFoamCut      ("Shore foam core cut (0..1 of its ceiling)", Range(0,1)) = 0.5
        _ShoreFoamEdgeCut  ("Shore foam edge cut (0..1 of its ceiling)", Range(0,1)) = 0.2
        _ShoreFoamEdgeTone ("Shore foam edge tone (0..1 of its ceiling)", Range(0,1)) = 0.5
        // The surf's own layers inside the wash (the sheet, the lip and the barrel's hollow) wear the same flat
        // tones, each relative to its own ceiling, so the wash never draws a smooth ramp of colour on the shore.
        // 0 = the smooth wash layers as before, bit for bit; 1 = toned (only while _ShoreFoamTones is on).
        _WashSurfTones     ("Wash: surf sheet, lip and barrel in flat tones (0 smooth, 1 toned)", Range(0,1)) = 0
        // The wet film on the art grid is never the foam's full core: one flat translucent tone (about the smooth
        // film's mean opacity) inside its outer cut, so the ground shows through it.
        _ShoreWetFilmCut   ("Shore wet film: outer cut (0..1 of its thinning)", Range(0,1)) = 0.2
        _ShoreWetFilmTone  ("Shore wet film: its one flat opacity", Range(0,1)) = 0.5
        // ---- LACE: the "like real foam" half of the 2026-08-05 pass -------------------------------
        // The buffer stores COVERAGE — how much churn is on this patch of sea — which is the right
        // QUANTITY and the wrong SHAPE. Thresholding a smooth accumulation yields a rounded, solid
        // patch with a clean outline, and that is what reads as a decal rather than as foam. Real
        // foam is a torn mat: dense hearts, holes through it, and a fringe drawn out downwind.
        //
        // So the stored coverage is TORN by the same evolving foam field the whitecaps ride, on the
        // same wind-stretched basis (_FoamStreakStretch, reused) — the tearing therefore boils and
        // streaks with the rest of the sea's foam instead of being a second, unrelated texture. It
        // multiplies the STORED value (before the threshold), so it removes foam and never invents
        // any: the dense heart of a wake survives, its fringe breaks into lace and dies sooner.
        // 0 = the #383 read, EXACTLY.
        _WakeFoamLace      ("Wake foam lace (0 = solid patch, 1 = fully torn)", Range(0,1)) = 0.7
        // The tear's own blob scale, as a multiple of the whitecap field's. ABOVE 1 = finer holes
        // than the caps carry, which is what keeps churn reading as churn next to a whitecap rather
        // than as another whitecap.
        _WakeFoamLaceScale ("Wake foam lace scale (x the whitecap blob scale)", Float) = 1.8

        // ---- THE ONE FOAM SHEET (the owner, 2026-11-19: "there needs to be consistency amongst the
        // in game foam") ---------------------------------------------------------------------------
        // The lace, threshold and bands above are the sea's ONE foam sheet: every foam source hands
        // it an amount and an age. These dials say how each source joins it. They are owner policy
        // pushed from GameConfig.FoamSheet (FoamSheetSettings) every tick; the defaults here are the
        // same values, for a water with no config wired. Each source's x = 0 is its older separate look.
        // Shore line: x joins the sheet, y how tightly the line's foam hugs the wet edge (higher =
        // thinner), z how aged the line's seaward side reads, w how aged the line reads on the backwash.
        _FoamSheetShore    ("One foam: shore line (x join, y sharpness, z age across, w age on backwash)", Vector) = (1, 2.5, 0.5, 0.6)
        // Whitecaps and surf: x joins the caps, y scales the cap opacity handed to the sheet (lower =
        // smaller, sparser caps: the sheet's threshold eats the faint ones), z joins the surf's
        // whitewater and lip, w scales the surf amount handed to the sheet.
        _FoamSheetCaps     ("One foam: caps and surf (x caps join, y cap amount, z surf join, w surf amount)", Vector) = (1, 1.3, 1, 1)
        // Storm streaks: x joins them, y scales the lane amount handed to the sheet (higher = fuller
        // streaks), z their age (old foam strung out by the wind: higher = more broken, more sea-coloured).
        _FoamSheetStorm    ("One foam: storm streaks (x join, y amount, z age)", Vector) = (1, 4, 0.4, 0)
        // Convergence foam: x joins it (its texture becomes the sheet's lace, not the cap field's
        // blobs), y its age where it is the larger foam (foam gathered on a pinch line has drifted there).
        _FoamSheetConv     ("One foam: convergence (x join, y age)", Vector) = (1, 0.5, 0, 0)
        // The wash: x joins the run-up's smooth sheet to the one foam (0 = the older smooth sheet), y
        // scales the wash amount handed to the sheet, z how much older the foam reads as it drains back.
        _FoamSheetWash     ("One foam: the wash (x join, y amount, z backwash age)", Vector) = (1, 3, 0.6, 0)
        // How hard the sheet tears apart as its foam ages (1 = half way through its age only the
        // lace's hearts survive). The wake also reads the hull waves' own tear; the larger wins.
        _FoamSheetAgeTear  ("One foam: age tear (0 = an even mat, 1 = hearts only by half age)", Range(0,1)) = 1
        // The open-water foam's EDGE: the buffer is stored in 1/8 m cells, and a point read draws every
        // cell as a hard square. x = the width (m) of a soft tent read that rounds the cells off, y = how
        // far (m) the read is pushed about by a fixed noise so the outline is torn and irregular, z = that
        // noise's size (m). x and y both 0 = the point read, bit-exact.
        _FoamSheetEdge     ("One foam: open-water edge (x soften m, y warp m, z warp size m)", Vector) = (0.2, 0.18, 0.5, 0)
        // The sheet's BAND EDGES: where one tone of foam meets the next the step is broken by a threshold.
        // x = how much of that threshold is a fixed torn world noise instead of the world Bayer cell (0 = the
        // Bayer cell, bit-exact), y = the noise's lump size (m).
        _FoamSheetDither   ("One foam: band edges (x noise share, y lump size m)", Vector) = (1, 0.12, 0, 0)

        // ---- THE WAKE FOAM'S AGE RAMP (owner ask 2026-08-27) ----------------------------------
        // "the wakes behind the boat are still a solid white foam from wherever the boat interacts
        // with, this should churn through different shades of blue, distort and fade into the
        // ambient ocean over time."
        //
        // The age walks from the sea's foam anchor (_PaletteFoam, ADR 0015) into THE WATER THIS PIXEL
        // IS (W4-1, design 3A: foam -> lift(body) -> body, the _WakeBody* dials below) exactly as the
        // particle wake does, so both halves of the wake age into the same water. The lerp WEIGHT is
        // the COVERAGE, so the oldest foam barely tints the water it is lying on.
        //
        // 🔴 ROUND 2 (owner eyeball, 2026-08-27): the age is read from the buffer's FRESHNESS
        // channel, not from its coverage. Coverage cannot carry age - it saturates within ~0.4 s of
        // deposit and this shader then thresholds and posterizes it, so the value the proxy received
        // could only ever be one of three ({0, 0.425, 0.85}) and 72-81% of a visible wake drew at
        // age exactly 0. That is "stays white, never disperses", and no threshold retune can undo
        // it. Freshness is a clock the injection MAXes and time decays, so it never clamps.
        //
        // C# twin: WakeFoamAgeing.Age01FromFreshness / Knots / Ramp3 (Core). Change one, change BOTH
        // in the same PR - a source-scrape test reads these lines and fails red on drift.
        // 0 = a BIT-EXACT passthrough to the single-white compose (the A/B).
        _WakeFoamAgeStrength ("Wake foam age ramp (0 = one flat white, the shipped look)", Range(0,1)) = 1
        // The buffer FRESHNESS at/above which a texel is churning right now and draws pure white.
        // At 1 that is the instant of churn alone and the white HOLD is _WakeFoamWhiteHold's job -
        // one knob for one idea. Lower it to let recently-churned water stay white a little longer.
        _WakeFoamFreshFloor  ("Wake foam freshness that still reads as fresh churn", Range(0.05,1)) = 1
        // The same three knots the particle ramp uses, in AGE (0 = just churned, 1 = old).
        _WakeFoamWhiteHold   ("Wake foam: age it stays white until", Range(0,1)) = 0.12
        _WakeFoamBlueReach   ("Wake foam: age it reaches the lifted water", Range(0,1)) = 0.45
        _WakeFoamDeepReach   ("Wake foam: age it becomes its water", Range(0,1)) = 0.85
        // ---- THE WAKE ENDS AS ITS WATER (W4-1, design 3A, owner ruling 2026-10-10) ---------------
        // The owner, 2026-10-09 (finding 3): the wake faded into one fixed light marine blue, not into
        // the water it rides on. The walk's stops are now PER PIXEL: foam -> lift(body) -> body, where
        // body is this pixel's own water as it is drawn under the foam: col.rgb at the layer's own
        // composite, after every light layer (C2, 2026-10-11: the water saved BEFORE the light read
        // darker than the lit sea at noon, a stripe). lift(body) = body x _WakeBodyLift, whitened
        // toward the foam by
        // _WakeBodyWhiten: churned water is brighter than the water it sits in and keeps its hue.
        // Mood-eased (WaterSurface.MoodFloatNames). C# twin: WakeFoamAgeing.BodyLift.
        _WakeBodyLift        ("Wake foam: mid stop, x its water's brightness", Range(1,4)) = 2
        _WakeBodyWhiten      ("Wake foam: mid stop, whitened toward the foam", Range(0,1)) = 0.05
        // The mid stop's colour: x _WakeBodyLift multiplies the chroma of a coloured water as well as its
        // brightness, so over warm dusk shallows the draining wash read as a vivid orange band. This keeps
        // that share of the lifted water's colour and greys the rest at the same luma (1 = all of it, the
        // older stop). Mood-eased. C# twin: WakeFoamAgeing.BodyLift.
        _WakeBodyLiftChroma  ("Wake foam: mid stop, share of the lifted water's colour kept", Range(0,1)) = 1

        // ---- THE WAKE LIFT (water PR F, register row 27) -----------------------------------------
        // The owner, 2026-09-11: "i do want the wake to lift the water and create visual waves."
        //
        // Every wake family before this one was PAINT on a flat sea. This one MOVES the sea: the
        // DISPLACED surface's vertex stage adds a deterministic stern wave train behind every hull
        // making way, in the same frame and the same expression the swell is displaced by. C# twin:
        // WakeLiftMath (Art) — WakeLiftMathTests reads these lines and fails red on drift.
        //
        // 🔴 DRAWN ONLY. The train never enters WaveFieldSample, never reaches the height read, and is
        // not on the DisplacedSea seam, so nothing rides it: whether other hulls should ride another's
        // wash is a SIMULATION change with its own PR and its own helm verdict (ADR 0018, one sea /
        // one force path). These two dials live HERE, on the material, and not in GameConfig for
        // exactly that reason — no Core type carries them, so nothing outside this shader can read
        // them even by accident.
        //
        // ⚠️ EITHER dial at 0 is a BIT-EXACT passthrough: WakeLiftHeight returns before it looks at a
        // single slot, and the surviving expression is the one that shipped, operation for operation.
        // The amplitude is in DRAWN METRES and is deliberately NOT multiplied by _WaveExaggeration —
        // exaggeration means "draw the simulated sea taller than it is", and this train has no
        // simulated twin to be taller than. What the dial says is what a plate measures.
        _WakeLiftMetres      ("Wake lift: crest height at the transom (m, 0 = OFF)", Range(0,1.5)) = 0.25
        // The train's e-folding length astern. The physical transverse system decays as s^-1/2 and the
        // divergent as s^-1/3; one owner-facing length replaces both (rule 6). At the shipped 20 m a
        // 6 m/s hull (23 m wavelength) shows about three crests before the sea is flat again.
        _WakeLiftDecayMetres ("Wake lift: metres astern it decays over (0 = OFF)", Range(0,80)) = 20
        // The water she pushes up at her LEADING end (the bow making way ahead, the transom making way
        // astern): one mound, this tall at full wake gate, drawn only like the train above. 0 = OFF and
        // ships OFF: the mound is a look for the owner to turn up, and at 0 no slot's length is read.
        _WakeBowLiftMetres   ("Wake lift: mound at her leading end (m, 0 = OFF)", Range(0,1)) = 0
        // The light on that mound. Moving the sea a few tenths of a metre moves its texture a few pixels
        // and no more (measured: the 0.5 m mound could not be found in its own plate), so the mound's
        // own slope is turned to the one sun: its sunward side lifts in value, its far side drops. The
        // number multiplies the mound's true slope (metres per metre). 0 = no light; inert while the
        // mound above is 0.
        _WakeBowShade        ("Wake lift: light on the mound's face (x slope, 0 = OFF)", Range(0,20)) = 8
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha   // The calm mirror: water marks its pixels with alpha 0
        Cull Off
        ZWrite Off

        // ==== THE SHARED WATER PROGRAM ========================================================
        // Every declaration, helper and the FULL fragment stage live in this SubShader-scope
        // HLSLINCLUDE, so both passes compile the SAME code: the flat in-scene pass
        // (Universal2D) and the ADR 0023 displaced off-screen pass (HHWater) are one program
        // with two vertex stages. The ONE-SEA rule made structural — the displaced surface
        // cannot drift from the flat water, because it IS the flat water's fragment.
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float2 worldXY    : TEXCOORD1;   // world-space XY (metres; 1 unit = 1 m at PPU 32)
                float  cellLift   : TEXCOORD2;   // the drawn lift (m) the displaced stage moved this point up by
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_HeightTex);
            SAMPLER(sampler_HeightTex);
            // The shore-wave field, over the _HeightTex rect. Its own inline bilinear/clamp sampler: the
            // height sampler is stripped from variants that never read the height texture.
            TEXTURE2D(_ShoreWaveTex);
            SAMPLER(sampler_ShoreWave_linear_clamp);

            // Owner-painted slots. Each uses its own sampler so the texture's import settings (author
            // them Point filter + Repeat wrap for the pixel look) drive sampling — no forced inline state.
            TEXTURE2D(_SurfaceTex);   SAMPLER(sampler_SurfaceTex);
            TEXTURE2D(_FoamTex);      SAMPLER(sampler_FoamTex);
            TEXTURE2D(_CausticTex);   SAMPLER(sampler_CausticTex);
            TEXTURE2D(_SparkleTex);   SAMPLER(sampler_SparkleTex);
            TEXTURE2D(_DepthRamp);    SAMPLER(sampler_DepthRamp);
            TEXTURE2D(_WhitecapTex);  SAMPLER(sampler_WhitecapTex);
            // The BAKED SEABED (ADR 0027 #7). NOT a tiling painted slot: it is baked ONCE over the
            // _HeightTex world rect, so it is sampled by world position (not _PaintScale) with the
            // importer's Point filter + Clamp wrap — pixel art, and no smearing between bottom cells.
            TEXTURE2D(_SeabedTex);    SAMPLER(sampler_SeabedTex);
            // ADR 0027 #8: the OBJECT REFLECTION target, written by IsoFacetHullFeature's fourth
            // renderer list and published globally. Read with Load() at integer pixel coordinates —
            // it is exactly camera-render-resolution, so the map is 1:1 and Load shares SV_POSITION's
            // coordinate convention, which sidesteps every render-target Y-flip ambiguity a uv fetch
            // would introduce. ReflectionRegistry binds a 1x1 CLEAR fallback before the pass has ever
            // run (an unbound sampler's grey placeholder has alpha ~0.5 and would smear a flat
            // half-mirror over the whole sea on the first frame of every scene).
            TEXTURE2D(_HHReflectTex);
            // THE CALM MIRROR'S HANDOVER (CalmMirror.cs): a GLOBAL share of the object reflection the calm
            // mirror takes over and lays on the water itself, so nothing reflects twice. 0 (unset, the dial
            // at 0) leaves ObjectReflection exactly as it was; 1 hands all of it to the mirror.
            float _HHCalmMirrorHandover;

            // ADR 0027 #6: the ADVECTED FOAM BUFFER, written by IsoFacetHullFeature's ping-ponged
            // blit and published globally. Single channel; one texel IS one world cell, point
            // filtered. FoamInjectionRegistry binds a BLACK 1x1 fallback before the pass has ever run
            // (an unbound sampler's grey placeholder would read as ~0.5 coverage and wash the entire
            // sea with foam on the first frame of every scene — the same lesson as the interior
            // guard's black 1x1 and the reflection target's clear one).
            // Its own sampler (the repo convention above), so the read inherits the target's POINT /
            // CLAMP state — a bilinear read would blend across cells and undo the crisp world grid.
            TEXTURE2D(_HHFoamBufferTex); SAMPLER(sampler_HHFoamBufferTex);
            TEXTURE2D(_HHCurlHandoffTex);
            SAMPLER(sampler_HHCurlHandoffTex);
            float _HHCurlEnabled;
            float4 _HHCurlHandoffScaleBias;

            // ADR 0046: STILL WATER above the tide (ponds, a brook's fresh reach) — the globals
            // _HHStillTex/_HHStillRect/_HHStillRange and StillLevelAt(), shared with the tidal faces so
            // both read one level, published by StillWaterGlobals from the Core seam's own map (the
            // texture the sim decodes). Unset reads "no still water": every region today, unchanged.
            // Its own sampler, so the read keeps the map's import filter: codes are filtered, THEN
            // decoded, as PaintedStillWater does on the CPU.
            #include "Assets/_Project/Art/Shaders/Include/StillWater.hlsl"
            // THE SEA'S REACH (owner, 2026-11-19: cut-off pools stay still): SeaReach01(), the swell share
            // a point receives at the drawn level, from the region's flooded sill map (SeaReachGlobals).
            // Unset or off the map it is exactly 1: every multiply by it is the older picture, bit for bit.
            #include "Assets/_Project/Art/Shaders/Include/SeaReach.hlsl"
            // CausticShadowMask publishes the origin and size in art pixels. Zero size is unbound.
            Texture2D<float> _HHCausticShadow;
            float4 _HHCausticShadowRect;
            float4 _HHPondShadow; // RGB loss under one crown, fraction to restore
            Texture2D<float> _HHPondScreen;
            Texture2D<float> _HHPondCanopy; // short projection on the caustic art grid
            #include "Assets/_Project/Art/Shaders/Include/DaylightSwellRead.hlsl"

            // ==== W4-4b — THE FLOOR IN THE SHALLOWS (ruling 7 of 2026-10-10: "Shallows: 2B") ==================
            // In clear shallow water the bed the seabed composite lays under the column is the GROUND'S OWN
            // albedo, drawn by the one include the terrain draws the ground with (ShallowsFloorBed, after the
            // seabed readers below). DESKTOP ONLY: a mobile target keeps the painted bed (2A, unbuilt, is the
            // mobile fallback) and never declares the floor's seven textures, which would crowd the sixteen
            // units an ES 3.0 fragment stage is promised.
            //
            // Plain GLOBALS, never Properties and outside UnityPerMaterial: the region's ground writes them
            // into this renderer's block (TerrainSplatSurface.WriteGroundFloor, by the terrain's own names and
            // types) and WaterSurface pushes the switch, so no preset or Water.mat field can carry a stale
            // floor. Unset, each reads 0: the switch off and the kit unloaded, the painted bed.
            #if !defined(SHADER_API_MOBILE)
                #define HH_SHALLOWS_FLOOR 1
            #endif
            #if defined(HH_SHALLOWS_FLOOR)
                float  _ShallowsFloor;             // GameConfig.ShallowsFloor: 0 = the painted bed, bit for bit
                float  _ShallowsFloorRefraction;   // GameConfig.ShallowsFloorRefraction: the view's bend
                float  _DetailLoaded, _DetailOffsetCellMetres;
                float  _FloorPaint, _FloorRipple, _FloorSand, _FloorMarram, _FloorGrass, _FloorShingle;
                float  _BandBlendMetres, _EdgeFadeMetres;
                float  _BandWiggleMetres, _BandWiggleScale, _BandDetailMetres, _BandDetailScale;
                float4 _IslandCenter, _WeatherFacing;
                float  _IslandAspect, _SectorFeather, _SectorBlend;
                float4 _BarFrom, _BarTo;
                float  _BarHalfWidth, _BarSpineHalfWidth, _BarSpineFloor, _BarEdgeBlend;
                float  _PixelsPerMetre, _MacroScale, _MacroStrength;
                float4 _MacroTint;
                float  _WetBandMetres, _WetStrength;
                float4 _WetTint;
                TEXTURE2D(_SplatA); TEXTURE2D(_SplatB); TEXTURE2D(_SplatC);
                TEXTURE2D(_SplatD); TEXTURE2D(_SplatE); TEXTURE2D(_SplatF);
                TEXTURE2D_ARRAY(_DetailArr256);
                // W4-4c: the props under the water (IsoFacetHullFeature's HHUnderWater list: albedo,
                // premultiplied, camera resolution, LOADed so no sampler) and the flag its pass raises
                // once they are drawn. GLOBALS, never in Properties: unset, the flag reads 0, no prop.
                TEXTURE2D(_HHUnderWaterTex);
                float  _HHUnderWaterLive;
                // GameConfig.UnderWaterWeedClarity (WaterSurface pushes it with the floor's switch): how much
                // less of the column the weed is read through than the floor it grows from. Unset reads 0,
                // the floor's own law (UnderWaterPropTransmission).
                float  _HHUnderWaterClarity;
                // URP's inline samplers (Core.hlsl's GlobalSamplers) in the ground's own sampler states (the
                // include's header says why they match): two slots, where the textures' own seven would pass
                // the sixteen a D3D11 stage allows. The splats have no mips, so level 0 IS the texture, and
                // the floor reads them inside its branch with no gradient.
                #define TSA_SAMPLE_SPLAT(tex, smp, uv) SAMPLE_TEXTURE2D_LOD(tex, sampler_LinearClamp, uv, 0)
                #define TSA_SAMPLE_KIT(uv, slice, duvx, duvy) SAMPLE_TEXTURE2D_ARRAY_GRAD(_DetailArr256, sampler_PointRepeat, uv, slice, duvx, duvy)
                #include "Assets/_Project/Art/Shaders/Include/TerrainSplatAlbedo.hlsl"
            #endif

            // GLOBAL sun direction from the day/night cycle (Shader.SetGlobalVector by DayNightController,
            // ADR 0013). NOT per-material, so it lives OUTSIDE the per-material CBUFFER (like the grass
            // shader's _WindWorld). _SunDir.xy = the ground-plane direction TOWARD the sun; (0,0,0,0) when
            // the cycle is not running, in which case the specular falls back to the material's hand-authored
            // _LightDir below. This makes the sea's glints agree with where the global light comes from.
            float4 _SunDir;
            // The day/night SKY/scene colour the controller multiplies the whole frame by (Shader.SetGlobalColor,
            // ADR 0013) — warm at dusk, dark at night, bright at noon. The reflection layer reflects THIS as the
            // sky colour so the mirror reads the current sky. (1,1,1,1) when the cycle is not running (full day),
            // in which case the reflection falls back to the material's _ReflectionColor. Also a GLOBAL (outside
            // the per-material CBUFFER) — both the day/night overlay shader and this one read the same value.
            float4 _DayNightTint;
            // The sun's height: 1 at noon, 0 at the horizon, <=0 at night (ADR 0013). The sun streak fades out as
            // the sun sets (no glitter under a set sun). 0 when the cycle is not running -> handled by the fallback.
            float  _SunElevation;

            // DAY/NIGHT PRE-COMPENSATION per-channel floor (the complete-dark fix; see the post-grade add in
            // frag()). The day/night overlay MULTIPLIES the whole frame by _DayNightTint AFTER this shader runs
            // (ADR 0013), which crushed the in-water light content (boat beam, moon/glitter/stars) to ~3-6% at
            // deep night. The fix divides those additive terms by max(_DayNightTint.rgb, DN_COMP_MIN_CHANNEL)
            // BEFORE the overlay so the multiply cancels — the same pre-compensation pattern the palette
            // guard-rail's PaletteValueFloorDayNight already uses (ADR 0015). The floor bounds the boost at
            // <= 1/0.02 = 50x so a near-zero tint channel can't explode the divide toward infinity; the shipped
            // deepest-night tint channels (~0.022, 0.029, 0.061 = skyTint(0.12,0.16,0.34) x intensity floor 0.18)
            // all EXCEED the floor, so at deepest night the cancellation is exact — no hue shift, no clipping.
            // HDR DEPENDENCY: this only works because the URP asset has HDR ON (UniversalRP.asset
            // m_SupportsHDR: 1) — the compensated values are far above 1 and must SURVIVE the framebuffer to
            // reach the overlay's multiply. If a later mobile port turns HDR off, the buffer clamps to 1 and the
            // lights silently go dim again — re-check this fix there. Mirrors
            // LightMath.DayNightCompensationMinChannel / CompensateForDayNightTint (the headless twin).
            #define DN_COMP_MIN_CHANNEL 0.02

            // GLOBAL shared SIM WIND (published by HiddenHarbours.Art.GrassWindBridge via Shader.SetGlobalVector,
            // the SAME global the grass shader reads). _WindWorld.xy = the wind DIRECTION × a 0..1 strength, so a
            // gust leans the grass AND drifts the water's CLOUD reflections TOGETHER (cohesive sky/scene motion).
            // (0,0,0,0) when nothing publishes it -> the cloud drift falls back to a gentle fixed +X creep, so an
            // empty material / a bare art scene still reads sensibly (never a frozen or NaN drift). A GLOBAL
            // (outside the per-material CBUFFER) like _SunDir; reading it adds NO new C# uniform push to this shader.
            float4 _WindWorld;

            // GLOBAL LIVING-MOON state (published by HiddenHarbours.Art.MoonCycle via Shader.SetGlobalVector).
            // The moon RISES/ARCS/SETS across the night and cycles through its PHASES (tied to the same lunar
            // period as the spring/neap tides). The water reflection reads these to POSITION + SHAPE the
            // reflected moon. GLOBALS (outside the per-material CBUFFER), so an empty material still compiles and
            // a no-MoonCycle scene reads them as zero -> the reflection falls back to a fixed opposite-sun moon.
            //   _MoonDir.xy        — the moon's CURRENT reflected ground direction (sweeps east->west); (0,0) = down.
            //   _MoonPhaseState    — x = phase 0..1 (0 new, 0.5 full), y = signed terminator (the crescent mask),
            //                        z = live brightness (illuminated-fraction × presence), w = above-horizon 0..1.
            float4 _MoonDir;
            float4 _MoonPhaseState;

            // GLOBAL BOAT SPOTLIGHT (ADR 0016) — published by HiddenHarbours.Art.BoatSpotlight via Shader.SetGlobal*.
            // The boat's additive QUAD lights LAND, but the URP 2D renderer draws this custom-shader WATER OVER the
            // quad regardless of sorting order (two quad-sort fixes failed). So the water LIGHTS ITSELF: the frag
            // reads these globals and ADDS the cone illumination to its own col.rgb (NO sorting dependency — it
            // cannot fail like the quad did, and composes with the reflection/foam/palette). ONE light for now
            // (the boat spotlight is THE night-nav light); the clean extension to many is to publish ARRAYS +
            // a count and loop — the single-light path is a count-1 case of that. GLOBALS (outside the per-material
            // CBUFFER) like _SunDir, so an empty material still compiles and a no-boat scene reads them as zero.
            float4 _BoatLightPos;       // xy = world lamp position (the bow anchor)
            float4 _BoatLightDir;       // xy = world beam axis (the boat heading; ~unit length)
            float4 _BoatLightColor;     // rgb = beam colour
            float4 _BoatLightParams;    // x = intensity (<=0 means OFF), y = range (m), z = cos(halfAngle), w = cos(innerAngle)
            float4 _BoatLightParams2;   // x = radial edge softness, y = gate threshold, z = gate softness, w = cycle-off fallback

            // ---- MANY WATER LIGHTS (the array the ADR 0016 note above reserved) ---------------------------
            // Published by HiddenHarbours.Art.WaterLightBridge (the WaveFieldBridge pattern: self-installing,
            // ONE owner of the globals, every frame). The bridge picks the nearest WATER_MAX_LIGHTS emitters to
            // the camera and publishes them here; _WaterLightCount is how many slots are live.
            //
            // The SINGLETON ABOVE IS NOT SUMMED WHEN THESE ARE LIVE. _BoatLight* stays published because the
            // OTHER lit path reads it — SpriteLitDecor.hlsl lights trees/shrubs/plants from that one lamp
            // (TWO lit paths BY DESIGN; this PR touches only the water). Summing both would double-count the
            // primary lamp on the water. Count 0 => no bridge running (a bare art scene, a legacy scene, a
            // harness) => the water falls back to the singleton, which is EXACTLY the shipped ADR 0016 path.
            //
            // .z of a position is the lamp HEIGHT above mean water in metres — the lever the wave relief turns
            // a uniform disc into a raking beam with (a high lamp flattens, a low one rakes). 0 = not published,
            // which the relief reads as "no height known" and skips, leaving the flat cone exactly as it was.
            #define WATER_MAX_LIGHTS 4
            float4 _WaterLightPos[WATER_MAX_LIGHTS];      // xy = world lamp pos, z = lamp height (m)
            float4 _WaterLightDir[WATER_MAX_LIGHTS];      // xy = world beam axis (~unit)
            float4 _WaterLightColor[WATER_MAX_LIGHTS];    // rgb = beam colour
            float4 _WaterLightParams[WATER_MAX_LIGHTS];   // x = intensity, y = range, z = cos(half), w = cos(inner)
            float4 _WaterLightParams2[WATER_MAX_LIGHTS];  // x = edge soft, y = gate thr, z = gate soft, w = fallback
            float  _WaterLightCount;                      // live slots; 0 = no bridge -> legacy singleton path

            // GLOBAL SHARED WAVE FIELD (ADR 0018 B1) — published by HiddenHarbours.Art.WaveFieldBridge via
            // Shader.SetGlobalVector, EVERY FRAME. The bridge ticks the SAME WaveFieldAnimator the boat's
            // rocking (BoatWaveMotion, B2) ticks — eased train parameters, dispersion speed re-derived from
            // the EASED wavelength in C#, phase accumulated INCREMENTALLY in double and BAKED into the
            // published phase — so the water pixels and the hull ride the IDENTICAL eased sea, and there is
            // NO time uniform here at all: WaveFieldSample() below evaluates theta = k*(dir.worldPos) + phi.
            // The shader NEVER re-derives the phase speed (dispersion lives in C# only, ADR 0018 §(4)).
            // GLOBALS (outside the per-material CBUFFER) like _SunDir/_WindWorld/_MoonDir: an empty material
            // still compiles, and a no-bridge scene (edit mode / bare art scene / cycle off) reads them as
            // ZERO -> count 0 -> the legacy noise-swell path holds (the "unset" convention).
            float4 _WaveTrain0;      // xy = unit travel direction, z = wave number k = 2pi/lambda, w = amplitude (m)
            float4 _WaveTrain1;
            float4 _WaveTrain2;
            float4 _WaveTrain3;
            // ADR 0027 P2 widened the field 4 -> 8 (the ADR 0018 amendment): a JONSWAP spectrum needs
            // enough frequencies to carry a SHAPE and to let neighbours beat into wave GROUPS. Slots
            // beyond the live count publish zero, so a pre-P2 bridge (or none) still reads silent.
            float4 _WaveTrain4;
            float4 _WaveTrain5;
            float4 _WaveTrain6;
            float4 _WaveTrain7;
            float4 _WavePhases;      // per-train phase (rad) for trains 0-3, accumulated in C# DOUBLE + wrapped
            float4 _WavePhases2;     // ... and for trains 4-7
            float4 _WaveFieldParams; // x = live train count (0 = not published), y = crest sharpening p,
                                     // z = total amplitude (m; the crest normalizer),
                                     // w = the DOMINANT (spectral-peak) slot index -- was `reserved`,
                                     //     published as 0, which is what the flat weighting still sends

            // GLOBAL CAMERA FRAMING (ADR 0027 #10) — how many METRES of sea the camera currently shows down
            // the screen, published by HiddenHarbours.Art.WaterSurface via Shader.SetGlobalFloat (the
            // WaveFieldBridge pattern). ONLY the ripple band's density fade reads it. A GLOBAL (outside the
            // per-material CBUFFER) like _SunDir/_WindWorld/_WaveFieldParams, so an empty material still
            // compiles; UNSET reads as 0, and the fade's `<= 0` branch turns that into NO fade rather than a
            // silently blank band (see RippleFramingFade).
            //
            // ⚠️ It is a derived-physics PUSH, NOT a mood colour: it must never enter
            // WaterSurface.MoodFloatNames, which would ease it from the eight preset materials and
            // double-drive it — the same discipline that keeps _Chop/_Roughness/_Flow out of that list.
            float _SeaFramingHeight;

            // GLOBAL FOAM-BUFFER WINDOW (ADR 0027 #6) — where in the WORLD the advected foam buffer
            // currently sits, published by IsoFacetHullFeature alongside the target itself:
            //   xy = the CELL-SNAPPED lower-left corner of the window (world m)
            //   z  = the window extent (m)   w = 1/extent
            //
            // 🔴 This vector IS the crawl law made concrete. Because the origin is snapped to a world
            // cell lattice on the C# side and the buffer scrolls only in WHOLE cells, mapping a world
            // position through it always lands on the same texel for the same patch of sea — so a
            // wake stays painted where the boat went while the camera pans over it. Reading the RT on
            // its own screen-space grid instead is exactly the artefact the ADR warns about.
            // Twin: FoamBuffer.SampleUv / FoamBuffer.WorldCellOrigin.
            //
            // A GLOBAL (outside the per-material CBUFFER) like _SunDir/_SeaFramingHeight: the window
            // belongs to the CAMERA, not to any one water renderer. UNSET reads as all-zero, and
            // z <= 0 is the "never published" branch — no foam, never a grey wash.
            float4 _HHFoamBufferWorld;
            float4 _HHFoamDrifted;   // xy = how far the foam has drifted in all, round again after 64 m

            // ---- THE WAKE LIFT's per-hull state (water PR F, register row 27) ----------------------
            // One slot per hull making way, published by FoamInjectionRegistry.PublishWakeLift from the
            // taps FoamInjector already owns. GLOBALS (outside the per-material CBUFFER) like
            // _HHFoamBufferWorld and for the same reason: a hull's wake belongs to the HULL, not to any
            // one water renderer, and the displaced chunks only ever receive a copy of the flat
            // renderer's property block.
            //   _HHWakeLiftRoot[i]  : xy = her transom in world m, zw = her unit forward direction.
            //   _HHWakeLiftShape[i] : x = the wake gate 0..1 (0 at rest), y = the transverse wavelength
            //                         (m) that keeps station at her speed THROUGH THE WATER,
            //                         z = her churned half-beam (m), w = metres from the root
            //                         forward to her leading end (0 = she raises no mound there).
            // x or y at 0 is an UNUSED SLOT and the loop skips it — which is also exactly how a boat
            // lying to her mooring costs nothing. UNSET reads as all-zero, i.e. no hull anywhere.
            //
            // ⚠️ HH_WAKE_LIFT_MAX is a COMPILE-TIME bound, pinned to FoamBuffer.MaxInjectors by
            // WakeLiftMathTests. It must never become a runtime uniform: [unroll] over a runtime bound
            // is a named magenta trap in this project (WaterShaderCompileGuardTests).
            #define HH_WAKE_LIFT_MAX 8
            float4 _HHWakeLiftRoot[HH_WAKE_LIFT_MAX];
            float4 _HHWakeLiftShape[HH_WAKE_LIFT_MAX];

            // ---- THE SEA'S FOAM PARTS ROUND A HULL - globals, published by HullFootprintRegistry (Art) ------
            // Each live hull's waterline as an ellipse on the ground plane foam is laid in:
            //   _HHHullFootprintA[i] : xy = her middle (world m), z = the clear band (m, from
            //                          HullFoamSettings.LaneClearMeters), w = z plus the soft edge
            //                          (LaneClearSoftMeters); w 0 = an unused slot.
            //   _HHHullFootprintB[i] : the 2x2 inverse frame, row 0 in xy and row 1 in zw, taking a ground
            //                          offset from her middle to her waterline ellipse's unit frame.
            //   _HHHullFootprintCount: live slots. UNSET reads as 0: no hull anywhere, nothing parts.
            // HH_HULL_FOOTPRINT_MAX is pinned to HullFootprintRegistry.MaxHulls (compile-time unroll).
            #define HH_HULL_FOOTPRINT_MAX 8
            float4 _HHHullFootprintA[HH_HULL_FOOTPRINT_MAX];
            float4 _HHHullFootprintB[HH_HULL_FOOTPRINT_MAX];
            float  _HHHullFootprintCount;
            float4 _HHHullContact[HH_HULL_FOOTPRINT_MAX]; // rough share, harbour bow share, half-length and half-beam (m)

            // _SlowBowBreak, handed over by the fragment: this stands ahead of the material's constants.
            static float4 hhSlowBowBreak = float4(0.0, 0.0, 0.0, 0.0);
            // How much of the sea's drawn foam survives at a ground point: 0 within the clear band of a
            // hull's waterline (measured out along the line from her middle, |d|(1 - 1/r)), back to 1 at
            // the soft edge. HullFootprintRegistry.Keep is the C# twin.
            float HullFootprintKeep(float2 p, float reach, float4 bow, out float contact, out float ripple)
            {
                ripple = 0.0;
                contact = 0.0;
                float keep = 1.0;
                if (_HHHullFootprintCount < 0.5) return keep;
                [loop] for (int i = 0; i < min((int)_HHHullFootprintCount, HH_HULL_FOOTPRINT_MAX); i++)
                {
                    float4 a = _HHHullFootprintA[i];
                    float4 b = _HHHullFootprintB[i];
                    float2 d = p - a.xy;
                    float2 local = float2(dot(b.xy, d), dot(b.zw, d));
                    float r = length(local);
                    // A narrow pressure ridge either side of the stem: two
                    // shoulders that fade astern. Rowing uses the same waterline
                    // frame as a motor at idle. No extra wave sources or foam.
                    float4 hull = _HHHullContact[i];
                    [branch] if (hull.y > 0.0 && bow.w > 0.0)
                    {
                        float aft = (1.0 - local.y) * hull.z;
                        float halfBeam = hull.w;
                        float span = abs(local.x) * halfBeam;
                        float width = max(bow.z, 1e-4);
                        // A rounded crest with the beam's radius at the nose, opening
                        // smoothly to the authored far-field tangent. Start its pressure
                        // rise ahead of the stem so both shoulders clear the projected bow.
                        // span^2 = 2 R x + (tangent x)^2. Divide the implicit curve by
                        // its gradient length to hold a constant crest width on the bend.
                        // Scale the lead with the forebody. On a long, narrow hull
                        // a beam-only lead leaves the far shoulder behind the gunwale.
                        float x = aft + hull.z * bow.x * 0.5;
                        float slope2 = bow.x * bow.x;
                        float radius = halfBeam + slope2 * max(x, 0.0);
                        float arm = (span * span - x * (halfBeam + radius))
                                  / max(2.0 * length(float2(span, radius)), width);
                        float trail = saturate(1.0 - max(aft, 0.0) / max(2.0 * hull.z * bow.y, width));
                        float ridge = 1.0 - smoothstep(0.0, width, abs(arm - width));
                        // ON A BIGGER HULL THE CREST IS BROAD ENOUGH TO BREAK. The crest above is one width for every
                        // boat, and thinner than one piece of the lace that tears it, so the lace could only cut it
                        // across: along a cape islander's arm that drew dashes on one ruled curve. A rounded crest
                        // as broad as a share of her size lets the same lace cut it both ways, into loose pieces of
                        // uneven width. Her size, sqrt(half length x half beam) on this plane, is the same on every
                        // heading; at or below .y (the rowed dory) the crest above is kept exactly.
                        [branch] if (hhSlowBowBreak.x > 0.0)
                        {
                            float size = rsqrt(max(abs(b.x * b.w - b.y * b.z), 1e-8));
                            float off = (arm - width) / max(hhSlowBowBreak.x * size, width);
                            ridge = lerp(ridge, hhSlowBowBreak.w * saturate(1.0 - off * off),
                                         smoothstep(hhSlowBowBreak.y, max(hhSlowBowBreak.z, hhSlowBowBreak.y + 1e-3), size));
                        }
                        // Two shoulders beside the stem, never a line drawn across her path (local.x is in half-beams).
                        float shoulder = smoothstep(0.45, 1.05, abs(local.x));
                        ripple = max(ripple, hull.y * trail * ridge * shoulder);
                    }
                    float outside = length(d) * (1.0 - 1.0 / max(r, 1e-4));
                    float s = saturate((outside - a.z) / max(a.w - a.z, 1e-4));
                    contact = max(contact, _HHHullContact[i].x * saturate(1.0 - outside / max(reach, 1e-4)));
                    keep *= a.w > 0.0 ? s * s * (3.0 - 2.0 * s) : 1.0;
                }
                return keep;
            }

            // ---- REAL WAVES FROM HULLS — globals, published by HullWaveBridge (Core HullWaveField) ---------
            // Every hull making way lays wave sources at her stern and her bow; each is a ring of crests
            // spreading from where it was laid. Aged on the CPU in double, so only small numbers arrive:
            //   _HHHullWaveA[i]    : xy = where it was laid (world m), z = its height now (m),
            //                        w = its band's radius now (m)
            //   _HHHullWaveB[i]    : x = k (2pi/wavelength), y = its crests' phase now (rad, [0, 2pi)),
            //                        z = 1 / band width (1/m), w = 0. Its reach (past it the ring draws nothing)
            //                        is a.w + HH_HULL_WAVE_PACKET_REACH / |b.z|, the radius the CPU culls with.
            //                        A V ring (a hull under motor or sail) packs w = her travel
            //                        (HullWaveMath.PackTravel), y = k * front, z = its arm span (m); its width is
            //                        k * _HHHullWaveV2.y and its reach HullWaveMath.VArmReach
            //   _HHHullWaveParams  : x = live count, y = drawn lift per metre, z = 1 / spread metres,
            //                        w = 1 while hull waves are on (0 = OFF: the older wake train draws)
            //   _HHHullWaveShade   : x = face light, y = crest light /m, z = trough dark /m, w = crest foam
            //   _HHHullWaveFoam    : x = crest foam onset (m), y = crest foam ramp (m), z = trough share of the
            //                        ceiling (a trough darkens at most this share of what a crest lifts)
            //   _HHHullWaveFoamAge : x = crest foam steepness onset, y = its ramp, z = the foam mat's age tear
            //   _HHHullWaveLook    : x = shade ceiling (share of the water's colour), y = breakup share,
            //                        z = 1 / breakup metres, w = wobble metres
            //   _HHHullWaveLowLight: x = the extra shade at full low light, y = the sun's luminance at which
            //                        it starts, z = the luminance at which it is full (HullWaveMath.LowLightGain),
            //                        w = x for a motored hull's V waves (MotorVLowLightGain)
            //   _HHHullWaveArcs    : x = how much of a ring packed with a NEGATIVE 1/width (a short hull's) is torn
            //                        away into arcs, y = whole arcs round the ring, z = band widths it opens before
            //                        it is fully torn (0 = torn from birth) (HullWaveBridge.ArcsVector)
            //   _HHHullWaveV       : the V arms a ring packed with a travel draws: x = sin alpha, y = cos alpha,
            //                        z = tan(arm half width), w = arm blend wavelengths (HullWaveMath.VArmFrame)
            //   _HHHullWaveV2      : x = V share (0 = whole rings), y = 1 / (2pi * packet wavelengths), z = arm overlap spans
            //                        (HullWaveMath.VArmMix)
            // UNSET reads all-zero: count 0, OFF, nothing drawn and nothing read.
            // HH_HULL_WAVE_MAX is a COMPILE-TIME bound pinned to HullWaveField.ShaderCapacity by
            // HullWaveMathTests; the loops run [loop] and break at the live count, never [unroll] over it.
            #define HH_HULL_WAVE_MAX 64
            #define HH_HULL_WAVE_PACKET_REACH 3.0     // HullWaveMath.PacketReach
            #define HH_HULL_WAVE_TRAVEL_STEPS 2048.0  // HullWaveMath.TravelSteps
            #define HH_HULL_WAVE_TRAVEL_HALF 1023.5   // HullWaveMath.TravelHalfRange
            #define HH_HULL_WAVE_ARM_AREA 1.0666667   // HullWaveMath.VArmWindowArea (16/15)
            float4 _HHHullWaveA[HH_HULL_WAVE_MAX];
            float4 _HHHullWaveB[HH_HULL_WAVE_MAX];
            float4 _HHHullWaveParams;
            float4 _HHHullWaveShade;
            float4 _HHHullWaveFoam;
            float4 _HHHullWaveLook;
            float4 _HHHullWaveFoamAge;
            float4 _HHHullWaveLowLight;
            float4 _HHHullWaveArcs;
            float4 _HHHullWaveV;
            float4 _HHHullWaveV2;

            // ---- WIND FETCH (ADR 0027 #1) — globals, published by WaveFieldBridge.PublishFetchGlobals ------
            // How far the wind has blown over open water before it reaches this pixel. Lee shores go calm,
            // exposed shores build.
            //   _WaveFetchParams  : x = strength (0 = OFF, the shipped passthrough — the march is skipped
            //                       entirely), y = march step (metres), z = lee floor, w = response exponent.
            //   _WaveFetchParams2 : x = shore band (metres), y = posterize bands (< 2 = smooth),
            //                       zw = the UPWIND unit direction to march along (zero = dead calm/unset).
            //
            // ⚠️ TIER B, and the only item on the realness pass that is. This envelope scales the field the
            // HULLS RIDE, not just col.rgb — deliberately. A shader-only damp here would be the
            // _OceanSwellScale incident by construction: glass drawn behind the headland, open-water swell
            // still boarding the boat in it. C# twin: HiddenHarbours.Core.WaveFetch (change one, change both).
            //
            // ⚠️ PUSHES, not mood floats — never add these to WaterSurface.MoodFloatNames (they would then be
            // eased from the preset materials, driving the drawn sea from a source the hull cannot read).
            //
            // Both default to 0 when unpublished: strength 0 => envelope 1 => the legacy sea, so a bare
            // material or an art scene with no bridge is unaffected (the _DayNightTint/_MoonDir convention).
            float4 _WaveSwell; // active, upstream.xy, step metres
            float _WaveSwellBand;
            float4 _WaveSwellHarbour, _WaveSwellCove;
            float _WaveSwellFeather;
            float4 _WaveSwellHarbourShelter; // x harbour swell share (0 = glass), y harbour feather metres (0 = _WaveSwellFeather)
            float4 _WaveFetchGrowth;
            float _WaveFetchFullStrength;
            float _WaveFetchGrowthPower;
            float4 _WaveFetchParams;
            float4 _WaveFetchParams2;
            //   _WaveFetchFringe  : the SHORE FRINGE in a lee. x = the roughness its foam keeps where the lee is
            //                       complete, y = the sea state its swash keeps there, z = the fetch factor at and
            //                       above which the fringe reads as open water. z = 0 (unpublished) = no lee: the
            //                       fringe reads the open sea's values, as before. Twin: WaveFetch.FringeLee.
            float4 _WaveFetchFringe;

            // ---- BREAKING WAVES (ADR 0040), published by WaveFieldBridge.PublishBreakerGlobals -------
            // The CONTOUR, solved once per tick rather than per pixel. The forward criterion costs a
            // tanh, two pows, a sinh and a sqrt, and the whitewater march below needs it SURF_MARCH_STEPS
            // times per pixel; inverting it on the CPU turns that into "is the water shallower than the
            // break depth?" — one smoothstep, no transcendentals. See Core/Environment/BreakerContour.cs.
            //
            // _BreakerDepths : xyz = break depth (m) at fetch envelope 1 / mid / lee floor, w = lee floor
            // _BreakerOuter  : xyz = the gate's outer depth at the same three, w = 1 if this sea breaks
            // _BreakerParams : x = march step (m), y = whitewater decay tau (s), z = g, w = H0 (m)
            //
            // ⚠️ PUSHES, not mood floats — never add these to WaterSurface.MoodFloatNames, for exactly
            // the reason the fetch params carry: they would then be eased from the preset materials and
            // the DRAWN surf would leave the sea the hull is actually in.
            //
            // All default to 0 when unpublished, and _BreakerOuter.w = 0 means "breaks nowhere" — so a
            // bare material or an art scene with no bridge draws no surf at all (the _DayNightTint /
            // _MoonDir "unset" convention).
            float4 _BreakerDepths;
            float4 _BreakerOuter;
            float4 _BreakerParams;
            float4 _BreakerAnatomy;   // x = L0 (m), y = gamma, z = spilling limit, w = plunging limit
            // ADR 0040 rev 3 — the BORE's dials from GameConfig.Breakers (WaveFieldBridge.PublishBreakerGlobals):
            // x = pulse sharpness (0 = no pulse: the steady state), y = set strength (0 = every bore born at
            // full energy), z = Hunt's run-up coefficient, w = the run-up cap (m of level). All-zero = a stale
            // config = the surf exactly as revision 2 shipped it.
            float4 _BreakerBore;
            // The bore clock's REFRACTION from GameConfig.Breakers (WaveFieldBridge.PublishBreakerGlobals):
            // x = refraction (1 = crests on the contours), y = static alongshore jitter (deg), z = its
            // wavelength (m). All-zero = unpublished = the offshore heading, as before.
            float4 _BreakerRefract;
            // The drawn wash's lee edge (WaveFieldBridge.PublishBreakerGlobals): x = how wide the envelope's
            // land shadow is softened (m, BreakerSettings.BoreLeeSoftenMeters), y = the break depth over which
            // the run-up takes the drawn edge (m, BoreEdgeFadeDepthMeters), z = the step between the two lee
            // reads above which the bore keeps its own hard read (BoreHardReadStep). All-zero = the previous hard edge.
            float4 _BoreLeeFade;
            // The drawn edge on flat beds (WaveFieldBridge.PublishBreakerGlobals): x = the seabed slope below which
            // the swash's along-shore offset fades out (m/m, BreakerSettings.SwashSteadyEdgeSlope), y = the wet
            // film's depth inside the drawn edge (m, EdgeWetFilmMeters), z = how much younger the wash lip reads
            // over full water on a shore no bore runs up (WashLipStillFresh). All-zero = the previous edge.
            float4 _ShoreThinEdge;
            // The wash's white lip (WaveFieldBridge.PublishBreakerGlobals): x = where it sits inside the wet
            // film (share of _ShoreThinEdge.y, BreakerSettings.WashLipFilmShare), y = its resting age in the
            // one foam sheet (WashLipAgeFloor), z = the age it gains on the backwash (WashLipBackwashAge),
            // w = how much its width follows the sheet's lace (WashLipWidthVary). All-zero = the solid line
            // at the drawn edge.
            float4 _ShoreWashLip;

            // SRP-batcher friendly: every per-material property in one CBUFFER (the runtime sets these via a
            // MaterialPropertyBlock; the sim-driven ones change on the slow tick, not per frame).
            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float  _ShallowDepth;
                float  _DeepDepth;
                float  _DepthBands;
                float  _DepthBandDitherWin;
                float  _PondDepthSoftening;
                float  _StillBandWander;
                float  _PondShadowRelief;
                float  _PondShadowWeather;
                float  _CreekShadowKeep;
                float  _PondRainShadowKeep;
                float  _PondRainShadowReach;
                float  _PondTuftDensity;
                float  _PondTuftVariation;
                float  _CreekDepthSoftening;
                float  _CreekBankReach;
                float  _CreekBankLevel;
                float  _ArtGridSnap;
                float4 _ArtCellSnap;
                float4 _ArtCellGround;
                float  _ShoreFoamTones;
                float  _ShoreFoamCut;
                float  _ShoreFoamEdgeCut;
                float  _ShoreFoamEdgeTone;
                float  _WashSurfTones;
                float  _ShoreWetFilmCut;
                float  _ShoreWetFilmTone;
                // Deep-blue enrichment (bounded base-colour pull toward a rich navy in deep water).
                float  _DeepBlueStrength;
                float4 _DeepBlueColor;
                float  _DeepBlueStart;
                float  _PixelsPerUnit;
                float  _NoiseScale;
                float  _Flow;
                float4 _FlowDir;
                float  _Chop;
                float  _SurfaceTint;
                // Wind chop + syncopation (multi-rate / multi-direction surface octaves).
                float4 _WindDir;
                float  _WindChop;
                float  _WindChopScale;
                float  _WindChopSpeed;
                // ADR 0027 #4 + #9 — band scaling with sea state + dispersion-derived speeds (default OFF).
                float  _BandScaleResponse;
                float  _DispersionScale;
                float  _DispersionChopMult;
                float  _DispersionCrossMult;
                float  _DispersionSwellMult;
                float  _DispersionShoalBunch;
                float4 _CrossSwellDir;
                float  _CrossSwellSpeed;
                float  _CrossSwellScale;
                float  _Octave2Weight;
                float  _Octave3Weight;
                // FBM low-frequency variance (organic patches + sparkle scatter).
                float  _FbmScale;
                float  _FbmDriftSpeed;
                float  _FbmStrength;
                float4 _FbmTint;
                float  _FbmGateLo;
                float  _FbmGateHi;
                float  _SpecBands;
                // Rolling ocean swell (large-scale cohesion; col.rgb-only brightness bands).
                float4 _OceanSwellDir;
                float  _OceanSwellScale;
                float  _OceanSwellSpeed;
                float  _OceanSwellStrength;
                float  _OceanSwellSharpness;
                // Swell READ legibility (crest/trough VALUE contrast; col.rgb-only, its own gate).
                float  _SwellReadStrength;
                float  _SwellReadBands;
                float  _SwellReadRelative;
                // Swell FACE shading (lit face / shaded back off the wave field's analytic slope).
                float  _SwellFaceShade;
                float4 _FaceRead;
                float4 _FaceReadLow;
                float4 _FaceReadLift;
                float  _SunSideStrength;
                // Crest GLOW (gains 3): light through a thin crest at low sun, behind it.
                float  _CrestGlowStrength;
                float  _CrestGlowTop;
                float  _CrestGlowThickness;
                float  _CrestGlowBands;
                // Modelled-swell CALM gate (shared by the read band + the face shade; keys _Chop).
                float  _SwellReadSeaStateLo;
                float  _SwellReadSeaStateHi;
                float4 _FoamColor;
                float  _FoamWidth;
                float  _FoamBandMaxMetres;
                float  _FoamBandSlopeFloor;
                float  _FoamSoftness;
                float  _FoamNoise;
                float  _Roughness;
                // Wind-streaked foam + swell coupling + the foam-drift wind/current blend.
                float  _FoamStreakStretch;
                float  _FoamCrestGate;
                float  _SpecSwellBias;
                float  _FoamDriftWindVsCurrent;
                // Living foam: the evolving-field boil + the soft-threshold (merge/separate) levers.
                float  _FoamEvolveSpeed;
                float  _FoamBlobScale;
                float  _FoamThreshold;
                float  _FoamThresholdSoft;
                // Dual-zone density (solid-white core + milky soft edge) + the condition coupling.
                float  _FoamSolidThreshold;
                float  _FoamDensity;
                float  _FoamDensityWind;
                // Whitecap lifecycle (form on the crest -> peak -> collapse to milky residual).
                float  _WhitecapFormSharpness;
                float  _WhitecapPeakDensity;
                float  _WhitecapCollapseRate;
                // Foam clumping (broad slow patch field: windrows + crest-shed rafts, not an even sprinkle).
                float  _FoamClumpStrength;
                float  _FoamClumpScale;
                float  _FoamClumpStretch;
                // Shared wave field (ADR 0018 B1): the whitecap sea-state onset over total train amplitude.
                float  _WhitecapOnsetAmp;
                // ADR 0027 #3 — convergence (Jacobian) foam gate (default OFF).
                float  _FoamConvergenceStrength;
                float  _FoamConvergencePinch;
                float  _FoamConvergenceStep;
                // Shoreward swell/foam bias (near-coast roll-in; visual direction only).
                float  _ShorewardBias;
                float  _ShorewardFalloff;
                float  _ShorewardDryFull;
                float  _ShorewardDryReach;
                float  _ShoreSampleStep;
                float  _SwashAmplitude;
                float  _SwashSpeed;
                float  _SwashWavelength;
                float  _SwashAlongShoreVary;
                float  _SwashEdgeShift;
                float  _SwashMaxEdgeShift;
                float  _SwashCalmGate;
                // Shore band quantization: the foam-edge dither and the cosmetic slope floor.
                float  _FoamEdgeDither;
                float  _ShoreSlopeFloor;
                // BREAKING WAVES (ADR 0040) — the LOOK knobs only. WHERE the surf is comes from the
                // painted seabed + the tide via _BreakerDepths/_BreakerOuter (globals, above); nothing
                // in this block can move the break line, and that is the point.
                float  _SurfStrength;
                float4 _SurfColor;
                float  _SurfAgeStrength;   // the surf's share of the ONE foam walk (row 2)
                float  _SurfCrestBoost;
                float  _SurfCrestWidth;
                float  _SurfNoiseScale;
                float  _SurfEvolveSpeed;
                float  _SurfThreshold;
                float  _SurfThresholdSoft;
                float  _SurfBands;
                float  _SurfBandDither;
                float  _WashSheetOpacity, _WashLineWidth, _WashLineOpacity, _WashSeawardDepth, _WashPresenceRamp;
                float  _WashLeeShare, _WashResidueSoften, _WashAnatomyFade, _WashMaxCover;
                float  _WashSurfReach, _WashSurfLift;
                float  _WashSurfDetail, _WashSurfSmooth, _WashGroundScale;
                float  _WashSurfEven, _ShoreLaceContrast, _ShoreLaceSize, _ShoreLaceCellMax;
                float  _WashLeftFoamSeconds, _WashLeftFoamOpacity;
                float  _WashLeftFoamDrainTones, _WashLeftFoamBreakup, _WashLeftFoamCarry, _WashLeftFoamJoin;
                float4 _WashLeftFoamDrainCuts, _WashLeftFoamDrainLevels;
                float  _SurfShoreLook;
                float4 _SurfShoreAge, _WashLeftFoamForm;
                float4 _WashDrainPatches;
                float4 _WashDrainDetail;
                float4 _SurfShoreLip;
                float4 _SurfShoreOpen, _SurfShoreResidue;
                float4 _SurfLipTones;
                float4 _SurfLipDrain;
                float4 _SurfLipTravel;
                float4 _SurfJoin;
                float4 _SurfOverlap;
                float4 _SurfContrast;
                float4 _SurfWeakCrest;
                float  _SurfArrivalCover;
                float4 _SurfUndertone, _SurfRafts, _WashSandFade, _SurfEdgeBend;
                float4 _WashLipLobes;
                float4 _SurfBank;
                float4 _WashBend;
                float4 _WashHighWater;
            float4 _SurfBankTaper;
                float  _SurfSheetBuildSeconds;
                float  _SurfSheetSweepMps, _SurfSheetSweepFromMetres, _SurfSheetSweepUpMps;
                float  _SurfSwellYield, _SwellShoalDepth;
                // B1 FRINGE UNIFORM BEGIN
                float  _SurfFringeSequenceStrength;
                // B1 FRINGE UNIFORM END
                float  _SurfSupersedeFringe;
                float  _SurfPlungeStrength;
                float  _SurfLipThrow;
                float  _SurfLipWidth;
                float4 _SurfLipColor;
                float  _SurfBarrelShade;
                float4 _SurfBarrelColor;
                float  _SurfBarrelBodyShare;
                float  _SurfBarrelBodyDark;
                float  _SurfPocketWidth;
                float  _SurfPocketBoost;
                // The bore's look dials (ADR 0040 rev 3) — 0 = the exact passthrough, each.
                float  _SurfBeatStrength;
                float  _SurfRunUpStrength;
                float  _SurfFrontSlope;
                float  _SurfDepositStrength;   // C#-read; see the property
                // Organic shore fringe (LOOK-ONLY prototype; cosmetic, foam/alpha band only — ADR 0012).
                float  _ShoreNoise;
                float  _ShoreNoiseScale;
                float  _ShoreNoiseBand;
                float4 _SpecColor;
                float  _SpecAmount;
                float4 _SpecRide;
                float  _SpecSharpness;
                float4 _LightDir;
                float4 _CausticColor;
                float  _CausticAmount;
                float  _CausticShelter;
                float  _CausticShadow;
                float  _CausticScale;
                float  _CausticDepth;
                // Sky reflections (sea-state-driven; col.rgb-only dressing).
                float  _ReflectionStrength;
                float  _ReflectionFadeChop;
                float  _ReflectionWindFade;
                float  _ReflectionChopScatter;
                float  _ReflectionWindScatter;
                float  _ReflectionSkyTint;
                float4 _ReflectionColor;
                float  _ReflectionSmear;
                // The mirror's FORM (the 2026-09-02 ruling): driven off the field's own slope, not a
                // wavelength. _MirrorForm 0 = the shipped stripe, exactly. col.rgb ONLY (P1, rule 5).
                float  _MirrorForm;
                float  _MirrorSheen;
                float  _MirrorTiltScale;
                float  _MirrorTiltSoft;
                float  _ReflectionSunStreak;
                float  _ReflectionSunSharp;
                float4 _SunStreakBreak;
                float4 _SunGlintCrisp;
                float4 _SunGlintSea;
                float4 _SunGlintTame;
                float4 _SunGlintGroups;
                float4 _CloudForm;
                // ADR 0027 #8 — object reflections (the HHReflect list, warped by the wave field).
                float  _ObjectReflectStrength;
                float  _ObjectReflectWarp;
                float  _ObjectReflectSink;
                float  _ObjectReflectFadeChop;
                float  _ObjectReflectLowLight;
                // Sky-content reflection (clouds + moon glitter + stars; col.rgb-only dressing, day/night-driven).
                float  _SkyReflectionStrength;
                float  _CloudStrength;
                float  _CloudScale;
                float  _CloudDriftSpeed;
                float  _CloudSoftness;
                float  _CloudCameraShare;
                float  _CloudTones;
                float4 _CloudColor;
                float  _CloudMoonlitVis;
                float  _MoonStrength;
                float  _MoonSize;
                float  _MoonGlitter;
                float  _MoonGlitterLength;
                float4 _MoonColor;
                float  _StarStrength;
                float  _StarDensity;
                float4 _StarGlint;
                float4 _MoonFacet;
                float  _StarTwinkleSpeed;
                float  _NightStart;
                float  _NightSoftness;
                float  _NightSunCutoff;
                float  _SunGlitterStrength;
                float4 _SunGlitterColor;
                float  _SunGlitterForm;
                float4 _SunGlitterCell;
                float4 _SunGlitterDash;
                float  _SunGlitterSpark;
                float4 _SunGlitterCeil;
                float  _SunGlitterDrift;
                float4 _LowSunWindow;
                float4 _LowSunSheen;
                float4 _LowSunSkyNear;
                float4 _LowSunSkyFar;
                float  _LowSunHueHold;
                float  _LowSunWakeHold;
                float4 _WarmLight;
                float  _WaterLevel;
                float  _HeightMin;
                float  _HeightMax;
                float4 _HeightWorldMin;
                float4 _HeightWorldSize;
                float  _ShoreWaveBend;
                float  _ShoreWaveReach;
                float  _ShoreWaveOn;
                float  _ShoreCapFade;
                float  _ShoreCapAlign;
                // Painted-texture blend strengths + tiling (the _Use* toggle floats live only as keyword
                // drivers — like _UseHeightTex — and are intentionally NOT in the CBUFFER).
                float  _PaintScale;
                float  _UntileStrength;
                float  _SurfaceTexStrength;
                float  _FoamTexStrength;
                float  _CausticTexStrength;
                float  _SparkleTexStrength;
                float  _SparkleTexScale;
                float  _WhitecapTexStrength;
                float  _WhitecapTexScale;
                // The caps' share of the ONE foam colour walk (row 2's direction). 0 = the shipped flat
                // white, exactly. col.rgb ONLY (P1, rule 5).
                float  _CapAgeStrength;
                // Palette guard-rail (the final soft grade; col.rgb-only — ADR 0015).
                float  _PaletteGradeStrength;
                float  _PaletteValueFloor;
                float  _PaletteValueCeil;
                float  _PaletteSatCap;
                float  _PalettePullStrength;
                float  _PaletteNightFloor;
                float  _PaletteFloorKnee;
                float4 _PaletteDeep;
                float4 _PaletteMid;
                float4 _PaletteShallow;
                float4 _PaletteFoam;
                // Day-gated caustics (col.rgb) — Arc C, default OFF. (The Arc C see-through-shallows
                // props that sat here are RETIRED by ADR 0027 #7's seabed absorption below.)
                float  _CausticDayGate;
                float  _CausticShallowBias;
                float  _CausticClarity;
                // ADR 0027 #2 — field-driven caustics (curvature of the shared wave field; default OFF).
                float  _CausticCurvatureBlend;
                float  _CausticCurvatureStep;
                float  _CausticCurvatureGain;
                // ADR 0027 #7 — seabed absorption. sigma = _Turbidity (mood-eased, 1/m) x
                // _AbsorptionRatio.rgb (fixed per-channel character). Twin: WaterAbsorption.
                float  _Turbidity;
                float4 _AbsorptionRatio;
                float  _AbsorptionBands;
                float  _FloorFadeOneTone;
                float  _FloorFadeTint;
                float  _WashFloorPainted;
                float  _DepthDitherWashMute;
                // Current drift lines (col.rgb; keyed to _FlowDir/_Flow — the tidal set) — Arc C, default OFF.
                float  _DriftLineStrength;
                float  _DriftLineSpeed;
                float  _DriftLineStretch;
                float4 _DriftLineBreak;
                float  _DriftLineScale;
                float  _DriftLineFoamDrift;
                float  _DriftLineConvergence;
                float  _DriftLineGrid;
                float  _DriftLineSeaStateLo;
                float  _DriftLineSeaStateHi;
                float4 _DriftLineColor;
                float  _DriftLineTones;
                float  _DriftLineCut;
                float  _DriftLineEdgeCut;
                float  _DriftLineEdgeTone;
                // Surface rain rings (col.rgb; _RainIntensity is DERIVED in C# and pushed) — Arc C, default OFF.
                float  _RainIntensity;
                float  _RainRingStrength;
                float  _RainRingScale;
                float  _RainRingDensity;
                float  _RainRingSeaBoost;
                float  _RainRingSpeed;
                float  _RainRingSpan;
                float  _RainRingAspect;
                float  _RainRingGlint;
                float  _RainRingTones;
                float  _RainRingArcSpread;
                float4 _RainRingColor;
                // Storm foam lanes (col.rgb; keyed to _WindDir/_Roughness — the blow) — Arc C, default OFF.
                float  _StormFoamLaneStrength;
                float  _StormFoamLaneStretch;
                float  _StormFoamLaneScale;
                float4 _StormFoamLaneForm;
                float4 _StormLaneVary, _HullBreak, _SurfaceBreak, _SlowBow, _SlowBowBreak, _ShelteredGrain;
                float4 _StormLaneTrim;
                float4 _StormLaneAge;
                // Boat spotlight REVEAL (searchlight not floodlamp; ADR 0016). Per-material so the owner tunes the
                // look on Water.mat: how strongly the cone multiply-lifts the water's own colour, the faint warm
                // additive tint, and a gain that shapes the cone weight before the lift. col.rgb ONLY (P1, rule 5).
                float  _BoatLightBrighten;
                float  _BoatLightTintAmount;
                float  _BoatLightGain;
                // LIT WATER (the night ruling): the lamp ADDS its colour on the sea's own albedo, in the
                // overlay-compensated bucket, so a black sea can be lit at all. 0 = the pre-PR multiply-only
                // reveal, exactly. col.rgb ONLY (P1, rule 5).
                float  _BeamLitStrength;
                // Beam WAVE RELIEF (owner mandate 2026-08-28): how hard the wave field's own slope shapes
                // the cone. Strength 0 = the flat shipped cone, EXACTLY. col.rgb ONLY (P1, rule 5).
                float  _BeamReliefStrength;
                float  _BeamReliefMaxGain;
                float  _BeamReliefMinElevation;
                // ---- displaced surface (ADR 0023; read by the HHWater pass's vertex stage) ----
                float  _WaveExaggeration;
                float  _ShoreFadeBand;
                float4 _WaterIsoDepth;
                // ---- envelope salience (ADR 0023 phase 2 step 2; spike-tuned — see Properties) ----
                float  _CapSalienceStrength;
                float  _CapEnvelopeThreshold;
                float  _CapSolidMargin;
                float  _CapDitherBand;
                float4 _CapCrest;
                float  _CapCrestSpan;
                float  _CapCrestStorm;
                float4 _CapCrestBreak;
                float4 _CapLip;
                float4 _CapLipShape;
                float4 _CapLipAge;
                float4 _CapLipTaper;
                float4 _CapTrail;
                float4 _CapLipEnds;
                float4 _RainSpeckSoft;
                float4 _CapCrestLift;
                float4 _CapLife;
                float4 _CapEndsFray;
                float4 _CapTipStrands;
                float4 _CapTear;
                float  _EnvelopeBandStrength;
                float  _EnvelopeBands;
                float4 _EnvelopeTroughEase;
                float4 _EnvelopeTroughRim;
                float4 _EnvelopeEdgeLap;
                float4 _SwellFaceEdge;
                float  _EnvelopeBandPatchScale;
                float  _EnvelopeBandPatchMin;
                float  _EnvelopeBandWarp;
                float  _EnvelopeBandDitherWin;
                // ADR 0027 #6 — the advected foam buffer's compose (default OFF: _WakeFoamStrength 0).
                float  _WakeFoamStrength;
                float _FoamTransportStrain, _FoamTransportCurl, _FoamTransportCollection;
                float  _WakeFoamThreshold;
                float  _WakeFoamSoftness;
                float  _WakeFoamBands;
                float  _WakeFoamLace;
                float  _WakeFoamLaceScale;
                // The one foam sheet: how each source joins it (GameConfig.FoamSheet).
                float4 _FoamSheetShore;
                float4 _FoamSheetCaps;
                float4 _FoamSheetStorm;
                float4 _FoamSheetConv;
                float4 _FoamSheetWash;
                float  _FoamSheetAgeTear;
                float4 _FoamSheetEdge;
                float4 _FoamSheetDither;
                float  _WakeFoamAgeStrength;
                float  _WakeFoamFreshFloor;
                float  _WakeFoamWhiteHold;
                float  _WakeFoamBlueReach;
                float  _WakeFoamDeepReach;
                float  _WakeBodyLift;
                float  _WakeBodyWhiten;
                float  _WakeBodyLiftChroma;
                // Water PR F (register row 27) — the WAKE LIFT's two dials. Either at 0 is the exact
                // passthrough. Read by vertDisplaced only; the flat Universal2D pass carries no
                // displacement of any kind, so it reads them not at all.
                float  _WakeLiftMetres;
                float  _WakeLiftDecayMetres;
                float  _WakeBowLiftMetres;
                float  _WakeBowShade;
                // ADR 0027 #10 — the capillary ripple band (default OFF: _RippleStrength 0).
                float  _RippleStrength;
                float  _RippleWavelength;
                float  _RippleSpeed;
                float  _DispersionRippleMult;
                float  _RippleWindOnset;
                float  _RippleWindFull;
                float  _RippleWindwardGate;
                float  _RippleLeeFloor;
                float  _RippleBands;
                float  _RippleDitherWin;
                float  _RippleFadeNear;
                float  _RippleFadeFar;
                float  _RippleFadeFloor;
                float4 _RipplePatch;
                float4 _RippleBreak;
            CBUFFER_END

            #define HH_CAUSTIC_VEINS
            #include "Assets/_Project/Art/Shaders/Include/CausticPattern.hlsl"

            // ---- pixelize: snap a world coord to the PPU grid so every layer reads as pixel art (ADR 0010 (2)) ----
            float2 Pixelize(float2 p)
            {
                float ppu = max(_PixelsPerUnit, 1.0);
                return floor(p * ppu) / ppu;
            }

            // ---- a layer's OWN pixel grid: the PPU cell times a divisor (ADR 0027's scale hierarchy) ----
            // Divisor 1 is bit-identical to Pixelize above — the passthrough every consumer defaults to.
            // Twin: WaterDriftLines.PixelizeGrid.
            float2 PixelizeGrid(float2 p, float divisor)
            {
                float ppu = max(_PixelsPerUnit, 1.0) / max(divisor, 1.0);
                return floor(p * ppu) / ppu;
            }

            // ==== ADR 0027 #7 — seabed absorption (per-channel Beer-Lambert on the TRANSMITTED bottom) ========
            // C#-twinned by WaterAbsorption (Sigma / Transmission / BandTransmission / Composite — change
            // one, change BOTH in the same PR). col.rgb ONLY: it never touches depth / clip() / _WaterLevel /
            // the height read / the sim (P1 integrity, rule 5), and it never touches the WATER's own colour —
            // the painted _DepthRamp keeps that authority (ADR 0027 finding 1).
            #define ABSORPTION_PATH 2.0   // light descends the column AND returns: the path is 2d, not d
                                          // (twin: WaterAbsorption.DownAndBack). Not a tunable — turbidity
                                          // is the dial (rule 6).
            #define ABSORPTION_EPS  1e-4  // below this TOTAL sigma the block is skipped: the exact
                                          // sigma = 0 passthrough (twin: WaterAbsorption.MinSigmaSum).

            // ---- THE WATER TYPE (ADR 0027 #7, gains 2; C# twin: WaterType) ---------------------------------
            // A region's water as data: what it carries when dry (stain, algae, silt) and the silt a wet spell
            // adds, folded by WaterSurface on its slow tick. Plain GLOBALS, never Properties and outside
            // UnityPerMaterial: only a surface with a type writes them into its own block, so the shared
            // Water.mat carries nothing one region could leak to another, and unset each reads 0, today's sea
            // bit for bit.
            //   _WaterTypeSigma  rgb = the type's own extinction (1/m), added to the mood's; a = stain + silt
            //   _WaterTypeBody   rgb = the body colour x its strength (linear, premultiplied); a = the strength
            //   _WaterTypeRect   the surface's world rect (min x, min y, max x, max y)
            //   _WaterTypeSeam   the band inside that rect over which the type fades to the default (m)
            //   _WaterPlume*     up to four creek and river mouths: (x, y, reach, feather) and their type
            float4 _WaterTypeSigma;
            float4 _WaterTypeBody;
            float4 _WaterTypeRect;
            float  _WaterTypeSeam;
            #define WATER_MAX_PLUMES        4      // twin: WaterType.MaxPlumes
            #define WATER_PLUME_MIN_FEATHER 1e-3   // twin: WaterType.MinFeatherMeters (a span guard, not a dial)
            float4 _WaterPlumeShape[WATER_MAX_PLUMES];
            float4 _WaterPlumeSigma[WATER_MAX_PLUMES];
            float4 _WaterPlumeBody[WATER_MAX_PLUMES];
            float  _WaterPlumeCount;
            // The type's sigma at THIS pixel, set once in frag() ahead of every AbsorptionSigma() reader (the
            // seabed, the crest glow and the caustic), so they see one water. Static: per invocation, 0 until set.
            static float3 hhWaterTypeSigma = float3(0.0, 0.0, 0.0);

            // THE ART GRID's screen gradients: d(world)/d(screen px) of the UNSNAPPED fragment, set once at the
            // top of frag. Once worldXY is snapped to the art cell its own ddx/ddy are 0 inside a cell and a whole
            // cell at its edges, so a texture read that picked its mip from them would jump a level at every art
            // pixel edge. The painted reads take these as explicit gradients instead. hhWorldDx and hhWorldDy are
            // declared once in the caustic include above, so its vein reads and the sea's share one pair.

            // sigma (1/m, per channel) = ONE mood-eased turbidity scalar x the fixed per-channel ratio.
            // Factoring it this way is what lets ADR 0017 ease turbidity per weather through a FLOAT in
            // WaterSurface.MoodFloatNames while the per-channel character stays authored art (rule 6).
            // + the region's water type (gains 2; twin: WaterAbsorption.Sigma with a type), 0 without one.
            float3 AbsorptionSigma()
            {
                return max(_Turbidity, 0.0) * max(_AbsorptionRatio.rgb, 0.0) + hhWaterTypeSigma;
            }

            // T = exp(-sigma * 2d): monotone DECREASING in depth on every channel, 1 at the waterline
            // (zero water = you see the ground, which is what §17.1 was faking), and -> 0 with depth in the
            // per-channel order sigma dictates (red first at the default ratio, so the depth-colour shift
            // comes free). `depth` is READ-ONLY here.
            float3 AbsorptionTransmission(float3 sigma, float depth)
            {
                return exp(-sigma * (ABSORPTION_PATH * max(depth, 0.0)));
            }

            // Posterize transmission into N discrete steps (the shader's existing _DepthBands/_SpecBands
            // idiom), DEFAULT ON — the ADR's "every layer carries its own quantization control", which
            // matters here precisely because _DepthBands is 0 so the base ramp contributes no pixel
            // character of its own. Quantizing T (not depth) makes the steps crowd where the bottom is
            // actually fading. bands < 1 = smooth.
            float3 AbsorptionBand(float3 t, float bands)
            {
                if (bands < 1.0) return t;
                return floor(saturate(t) * bands + 0.5) / bands;
            }

            // The bed's weight in the composite (twin: WaterAbsorption.FloorFadeWeight). Off, each channel's own
            // banded transmission, exactly as before. On, the least of the three: already one of the column's flat
            // steps, never more of the bed in any channel than before, and one value for all three, so the bed dims
            // toward the water's colour without a hue split; the per-channel order is kept as a tint of that share.
            float3 FloorFadeWeight(float3 bandedT)
            {
                float3 t = saturate(bandedT);
                if (_FloorFadeOneTone < 0.5) return t;
                float one = min(t.r, min(t.g, t.b));
                return lerp(float3(one, one, one), t, saturate(_FloorFadeTint));
            }

            // The seam (twin: WaterType.SeamWeight): 1 inside the surface, easing to 0 over _WaterTypeSeam
            // metres at its edges, so two regions' water meets without a step. 1 everywhere at a seam of 0.
            float WaterTypeSeamWeight(float2 p)
            {
                if (!(_WaterTypeSeam > 0.0)) return 1.0;
                float d = min(min(p.x - _WaterTypeRect.x, _WaterTypeRect.z - p.x),
                              min(p.y - _WaterTypeRect.y, _WaterTypeRect.w - p.y));
                return smoothstep(0.0, _WaterTypeSeam, d);
            }

            // A plume's weight (twin: WaterType.PlumeWeight): 1 from the mouth out to its reach less its
            // feather, easing to 0 at the reach. shape = (mouth x, mouth y, reach, feather).
            float WaterPlumeWeight(float2 p, float4 shape)
            {
                float reach = shape.z;
                if (!(reach > 0.0)) return 0.0;
                float inner = max(reach - max(shape.w, WATER_PLUME_MIN_FEATHER), 0.0);
                return 1.0 - smoothstep(inner, reach, distance(p, shape.xy));
            }

            // The type at a pixel (twin: WaterType.At): the region's, each live plume lerped in by its weight,
            // the whole faded by the seam. Unset globals read zeros: today's sea.
            void WaterTypeAt(float2 p, out float4 sigma, out float4 body)
            {
                sigma = _WaterTypeSigma;
                body  = _WaterTypeBody;
                [unroll] for (int i = 0; i < WATER_MAX_PLUMES; i++)
                {
                    if ((float)i < _WaterPlumeCount)
                    {
                        float w = WaterPlumeWeight(p, _WaterPlumeShape[i]);
                        sigma = lerp(sigma, _WaterPlumeSigma[i], w);
                        body  = lerp(body,  _WaterPlumeBody[i],  w);
                    }
                }
                float s = WaterTypeSeamWeight(p);
                sigma *= s;
                body  *= s;
            }

            // How far the body moves toward the type's colour (twin: WaterType.BodyWeight): the strength x the
            // in-scatter over the down-and-back path, the scatter posterized by _AbsorptionBands like the
            // transmission it shares a column with.
            float WaterBodyWeight(float inscatterSigma, float strength, float depth)
            {
                float scatter = 1.0 - exp(-max(inscatterSigma, 0.0) * (ABSORPTION_PATH * max(depth, 0.0)));
                return saturate(strength) * AbsorptionBand(scatter.xxx, _AbsorptionBands).x;
            }

            // ==== ADR 0027 #4 + #9 — band scaling with sea state + dispersion-derived speeds ==================
            // C#-twinned by WaterDispersion (BandFrequencyFactor / DeepPhaseSpeed / PhaseSpeed / BandSpeed /
            // SwellPhaseRate / ShoalShift — change one, change BOTH in the same PR). Everything here drives
            // the VISUAL noise octaves only — never depth/clip()/_WaterLevel/the height read/_WaveFieldParams/
            // anything the hulls ride (P1 integrity, rule 5; the promotion into the field is P2, gated on an
            // ADR 0018 amendment).
            #define WATER_GRAVITY 9.81   // standard gravity (m/s^2) — the dispersion relation's ONE physical
                                         // constant (twin: WaterDispersion.Gravity). Not a tunable: feel
                                         // lives in _DispersionScale + the per-band multipliers (rule 6).

            // #4 — a band's EFFECTIVE spatial frequency: its authored scale over (1 + response * chop), so
            // its wavelength grows linearly in the already-pushed sea state (_Chop is sim-pushed — read
            // here, never authored in a material, §12.1). Response 0 divides by EXACTLY 1.0 — today's
            // fixed wavelengths bit-for-bit (the passthrough contract).
            float BandFreq(float scale)
            {
                return scale / (1.0 + max(_BandScaleResponse, 0.0) * saturate(_Chop));
            }

            // #9 — deep-water phase speed c = sqrt(g * lambda / 2pi) (m/s).
            float DispersionDeepSpeed(float lambda)
            {
                float l = max(lambda, 1e-3);
                return sqrt(WATER_GRAVITY * l / 6.2831853);
            }

            // #9 — the finite-depth dispersion relation c = sqrt(g*lambda/2pi * tanh(2pi*d/lambda)): the
            // deep-water form when d >> lambda, sqrt(g*d) as d -> 0, ONE continuous formula (deep and
            // shallow agree at the transition by construction — no branch seam).
            float DispersionPhaseSpeed(float lambda, float depth)
            {
                float l = max(lambda, 1e-3);
                float k = 6.2831853 / l;
                return DispersionDeepSpeed(l) * sqrt(saturate(tanh(k * max(depth, 0.0))));
            }

            // #9 — a world-speed band's scroll rate: the legacy hand-set speed blended toward
            // bandMult * c_deep(lambda) by the master. _DispersionScale = 0 returns the legacy speed
            // EXACTLY (the lerp's 0 endpoint — the passthrough contract). The temporal rate is
            // depth-UNIFORM by design: a per-pixel rate on an absolute-world-coordinate band accumulates
            // UNBOUNDED domain shear (pattern offset between two depths differs by dc*t — on the legacy
            // swell band ~26x the base wavenumber of spurious frequency after 600 s at a typical shoal;
            // the arithmetic is in the twin's doc). The shallow physics enters via the bounded STATIC
            // DispersionShoalShift below instead.
            float DispersionBandSpeed(float legacySpeed, float bandMult, float lambda)
            {
                float target = max(bandMult, 0.0) * DispersionDeepSpeed(lambda);
                return lerp(legacySpeed, target, saturate(_DispersionScale));
            }

            // #9 (shallow) — the bounded, STATIC along-travel drift (m) that bunches a band's wavefronts
            // over a shoal: saturate(master) * bunch * lambda * (1 - c(lambda, d)/c_deep). Where its
            // along-travel gradient compresses the domain by a factor m, the band's local wavelength AND
            // its apparent phase speed both drop by m — waves genuinely slow and bunch approaching shore,
            // off the SAME read-only depth every other layer consumes, with zero time-accumulating
            // artefacts. 0 in deep water; bounded by bunch*lambda at the wet edge; 0 at master 0.
            float DispersionShoalShift(float lambda, float depth)
            {
                float l = max(lambda, 1e-3);
                float slow = 1.0 - DispersionPhaseSpeed(l, depth) / DispersionDeepSpeed(l);
                return saturate(_DispersionScale) * max(_DispersionShoalBunch, 0.0) * l * saturate(slow);
            }

            // ---- world-locked ordered dither (the rigs' own 4x4 Bayer; ADR 0023 §(3) style law) -------------
            // Thresholds are (v + 0.5)/16 exactly as the boat rigs and the facet pass hold them, indexed by
            // the PPU-quantised WORLD cell — world-derived dither cannot crawl under camera translation
            // (the ADR 0022 facet discipline; zero crawl by construction). Used ONLY inside a window around
            // a band/threshold EDGE: full-range Bayer dissolves the quantised bands back into a smooth
            // gradient and the surface reads as airbrushed 3D, not this game (spike run-1, measured).
            static const float BAYER4[4][4] =
            {
                {  0.5/16.0,  8.5/16.0,  2.5/16.0, 10.5/16.0 },
                { 12.5/16.0,  4.5/16.0, 14.5/16.0,  6.5/16.0 },
                {  3.5/16.0, 11.5/16.0,  1.5/16.0,  9.5/16.0 },
                { 15.5/16.0,  7.5/16.0, 13.5/16.0,  5.5/16.0 },
            };
            float BayerWorld(float2 worldXY)
            {
                int2 cell = int2(floor(worldXY * max(_PixelsPerUnit, 1.0)));
                return BAYER4[cell.x & 3][cell.y & 3];   // int & wraps negatives (two's complement)
            }

            // ==== ENVELOPE SALIENCE (ADR 0023 §(4) + §"Whitecap salience retune" — phase 2 step 2) ==========
            // The C# twin is HiddenHarbours.Art.WhitecapSalienceMath — LINE-FOR-LINE; change one, change both
            // in the same commit (the WaveMath twin discipline). WhitecapSalienceMathTests pins the twin to
            // the spike-tuned defaults and to the reference sea's 100%-envelope event (t = 1513.5 s).

            // The SOLID-CORE gate: 0 below the envelope threshold (ordinary chop earns NO solid core), a
            // Bayer-dithered fringe across `ditherBand` just above it (dither at the EDGE only — the style
            // law), hard 1 past `solidMargin` (near-envelope crests wear the solid foam core). The caller
            // feeds `crestFactor` = the field's sharpened height/envelope (WaveFieldSample's crestF), so the
            // gate is envelope-relative by construction — a bigger SEA does not fake a bigger WAVE.
            float CapEnvelopeGate(float crestFactor, float threshold, float solidMargin,
                                  float ditherBand, float bayer)
            {
                float sig = crestFactor - threshold;
                if (sig <= 0.0) return 0.0;
                if (sig >= solidMargin) return 1.0;
                return (sig / max(ditherBand, 1e-4)) > bayer ? 1.0 : 0.0;
            }

            // Posterize a 0..1 value into `bandCount` SOLID steps, Bayer-dithering ONLY inside `ditherWin`
            // (a 0..1 fraction of a band) around each rounding boundary — outside the window the step is
            // hard (solid bands, dithered edges; the spike's exact formula). v = 1 lands the TOP band on
            // every dither cell, so only a near-envelope crest can reach the top shade.
            float BandValue01(float v01, float bandCount, float ditherWin, float bayer)
            {
                float bands = max(bandCount, 2.0);
                float x = saturate(v01) * (bands - 1.0);
                float fb = floor(x);
                float win = clamp(ditherWin, 1e-3, 1.0);
                float e = saturate(((x - fb) - (0.5 - 0.5 * win)) / win);
                return (fb + (e > bayer ? 1.0 : 0.0)) / (bands - 1.0);
            }

            // Twin: WaterAbsorption.DepthBandNeighbour. Return the other ramp stop and its RGB weight.
            // Count the 4x4 thresholds strictly below BandValue01's edge fraction. Pull each stop toward
            // the same coverage-weighted mean, preserving the tile's mean at constant depth and the solid bands.
            float2 DepthBandNeighbour(float depth01, float chosen, float bands, float window, float seaReach, float pondStrength, float creekStrength)
            {
                float strength = seaReach > 0.0 ? creekStrength : pondStrength;
                if (strength <= 0.0 || bands < 1.0 || window <= 0.0) return float2(chosen, 0.0);
                float x = saturate(depth01) * bands;
                float lo = floor(x);
                float win = clamp(window, 1e-3, 1.0);
                float e = saturate(((x - lo) - (0.5 - 0.5 * win)) / win);
                float upper = ceil(e * 16.0 - 0.5) / 16.0;
                if (upper <= 0.0 || upper >= 1.0) return float2(chosen, 0.0);
                bool high = chosen * bands > lo + 0.5;
                return float2((lo + (high ? 0.0 : 1.0)) / bands, (high ? 1.0 - upper : upper) * saturate(strength));
            }

            // THE SHORE FOAM'S HARD TONES (owner ruling 2026-11-26, "no mixels"; the dithered tones read as
            // confetti): a 0..1 coverage, relative to its own ceiling, to at most two flat tones by threshold.
            // No dither of any kind: neighbouring art cells on one stroke land on the same tone, so the stroke
            // stays continuous. _ShoreFoamTones 0 returns the coverage unchanged.
            float ShoreToneHard(float v01)
            {
                if (_ShoreFoamTones < 0.5) return v01;
                if (v01 >= _ShoreFoamCut) return 1.0;
                return (_ShoreFoamTones >= 1.5 && v01 >= _ShoreFoamEdgeCut) ? saturate(_ShoreFoamEdgeTone) : 0.0;
            }

            // THE DRAIN'S TAIL (owner, 11-28): with the drain on, a surf layer in the wash does not cut to bare under
            // the shore foam's edge cut; it steps on down the drain's own ladder (the edge tone scaled by the drain
            // tones, at the edge cut scaled by the drain cuts), so the bright sheet drains like the foam it leaves.
            // _WashLeftFoamDrainTones 0 = ShoreToneHard, bit for bit. Twin: WaterSurface.ShoreToneDrain01.
            float ShoreToneDrain(float v01)
            {
                float h = ShoreToneHard(v01);
                if (_WashLeftFoamDrainTones < 0.5 || _ShoreFoamTones < 1.5 || h > 0.0 || v01 <= 1e-4) return h;
                float cx = max(_WashLeftFoamDrainCuts.x, 1e-4);
                float lx = max(_WashLeftFoamDrainLevels.x, 1e-4);
                if (_WashLeftFoamDrainTones >= 1.5 && v01 >= _ShoreFoamEdgeCut * _WashLeftFoamDrainCuts.y / cx)
                    return saturate(_ShoreFoamEdgeTone * _WashLeftFoamDrainLevels.y / lx);
                if (_WashLeftFoamDrainTones >= 2.5 && v01 >= _ShoreFoamEdgeCut * _WashLeftFoamDrainCuts.z / cx)
                    return saturate(_ShoreFoamEdgeTone * _WashLeftFoamDrainLevels.z / lx);
                return 0.0;
            }

            // A surf layer's weight inside the wash, in the shore's flat tones: read against the ceiling it ramps
            // toward (readCeil) and laid back at the ceiling it is drawn to (drawCeil, a stepped value), so the
            // result is one of a few flat levels and never a ramp. Returns v unchanged while _WashSurfTones or
            // _ShoreFoamTones is off.
            float WashSurfTone(float v, float readCeil, float drawCeil)
            {
                if (_WashSurfTones < 0.5 || _ShoreFoamTones < 0.5 || readCeil <= 1e-4) return v;
                return ShoreToneDrain(saturate(v / readCeil)) * drawCeil;
            }

            // THE SEE-THROUGH SHEETS ON THE ART GRID (the wet film and the foam left on the sand): a 0..1 cover
            // to ONE flat translucent tone by a hard threshold, so the ground still shows through. No dither.
            float ShoreSheetFlat(float v01)
            {
                return (v01 >= _ShoreWetFilmCut) ? saturate(_ShoreWetFilmTone) : 0.0;
            }

            // THE LEFT FOAM'S DRAIN LADDER: its 0..1 cover to a fraction of its top tone, stepping down through
            // _WashLeftFoamDrainTones flat tones at _WashLeftFoamDrainCuts. _WashLeftFoamBreakup scales the cover by
            // the churn (1 + b(2c - 1)) first, so each cell crosses a cut at its own moment and no step is band-wide.
            // No dither, no ramp. Twin: WaterSurface.LeftFoamDrainStep01.
            float LeftFoamDrainStep(float v01, float churn01)
            {
                float vb = v01 * max(1.0 + _WashLeftFoamBreakup * (2.0 * churn01 - 1.0), 0.0);
                if (vb <= 1e-4) return 0.0;
                if (vb >= _WashLeftFoamDrainCuts.x) return saturate(_WashLeftFoamDrainLevels.x);
                if (_WashLeftFoamDrainTones >= 1.5 && vb >= _WashLeftFoamDrainCuts.y) return saturate(_WashLeftFoamDrainLevels.y);
                if (_WashLeftFoamDrainTones >= 2.5 && vb >= _WashLeftFoamDrainCuts.z) return saturate(_WashLeftFoamDrainLevels.z);
                return 0.0;
            }

            // The foam a wave left on the sand, ageS since its crest passed: the churn against a threshold lifted by
            // how fresh it is, times its fade (exp(-age/_WashLeftFoamSeconds)), the presence scale and the lee fade,
            // then on the art grid one flat tone (drain off) or the drain's ladder under leftTopA. Twins:
            // WaterSurface.LeftFoamFade01 / LeftFoamToned01.
            float LeftFoamToned(float ageS, float churn, float presence, float leeFade, float leftCeil, float leftTopA)
            {
                float leftFade = exp(-max(ageS, 0.0) / max(_WashLeftFoamSeconds, 1e-3));
                float leftThr = saturate(_SurfThreshold);
                float leftSoft = max(_SurfThresholdSoft, 1e-3);
                float a = smoothstep(leftThr - leftSoft, leftThr + leftSoft, saturate(churn + leftFade * 0.75))
                        * leftFade * presence * min(saturate(_WashLeftFoamOpacity), saturate(_WashMaxCover));
                a *= leeFade;                               // fades into a lee with the run-up that left it
                if (_ShoreFoamTones >= 0.5 && leftCeil > 1e-4)
                    a = (_WashLeftFoamDrainTones < 0.5) ? ShoreSheetFlat(a / leftCeil) * leftCeil
                                                        : LeftFoamDrainStep(a / leftCeil, churn) * leftTopA;
                return a;
            }

            // THE CLOUD REFLECTION'S FLAT TONES (twin: WaterReflection.CloudToneFlat): a 0..1 cover rounded to one of
            // _CloudTones flat tones above clear by hard thresholds. No dither. 0 tones returns the cover unchanged.
            float CloudToneFlat(float v01)
            {
                float n = floor(_CloudTones + 0.5);
                if (n < 1.0) return v01;
                return floor(saturate(v01) * n + 0.5) / n;
            }

            // THE DRIFT LINES' FLAT TONES (twin: WaterDriftLines.LaneTone): a 0..1 lane to a full core and, at 2 tones,
            // one softer edge tone, by hard thresholds. No dither. 0 tones returns the lane unchanged.
            float DriftLaneTone(float v01)
            {
                if (_DriftLineTones < 0.5) return v01;
                if (v01 >= _DriftLineCut) return 1.0;
                return (_DriftLineTones >= 1.5 && v01 >= _DriftLineEdgeCut) ? saturate(_DriftLineEdgeTone) : 0.0;
            }

            // The wet film's thinning (1 = the whole water past the film): the water past the film stays whole.
            float ShoreWetFilmFlat(float film01)
            {
                if (film01 >= 0.999) return 1.0;
                return ShoreSheetFlat(film01);
            }

            // ---- cheap value noise (hash-lattice, smooth interpolation). Deterministic, no textures. ----
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            // 2-vector hash (different lattice constants from Hash21 so the untile/swell offsets don't
            // correlate with the surface noise). Defined up here with the other hash helpers because the
            // swell/foam evolving-field code below CALLS it — HLSL/D3D needs definition before use.
            float2 Hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);   // smoothstep weights
                float a = Hash21(i + float2(0, 0));
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // ---- the FOAM lattice: a hash with no short period ----------------------------------------------
            // Hash21 above scales the lattice cell by (123.34, 345.45) and keeps the fraction. On whole cells
            // that fraction steps by 17/50 along x and 9/20 along y, so Hash21 REPEATS every 50 cells in x and
            // every 20 cells in y. The whitecap field compresses its cross-wind axis by _FoamStreakStretch, so
            // one cluster of crests came back every 20 / (cells per metre x stretch) metres across the wind:
            // 1.7 m measured on a 1:1 plate, a dozen times inside one screen. In 32-bit floats the same hash
            // also loses values as the cell index grows (drift x time), down to a few hundred levels.
            // Hash21 is arithmetic shared with the hull caustic pattern and is left exactly as it is. The foam
            // fields read THIS lattice instead: three fracs and a dot, a pure function of the cell, no texture,
            // no time, no state, and no period short of the float mantissa.
            float FoamHash21(float2 p)
            {
                float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            // ValueNoise on the foam lattice: the same cell corners and the same smoothstep weights.
            float FoamValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = FoamHash21(i + float2(0, 0));
                float b = FoamHash21(i + float2(1, 0));
                float c = FoamHash21(i + float2(0, 1));
                float d = FoamHash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // ---- WIND-DRIVEN chop octave (a SEPARATE scroll from the tidal current) -------------------------
            // A 2-octave value-noise field scrolled along the WIND direction (normalize(_WindDir.xy)) at its
            // OWN rate (_WindChopSpeed) and scale (_WindChopScale) — NOT along _FlowDir. This is what lets the
            // surface follow the wind (which the sim varies over time) instead of marching down the fixed
            // current axis. Pixelized like every other octave so it reads as pixel art. Returns 0..1.
            // ADR 0027 #4 + #9: the band's frequency scales with sea state (BandFreq) and its speed derives
            // from its wavelength (lambda = 1/scale_eff — the noise cell size in metres) through the
            // dispersion blend; the bounded static shoal drift bunches + slows it over the shallows
            // (shoalDepth = the STILL unwarped depth the caller reads once, guarded — 1e5 = deep = no-op).
            // At the shipped defaults every term is bit-exact passthrough (response 0 divides by exactly
            // 1.0; the dispersion lerp's 0 endpoint; a zero shift adds exactly 0).
            float WindChop(float2 worldXY, float t, float shoalDepth)
            {
                float2 dir = normalize(_WindDir.xy + float2(0, 1e-4));   // +Y fallback on a zero wind dir
                float scaleEff = BandFreq(_WindChopScale);
                float lambda = 1.0 / max(scaleEff, 1e-4);
                float speed = DispersionBandSpeed(_WindChopSpeed, _DispersionChopMult, lambda);
                float2 scroll = dir * (speed * t + DispersionShoalShift(lambda, shoalDepth));
                float2 p1 = Pixelize((worldXY + scroll) * scaleEff);
                float2 p2 = Pixelize((worldXY + scroll * 1.7) * scaleEff * 2.3);
                return ValueNoise(p1) * 0.6 + ValueNoise(p2) * 0.4;
            }

            // ==== ADR 0027 #10 — the CAPILLARY RIPPLE band ====================================================
            // C#-twinned by WaterRipple (WindGate01 / WindwardGate01 / FramingFade01 / Band01 / Amplitude01 /
            // SignedAdd — change one, change BOTH in the same PR). TIER A PERMANENTLY: col.rgb only, never
            // depth/clip()/_WaterLevel/the height read/_WaveFieldParams/the sim (P1 integrity, rule 5). A
            // ripple is surface TEXTURE, not a force — it must never enter the field the hulls ride.
            #define RIPPLE_SLOPE_NORM 2.0     // physical along-wind slope -> a legible 0..1 face signal. The
                                              // SAME 2.0 the swell FACE SHADING uses on the SAME slope, so the
                                              // ripples sit on the face the shading draws (twin:
                                              // WaterRipple.SlopeNormalize). Not a tunable — the dial is
                                              // _RippleWindwardGate (rule 6).
            #define RIPPLE_ADD_CEIL   0.10    // brightness-swing ceiling, below the swell-read band's 0.25 and
                                              // the face shading's 0.15: this is the finest layer on the sea
                                              // and the one most able to turn into glare (twin: AddCeiling).
            #define RIPPLE_WANDER_FREQ   0.35 // the wander field's frequency as a fraction of the ripple's own
                                              // (1/lambda), so one wander cell spans ~3 ripple wavelengths —
                                              // the SwellField "not ruler-straight" idiom at this band's scale.
            #define RIPPLE_WANDER_DRIFT  0.05 // how fast that wander crawls (very slow: the crests wobble, the
                                              // pattern does not boil).
            #define RIPPLE_WANDER_RAD    2.5  // how far it may push the phase (radians) — under a half cycle, so
                                              // the wavefronts stay recognisably wavefronts.

            // (1) THE WIND GATE — 0 at/below the onset, 1 at/above full. Monotone and SATURATING: a gale gets no
            // more ripple than a blow, because by then the whitecaps own the surface. _Roughness is sim-pushed
            // (read here, never authored in a material, §12.1); at 0 this is EXACTLY 0 — glass stays glass.
            float RippleWindGate()
            {
                float lo = saturate(_RippleWindOnset);
                float hi = max(_RippleWindFull, lo + 1e-3);   // never a degenerate smoothstep interval
                return smoothstep(lo, hi, saturate(_Roughness));
            }

            // (2) THE WINDWARD-FACE GATE. slopeAlongWind = dot(waveSlope, windDir) off the SHARED wave field:
            // POSITIVE where the surface climbs as you travel downwind (the windward face of the wave ahead),
            // negative in the lee behind a crest — which is exactly where real wind ripples are and are not.
            // No new uniform: the slope is already sampled by WaveFieldSample for the face shading.
            // _RippleWindwardGate = 0 returns EXACTLY 1 (ripples everywhere); the lee floor keeps a sheltered
            // lee sheltered rather than glass.
            // ⚠️ A dead field publishes zero slope, which would read as "not a windward face" and erase the
            // band — the caller therefore skips this gate entirely when the trains are not live.
            float RippleWindwardGate(float slopeAlongWind)
            {
                float steep = saturate(slopeAlongWind * RIPPLE_SLOPE_NORM);
                return lerp(1.0, max(steep, saturate(_RippleLeeFloor)), saturate(_RippleWindwardGate));
            }

            // (3) THE FRAMING FADE — the anti-DENSITY guard.
            //
            // ⚠️ ADR 0027 asked for a per-DISCRETE-ZOOM-TIER amplitude fade here, on the premise that "at a
            // wider zoom tier a ripple falls below one pixel". THAT FADE DOES NOT EXIST AND MUST NOT BE BUILT.
            // PixelPerfectCamera.assetsPPU is LOCKED at 32 and CameraFollow frames a tier by changing the
            // REFERENCE RESOLUTION, never world-metres-per-pixel — so one pixel is 1/32 m at every framing the
            // game has and a 0.12 m ripple is 3.8 px from the 5.625 m live-haul framing to the 90 m Coastal
            // Packet. It never goes sub-pixel (pinned by RipplePixelFootprintTests; the ADR's #10 amendment
            // carries the ruling).
            //
            // What DOES vary is the CYCLE COUNT: the widest framing shows 33.75 m of sea against the tightest's
            // 5.625 m, so ~6x more ripple cycles at the same pixel size — texture on the swell up close, a dense
            // field competing with the swell bands wide open. Hence a fade over how much sea is on screen.
            //
            // _SeaFramingHeight <= 0 means the global was never published (a bare material, an art scene with no
            // WaterSurface, an inspector preview) => NO fade. Treating unset as "infinitely wide" would render
            // the band blank exactly where someone is trying to look at it.
            float RippleFramingFade()
            {
                if (_SeaFramingHeight <= 0.0) return 1.0;
                float lo = max(_RippleFadeNear, 0.0);
                float hi = max(_RippleFadeFar, lo + 1e-3);
                return lerp(1.0, saturate(_RippleFadeFloor), smoothstep(lo, hi, _SeaFramingHeight));
            }

            // THE BAND ITSELF — fine wavefronts running downwind, broken by a slow pixelized wander so they are
            // not a ruled grating (the SwellField idiom at this band's scale). Returns 0..1.
            //
            // THE CRAWL LAW: the sample position is snapped on the WORLD PPU grid FIRST (Pixelize, then scale),
            // so a ripple cell belongs to a place on the water and stays there while the camera pans — the
            // world-derived discipline the Bayer dither and the ADR 0022 facet pass hold. Never screen space.
            //
            // Speed rides the #9 dispersion blend like every other band, so dialling _DispersionScale up does
            // not leave the ripple as the one band ignoring the relation. At _DispersionScale = 0
            // DispersionBandSpeed returns _RippleSpeed bit-exactly — the PASSTHROUGH contract. The shipped
            // materials carry 0.5, so the live ripple speed is NOT _RippleSpeed.
            // Broken-ripple shaping constants (twin: WaterRipple.Break*). The phases keep the three trains from
            // starting in step at the origin; LO/HI ease a noise's 0..1 into a weight; FLOOR keeps a little of the
            // wind's own train everywhere so the ripples still say where the wind blows; DASH is the cut noise's
            // cell in radians of the ripple (about two wavelengths a dash); the seeds pick independent noise.
            #define RIPPLE_BREAK_PHASE_A 2.1
            #define RIPPLE_BREAK_PHASE_B 4.4
            #define RIPPLE_BREAK_LO      0.35
            #define RIPPLE_BREAK_HI      0.65
            #define RIPPLE_BREAK_FLOOR   0.25
            #define RIPPLE_BREAK_DASH    12.0
            #define RIPPLE_BREAK_FLIP_LO 0.47
            #define RIPPLE_BREAK_FLIP_HI 0.53
            #define RIPPLE_BREAK_SEED_A  float2(11.3, 4.7)
            #define RIPPLE_BREAK_SEED_B  float2(53.9, 27.1)
            #define RIPPLE_BREAK_SEED_C  float2(7.1, 91.3)
            float RippleField(float2 worldXY, float t, float2 windN)
            {
                float lambda = max(_RippleWavelength, 0.01);
                float k = 6.2831853 / lambda;
                float speed = DispersionBandSpeed(_RippleSpeed, _DispersionRippleMult, lambda);
                float2 p = Pixelize(worldXY);
                // Warp the trains together before mixing so they bend rather than crosshatch.
                float wander = (ValueNoise(p * (RIPPLE_WANDER_FREQ * _SurfaceBreak.y / lambda)
                                         + t * RIPPLE_WANDER_DRIFT) - 0.5) * _SurfaceBreak.z;
                float phase = (dot(p, windN) - speed * t) * k + wander * RIPPLE_WANDER_RAD;
                float s0 = sin(phase);
                // BROKEN RIPPLES (_RippleBreak; twin: WaterRipple.BrokenField): one wavelength in one direction
                // over the whole sea measured as a period of about 18 px inside every patch. Two more trains,
                // turned +-z radians off the wind and stretched / shortened by w, each take over where its own
                // slow noise says so (cells of y metres), so spacing and direction change from place to place,
                // and where they overlap they beat into dashes; a third noise staggers the crests along their length.
                // Every train is a plain plane wave, so nothing scales with the distance from the origin.
                // Share 0 returns the single train, bit-exact.
                [branch] if (_RippleBreak.x > 0.0)
                {
                    float cell = max(_RippleBreak.y, 1e-3);
                    float a = _RippleBreak.z;
                    float2 dirA = float2(windN.x * cos(a) - windN.y * sin(a), windN.x * sin(a) + windN.y * cos(a));
                    float2 dirB = float2(windN.x * cos(a) + windN.y * sin(a), -windN.x * sin(a) + windN.y * cos(a));
                    float kA = k / (1.0 + _RippleBreak.w);
                    float kB = k / max(1.0 - _RippleBreak.w, 0.2);
                    float sA = sin((dot(p, dirA) - speed * t) * kA + wander * RIPPLE_WANDER_RAD + RIPPLE_BREAK_PHASE_A);
                    float sB = sin((dot(p, dirB) - speed * t) * kB + wander * RIPPLE_WANDER_RAD + RIPPLE_BREAK_PHASE_B);
                    float2 q = p / cell;
                    float wA = smoothstep(RIPPLE_BREAK_LO, RIPPLE_BREAK_HI, FoamValueNoise(q + RIPPLE_BREAK_SEED_A));
                    float wB = smoothstep(RIPPLE_BREAK_LO, RIPPLE_BREAK_HI, FoamValueNoise(q + RIPPLE_BREAK_SEED_B));
                    float w0 = max(1.0 - max(wA, wB), RIPPLE_BREAK_FLOOR);
                    // mixed at constant power, not averaged: an average of trains that cancel sits on the
                    // band's mid tone over whole patches, which the posterized band draws as flat blocks
                    float mixS = clamp((w0 * s0 + wA * sA + wB * sB) * rsqrt(w0 * w0 + wA * wA + wB * wB), -1.0, 1.0);
                    // the crests are broken by a half-wave STAGGER where the third noise crosses its middle:
                    // a few pixels of seam between offset dashes, never a cut down to a flat patch
                    float flip = 1.0 - 2.0 * smoothstep(RIPPLE_BREAK_FLIP_LO, RIPPLE_BREAK_FLIP_HI,
                                           FoamValueNoise(p * (k / RIPPLE_BREAK_DASH) + RIPPLE_BREAK_SEED_C));
                    s0 = lerp(s0, mixS * flip, saturate(_RippleBreak.x));
                }
                return s0 * 0.5 + 0.5;
            }

            // THE PATCHES — cat's paws, not a grating. Two octaves of the foam lattice's noise (no short period),
            // on the world grid, carried downwind at the ripple's own speed so a patch travels with the wind.
            // Below _RipplePatch.z the water is quiet; the edge eases over +-w. Returns 1 at share 0 (the caller
            // skips the read then, so the even band is bit-exact). Twin: WaterRipple.PatchMask01 / PatchNoise01.
            #define RIPPLE_PATCH_MAIN    0.65 // the broad octave's weight (the fine one carries the rest): the
                                              // fine octave ragged-edges a patch (twin: PatchMainWeight).
            #define RIPPLE_PATCH_OCTAVE  2.3  // the fine octave's frequency over the broad one's (twin: PatchOctave).
            float RipplePatchMask(float2 worldXY, float t, float2 windN)
            {
                float f = max(_RipplePatch.y, 1e-4);
                float2 q = Pixelize(worldXY) * f - windN * (_RippleSpeed * t * f);
                float n = RIPPLE_PATCH_MAIN * FoamValueNoise(q)
                        + (1.0 - RIPPLE_PATCH_MAIN) * FoamValueNoise(q * RIPPLE_PATCH_OCTAVE + 19.7);
                float w = max(_RipplePatch.w, 1e-3);
                return lerp(1.0, smoothstep(_RipplePatch.z - w, _RipplePatch.z + w, n), saturate(_RipplePatch.x));
            }

            // ---- FBM: fractal value-noise (low-frequency organic variance) ----------------------------------
            // A few octaves of ValueNoise (lacunarity ~2, gain ~0.5) summed to a normalized 0..1 field. Sampled
            // at a BIG scale (_FbmScale) and slowly drifted (_FbmDriftSpeed) it gives broad, slowly-moving
            // patches — used to (i) softly tint col.rgb and (ii) GATE the specular so sparkles cluster, both
            // of which break the single-direction "marching grid" read. Pixelized so it stays pixel-art.
            //
            // Octave count is a COMPILE-TIME CONSTANT (FBM_OCTAVES), NOT a runtime parameter: an [unroll] over a
            // loop whose bound is a runtime value fails to compile on some shader targets/variants (that broke
            // the painted-keyword variant => magenta). A literal trip count lets [unroll] resolve cleanly.
            #define FBM_OCTAVES 4
            float Fbm(float2 p)
            {
                float sum = 0.0;
                float amp = 0.5;
                float norm = 0.0;
                [unroll]
                for (int i = 0; i < FBM_OCTAVES; i++)
                {
                    sum  += ValueNoise(Pixelize(p)) * amp;
                    norm += amp;
                    p    *= 2.0;     // lacunarity
                    amp  *= 0.5;     // gain
                }
                return sum / max(norm, 1e-4);
            }

            // ---- EVOLVING (pseudo-3D) noise FIELD — the LIVING-FOAM keystone ---------------------------------
            // The old whitecaps/foam churn sampled ONE ValueNoise that only TRANSLATED (a fixed-shape stamp
            // sliding across the surface) — so it read as a REPEATING pattern whose blobs never changed shape.
            // This returns a field that EVOLVES IN PLACE: bright spots appear, grow, drift, shrink and vanish.
            //
            // Mechanism (cheapest that reads well): a pseudo-3D ValueNoise built by BLENDING TWO time-offset
            // ValueNoise samples of the SAME coord, where the MIX itself animates. As the mix sweeps 0->1 a
            // local maximum from sample-1 fades while a (differently placed) maximum from sample-2 rises — so the
            // field MORPHS rather than sliding. Two such "boil" pairs half a step out of phase (a smoothed
            // crossfade) keep the morph continuous and seamless (no popping when one pair re-randomizes). A slow
            // `drift` (passed in, = wind+current) is layered ON TOP so the evolving field STILL travels with the
            // weather — the owner keeps the wind-direction drift; the evolution is added, not a replacement.
            //
            // `evolveSpeed` sets how fast the field boils (morph rate); `worldXY*scale` is the blob size. Pure
            // value-noise + pixelize (pixel-art faithful, §3), no textures, a few noise taps. Returns ~0..1.
            // Drives ONLY col.rgb foam dressing — never depth/clip/_WaterLevel (P1 integrity, CLAUDE.md rule 5).
            float EvolvingField(float2 worldXY, float2 drift, float scale, float evolveSpeed, float t)
            {
                // the field coord: pixelized world position (with the slow weather drift) at the blob scale.
                float2 p = Pixelize((worldXY + drift) * max(scale, 1e-4));

                // a slow "boil" clock; z is the pseudo-third axis the lattice is offset along.
                float z = t * max(evolveSpeed, 0.0);
                float zi = floor(z);
                float zf = z - zi;                       // 0..1 within the current boil step

                // Two decorrelated lattice offsets per integer boil step (hash the step so each step's pair of
                // maxima sit in DIFFERENT places — that's what makes spots move/merge as the mix sweeps).
                float2 oA = Hash22(float2(zi,        37.2)) * 8.0;   // a few cells of lattice shift
                float2 oB = Hash22(float2(zi + 1.0,  37.2)) * 8.0;
                // crossfade the two samples by the smoothed sub-step phase: maxima from A fade as B's rise.
                float fade = zf * zf * (3.0 - 2.0 * zf);             // smoothstep(0,1,zf) — no popping at step edges
                float pair = lerp(FoamValueNoise(p + oA), FoamValueNoise(p + oB), fade);

                // A SECOND boil pair half a step out of phase, averaged in, so the morph never momentarily freezes
                // at a step boundary (when one pair's fade hits an endpoint the other is mid-sweep). Cheap continuity.
                float z2  = z + 0.5;
                float zi2 = floor(z2);
                float zf2 = z2 - zi2;
                float2 oC = Hash22(float2(zi2,       91.7)) * 8.0;
                float2 oD = Hash22(float2(zi2 + 1.0, 91.7)) * 8.0;
                float fade2 = zf2 * zf2 * (3.0 - 2.0 * zf2);
                float pair2 = lerp(FoamValueNoise(p + oC), FoamValueNoise(p + oD), fade2);

                // average the two out-of-phase pairs => a continuously MORPHING ~0..1 field (in-place evolution).
                return (pair + pair2) * 0.5;
            }

            // Fold the foam lattice at the shore churn's detail scale. Sample at art cell centres,
            // with no second snap. Offset the two reads by half a cycle as in EvolvingField.
            float WashDrainField(float2 worldXY, float seconds)
            {
                float2 detail = worldXY * max(_SurfNoiseScale, 1e-3) * max(_WashSurfDetail, 1.0);
                // Split the two reads across scales without shrinking the deposit rim. The finer
                // lattice crosses the bends in the first so a broad hollow can hold strips of foam.
                bool split = all(_WashDrainDetail.xyz > 0.0);
                if (split) detail = worldXY / max(_WashDrainDetail.z, 1e-3);
                float2 bend = float2(FoamValueNoise(detail), FoamValueNoise(float2(-detail.y, detail.x))) - 0.5;
                float2 p = worldXY / max(_WashDrainPatches.z, 1e-3) + bend * _WashDrainPatches.w;
                float2 q = float2(p.x + p.y, p.y - p.x);
                if (split)
                {
                    p = worldXY / max(_WashDrainDetail.x, 1e-3) + bend * _WashDrainPatches.w;
                    // Turn the fine grid halfway between the world axes and the diagonal. Bend it
                    // across the medium grid so the cuts do not line up into diamonds.
                    float2 axis = normalize(float2(1.0 + sqrt(2.0), 1.0));
                    float2 turned = float2(dot(worldXY, axis), dot(worldXY, float2(-axis.y, axis.x)));
                    q = turned / max(_WashDrainDetail.y, 1e-3) + float2(-bend.y, bend.x) * _WashDrainDetail.w;
                }
                float clockS = seconds * max(_SurfEvolveSpeed, 0.0);
                float k = floor(clockS);
                float a = lerp(FoamValueNoise(p + Hash22(float2(k, 37.2)) * 8.0),
                               FoamValueNoise(p + Hash22(float2(k + 1.0, 37.2)) * 8.0), smoothstep(0.0, 1.0, frac(clockS)));
                clockS += 0.5;
                k = floor(clockS);
                float b = lerp(FoamValueNoise(q + Hash22(float2(k, 91.7)) * 8.0),
                               FoamValueNoise(q + Hash22(float2(k + 1.0, 91.7)) * 8.0), smoothstep(0.0, 1.0, frac(clockS)));
                return (a + b) * 0.5;
            }

            // THE LEFT FOAM'S OWN CHURN (the beach audit of 12-17: a row of like-sized rounded bites along the foam
            // left on the sand, back at the same stage of every wave). The surf's churn there is one lattice octave
            // of ~1.1 m cells on the world axes, evened, so only its like-sized maxima crossed the drain's cuts. This
            // one is read _WashLeftFoamForm.y times finer on axes turned off the world's, plus a broad survival field
            // _WashLeftFoamForm.z metres across at strength .w (stretches that hold, stretches that drain), and both
            // are frozen at their crest's time (crestT = now less the foam's age): constant while that foam fades, so
            // it never moves, and a new field for every wave. Evened by _WashSurfEven like the surf's, the broad
            // field after it. ~0..1. Twin: WaterSurface.LeftFoamCrestSeconds (the clock), LeftFoamChurnMix01 (the mix).
            float LeftFoamCrestChurn(float2 worldXY, float crestT)
            {
                const float2 axisA = float2(0.8, 0.6);                  // ~37 degrees off the world's axes
                float2 turned = float2(dot(worldXY, axisA), dot(worldXY, float2(-axisA.y, axisA.x)));
                float fine = EvolvingField(turned, float2(0.0, 0.0),
                                           max(_SurfNoiseScale, 1e-3) * max(_WashLeftFoamForm.y, 1e-3), _SurfEvolveSpeed, crestT);
                // the broad field is read on the art cell's own centre (no pixelize: at metres a cell its snap would
                // be a quarter metre), cross-faded between two hashed lattice offsets by the same frozen clock
                float zb = crestT * max(_SurfEvolveSpeed, 0.0) + 7.31;
                float zbi = floor(zb);
                float zbf = zb - zbi;
                float2 pb = worldXY / max(_WashLeftFoamForm.z, 0.1);
                float broad = lerp(FoamValueNoise(pb + Hash22(float2(zbi, 53.1)) * 8.0),
                                   FoamValueNoise(pb + Hash22(float2(zbi + 1.0, 53.1)) * 8.0), zbf * zbf * (3.0 - 2.0 * zbf));
                float churn = lerp(fine, 0.5, saturate(_WashSurfEven)) + (broad - 0.5) * max(_WashLeftFoamForm.w, 0.0);
                // Keep the same cuts and lifetime for both crests. Twin: LeftFoamPatchChurn01.
                if (_WashDrainPatches.x > 0.0 && _WashDrainPatches.z > 0.0)
                {
                    float shift = (WashDrainField(worldXY, crestT) - 0.5) * _WashDrainPatches.x;
                    // Limit gains to the remaining headroom so an old patch still steps down.
                    churn = saturate(churn + shift - max(shift, 0.0) * churn);
                }
                return churn;
            }

            // Three-octave SYNCOPATED surface noise. Each octave has a DISTINCT (direction, rate) so the
            // surface stops reading as one marching grid (the owner's "marches one direction" complaint):
            //   A = the current swell along _FlowDir @ _Flow      (the original look, the base)
            //   B = the wind chop  along _WindDir  @ _WindChopSpeed (follows the sim wind, weighted _WindChop)
            //   C = a SLOW cross-swell on a perpendicular axis @ _CrossSwellSpeed, big _CrossSwellScale
            // Octaves B and C are folded in by per-octave weights (_Octave2Weight / _Octave3Weight) so the
            // owner can dial the syncopation. Still pure value-noise + pixelize — no textures, ~no extra cost.
            // shoalDepth: the STILL (unwarped) depth at this pixel, read ONCE by the fragment when the
            // dispersion shoal terms are dialed in (1e5 = deep = every shift is a no-op; ADR 0027 #9).
            float SurfaceNoise(float2 worldXY, float t, float shoalDepth)
            {
                // A — current swell along the tidal set (the existing octave; the foundation). Its scroll
                // rate is _Flow — the sim-pushed TIDAL CURRENT, not a wave phase speed — so #9 leaves it
                // alone; #4 still scales its spatial frequency with the sea state like every band.
                float2 flowDir = normalize(_FlowDir.xy + float2(1e-4, 0));
                float2 scrollA = flowDir * (_Flow * t);
                float2 pA1 = Pixelize((worldXY + scrollA) * BandFreq(_NoiseScale));
                float2 pA2 = Pixelize((worldXY - scrollA * 0.6) * BandFreq(_NoiseScale) * 2.0);
                float octaveA = ValueNoise(pA1) * 0.65 + ValueNoise(pA2) * 0.35;

                // B — wind chop along the wind direction at its own rate (raw 0..1 octave).
                float octaveB = WindChop(worldXY, t, shoalDepth);

                // C — slow cross-swell on a perpendicular axis: either the explicit _CrossSwellDir, or (when
                // that's near-zero) the perpendicular of the average of flow & wind, so it crosses the grain.
                // ADR 0027 #4 + #9: sea-state-scaled frequency, dispersion-derived speed, shoal drift —
                // the same law as the wind-chop band (bit-exact passthrough at the defaults).
                float2 avgDir = normalize(flowDir + normalize(_WindDir.xy + float2(0, 1e-4)) + float2(1e-4, 0));
                float2 autoCross = float2(-avgDir.y, avgDir.x);                  // rotate 90 deg
                float2 crossDir = (dot(_CrossSwellDir.xy, _CrossSwellDir.xy) > 1e-6)
                                    ? normalize(_CrossSwellDir.xy) : autoCross;
                float scaleEffC = BandFreq(_CrossSwellScale);
                float lambdaC = 1.0 / max(scaleEffC, 1e-4);
                float speedC = DispersionBandSpeed(_CrossSwellSpeed, _DispersionCrossMult, lambdaC);
                float2 scrollC = crossDir * (speedC * t + DispersionShoalShift(lambdaC, shoalDepth));
                float octaveC = ValueNoise(Pixelize((worldXY + scrollC) * scaleEffC));

                // Weighted blend, normalized so the result stays ~0..1 regardless of the syncopation weights.
                // Each octave has ONE clear effective weight (no double-counting): the wind chop's mix weight
                // is _WindChop * _Octave2Weight (the headline wind knob × the octave-2 fine-tune); the
                // cross-swell's is _Octave3Weight. _Octave2/3Weight both default to a modest mix so the
                // syncopation reads immediately but stays dial-able to 0 (back to the single-direction look).
                float wB = _WindChop * _Octave2Weight;
                float wC = _Octave3Weight;
                float total = 1.0 + wB + wC;
                return (octaveA + octaveB * wB + octaveC * wC) / total;
            }

            // Sample the seabed elevation (metres above datum) at a world position. With the baked height map
            // the depth gradient + foam band match TidalTerrain exactly; without it, the plane reads as uniform
            // deep water (a safe fallback before a region bakes its height). Defined HERE (above the swell/foam
            // direction helpers) because the shoreward-bias code below reads the height GRADIENT through it.
            float SeabedElevation(float2 worldXY)
            {
            #if defined(_USE_HEIGHTTEX)
                float2 uv = (worldXY - _HeightWorldMin.xy) / max(_HeightWorldSize.xy, float2(1e-3, 1e-3));
                float r = SAMPLE_TEXTURE2D_LOD(_HeightTex, sampler_HeightTex, uv, 0).r;   // level 0: no implicit mip off a snapped grid
                return lerp(_HeightMin, _HeightMax, r);
            #else
                return _HeightMin;   // no height map => everywhere deep (uniform tint, no false shoreline)
            #endif
            }

            // Twin: WaterAbsorption.CreekBanks. Probe a regular hexagon on the fixed bed. Two of
            // its three diameters must cross high ground at BOTH ends. A single beach slope or a
            // low bar cannot enclose the water this way. Keep clamped map edges out of the vote.
            bool CreekBanks(float2 p)
            {
            #if defined(_USE_HEIGHTTEX)
                float r = _CreekBankReach;
                float2 local = p - _HeightWorldMin.xy;
                if (r <= 0.0 || _CreekBankLevel <= 0.0 || any(min(local, _HeightWorldSize.xy - local) < r)) return false;
                float2 a = float2(r, 0.0);
                float2 b = float2(0.5, sqrt(3.0) * 0.5) * r;
                float2 c = float2(-b.x, b.y);
                bool x = min(SeabedElevation(p + a), SeabedElevation(p - a)) > _CreekBankLevel;
                bool y = min(SeabedElevation(p + b), SeabedElevation(p - b)) > _CreekBankLevel;
                bool z = min(SeabedElevation(p + c), SeabedElevation(p - c)) > _CreekBankLevel;
                return (x && y) || (x && z) || (y && z);
            #else
                return false;
            #endif
            }

            // The VERTEX-STAGE twin of SeabedElevation (ADR 0023): identical math, sampled with
            // SAMPLE_TEXTURE2D_LOD (level 0) because the vertex stage has no derivatives for the
            // implicit-LOD sampler and would not compile with it. _HeightTex is imported without
            // mips, so LOD 0 IS the texture and the two reads return byte-identical elevations —
            // the displaced surface's seam and the fragment's clip() read the SAME seabed by
            // construction (one height map; ADR 0009/0010/0014's P1 integrity rule).
            float SeabedElevationLod(float2 worldXY)
            {
            #if defined(_USE_HEIGHTTEX)
                float2 uv = (worldXY - _HeightWorldMin.xy) / max(_HeightWorldSize.xy, float2(1e-3, 1e-3));
                float r = SAMPLE_TEXTURE2D_LOD(_HeightTex, sampler_HeightTex, uv, 0).r;
                return lerp(_HeightMin, _HeightMax, r);
            #else
                return _HeightMin;   // no height map => everywhere deep (matches SeabedElevation)
            #endif
            }

            #if defined(HH_SHALLOWS_FLOOR)
            // W4-4b — THE FLOOR IN THE SHALLOWS: the bed under the column, where the floor switch is on, is
            // the GROUND'S OWN albedo (ruling 7, "Shallows: 2B"), drawn by the terrain's include at the
            // terrain's own coordinates: its weights, its kit, its macro drift and its wet band, from the
            // same height read the terrain makes (SeabedElevationLod: one map, no mips, byte for byte). With
            // the water still, the floor is the ground's albedo texel for texel. The light is the sea's: the
            // column's absorption, the caustics and the grade light it as they lit the painted bed; the
            // terrain's relight stays its own.
            //
            // THE BEND. The view into the column turns at the surface by the water's tilt. For a near-vertical
            // view a floor point depth metres down is seen k x slope x depth away, with k near 1 - 1/1.33
            // for light entering sea water (GameConfig.ShallowsFloorRefraction; 0 holds the floor still).
            // slope is the shared wave field's gradient, the surface the swell draws and the hulls ride. The
            // offset is rounded to whole ground pixels (_PixelsPerMetre): the floor moves by whole texels of
            // its own grid and never resamples between them, a wobble and never a smear.
            //
            // THE SHARE. The ground's hem (the terrain's alpha) lays the ground over the painted bed, the
            // over operator in straight alpha: a = hem + bed.a x (1 - hem), colour lerp(bed, ground, hem / a).
            // Hem 1 is the ground at full coverage; hem 0 (below the ground's paint floor) returns the bed
            // untouched. level is the water's own level at the pixel (the tide, or still water above it).
            //
            // Visual only: reads the height map the sea already reads, writes nothing the sim sees (rule 5).
            //
            // ShallowsBend is THE BEND above, once, for the floor and for the props laid over it (W4-4c):
            // the point the view reaches at this depth, in whole ground pixels.
            float2 ShallowsBend(float2 worldXY, float2 slope, float depth)
            {
                float ppm = max(_PixelsPerMetre, 1.0);
                return worldXY + round(slope * depth * _ShallowsFloorRefraction * ppm) / ppm;
            }

            // Per fragment, from the same reach as the still water above this floor.
            static float hhPondTufts = 0.0;

            // Eight 8 x 8 silhouettes, one byte per row, bottom first. Stepping three
            // drawings per row keeps even diagonal neighbours from sharing a silhouette.
            bool PondShoots(float2 cell, int2 p, out bool root)
            {
                int shape = ((int)cell.x + 3 * (int)cell.y) & 7;
                uint2 stem = uint2(0x266c7870u, 0x010e1830u); // wind bent
                if (shape == 1) stem = uint2(0x1cf37e38u, 0x00000006u); // low whorl
                if (shape == 2) stem = uint2(0x4c783830u, 0x00000406u); // split tip
                if (shape == 3) stem = uint2(0x0f3c7060u, 0x00000001u); // ribbon
                if (shape == 4) stem = uint2(0xdc3b3c18u, 0x20309098u); // forked rush
                if (shape == 5) stem = uint2(0x32767c70u, 0x00001030u); // folded
                if (shape == 6) stem = uint2(0x18d83c18u, 0x00008070u); // trailing
                if (shape == 7) stem = uint2(0x686c3c38u, 0x02060c48u); // upright

                // Seven bits choose a single or grouped stem, its companion, the gap,
                // the height offset and the facing of the whole 16 x 8 drawing.
                int pick = (int)floor(FoamHash21(cell + float2(41, 13)) * 128.0);
                if ((pick & 64) != 0) p.x = 15 - p.x;
                int side = (pick & 32) != 0 ? (pick & 3) : 0;
                int gap = (pick >> 2) & 3;
                if (side == 0) p.x -= gap + 2; // centre a lone stem in the spare half
                uint blades = (stem[p.y / 4] >> (8 * (p.y & 3))) & 255u;
                if (side != 0 && p.x >= 8)
                {
                    uint2 shoot = uint2(0x180c0703u, 0u); // leaning
                    if (side == 2) shoot = uint2(0x020a0e06u, 0x00000103u); // spike
                    if (side == 3) shoot = uint2(0x01131e0cu, 0u); // short curl
                    p.x -= 8 + gap;
                    // The tallest companion takes six rows, leaving two to stagger its base.
                    p.y -= ((pick >> 4) & 1) * 2;
                    if (p.y < 0) { root = false; return false; }
                    blades = (shoot[p.y / 4] >> (8 * (p.y & 3))) & 255u;
                }
                root = p.y < 2;
                return p.x >= 0 && ((blades >> max(p.x, 0)) & 1u) != 0u;
            }

            // Six original 16 x 8 drawings, two rows per word, bottom row in the low bits.
            // One drawing fits a 24 x 16 art-pixel cell with 8 pixels of room to move on each axis.
            bool PondTuft(float2 pixel, out bool root)
            {
                root = false;
                const float2 cellSize = float2(24, 16);
                // Slide each row by whole pixels to break up columns. Separate hash salts
                // for the row, position, and drawing keep them independent of occupancy.
                pixel.x += floor(cellSize.x * FoamHash21(float2(7, floor(pixel.y / cellSize.y))));
                float2 cell = floor(pixel / cellSize);
                if (FoamHash21(cell) >= hhPondTufts) return false;
                float2 jitter = float2(FoamHash21(cell + float2(17, 5)), FoamHash21(cell + float2(3, 29)));
                float variety = FoamHash21(cell + float2(11, 37));
                bool varied = variety < _PondTuftVariation;
                if (varied) jitter.y = frac(jitter.y + variety); // stagger roots along each row
                int2 p = int2(pixel - cell * cellSize - floor(jitter * (cellSize - float2(16, 8) + 1.0)));
                if (any(p < 0) || p.x >= 16 || p.y >= 8) return false;
                if (varied)
                    return PondShoots(cell, p, root);
                int pick = (int)floor(FoamHash21(cell + float2(41, 13)) * 12.0);
                if (pick >= 6) p.x = 15 - p.x;
                int shape = pick % 6;
                uint4 rows = uint4(0x07fc01e0u, 0x18cc0ddcu, 0x01022086u, 0u); // swept fan
                if (shape == 1) rows = uint4(0x01e000c0u, 0x020003b0u, 0x00000400u, 0u); // sprout
                if (shape == 2) rows = uint4(0x1f7c0738u, 0x619636ecu, 0x00000104u, 0u); // low mat
                if (shape == 3) rows = uint4(0x07c00380u, 0x09b00de0u, 0x11101190u, 0x02000300u); // upright
                if (shape == 4) rows = uint4(0x1fc00700u, 0x30f01bf0u, 0x00100038u, 0u); // folded
                if (shape == 5) rows = uint4(0x073c0318u, 0x0a18172cu, 0x00000c00u, 0u); // pair
                root = p.y < 2; // the bottom pair of rows in the drawing
                return ((rows[p.y / 2] >> (p.x + (p.y & 1) * 16)) & 1u) != 0u;
            }

            half4 ShallowsFloorBed(half4 bed, float2 worldXY, float2 slope, float depth, float level,
                                   float2 dwx, float2 dwy)
            {
                float ppm = max(_PixelsPerMetre, 1.0);
                float2 wp = ShallowsBend(worldXY, slope, depth);
                float e = SeabedElevationLod(wp);
                float hem = TSA_Hem(e);
                [branch]
                if (hem <= 0.0)
                    return bed;
                float2 wpx = floor(wp * ppm) / ppm;
                float2 uv = (wp - _HeightWorldMin.xy) / max(_HeightWorldSize.xy, float2(1e-3, 1e-3));
                float w[HH_MAT_COUNT], intensity[HH_MAT_COUNT];
                float2 suv = TSA_WarpUV(wpx, uv);
                TSA_GroundWeights(wp, wpx, suv, e, w, intensity);
                // The dune tile carries repeated fans. Reshape only those marks in its
                // own share of the pond floor, before the wet tint and water column.
                const int marram = 1;
                float3 pondLayer = 0.0;
                [branch]
                if (hhPondTufts > 0.0 && w[marram] > 0.004) // TSA_KitAlbedo's visibility cutoff
                {
                    float3 tile = TSA_SampleMat(marram, wp, intensity[marram], dwx, dwy);
                    // TerrainRelight.json, Marram ramp. Keep the light sand and its highlights.
                    // The darker steps include both the blades and the brown strokes at their feet.
                    // Cut halfway between the two sand steps #957b63 and #bd9877 in linear space.
                    const float3 sand = pow((float3(189, 152, 119) / 255.0 + 0.055) / 1.055, 2.4);
                    const float shadeRed = pow((149.0 / 255.0 + 0.055) / 1.055, 2.4);
                    const float3 leaf = pow((float3(108, 133, 88) / 255.0 + 0.055) / 1.055, 2.4);
                    const float3 baseLeaf = pow((float3(80, 101, 71) / 255.0 + 0.055) / 1.055, 2.4);
                    bool root;
                    if (PondTuft(floor(wp * ppm), root)) tile = root ? baseLeaf : leaf;
                    else if (tile.r < (sand.r + shadeRed) * 0.5) tile = sand;
                    pondLayer = w[marram] * tile;
                    w[marram] = 0.0;
                }
                // The dry tiles' own marks, under still water: the sand's dark pebble strokes read as cracks in a dry floor,
                // and the mud's painted puddles as teal ovals every eight metres. Each keeps its light flecks and takes its own
                // plain tone where a mark lies. The sand's cut is halfway between its dark strokes and its soft specks, in linear space.
                const int sandTile = 2, mudTile = 19;
                [branch]
                if (hhPondTufts > 0.0 && w[sandTile] > 0.004)
                {
                    float3 tile = TSA_SampleMat(sandTile, wp, intensity[sandTile], dwx, dwy);
                    const float3 plain = pow((float3(201, 171, 128) / 255.0 + 0.055) / 1.055, 2.4);
                    if (tile.r < 0.19) tile = plain;
                    pondLayer += w[sandTile] * tile;
                    w[sandTile] = 0.0;
                }
                [branch]
                if (hhPondTufts > 0.0 && w[mudTile] > 0.004)
                {
                    float3 tile = TSA_SampleMat(mudTile, wp, intensity[mudTile], dwx, dwy);
                    const float3 plain = pow((float3(90, 68, 51) / 255.0 + 0.055) / 1.055, 2.4);
                    if (tile.b > tile.r || tile.r < 0.078) tile = plain;
                    pondLayer += w[mudTile] * tile;
                    w[mudTile] = 0.0;
                }
                float3 ground = TSA_KitAlbedo(wp, w, intensity, dwx, dwy) + pondLayer;
                ground = TSA_Macro(ground, wp);
                ground = TSA_Wet(ground, e, level);
                float a = lerp(bed.a, 1.0, hem);
                return half4(lerp(bed.rgb, ground, saturate(hem / max(a, 1e-4))), a);
            }

            // W4-4c — THE PROPS UNDER THE WATER: a shore plant wholly under the live water, drawn where it
            // stands into _HHUnderWaterTex by its own HHUnderWater pass (albedo, unlit, premultiplied),
            // laid over the bed at the point the floor reads: the same bend in the same whole ground
            // pixels, so the plant and the ground under it wobble together. The column below then takes
            // both as ONE bed: the mood's absorption per channel, the caustics and the grade light the
            // plant as they light the floor beside it, and no prop's shader carries a copy of that law.
            //
            // The read is the bent point's own screen pixel, by this pass's view projection: the pixel the
            // HHUnderWater pass drew that ground point to (the props are not lifted; the bed rides the
            // sea's lift as the floor does). Pixels from _ScreenParams, as ObjectReflection turns its
            // points into pixels; off the target, no prop.
            //
            // The share, premultiplied over straight: a = prop.a + bed.a x (1 - prop.a), colour
            // (prop + bed x bed.a x (1 - prop.a)) / a. A clear texel returns the bed untouched.
            //
            // `cover` hands the frag the prop's own coverage at this pixel (0 where none is drawn), which is all
            // UnderWaterPropTransmission below needs; the props' helper itself still carries no law.
            half4 ShallowsPropsBed(half4 bed, float2 worldXY, float2 slope, float depth, out float cover)
            {
                float2 wp = ShallowsBend(worldXY, slope, depth);
                cover = 0.0;
                float2 ndc = ComputeNormalizedDeviceCoordinates(float3(wp, 0.0), UNITY_MATRIX_VP);
                int2 px = int2(floor(ndc * _ScreenParams.xy));
                if (any(px < 0) || any(px >= int2(_ScreenParams.xy)))
                    return bed;
                half4 prop = LOAD_TEXTURE2D(_HHUnderWaterTex, px);
                [branch]
                if (prop.a <= 0.0)
                    return bed;
                cover = prop.a;
                float a = lerp(bed.a, 1.0, prop.a);
                return half4((prop.rgb + bed.rgb * bed.a * (1.0 - prop.a)) / max(a, 1e-4), a);
            }

            // THE ONE NAMED EXCEPTION TO THE COLUMN'S ONE LAW (2026-11-17, the kelp beds): the weed is read
            // through less water than the floor it grows from. Its fronds stand up off the bottom toward the
            // light, and a dark bed of kelp shows under clear water long after the sand beside it has gone blue.
            // So where a prop covers the bed, the column's OWN banded transmission is raised to (1 - clarity):
            // the same per-channel order (red still goes first), the same bands, no second exp, no second depth.
            // Clarity is GameConfig.UnderWaterWeedClarity, capped at 0.9 so some water is always read; at 0 the
            // power is 1 and this is the floor's law. Where no prop is drawn (cover 0) the transmission is the
            // floor's, bit for bit. Guarded by ShallowsFloorShaderTests.TheWeedsClarity_IsTheOneNamedException.
            float3 UnderWaterPropTransmission(float3 bedT, float cover)
            {
                float power = 1.0 - clamp(_HHUnderWaterClarity, 0.0, 0.9);
                return lerp(bedT, pow(max(bedT, 0.0), power), saturate(cover));
            }
            #endif

            // The HLSL TWIN of HiddenHarbours.Core.ShoreFadeMath.Fade01 (ADR 0023) — the SHORE SEAM:
            // exactly 0 at and beyond the walkable waterline (depth <= 0), smoothstep up through the
            // falloff band, exactly 1 at and past it. LINE-FOR-LINE with the C# (1e-4 mirrors
            // ShoreFadeMath.MinBandMeters): any change there changes this in the SAME commit — the
            // WaveMath twin discipline. ShoreFadeMathTests pins the C# side; the ShoreSeamProof
            // editor harness carries this same twin and measured 0 px of coast tear with it.
            // Zero at the depth-0 contour is what keeps the displaced surface from ever
            // contradicting the clip() waterline in frag() — the P1 integrity law of the arc.
            float ShoreFade01(float depth, float band)
            {
                if (depth <= 0.0) return 0.0;
                float t = saturate(depth / max(band, 1e-4));
                return t * t * (3.0 - 2.0 * t);
            }

            // ==== THE WAKE LIFT (water PR F, register row 27) — HLSL twin of Code/Art/WakeLiftMath.cs ====
            //
            // The owner, 2026-09-11: "i do want the wake to lift the water and create visual waves."
            //
            // 🔴 DRAWN ONLY. This height enters ONE expression, the lift in vertDisplaced, and nothing
            // else. It is not on the DisplacedSea seam, so no hull, deck rider or force path can read it,
            // by accident or otherwise. Whether other boats RIDE a wash is a simulation question under
            // ADR 0018 (one sea, one force path): it needs its own PR and the owner's word, and it is
            // FENCED OUT of this one.
            //
            // Twin discipline, the same law as ShoreFade01 above: every constant and every line here has a
            // named counterpart in WakeLiftMath, and WakeLiftMathTests scrapes BOTH files to pin them.
            // Change one, change the other in the SAME commit.
            //
            // The pattern is Kelvin's, taken at STATIONARY PHASE: a member whose crest normal sits at theta
            // to the track keeps station behind the hull when k(theta) = k0/cos^2(theta), k0 = g/V^2. Two
            // members are drawn — theta = 0, the TRANSVERSE train, wavelength 2*pi*V^2/g (what a following
            // sea shows), and theta = theta_c = acos(sqrt(2/3)) ~ 35.264 deg, the DIVERGENT arms, which is
            // the theta that maximises the sideways angle beta = atan(sin*cos/(1+sin^2)) = 19.471 deg — the
            // Kelvin half-angle this project already ships as FoamBuffer.KelvinSlope. Their wavenumber
            // ratio is 1/cos^2(theta_c) = 3/2 EXACTLY, which is why no dial appears for it.
            //
            // Gravity does NOT appear below: the wavelength that keeps station arrives per-hull in
            // shape.y, computed once on the C# side by WakeLiftMath.TransverseWavelength from her speed
            // THROUGH THE WATER. WaterDispersion.DeepPhaseSpeed is that function's exact inverse, so this
            // train rides the sea's own dispersion relation rather than a look constant.
            // ⚠️ The five functions below are written LINE FOR LINE against their C# counterparts, down
            // to the local names, so WakeLiftMathTests can scrape both files and compare the bodies after
            // nothing but a language mapping (Mathf.Max -> max, FoamBuffer.Profile -> WakeProfile01, and
            // the five constants below). The VALUE of each constant is pinned separately, by parsing the
            // literal out of this file and asserting it against the C# it mirrors — so a laundered
            // rename cannot hide a changed number, and a changed number cannot hide behind a rename.
            #define HH_WAKE_TWO_PI       6.28318548    // 2f * Mathf.PI, to the last float bit
            #define HH_KELVIN_SLOPE      0.35411857    // tan(19.5 deg) — twin of FoamBuffer.KelvinSlope
            #define HH_WAKE_DIV_COS      0.81649658    // cos(theta_c) = sqrt(2/3)
            #define HH_WAKE_DIV_SIN      0.57735027    // sin(theta_c) = sqrt(1/3)
            #define HH_WAKE_DIV_K_RATIO  1.5           // 1/cos^2(theta_c), exact
            #define HH_WAKE_MEMBER_SHARE 0.5           // two members sharing the ONE amplitude dial
            #define HH_WAKE_BOW_HALF_BEAMS 2.0         // WakeLiftMath.BowMoundHalfBeams

            // Twin: FoamBuffer.Profile — this project's ONE falloff curve, here in its third copy (the C#,
            // HiddenHarboursFoamBufferAdvect's FoamProfile01, and this). Flat out to the half, smooth to
            // nothing at the full width, exactly 0 for a zero width. A NEGATIVE distance reads as a flat
            // 1, which is what makes the root ramp below a one-liner.
            // (`float half` shadows a type name deliberately: the C# local is called `half`, the twin
            // scrape compares locals, and this file already ships one such local in the surf stage.)
            float WakeProfile01(float distance, float halfWidth)
            {
                if (halfWidth <= 0.0) return 0.0;
                float half = halfWidth * 0.5;
                if (distance <= half) return 1.0;
                if (distance >= halfWidth) return 0.0;
                float t = (distance - half) / half;
                return 1.0 - (3.0 * t * t - 2.0 * t * t * t);
            }

            // Twin: WakeLiftMath.HalfWidth — the Kelvin WEDGE. Her churned half-beam at the transom,
            // opening astern at the half-angle, so the lift can never reach outside the foam's own bound.
            float WakeHalfWidth(float asternMetres, float halfBeamMetres)
            {
                return max(halfBeamMetres, 0.0)
                       + HH_KELVIN_SLOPE * max(asternMetres, 0.0);
            }

            // Twin: WakeLiftMath.Fall — ONE e-folding length standing in for the true s^-1/2 and s^-1/3
            // spreading decays, because the owner gets ONE decay dial and a dial he can feel beats a law
            // he cannot. Named as an approximation in WakeLiftMath's own doc, not hidden here. Decay 0
            // returns 0, not 1 and not a NaN — that is the second dial's passthrough.
            float WakeFall(float asternMetres, float decayMetres)
            {
                if (decayMetres <= 0.0) return 0.0;
                return exp(-max(asternMetres, 0.0) / decayMetres);
            }

            // Twin: WakeLiftMath.RootRamp01 — nothing stands AHEAD of her transom, and the first crest
            // does not arrive as a step: the curve above, read backwards over her own half-beam.
            float WakeRootRamp01(float asternMetres, float halfBeamMetres)
            {
                return WakeProfile01(-asternMetres, max(halfBeamMetres, 0.0));
            }

            // Twin: WakeLiftMath.TrainHeight — the whole law. `asternMetres` is metres BEHIND her transom
            // along her heading (negative is ahead of it, under the hull), `lateralMetres` off the track.
            // Everything in, and out, is world metres: what a plate measures is what the dial says.
            float WakeTrainHeight(float asternMetres, float lateralMetres,
                                  float amplitudeMetres, float wavelengthMetres,
                                  float halfBeamMetres, float decayMetres)
            {
                // Four independent passthroughs, each an EXACT zero rather than a small number: the dial
                // at 0, the decay at 0, a hull at rest (no wavelength), and a hull with no beam.
                if (amplitudeMetres <= 0.0 || wavelengthMetres <= 0.0
                    || halfBeamMetres <= 0.0 || decayMetres <= 0.0) return 0.0;

                float astern = asternMetres;
                float lateral = abs(lateralMetres);

                // OUTSIDE THE WEDGE FIRST. Everything past the caustic is bare sea, and saying so before
                // any trigonometry is both the cheap branch and the honest one.
                float window = WakeProfile01(lateral, WakeHalfWidth(astern, halfBeamMetres));
                if (window <= 0.0) return 0.0;

                float ramp = WakeRootRamp01(astern, halfBeamMetres);
                if (ramp <= 0.0) return 0.0;

                float k0 = HH_WAKE_TWO_PI / wavelengthMetres;
                float transverse = cos(k0 * astern);
                float divergent = cos(k0 * HH_WAKE_DIV_K_RATIO
                                      * (astern * HH_WAKE_DIV_COS + lateral * HH_WAKE_DIV_SIN));

                return amplitudeMetres * ramp * window * WakeFall(astern, decayMetres)
                       * HH_WAKE_MEMBER_SHARE * (transverse + divergent);
            }

            // Twin: WakeLiftMath.HeightAt — the frame change, written once on each side so a test can
            // walk the sea in world coordinates exactly as this vertex stage does.
            float WakeHeightAt(float2 worldXY, float2 rootXY, float2 heading,
                               float amplitudeMetres, float wavelengthMetres,
                               float halfBeamMetres, float decayMetres)
            {
                float2 d = worldXY - rootXY;
                // Astern is MINUS the heading; lateral is the 2D cross product with it. Both are exact
                // for a unit heading, and a degenerate (zero) heading falls out as astern = lateral = 0,
                // which the wedge window then treats as the centreline at the transom.
                float astern = -(d.x * heading.x + d.y * heading.y);
                float lateral = d.x * heading.y - d.y * heading.x;
                return WakeTrainHeight(astern, lateral, amplitudeMetres, wavelengthMetres,
                                       halfBeamMetres, decayMetres);
            }

            // Twin: WakeLiftMath.BowHeight. The mound she pushes up at her leading end: the falloff curve
            // above by distance from that end, round, out to a fixed number of her half-beams. Only the
            // curve's falling half is used, so the mound is a peak at her stem and has no flat top.
            float WakeBowHeight(float aheadMetres, float lateralMetres,
                                float amplitudeMetres, float halfBeamMetres)
            {
                if (amplitudeMetres <= 0.0 || halfBeamMetres <= 0.0) return 0.0;
                float reach = HH_WAKE_BOW_HALF_BEAMS * halfBeamMetres;
                float away = sqrt(aheadMetres * aheadMetres + lateralMetres * lateralMetres);
                return amplitudeMetres * WakeProfile01(0.5 * (reach + away), reach);
            }

            // Twin: WakeLiftMath.BowHeightAt. The same frame change as the train, measured from her
            // leading end instead of her trailing one.
            float WakeBowHeightAt(float2 worldXY, float2 rootXY, float2 heading, float lengthMetres,
                                  float amplitudeMetres, float halfBeamMetres)
            {
                float2 d = worldXY - rootXY;
                float ahead = d.x * heading.x + d.y * heading.y - lengthMetres;
                float lateral = d.x * heading.y - d.y * heading.x;
                return WakeBowHeight(ahead, lateral, amplitudeMetres, halfBeamMetres);
            }

            // Every hull making way, summed. This loop is the ONLY part with no C# twin — it is plumbing,
            // not law, and what it plumbs is pinned instead by the registry's own slot tests.
            //
            // ⚠️ EITHER dial at 0 returns exactly 0.0 before a single slot is READ — the bit-exact
            // passthrough the charter requires, made STRUCTURAL rather than arithmetic, the same shape as
            // the fetch march's `_WaveFetchParams.x == 0` skip. A boat lying to her mooring costs nothing
            // either: her gate (shape.x) and her wavelength (shape.y) both reach exactly 0 at rest with no
            // way on, and the per-slot skip fires on either of them. The gate multiplies the AMPLITUDE
            // rather than the result, so a gated-down hull leaves the law untouched and only quieter.
            float WakeLiftHeight(float2 worldXY)
            {
                if (_WakeLiftMetres <= 0.0 || _WakeLiftDecayMetres <= 0.0) return 0.0;
                float total = 0.0;
                [loop]
                for (int i = 0; i < HH_WAKE_LIFT_MAX; i++)
                {
                    float4 shape = _HHWakeLiftShape[i];
                    if (shape.x <= 0.0 || shape.y <= 0.0) continue;   // unused slot, or a hull at rest
                    float4 root = _HHWakeLiftRoot[i];
                    total += WakeHeightAt(worldXY, root.xy, root.zw, _WakeLiftMetres * shape.x,
                                          shape.y, shape.z, _WakeLiftDecayMetres);
                    if (_WakeBowLiftMetres > 0.0 && shape.w > 0.0)
                        total += WakeBowHeightAt(worldXY, root.xy, root.zw, shape.w,
                                                 _WakeBowLiftMetres * shape.x, shape.z);
                }
                return total;
            }

            // The mound's slope (metres per metre, world X and Y), every hull summed: a central difference
            // of the twin-pinned WakeBowHeightAt, so the light the fragment puts on the mound is the slope
            // of the very water the vertex stage raised. Plumbing like the loop above, no C# twin. Exactly
            // 0 before a slot is read whenever the mound itself draws nothing.
            #define HH_WAKE_BOW_SLOPE_STEP 0.25        // metres either side of the pixel
            float2 WakeBowSlope(float2 worldXY)
            {
                if (_WakeBowLiftMetres <= 0.0 || _WakeLiftMetres <= 0.0 || _WakeLiftDecayMetres <= 0.0)
                    return 0.0;
                float2 total = 0.0;
                float2 ex = float2(HH_WAKE_BOW_SLOPE_STEP, 0.0);
                float2 ey = float2(0.0, HH_WAKE_BOW_SLOPE_STEP);
                [loop]
                for (int i = 0; i < HH_WAKE_LIFT_MAX; i++)
                {
                    float4 shape = _HHWakeLiftShape[i];
                    if (shape.x <= 0.0 || shape.y <= 0.0 || shape.w <= 0.0) continue;
                    float4 root = _HHWakeLiftRoot[i];
                    float tall = _WakeBowLiftMetres * shape.x;
                    total.x += WakeBowHeightAt(worldXY + ex, root.xy, root.zw, shape.w, tall, shape.z)
                             - WakeBowHeightAt(worldXY - ex, root.xy, root.zw, shape.w, tall, shape.z);
                    total.y += WakeBowHeightAt(worldXY + ey, root.xy, root.zw, shape.w, tall, shape.z)
                             - WakeBowHeightAt(worldXY - ey, root.xy, root.zw, shape.w, tall, shape.z);
                }
                return total / (2.0 * HH_WAKE_BOW_SLOPE_STEP);
            }

            // ---- REAL WAVES FROM HULLS (HullWaveMath) --------------------------------------------------
            // One source's height at distance r from where it was laid, and its radial slope:
            //     h = amp * exp(-x^2) * spread * cos(k*r - phase),  x = (r - front) / width,
            //     spread = 1 / sqrt(1 + r / R)
            // Twin: HullWaveMath.SourceHeight / SourceSlope (HullWaveMathTests reads this text).
            void HullWaveSourceHeight(float r, float amp, float front, float k, float phase,
                                      float invWidth, float invSpread, out float h, out float dhdr)
            {
                h = 0.0;
                dhdr = 0.0;
                float x = (r - front) * invWidth;
                if (x <= -HH_HULL_WAVE_PACKET_REACH || x >= HH_HULL_WAVE_PACKET_REACH) return;
                float env = exp(-x * x);
                float spread = 1.0 / sqrt(1.0 + r * invSpread);
                float ph = k * r - phase;
                float c = cos(ph);
                float sn = sin(ph);
                h = amp * env * spread * c;
                float dEnv = -2.0 * x * invWidth * env;
                float dSpread = -0.5 * invSpread * spread * spread * spread;
                dhdr = amp * (dEnv * spread * c + env * dSpread * c - env * spread * k * sn);
            }

            // A SHORT HULL'S RING AS BROKEN ARCS (the owner's look of 11-19: the rowed dory's rings stacked into
            // a chain of loops astern). A ring packed with a negative 1/width keeps only a few torn arcs of its
            // circle: a sum of whole-number harmonics round its centre (seamless), turned by a number hashed
            // from where it was laid, so each ring breaks differently and keeps its own break all its life.
            // Fixed in the world (no _Time); deterministic. Any other ring, or x = 0, returns exactly 1.
            // The tear comes in only as the ring opens (z band widths of front, HullWaveMath.ArcTearShare): a ring
            // that has not opened is still a disc, and a disc torn by angle is wedges meeting at its centre (a pale
            // block and a dark wedge on the water ahead of a rowed bow). z = 0 tears from birth, the older look.
            float HullWaveArcGain(float2 d, float2 centre, float flagged, float front)
            {
                float share = saturate(_HHHullWaveArcs.x);
                if (flagged >= 0.0 || share <= 0.001) return 1.0;
                if (_HHHullWaveArcs.z > 0.0) share *= smoothstep(0.0, 1.0, max(front, 0.0) * -flagged / _HHHullWaveArcs.z);
                float2 cell = floor(centre * 64.0);
                float seed = frac(dot(cell, float2(0.0613, 0.1093)) + frac(dot(cell, float2(0.00731, 0.00419))));
                float lobes = max(floor(_HHHullWaveArcs.y), 1.0);
                float th = atan2(d.y, d.x);
                float n = 0.5 + 0.3 * cos(lobes * th + 6.2831853 * seed)
                              + 0.2 * cos((2.0 * lobes + 1.0) * th + 6.2831853 * frac(seed * 7.13));
                return lerp(1.0, smoothstep(0.45, 0.75, n), share);
            }

            // A MOTORED HULL'S RING AS A PIECE OF HER V'S ARM (owner 11-21: "make motored boats a v wake"; second
            // look: "smooth the v wake arms"). Every ring she lays touches the arm on each side on one straight
            // line through the point that laid it, so a ring packed with her travel draws only a straight piece
            // of that line: crests across n = u sin(a) +- p cos(a), phase locked to its front on the CPU, and a
            // compact window (1 - x^2)^2 along t = -u cos(a) +- p sin(a), x = along / L, L = R tan(w) + blend
            // * wavelength (at least overlap * its arm span), never reaching forward past the laid point. Neighbouring pieces overlap and sum
            // into one continuous arm; the inside of the V stays calm. HullWaveMath.ArmHeight's twin
            // (HullWaveMotorVTests reads it). About 35 ALU and one rcp per V ring in reach.
            float HullWaveArmHalfLength(float front, float k, float span)
            {
                float grown = max(front, 0.0) * _HHHullWaveV.z + _HHHullWaveV.w * 6.2831853 / k;
                return max(max(grown, _HHHullWaveV2.z * max(span, 0.0)), 1e-3);
            }

            void HullWaveArmSource(float2 d, float4 a, float4 b, float invWidth, float armL, float invSpread,
                                   out float h, out float2 slope)
            {
                h = 0.0;
                slope = 0.0;
                float p = b.w - 1.0;
                float qx = floor(p / HH_HULL_WAVE_TRAVEL_STEPS);
                float2 u = float2(qx, p - qx * HH_HULL_WAVE_TRAVEL_STEPS) / HH_HULL_WAVE_TRAVEL_HALF - 1.0;
                float2 port = float2(-u.y, u.x);
                float side = dot(d, port) >= 0.0 ? 1.0 : -1.0;
                float2 n = u * _HHHullWaveV.x + port * (side * _HHHullWaveV.y);
                float2 t = -u * _HHHullWaveV.y + port * (side * _HHHullWaveV.x);
                float across = dot(d, n);
                float along = dot(d, t);
                float lead = min(armL, max(a.w, 0.0) * _HHHullWaveV.y / max(_HHHullWaveV.x, 1e-4));
                float len = max(along < 0.0 ? lead : armL, 1e-4);
                float x = along / len;
                float q = 1.0 - x * x;
                if (q <= 0.0 || b.z <= 0.0) return;
                float w = q * q;
                float dw = -4.0 * q * x / len;
                float norm = b.z / (HH_HULL_WAVE_ARM_AREA * armL);
                float rr = max(across, 0.0);
                float h0, dhdr;
                HullWaveSourceHeight(rr, a.z, a.w, b.x, b.y, invWidth, invSpread, h0, dhdr);
                dhdr = across > 0.0 ? dhdr : 0.0;
                h = h0 * w * norm;
                slope = (n * (dhdr * w) + t * (h0 * dw)) * norm;
            }

            // Every live source summed at a point: height (m) and slope (dh/dx, dh/dy). Exactly 0 while
            // OFF or with no sources, before any slot is read.
            // vFrac: the share (0..1) of the wave here, by height, that motored hulls' V arms lay (0 where
            // only rowed rings reach; HullWaveMath.LowLightGain's vShare).
            void HullWaveSampleV(float2 worldXY, out float height, out float2 slope, out float vFrac)
            {
                height = 0.0;
                slope = 0.0;
                vFrac = 0.0;
                float hwMagV = 0.0, hwMagAll = 0.0;
                if (_HHHullWaveParams.w < 0.5 || _HHHullWaveParams.x < 0.5) return;
                int count = (int)_HHHullWaveParams.x;
                float invSpread = _HHHullWaveParams.z;
                // The sea's own noise, fixed in the world: it bends every ring the same way (so no ring
                // is a true circle round a visible centre) and breaks the crests into patches the waves
                // run through. Two value-noise octaves for the patches, two taps for the bend.
                float2 hwN = worldXY * _HHHullWaveLook.z;
                float hwPatch = 0.65 * ValueNoise(hwN) + 0.35 * ValueNoise(hwN * 2.3 + 17.1);
                float hwGain = lerp(1.0, saturate(hwPatch * 2.0 - 0.4), _HHHullWaveLook.y);
                float2 hwBend = float2(ValueNoise(hwN * 1.7 + 3.3), ValueNoise(hwN * 1.7 + 9.7)) - 0.5;
                float2 hwAt = worldXY + hwBend * (2.0 * _HHHullWaveLook.w);
                [loop]
                for (int i = 0; i < HH_HULL_WAVE_MAX; i++)
                {
                    if (i >= count) break;
                    float4 a = _HHHullWaveA[i];
                    float4 b = _HHHullWaveB[i];
                    float2 d = hwAt - a.xy;
                    float r2 = dot(d, d);
                    bool vRing = b.w > 0.5;
                    float invWidth = vRing ? b.x * _HHHullWaveV2.y : abs(b.z);
                    float reach = a.w + HH_HULL_WAVE_PACKET_REACH / invWidth;
                    float armL = vRing ? HullWaveArmHalfLength(a.w, b.x, b.z) : 0.0;
                    if (r2 >= reach * reach + armL * armL) continue;
                    float r = sqrt(r2);
                    float h, dhdr;
                    if (vRing)
                    {
                        // HullWaveField.SampleOne's twin: the arm piece, blended with the whole ring by the share
                        float vShare = saturate(_HHHullWaveV2.x);
                        float hv; float2 gv;
                        HullWaveArmSource(d, a, b, invWidth, armL, invSpread, hv, gv);
                        height += hv * vShare;
                        slope += gv * vShare;
                        hwMagV += abs(hv);
                        hwMagAll += abs(hv);
                        if (vShare < 1.0)
                        {
                            HullWaveSourceHeight(r, a.z, a.w, b.x, b.y, invWidth, invSpread, h, dhdr);
                            height += h * (1.0 - vShare);
                            slope += d * (dhdr * (1.0 - vShare) / max(r, 1e-4));
                        }
                        continue;
                    }
                    HullWaveSourceHeight(r, a.z, a.w, b.x, b.y, abs(b.z), invSpread, h, dhdr);
                    float arc = HullWaveArcGain(d, a.xy, b.z, a.w);
                    height += h * arc;
                    slope += d * (dhdr * arc / max(r, 1e-4));
                    hwMagAll += abs(h * arc);
                }
                height *= hwGain;
                slope *= hwGain;
                vFrac = hwMagAll > 0.0 ? hwMagV / hwMagAll : 0.0;
            }

            void HullWaveSample(float2 worldXY, out float height, out float2 slope)
            {
                float vFrac;
                HullWaveSampleV(worldXY, height, slope, vFrac);
            }


            // ---- SHOREWARD direction: which way is LAND? (from the seabed height gradient) -------------------
            // Real ocean swell is generated far offshore and rolls SHOREWARD regardless of the local wind; foam
            // at the wet edge runs UP the beach. The wind (the swell/foam driver below) WANDERS and blows
            // offshore part of the time, which made the wave trains + foam stream OUT from the beach ("foam
            // blowing out of the sand"). This derives the shoreward direction PER PIXEL from the baked height
            // map: the elevation rises toward land, so the GRADIENT of elevation points toward shallower water =
            // toward the shore. We sample the seabed at +/- a small world step on each axis (central difference)
            // and normalize. Returns float2(0,0) on flat seabed (no height map / open deep water) so the caller
            // keeps the pure wind/current direction there. VISUAL-only — never touches depth/clip (P1, rule 5).
            // ==== TWIN A (begin): the shore helpers, VERBATIM in HiddenHarboursFoamBufferAdvect.shader (BreakerDepositTests pins the copy) ====
            float2 ShoreDir(float2 worldXY)
            {
            #if defined(_USE_HEIGHTTEX)
                float h = max(_ShoreSampleStep, 1e-3);
                float ex = SeabedElevation(worldXY + float2(h, 0)) - SeabedElevation(worldXY - float2(h, 0));
                float ey = SeabedElevation(worldXY + float2(0, h)) - SeabedElevation(worldXY - float2(0, h));
                float2 grad = float2(ex, ey);                 // points toward HIGHER (shallower) ground = shoreward
                float g = length(grad);
                return g > 1e-5 ? grad / g : float2(0, 0);    // flat seabed => no shore preference
            #else
                return float2(0, 0);                          // no height map => no shoreward bias (open water)
            #endif
            }

            // ---- LOCAL seabed slope magnitude (m elevation per m ground) — the shore-cosmetic scale ---------
            // The same central difference ShoreDir reads (the painted-height gradient over ±_ShoreSampleStep),
            // kept as a MAGNITUDE: how steeply the painted beach climbs here. The fragment scales the two
            // cosmetic DEPTH offsets (the §"organic shore fringe" wiggle and the beach swash) by this,
            // saturated at the 1 m/m authoring reference, so their VISIBLE contour excursion equals the
            // authored metres on any painted slope (a gentle bar no longer multiplies them into metres-wide
            // swirl tongues — the 2026-07-23 owner defect). No height map ⇒ 0 (uniform deep has no shore to
            // dress). READ-ONLY of the height field — never depth/clip()/_WaterLevel/the sim (P1, rule 5).
            float SeabedSlopeMag(float2 worldXY)
            {
            #if defined(_USE_HEIGHTTEX)
                float h = max(_ShoreSampleStep, 1e-3);
                float ex = SeabedElevation(worldXY + float2(h, 0)) - SeabedElevation(worldXY - float2(h, 0));
                float ey = SeabedElevation(worldXY + float2(0, h)) - SeabedElevation(worldXY - float2(0, h));
                return length(float2(ex, ey)) / (2.0 * h);
            #else
                return 0.0;                                   // no height map => no shore, nothing to scale
            #endif
            }

            // The run-up wash's GROUND FRAME (v9): the same central difference over ±h metres, as the uphill
            // direction (xy) and the slope (z). Read wider than ShoreDir so a mound smaller than h does not turn
            // the shore normal round (the wash's beach projection and its line tap read it).
            float3 GroundFrame(float2 worldXY, float h)
            {
            #if defined(_USE_HEIGHTTEX)
                h = max(h, 1e-3);
                float ex = SeabedElevation(worldXY + float2(h, 0)) - SeabedElevation(worldXY - float2(h, 0));
                float ey = SeabedElevation(worldXY + float2(0, h)) - SeabedElevation(worldXY - float2(0, h));
                float g = length(float2(ex, ey));
                return g > 1e-5 ? float3(ex / g, ey / g, g / (2.0 * h)) : float3(0, 0, 0);
            #else
                return float3(0, 0, 0);
            #endif
            }

            // ==== TWIN A (end) ====

            // Read the higher bank diagonally offshore. A flooded bank gives the lip its full width again.
            // Twin: WaterSurface.ShoreSurfBank01.
            float ShoreSurfBank01(float2 origin, float2 groundDir, float look)
            {
                if (_SurfBank.x <= 0.0 || look <= 0.0 || dot(groundDir, groundDir) < 1e-6) return 0.0;
                float2 offshore = origin - groundDir * _SurfBank.x;
                float2 across = float2(-groundDir.y, groundDir.x) * _SurfBank.x;
                float bankHeight = max(SeabedElevation(offshore + across), SeabedElevation(offshore - across));
                float bankDepth = _WaterLevel - bankHeight;
                float clearDepth = max(_SurfBank.y, 1e-3);
                return look * (1.0 - smoothstep(0.5 * clearDepth, clearDepth, bankDepth));
            }

            // ---- the STEER's shore direction: ShoreDir, only where a real shore lies uphill ----------------
            // ShoreDir is unit length wherever the bed has ANY slope, so the swell/foam steer also turned on
            // over submerged banks far from any shore. The foam and caps drift by FoamDriftDir * (_Flow * t),
            // an offset that grows with time, so even a small turn of the drift across a bank's foot tears the
            // pattern there into a pale line at a low tide. Here the steer keeps ShoreDir only where the march
            // uphill along it finds dry land (seabed at or over _WaterLevel, this tide's waterline) within
            // _ShorewardDryReach metres: full within _ShorewardDryFull, easing to none by the reach, none when
            // no dry land is found. A real beach keeps its roll-in exactly; reach 0 = ShoreDir everywhere.
            // Twin: WaterSurface.ShoreDryKeep. VISUAL only (rule 5): no depth, sim or save is read or moved.
            #define SHORE_DRY_SAMPLES 8
            float2 ShoreSteerDir(float2 worldXY)
            {
                float2 dir = ShoreDir(worldXY);
                if (_ShorewardDryReach <= 0.0 || dot(dir, dir) < 1e-6) return dir;
            #if defined(_USE_HEIGHTTEX)
                float step = _ShorewardDryReach / SHORE_DRY_SAMPLES;
                float before = SeabedElevation(worldXY);
                float dryAt = -1.0;
                [loop] for (int i = 1; i <= SHORE_DRY_SAMPLES; i++)
                {
                    float e = SeabedElevation(worldXY + dir * (step * i));
                    if (dryAt < 0.0 && e >= _WaterLevel)
                        dryAt = step * (i - 1 + saturate((_WaterLevel - before) / max(e - before, 1e-4)));
                    before = e;
                }
                if (dryAt < 0.0) return float2(0, 0);
                return dir * (1.0 - smoothstep(min(_ShorewardDryFull, _ShorewardDryReach), _ShorewardDryReach, dryAt));
            #else
                return dir;
            #endif
            }

            // ---- near-shore WEIGHT: how strongly to steer toward shore at this depth ------------------------
            // Full at the wet edge (depth ~ 0), fading to 0 by _ShorewardFalloff metres deep, scaled by the
            // master _ShorewardBias. So waves/foam roll IN near the coast and the OPEN sea keeps its existing
            // wind-driven cohesion. 0 everywhere when _ShorewardBias = 0 (the old behaviour, dial-able off).
            float ShorewardWeight(float depth)
            {
                float falloff = max(_ShorewardFalloff, 1e-3);
                float near = 1.0 - smoothstep(0.0, falloff, max(depth, 0.0));   // 1 at the edge -> 0 deep
                return saturate(_ShorewardBias) * near;
            }

            // ---- bias a base (wind/current) direction toward the shore by a weight -------------------------
            // Mirrors WaterSurface.BiasTowardShore (the headless determinism twin). lerp(base, shore, w) then
            // re-normalize; when shore is zero (flat seabed) or w is 0 the base direction is returned unchanged.
            // Pure direction math — NaN-safe, unit-length out. The shoreward bias is a VISUAL steer only.
            float2 BiasTowardShore(float2 baseDir, float2 shoreDir, float w)
            {
                if (w <= 1e-4 || dot(shoreDir, shoreDir) < 1e-6)
                    return baseDir;
                float2 blended = lerp(baseDir, shoreDir, saturate(w));
                float m = length(blended);
                return m > 1e-5 ? blended / m : baseDir;
            }

            // ---- swell direction: wind generates swell, so default to the (time-wandering) WIND axis ---------
            // _OceanSwellDir (0,0) = auto-from-wind; an explicit override wins. Normalized, +Y fallback so the
            // bands never freeze to a NaN axis. As the sim wanders _WindDir, the swell bands REORIENT with it.
            // NEAR the coast the direction is BIASED toward the shore (waves roll IN) by ShorewardWeight(depth);
            // in deep water (depth past the falloff) the pure wind/override axis is kept (open-sea cohesion).
            float2 SwellDir(float2 worldXY, float depth)
            {
                float2 d = (dot(_OceanSwellDir.xy, _OceanSwellDir.xy) > 1e-6)
                             ? _OceanSwellDir.xy : _WindDir.xy;
                float2 baseDir = normalize(d + float2(0, 1e-4));
                float shoreward = ShorewardWeight(depth);
                [branch] if (shoreward > 1e-4)   // under it BiasTowardShore hands baseDir back: no height is read out there
                    baseDir = BiasTowardShore(baseDir, ShoreSteerDir(worldXY), shoreward);
                return baseDir;
            }

            // ---- ROLLING OCEAN SWELL (the cohesion keystone) -------------------------------------------------
            // ONE big, long-wavelength swell field over worldXY: a low-frequency directional wave (a sine ALONG
            // the swell axis, broken up by a slow value-noise so the bands aren't ruler-straight), scrolling
            // SLOWLY along that axis. Returns a 0..1 crest factor — high on crests, low in troughs. The caller
            // uses it to modulate ONLY col.rgb brightness so broad light/dark bands roll across the WHOLE
            // surface (the small variance riding on top), and reuses the SAME field to ride the whitecaps on the
            // crests + bias the specular. Pixelized so it stays pixel-art. Drives no depth/clip/sim (P1, rule 5).
            // `depth` lets the swell axis curve SHOREWARD near the coast (the roll-in) while the open sea keeps
            // the wind axis — so the crest BANDS advance toward the beach instead of streaming offshore.
            float SwellField(float2 worldXY, float depth, float t)
            {
                float2 dir = SwellDir(worldXY, depth);
                // ADR 0027 #4 + #9 (the LEGACY band — trains-dead path only): sea-state-scaled frequency
                // (BandFreq), a NATIVE-rate dispersion blend (the phase is dot(p*scale, dir) - t*rate, so
                // world speed = rate/scale; blending at the native level keeps scale 0 reproducing the
                // hand-set 0.018 BIT-for-bit — twin: WaterDispersion.SwellPhaseRate), and the bounded
                // static shoal drift (depth here is the fragment's READ-ONLY depth key — rule 5). Every
                // read of _OceanSwellScale/_OceanSwellSpeed in this band carries the same effective
                // values (the wander line included) — one uniform, one meaning.
                float scaleEff = BandFreq(_OceanSwellScale);
                float lambda = 1.0 / max(scaleEff, 1e-4);
                float rate = lerp(_OceanSwellSpeed,
                                  max(_DispersionSwellMult, 0.0) * DispersionDeepSpeed(lambda) * scaleEff,
                                  saturate(_DispersionScale));
                float2 shoaled = worldXY + dir * DispersionShoalShift(lambda, depth);
                // distance projected ALONG the swell axis, advanced slowly with time (long rolling wave).
                float phase = dot(Pixelize(shoaled) * scaleEff, dir) - t * rate;
                // base sine wave (0..1), plus a slow value-noise wander so the bands read organic, not ruled.
                float wave = sin(phase * 6.2831853) * 0.5 + 0.5;
                float wander = ValueNoise(Pixelize(worldXY * scaleEff * 1.3) + t * rate * 0.5);
                float crest = saturate(wave * 0.75 + wander * 0.25);
                // sharpen the crest so the light bands read as crests sitting above broad troughs (1 = round).
                return pow(crest, max(_OceanSwellSharpness, 0.05));
            }

            // ---- foam DRIFT direction: a BLEND of the (wandering) wind and the (wandering) tidal current ------
            // Real surface foam follows both forces. _FoamDriftWindVsCurrent dials wind-led (1) vs current-led
            // (0). Both axes are sim-driven and drift over time, so the foam reorients as the weather shifts.
            // This replaces the old fixed counter-diagonal so the foam flows WITH the one connected body.
            // NEAR the coast the drift is BIASED toward the shore (foam runs UP the beach) by ShorewardWeight;
            // deep-water foam keeps the wind/current blend (so the open sea is unchanged). The shoreward steer
            // is what stops the foam streaming OUT of the sand when the wind happens to blow offshore.
            float2 FoamDriftDir(float2 worldXY, float depth)
            {
                float2 wind    = normalize(_WindDir.xy + float2(0, 1e-4));
                float2 current = normalize(_FlowDir.xy + float2(1e-4, 0));
                float2 blend   = lerp(current, wind, saturate(_FoamDriftWindVsCurrent));
                float2 baseDir = normalize(blend + float2(1e-4, 1e-4));
                float shoreward = ShorewardWeight(depth);
                [branch] if (shoreward > 1e-4)   // under it BiasTowardShore hands baseDir back: no height is read out there
                    baseDir = BiasTowardShore(baseDir, ShoreSteerDir(worldXY), shoreward);
                return baseDir;
            }

            // ---- foam DENSITY: how solid/widespread the foam reads, driven by sea-state (wind/roughness) -------
            // The #101 soft threshold reads MILKY everywhere — accurate for calm/dissipating foam, wrong for a
            // building/rough sea that needs SOLID-white density. This returns an effective density 0..1 from the
            // master _FoamDensity lifted by wind (_Roughness × _FoamDensityWind): CALM => low (milky), ROUGH =>
            // high (solid, widespread). The caller uses it to (a) lift the solid-core opacity and (b) widen the
            // solid zone. So the owner's "milky for some conditions, dense for others" tracks the weather for free.
            float FoamDensity()
            {
                return saturate(_FoamDensity + _Roughness * _FoamDensityWind);
            }

            // The same density at a given roughness: the shore fringe reads it at its lee roughness
            // (FringeLeeReading below). One formula in both bodies.
            float FoamDensityAt(float roughness)
            {
                return saturate(_FoamDensity + roughness * _FoamDensityWind);
            }

            // ---- dual-zone SOLID CORE: a dense solid-white heart with a soft milky edge --------------------------
            // Given a foam FIELD value and its soft threshold, returns a SOLID-CORE weight 0..1 that is 1 where the
            // field is WELL above threshold (the dense heart, full opacity, the painted solid white showing
            // through) and 0 near the threshold boundary (where the existing milky smoothstep still owns the look).
            // The solid level is _FoamSolidThreshold, but DENSITY pulls it DOWN toward the threshold as the sea
            // roughens, so a rough sea turns more of the field solid (denser, more widespread caps). col.rgb/col.a
            // dressing only — never depth/clip/_WaterLevel (P1 integrity, CLAUDE.md rule 5).
            float SolidCore(float field, float thr, float density)
            {
                float d = saturate(density);
                // solid level slides from _FoamSolidThreshold (calm: only the very brightest cores are solid)
                // DOWN toward just above the threshold (rough: most of the foam reads solid). Kept above `thr`
                // so the soft milky band between `thr` and the solid level never vanishes (dense heart + soft edge).
                float solidLvl = lerp(saturate(_FoamSolidThreshold), thr + 0.02, d);
                solidLvl = max(solidLvl, thr + 0.01);              // guard: solid level stays above the threshold
                return smoothstep(thr, solidLvl, field);
            }

            // ---- whitecap LIFECYCLE: form on the crest -> peak (dense) -> collapse to milky residual -------------
            // A natural wave lifecycle from the rolling-swell CREST factor (0..1; 1 = the breaking crest top).
            // Returns a DENSITY SCALE 0..1 the caller multiplies into the solid-core lift, so the cap is BORN dense
            // & solid on the breaking crest and AGES into milky residual as the crest passes:
            //   BREAK  — a sharp band at the crest top (_WhitecapFormSharpness narrows it) where foam newly breaks:
            //            full peak density (_WhitecapPeakDensity).
            //   COLLAPSE— away from the crest the cap ages: crest^_WhitecapCollapseRate falls off (faster = more
            //            milky residual off-crest), so troughs keep only a faint milky remnant (the soft mask
            //            survives there, but the SOLID lift fades — milky residual, exactly the dissipating look).
            // The downwind SPREAD of the residual is the existing _FoamStreakStretch (the cap coord is already
            // wind-streaked at the call site). col.rgb-only dressing — drives no sim/clip/_WaterLevel (P1, rule 5).
            float WhitecapLifecycle(float crest, float density)
            {
                float c = saturate(crest);
                // the breaking band at the very crest: _WhitecapFormSharpness (0..1) raises the band's lower edge
                // toward 1 so a higher value = a sharper, narrower break only at the crest top.
                float breakLo = lerp(0.0, 0.9, saturate(_WhitecapFormSharpness));
                float breakBand = smoothstep(breakLo, 1.0, c);
                // newborn dense peak on the break band, scaled by the live density (rough seas break denser).
                float newborn = breakBand * saturate(_WhitecapPeakDensity) * saturate(density);
                // aged milky residual everywhere the crest is non-zero, decaying away from the peak.
                float aged = pow(c, max(_WhitecapCollapseRate, 0.05));
                // the cap is born dense on the crest, aging into milky residual — take the stronger of the two.
                return saturate(max(newborn, aged * saturate(density)));
            }

            // ====================================================================================================
            // THE SHARED WAVE FIELD — the HLSL twin of WaveMath.Sample (ADR 0018 §(4), Arc B1).
            // A line-by-line transcription of the C# reference (Core/Environment/WaveMath.cs `Sample`,
            // mirrored headless by WaveFieldBridge.ShaderTwinSample — change one, change ALL in the same PR),
            // reading the packed globals the WaveFieldBridge publishes (see the _WaveTrain* declarations).
            // theta = k*(dir.worldPos) + phi: the phi already carries the advancing time (accumulated in C#
            // DOUBLE by the shared WaveFieldAnimator and wrapped to [0, 2pi) before the float cast), so the
            // position math here is plain float (world coords are small) and NO time uniform exists. The
            // shader never re-derives the phase speed — dispersion lives in C# only.
            //   worldXY   — the sample position (pass it PIXELIZED so the field reads as pixel art, §3).
            //   freqScale — a VISUAL wavelength scale on k (the legacy _OceanSwellScale mapping; 1 = the
            //               field's TRUE wavelengths — what the hull rocks on).
            //   height    — surface offset (m) about the tide level (sharpened sine, narrow crests over
            //               broad troughs). col.rgb DRESSING only downstream — never depth/clip/_WaterLevel.
            //   slopeXY   — the ANALYTIC gradient of height (kept for twin completeness/parity; the B2 hull
            //               tilt reads the C# side of this same formula).
            //   crestF    — 0..1, the crest factor (height normalized by the amplitude envelope, sharpened):
            //               the whitecap driver. 0 through the troughs and on dead glass.
            //   primaryCos— cos(theta) of the DOMINANT (spectral-peak) train, whose slot arrives in
            //               _WaveFieldParams.w: NEGATIVE on the wave's FRONT face (this point crests next —
            //               foam FORMS), POSITIVE behind the crest (it just passed — foam FADES). The
            //               fore/aft asymmetry the whitecap lifecycle keys on.
            //               ⚠️ It used to be slot 0 unconditionally, which was right only because a flat
            //               weighting always puts the biggest train there. A spectrum moves the peak, and
            //               foam breaking on the face of a train that is no longer the big one is a defect
            //               with nothing red to show for it.
            // The loops over the trains and the marches are [loop], not [unroll]: laid out in full, in every copy of them,
            // they made a third of what the compiler has to work through. The bounds stay fixed all the same.
            // HLSL discipline: a FIXED bound of WAVE_MAX_TRAINS with the live count masked INSIDE
            // (NEVER [unroll] a runtime count — the #96 magenta trap); pow bases floored at 1e-6 because
            // HLSL pow(0, 0) is NaN on some GPUs (the deviation lives where cos(theta) ~ 0 — invisible).
            // ====================================================================================================
            // ==== TWIN B (begin): the fetch march, the breaker contour, the surf march and the bore, VERBATIM in HiddenHarboursFoamBufferAdvect.shader ====
            // ⚠️ WAVE_MAX_TRAINS is ONE HALF OF A SEAM. Its C# counterparts are
            // WaveTrains.MaxTrains, PackedWaveField.MaxTrains and the bridge's uniform push; they
            // move together in one commit or the hull rides a sea the shader is not drawing.
            #define WAVE_MAX_TRAINS 8

            // ==== WIND FETCH (ADR 0027 #1) — the HLSL twin of HiddenHarbours.Core.WaveFetch ==================
            // How far the wind has blown over open water before it reaches this position: march UPWIND over the
            // authored seabed, count how much of that reach was water, and scale the wave field's amplitude by
            // it. Lee shores go calm, exposed shores build — visible before it is felt, and (unlike every other
            // item on the realness pass) ALSO felt, because this envelope multiplies the field the hulls ride.
            //
            // ⚠️ FIXED iteration count, stated by the ADR as an implementation constraint rather than a
            // preference: WaterShaderCompileGuardTests guards the magenta class and [unroll] over a RUNTIME
            // bound is one of its known traps (the #96 magenta incident). The reach is tuned through the STEP
            // LENGTH (_WaveFetchParams.y), never by marching a variable number of steps. This constant is one
            // half of a seam — its C# counterpart is WaveFetch.MarchSteps; they move together in one commit.
            #define FETCH_MARCH_STEPS 24

            // The march's own quantization grid — ⚠️ DELIBERATELY NOT _PixelsPerUnit.
            //
            // Pixelize() divides by the MATERIAL property _PixelsPerUnit, which is an ART knob: the shipped
            // Water.mat sets it 24 and the presets set 12, so the Properties-block default of 32 never ships.
            // The C# twin cannot read a material, so if the march quantized through Pixelize the two sides
            // would snap to grids 4-8 cm apart per step. At a hard painted coast one side's step flips
            // wet->dry where the other's does not, the product accumulator shadows a different step count,
            // and the DRAWN lee boundary lands on a different line than the FELT one — precisely the
            // seen != felt split this item exists to close, reintroduced by a tuning knob.
            //
            // So the fetch march owns its grid, fixed at the PPU the project is actually locked to
            // (PixelPerfectCamera.assetsPPU = 32). Tuning the art knob can no longer move the lee.
            // This constant is one half of a seam: its C# counterpart is WaveFetch.PixelsPerUnit, pinned by
            // MarchPixelGrid_MatchesTheShader, the FETCH_MARCH_STEPS pattern.
            #define FETCH_MARCH_PPU 32.0

            // Twin: WaveFetch.Pixelize. floor(p*ppu)/ppu on the WORLD grid, so the fetch cannot crawl under
            // camera translation (the crawl law) and both sides march the same points.
            float2 FetchPixelize(float2 p)
            {
                return floor(p * FETCH_MARCH_PPU) / FETCH_MARCH_PPU;
            }

            // The model's own quantization (_WaveFetchParams2.y). ⚠️ DEFAULTS OFF, unlike the col.rgb layers:
            // this envelope is not drawn, it scales GEOMETRY that already-pixelized layers draw downstream, so
            // banding it would stair-step the surface the hull rides for no pixel-character gain. Deliberately
            // NO dither either (unlike RippleBandValue) — a dithered amplitude would have neighbouring pixels
            // of the sea riding different wave heights, and the C# hull twin cannot dither at all.
            // Twin: WaveFetch.Band01.
            float FetchBand01(float v01)
            {
                float bands = _WaveFetchParams2.y;
                if (bands < 2.0) return saturate(v01);
                float steps = bands - 1.0;
                // ⚠️ floor(x + 0.5), NOT round(): HLSL's round() is half-away-from-zero while C#'s
                // Mathf.Round is banker's rounding (half-to-EVEN), so an exact half-band input — which the
                // march reaches whenever the smoothstep saturates and the fraction lands on n/24 — would
                // pick ADJACENT bands on the two sides. Spelled identically in WaveFetch.Band01.
                return floor(saturate(v01) * steps + 0.5) / steps;
            }

            // Twin: WaveFetch.TrainEnvelope01. Wavelength selects amplitude growth only.
            float FetchTrainEnvelope01(float fetch01, float wavelength)
            {
                if (_WaveFetchParams.x <= 0.0 || fetch01 >= 1.0) return 1.0;
                float4 shape = _WaveFetchGrowth;
                float reach = FETCH_MARCH_STEPS * max(0.05, _WaveFetchParams.y);
                float u = saturate((wavelength - shape.x) / max(shape.y - shape.x, 1e-3));
                float curve = u > 0.0 ? pow(u, _WaveFetchGrowthPower) : 0.0;
                float needed = lerp(min(shape.z, reach), reach, curve);
                float floor = saturate(_WaveFetchParams.z)
                            * (1.0 - smoothstep(shape.x, max(shape.w, shape.x + 1e-3), wavelength));
                float growth = smoothstep(0.0, needed, FetchBand01(fetch01) * reach);
                float amplitude = lerp(floor, 1.0, growth);
                float strength = saturate(_WaveFetchParams.x / _WaveFetchFullStrength);
                return lerp(1.0, amplitude, strength);
            }

            float FetchDominantEnvelope01(float fetch01, float swellShelter)
            {
                float4 trains[8] = { _WaveTrain0, _WaveTrain1, _WaveTrain2, _WaveTrain3,
                                     _WaveTrain4, _WaveTrain5, _WaveTrain6, _WaveTrain7 };
                int dominant = clamp((int)(_WaveFieldParams.w + 0.5), 0, 7);
                if (_WaveSwell.x > 0.0 && dominant >= 6) return swellShelter;
                float k = trains[dominant].z;
                return FetchTrainEnvelope01(fetch01, k > 0.0 ? 6.28318530718 / k : 0.0);
            }

            // THE MARCH, written ONCE and instantiated against each stage's seabed sampler below — the same
            // two-instantiation pattern SeabedElevation/SeabedElevationLod already uses, and for the same
            // reason: the vertex stage has no derivatives, so it cannot call the implicit-LOD sampler.
            //
            // Land SHADOWS everything behind it: the accumulator is a PRODUCT of per-step wetness, not a count
            // of wet samples, so open water on the far side of an island is not fetch for this position. That
            // is also what keeps the loop branch-free with no early exit — the fixed [unroll] contract.
            // The wetness gate is a smoothstep over _WaveFetchParams2.x metres of depth, not a hard cutoff, so
            // the envelope cannot POP as the tide crosses a shoal (a discontinuity in the waves the hull rides,
            // arriving on the tide's schedule). Sample coords go through FetchPixelize — the march's OWN grid,
            // not the material's _PixelsPerUnit: the fetch must not crawl under camera translation (the crawl
            // law), and the C# twin, which cannot read a material, quantizes identically so both sides march
            // the same points regardless of how the art knob is tuned. Twin: WaveFetch.Fetch01.
            #define FETCH_MARCH_BODY(ELEV_FN)                                                          \
                float strength = saturate(_WaveFetchParams.x);                                         \
                if (strength <= 0.0) return 1.0;              /* OFF: not one texture tap */           \
                float2 upwind = _WaveFetchParams2.zw;                                                  \
                if (dot(upwind, upwind) < 1e-8) return 1.0;   /* dead calm / unpublished */            \
                float stepLen = max(_WaveFetchParams.y, 0.05);                                         \
                float band    = max(_WaveFetchParams2.x, 1e-3);                                        \
                float open = 0.0;                                                                      \
                float blocked = 1.0;                                                                   \
                [loop]                                                                                 \
                for (int fi = 1; fi <= FETCH_MARCH_STEPS; fi++)   /* FIXED bound — never a variable */ \
                {                                                                                      \
                    float2 fp = FetchPixelize(worldXY + upwind * (stepLen * fi));                       \
                    float fdepth = _WaterLevel - ELEV_FN(fp);                                          \
                    blocked *= smoothstep(0.0, band, fdepth);    /* land shadows everything beyond */  \
                    open += blocked;                                                                   \
                }                                                                                      \
                return open / FETCH_MARCH_STEPS;

            // FRAGMENT stage (implicit-LOD sampler).
            float FetchMarch01(float2 worldXY)    { FETCH_MARCH_BODY(SeabedElevation) }
            // VERTEX stage (explicit LOD 0 — _HeightTex has no mips, so the two read byte-identical
            // elevations and the displaced surface rides the SAME lee the fragment draws).
            float FetchMarch01Lod(float2 worldXY) { FETCH_MARCH_BODY(SeabedElevationLod) }

            // ==== BREAKING WAVES (ADR 0040) — the HLSL twin ==============================================
            // C# stays the PINNED REFERENCE (BreakerMath + BreakerContour, BreakerMathTests). Change one,
            // change both in the same PR — the WaveMath/WaveFetch discipline. Parity is held at a visual
            // epsilon and in ULP, never bit equality: two transcriptions of one formula cannot be made
            // bit-identical, and pretending otherwise is how a twin test starts lying.
            //
            // Twin: BreakerMath.MarchSteps. FIXED, because [unroll] over a RUNTIME bound is one of the
            // known magenta traps (WaterShaderCompileGuardTests). The reach is tuned through the STEP
            // LENGTH (_BreakerParams.x), never by marching a variable number of steps.
            #define SURF_MARCH_STEPS 16

            // Twin: BreakerMath.DepthAtEnvelope + MidEnvelopeFor. A lee shore's smaller wave carries
            // further in before it breaks, so the break line MOVES with the fetch envelope; the contour is
            // solved at three envelopes and read back piecewise here. A lee floor of 1 (fetch dialled off)
            // collapses to the single anchor, so the whole interpolation is a no-op in that case.
            float BreakerDepthAtEnv(float3 depths, float lee, float e)
            {
                if (lee >= 1.0 - 1e-4) return depths.x;
                float mid = (1.0 + lee) * 0.5;
                if (e >= mid) return lerp(depths.y, depths.x, saturate((e - mid) / max(1.0 - mid, 1e-4)));
                return lerp(depths.z, depths.y, saturate((e - lee) / max(mid - lee, 1e-4)));
            }

            // Twin: BreakerMath.Breaking01FromContour. The smooth break GATE — 1 where the water is
            // shallower than the break depth, 0 out past the gate's outer edge.
            // ⚠️ A GATE, never a scale on the whitewater age. It saturates at 1, which is correct for
            // "is it breaking" and fatal for "how long ago did it break" — the living-wake defect, one
            // level down. The age comes from the march below and nothing multiplies it by this.
            float SurfBreaking01(float depth, float fetchEnv)
            {
                if (_BreakerOuter.w < 0.5) return 0.0;          // this sea breaks nowhere (glass, or off)
                if (depth <= 0.0) return 0.0;                   // dry ground breaks nothing
                float lee = _BreakerDepths.w;
                float bd = BreakerDepthAtEnv(_BreakerDepths.xyz, lee, fetchEnv);
                if (bd <= 0.0) return 0.0;
                float od = max(BreakerDepthAtEnv(_BreakerOuter.xyz, lee, fetchEnv), bd + 1e-3);
                return 1.0 - smoothstep(bd, od, depth);        // shallower = more broken
            }

            // Twin: BreakerMath.MetersSinceBreakAlong. March back UPWAVE accumulating a running PRODUCT
            // of the gate — the WaveFetch land-shadow idiom, so the moment the march steps out of breaking
            // water nothing beyond it counts and a shorebreak never inherits an outer bar's dead foam
            // across a lagoon. Branch-free, which is what keeps the fixed [unroll] with no early exit.
            //
            // ⚠️ Linear in position with no clamp, threshold or posterize before the decay consumes it.
            // Deep inside the surf zone every gate is exactly 1, so the sum would sit on the march grid —
            // what supplies the sub-step fraction is the PARTIAL gate at the surf-zone boundary, which
            // exists only because the gate is a smoothstep. Measured, not argued:
            // BreakerWhitewaterAgeMeasurementTests holds 128 distinct ages against a sabotage arm's 29.
            //
            // Coords go through FetchPixelize — the march's own world grid (FETCH_MARCH_PPU), not the
            // material's _PixelsPerUnit — so the surf cannot crawl under camera translation and the C#
            // twin, which cannot read a material, marches the identical points.
            // Twin: BreakerMath.MarchSinceBreakAlong (ADR 0040 rev 3). ONE loop, BOTH integrals: the metres
            // (Σ contiguous·Δs, exactly the sum this march has always returned) and the SECONDS the bore has
            // been running (Σ contiguous·Δs/√(g·dᵢ), the bore speed at each tap's own depth). A second march
            // was refused; the partial gate at the surf-zone boundary supplies the sub-step fraction to both
            // — and for the clock that is what keeps a bore front off the 2 m grid (BreakerBoreTests: worst
            // neighbour increment 1.04x the smooth Δs/√(g·d) shipped, 4.22x under a hard gate).
            void SurfMarch(float2 worldXY, float2 travelDir, float fetchEnv, out float ageM, out float travelS)
            {
                ageM = 0.0;
                travelS = 0.0;
                if (_BreakerOuter.w < 0.5) return;              // breaks nowhere: not one tap
                float2 back = -travelDir;
                if (dot(back, back) < 1e-12) return;            // no heading, no bore
                back = normalize(back);
                float stepLen = max(_BreakerParams.x, 0.05);
                float g = max(_BreakerParams.z, 0.0);
                float contiguous = 1.0;
                float age = 0.0;
                float seconds = 0.0;
                [loop]
                for (int si = 1; si <= SURF_MARCH_STEPS; si++)  // FIXED bound — never a variable
                {
                    float2 sp = FetchPixelize(worldXY + back * (stepLen * si));
                    float sdepth = _WaterLevel - SeabedElevation(sp);
                    contiguous *= SurfBreaking01(sdepth, fetchEnv);
                    age += contiguous;
                    float bore = sqrt(g * max(sdepth, 0.02));   // BreakerMath.MinDepthMeters floor
                    seconds += bore > 1e-6 ? contiguous / bore : 0.0;
                }
                ageM = stepLen * age;
                travelS = stepLen * seconds;
            }

            // Twin: BreakerMath.MetersSinceBreakAlong — the metres alone, through the same loop.
            float SurfAgeMeters(float2 worldXY, float2 travelDir, float fetchEnv)
            {
                float ageM, travelS;
                SurfMarch(worldXY, travelDir, fetchEnv, ageM, travelS);
                return ageM;
            }

            // Twin: BreakerMath.WhitewaterEnergy01. exp(-t/tau) on a REAL clock: the age is the marched
            // DISTANCE past the break line divided by the bore's own shallow-water speed sqrt(g*d). The
            // distance is geometry and the speed is physics, so retuning tau moves the whole streak
            // instead of choosing which flat shade it draws in.
            float SurfWhitewater01(float ageMeters, float depth)
            {
                float d = max(depth, 0.02);                     // BreakerMath.MinDepthMeters
                float bore = sqrt(max(_BreakerParams.z, 0.0) * d);
                if (bore <= 1e-6) return 0.0;
                float tau = max(_BreakerParams.y, 1e-3);
                return exp(-(max(ageMeters, 0.0) / bore) / tau);
            }

            // Twin: BreakerMath.WhitewaterByTravel01 - the whitewater by the seconds the bore has actually
            // RUN (the march's travel integral), not by its metres over the LOCAL speed, which at the wet
            // edge is near zero and pronounces every wash dead before the sand. The run-up rides this;
            // the drawn sheet blends toward it only as the run-up dial comes up (today's sheet at 0).
            float SurfWhitewaterByTravel01(float travelS)
            {
                float tau = max(_BreakerParams.y, 1e-3);
                return exp(-max(travelS, 0.0) / tau);
            }

            // ==== THE BORE (ADR 0040 rev 3): one crest at a time — twins of BreakerMath's bore functions ====
            // Nothing here is accumulated, reconstructed or saved: the bore's phase is the field's PUBLISHED
            // phase at the break line, read FORWARD at minus the travel time the march just integrated
            // (sampling the published trains at a negative time is legal — the animator bakes the travel
            // into _WavePhases and the shader samples at t = 0, so t = -tau is the same field tau seconds
            // ago). No _Time anywhere in it: the bore advances because the bridge advances the phases.

            // The dominant train's angular frequency, from the packed wave number and the field's gravity:
            // omega = k * c = k * sqrt(g/k) = sqrt(g*k) (the deep-water dispersion relation WaveTrain's
            // constructor carries; the period is conserved through shoaling, so this is the bore's beat on
            // every depth). Twin: 2*pi / BreakerMath.PeriodSeconds.
            float SurfBoreOmega()
            {
                float4 trains[WAVE_MAX_TRAINS] = { _WaveTrain0, _WaveTrain1, _WaveTrain2, _WaveTrain3,
                                                   _WaveTrain4, _WaveTrain5, _WaveTrain6, _WaveTrain7 };
                int dominant = clamp((int)(_WaveFieldParams.w + 0.5), 0, WAVE_MAX_TRAINS - 1);
                float k = max(trains[dominant].z, 1e-6);
                return sqrt(max(_BreakerParams.z, 0.0) * k);
            }

            // Twin: BreakerMath.BorePhaseDegrees(train, breakLinePoint, travelSeconds, freqScale) — degrees
            // in [0, 360). The published phase FALLS with time (theta = k*(d*pos) - omega*t + phi), so the
            // phase tau seconds AGO is theta + omega*tau. 90 degrees is the crest — the bore's FRONT — because
            // the field's profile is (1 + sin theta)/2. freqScale is the DRAWN scale (_OceanSwellScale /
            // 0.025), applied to the position exactly as the C# does, so the bore leaves the break line with
            // the crest the eye sees arrive there.
            float SurfBorePhaseDeg(float2 breakLinePoint, float travelS, float freqScale)
            {
                float4 trains[WAVE_MAX_TRAINS] = { _WaveTrain0, _WaveTrain1, _WaveTrain2, _WaveTrain3,
                                                   _WaveTrain4, _WaveTrain5, _WaveTrain6, _WaveTrain7 };
                float phis[WAVE_MAX_TRAINS] = { _WavePhases.x,  _WavePhases.y,  _WavePhases.z,  _WavePhases.w,
                                                _WavePhases2.x, _WavePhases2.y, _WavePhases2.z, _WavePhases2.w };
                int dominant = clamp((int)(_WaveFieldParams.w + 0.5), 0, WAVE_MAX_TRAINS - 1);
                float k = trains[dominant].z;
                float fs = max(freqScale, 1e-3);
                float theta = k * dot(trains[dominant].xy, breakLinePoint * fs) + phis[dominant]
                            + SurfBoreOmega() * max(travelS, 0.0);
                float deg = theta * 57.29577951;
                return deg - 360.0 * floor(deg / 360.0);
            }

            // Twin: BreakerMath.BoreClockPoint - where the bore's clock reads the field: the break-line point
            // pulled toward the field's origin by the refraction (_BreakerRefract.x). At 1 the phase's position
            // term is gone: the bore's phase is the field's phase plus the shore-normal travel time, so every
            // point of a beach is reached together and nothing runs ALONG the shore (a refracted crest lies on
            // the depth contours). At 0 (unpublished) it is the break-line point, the offshore heading.
            float2 SurfBoreClockPoint(float2 breakLinePoint)
            {
                return breakLinePoint * (1.0 - saturate(_BreakerRefract.x));
            }

            // Twin: BreakerMath.BorePhaseJitterDegrees - a small STATIC alongshore offset (degrees) so the
            // refracted wash is not a ruler line. A function of position only: it can never travel.
            float SurfBoreJitterDeg(float2 breakLinePoint)
            {
                float amplitude = max(_BreakerRefract.y, 0.0);
                float wavelength = _BreakerRefract.z;
                if (amplitude <= 0.0 || wavelength <= 1e-3) return 0.0;
                float w = 6.28318530718 / wavelength;
                return amplitude * sin(breakLinePoint.x * w) * cos(breakLinePoint.y * w);
            }

            // Twin: BreakerMath.BoreClockPhaseDegrees - the phase the bore, its sheet and its run-up ride.
            float SurfBoreClockPhaseDeg(float2 breakLinePoint, float travelS, float freqScale)
            {
                float deg = SurfBorePhaseDeg(SurfBoreClockPoint(breakLinePoint), travelS, freqScale)
                          + SurfBoreJitterDeg(breakLinePoint);
                return deg - 360.0 * floor(deg / 360.0);
            }

            // Twin: BreakerMath.BorePulse01 — a SMOOTH periodic hump peaking at the front (90 degrees),
            // ((1 + sin theta)/2)^sharpness. sharpness <= 0 returns exactly 1: no pulse, the steady state.
            float SurfBorePulse01(float phaseDeg, float sharpness)
            {
                if (sharpness <= 0.0) return 1.0;
                float s = (sin(phaseDeg * 0.01745329252) + 1.0) * 0.5;
                return pow(saturate(s), sharpness);
            }

            // Twin: BreakerMath.SecondsSinceTheCrest — how long ago the crest that owns this bore passed
            // the break line, counted back from the bore's own birth: Repeat(90 - phase, 360)/360 * T.
            float SurfSecondsSinceCrest(float phaseDeg, float periodS)
            {
                float d = 90.0 - phaseDeg;
                d = d - 360.0 * floor(d / 360.0);
                return d / 360.0 * max(periodS, 0.0);
            }

            // Twin: BreakerMath.SignedSecondsFromCrest - positive behind the front, negative ahead of it,
            // in (-T/2, T/2]: the coordinate the travelling anatomy measures the lip, barrel and pocket on.
            float SurfSignedSecondsFromCrest(float phaseDeg, float periodS)
            {
                float d = 90.0 - phaseDeg + 180.0;
                d = d - 360.0 * floor(d / 360.0) - 180.0;
                return d / 360.0 * max(periodS, 0.0);
            }

            // Twin: BreakerMath.BoreSheet01. The SHEET is born at the front and ages behind it on the
            // whitewater's own seconds (_BreakerParams.y) - one decay law for "how far" and "how long ago".
            float SurfBoreSheet01(float phaseDeg, float periodS)
            {
                float tau = max(_BreakerParams.y, 1e-3);
                return exp(-SurfSecondsSinceCrest(phaseDeg, periodS) / tau);
            }

            // Twin: WaveMath.Sample(pos*fs, -timeBack, field).CrestFactor — the field's crest factor at a
            // position TIME-SHIFTED into the past. The same eight-train unrolled loop WaveFieldSample runs
            // (height + crest factor only, no slope), with each train's phase advanced by its own omega =
            // sqrt(g*k) (unscaled k: the drawn scale changes the wavelength on screen, never the beat).
            // ⚠ COST: this is a tenth train-loop call site per pixel (WaveFieldCostReport counts it), paid
            // only where the surf is alive and _BreakerBore.y > 0.
            struct FetchFactors
            {
                float4 low;
                float4 high;
            };
            float FetchSlotFactor(float fetch01, float k)
            {
                return FetchTrainEnvelope01(fetch01, k > 0.0 ? 6.28318530718 / k : 0.0);
            }
            FetchFactors FetchFactorsFrom(float fetch01, float swellShelter)
            {
                FetchFactors f;
                f.low = float4(FetchSlotFactor(fetch01, _WaveTrain0.z), FetchSlotFactor(fetch01, _WaveTrain1.z),
                               FetchSlotFactor(fetch01, _WaveTrain2.z), FetchSlotFactor(fetch01, _WaveTrain3.z));
                f.high = float4(FetchSlotFactor(fetch01, _WaveTrain4.z), FetchSlotFactor(fetch01, _WaveTrain5.z),
                                FetchSlotFactor(fetch01, _WaveTrain6.z), FetchSlotFactor(fetch01, _WaveTrain7.z));
                if (_WaveSwell.x > 0.0) f.high.zw = swellShelter.xx;
                return f;
            }
            float FetchFactorAt(FetchFactors f, int i)
            {
                int j = i & 3;                      // HLSL evaluates both sides of ?: -- keep both reads in range
                return i < 4 ? f.low[j] : f.high[j];
            }


            float WaveFieldSampleAt(float2 worldXY, float freqScale, float fetchEnv, float timeBack, FetchFactors fetch)
            {
                float4 trains[WAVE_MAX_TRAINS] = { _WaveTrain0, _WaveTrain1, _WaveTrain2, _WaveTrain3,
                                                   _WaveTrain4, _WaveTrain5, _WaveTrain6, _WaveTrain7 };
                float phis[WAVE_MAX_TRAINS] = { _WavePhases.x,  _WavePhases.y,  _WavePhases.z,  _WavePhases.w,
                                                _WavePhases2.x, _WavePhases2.y, _WavePhases2.z, _WavePhases2.w };
                int count = (int)(_WaveFieldParams.x + 0.5);
                float p = max(_WaveFieldParams.y, 1.0);
                // Twin: BreakerMath.BoreBirthEnergy01 - the height at the crest's passage against the
                // DOMINANT's own amplitude (a total-normalized crest factor can never birth a full bore
                // in a many-train sea; measured ~0.1 on the shot sea).
                int dominant = clamp((int)(_WaveFieldParams.w + 0.5), 0, WAVE_MAX_TRAINS - 1);
                float dominantAmp = max(trains[dominant].w, 1e-6);
                float fs = max(freqScale, 1e-3);
                float g = max(_BreakerParams.z, 0.0);
                float height = 0.0;
                [loop]
                for (int i = 0; i < WAVE_MAX_TRAINS; i++)          // FIXED bound; the count masks inside
                {
                    float amplitude = trains[i].w;
                    if (_WaveSwell.x > 0.0) amplitude *= FetchFactorAt(fetch, i);
                    if (i < count && amplitude > 0.0)
                    {
                        float k = trains[i].z;
                        float theta = k * fs * dot(trains[i].xy, worldXY) + phis[i] + sqrt(g * k) * timeBack;
                        float s = (sin(theta) + 1.0) * 0.5;
                        height += amplitude * (2.0 * pow(max(s, 1e-6), p) - 1.0);
                    }
                }
                if (_WaveSwell.x <= 0.0) height *= saturate(fetchEnv);
                return saturate(height / dominantAmp);
            }

            // Twin: BreakerMath.BoreBirthEnergy01 — how big a crest this bore was born from: the field's
            // crest factor at the break line when THAT crest passed it (the bore's birth, minus the time
            // since its crest), blended toward 1 by the set strength. A lone train reads exactly 1.
            float SurfBoreBirth01(float2 breakLinePoint, float travelS, float phaseDeg, float periodS,
                                  float freqScale, float fetchEnv, FetchFactors fetch)
            {
                float setStrength = saturate(_BreakerBore.y);
                if (setStrength <= 0.0) return 1.0;
                float back = max(travelS, 0.0) + SurfSecondsSinceCrest(phaseDeg, periodS);
                float crest = saturate(WaveFieldSampleAt(breakLinePoint, freqScale, fetchEnv, back, fetch));
                return lerp(1.0, crest, setStrength);
            }

            // Twin: BreakerMath.RunUpMeters — Hunt (1959): R = coefficient * xi * H, xi clamped at the law's
            // measured 2.3, capped at the drawn-edge ceiling, scaled by what is left of the bore and pulsing
            // with it. Metres of LEVEL, applied to the same local foam-only depth the swash moves.
            float SurfRunUpMeters(float standingAtBreak, float alive, float xi, float bore)
            {
                float coefficient = max(_BreakerBore.z, 0.0);
                float cap = max(_BreakerBore.w, 0.0);
                if (coefficient <= 0.0 || cap <= 0.0) return 0.0;
                float x = clamp(xi, 0.0, 2.3);                  // BreakerMath.HuntIribarrenLimit
                float reach = coefficient * x * max(standingAtBreak, 0.0);
                return min(cap, reach) * saturate(alive) * saturate(bore);
            }

            // Twin: BreakerMath.BoreFrontSlope — the derivative of the bore's own height profile
            // H * pulse(psi) along the travel direction: d pulse/d psi = p*s^(p-1)*cos(psi)/2 with
            // s = (1 + sin psi)/2, and the phase advances along the path at omega / sqrt(g*d) — the clock's
            // own rate. This is the FACE the relief light and the sun's shade could not see before (register
            // row 1: "the light cannot see a crash"). Metres of rise per metre; 0 with no pulse.
            float SurfFrontSlope(float phaseDeg, float sharpness, float frontHeightM, float boreSpeed, float omega)
            {
                if (sharpness <= 0.0 || frontHeightM <= 0.0 || boreSpeed <= 1e-6) return 0.0;
                float rad = phaseDeg * 0.01745329252;
                float s = (sin(rad) + 1.0) * 0.5;
                if (s <= 1e-6) return 0.0;
                float dPulse = sharpness * pow(s, sharpness - 1.0) * cos(rad) * 0.5;
                return frontHeightM * dPulse * (omega / boreSpeed);
            }

            float SwellBasinTransmission(float2 p, float4 bounds)
            {
                if (bounds.z <= 0.0 || bounds.w <= 0.0) return 1.0;
                float distance = max(abs(p.x - bounds.x) - bounds.z, abs(p.y - bounds.y) - bounds.w);
                float t = saturate(distance / max(_WaveSwellFeather, 1e-3));
                return t * t * (3.0 - 2.0 * t);
            }
            // The harbour keeps a share of the swell (x), over its own feather (y, 0 = the basins' one):
            // SwellShelterSettings.HarbourTransmissionAt, line for line. Share 0 is the glass basin exactly.
            float SwellHarbourTransmission(float2 p)
            {
                float4 b = _WaveSwellHarbour;
                if (b.z <= 0.0 || b.w <= 0.0) return 1.0;
                float distance = max(abs(p.x - b.x) - b.z, abs(p.y - b.y) - b.w);
                float feather = _WaveSwellHarbourShelter.y > 0.0 ? _WaveSwellHarbourShelter.y : _WaveSwellFeather;
                float t = saturate(distance / max(feather, 1e-3));
                float open = t * t * (3.0 - 2.0 * t);
                float share = saturate(_WaveSwellHarbourShelter.x);
                return (share <= 0.0 || open >= 1.0) ? open : share + (1.0 - share) * open;
            }
            // Stage C transmission: a swell cannot regrow in the shadow of land.
            #define SWELL_MARCH_BODY(ELEV_FN) \
                if (_WaveSwell.x <= 0.0) return 1.0; \
                float transmission = SwellHarbourTransmission(worldXY) \
                                   * SwellBasinTransmission(worldXY, _WaveSwellCove); \
                if (transmission <= 0.0) return 0.0; \
                [loop] for (int si = 1; si <= FETCH_MARCH_STEPS; si++) \
                { \
                    float2 p = FetchPixelize(worldXY + _WaveSwell.yz * (_WaveSwell.w * si)); \
                    transmission *= smoothstep(0.0, _WaveSwellBand, _WaterLevel - ELEV_FN(p)); \
                } \
                return transmission;
            float SwellShelter01(float2 worldXY) { SWELL_MARCH_BODY(SeabedElevation) }
            float SwellShelter01Lod(float2 worldXY) { SWELL_MARCH_BODY(SeabedElevationLod) }
            // ==== TWIN B (end) ====

            // The depth the DRAWN EDGE asks the break gate at. Same BreakerMath.MinDepthMeters pin the
            // surf block already uses when it projects a dry fragment back to the waterline (l.4618):
            // the edge is a SHORE quantity, and asking the gate at the fragment’s own depth is what cut
            // the drawn water in two at a corner (2026-09-13; see the wet-edge block).
            // ⚠️ Deliberately OUTSIDE the TWIN B region above. HiddenHarboursFoamBufferAdvect.shader
            // copies that region byte-for-byte (BreakerDepositTests pins it), and the advect pass draws no
            // water edge, so a define added inside the twin costs the advect shader a mandatory edit and
            // buys it nothing. The drawn edge is this shader’s alone; its reference depth lives here.
            #define SURF_EDGE_REF_DEPTH 0.02

            // Twin: BreakerMath.SheetSweepDelaySeconds - how long after its crest the sheet's front reaches a pixel
            // shoreX metres seaward of the still waterline (negative up the sand): in from _SurfSheetSweepFromMetres
            // to the line at _SurfSheetSweepMps, then up the sand at _SurfSheetSweepUpMps (0 = the band's speed).
            // _SurfSheetSweepMps 0 = no sweep: 0 everywhere, the sheet as born. Outside TWIN B for the same reason
            // as the define above: the advect pass reads its own copy of the sweep from _HHSurfDepositSweep.
            float SurfSheetSweepDelay(float shoreX)
            {
                if (_SurfSheetSweepMps <= 0.001) return 0.0;
                if (shoreX >= 0.0) return max(_SurfSheetSweepFromMetres - shoreX, 0.0) / _SurfSheetSweepMps;
                float up = (_SurfSheetSweepUpMps > 0.001) ? _SurfSheetSweepUpMps : _SurfSheetSweepMps;
                return -shoreX / up;
            }

            // The direction whose land shadow sets the surf's envelope: the swell's march when the dominant
            // train is the swell, the wind's otherwise. Unit, or zero when neither is published.
            float2 BoreLeeShadowDir()
            {
                int dominant = clamp((int)(_WaveFieldParams.w + 0.5), 0, 7);
                float2 d = (_WaveSwell.x > 0.0 && dominant >= 6) ? _WaveSwell.yz : _WaveFetchParams2.zw;
                float len2 = dot(d, d);
                return len2 > 1e-8 ? d * rsqrt(len2) : float2(0.0, 0.0);
            }

            // The drawn edge's lee fade: the run-up's share of the edge grows from 0 where the break depth
            // first reaches the edge's reference depth to 1 at _BoreLeeFade.y metres. 0 (unpublished) = 1.
            float BoreEdgeLeeFade01(float fetchEnv)
            {
                float fadeDepth = _BoreLeeFade.y;
                if (fadeDepth <= SURF_EDGE_REF_DEPTH) return 1.0;
                float bd = BreakerDepthAtEnv(_BreakerDepths.xyz, _BreakerDepths.w, fetchEnv);
                return smoothstep(SURF_EDGE_REF_DEPTH, fadeDepth, bd);
            }

            // Twin: WaterSurface.DrawnPulseBirth01 - the birth the DRAWN pulse (the run-up, the drawn edge, the
            // face) is scaled by. The since-crest read (SurfBoreBirth01) changes owner AT the front, where the
            // pulse peaks at 1: the run-in up to a front is scaled by the crest before it, the drain after it by
            // the new one, so in a lull the edge jumped from the last set wave's reach to the small new one's in
            // one frame - the snap-back, and where that front crossed the waterline a notch racing along the
            // shore (owner clip review 2026-11-15: "remove any jaggedness"; "the in is great, the return/pull is
            // jarring"). The run-in is kept exactly (ahead of half a period, the since-crest birth, unread). Behind
            // the front the drain starts from the reach the run-in got (previousBirth, the crest one period
            // earlier) and eases to the new crest's birth by half a period, where the pulse is 0. Pure time.
            float SurfDrawnBoreBirth01(float sinceCrestBirth, float previousBirth, float phaseDeg, float periodS)
            {
                float halfS = max(periodS, 0.0) * 0.5;
                float sinceS = SurfSecondsSinceCrest(phaseDeg, periodS);
                if (halfS <= 1e-4 || sinceS >= halfS) return sinceCrestBirth;
                float u = sinceS / halfS;
                return lerp(previousBirth, sinceCrestBirth, u * u * (3.0 - 2.0 * u));
            }

            // Posterize the surf like every other band here, dithering the step edges off the same
            // world-locked Bayer cell the foam edge and the ripple bands use. Smooth surf reads as
            // airbrushed 3D; hard steps read as banding; dithered steps read as pixel art.
            // Twin: BreakerMath.Iribarren. The surf-similarity number xi = tanB / sqrt(H0/L0) — the one
            // dimensionless number that decides what KIND of breaker a place makes. tanB comes from the
            // painted bed's own gradient (SeabedSlopeMag, which this shader already derives for the
            // shore cosmetics), so the classification reads the same height map everything else does.
            float SurfIribarren(float2 worldXY)
            {
                float h0 = max(_BreakerParams.w, 0.0);
                float l0 = max(_BreakerAnatomy.x, 1e-3);
                float steepness = max(h0 / l0, 1e-6);
                return SeabedSlopeMag(worldXY) / sqrt(steepness);
            }

            // Twin: BreakerMath.PlungingWeight01. ClassFor's hard table, softened into a weight so the
            // anatomy fades instead of snapping along a contour as the sampled bed gradient crosses a
            // threshold. WARNING: this widens NOTHING — at the band's centre it agrees with the hard
            // classification exactly, and it is 0 wherever the table says spilling. Barrels appear only
            // where the bathymetry earns them, and no knob in this shader can change that.
            float SurfPlunging01(float xi)
            {
                float spilling = max(_BreakerAnatomy.z, 0.0);
                float plunging = max(spilling + 1e-3, _BreakerAnatomy.w);
                // STRADDLING each threshold, not starting at it: the half-weight crossing has to land on
                // Battjes' number or the softening has quietly moved the classification. (It did, in the
                // first version — ξ 0.641 against a published 0.5, caught by the C# side's own test.)
                float half = (plunging - spilling) * 0.05;
                float risingIn = smoothstep(spilling - half, spilling + half, xi);
                float fallingOut = smoothstep(plunging - half, plunging + half, xi);
                return saturate(risingIn * (1.0 - fallingOut));
            }

            float SurfBandValue(float v01, float bay)
            {
                float bands = _SurfBands;
                if (bands < 2.0) return saturate(v01);
                float steps = bands - 1.0;
                float dithered = saturate(v01) + (bay - 0.5) * (saturate(_SurfBandDither) / max(steps, 1.0));
                return floor(saturate(dithered) * steps + 0.5) / steps;
            }

            // ---- SHORE WAVES: how far a train has turned to meet the shore here ------------------------------
            // The field (ShoreWaveField.cs) holds metres offshore (negative inland) and its gradient over the
            // _HeightTex rect. Returns the turned share: _ShoreWaveBend at and inside the shoreline, easing to
            // 0 by _ShoreWaveReach metres out, 0 off the rect and 0 with no field bound (then the trains run
            // exactly as before). LOD 0 so the vertex stage reads the same field. VISUAL only (rule 5).
            float ShoreWaveTurn(float2 worldXY, out float metresOffshore, out float2 offshoreGradient)
            {
                metresOffshore = 0.0;
                offshoreGradient = float2(0.0, 0.0);
                if (_ShoreWaveOn <= 0.0 || _ShoreWaveBend <= 0.0) return 0.0;
                float2 uv = (worldXY - _HeightWorldMin.xy) / max(_HeightWorldSize.xy, float2(1e-3, 1e-3));
                if (any(uv < 0.0) || any(uv > 1.0)) return 0.0;
                float4 field = SAMPLE_TEXTURE2D_LOD(_ShoreWaveTex, sampler_ShoreWave_linear_clamp, uv, 0);
                metresOffshore = field.r;
                offshoreGradient = field.gb;
                return saturate(_ShoreWaveBend) * (1.0 - smoothstep(0.0, max(_ShoreWaveReach, 1e-3), field.r));
            }

            // ---- SHORE WHITECAPS: how the wind caps and storm streaks meet the shore ----------------------------
            // Twin of WhitecapShoreMath.cs (change both in the same commit). Reads the same field as ShoreWaveTurn.
            // keep: the share of the cap/streak opacity kept, 1 - _ShoreCapFade at and inside the shoreline,
            // easing back to 1 by _ShoreWaveReach metres out. Returns the share of the streak texture taken
            // from the crest-line basis (streaks along the shore contours, as the turned crests run); it fades
            // where the field's gradient collapses (the ridge between two shores, sheltered water behind a
            // headland), so the streaks thin and swing back to the wind there instead of flipping. Both dials 0,
            // no field bound or off the rect: keep 1 and share 0 before the field is read, so the caps and
            // streaks draw exactly as before. VISUAL only (rule 5): no depth, height, sim or save is touched.
            #define SHORE_CAP_GRADIENT_LO 0.3
            #define SHORE_CAP_GRADIENT_HI 0.8
            #define SHORE_CAP_ANGLE_BINS 16.0
            #define SHORE_CAP_TWO_PI 6.28318548
            float ShoreCapShare(float2 worldXY, out float keep, out float2 offshoreDir)
            {
                keep = 1.0;
                offshoreDir = float2(0.0, 1.0);
                if (_ShoreWaveOn <= 0.0 || (_ShoreCapFade <= 0.0 && _ShoreCapAlign <= 0.0)) return 0.0;
                float2 uv = (worldXY - _HeightWorldMin.xy) / max(_HeightWorldSize.xy, float2(1e-3, 1e-3));
                if (any(uv < 0.0) || any(uv > 1.0)) return 0.0;
                float4 field = SAMPLE_TEXTURE2D_LOD(_ShoreWaveTex, sampler_ShoreWave_linear_clamp, uv, 0);
                float nearShore = 1.0 - smoothstep(0.0, max(_ShoreWaveReach, 1e-3), field.r);
                keep = 1.0 - saturate(_ShoreCapFade) * nearShore;
                float gl = length(field.gb);
                offshoreDir = field.gb / max(gl, 1e-4);
                return saturate(_ShoreCapAlign) * nearShore * smoothstep(SHORE_CAP_GRADIENT_LO, SHORE_CAP_GRADIENT_HI, gl);
            }

            // The caps and streaks pass through the foam sheet's threshold, so DIMMING them by a share removes
            // nearly all of them at once. Both shore effects therefore work by AREA: a fixed world noise of
            // ~7 m blobs picks which streaks stay (ShoreCapThin) and which have turned (ShoreCapDissolve), so the
            // number of streaks follows the share smoothly and each streak keeps its own look.
            // Twins: WhitecapShoreMath.Thin / Dissolve.
            #define SHORE_CAP_BLOB_SCALE 0.15
            #define SHORE_CAP_EDGE_SOFT 0.12
            float ShoreCapNoise(float2 worldXY, float salt)
            {
                // Value noise bunches toward 0.5; spread it toward an even 0..1 (the triangle's own CDF) so the
                // area a share picks follows the share instead of collapsing below a half.
                float v = ValueNoise(Pixelize(worldXY * SHORE_CAP_BLOB_SCALE + salt));
                return v < 0.5 ? 2.0 * v * v : 1.0 - 2.0 * (1.0 - v) * (1.0 - v);
            }

            // 1 where the blob noise n says this streak has taken the turned share s (0 = none, 1 = all).
            float ShoreCapDissolve(float n, float s)
            {
                if (s <= 0.0) return 0.0;
                if (s >= 1.0) return 1.0;
                return smoothstep(1.0 - s - SHORE_CAP_EDGE_SOFT, 1.0 - s + SHORE_CAP_EDGE_SOFT, n);
            }

            // The share of a streak kept: keep 1 keeps every streak exactly; lower keeps fewer, never dimmer.
            float ShoreCapThin(float n, float keep)
            {
                if (keep >= 1.0) return 1.0;
                return ShoreCapDissolve(n, keep);
            }

            // The two FIXED offshore directions either side of this one (SHORE_CAP_ANGLE_BINS round the full
            // turn) and the share of the second. The streak noise is sampled in those fixed bases and blended,
            // so the pattern never shears where the shore curves (a basis rotating per pixel would smear it).
            void ShoreCapBins(float2 offshoreDir, out float2 n0, out float2 n1, out float w)
            {
                float f = frac(atan2(offshoreDir.y, offshoreDir.x) / SHORE_CAP_TWO_PI) * SHORE_CAP_ANGLE_BINS;
                float k0 = floor(f);
                w = f - k0;
                float a0 = k0 * (SHORE_CAP_TWO_PI / SHORE_CAP_ANGLE_BINS);
                float a1 = a0 + SHORE_CAP_TWO_PI / SHORE_CAP_ANGLE_BINS;
                n0 = float2(cos(a0), sin(a0));
                n1 = float2(cos(a1), sin(a1));
            }

            // One march and one set of eight growth factors per pixel or vertex. Curvature and
            // convergence taps reuse those factors. The omitted spatial gradient is quantified in ADR 0018.
            // Shore waves: each train is cross-faded by ShoreWaveTurn into a copy whose phase runs along
            // -metresOffshore (crests on the contours of distance from shore, travelling in). Turn 0 reads
            // the straight sum bit for bit. The turn's own spatial gradient is omitted, like the fetch's.
            void WaveFieldSample(float2 worldXY, float freqScale, FetchFactors fetch,
                                 out float height, out float2 slopeXY, out float crestF, out float primaryCos)
            {
                height = 0.0;
                slopeXY = float2(0.0, 0.0);
                crestF = 0.0;
                primaryCos = 0.0;
                float shoreMetres;
                float2 shoreGradient;
                float turned = ShoreWaveTurn(worldXY, shoreMetres, shoreGradient);
                float straight = 1.0 - turned;

                float4 trains[WAVE_MAX_TRAINS] = { _WaveTrain0, _WaveTrain1, _WaveTrain2, _WaveTrain3,
                                                   _WaveTrain4, _WaveTrain5, _WaveTrain6, _WaveTrain7 };
                float phis[WAVE_MAX_TRAINS] = { _WavePhases.x,  _WavePhases.y,  _WavePhases.z,  _WavePhases.w,
                                                _WavePhases2.x, _WavePhases2.y, _WavePhases2.z, _WavePhases2.w };
                int count = (int)(_WaveFieldParams.x + 0.5);
                float p = max(_WaveFieldParams.y, 1.0);            // crest sharpening (>= 1, like the C# clamp)
                float totalAmp = _WaveFieldParams.z;
                // The SPECTRAL PEAK's slot, not slot 0. Under the flat weighting these are the same
                // train and .w publishes 0; once JONSWAP re-weights, the whitecap lifecycle must key
                // on the face of the biggest wave, not on whichever train happens to sit first.
                int dominant = (int)(_WaveFieldParams.w + 0.5);
                float fs = max(freqScale, 1e-3);

                [loop]
                for (int i = 0; i < WAVE_MAX_TRAINS; i++)          // FIXED bound; the count masks inside
                {
                    float amplitude = trains[i].w;
                    amplitude *= FetchFactorAt(fetch, i);
                    if (i < count && amplitude > 0.0)              // a dead/silent slot contributes nothing
                    {
                        float k = trains[i].z * fs;                // published k = 2pi/lambda, visually scaled
                        float theta = k * dot(trains[i].xy, worldXY) + phis[i];
                        float sinT = sin(theta);
                        float cosT = cos(theta);

                        float s = (sinT + 1.0) * 0.5;              // 0 in the trough .. 1 at the crest
                        float shaped = pow(max(s, 1e-6), p);       // pinch: narrow crest, broad trough
                        float straightAmp = amplitude * straight;  // x 1.0 exactly when nothing turned
                        height += straightAmp * (2.0 * shaped - 1.0);

                        // the ANALYTIC derivative (chain rule) of the height term — the C# reference's slope.
                        float slopeMag = straightAmp * p * pow(max(s, 1e-6), p - 1.0) * cosT * k;
                        slopeXY += slopeMag * trains[i].xy;

                        float faceCos = cosT;
                        [branch] if (turned > 0.0)
                        {
                            // The same train, phase along -metresOffshore: grad(theta) = -k grad(metres).
                            float thetaS = phis[i] - k * shoreMetres;
                            float cosS = cos(thetaS);
                            float sS = (sin(thetaS) + 1.0) * 0.5;
                            float turnedAmp = amplitude * turned;
                            height += turnedAmp * (2.0 * pow(max(sS, 1e-6), p) - 1.0);
                            slopeXY -= (turnedAmp * p * pow(max(sS, 1e-6), p - 1.0) * cosS * k) * shoreGradient;
                            faceCos = lerp(cosT, cosS, turned);
                        }

                        if (i == dominant) primaryCos = faceCos;   // the DOMINANT train's face sign (see doc)
                    }
                }

                // Each amplitude was limited inside the loop. The crest denominator stays unfetched.
                // Slope retains E times grad(h); ADR 0018 Stage B records the omitted gradient term.
                if (totalAmp > 1e-6)                               // WaveMath.GlassAmplitudeMeters guard
                    crestF = pow(saturate(height / totalAmp), p);
            }

            // The sample's outputs with no wave in them, for a caller that skips the sample.
            void WaveFieldStill(out float height, out float2 slopeXY, out float crestF, out float primaryCos)
            {
                height = 0.0; slopeXY = float2(0.0, 0.0); crestF = 0.0; primaryCos = 0.0;
            }

            // The sea one step to each side of this pixel (+x, -x, +y, -y), kept once worked out: the caustics'
            // focus, the caps' pinch foam and the drift lines ask at the same four points. hhTapStep is the step
            // they were taken at (0 = not yet), so two dials set apart still get their own samples.
            static float  hhTapStep = 0.0;
            static float4 hhTapH  = 0.0;   // heights
            static float4 hhTapSx = 0.0;   // slopes, x
            static float4 hhTapSy = 0.0;   // slopes, y
            void WaveFieldTaps(float2 worldXY, float stepM, float freqScale, FetchFactors fetch)
            {
                [branch] if (hhTapStep != stepM)
                {
                    float height, crestF, primaryCos;
                    float2 slope;
                    WaveFieldSample(Pixelize(worldXY + float2(stepM, 0.0)), freqScale, fetch, height, slope, crestF, primaryCos);
                    hhTapH.x = height; hhTapSx.x = slope.x; hhTapSy.x = slope.y;
                    WaveFieldSample(Pixelize(worldXY - float2(stepM, 0.0)), freqScale, fetch, height, slope, crestF, primaryCos);
                    hhTapH.y = height; hhTapSx.y = slope.x; hhTapSy.y = slope.y;
                    WaveFieldSample(Pixelize(worldXY + float2(0.0, stepM)), freqScale, fetch, height, slope, crestF, primaryCos);
                    hhTapH.z = height; hhTapSx.z = slope.x; hhTapSy.z = slope.y;
                    WaveFieldSample(Pixelize(worldXY - float2(0.0, stepM)), freqScale, fetch, height, slope, crestF, primaryCos);
                    hhTapH.w = height; hhTapSx.w = slope.x; hhTapSy.w = slope.y;
                    hhTapStep = stepM;
                }
            }

            // Scalar entry for field-only diagnostic passes; the runtime reuses the factors above.
            void WaveFieldSample(float2 worldXY, float freqScale, float fetch01,
                                 out float height, out float2 slopeXY, out float crestF, out float primaryCos)
            {
                WaveFieldSample(worldXY, freqScale, FetchFactorsFrom(fetch01, SwellShelter01(worldXY)), height, slopeXY, crestF, primaryCos);
            }

            // ---- whitecap LIFECYCLE on the REAL wave field (ADR 0018 B1): form -> BREAK -> fade ---------------
            // The trains-live re-key of WhitecapLifecycle() above — same tunables, but the crest now has a
            // POSITION, a DIRECTION and a LIFETIME (it advances with the train), so the foam visibly forms,
            // breaks, streaks and dies ON a travelling wave instead of gating on noise (the "foggy white
            // soup" fix at the root). Inputs: crest = the twin's crestFactor (0..1); primCos = the primary
            // train's face sign (negative = front face, the crest is arriving; positive = behind, it has
            // passed); density = FoamDensity() (the sea-state coupling, unchanged).
            // The legacy lifecycle tunables carry over, re-keyed:
            //   _WhitecapFormSharpness — how tightly the BREAKING band hugs the crest tip (higher = a
            //                            crisper, narrower break). Wind (_Roughness) lowers the band the
            //                            same way it lowers the cap threshold — a gale breaks more crests.
            //   _WhitecapPeakDensity   — applied by the CALLER to the break core (the newborn opacity).
            //   _WhitecapCollapseRate  — how fast the milky residual dies behind the crest (higher = a
            //                            shorter trailing tail).
            // Two outputs so the caller composites them differently (crisp core vs milky residual):
            //   breakCore — 0..1: the dense breaking cap at/approaching the crest tip (crisp, bright).
            //   residual  — 0..1: the aged milky remnant trailing BEHIND the crest (the caller's wind-aniso
            //               coord streaks it downwind — _FoamStreakStretch, reused).
            // col.rgb-only dressing — drives no depth/clip/_WaterLevel/sim (P1 integrity, rule 5).
            void WhitecapLifecycleWave(float crest, float primCos, float density,
                                       out float breakCore, out float residual)
            {
                float c = saturate(crest);
                float building = saturate(-primCos);   // 1 on the front face (the crest is arriving)
                float passed   = saturate(primCos);    // 1 behind the crest (it has passed)

                // BREAK: a tight band at the crest tip — crisp edges over the pixelized cap field, not a
                // wash. FormSharpness slides the band's lower edge toward the tip AND narrows it; wind
                // lowers it (rougher => more crests break), the capThr discipline reused.
                float breakLo = max(lerp(0.3, 0.8, saturate(_WhitecapFormSharpness))
                                    - saturate(_Roughness) * 0.35, 0.05);
                float breakHi = min(breakLo + lerp(0.3, 0.1, saturate(_WhitecapFormSharpness)), 1.0);
                float breaking = smoothstep(breakLo, breakHi, c);
                // FORM: on the FRONT face the foam whitens in early as the crest builds toward the break.
                float forming = smoothstep(breakLo * 0.5, breakLo, c) * building * 0.6;
                breakCore = saturate(max(breaking, forming) * saturate(density));

                // FADE: behind the crest the cap ages to milky residual, dying at the collapse rate.
                residual = saturate(pow(max(c, 1e-4), max(_WhitecapCollapseRate, 0.05))
                                    * passed * saturate(density));
            }

            // ---- caps on each wave's own crest (_CapCrest / _CapTear; twin: WhitecapCrestMath) ---------------
            // hn: the pixel's height over the summed train amplitude (0..1); primCos: >0 behind the crest;
            // field: the evolving wind-streaked cap field; soft: its threshold half-width. Returns the cap's
            // opacity and its age (0 newborn white .. 1 the water's own colour). The wind picks how many
            // crests break (the tear threshold falls from x to y as roughness climbs from z to w); a cap is
            // fresh on the crest and the front face, and leaves a thinner, older residual down the back.
            // WHERE A CAP BREAKS: the crest of the STEEP waves, read off the same trains, phases and fetch as
            // WaveFieldSample. The summed height against the summed amplitude is ruled by the long swell (most
            // of the amplitude, little of the steepness), so it nears 1 only on the one band where every train
            // lines up: caps drew one clustered band or, below that, everywhere. An AVERAGE of the trains does
            // the same (a few close trains beat, and their mean nears a crest only inside one group). So each
            // train's own unsharpened phase (sin, -1 trough .. 1 crest; the sharpening p only pinches the drawn
            // crest) is scaled by its steepness (fetched amplitude x k) against the steepest train's, and the
            // highest wins: 1 along the steepest waves' crests, less on gentler ones, the long swell's crest
            // barely counting. The torn cap field then breaks those crests into short, uneven caps that move
            // with them. faceCos is the winning train's face (positive = the back of its crest).
            // localAmp is the sea's own amplitude HERE: _WaveFieldParams.z is unfetched, and fetch-limited water
            // (most of the coast in a storm's wind) never stood high against it. Where the trains turn to the
            // shore the crest is the turned one, blended as WaveFieldSample blends it, so a cap stays on the crest
            // the eye sees (ShoreFade01 still ends the caps at the waterline). Twin: WhitecapCrestMath.SteepCrest.
            void WaveCapCrest(float2 worldXY, float freqScale, FetchFactors fetch,
                              out float crest, out float faceCos, out float localAmp, out float2 crestDir)
            {
                crestDir = float2(1.0, 0.0);   // the winning train's travel; its crest lies across it
                float4 trains[WAVE_MAX_TRAINS] = { _WaveTrain0, _WaveTrain1, _WaveTrain2, _WaveTrain3,
                                                   _WaveTrain4, _WaveTrain5, _WaveTrain6, _WaveTrain7 };
                float phis[WAVE_MAX_TRAINS] = { _WavePhases.x,  _WavePhases.y,  _WavePhases.z,  _WavePhases.w,
                                                _WavePhases2.x, _WavePhases2.y, _WavePhases2.z, _WavePhases2.w };
                int count = (int)(_WaveFieldParams.x + 0.5);
                float fs = max(freqScale, 1e-3);
                float steepest = 0.0;
                localAmp = 0.0;
                [loop]
                for (int i = 0; i < WAVE_MAX_TRAINS; i++)
                {
                    float amplitude = max(trains[i].w, 0.0) * FetchFactorAt(fetch, i);
                    if (i < count && amplitude > 0.0)
                    {
                        steepest = max(steepest, amplitude * trains[i].z * fs);
                        localAmp += amplitude;
                    }
                }
                float shoreMetres;
                float2 shoreGradient;
                float turned = ShoreWaveTurn(worldXY, shoreMetres, shoreGradient);
                // _CapLife.y: how much slower the foam falls behind its crest, less toward a storm (its own count)
                float hold = saturate(_CapLife.y) * (1.0 - smoothstep(_CapCrest.z, max(_CapCrest.w, _CapCrest.z + 1e-3),
                                                                      saturate(_Roughness)));
                crest = -1.0;
                faceCos = 0.0;
                [loop]
                for (int j = 0; j < WAVE_MAX_TRAINS; j++)
                {
                    float amplitude = max(trains[j].w, 0.0) * FetchFactorAt(fetch, j);
                    if (j < count && amplitude > 0.0 && steepest > 1e-6)
                    {
                        float k = trains[j].z * fs;
                        float theta = k * dot(trains[j].xy, worldXY) + phis[j];
                        float sinHere = sin(theta);
                        float cosHere = cos(theta);
                        [branch] if (turned > 0.0)
                        {
                            float thetaS = phis[j] - k * shoreMetres;   // the turned copy, as WaveFieldSample
                            float c = lerp(sin(theta), sin(thetaS), turned) * (amplitude * k / steepest);
                            if (c > crest) { crest = c; faceCos = lerp(cos(theta), cos(thetaS), turned); crestDir = trains[j].xy; }
                            sinHere = lerp(sinHere, sin(thetaS), turned);
                            cosHere = lerp(cosHere, cos(thetaS), turned);
                        }
                        else   // the open sea: the copy would weigh 0
                        {
                            float c = sinHere * (amplitude * k / steepest);
                            if (c > crest) { crest = c; faceCos = cosHere; crestDir = trains[j].xy; }
                        }
                        // THE FOAM STAYS BEHIND THE CREST (_CapLife.y; twin: WhitecapCrestMath.HeldCrest): since runs
                        // 0 at the crest, 2 in the trough, 4 at the next crest, and at hold 0 this is the sine itself.
                        // It meets the next crest's rise without a step, and its face stays the crest's back. 0 skips it.
                        [branch] if (hold > 0.0)
                        {
                            float since = cosHere >= 0.0 ? 1.0 - sinHere : 3.0 + sinHere;
                            float held = (1.0 - (1.0 - hold) * since) * (amplitude * k / steepest);
                            if (held > crest) { crest = held; faceCos = max(cosHere, saturate(since)); crestDir = trains[j].xy; }
                        }
                    }
                }
                // ONE TEAR LINE (_CapLife.x): the lips' field is laid along the winner's crest, so where the winner
                // changed the whole field turned and the cap was gone in a frame. Slot 0 runs down the ten minutes'
                // mean wind (WaveMemory), so its line hardly turns; the field is laid from the world's origin, and a
                // line that turns with each gust would slide every cap over the water. 0 keeps the winner's.
                [branch] if (_CapLife.x > 0.0)
                    crestDir = lerp(crestDir, trains[0].xy, saturate(_CapLife.x));
            }

            // The ordinary-weather face read's weight (twin: WaveFaceReadMath.LowRamp): in from roughness low.y to
            // low.z, back out by the building sea's full roughness (fullRough, _FaceRead.z: a storm keeps its own
            // dark read), times 1 + low.w while the sun is low (sunLow, SunGlitterGate).
            float WaveFaceLowRamp(float roughness, float4 low, float fullRough, float sunLow)
            {
                float zIn = max(low.z, low.y + 1e-3);
                return smoothstep(low.y, zIn, roughness) * (1.0 - smoothstep(zIn, max(fullRough, zIn + 1e-3), roughness))
                     * (1.0 + max(low.w, 0.0) * sunLow);
            }

            // The wind sets HOW MANY caps tear through (the threshold), never how faint they are: a cap drawn at a
            // fraction of its opacity is eaten whole by the one foam sheet's tear downstream. Past the onset
            // roughness z the caps come in over the first CAP_ON_SPAN of the z..w ramp at full strength.
            #define CAP_ON_SPAN 0.1
            // the local sea that first breaks, and breaks fully, as shares of _WhitecapOnsetAmp
            #define CAP_LOCAL_LO 0.1
            #define CAP_LOCAL_HI 0.2
            // the crest breaks' noise levels (about half the sea broken) and seed
            #define CAP_BREAK_LO 0.3
            #define CAP_BREAK_HI 0.7
            #define CAP_BREAK_SEED float2(17.3, 41.9)
            void CapOnCrest(float hn, float primCos, float field, float soft, float roughness,
                            out float cover, out float age01)
            {
                float span = max(_CapCrest.w - _CapCrest.z, 1e-3);
                float sea = smoothstep(_CapCrest.z, _CapCrest.z + span, roughness);
                float on = smoothstep(_CapCrest.z, _CapCrest.z + span * CAP_ON_SPAN, roughness);
                // a sea just breaking breaks only at its crests' tops; a storm sea far down their fronts, which
                // also keeps caps in a frame whose long storm crest lies just outside it
                float onset = saturate(lerp(_CapCrest.y, _CapCrestStorm, sea));
                // 0 at the onset, 1 a span above it
                float up = saturate((hn - onset) / max(_CapCrestSpan, 1e-3));
                float behind = saturate(primCos);
                float thr = lerp(_CapTear.x, _CapTear.y, sea);
                float torn = smoothstep(thr - soft, thr + soft, field);
                // the fresh cap: on the crest's top, its size growing with how far the crest stands up
                float fresh = torn * up * (1.0 - behind * up) * on;
                // the residual: the crest has passed; a thinner tear of the same field, half way down its back
                float tornOld = smoothstep(thr + soft, thr + soft * 3.0, field);
                float residual = tornOld * behind * smoothstep(onset * 0.5, max(onset, onset * 0.5 + 1e-3), hn)
                               * saturate(_CapTear.z) * on;
                cover = max(fresh, residual);
                // ages stay inside the walk's white-to-blue reach (w at most): a cap thins and dies by its
                // cover, never by walking through the darker-than-water deep stop
                age01 = fresh >= residual ? saturate(behind * 0.5 * _CapTear.w) : saturate(_CapTear.w);
            }

            // CREST LIPS (_CapLip / _CapLipShape; twin: WhitecapCrestMath.Lip). The caps above are the top of a
            // narrow crest band torn by the wind-streaked cap field: thin flakes all leaning the wind's way. A lip
            // is the whole of a wider band (x _CapLipShape.x), torn by a field laid ALONG the crest (lipField,
            // longer along it than across), its edges roughened by a share of the wind field (fine), so
            // neighbouring flakes join into short connected lips of different sizes. Its core is fresh white and
            // its foot older (z), it ages further once the crest has passed (w), and the residual down the back
            // walks on to twice the caps' reach, where the one foam sheet's age tear opens it into holes.
            #define CAP_LIP_FOOT 0.15   // the share of the band over which a lip's foot rounds in
            void CapLip(float hn, float primCos, float lipField, float fine, float soft, float roughness,
                        out float cover, out float age01)
            {
                float span = max(_CapCrest.w - _CapCrest.z, 1e-3);
                float sea = smoothstep(_CapCrest.z, _CapCrest.z + span, roughness);
                float on = smoothstep(_CapCrest.z, _CapCrest.z + span * CAP_ON_SPAN, roughness);
                float onset = saturate(lerp(_CapCrest.y, _CapCrestStorm, sea));
                float up = saturate((hn - onset) / max(_CapCrestSpan * _CapLipShape.x, 1e-3));
                float behind = saturate(primCos);
                // a building sea's lips come a little more readily (w), a storm's not at all: it has its own count
                float thr = lerp(_CapTear.x, _CapTear.y, sea) - _CapLip.w * (1.0 - sea);
                float f = lerp(lipField, fine, saturate(_CapLipShape.y));
                // GROWN AND BROKEN UP (_CapLife.z/.w; twin: WhitecapCrestMath.LifeField): the tear closes in by up to
                // z as the lip loses its height, so a cap grows from its thickest cells and breaks up back to them.
                [branch] if (_CapLife.z > 0.0 || _CapLife.w > 0.0)
                    f += (_CapLife.w - _CapLife.z * (1.0 - up)) * (1.0 - sea);
                // TAPERED LIPS (_CapLipTaper; twin: WhitecapCrestMath.LipShaped): every lip stood the whole band from
                // the onset up, so a row of them read as upright blunt teeth. Where the tearing field stands only
                // just over the tear (a flake's end, within y of it) the lip's height up the band is cut by up to
                // x, so its ends thin to a point and its thickness follows the field along the crest. x 0 skips it.
                [branch] if (_CapLipTaper.x > 0.0)
                    up *= 1.0 - saturate(_CapLipTaper.x) * (1.0 - saturate((f - thr) / max(_CapLipTaper.y, 1e-3)));
                // ENDS THAT THIN AND BREAK (_CapLipEnds; twin: WhitecapCrestMath.LipEnded): the taper above only
                // reached a flake's very end, so a run of caps still ended blunt. The lip first grows by z of the
                // field, so what the ends lose its middle gains back; then, over y of the field from the tear, its
                // height is cut by up to x on the square of the distance, steep at the very end and hardly at all
                // in the middle, so it thins progressively toward both ends. x and w both 0 skips it.
                [branch] if (_CapLipEnds.x > 0.0 || _CapLipEnds.w > 0.0)
                {
                    f += _CapLipEnds.z;
                    float endNear = 1.0 - saturate((f - thr) / max(_CapLipEnds.y, 1e-3));
                    up *= 1.0 - saturate(_CapLipEnds.x) * endNear * endNear;
                }
                // FRAYED ENDS (_CapEndsFray; twin: WhitecapCrestMath.LipFrayed): some runs still ended in thick
                // even teeth. Within x of the field over the tear a lip's last cells lose z of their height and
                // are kept only by a hash under their share of that reach raised to y, so the end narrows and
                // breaks into ever fewer, smaller fragments toward its tip. x 0 skips it, bit-exact.
                float frayShare = 1.0;
                [branch] if (_CapEndsFray.x > 0.0)
                {
                    f += _CapEndsFray.w;   // w: the lip grows first, so what the frayed ends cost comes back
                    frayShare = saturate((f - thr) / _CapEndsFray.x);
                    up *= 1.0 - saturate(_CapEndsFray.z) * (1.0 - frayShare);
                }
                float torn = smoothstep(thr - soft, thr + soft, f);
                float body = torn * smoothstep(0.0, CAP_LIP_FOOT, up) * on;
                // …and its last cells break: within w of the field over the tear a cell is kept only by a hash
                // under its share of that reach, so the very end frays into separate flecks.
                [branch] if (_CapLipEnds.w > 0.0)
                    body *= step(FoamHash21(float2(lipField, fine) * 4096.0),
                                 saturate((f - thr) / max(_CapLipEnds.w, 1e-3)));
                [branch] if (_CapEndsFray.x > 0.0)
                    body *= step(FoamHash21(float2(fine, lipField) * 2048.0 + float2(7.1, 3.3)),
                                 pow(frayShare, max(_CapEndsFray.y, 1e-3)));
                float tornOld = smoothstep(thr + soft, thr + soft * 3.0, f);
                float down = smoothstep(onset * 0.5, max(onset, onset * 0.5 + 1e-3), hn);
                float residual = tornOld * behind * down * saturate(_CapTear.z) * on;
                cover = max(body, residual);
                float lipAge = (1.0 - up) * _CapLipShape.z + behind * _CapLipShape.w;
                // the residual walks on to twice the caps' reach (_CapTear.w), into the sheet's holes
                float oldAge = lerp(saturate(_CapTear.w * 2.0), _CapLipShape.z + _CapLipShape.w, down);
                // AGEING INSIDE A LIP (_CapLipAge; twin: WhitecapCrestMath.LipAged): a lip was white through, a
                // solid brilliant shape. x ages it where the wind field is low, so its inside walks into the
                // mid tones and the sheet's age tear breaks it; y keeps its freshest part off pure white.
                lipAge = max(lipAge + _CapLipAge.x * (1.0 - fine), _CapLipAge.y);
                age01 = saturate(body >= residual ? lipAge : oldAge);
                // REMNANTS BETWEEN THE CAPS: a storm's water between its big caps was empty. z lays old, torn
                // foam along the wind field there, from w of the onset down the back and front alike (none in
                // a building sea: the sea's share), aged to twice the caps' reach so the sheet breaks it up.
                [branch] if (_CapLipAge.z > 0.0)
                {
                    float rem = smoothstep(thr - soft, thr + soft, fine)
                              * smoothstep(onset * _CapLipAge.w * 0.5, max(onset * _CapLipAge.w, 1e-3), hn)
                              * (1.0 - body) * sea * saturate(_CapLipAge.z) * on;
                    if (rem > cover) { cover = rem; age01 = saturate(_CapTear.w * 2.0); }
                }
                // THE TRAIL BEHIND A BREAKING CREST (_CapTrail; twin: WhitecapCrestMath.LipShaped): a storm's caps
                // left little behind them as they passed. x lays torn foam down the crest's back (behind it
                // only), from the onset to y of it, where the wind field stands z under the tear: fresh at the
                // crest, as old as the residual's walk by the trough, so the sheet's age tear breaks it into
                // fragments. A storm's only (the sea's share). x 0 skips it, bit-exact.
                [branch] if (_CapTrail.x > 0.0)
                {
                    float trailThr = thr - _CapTrail.z;
                    float trail = smoothstep(trailThr - soft, trailThr + soft, fine)
                                * smoothstep(onset * _CapTrail.y * 0.5, max(onset * _CapTrail.y, 1e-3), hn)
                                * behind * (1.0 - body) * sea * saturate(_CapTrail.x) * on;
                    if (trail > cover)
                    {
                        cover = trail;
                        age01 = saturate(lerp(_CapTear.w * 2.0, _CapLipShape.z + _CapLipShape.w,
                                              saturate(hn / max(onset, 1e-3))));
                    }
                }
            }

            // ---- ADR 0027 #3: the CONVERGENCE (Jacobian) gate ------------------------------------------------
            // C#-twinned by WaterFoam.Convergence (change one, change BOTH in the same PR). Approximates
            // the Gerstner horizontal drift toward crests as D = pinch * (grad-derived), whose Jacobian is
            //   J = (1 + q*hxx)(1 + q*hyy) - (q*hxy)^2
            // — curvature is NEGATIVE at a crest, so a crest CONVERGES (J < 1); hxy is the cross term two
            // CROSSING trains write (it enters squared). saturate(1 - J): 0 on a flat sea, 0 at zero
            // pinch, positive where the surface pinches, saturating as it folds. Visual-only downstream
            // (feeds the existing thresholded cap field; never depth/clip()/_WaterLevel/the sim — rule 5).
            float ConvergenceGate(float hxx, float hyy, float hxy, float pinch)
            {
                float q = max(pinch, 0.0);
                float jxx = 1.0 + q * hxx;
                float jyy = 1.0 + q * hyy;
                float jxy = q * hxy;
                float J = jxx * jyy - jxy * jxy;
                return saturate(1.0 - J);
            }

            // The surface's pinch at this pixel, for the caps' foam and the drift lines alike.
            float WavePinch01(float2 worldXY, float freqScale, FetchFactors fetch)
            {
                float h = max(_FoamConvergenceStep, 1e-3);
                WaveFieldTaps(worldXY, h, freqScale, fetch);
                // central differences of the ANALYTIC slope -> the second derivatives
                // (hxy averaged from its two estimates, so symmetric by construction).
                float hxx = (hhTapSx.x - hhTapSx.y) / (2.0 * h);
                float hyy = (hhTapSy.z - hhTapSy.w) / (2.0 * h);
                float hxy = ((hhTapSy.x - hhTapSy.y) + (hhTapSx.z - hhTapSx.w)) / (4.0 * h);
                return ConvergenceGate(hxx, hyy, hxy, _FoamConvergencePinch);
            }

            // Painted-texture UV: pixelize the world position to the PPU grid, then scale to tiles/unit.
            // Repeat wrap (set in the texture import) makes a seamless ~64px tile cover the whole plane;
            // the pixelize keeps the sampled coord on the grid so painted detail reads as pixel art too.
            // `scroll` lets a layer drift the pattern with the current (pass float2(0,0) for a static tile).
            float2 PaintUV(float2 worldXY, float scale, float2 scroll)
            {
                return Pixelize(worldXY + scroll) * max(scale, 1e-4);
            }

            // ---- IQ-style texture UNTILING (hide the repeat grid that reads at CALM) -------------------------
            // The painted slots are small seamless tiles on Repeat wrap, so at a glassy sea-state (no chop/flow
            // motion to mask it) the tile boundary reads as an obvious grid. This breaks it up two ways, both
            // dialed by _UntileStrength (0 = raw tiling, 1 = full break-up):
            //   1) DOMAIN WARP — nudge the sample UV by the low-freq surface ValueNoise so straight tile seams
            //      bend before they're sampled (cheap, smooth).
            //   2) HASH-UNTILE — per repeat-cell, offset the lookup by a cell hash, then blend the FOUR
            //      cell-corner variants by bilinear weights so adjacent cells differ yet never seam.
            // PIXEL-ART faithful: the offset is added to the WORLD coord BEFORE PaintUV pixelizes, so the
            // untiled lookup still snaps to the PPU grid and stays point-sampled. Pass scroll for the drift.
            //
            // 🔴 THE SEAM THIS BLEND EXISTS TO NOT DRAW (owner playtest 2026-08-06: "thin, non-organic
            // straight lines" in otherwise-good shore foam). The blend used to pick TWO variants — this
            // cell's hashed translation and the DIAGONAL neighbour's — and mix them by
            // w = smoothstep(0.2,0.8,fx)*0.5 + smoothstep(0.2,0.8,fy)*0.5. Cross a cell boundary and the
            // cell index steps, so BOTH variants are replaced by two unrelated ones, while w jumps by 0.5:
            // the two sides of that edge share no variant and no weight, so the value simply JUMPS. At the
            // shipped _PaintScale 0.25 that is a hard seam every 4 m, in both axes, on every painted slot —
            // bent (not straightened) by the domain warp above, which is exactly why it read as wandering
            // thin lines rather than as a tile grid, and why no amount of foam noise hid it.
            //
            // The fix is the standard four-corner blend: weights that VANISH on the two edges they do not
            // touch, so at fx -> 1 only the (i+1,.) corners survive and those are precisely the corners the
            // next cell reads at fx -> 0. Continuity is then structural, not tuned. smoothstep's zero
            // end-derivative makes the join C1, so no gradient edge is left behind either.
            //
            // ⚠️ COST, stated rather than hidden (rule 7): 4 corner taps instead of 2, i.e. 5 fetches per
            // painted slot while _UntileStrength > 0 (the raw tap is unchanged and is still the ONLY tap at
            // strength 0). Two variants cannot cover the four corners a 2-D lattice joins at, so the
            // correctness is not available more cheaply here.
            // Twin: HiddenHarbours.Art.WaterUntile (CornerWeights / Blend, and the deliberately wrong
            // LegacyTwoVariantWeight the tests measure the old jump against).
            half4 UntileSampleW(TEXTURE2D_PARAM(tex, smp), float2 worldXY, float scale, float2 scroll, float strength)
            {
                float s = saturate(strength);
                // (1) domain warp: a small world-space nudge from the surface noise, scaled by strength.
                // Two warp octaves (low-freq bend + a finer ripple) read more organic than one straight nudge;
                // both still dialed by _UntileStrength (no new knob) so 0 strength = the raw grid unchanged.
                // ADR 0027 #4: the untile warp fields read the surface band's EFFECTIVE frequency
                // (BandFreq) so the painted-texture break-up coarsens with the same growing sea —
                // one uniform, one meaning (bit-exact at response 0: division by exactly 1.0).
                float2 warpLo = float2(ValueNoise(worldXY * BandFreq(_NoiseScale) * 0.5 + 3.1),
                                       ValueNoise(worldXY * BandFreq(_NoiseScale) * 0.5 + 8.7)) - 0.5;
                float2 warpHi = float2(ValueNoise(worldXY * BandFreq(_NoiseScale) * 1.7 + 17.3),
                                       ValueNoise(worldXY * BandFreq(_NoiseScale) * 1.7 + 42.9)) - 0.5;
                float2 warpN = warpLo + warpHi * 0.4;
                float2 warped = worldXY + warpN * (s * 1.5);

                // Explicit gradients, the art grid's (hhWorldDx/Dy x the tile scale): the PaintUV lookups are
                // stepped on the pixel grid, so an implicit mip read off them would jump at every cell edge.
                float2 gdx = hhWorldDx * max(scale, 1e-4);
                float2 gdy = hhWorldDy * max(scale, 1e-4);
                half4 raw = SAMPLE_TEXTURE2D_GRAD(tex, smp, PaintUV(warped, scale, scroll), gdx, gdy);
                if (s <= 0.001) return raw;

                // (2) hash-untile in TILE space (uv = warped*scale; one repeat-cell == 1 unit of uv).
                float2 uv  = Pixelize(warped + scroll) * max(scale, 1e-4);
                float2 iuv = floor(uv);
                float2 fuv = frac(uv);
                // The FOUR cell-corner offsets, each hashed to a per-cell world translation (world-space,
                // so PaintUV still snaps every lookup to the PPU grid). Corner (i+1,j) is the SAME corner
                // the next cell along x calls its own (i,j) — that shared identity is what closes the seam.
                float2 off00 = Hash22(iuv + float2(0.0, 0.0)) * 64.0;   // a few tiles of world translation
                float2 off10 = Hash22(iuv + float2(1.0, 0.0)) * 64.0;
                float2 off01 = Hash22(iuv + float2(0.0, 1.0)) * 64.0;
                float2 off11 = Hash22(iuv + float2(1.0, 1.0)) * 64.0;
                half4 v00 = SAMPLE_TEXTURE2D_GRAD(tex, smp, PaintUV(warped + off00, scale, scroll), gdx, gdy);
                half4 v10 = SAMPLE_TEXTURE2D_GRAD(tex, smp, PaintUV(warped + off10, scale, scroll), gdx, gdy);
                half4 v01 = SAMPLE_TEXTURE2D_GRAD(tex, smp, PaintUV(warped + off01, scale, scroll), gdx, gdy);
                half4 v11 = SAMPLE_TEXTURE2D_GRAD(tex, smp, PaintUV(warped + off11, scale, scroll), gdx, gdy);
                // Bilinear corner weights on a smoothstep ramp: a partition of unity (so the blend can
                // never brighten or darken the slot) whose members are each 0 on the two edges they do not
                // touch. Twin: WaterUntile.CornerWeights.
                float bx = smoothstep(0.0, 1.0, fuv.x);
                float by = smoothstep(0.0, 1.0, fuv.y);
                half4 untiled = lerp(lerp(v00, v10, bx), lerp(v01, v11, bx), by);
                // dial raw(+warp) <-> untiled by strength.
                return lerp(raw, untiled, s);
            }

            // ---- ALWAYS-ON beach swash (cosmetic waterline wash; foam band ONLY) ----------------------------
            // A fast sine on _Time that makes the wet edge advance & recede CONTINUOUSLY, independent of the
            // slow deterministic tide — the "waves crashing in and out" the procedural foam alone didn't have.
            // Returns a signed DEPTH OFFSET (metres): + pulls the wet edge inshore (advances), - pushes it
            // back. The caller GATES it to the depth~0 foam band and applies it to a LOCAL foam-only depth, so
            // it NEVER touches the real `depth` that drives clip()/the deep tint/the caustic gate, NEVER moves
            // the gameplay waterline, and saves nothing (the P1 integrity rule, CLAUDE.md rule 5). Visual-only.
            //
            // The CALM fade for the swash: a mirror-still bay should not have surf running up it, but a
            // chop should wash properly. Reuses the swell read's sea-state axis (_SwellReadSeaStateLo/Hi)
            // rather than inventing a second pair of thresholds — one axis, one place to tune. Returns
            // 1 at/above the "full" threshold and (1 - _SwashCalmGate) at/below the glassy one, so
            // _SwashCalmGate = 0 is "identical at every sea-state" (the pre-fix behaviour).
            // Twin: HiddenHarbours.Art.WaterSurface.SwashSeaStateGate.
            // How much of the offshore swell's light survives at a shore pixel: it yields (by _SurfSwellYield) to
            // the shore-normal surf inside the break (surfBreaking01) and over the shoaling band (_SwellShoalDepth,
            // linear in depth to the waterline), whichever is further on. Both gates are functions of depth and
            // the break, never of the swell's own phase, so what is left near the beach cannot slide along it.
            // 1 offshore; exactly the break gate alone when _SwellShoalDepth is 0. Twin: WaterSurface.SwellShoreKeep.
            float SwellShoreKeep(float surfBreaking01, float depthM)
            {
                float shoal = _SwellShoalDepth > 0.0 ? 1.0 - saturate(max(depthM, 0.0) / _SwellShoalDepth) : 0.0;
                return 1.0 - saturate(_SurfSwellYield) * max(saturate(surfBreaking01), shoal);
            }

            float SwashSeaStateGate()
            {
                float lo = saturate(_SwellReadSeaStateLo);
                float hi = max(saturate(_SwellReadSeaStateHi), lo + 1e-3);
                float sea = smoothstep(lo, hi, saturate(_Chop));
                return lerp(1.0 - saturate(_SwashCalmGate), 1.0, sea);
            }

            // The same calm fade at a given sea state: in a lee the drawn edge's swash and the fringe's read it at
            // the lee's sea state (FringeLeeReading). One formula in both bodies. Twin: WaterSurface.SwashSeaStateGate.
            float SwashSeaStateGateAt(float sea01)
            {
                float lo = saturate(_SwellReadSeaStateLo);
                float hi = max(saturate(_SwellReadSeaStateHi), lo + 1e-3);
                float sea = smoothstep(lo, hi, saturate(sea01));
                return lerp(1.0 - saturate(_SwashCalmGate), 1.0, sea);
            }

            // THE SHORE FRINGE IN A LEE. The fringe (layer 3) dresses the wet edge from the open sea's wind
            // readings, and behind land the per-train law leaves a far calmer sea than those readings say. So the
            // fringe reads them through the dominant train's fetch factor: at or above _WaveFetchFringe.z the shore
            // is open water and every reading passes through untouched; below it the lee's share grows linearly
            // to a dead lee at 0. A shallow first step can shade the march a little at an open beach's wet edge,
            // which is why open water starts below 1. The drawn edge's swash reads the same lee, so the edge and
            // the fringe on it run up and back together. Twin: WaveFetch.FringeLeeOpen01.
            float FringeLeeOpen01(float fetchFactor)
            {
                return _WaveFetchFringe.z > 0.0 ? saturate(fetchFactor / _WaveFetchFringe.z) : 1.0;
            }

            // A reading above the lee's ceiling falls toward it by the lee's share. A reading at or under the
            // ceiling (light wind), or on open water (open01 = 1), is returned as is, to the bit.
            // Twin: WaveFetch.FringeLeeReading.
            float FringeLeeReading(float reading, float ceiling, float open01)
            {
                return (open01 < 1.0 && reading > ceiling) ? lerp(ceiling, reading, open01) : reading;
            }

            // SHOREWARD PHASE (the fix): the crest travels IN from the sea toward the beach, not around it.
            // The old phase advanced along a FIXED WORLD DIAGONAL (world X+Y): on the round island's ring-
            // shaped foam band a crest moving in one compass direction sweeps AROUND the ring's circumference
            // — reading as the foam "rotating" around the island. Real run-up rolls SHOREWARD, perpendicular
            // to the local coast, everywhere. So we drive the phase by the SHOREWARD coordinate: `depth`
            // (which decreases toward shore). A crest sits at constant total phase theta = t*speed*2pi +
            // depth*wavelength; holding theta as time grows forces depth to SHRINK, so over time each crest
            // marches to ever-shallower water — i.e. IN toward the beach — the SAME radial motion everywhere.
            //   depth  — the LOCAL (visual) depth at this pixel; shoreward = decreasing depth. Never the real
            //            clip depth (caller passes the same read-only depth it feeds the foam gate). P1-safe.
            // A subtle DESYNC (a still value-noise read at the waterline, low _SwashAlongShoreVary)
            // breaks neighbouring stretches slightly out of sync so the wash isn't one flat pulsing line —
            // WITHOUT a single world direction, so it never becomes a coherent wave travelling around the ring.
            // THE STEADY EDGE: on a near-flat bed a few centimetres of level are metres of ground, so places out of
            // step would draw the edge in rings and leave water cut off from the sheet (the marbling). The desync fades
            // out below _ShoreThinEdge.x of slope, so there the swash is one smooth pulse. 1 when unpublished.
            // Twin: BreakerMath.SwashDesyncKeep01.
            float SwashDesyncKeep(float2 worldXY)
            {
                float steady = _ShoreThinEdge.x;
                return steady > 0.0 ? smoothstep(0.25 * steady, steady, SeabedSlopeMag(worldXY)) : 1.0;
            }

            // Which stretch of beach a place belongs to (0..1): a still world noise read at the WATERLINE straight up the
            // shore from it, so one stretch keeps one step out to sea and the pulse runs square to the shore.
            // Never along the shore tangent: measured from the map's origin, one degree of bend swung that sample by half a
            // noise cell and drew the waterline as teeth. From the waterline the lever is a few metres (12 at most).
            float SwashStretchNoise(float2 worldXY, float2 shore, float depth)
            {
                float up = min(max(depth, 0.0) / max(SeabedSlopeMag(worldXY), 0.02), 12.0);
                return ValueNoise(Pixelize(worldXY + shore * up) * 0.35 + float2(0.0, 11.3));
            }

            // THE BREAKER'S EDGES BEND: metres further out (0 to _SurfEdgeBend.x) this stretch of shore stands its drawn
            // breaker. A straight beach has straight depth contours, and the gate, the lip's leading edge and the left
            // foam's rim are all drawn on one. The noise is read at the WATERLINE straight up the shore (as
            // SwashStretchNoise), so a stretch keeps its offset while the wave runs in. It slides under the shore at
            // _SurfEdgeBend.w m/s along one fixed axis, so later waves stand a little differently and none jumps (never
            // along the shore's normal: a turning normal times a growing time tears the pattern). 0 through the lip's
            // join at the still line, full at twice that reach; whole art pixels; x = 0 returns exactly 0. The reach is
            // held over 1.6 bends so the bent ground never folds. Twin: BeachSurfLookTests.EdgeBendM.
            float ShoreSurfEdgeBendM(float2 worldXY, float3 groundFrame, float depth, float shoreX, float keep, float t)
            {
                float joinM = max(_SurfJoin.x, 1.6 * _SurfEdgeBend.x);
                if (_SurfEdgeBend.x <= 0.0 || abs(shoreX) <= joinM) return 0.0;
                float share = saturate(keep) * smoothstep(joinM, 2.0 * joinM, abs(shoreX));
                float2 root = Pixelize(worldXY + groundFrame.xy * clamp(depth / max(groundFrame.z, 0.02), -12.0, 12.0))
                            + float2(0.6, 0.8) * (_SurfEdgeBend.w * t);
                float wide = saturate(0.5 + 3.0 * (FoamValueNoise(root / max(_SurfEdgeBend.y, 0.1)) - 0.5));
                float little = saturate(0.5 + 1.5 * (FoamValueNoise(root / max(_SurfEdgeBend.z, 0.1) + 17.3) - 0.5));
                float ppu = max(_PixelsPerUnit, 1.0);
                return floor(_SurfEdgeBend.x * share * (0.75 * wide + 0.25 * little) * ppu + 0.5) / ppu;
            }

            float BeachSwash(float2 worldXY, float depth, float t)
            {
                // shore-normal (toward land) from the seabed gradient.
                float2 shore = ShoreDir(worldXY);
                // low-amplitude desync (SwashStretchNoise), so adjacent bits of beach break a touch out of phase.
                float desync = (SwashStretchNoise(worldXY, shore, depth) - 0.5)
                               * _SwashAlongShoreVary * 6.2831853 * SwashDesyncKeep(worldXY);
                // On the real coast the phase RUNS UP the beach. A crest sits at a constant total phase
                // theta = t*w + depth*k; holding theta as t grows forces depth to SHRINK, i.e. the crest
                // marches to ever-shallower water = IN toward the beach (the same radial run-up everywhere on
                // the ring). On flat seabed (ShoreDir == 0, open deep water / no height map) there is no
                // shoreward axis — fall back to a gentle time-only pulse so the wet edge still animates, but
                // with NO travelling term (so no fixed-direction sweep can circle the island there either).
                bool haveShore = dot(shore, shore) > 1e-6;
                float shoreward = haveShore ? (max(depth, 0.0) * _SwashWavelength) : 0.0;
                float base = t * _SwashSpeed * 6.2831853 + shoreward;
                // two beats slightly out of phase read as overlapping run-up/backwash, not a metronome.
                float wave = sin(base + desync) * 0.7
                           + sin(base * 0.5 + desync * 1.7) * 0.3;
                return wave * _SwashAmplitude * SwashSeaStateGate();
            }

            // THE WASH'S EDGE IN LOBES. A straight beach's still line is one level contour, and the drawn edge, the film's
            // cut and the lip are all cut on it, so they came out as ruled lines of even thickness. Each stretch of shore
            // gets a body (0..1) from the foam's own field, read at the WATERLINE straight up the shore (as
            // ShoreSurfEdgeBendM), so it is one value along the shore's normal: a lobe rides the wash square to the shore,
            // the drawn edge stays one piece, and the field boils in place (_FoamEvolveSpeed), so nothing slides along
            // the beach and nothing jumps. x = metres of level the drawn edge stands up the sand here (0 to
            // _WashLipLobes.y metres of ground), y = the lip's width over _WashLineWidth (0 to _WashLipLobes.x; a hair
            // under 0 in a gap, so the line's tap falls just seaward and draws nothing). No texture read.
            float2 WashLipLobes(float2 worldXY, float3 groundFrame, float depth, float t)
            {
                float2 root = Pixelize(worldXY + groundFrame.xy * clamp(depth / max(groundFrame.z, 0.02), -12.0, 12.0));
                float broad = EvolvingField(root, float2(0.0, 0.0), 1.0 / max(_WashLipLobes.z, 0.1), _FoamEvolveSpeed, t);
                float little = EvolvingField(root + 17.3, float2(0.0, 0.0), 1.0 / max(_WashLipLobes.w, 0.1), _FoamEvolveSpeed, t);
                float body = saturate(0.5 + 1.5 * (broad + little - 1.0));
                return float2(body * max(_WashLipLobes.y, 0.0) * min(groundFrame.z, 1.0),
                              clamp(1.5 * body - 0.3, -0.05, 1.0) * _WashLipLobes.x);
            }

            // THE SWASH'S AGE (the one foam sheet, 2026-11-19): 0 while the swash RUNS UP the beach (its foam
            // is fresh, just thrown up by the wave), 1 at the height of the BACKWASH (the line it leaves is
            // foam that has sat on the water). The time derivative of BeachSwash's two beats, at the same
            // phase (the shoreward term and the desync), normalised to -1..1 by their peak
            // rate (0.7 + 0.5 x 0.3). A run-up is BeachSwash rising: the drawn edge moves onto the sand.
            // Visual only; the same pure function of (worldXY, depth, t) as BeachSwash (rule 5).
            float BeachSwashBackwash01(float2 worldXY, float depth, float t)
            {
                float2 shore = ShoreDir(worldXY);
                float desync = (SwashStretchNoise(worldXY, shore, depth) - 0.5)
                               * _SwashAlongShoreVary * 6.2831853 * SwashDesyncKeep(worldXY);
                bool haveShore = dot(shore, shore) > 1e-6;
                float shoreward = haveShore ? (max(depth, 0.0) * _SwashWavelength) : 0.0;
                float base = t * _SwashSpeed * 6.2831853 + shoreward;
                float rate = (cos(base + desync) * 0.7 + cos(base * 0.5 + desync * 1.7) * 0.15) / 0.85;
                return saturate(0.5 - 0.5 * rate * sign(_SwashAmplitude));
            }

            // ---- REFLECTION sea-state response: how STRONG + how SHARP at this sea-state ---------------------
            // Twins of WaterReflection.ReflectionStrength / ReflectionSharpness (the headless determinism guard).
            // Both read the already-pushed sea-state uniforms — _Chop (0 glass .. 1 storm; WaterSurface sets it
            // from the sea-state) and _Roughness (the wind whitecap scalar) — so there is NO new C# uniform push.
            //
            // ReflectionStrength: 1 on glassy/CALM water, fading to 0 by _ReflectionFadeChop (a storm doesn't
            //   mirror), further dimmed by wind whitecaps (_ReflectionWindFade), scaled by the master dial.
            // ReflectionSharpness: 1 = a clean mirror at CALM, falling toward 0 (smeared/scattered) as chop +
            //   wind rise (the reflection breaks up across the chop). The caller widens the smear by 1/sharpness.
            // Both col.rgb-only — they only shape the additive reflection, never depth/clip/_WaterLevel (P1).
            float ReflectionStrength()
            {
                float fade = max(_ReflectionFadeChop, 1e-3);
                float chopFalloff = 1.0 - smoothstep(0.0, fade, max(_Chop, 0.0));   // 1 at glass -> 0 by fadeChop
                float windDim = 1.0 - saturate(_Roughness) * saturate(_ReflectionWindFade);
                return saturate(_ReflectionStrength) * chopFalloff * windDim;
            }
            float ReflectionSharpness()
            {
                float agitation = max(_Chop, 0.0) * max(_ReflectionChopScatter, 0.0)
                                + saturate(_Roughness) * max(_ReflectionWindScatter, 0.0);
                return saturate(1.0 - agitation);
            }

            // ==== ADR 0027 #8 — OBJECT REFLECTIONS: the HHReflect list, warped by the shared wave field ========
            // IsoFacetHullFeature draws every reflective renderer MIRRORED about its own published
            // ground-contact pivot (ADR 0026) into _HHReflectTex — a fourth filtered renderer list, one
            // ARGBHalf target at camera render resolution, zero cost when nothing is reflective. This reads
            // it back with the lookup displaced by the SAME WaveFieldSample() the hull is riding, so a
            // reflection wobbles on the very crests the boat rides. No new sim uniform (ADR 0018 reused).
            //
            // ⚠️ THE LOOKUP SNAPS IN WORLD SPACE. A render target is screen-space by nature, and that is
            // exactly the trap: with CameraFollow panning continuously behind the boat, a lookup quantized on
            // the RT's own grid CRAWLS on every pan — the one artefact that would make this read as a screen
            // filter rather than a reflection. Snapping the SAMPLE POSITION on the world PPU grid (Pixelize,
            // the crawl law §3) means a reflection cell belongs to a place on the water and stays there while
            // the camera moves. Twin: WaterReflectionWarp.WarpedSampleWorld — and its deliberately wrong
            // sibling ScreenSnappedSampleWorld, which exists only so the tests can MEASURE the crawl.
            //
            // ⚠️ Read with Load(), not a uv sample. The target is exactly camera-render-resolution so the map
            // is 1:1, and Load shares SV_POSITION's coordinate convention — which removes the render-target
            // Y-flip ambiguity a uv fetch would smuggle in (the class of bug that renders correctly on one
            // graphics API and upside down on the next).
            //
            // Sea-state response is INHERITED from the shipped §11 curves, not re-invented: sharp on glass,
            // broken in chop, gone in a storm. col.rgb ONLY — never depth/clip()/_WaterLevel/the height read/
            // the sim (P1 integrity, rule 5). _ObjectReflectStrength = 0 skips the whole block.
            //
            // Returns the sample SPLIT (the SkyContentReflection idiom):
            //   `pre`  — rgb = the PREMULTIPLIED reflected surface, a = its coverage. The caller composites
            //            it with the premultiplied over-operator BEFORE the palette grade, so a reflected
            //            hull COVERS the sky mirror under it and dims with the night like the rest of the sea.
            //   `post` — the PRE-COMPENSATED light content (a lit wheelhouse), ADDED after the grade exactly
            //            as the moon glitter is; otherwise the day/night multiply crushes it to ~3%.
            // The split needs no flag channel: an ordinary reflection's premultiplied rgb can never exceed
            // its coverage, and a compensated one exceeds it by precisely its light content (see
            // HHReflectPremultiply; twin: WaterReflectionWarp.SplitLitShare).
            void ObjectReflection(float2 worldXY, float2 rawWorldXY, float2 waveSlope, float2 screenPx, float depth,
                                  out float4 pre, out float3 post)
            {
                pre = 0.0;
                post = 0.0;
                if (_ObjectReflectStrength <= 0.001) return;

                // The sky mirror's curve, with the object's own (longer) chop fade and the low-light lift.
                // At both dials 0 this is exactly ReflectionStrength() * saturate(_ObjectReflectStrength).
                float objFade = max(max(_ReflectionFadeChop, _ObjectReflectFadeChop), 1e-3);
                float objChop = 1.0 - smoothstep(0.0, objFade, max(_Chop, 0.0));
                float objWind = 1.0 - saturate(_Roughness) * saturate(_ReflectionWindFade);
                float tintSum = _DayNightTint.r + _DayNightTint.g + _DayNightTint.b;
                float darkness = tintSum <= 1e-3 ? 0.0   // cycle off / unset -> day, no lift
                               : saturate(1.0 - dot(_DayNightTint.rgb, float3(0.299, 0.587, 0.114)));
                float lift = 1.0 + max(_ObjectReflectLowLight, 0.0) * darkness;
                float strength = saturate(_ReflectionStrength) * objChop * objWind
                               * saturate(_ObjectReflectStrength) * lift;
                strength *= 1.0 - saturate(_HHCalmMirrorHandover);   // the calm mirror's share; unset: x 1 exactly
                if (strength <= 0.001) return;

                // WHERE on the water this fragment reads its reflection from: displaced by the wave slope,
                // then snapped on the WORLD grid. Sharpness widens the displacement as the sea breaks up —
                // the same "a rough sea scatters the mirror" law the sky reflection already follows.
                float scatter = 2.0 - ReflectionSharpness();          // 1 at glass -> 2 when fully broken
                float2 sampleWorld = Pixelize(worldXY + waveSlope * _ObjectReflectWarp * scatter);

                // World delta -> PIXEL delta. For this project's unrotated orthographic camera the view
                // matrix is a pure translation, so the projection's diagonal alone converts metres to clip,
                // and _ScreenParams turns clip into pixels. _ProjectionParams.x carries the render-target Y
                // flip (it is -1 when the projection is flipped), which is what keeps the wobble leaning the
                // same way on every graphics API.
                float2 pxPerMetre = float2(UNITY_MATRIX_P[0][0] * _ScreenParams.x,
                                           UNITY_MATRIX_P[1][1] * _ScreenParams.y) * 0.5;
                // THE ART GRID: screenPx is where the UNSNAPPED fragment sits, so the delta is taken from
                // rawWorldXY (== worldXY when _ArtGridSnap is off, the old read bit for bit). Snapped, the read
                // lands on the CENTRE of the sample's art cell, so every screen pixel of one art pixel reads the
                // same reflected art pixel and the reflection steps on art-pixel edges.
                if (_ArtGridSnap > 0.5) sampleWorld += 0.5 / max(_PixelsPerUnit, 1.0);
                float2 dPix = (sampleWorld - rawWorldXY) * pxPerMetre;
                dPix.y *= _ProjectionParams.x;

                int2 px = int2(screenPx + dPix);
                // Off-target reads would wrap or clamp a stale edge column across the sea; a reflection that
                // has left the screen simply is not there.
                if (any(px < 0) || any(px >= int2(_ScreenParams.xy))) return;
                float4 refl = LOAD_TEXTURE2D(_HHReflectTex, px);

                // A reflection SINKS as the water deepens under it: a mirrored hull reads crisply against a
                // shallow bottom and dissolves over the dark. Cheap, optional (0 = no fade), and it keeps the
                // reflective set from painting hard silhouettes across open water.
                float sink = 1.0 - saturate(_ObjectReflectSink) * saturate(depth * 0.25);

                // The premultiplied split (twin: WaterReflectionWarp.SplitLitShare). min/max against the
                // coverage separates ordinary reflected surface from pre-compensated light content with no
                // flag channel, no second target and no extra uniform. By day the compensation factor is ~1,
                // so a lit source stays under coverage and the whole sample lands in `pre` — daylight is
                // unchanged, which is correct rather than a special case.
                float  cov      = saturate(refl.a);
                float3 ordinary = min(refl.rgb, cov.xxx);
                float3 lit      = max(refl.rgb - cov.xxx, 0.0);
                float  weight   = saturate(strength * sink);

                pre  = float4(ordinary * weight, cov * weight);
                post = lit * weight;
            }

            // ==== ADR 0027 #6 — THE ADVECTED FOAM BUFFER: read the mark left on this patch of sea ==========
            // IsoFacetHullFeature keeps one persistent single-channel buffer, ping-ponged per frame:
            // scrolled in WHOLE world cells (camera window + wind/current drift), decayed on a half-life,
            // and injected wherever a hull works against the water — BOTH horizontally (speed through the
            // water) and VERTICALLY (the hull's heave rate relative to the local wave surface, which is the
            // bobbing case the owner asked for on 2026-08-01 and which BoatWakeEmitter has no signal for).
            //
            // This returns a COVERAGE the caller ADDS to the foam it has already composed. It never
            // replaces the fringe foam, the whitecaps, or the emitter's sprite trail — the buffer's job is
            // the foam none of those can make: marks that PERSIST and DRIFT after the boat has gone.
            //
            // 🔴 ZERO CRAWL BY CONSTRUCTION, and it is the reason this item is built the way it is. The
            // lookup is a WORLD position mapped through the buffer's own CELL-SNAPPED window: the origin
            // only ever moves in whole world cells, and the target is point-filtered, so a given patch of
            // sea always resolves to the same texel. There is no screen-space step anywhere in this read.
            // Sampling the RT on its own camera-relative grid — the natural thing to reach for once a
            // wake lives in a render target — is precisely the artefact the ADR warns about: the whole
            // trail would slide under every pan and read as a screen filter.
            // Twin: FoamBuffer.SampleUv / FoamBuffer.WorldCellOrigin (and its deliberately wrong sibling
            // CameraRelativeOrigin, which exists only so the tests can MEASURE the crawl).
            //
            // The value is POSTERIZED with an edge dither (the ADR's per-layer quantization condition,
            // default ON) on the SAME world-locked Bayer cell every other banded layer uses.
            // col.rgb / col.a dressing ONLY — never depth/clip()/_WaterLevel/the height read/the sim
            // (P1 integrity, rule 5). _WakeFoamStrength = 0 skips the whole block.
            // `crestStored` is the foam the hulls' own waves carry where their crests break (the hull-wave
            // block in frag): it joins the stored churn BEFORE the tear, the threshold and the bands, so a
            // breaking wake crest is the SAME torn, banded, aged mat as the prop's churn and every other
            // foam this buffer draws (the owner, 2026-11-19: "wake foam should be the same as any foam").
            // ==== THE ONE FOAM SHEET (the owner, 2026-11-19: "wake foam should be the same as any foam ...
            // there needs to be consistency amongst the in game foam") ==================================
            // Every foam sheet on the sea is ONE substance in different amounts. Each source keeps its own
            // COVERAGE logic, where and how much foam (the buffer for a wake, the swash for the shore line,
            // the crest's life for a whitecap, the bore for the surf, the wind rows for a storm streak, the
            // flow's convergence for a convergence line), and hands an AMOUNT and an AGE (0 fresh .. 1 old)
            // to these shared steps:
            //   FoamSheetLace  - ONE lace field: the sea's evolving foam field on the wind-stretched basis
            //                    (_FoamStreakStretch), at ONE blob scale, BandFreq x 3 x _FoamBlobScale x
            //                    _WakeFoamLaceScale, so it boils, streaks and coarsens with the sea;
            //   FoamSheetTear  - the lace tears the amount (it can only remove foam, never invent it), and
            //                    as the foam ages only the lace's hearts survive;
            //   FoamSheetCover - ONE threshold and ONE set of bands on the world-locked Bayer cell.
            // The colour is the one FoamAgedColor walk at the same age. Two sources at the same amount and
            // age over the same water therefore draw the same foam, by construction.
            // col.rgb dressing only; reads no sim state (rule 5); deterministic (no RNG).
            float FoamSheetLace(float2 worldXY)
            {
                float2 lwdir  = normalize(_WindDir.xy + float2(0, 1e-4));
                float2 lwperp = float2(-lwdir.y, lwdir.x);
                float2 lace   = float2(dot(worldXY, lwdir),
                                       dot(worldXY, lwperp) * max(_FoamStreakStretch, 1.0));
                return EvolvingField(lace, float2(0, 0),
                                     BandFreq(_NoiseScale) * 3.0 * _FoamBlobScale
                                     * max(_WakeFoamLaceScale, 1e-3),
                                     _FoamEvolveSpeed, _Time.y);
            }

            // THE SHORE'S LACE (the owner, 11-25, the marbling): the same lace, read _ShoreLaceSize times broader
            // and its contrast scaled about its middle by _ShoreLaceContrast, for the shore's own foam (the wash,
            // its leading line and the shore line). It still feeds the sheet's one tear, threshold and bands; a flat
            // lace (0.5) tears nothing, and the age tear then thins the sheet evenly instead of into veins.
            // Both dials at 1 return the sheet's lace, bit-exact.
            // Kept for the cell once worked out (-1 = not yet): the lip, the shore line and the wash all ask for it
            // at the fragment's one ground point.
            static float hhShoreLace = -1.0;
            float FoamSheetShoreLace(float2 worldXY)
            {
                float contrast = saturate(_ShoreLaceContrast);
                float size = max(_ShoreLaceSize, 1.0);
                if (contrast <= 0.001) return 0.5;
                [branch] if (hhShoreLace >= 0.0) return hhShoreLace;
                float lace;
                // ON THE ART GRID (owner ruling 2026-11-26, "no mixels"): worldXY is the cell's centre, and a lace
                // vein thinner than a cell falls between centres and breaks into lone pixels. Read the lace as the
                // MAX over the cell's four corners instead: a corner is shared by four cells, so a thin vein lights
                // every cell it crosses and stays a continuous stroke of whole art pixels. Higher lace tears less
                // (FoamSheetTear), so this only keeps foam the centre read lost; it never invents a new vein.
                if (_ArtGridSnap > 0.5 && _ShoreLaceCellMax > 0.5)
                {
                    float h = 0.5 / max(_PixelsPerUnit, 1.0);
                    lace = max(max(FoamSheetLace((worldXY + float2( h,  h)) / size), FoamSheetLace((worldXY + float2(-h,  h)) / size)),
                               max(FoamSheetLace((worldXY + float2( h, -h)) / size), FoamSheetLace((worldXY + float2(-h, -h)) / size)));
                }
                else
                    lace = FoamSheetLace(worldXY / size);
                hhShoreLace = lace;
                if (contrast >= 0.999) return lace;
                hhShoreLace = 0.5 + (lace - 0.5) * contrast;
                return hhShoreLace;
            }

            // THE SHEET'S BAND EDGES (the owner's look of 11-19: the rowed trail's heart read as a dense mat
            // with a visible checker): the world Bayer cell repeats every 4 pixels, a 1/8 m grid across any thin
            // foam whose value sits on a step. The step's threshold is moved toward a fixed world noise of
            // _FoamSheetDither.y metres (two value-noise octaves, spread toward an even 0..1), so the tones meet
            // in ragged lace. Fixed in the world (no _Time), so it cannot crawl; deterministic. Every sheet takes
            // it through its caller's `sheetBay`. _FoamSheetDither.x = 0 returns the Bayer value, bit-exact.
            float FoamSheetBandDither(float2 worldXY, float bayer)
            {
                float share = saturate(_FoamSheetDither.x);
                if (share <= 0.001) return bayer;
                float2 p = worldXY / max(_FoamSheetDither.y, 0.03);
                float v = 0.6 * ValueNoise(p) + 0.4 * ValueNoise(p * 2.31 + float2(7.13, 3.71));
                return lerp(bayer, saturate(0.5 + 1.6 * (v - 0.5)), share);
            }

            // `torn` is FoamSheetLace at this pixel; `extraTear` is a source's own age-tear dial (the wake
            // reads the hull waves' FoamAgeTear); the larger of it and the sheet's _FoamSheetAgeTear wins.
            float FoamSheetTear(float amount, float torn, float age01, float extraTear)
            {
                if (_WakeFoamLace <= 0.001) return amount;   // 0 = the untorn read, bit-exact
                // The field centres near 0.5, so 2x lands it about 1: hearts keep their value, the low
                // half of the field is what tears through. Dialed by the master.
                amount *= lerp(1.0, saturate(torn * 2.0), saturate(_WakeFoamLace));
                // AGE TEAR (the owner's look of 11-19): as the foam ages only the tear's hearts survive, so
                // a sheet is densest where it is fresh and breaks into drifting patches and then flecks as
                // it ages, instead of fading out as one even mat. Fresh foam is untouched.
                float ageTear = saturate(max(extraTear, _FoamSheetAgeTear) * 2.0 * saturate(age01));   // full by half its age
                return amount * lerp(1.0, smoothstep(0.35, 0.75, torn), ageTear);
            }

            // A sheet's faint edge drawn in full reads as a grey wash, not foam: threshold it, soften the
            // edge, then band the value on the world Bayer cell (default ON) so every foam is solid tones.
            float FoamSheetCover(float amount, float bayer)
            {
                float thr  = saturate(_WakeFoamThreshold);
                float soft = max(_WakeFoamSoftness, 1e-3);
                float cover = smoothstep(thr, min(thr + soft, 1.0), amount);
                if (_WakeFoamBands >= 2.0)
                    cover = BandValue01(cover, _WakeFoamBands, 0.5, bayer);
                return cover;
            }

            // A source that already has its own banded read (the surf's whitewater and lip) joins the sheet
            // here: its amount, scaled, takes the sheet's tear at its age and the sheet's threshold and bands.
            // `join` 0 returns the source's own read, bit-exact (the A/B every dial in this shader keeps).
            float FoamSheetJoin(float legacy, float amount, float age01, float torn, float bayer, float join)
            {
                if (join <= 0.001) return legacy;
                float sheet = FoamSheetCover(FoamSheetTear(saturate(amount), torn, age01, 0.0), bayer);
                return lerp(legacy, sheet, saturate(join));
            }

            // THE OPEN-WATER EDGE READ: the buffer's two channels at worldXY, pushed about by a fixed noise
            // (_FoamSheetEdge.y metres at _FoamSheetEdge.z metres per lump) so the outline is torn and
            // irregular, then averaged over four linear taps on a tent _FoamSheetEdge.x metres wide so the
            // 1/8 m cells round off. The same buffer and the same channels: the read moves, the foam does
            // not, and nothing is invented (an average of what is stored). Deterministic, no sim state.
            float2 FoamSheetEdgeRead(float2 worldXY)
            {
                float invSize = 1.0 / max(_FoamSheetEdge.z, 0.05);
                float2 n = float2(ValueNoise(worldXY * invSize),
                                  ValueNoise(worldXY * invSize + float2(17.31, 41.73))) - 0.5;
                float2 p  = worldXY + n * (2.0 * max(_FoamSheetEdge.y, 0.0));
                float2 uv = (p - _HHFoamBufferWorld.xy) * _HHFoamBufferWorld.w;
                float o = 0.5 * max(_FoamSheetEdge.x, 0.0) * _HHFoamBufferWorld.w;
                return 0.25 * (SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2( o,  o), 0).rg
                             + SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2(-o,  o), 0).rg
                             + SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2( o, -o), 0).rg
                             + SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2(-o, -o), 0).rg);
            }

            // OLD FOAM CRUMBLES (owner: the drawn ferry film's wake): as it ages a boat's churn breaks up into single
            // flecks of a pixel or two, thrown a little further aside the older they are, fewer as it thins. They sit
            // on the shown art grid and keep their place in the drifting foam, clustered by the sheet's own lace.
            // On whole pixels the plain hash comes round again every 50 by 20 of them; scaled so, it does not.
            float FleckHash(float2 at) { return Hash21(at * float2(0.0618034, 0.0754878)); }

            // x = is a fleck here, y = how far the foam here has crumbled, z = how fresh the fleck is.
            float3 FoamFlecks(float2 worldXY, float stored, float age01, bool crest)
            {
                float2 at = floor((worldXY - _HHFoamDrifted.xy) * 32.0);
                at -= 2048.0 * floor(at / 2048.0);
                float2 lump = (at + 0.5) / 32.0;
                float size = FleckHash(float2(floor((at.x + 4.0 * FleckHash(at.yy + 1.9)) / 4.0), at.y) + 5.3);
                float wide = size < 0.25 ? 4.0 : size < 0.55 ? 3.0 : size < 0.85 ? 2.0 : 1.0;   // flat dashes, lying on the water
                at.x = floor((at.x + 4.0 * FleckHash(at.yy + 1.9)) / wide) * wide;
                float2 aside = float2(FleckHash(at + 11.3), FleckHash(at + 57.9)) * 2.0 - 1.0;
                float2 thrown = SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp,
                    (worldXY + aside * 0.9 - _HHFoamBufferWorld.xy) * _HHFoamBufferWorld.w, 0).rg;
                float dense = max(stored, thrown.x);
                thrown *= step(length(aside), 1.3 * (1.0 - thrown.y));   // the older, the further
                float thr = saturate(_WakeFoamThreshold);
                float amount = max(stored, thrown.x);
                if (amount <= thr * 0.6) return float3(0.0, 1.0, 0.0);
                float fresh = max(1.0 - age01, thrown.y);
                // Half open water at her stern, and thinner by the metre: what is left long after is a few specks.
                float clump = 0.45 * FoamSheetLace(worldXY) + 0.55 * ValueNoise(lump * 3.0);
                float chance = smoothstep(thr * 0.6, 0.6, amount) * lerp(0.1, 0.95, smoothstep(0.3, 0.65, clump))
                             * (0.04 + 0.86 * fresh * fresh * fresh * sqrt(fresh));
                // A breaking crest is flecks alone. A full churn is flecks from the first; a thin one (an oar's, a rowed hull's) is a patch until it ages.
                float crumbled = stored > thr && !crest ? step(FleckHash(at + 23.1), max(smoothstep(0.1, 0.5, age01), smoothstep(0.26, 0.36, dense))) : 1.0;
                // Near white only right at the stern or where the crest stands full; the rest is the water's own pale blue grey.
                float lit = FleckHash(at + 71.9);
                float tone = crest ? (lit < 0.3 ? 0.75 : 0.5) : lit < fresh * fresh * fresh * 0.8 ? 0.85 : lit < fresh ? 0.58 : 0.38;
                return float3(tone * step(FleckHash(at + 91.7), chance), crumbled, fresh);
            }

            float WakeFoamCoverage(float2 worldXY, float bayer, float crestStored, float flecks, out float freshness)
            {
                freshness = 0.0;
                if (_WakeFoamStrength <= 0.001) return 0.0;
                // z = the window extent; <= 0 means the feature has never published one (no injector, or
                // the pass disabled), so there is no foam rather than a grey wash from an unbound read.
                if (_HHFoamBufferWorld.z <= 0.0) return 0.0;

                // WARNING .xy is the DRAW origin: the cell lattice PLUS the sub-cell drift the buffer
                // has banked but not yet spent as a whole-cell scroll (FoamBuffer.DrawOrigin). Reading
                // through the bare lattice is what made the whole band teleport a cell at a time
                // instead of drifting - the owner's "they shift in large groups".
                float2 uv = (worldXY - _HHFoamBufferWorld.xy) * _HHFoamBufferWorld.w;
                // Outside the window there is simply no record of this water. Clamping instead would
                // smear the edge texel across the open sea as a hard band.
                if (any(uv < 0.0) || any(uv > 1.0)) return 0.0;

                // ONE fetch, both channels: r = coverage (how much churn is on this water),
                // g = freshness (how recently it was churned - the age clock).
                // THE EDGE (the owner's oar look of 11-19: "hard-edged blocky white squares"): read through
                // the soft, torn tap when its dials are up, so a small deposit draws as a ragged patch of
                // the same lace, not as the buffer's 1/8 m cells. Both dials 0 = this point read, bit-exact.
                float2 buffered = (_FoamSheetEdge.x > 0.0 || _FoamSheetEdge.y > 0.0)
                    ? FoamSheetEdgeRead(worldXY)
                    : SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_HHFoamBufferTex, uv, 0).rg;
                float stored = max(buffered.x, crestStored);
                // A breaking crest's foam is churned right now: as fresh as its own strength.
                freshness = max(buffered.y, saturate(2.5 * crestStored));

                // ---- LACE (2026-08-05, the owner's "it needs another pass") -------------------------
                // TEAR the stored coverage before it is thresholded. The buffer records how much churn
                // is on this patch of sea, which is the right quantity; a smooth accumulation
                // thresholded is a solid patch with a clean outline, which is the wrong shape — a
                // decal, not foam. Real foam is a torn mat with holes through it and a fringe drawn
                // out downwind.
                //
                // The tear comes from the SAME EvolvingField the whitecaps ride, on the same
                // wind-stretched basis (_FoamStreakStretch, reused — no second stretch knob), so it
                // BOILS and STREAKS with the rest of the sea's foam rather than reading as an
                // unrelated overlay. It is a MULTIPLY on the stored value, so it can only remove foam,
                // never invent it: a wake's dense heart survives, its fringe breaks up and dies
                // sooner — which is also what makes an old wake fade into lace instead of shrinking
                // as a disc. Its frequency rides BandFreq like every other band, so the tear coarsens
                // with the growing sea (ADR 0027 #4). _WakeFoamLace = 0 is a BIT-EXACT passthrough.
                // col.rgb dressing only, and it reads no sim state (rule 5).
                // Since the one foam sheet (2026-11-19) the lace, the age tear, the threshold and the bands
                // are the sheet's shared steps below, the SAME steps the shore line, the caps, the surf, the
                // storm streaks and the convergence foam take; the wake's arithmetic is unchanged by the move.
                // It only takes foam away, and the cover below is 0 at or under the threshold: no lace is read there.
                float3 fleck = 0.0;
                [branch] if (flecks * _HHHullWaveFoamAge.w > 0.001)
                {
                    fleck = FoamFlecks(worldXY, stored, 1.0 - freshness, crestStored > buffered.x);
                    fleck.y *= flecks * _HHHullWaveFoamAge.w;
                }
                [branch] if (stored > saturate(_WakeFoamThreshold) && fleck.y < 0.999)
                    stored = FoamSheetTear(stored, FoamSheetLace(worldXY), 1.0 - freshness, _HHHullWaveFoamAge.z);
                freshness = max(freshness, fleck.z * fleck.y);

                // A trail's fringe holds a lot of very faint foam; drawn in full it reads as a grey wash
                // over the sea rather than as churn. Threshold it, soften the edge, and band it: the
                // cells are already 4 screen px, so the bands posterize VALUE, solid tones of churn.
                return saturate(lerp(FoamSheetCover(stored, bayer), fleck.x, fleck.y) * _WakeFoamStrength);
            }

            // THE WASH'S RESIDUE (owner clip review 2026-11-15): the same buffer read where the bore's
            // wash owns the shore. Read through a LINEAR tap so its outline is a smooth contour drawn at
            // whole pixels, not the buffer's 1/8 m cells (the 4-px sawtooth and the square notches the
            // point read left on the beach), hard-banded with no Bayer (no checker), and at the wash's
            // own opacity, so the bore's left-behind foam is a see-through mat, not an opaque sheet.
            // Open-water wakes keep WakeFoamCoverage's lattice look untouched.
            // v4 (the owner's v3 clip review): the buffer's CONTENT is cell-blocky (the bore deposits whole
            // cells), so a linear tap of it, hard-banded, still drew the cells as a coarse stair on the sheet's
            // seaward side. Four linear taps on a tent _WashResidueSoften wide round the cells off, and the
            // coverage stays SMOOTH (no bands, no Bayer): the residue thins where it lies as the buffer decays.
            // The FRESHNESS (g, which picks the aged colour) comes through the same tent: read through the
            // open-water point tap it painted the cells back on as a stair of whiter and older tones.
            float WashResidueCoverage(float2 worldXY, out float freshness)
            {
                freshness = 0.0;
                if (_WakeFoamStrength <= 0.001 || _HHFoamBufferWorld.z <= 0.0) return 0.0;
                float2 uv = (worldXY - _HHFoamBufferWorld.xy) * _HHFoamBufferWorld.w;
                if (any(uv < 0.0) || any(uv > 1.0)) return 0.0;
                float o = 0.5 * max(_WashResidueSoften, 0.0) * _HHFoamBufferWorld.w;
                float2 tent = 0.25 * (SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2( o,  o), 0).rg
                                    + SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2(-o,  o), 0).rg
                                    + SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2( o, -o), 0).rg
                                    + SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2(-o, -o), 0).rg);
                float stored = tent.x;
                freshness = tent.y;
                float thr  = saturate(_WakeFoamThreshold);
                float cover = smoothstep(thr, min(thr + max(_WakeFoamSoftness, 1e-3), 1.0), stored);
                return saturate(cover * _WakeFoamStrength * saturate(_WashSheetOpacity));
            }

            // One freshness interval below a new deposit. Halfway is the last hard colour cut.
            // Twin: WaterSurface.ShoreDepositShare01.
            float ShoreDepositShare01(float localFresh)
            {
                return saturate(1.0 - (1.0 - saturate(localFresh)) * max(_SurfShoreResidue.y, 1.0));
            }

            // THE RESIDUE'S BROAD FRESHNESS (the blind verdict of 12-17, the dots): the buffer's freshness channel
            // averaged over four taps `metres` apart, so a single fresh cell lifts it by a quarter at most.
            float WashResidueFreshBroad(float2 worldXY, float metres)
            {
                float2 uv = (worldXY - _HHFoamBufferWorld.xy) * _HHFoamBufferWorld.w;
                float o = 0.5 * max(metres, 0.0) * _HHFoamBufferWorld.w;
                return 0.25 * (SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2( o,  o), 0).g
                             + SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2(-o,  o), 0).g
                             + SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2( o, -o), 0).g
                             + SAMPLE_TEXTURE2D_LOD(_HHFoamBufferTex, sampler_LinearClamp, uv + float2(-o, -o), 0).g);
            }

            // ---- THE WAKE FOAM'S AGE RAMP (owner ask 2026-08-27) -----------------------------------------
            // TWIN of WakeFoamAgeing.Knots (Core/Environment/WakeFoamAgeing.cs). LINE-FOR-LINE with the C#
            // apart from the language: change one, change BOTH in the same PR. WakeFoamAgeingShaderTests
            // scrapes these two functions out of this file and compares them numerically against the twin,
            // so a silent drift here goes red on CPU-only CI.
            //
            // The three-knot piecewise-linear age curve: 0 = the foam anchor (the white of the churn),
            // 0.5 = the lifted water, 1 = the water itself (W4-1, 3A). The knots are re-ordered defensively so a
            // mis-tuned material can never invert the ramp or divide by zero.
            float WakeFoamKnots(float t01, float whiteHold, float blueReach, float deepReach)
            {
                float t    = saturate(t01);
                float hold = saturate(whiteHold);
                float blue = clamp(blueReach, hold + 1e-4, 1.0);
                float deep = clamp(deepReach, blue + 1e-4, 1.0 + 1e-3);

                if (t <= hold) return 0.0;
                if (t <  blue) return 0.5 * (t - hold) / (blue - hold);
                if (t <  deep) return 0.5 + 0.5 * (t - blue) / (deep - blue);
                return 1.0;
            }

            // TWIN of WakeFoamAgeing.Ramp3. The three-stop lookup: the sea's foam anchor, then the lifted
            // water, then THE WATER ITSELF (W4-1, 3A). Every value the wake can take is a convex combination
            // of the foam and this pixel's own water, so it ends as that water exactly and never leaves the
            // span between the two; the palette guard-rail (ADR 0015) still bounds the result after.
            float3 WakeFoamRamp3(float age01, float3 foam, float3 lift, float3 body)
            {
                float t = saturate(age01);
                return t <= 0.5 ? lerp(foam, lift, t * 2.0)
                                : lerp(lift, body, (t - 0.5) * 2.0);
            }

            // The lift's colour (TWIN of WakeFoamAgeing.BodyLiftChroma): keep `chroma` of the lifted water's
            // colour and grey the rest at its own luma (Rec. 601). 1 returns the lifted colour.
            float3 BodyLiftChroma(float3 lifted, float chroma)
            {
                float grey = dot(lifted, float3(0.299, 0.587, 0.114));
                return lerp(float3(grey, grey, grey), lifted, saturate(chroma));
            }

            // TWIN of WakeFoamAgeing.BodyLift (W4-1, 3A). The walk's MID stop: the water the foam rides on,
            // brightened x lift and whitened toward the foam - churned water is lighter than the water it
            // sits in and keeps its hue. The lift is floored at 1 (it never darkens the water) and capped
            // at the foam per channel (the mid stop is never brighter than the churn), so the walk's luma
            // cannot rise as it ages over any water darker than the foam. Linear colour, like the shader.
            // `chroma` (_WakeBodyLiftChroma) pales the lifted water toward its own grey before the cap at the
            // foam is taken again, so the stop still never passes the churn in any channel; a warm evening sea
            // lifted x2 no longer doubles its colour too. chroma 1 is the older full-colour stop.
            float3 WakeBodyLift(float3 body, float3 foam, float lift, float whiten, float chroma)
            {
                return lerp(min(BodyLiftChroma(min(body * max(lift, 1.0), foam), chroma), foam), foam, saturate(whiten));
            }

            // TWIN of WakeFoamAgeing.Age01FromFreshness. How OLD this patch of churn is, from the
            // buffer's FRESHNESS channel: 1 = churning right now, decaying toward 0 on its own
            // half-life. Floored off zero so a mis-tuned material divides by nothing.
            float WakeFoamAge01(float freshness, float freshFloor)
            {
                float fresh = max(freshFloor, 1e-4);
                return saturate(1.0 - freshness / fresh);
            }

            // ---- ONE FOAM LANGUAGE (water-fidelity register row 2) ------------------------------------
            // THE one place a foam colour is chosen, for every layer that has an age: the wake buffer,
            // the whitecaps and the surf's own whitewater. Owner, 2026-08-27: foam should churn
            // *"through different shades of blue, distort and fade into the ambient ocean over time"*.
            // Three layers each transcribing that walk is three languages waiting to drift apart, so
            // there is one walk: WakeFoamKnots from the sea's foam anchor into THE WATER UNDER IT, at
            // the SAME _WakeFoam* knots and _WakeBody* dials. Two layers at the same age over the same
            // water are therefore the same colour, by construction rather than by tuning — which is
            // the whole of what "one foam language" can mean.
            //
            // `body` is that water: col.rgb at the caller's own composite, the sea as it is drawn under
            // this layer, lit (W4-1, design 3A and C2). The walk ends ON it, so old foam is the water it
            // rides on in every mood, at every depth and at every hour, not a fixed anchor blue (the
            // owner's 2026-10-09 finding 3). At the end of the walk the caller's compose is
            // lerp(col, col, w): the layer leaves the pixel exactly as it found it, whatever is under it.
            // C2 (owner ruling 2026-10-11): 3A first saved the body BEFORE the light layers, and at noon
            // the sky reflection and the rest lift the sea well above that, so an old wake ended darker
            // than its water and read as a stripe. Each layer keeps its own strength.
            //
            // `legacy` is what that layer drew before the walk existed and `strength` 0 returns it
            // BIT-EXACTLY (the A/B every knob in this shader ships under). col.rgb ONLY (P1, rule 5).
            float3 FoamAgedColor(float age01, float3 legacy, float strength, float3 body)
            {
                float s = saturate(strength);
                if (s <= 0.001) return legacy;

                float t     = WakeFoamKnots(age01, _WakeFoamWhiteHold, _WakeFoamBlueReach, _WakeFoamDeepReach);
                float3 lift = WakeBodyLift(body, _PaletteFoam.rgb, _WakeBodyLift, _WakeBodyWhiten, _WakeBodyLiftChroma);
                float3 ramp = WakeFoamRamp3(t, _PaletteFoam.rgb, lift, body);
                return lerp(legacy, ramp, s);
            }

            // The colour this patch of wake foam should be composed toward, given how recently it was
            // churned — the wake's adapter onto the shared walk above.
            //
            // THE AGE COMES FROM THE FRESHNESS CHANNEL, NOT THE COVERAGE. #665 used the coverage on the
            // reasoning that a decaying buffer's surviving coverage is its age. Measured, that cannot
            // work: coverage saturates at 1.0 within ~0.4 s of deposit, and WakeFoamCoverage above has
            // already thresholded and posterized it before anything can read it - so the proxy's input
            // could only ever take three values ({0, 0.425, 0.85} at the shipped material) and 72-81% of
            // a visible wake drew at age exactly 0, pure white, at every speed. That is precisely the
            // owner's "the big foam band stays white - never disperses", and it is not tunable: any
            // threshold over three values still yields one flat colour for the whole band. The buffer
            // now carries a freshness CLOCK the injection MAXes and time decays, which cannot clamp
            // (FoamBuffer.Freshness). WakeFoamAgeingMeasurementTests keeps the old compression red.
            //
            // _WakeFoamAgeStrength = 0 returns _FoamColor.rgb unchanged: the shipped single-white compose,
            // bit-exact. `body` is the water this texel rides on (col.rgb at the wake's composite), where
            // the walk ends.
            float3 WakeFoamAgedColor(float freshness, float3 body)
            {
                return FoamAgedColor(WakeFoamAge01(freshness, _WakeFoamFreshFloor),
                                     _FoamColor.rgb, _WakeFoamAgeStrength, body);
            }

            // ---- the FAKED sky reflection (single-pass, in-shader; col.rgb dressing ONLY) --------------------
            // Returns an additive RGB contribution: a clean mirror-like sheen on CALM water that reflects the
            // CURRENT SKY (the day/night _DayNightTint) as a vertical-ish smear, plus a brighter SUN STREAK /
            // glitter sitting toward the global sun (_SunDir), the whole thing fading + smearing as the sea
            // roughens (strength/sharpness above). NO reflection camera / extra pass: the "reflection" is the
            // sky colour stamped down the surface as a stylized vertical band — the pixel-art cue for a mirror.
            //   worldXY   — pixel-snapped world position (for the smear band + glitter noise; pixelized inside).
            //   surf      — the layer-2 surface noise (0..1) so the reflection ripples WITH the swell at calm.
            //   swellCrest— the rolling-swell crest factor (0..1) so the mirror brightens on the lit swell faces.
            //   t         — _Time.y (the glitter twinkles).
            // Everything here is pixelized (pixel-art faithful, §3) and additive to col.rgb (P1, rule 5).
            // ---- WARM LIGHT ABOVE THE LOW SUN (twin: WaterLowSun.WarmLightWeight; see the property) ----------
            // How coloured the light is: 0 for a grey or white tint and while no cycle runs, rising to 1 between
            // the saturations _WarmLight.z and .w. A plain smoothstep of the tint, nothing stored.
            float WarmLightWeight()
            {
                float tintSum = _DayNightTint.r + _DayNightTint.g + _DayNightTint.b;
                if (tintSum <= 1e-3)
                    return 0.0;
                float mx = max(_DayNightTint.r, max(_DayNightTint.g, _DayNightTint.b));
                float mn = min(_DayNightTint.r, min(_DayNightTint.g, _DayNightTint.b));
                float sat = mx <= 1e-5 ? 0.0 : (mx - mn) / mx;
                return smoothstep(_WarmLight.z, max(_WarmLight.w, _WarmLight.z + 1e-4), sat);
            }
            // The warm light's weight OUTSIDE the low-sun window, set in frag() ahead of SkyReflection and the
            // hue hold: WarmLightWeight() x (1 - LowSunWeight()), so inside the window the low-sun dials keep the
            // last word. Static: per invocation, 0 until set (0 = the mirror and the hold exactly as before).
            static float hhWarmLight = 0.0;

            float LowSunWeight();

            // Leave the twilight reflections alone. Fade both effects in above the night cutoff.
            float GlintGroupShare(float glintSea)
            {
                float twilight = max(_NightSunCutoff, 1e-4);
                return saturate(_SunGlintGroups.x) * glintSea * smoothstep(twilight, 2.0 * twilight, _SunElevation);
            }

            // One drifting anchor per patch. Grow a short stroke and a broken reflection beside it
            // as the light passes. The projected crest tangent has rise -sx/sy, weighted by the
            // tangent's horizontal share squared to avoid upright strokes and flips at sy = 0.
            // Twin: WaterReflection.GlintGroup. All distances below are whole art cells.
            float GlintGroup(float2 pp, float2 slope, float t)
            {
                float span = max(floor(_SunGlintGroups.y + 0.5), 1.0);
                float2 drift = float2(t * 0.5, -t * 0.3);
                float2 cell = floor((pp + drift * max(_SunStreakBreak.y, 1e-3)) * max(_PixelsPerUnit, 1.0));
                float2 id = floor(cell / span);
                float2 jitter = float2(FoamHash21(id + RIPPLE_BREAK_SEED_A), FoamHash21(id + RIPPLE_BREAK_SEED_B));
                float2 d = cell - id * span - floor(jitter * span);
                float flash = FoamValueNoise(id + jitter + drift + RIPPLE_BREAK_SEED_C);
                float cut = saturate(_SunStreakBreak.z);
                if (flash < cut) return 0.0;
                float energy = saturate((flash - cut) / max(1.0 - cut, 1e-5));
                float rise = -slope.x * slope.y / max(dot(slope, slope), 1e-5);
                float row = d.y - floor(d.x * rise + jitter.y);
                // Scatter the companion on a second draw of the same hash. Leave one clear row between the strokes.
                float reach = max(floor(_SunGlintTame.y), 1.0);
                float side = jitter.y < 0.5 ? 1.0 : -1.0;
                float stagger = floor((frac(jitter.x * 8.0 + 0.5) - 0.5) * span * 0.5);
                float gap = 2.0 + floor(abs(jitter.y - 0.5) * reach * 2.0);
                float wings = floor(energy * reach + jitter.x);
                float core = step(abs(d.x), 1.0 + wings) * step(abs(row), 0.0);
                // At least a third of the groups are a single dash, so no one shape repeats down the columns.
                float echo = step(abs(d.x - stagger), floor(energy * reach + jitter.y)) * step(abs(row - side * gap), 0.0)
                           * step(0.35, frac(jitter.y * 8.0 + 0.5));
                // Only the centre of a strong flash reaches full light. Keep its wings and the
                // companion at a second flat tone, lifted when the low sun tints the water.
                float hot = core * step(abs(d.x), 0.0) * step(cut, energy);
                float soft = lerp(saturate(_SunGlintTame.z), 0.5, LowSunWeight() + hhWarmLight);
                return max(hot, soft * max(core, echo));
            }

            float3 SkyReflection(float2 worldXY, float2 waveSlopeXY, float surf, float swellCrest, float t)
            {
                float strength = ReflectionStrength();
                if (strength <= 0.001)
                    return float3(0, 0, 0);                 // master 0 / storm => no reflection (today's look)
                float sharp = ReflectionSharpness();        // 1 = mirror, 0 = smeared

                // (1) the reflected SKY colour: the current day/night sky (_DayNightTint) when the cycle runs,
                // else the material's authored _ReflectionColor. _ReflectionSkyTint dials how much of the live
                // sky vs the base colour shows, so the mirror reads warm at dusk / dark at night / bright at noon.
                // The global defaults to (0,0,0,0) when the day/night controller is NOT running (e.g. a bare art
                // scene / editor preview); a near-zero sum therefore means "unset" -> fall back to _ReflectionColor
                // (NOT a black sky). This mirrors the specular's `_SunDir == 0` fallback convention above.
                float tintSum = _DayNightTint.r + _DayNightTint.g + _DayNightTint.b;
                bool cycleOn = tintSum > 1e-3;                                    // controller is pushing a real tint
                // Under a warm light above the low sun the high sky the sea mirrors is still blue: the light's
                // colour gives up _WarmLight.y of its share (hhWarmLight 0 = the shipped share, bit for bit).
                float skyTintShare = saturate(_ReflectionSkyTint) * (1.0 - saturate(_WarmLight.y) * hhWarmLight);
                float3 sky = cycleOn ? lerp(_ReflectionColor.rgb, _DayNightTint.rgb, skyTintShare)
                                     : _ReflectionColor.rgb;

                // (2) the vertical-ish SMEAR: a stylized mirror stamps the sky DOWN the surface as a soft band.
                // A SHARP (calm) reflection is a tight band; a smeared (rough) one is broad. We build a 0..1
                // band factor from the pixelized world-Y modulated by the surface ripple (so the mirror wavers
                // with the swell at calm) — widen it as sharpness drops so it scatters across the chop.
                float smearLen = max(_ReflectionSmear, 1e-3) * lerp(4.0, 1.0, sharp);   // soft => longer smear
                float2 pp = Pixelize(worldXY);
                // a slow vertical wander so the reflected band isn't a ruler-flat line (rides the surface noise).
                float bandPhase = (pp.y + (surf - 0.5) * smearLen) / smearLen;
                float band = 0.5 + 0.5 * sin(bandPhase * 6.2831853);                    // 0..1 vertical smear
                // sharpen the band toward a crisp mirror streak at calm; flatten (more uniform) when smeared.
                band = pow(saturate(band), lerp(0.4, 3.0, sharp));

                // ---- THE MIRROR (owner ruling 2026-09-02) -------------------------------------------------
                // The band above is a stripe of a FIXED wavelength; a mirror has none. What a mirror has is a
                // SURFACE: a level facet returns the sky to the eye and a tilted one returns something else,
                // so the sheen breaks up precisely where the water tilts — and nowhere else.
                //
                // The tilt is the SHARED wave field's own analytic slope (ADR 0018: one field, one slope, one
                // computation — never a second sampler and never a re-derived phase), read at the drawn
                // frequency scale and already pixelized on the world PPU grid, so the break-up is pixel-art by
                // inheritance like every other layer.
                //
                // 1/(1 + k·|slope|): exactly _MirrorSheen on dead-flat water, falling smoothly and without a
                // knee as the surface tilts, never negative and never clipping. Chop dissolves it for free —
                // chop IS tilt — which is register row 13 ("the mirror fades with the wind, not with the sea
                // under it") answered by construction rather than by another ramp over _Chop.
                //
                // _MirrorSheen's default is not a taste: (0.5 + 0.5·sin)³ averages 0.3125 over a period, so a
                // level facet returning that much sky puts the SAME light on a calm sea as the stripe it
                // replaces. The change is the form, not the exposure — the owner asked for a mirror, not a
                // brighter sea, and a knob is there if he wants one.
                float tilt = length(waveSlopeXY) * max(_MirrorTiltScale, 0.0);
                // THE SOFT KNEE (the open-sea audit's scratches on calm water): 1/(1 + k|s|) has a CUSP at zero
                // slope, so every crest and trough line of the fine trains, where the slope passes through 0, drew a
                // thin bright line of sky: vertical scratches over the whole calm sea. Read through the square of
                // the tilt the peak is round, so the same lines widen into soft swells of sheen. _MirrorTiltSoft 0
                // is the cusp, bit-exact (skipped); 1 the square. Twin: WaterReflection.MirrorShare.
                [branch] if (_MirrorTiltSoft > 0.0)
                    tilt = lerp(tilt, tilt * tilt, saturate(_MirrorTiltSoft));
                float mirrorShare = 1.0 / (1.0 + tilt);          // 1 on dead-flat water, falling with tilt
                float tiltShare = 1.0 - mirrorShare;             // …and its exact complement: the two sum to 1
                band = lerp(band, max(_MirrorSheen, 0.0) * mirrorShare, saturate(_MirrorForm));
                // the rolling swell's lit faces catch more sky (one body catching one sky), modest weight.
                float skyFace = lerp(0.8, 1.2, swellCrest);
                float3 reflectionRGB = sky * band * skyFace;
                // FACES THAT CATCH THE LIGHT (_SunGlintCrisp.w; twin: WaterReflection.FaceLight): a breeze's small
                // faces all returned the same sky, so the sea read as fog. Each small face (the surface noise,
                // which rides the water) returns a little more or less of it by w, on the tilted share only, so
                // a dead calm's mirror is untouched. w 0 skips it.
                // Both it and the crisp glints below need a sea (_SunGlintSea; twin: WaterReflection.GlintSeaGate):
                // on a calm the kept streak pieces lay thick over the mirror, and a fog took a breeze's sparkle.
                float glintSea = 1.0;
                [branch] if (_SunGlintSea.y > 0.0)
                    glintSea = smoothstep(_SunGlintSea.x, _SunGlintSea.y, _Chop);
                [branch] if (_SunGlintCrisp.w > 0.0)
                    reflectionRGB *= 1.0 + clamp((surf - 0.5) * 2.0 * _SunGlintCrisp.w, -0.5, 0.5) * tiltShare * glintSea;

                // (3) the SUN STREAK / glitter: a BRIGHTER smear of broken glints STRETCHED along the sun
                // direction (the classic "path of light to the sun" on calm water), fading out as the sun sets
                // (_SunElevation) and as the sea roughens. Uses the same _SunDir the specular does.
                if (_ReflectionSunStreak > 0.001)
                {
                    float2 sunXY = dot(_SunDir.xy, _SunDir.xy) > 1e-6 ? _SunDir.xy : _LightDir.xy;
                    float2 sd = normalize(sunXY + float2(1e-4, 0));
                    float2 sperp = float2(-sd.y, sd.x);
                    // ANISOTROPIC glitter coord: keep the along-sun axis, COMPRESS the cross-sun axis by the
                    // streak sharpness so a round noise cell reads as a long thin glint ELONGATED toward the sun
                    // (a tight streak at calm; broadening as sharpness drops -> the glints scatter when choppy).
                    float streakSharp = max(_ReflectionSunSharp, 0.5) * lerp(0.15, 1.0, sharp);
                    float alongSun = dot(pp, sd);
                    float crossSun = dot(pp, sperp) * streakSharp;
                    float2 sunUV = float2(alongSun, crossSun) + float2(t * 0.5, -t * 0.3);  // drift -> it twinkles
                    // a sharp, sparse glint field: ridge two pixelized noise samples so only the bright lanes show.
                    float g1 = ValueNoise(Pixelize(sunUV * 0.7));
                    float g2 = ValueNoise(Pixelize(sunUV * 1.6 + 5.3));
                    float streak = pow(saturate(1.0 - abs(g1 - g2) * 2.0), max(_ReflectionSunSharp, 1.0));
                    // SHORT CRISP GLINTS (_SunStreakBreak; twin: WaterReflection.StreakPiece): the ridge above is a
                    // contour of two noises, so over a breeze it drew long looping hairlines. Cut it into pieces y
                    // metres long that ride the glint field's own drift, drop a z share of them, and draw what is
                    // left flat: lit where the ridge passes w, dark elsewhere. x 0 skips it, bit-exact.
                    float crispLit = 0.0;
                    float oldCut = 0.0;
                    float groupTone = 0.0;
                    float groupShare = 0.0;
                    [branch] if (_SunGlintGroups.x > 0.0)
                        groupShare = GlintGroupShare(glintSea);
                    [branch] if (_SunStreakBreak.x > 0.0)
                    {
                        float piece = FoamValueNoise(Pixelize(pp / max(_SunStreakBreak.y, 1e-3) + float2(t * 0.5, -t * 0.3))
                                                     + float2(13.7, 4.1));
                        float lit = step(saturate(_SunStreakBreak.w), streak) * step(saturate(_SunStreakBreak.z), piece);
                        // TAMED GLINTS (_SunGlintTame.y/z; twin: WaterReflection.GlintCutKept): a piece still drew
                        // hooks, loops and solid chips that read as whitecaps. Cells y art cells across, riding the
                        // pieces' drift, keep only a z share of it, so strokes come short and loops and chips break.
                        [branch] if (_SunGlintTame.z < 1.0)
                        {
                            float2 glintCut = floor((pp + float2(t * 0.5, -t * 0.3) * max(_SunStreakBreak.y, 1e-3))
                                                    * (max(_PixelsPerUnit, 1.0) / max(_SunGlintTame.y, 1.0)));
                            lit *= step(FoamHash21(glintCut + float2(57.3, 11.9)), saturate(_SunGlintTame.z));
                        }
                        [branch] if (groupShare > 0.0)
                        {
                            oldCut = lit;
                            groupTone = GlintGroup(pp, waveSlopeXY, t);
                            lit = lerp(lit, groupTone, groupShare);
                        }
                        streak = lerp(streak, lit, saturate(_SunStreakBreak.x));
                        crispLit = lit;
                    }
                    // only when the sun is up (or the cycle is off, in which case _SunElevation is 0 -> treat as day).
                    float sunUp = cycleOn ? saturate(_SunElevation) : 1.0;
                    // ---- GLITTER NEEDS RIPPLES (the same ruling, the other half of the surface) -----------
                    // A glint is a facet turned by chance to send the SUN at the eye, which is the one thing a
                    // LEVEL facet cannot do — it is already sending the sky. So the streak rides tiltShare,
                    // the exact complement of the mirror above: the two are one surface accounted for once.
                    //
                    // This is not a tidy identity, it is what the first mirror plate demanded. With the 1.6 m
                    // stripe gone the glitter was left as the loudest thing on a dead calm — a dense field of
                    // fine vertical glints over the whole frame, which reads as RAIN, not as a mirror. It was
                    // always there; the rug was hiding it. A dead calm now returns the sky and almost no
                    // glitter, a light air breaks both ways, and the path lights up as soon as there is a
                    // ripple to light it. _MirrorForm 0 leaves the shipped all-over glitter untouched.
                    float glitterTilt = lerp(1.0, tiltShare, saturate(_MirrorForm));
                    reflectionRGB += sky * streak * _ReflectionSunStreak * sunUp * glitterTilt;
                    // CRISP GLINTS (_SunGlintCrisp; twin: WaterReflection.CrispGlint): the kept pieces were drawn
                    // at the streak's own faint level, under the mirror's tilt share. Where a piece's facet faces
                    // the sun (its downhill toward the sun, past cosine y) it shines x brighter, flat, and keeps
                    // at least z of the sun when the sun is low, where it takes the sun glitter's warm colour
                    // (a low sun's sky is too dark to light a glint). x 0 skips it.
                    [branch] if (_SunGlintCrisp.x > 0.0)
                    {
                        float2 glintFace = -waveSlopeXY;
                        float glintCos = dot(glintFace, sd) / max(length(glintFace), 1e-5);
                        // the sun elevation by which a glint is wholly the sky's colour again
                        #define SUN_GLINT_WARM_END 0.25
                        float3 glintCol = lerp(_SunGlitterColor.rgb, sky, saturate(sunUp / SUN_GLINT_WARM_END));
                        // …and the facing comes x from a fixed share (the cut above) instead of the swell, whose
                        // slope turned every piece at once, and the add is capped at w (twin: GlintTamed)
                        float glintFacing = lerp(step(_SunGlintCrisp.y, glintCos), 1.0, saturate(_SunGlintTame.x));
                        // With groups, apply both masks after the cap so a partial share fades linearly.
                        [branch] if (groupShare > 0.0) crispLit = 1.0;
                        float3 glintAdd = glintCol * crispLit * glintFacing
                                        * _SunGlintCrisp.x * max(sunUp, saturate(_SunGlintCrisp.z)) * glintSea;
                        [branch] if (_SunGlintTame.w > 0.0)
                            glintAdd = min(glintAdd, _SunGlintTame.w);
                        [branch] if (groupShare > 0.0)
                        {
                            // The low sun loses light again to the day/night tint. Give it a second gain.
                            float gain = max(_SunGlintGroups.z, 0.0);
                            glintAdd *= lerp(oldCut, groupTone * gain * lerp(gain, 1.0, sunUp), groupShare);
                        }
                        reflectionRGB += glintAdd;
                    }
                }

                return reflectionRGB * strength;
            }

            // ---- night factor: how DARK is the sky right now? (gates the moon + stars) -----------------------
            // Mirrors WaterReflection.NightFactor (the headless determinism twin) AND the boat-light night gate
            // convention: Rec.601 luma of the day/night tint -> darkness -> smoothstep over the dusk ramp. 0 in
            // full daylight, 1 at deep night, a smooth dusk rise between (the moon/stars fade in as the sky
            // darkens). When the day/night cycle is NOT running the tint is near-black/unset; we treat that as
            // DAY (returns 0 -> no phantom night moon in a bare art scene / editor preview), the same "unset"
            // convention the reflection/specular/palette layers use. col.rgb dressing only (P1, rule 5).
            float NightFactor()
            {
                float tintSum = _DayNightTint.r + _DayNightTint.g + _DayNightTint.b;
                if (tintSum <= 1e-3)
                    return 0.0;                                   // cycle off / unset -> treat as day (no moon)
                float tintLum = max(0.0, dot(_DayNightTint.rgb, float3(0.299, 0.587, 0.114)));
                float darkness = saturate(1.0 - tintLum);
                float lo = saturate(_NightStart);
                float hi = saturate(_NightStart + max(_NightSoftness, 1e-4));
                float night = smoothstep(lo, hi, darkness);
                // Sun still up -> no night content (twin: WaterReflection.NightFactor with sunElevation).
                // _SunElevation 0 (unset, or the horizon) leaves the darkness gate as it was.
                if (_NightSunCutoff > 1e-4)
                    night *= 1.0 - smoothstep(0.0, _NightSunCutoff, _SunElevation);
                return night;
            }

            // ---- sun glitter gate: the GOLDEN-HOUR window over the sun's elevation ---------------------------
            // The daytime/dusk twin of NightFactor: a smooth 0..1 window over _SunElevation that peaks when the
            // sun is LOW but UP (the long glitter path across the water at dawn/dusk), fading to 0 by high sun
            // (a high sun glints via the specular layer, not a column) and 0 below the horizon (the moon's
            // glitter takes over at night). The window: rises 0 -> 1 across elevation 0..RISE_END, holds 1
            // through the golden-hour band, falls 1 -> 0 across FALL_START..FALL_END. When the day/night cycle
            // is NOT running _SunElevation is 0 (unset) -> the gate is 0 -> no phantom glitter in a bare art
            // scene / editor preview (the same "unset" convention the moon/night content uses). Mirrors
            // WaterReflection.SunGlitterGate EXACTLY (the headless determinism twin; window constants pinned
            // in WaterReflectionTests). col.rgb dressing only (P1, rule 5).
            #define SUN_GLITTER_RISE_END   0.02
            #define SUN_GLITTER_FALL_START 0.35
            #define SUN_GLITTER_FALL_END   0.5
            float SunGlitterGate(float sunElevation)
            {
                float rise = smoothstep(0.0, SUN_GLITTER_RISE_END, sunElevation);
                float fall = 1.0 - smoothstep(SUN_GLITTER_FALL_START, SUN_GLITTER_FALL_END, sunElevation);
                return saturate(rise * fall);
            }

            // ---- LOW SUN: one window over the sun's elevation (twin: WaterLowSun.Weight) ----------------------
            // 0 at and below _LowSunWindow.x (the sun well under the horizon: the night is untouched), rising to
            // 1 at the horizon, held to .y, and 0 again at and above .z (the high-sun day is untouched, exactly).
            // 0 while no day/night cycle runs (tint unset), the convention every sky term here uses.
            float LowSunWeight()
            {
                float tintSum = _DayNightTint.r + _DayNightTint.g + _DayNightTint.b;
                if (tintSum <= 1e-3)
                    return 0.0;
                float below = smoothstep(min(_LowSunWindow.x, -1e-4), 0.0, _SunElevation);
                float high  = 1.0 - smoothstep(_LowSunWindow.y, max(_LowSunWindow.z, _LowSunWindow.y + 1e-4),
                                               _SunElevation);
                return saturate(below * high);
            }

            // How coloured the light is, as a share of the saturation a full sheen needs (twin:
            // WaterLowSun.Colourful). A grey tint (overcast, fog) returns 0: no sunset on the water.
            float LowSunColourful()
            {
                float mx = max(_DayNightTint.r, max(_DayNightTint.g, _DayNightTint.b));
                float mn = min(_DayNightTint.r, min(_DayNightTint.g, _DayNightTint.b));
                float sat = mx <= 1e-5 ? 0.0 : (mx - mn) / mx;
                return saturate(sat / max(_LowSunWindow.w, 1e-3));
            }

            // How bright the light is (twin: WaterLowSun.Bright): its strongest channel. A sky glows no more
            // than the light it gives, so a storm's dark dusk and the blue hour get little sheen and none at black.
            float LowSunBright()
            {
                return saturate(max(_DayNightTint.r, max(_DayNightTint.g, _DayNightTint.b)));
            }

            // The glowing sky the sea mirrors at low sun, as an ADD made before the foam and the grade and
            // divided by the tint here, so that on screen it is the authored colour (twin: WaterLowSun.Sheen*).
            //   pp        : pixel-snapped world position
            //   faceSigned: the sea's one facing (+1 = a face tipped to the sun)
            //   weight    : LowSunWeight()
            float3 LowSunSheen(float2 pp, float faceSigned, float weight)
            {
                // No glowing sky in rain: the sheen is gone at full rain (twin: WaterLowSun.Clear).
                float amount = max(_LowSunSheen.x, 0.0) * weight * LowSunColourful() * LowSunBright()
                             * (1.0 - saturate(_RainIntensity));
                if (amount <= 0.0005)
                    return float3(0, 0, 0);
                float2 sunXY = dot(_SunDir.xy, _SunDir.xy) > 1e-6 ? _SunDir.xy : _LightDir.xy;
                float2 sdir = normalize(sunXY + float2(1e-4, 0));
                float2 fromViewer = pp - _WorldSpaceCameraPos.xy;
                float  toward = saturate(0.5 + 0.5 * dot(fromViewer, sdir) / max(_LowSunSheen.z * unity_OrthoParams.y, 1e-3));
                float3 sky = lerp(_LowSunSkyFar.rgb, _LowSunSkyNear.rgb, toward);
                float  lane = 1.0 - smoothstep(0.0, max(_SunGlitterDash.z, 1e-3) * 2.0,
                                               abs(dot(fromViewer, float2(-sdir.y, sdir.x))));
                float  relief = max(1.0 + _LowSunSheen.y * faceSigned, 0.0);
                float  lift = 1.0 + max(_LowSunSheen.w, 0.0) * lane * toward;
                float3 tint = max(_DayNightTint.rgb,
                                  float3(DN_COMP_MIN_CHANNEL, DN_COMP_MIN_CHANNEL, DN_COMP_MIN_CHANNEL));
                return sky * (amount * relief * lift) / tint;
            }

            // What the finished sea is multiplied by so that, after the overlay, it has taken the light's
            // brightness whole and only (1 - share) of its colour (twin: WaterLowSun.HueHoldFactor):
            // sea * factor * tint == sea * lerp(tint, luma(tint), share), per channel.
            float3 LowSunHueHoldFactor(float share)
            {
                float3 tint = max(_DayNightTint.rgb,
                                  float3(DN_COMP_MIN_CHANNEL, DN_COMP_MIN_CHANNEL, DN_COMP_MIN_CHANNEL));
                float  grey = dot(tint, float3(0.299, 0.587, 0.114));
                return lerp(tint, float3(grey, grey, grey), saturate(share)) / tint;
            }

            // ---- SUN SPARKLES (the sun path's form 1; twin: WaterLowSun.SparkleLitShare / SparkleLength) ----
            // A grid of cells, read where SunSparkleDrift has carried it (world-fixed at drift 0). Each cell holds at most one short LEVEL dash (this is a 3/4 view: a
            // glint on a wavelet is foreshortened into a level stroke whatever the sun's bearing). A dash lives
            // one cycle: it is born short, flares to full length and dies short, then the cell draws a new
            // place and a new chance. `lit` is the share of cells lit here (the lane's envelope), so the path
            // is made of MORE glints, never of brighter ones. Pure in (pp, t): nothing is stored.
            // How far the sparkle grid has been carried by time t: the wind chop's own direction and speed (its
            // scroll in WindChop, less the shoal term), scaled by _SunGlitterDrift. ADDED to the world position the
            // grid is read at, the chop's own convention, so the glints move with the ripples. 0 = world-fixed.
            float2 SunSparkleDrift(float t)
            {
                if (_SunGlitterDrift <= 0.0) return float2(0.0, 0.0);
                float2 dir = normalize(_WindDir.xy + float2(0, 1e-4));
                float lambda = 1.0 / max(BandFreq(_WindChopScale), 1e-4);
                float speed = DispersionBandSpeed(_WindChopSpeed, _DispersionChopMult, lambda);
                return dir * (speed * t * _SunGlitterDrift);
            }

            float SunSparkle(float2 pp, float lit, float t)
            {
                float2 cellSize = max(_SunGlitterCell.xy, float2(1e-3, 1e-3));
                float2 g    = pp / cellSize;
                float2 cell = floor(g);
                float  cyc  = t * max(_SunGlitterCell.w, 0.0) + Hash21(cell + 3.1) * 7.0;
                float  gen  = floor(cyc);
                float  life = frac(cyc);
                if (Hash21(cell + gen * 5.3 + 1.7) >= saturate(lit))
                    return 0.0;
                float2 h     = Hash22(cell + gen * 17.0);
                float2 d     = (frac(g) - lerp(float2(0.25, 0.25), float2(0.75, 0.75), h)) * cellSize;
                float  px    = 1.0 / max(_PixelsPerUnit, 1.0);
                // the pulse in three steps (short, long, short): a pixel sparkle, not a fade
                float  pulse = 1.0 - abs(life * 2.0 - 1.0);
                float  grow  = pulse > 0.66 ? 1.0 : (pulse > 0.25 ? 0.5 : 0.0);
                float  halfLen = max(_SunGlitterDash.x * lerp(0.35, 1.3, h.x) * grow, px * 0.5);
                float  halfWid = max(_SunGlitterDash.y, px * 0.5);
                float  dash = step(abs(d.x), halfLen) * step(abs(d.y), halfWid);
                return dash * step(0.08, pulse);
            }

            // ---- moon direction: the LIVING moon's current arc position (or a fallback) ----------------------
            // Prefer the published _MoonDir global (the MoonCycle service sweeps it east->west across the night,
            // so the reflected disc + glitter TRAVEL over the water). When no MoonCycle is running (_MoonDir == 0,
            // e.g. a bare art scene / editor preview) fall back to a believable FIXED moon roughly OPPOSITE the
            // sun (negated _SunDir), or a +Y night arc if the sun dir is unset too. Mirrors
            // WaterReflection.MoonDirection for the fallback branch (the headless determinism twin). Normalized.
            float2 MoonDir()
            {
                if (dot(_MoonDir.xy, _MoonDir.xy) > 1e-6)
                    return normalize(_MoonDir.xy);               // the live, moving moon (MoonCycle)
                float2 opp = -_SunDir.xy;                        // fallback: opposite the sun
                return dot(opp, opp) > 1e-6 ? normalize(opp) : float2(0, 1);
            }

            // ---- SKY CONTENT reflection: drifting CLOUDS + the MOON glitter path + faint STARS ---------------
            // The ¾ top-down camera never shows the sky, so the water's reflection is the ONLY window onto it.
            // This composes three additive col.rgb layers ON TOP of the sky-COLOUR + sun mirror (SkyReflection):
            //   (1) CLOUDS  — soft elongated pale bands scrolling along the SHARED sim wind (_WindWorld) so the
            //                 sky drifts WITH the grass/water; tinted by the current sky (warm at dusk). Day+night.
            //   (2) MOON    — a brighter reflected disc + a shimmering VERTICAL GLITTER PATH (the classic
            //                 moonlight-on-water column: broken, wavy, animated highlights descending toward the
            //                 viewer from the moon's reflected position). NIGHT-gated; reads on CALM night water.
            //   (3) STARS   — tiny twinkling glints, very sparse + faint. NIGHT-gated.
            // ALL of it inherits the existing sea-state fade (strong on CALM, gone in a storm) via ReflectionStrength
            // and the sharpness smear, and the moon/stars additionally gate by night. Everything is pixelized
            // (pixel-art faithful, §3) and ADDED to col.rgb — it NEVER touches depth/clip/the deep tint/the
            // caustic gate/_WaterLevel (P1 integrity, CLAUDE.md rule 5). _SkyReflectionStrength = 0 = today's look.
            //
            // OUTPUT SPLIT (the complete-dark fix): the content comes back in TWO parts so the caller composites
            // each where it SURVIVES the day/night multiply overlay (ADR 0013):
            //   dayRGB   — the daylit share (the clouds' day portion). Added PRE-grade, exactly where the whole
            //              layer used to sit, so the DAYLIGHT look is pixel-identical to before the split
            //              (night = 0 puts 100% of the content here).
            //   nightRGB — the COMPENSATED share: the NIGHT-GATED content (moon disc + glitter path + stars +
            //              the clouds' night portion) PLUS the golden-hour SUN glitter path (sun-gated, not
            //              night-gated — it rides this bucket so the dusk tint's multiply can't mute its warm
            //              gold; at midday the tint is ~1 so the compensation is a natural no-op, and the gate
            //              is ~0 there anyway). Added AFTER the palette grade, PRE-COMPENSATED by the
            //              divide-by-tint pattern (see DN_COMP_MIN_CHANNEL above) so complete dark doesn't
            //              crush the moon/stars to ~3%, and so the grade's saturated deep-night floor can't
            //              re-flatten them either.
            //   The two parts always SUM to the layer's original value, so dusk carries no discontinuity in the
            //   pre-compensation content — only the compensation boost changes as the night gate rises.
            //
            //   worldXY    — pixel world position (pixelized inside each layer for the pixel-art read).
            //   surf       — the layer-2 surface noise (0..1) so the sky ripples WITH the swell at calm.
            //   swellCrest — the rolling-swell crest factor (0..1) so the sky brightens on the lit swell faces.
            //   t          — _Time.y (clouds drift, the moon glitter shimmers, stars twinkle).
            void SkyContentReflection(float2 worldXY, float surf, float swellCrest, float t,
                                      out float3 dayRGB, out float3 nightRGB)
            {
                // out params must be fully written on EVERY path (HLSL) — zero them before any early return.
                dayRGB = float3(0, 0, 0);
                nightRGB = float3(0, 0, 0);

                float master = saturate(_SkyReflectionStrength);
                if (master <= 0.001)
                    return;                                       // sky content off -> the pre-feature look

                // The SAME sea-state fade + sharpness the sky-colour mirror uses: clouds/moon/stars die in chop.
                float seaState = ReflectionStrength();            // strong on glass -> 0 by the fade-chop / storm
                if (seaState <= 0.001)
                    return;                                       // a storm doesn't mirror the sky either
                float sharp = ReflectionSharpness();              // 1 = crisp mirror, 0 = smeared
                float night = NightFactor();                      // 0 day .. 1 deep night (moon/stars gate)

                // the current reflected SKY colour (warm dusk / dark night / bright noon) — clouds borrow it so
                // they tint with the time of day; reuse the SkyReflection fallback convention for an unset cycle.
                float tintSum = _DayNightTint.r + _DayNightTint.g + _DayNightTint.b;
                bool cycleOn = tintSum > 1e-3;
                float3 sky = cycleOn ? lerp(_ReflectionColor.rgb, _DayNightTint.rgb, saturate(_ReflectionSkyTint))
                                     : _ReflectionColor.rgb;

                float2 pp = Pixelize(worldXY);

                // ---- the LIVING MOON's state, read FIRST (the clouds' night share below is moonlit) ---------
                // moonBright: live brightness (illuminated-fraction × presence) — fall back to 1 (full) if unset.
                // moonPresence: 0..1 above-horizon (fades the moon at the horizons) — fall back to 1 if unset.
                bool moonStateOn = (abs(_MoonPhaseState.x) + abs(_MoonPhaseState.y)
                                  + _MoonPhaseState.z + _MoonPhaseState.w) > 1e-4;
                float moonBright   = moonStateOn ? _MoonPhaseState.z : 1.0;
                float moonPresence = moonStateOn ? _MoonPhaseState.w : 1.0;
                float terminator   = moonStateOn ? _MoonPhaseState.y : -1.0;   // -1 = full disc by default

                // ---- (1) drifting CLOUDS (day + night) ------------------------------------------------------
                // Soft, elongated pale bands scrolled along the shared sim wind. Built from a couple of FBM
                // samples on a coord COMPRESSED across the wind so the cloud cells elongate into wisps ALONG it
                // (like the wind-streaked foam). _CloudSoftness widens the soft edge (crisp puffs -> wispy veil).
                if (_CloudStrength > 0.001)
                {
                    float2 wind = _WindWorld.xy;
                    float2 wdir = dot(wind, wind) > 1e-6 ? normalize(wind) : float2(1, 0);   // +X creep fallback
                    float2 wperp = float2(-wdir.y, wdir.x);
                    float2 drift = wdir * (_CloudDriftSpeed * t);
                    // CAMERA-ANCHORED like the moon disc below (float2 anchor = _WorldSpaceCameraPos.xy): distant
                    // clouds are a reflection of the sky at infinity, so they must STAY PUT as the follow-cam
                    // tracks the sailing boat and drift ONLY with the wind at _CloudDriftSpeed. Sampling the FBM
                    // on the raw worldXY made the pattern scroll past at BOAT speed — which is why lowering
                    // _CloudDriftSpeed never fixed it (that dial only rode ON TOP of the boat-motion scroll).
                    // Subtracting the camera ground position cancels the boat motion; _WorldSpaceCameraPos is a
                    // URP built-in already read by the moon anchor — no new uniform. col.rgb-only, deterministic.
                    // anisotropic cloud coord: stretch ALONG the wind (compress the cross axis) so cells elongate.
                    // …but wholly camera-anchored, the clouds rode the GLASS: on a pan they stayed put on the screen
                    // while the sea slid under them, and read as pale marks on a lens (the open-sea audit). They are
                    // anchored to _CloudCameraShare of the camera's ground position: 1 = the screen (the older look,
                    // bit-exact), 0 = the water. Between, the reflection slides with the sea but slower than it, the
                    // parallax of a distant sky, so they belong to the water without scrolling past at boat speed.
                    // Twin: WaterReflection.CloudAnchor.
                    float2 cloudAnchor = _CloudCameraShare >= 1.0 ? _WorldSpaceCameraPos.xy
                                                                  : _WorldSpaceCameraPos.xy * saturate(_CloudCameraShare);
                    float2 cp = ((worldXY - cloudAnchor) + drift) * max(_CloudScale, 1e-4);
                    float2 capr = float2(dot(cp, wdir), dot(cp, wperp) * 2.5);
                    // SHORTER CLOUD BANDS (_CloudForm; twin: WaterReflection.CloudSqueeze): squeezed 2.5 across the
                    // wind, the bands lay one long soft diagonal sweep across calm open water. x sets that squeeze
                    // instead (lower = shorter, rounder clouds; 0 = 2.5, as before).
                    [branch] if (_CloudForm.x > 0.0)
                        capr.y *= _CloudForm.x / 2.5;
                    float clouds = Fbm(Pixelize(capr));            // 0..1 broad fractal field (pixelized inside Fbm)
                    // shape into bands: a soft threshold makes pale clumps with gaps of clear sky between.
                    float soft = lerp(0.05, 0.4, saturate(_CloudSoftness));
                    float cloudMask = smoothstep(0.5 - soft, 0.5 + soft, clouds);
                    // the clouds ripple a touch with the surface at calm, and catch a little more light on crests.
                    // In flat tones (_CloudTones) the rippled cover is then cut to its tones, so the ripple only moves
                    // where a tone starts (its strength is kept) and each tone is one flat level.
                    cloudMask *= lerp(0.85, 1.15, surf) * lerp(0.9, 1.1, swellCrest);
                    if (_CloudTones >= 0.5)
                        cloudMask = CloudToneFlat(cloudMask);
                    // pale cloud colour, gently tinted toward the current sky (warm at dusk, cool at night).
                    float3 cloudCol = lerp(_CloudColor.rgb, sky, 0.35);
                    float3 cloudTerm = cloudCol * cloudMask * _CloudStrength;
                    // SPLIT by the night factor: the day share stays in the pre-grade composite (daylight is
                    // pixel-identical — night = 0 routes ALL of it here). The night share joins the compensated
                    // post-grade add — but MOONLIT and FAINT (owner playtest 2026-07-23, the "whole sea becomes
                    // white" defect): the compensated bucket cancels the day/night multiply EXACTLY, so a
                    // full-strength night share painted daylight-strength cloud bands over a sea the overlay had
                    // dimmed to a few percent — a milky veil that smothered every water detail from dusk on
                    // (rendered-frame evidence in the fix PR). Clouds are a REFLECTION of the sky, not a light
                    // source: at night they read only by MOONLIGHT — gated by the moon's presence × live
                    // brightness (the same _MoonPhaseState the disc reads; the no-MoonCycle fallback of 1 keeps
                    // a bare-scene preview sane) and scaled to _CloudMoonlitVis (default 0.35: faint moonlit
                    // bands under a full moon, gone on a moonless night). _CloudMoonlitVis = 1 restores the
                    // pre-fix full-strength night share EXACTLY (the legacy passthrough). The moon disc /
                    // glitter / stars / beam / rain rings are genuine light content and keep their bucket
                    // untouched. C# twin: WaterReflection.MoonlitCloudVisibility — change both in lockstep.
                    dayRGB += cloudTerm * (1.0 - night);
                    float moonlitVis = saturate(moonPresence * moonBright)
                                     * saturate(_CloudMoonlitVis);
                    nightRGB += cloudTerm * night * moonlitVis;
                }

                // the moon facets' shaping (twin: StarGlintMath.MoonFacet*): the hash seed, the tilt window a facet lights
                // over (0.5 = a quarter of the turn: one facet in four at a time), the solid core and the
                // ring the disc's facets fill, as shares of the disc's radius
                #define MOON_FACET_SEED 47.3
                #define MOON_FACET_LIT  0.5
                #define MOON_FACET_CORE 0.45
                #define MOON_FACET_EDGE 1.15
                #define MOON_FACET_JAG  0.6   // the core's rim, run by run, between this share of its radius and all
                // ---- (2) the LIVING MOON: a reflected disc (phase-shaped) + a vertical GLITTER PATH (night) --
                // The moon RISES/ARCS/SETS across the night (its direction comes from MoonCycle via _MoonDir) and
                // changes shape over the lunar month (the crescent/gibbous TERMINATOR comes from _MoonPhaseState),
                // dimming to a thin crescent at new moon. When no MoonCycle runs, fall back to a fixed full moon
                // opposite the sun so a bare scene still shows one. (The moon STATE — moonStateOn / moonBright /
                // moonPresence / terminator — is read at the top of this function now, because the clouds' night
                // share above is moonlit-gated by it.)
                // the moon reads when the SKY is dark (day/night) AND the moon is up + lit.
                float moonGate = night * moonPresence;
                if (moonGate > 0.001 && moonBright > 0.001 && (_MoonStrength > 0.001 || _MoonGlitter > 0.001))
                {
                    // Place the moon's reflected position out along the (current arc) moon direction from the
                    // CAMERA's ground position, so the reflection TRAVELS WITH THE VIEWER like a real reflection
                    // of a body at infinity (the classic "the moon follows you along the shore") and always lands
                    // on water NEAR the play area. (It was anchored at the height-map world centre — for St
                    // Peters that is world (0,0), the middle of the SANDBAR, bared at most tides ~40 m from the
                    // play area, so the owner literally never saw the moon.) The disc still rises/arcs/sets via
                    // the moon DIRECTION below; per-pixel it stays stable (it moves with the camera, not the pixel).
                    float2 anchor = _WorldSpaceCameraPos.xy;
                    float2 mdir = MoonDir();
                    float moonReach = max(_MoonGlitterLength, 1e-3);
                    float2 moonPos = anchor + mdir * moonReach * 0.5;     // the reflected moon disc's centre

                    // --- the disc: a soft bright spot at the reflected moon position, rippled by the surface ---
                    float2 toMoon = pp - moonPos;
                    float dMoon = length(toMoon);
                    float discR = max(_MoonSize, 1e-3);
                    float disc = 1.0 - smoothstep(discR * 0.5, discR, dMoon);
                    // the surface breaks the disc edge so it shimmers rather than reading as a hard circle.
                    disc *= lerp(0.7, 1.0, surf);
                    // PHASE / terminator: carve the lit crescent. Project the in-disc offset along the moon
                    // direction (the lit limb faces the sun); the terminator (-1 full .. +1 new) is the cut line
                    // in that normalized along-axis coord. limbT > terminator stays lit; below is the dark limb.
                    float limbT = discR > 1e-4 ? dot(toMoon, mdir) / discR : 0.0;   // -1..1 across the disc
                    float litLimb = smoothstep(terminator - 0.25, terminator + 0.25, limbT);
                    disc *= litLimb;

                    // --- the GLITTER PATH: the classic moonlight column descending toward the viewer ----------
                    // Build a coord along the moon axis (the column runs from the moon toward the camera/bottom).
                    // alongMoon grows from the moon outward; crossMoon is the lateral distance from the column.
                    float along = dot(toMoon, mdir);                      // <0 between the moon and the viewer
                    float cross = dot(toMoon, float2(-mdir.y, mdir.x));   // signed lateral offset from the column
                    // the column lives on the viewer side of the moon (along < 0) and fades over its length.
                    float colN = saturate(-along / moonReach);           // 0 at the moon -> 1 at the far end
                    float colSpan = 1.0 - colN;                          // bright near the moon, fading out
                    // the column WIDENS as it descends (a fan of glints), and the surface chop scatters it.
                    float halfWidth = discR * (0.6 + colN * 2.2) * lerp(1.0, 2.2, 1.0 - sharp);
                    float lateral = 1.0 - smoothstep(0.0, max(halfWidth, 1e-3), abs(cross));
                    // BROKEN, WAVY, ANIMATED highlights: ridge two scrolling noise samples so only bright lanes
                    // show (the glints), the lanes WAVERING with the surface and TWINKLING over time. Pixelized.
                    float2 gUV = float2(along, cross) * 0.6 + float2(-t * 0.6, sin(t * 0.7) * 0.5);
                    float g1 = ValueNoise(Pixelize(gUV));
                    float g2 = ValueNoise(Pixelize(gUV * 1.7 + 4.2));
                    float glints = pow(saturate(1.0 - abs(g1 - g2) * 2.2), 3.0);
                    // a fast shimmer flicker so the path twinkles (broken light on moving water).
                    float shimmer = 0.6 + 0.4 * sin(t * 3.1 + (along + cross) * 1.3);
                    float pathMask = colSpan * lateral * glints * shimmer;

                    // MOON FACETS (_MoonFacet; twin: StarGlintMath.MoonFacet): the disc's soft edge and the smooth ridged
                    // path read as a blurred disc with smoke under it. Here both break into short runs of art
                    // pixels (w long, each row shifted its own way) on the art grid, each lit when the moving
                    // surface turns through its own angle (surf, the star glints' idiom), so they wink with the
                    // water. The disc keeps a solid core; past it, and down the path, a facet lights only where
                    // the old envelope is strong enough to hold it, so the light thins out as before. Flat tone,
                    // no fade. Share 0 skips it, bit-exact.
                    [branch] if (_MoonFacet.x > 0.0)
                    {
                        float fl = max(_MoonFacet.w, 1.0);
                        float2 apx = floor(worldXY * max(_MoonFacet.y, 1e-3));
                        float rowShift = floor(FoamHash21(float2(apx.y, MOON_FACET_SEED)) * fl);
                        float2 fcell = float2(floor((apx.x + rowShift) / fl), apx.y);
                        float fh = FoamHash21(fcell + MOON_FACET_SEED);
                        float fh2 = FoamHash21(fcell + MOON_FACET_SEED * 2.0);
                        float tilt = saturate(1.0 - abs(frac(surf * _MoonFacet.z + fh) - 0.5) * 4.0);
                        float facetLit = step(MOON_FACET_LIT, tilt);
                        // a facet lights a (1 - LIT) / 2 share of the time; the old envelope is scaled by its
                        // inverse, so the path keeps its old darkness overall and the old glint lines' shape
                        float keep = 2.0 / max(1.0 - MOON_FACET_LIT, 1e-3);
                        // the core's own rim is jagged run by run, so no round edge is left anywhere
                        float core = 1.0 - step(discR * MOON_FACET_CORE * lerp(MOON_FACET_JAG, 1.0, fh), dMoon);
                        float ring = 1.0 - smoothstep(discR * MOON_FACET_CORE, discR * MOON_FACET_EDGE, dMoon);
                        // The moon can fall directly against the pier. Carry its facet gaps
                        // across the inner disc instead of leaving a solid half circle.
                        core *= lerp(1.0, facetLit, saturate(_SurfaceBreak.w));
                        float discF = max(core, facetLit * step(fh2, ring * keep)) * litLimb;
                        float pathF = facetLit * step(fh2, pathMask * keep);
                        disc = lerp(disc, discF, saturate(_MoonFacet.x));
                        pathMask = lerp(pathMask, pathF, saturate(_MoonFacet.x));
                    }

                    // dim the whole moon by its live brightness (thin crescent / new moon = dim) and the night-up gate.
                    // NIGHT-gated content -> the compensated post-grade part (it must survive the overlay).
                    float3 moonCol = _MoonColor.rgb;
                    nightRGB += moonCol * disc * _MoonStrength * moonGate * moonBright;
                    nightRGB += moonCol * pathMask * _MoonGlitter * moonGate * moonBright;
                }

                // ---- (3) faint STAR sparkle (night) ---------------------------------------------------------
                // Tiny, sparse, twinkling glints scattered on the surface. A high-frequency hash field thresholded
                // hard (few cells light), each cell twinkling on its OWN phase so they don't pulse together. Very
                // subtle (small default strength), gated by night. Pixelized so the stars read as single pixels.
                if (_StarStrength > 0.001 && night > 0.001)
                {
                    float2 sp = Pixelize(worldXY * max(_StarDensity, 1e-3));
                    float2 cell = floor(sp);
                    // On the FOAM lattice, not Hash21: Hash21 repeats every 50 x 20 cells, which at _StarDensity 7
                    // put the same stars back every 7.1 m across and 2.9 m up the screen, a grid in one view.
                    float h = FoamHash21(cell);                          // per-cell "is there a star here" + phase
                    // only the brightest few cells host a star (sparse); the rest are dark sky.
                    float star = smoothstep(0.985, 1.0, h);
                    if (star > 0.0)
                    {
                        // each star twinkles on its own phase (hash drives the phase offset), 0..1 brightness.
                        float phase = FoamHash21(cell + 1.7) * 6.2831853;
                        float twinkle = 0.4 + 0.6 * (0.5 + 0.5 * sin(t * max(_StarTwinkleSpeed, 0.0) + phase));
                        // GLINTS, NOT SQUARES (_StarGlint; twin: StarGlintMath): a whole star cell (1/7 m, 12-15 px)
                        // lit as one block read as a floating square. Only one or two art pixels inside the cell
                        // light (a hashed spot, sometimes a pair), and they flash when the surface under them turns
                        // through the star's own facet angle (surf, the moving surface value), so they wink with
                        // the water and not on a clock alone. x share (0 = the whole cell, exact), y art pixels
                        // per metre, z facet sharpness, w brightness.
                        [branch] if (_StarGlint.x > 0.0)
                        {
                            float n = max(floor(_StarGlint.y / max(_StarDensity, 1e-3)), 1.0);   // art px a cell
                            // the art pixel this fragment is in, counted from the first art pixel of its star cell
                            float2 inCell = floor(worldXY * _StarGlint.y)
                                          - ceil(cell / max(_StarDensity, 1e-3) * _StarGlint.y);
                            float2 spot = floor(float2(FoamHash21(cell + 5.3), FoamHash21(cell + 9.1)) * n);
                            float2 dd = abs(inCell - spot);
                            float pair = step(0.5, FoamHash21(cell + 2.9));                  // some glints are two px
                            float lit = (dd.x + dd.y < 0.5) ? 1.0 : ((pair > 0.5 && dd.y < 0.5 && inCell.x - spot.x == 1.0) ? 0.6 : 0.0);
                            float facet = saturate(1.0 - abs(frac(surf * _StarGlint.z + FoamHash21(cell + 3.7)) - 0.5) * 4.0);
                            star *= lerp(1.0, lit * facet * _StarGlint.w, saturate(_StarGlint.x));
                        }
                        // NIGHT-gated content -> the compensated post-grade part (stars must survive the overlay).
                        nightRGB += _MoonColor.rgb * star * twinkle * _StarStrength * night;
                    }
                }

                // ---- (4) the SUN GLITTER PATH: the moon column's GOLDEN-HOUR twin (dawn / dusk) -------------
                // A warm golden glitter column toward the LOW sun — the classic "path of light to the sun" that
                // stretches across calm water at dawn and dusk. Same structure as the moon's glitter path above
                // (a camera-anchored column of broken, wavy, animated glints; decorrelated noise offsets so the
                // two paths never read as copies), but gated by SunGlitterGate over _SunElevation instead of
                // night: it peaks while the sun is LOW but UP, is gone by high sun (the specular + sun streak
                // carry a high sun) and gone below the horizon (the moon takes over). Reuses the moon's geometry
                // knobs (_MoonGlitterLength = reach, _MoonSize = width basis) so the two paths stay visually
                // consistent with ONE set of tunables (rule 6). Routed into nightRGB — the COMPENSATED post-grade
                // bucket — so the dusk tint's downstream multiply can't mute the authored warm gold (at midday
                // the tint is ~1 and the compensation is a no-op; the gate is ~0 there anyway).
                float sunGate = SunGlitterGate(_SunElevation);
                if (_SunGlitterStrength > 0.001 && sunGate > 0.001)
                {
                    // direction TOWARD the sun; fall back to the material's authored light dir like the specular
                    // (the gate already returns 0 when the cycle is off, so the fallback is belt-and-braces).
                    float2 sunXY = dot(_SunDir.xy, _SunDir.xy) > 1e-6 ? _SunDir.xy : _LightDir.xy;
                    float2 sdir = normalize(sunXY + float2(1e-4, 0));
                    // CAMERA-ANCHORED like the moon (PR #143): the glitter column travels WITH the viewer like a
                    // real reflection of a body at infinity, so it always lands on water near the play area.
                    float2 sunAnchor = _WorldSpaceCameraPos.xy;
                    float sunReach = max(_MoonGlitterLength, 1e-3);
                    float2 sunPos = sunAnchor + sdir * sunReach * 0.5;   // the reflected sun's spot (no disc drawn
                                                                         // — the sun is too bright to read as one;
                                                                         // the column IS the reflection)
                    float2 toSun = pp - sunPos;
                    float sunWidthR = max(_MoonSize, 1e-3);              // shared column width basis
                    // the column runs from the sun spot toward the viewer; sAlong < 0 on the viewer side.
                    float sAlong = dot(toSun, sdir);
                    float sCross = dot(toSun, float2(-sdir.y, sdir.x));  // signed lateral offset from the column
                    float sColN = saturate(-sAlong / sunReach);          // 0 at the sun spot -> 1 at the far end
                    float sColSpan = 1.0 - sColN;                        // bright near the sun, fading out
                    // the column WIDENS as it descends and the surface chop scatters it (the sharpness smear,
                    // exactly like the moon's column — a storm doesn't mirror a sun path either).
                    float sHalfWidth = sunWidthR * (0.6 + sColN * 2.2) * lerp(1.0, 2.2, 1.0 - sharp);
                    float sLateral = 1.0 - smoothstep(0.0, max(sHalfWidth, 1e-3), abs(sCross));
                    // BROKEN, WAVY, ANIMATED glints (ridged noise lanes), pixelized; offset constants differ
                    // from the moon's so the two glitter fields are decorrelated.
                    float2 sgUV = float2(sAlong, sCross) * 0.6 + float2(-t * 0.6, sin(t * 0.7) * 0.5);
                    float sg1 = ValueNoise(Pixelize(sgUV + 13.7));
                    float sg2 = ValueNoise(Pixelize(sgUV * 1.7 + 9.1));
                    float sGlints = pow(saturate(1.0 - abs(sg1 - sg2) * 2.2), 3.0);
                    // a fast shimmer flicker so the path twinkles (broken light on moving water).
                    float sShimmer = 0.6 + 0.4 * sin(t * 3.1 + (sAlong + sCross) * 1.3);
                    float sunPathMask = sColSpan * sLateral * sGlints * sShimmer;
                    // ripple a touch with the surface at calm, like the rest of the sky content.
                    sunPathMask *= lerp(0.85, 1.15, surf);

                    // FORM 1, SPARKLES: a lane through the viewer along the sun's bearing, thickest toward the
                    // sun, with a thin scatter everywhere else. The lane sets how MANY cells are lit; chop widens
                    // it like the column above. The surface noise gathers the glints into patches.
                    if (_SunGlitterForm > 0.001)
                    {
                        float2 fromViewer = pp - sunAnchor;
                        float  vAlong = dot(fromViewer, sdir);
                        float  vCross = dot(fromViewer, float2(-sdir.y, sdir.x));
                        float  laneHalf = max(_SunGlitterDash.z, 1e-3) * lerp(1.0, 2.2, 1.0 - sharp);
                        float  lane = 1.0 - smoothstep(0.0, laneHalf, abs(vCross));
                        float  toward = saturate(0.5 + 0.5 * vAlong / sunReach);   // 0 far side .. 1 sunward
                        float  outside = saturate(_SunGlitterDash.w);
                        float  lit = saturate(_SunGlitterCell.z)
                                   * lerp(outside, 1.0, lane * lerp(0.5, 1.0, toward))
                                   * lerp(0.4, 1.6, surf);
                        sunPathMask = lerp(sunPathMask, SunSparkle(Pixelize(worldXY + SunSparkleDrift(t)), lit, t) * max(_SunGlitterSpark, 0.0), saturate(_SunGlitterForm));
                    }

                    // THE GLINT'S CEILING (_SunGlitterCeil; twin: WaterLowSun.GlintCeiling): a glint at the sparkle
                    // gain adds several times the bloom threshold, so the grade's bloom spread each into a soft gold
                    // blot off the art grid. Here one glint adds at most y, under the bloom, and stays a crisp art
                    // pixel. x = 0 skips this, bit-exact.
                    [branch] if (_SunGlitterCeil.x > 0.0)
                        sunPathMask = lerp(sunPathMask,
                                           min(sunPathMask, max(_SunGlitterCeil.y, 0.0) / max(_SunGlitterStrength * sunGate, 1e-4)),
                                           saturate(_SunGlitterCeil.x));
                    // sun-gated content -> the compensated post-grade bucket (survives the dusk tint).
                    nightRGB += _SunGlitterColor.rgb * sunPathMask * _SunGlitterStrength * sunGate;
                }

                // master + the SAME sea-state fade the sky-colour mirror gets (clouds/moon/stars/sun glitter
                // all die in chop).
                dayRGB *= master * seaState;
                nightRGB *= master * seaState;
            }

            // ---- the BOAT SPOTLIGHT term: REVEAL the WATER from WITHIN this shader (ADR 0016) -----------------
            // The boat's additive QUAD lights LAND, but the URP 2D renderer draws this water shader OVER the quad
            // regardless of sorting order — so the water lights ITSELF from the published globals (_BoatLight*).
            // For this water pixel's worldXY it computes the cone WEIGHT (a SCALAR 0..1+: lamp->pixel within range +
            // within the cone half-angle, radial × angular falloff × intensity × gain), scales it by the SAME
            // night-gate the land cone uses (off by day, full at deep night, off-by-dawn), and RETURNS THAT WEIGHT.
            //
            // WHY A WEIGHT, NOT A COLOUR (owner night playtest, 2026-07-05): the old term returned a water-INDEPENDENT
            // amber colour slab (_BoatLightColor.rgb × intensity×shape×gate) that the caller added PURELY ADDITIVELY.
            // At the effective drive that over-wrote the few-percent night sea — a flat amber SLAB that OBSCURED the
            // waves/foam/depth instead of revealing them. Now the caller MULTIPLY-BRIGHTENS the water's OWN col.rgb
            // by this weight (crests/foam/troughs/depth all scale up TOGETHER, still readable, merely LIT), plus a
            // faint warm tint bias — a searchlight that reveals, not a floodlamp that paints.
            //
            // Sorting-INDEPENDENT by construction (it is part of the water's own fragment), so it cannot fail the way
            // the quad did. Mirrors LightMath.WaterConeTerm + LightMath.NightGate EXACTLY (the headless twins).
            // col.rgb ONLY — it never touches depth/clip/_WaterLevel/the height read/the sim (P1 integrity, rule 5).
            //
            //   worldXY — this water pixel's world position (pixelized inside, so the pool of light reads pixel-art).
            //   RETURNS the cone WEIGHT (>=0; 0 outside the cone / by day / no boat), NOT a colour.
            // ---- WAVE RELIEF: the beam lights the SEA'S SHAPE (owner mandate, 2026-08-28) -------------------
            // *"it should highlight the water at crests and be shadowed at the valleys of waves unless the
            // proper light angle exposes them."* The cone weight above is radial x angular and blind to the
            // sea under it -- the owner's "one uniform shape with a gentle gradient". This scales it by the
            // wave field's OWN relief, using the SAME analytic waveSlope the swell FACE SHADING rides (ADR
            // 0018: one field, one slope, one computation -- never a re-derivation of phase).
            //
            // A LAMP IS NOT THE SUN. The sun is a direction at infinity, so the face shading uses one world
            // vector for the whole sea; a lamp is a POINT at a HEIGHT, so the incidence direction differs at
            // every pixel -- steep under the lamp, grazing at the far end of the throw. Everything the owner
            // asked for is that one fact, with no special cases: crest faces turned toward the lamp gain,
            // trough walls and back slopes lose, a LOW lamp separates them hard and reaches INTO troughs
            // while a HIGH one flattens the sea toward a disc, and the far end of a beam rakes more than its
            // near end because the elevation to a fixed-height lamp falls off with distance.
            //
            // EXACTLY 1 ON FLAT WATER, BY CONSTRUCTION (the load-bearing property): N.L is divided by the
            // dot product a FLAT facet would have had at the SAME pixel (lz, floored ONCE and reused in both
            // places), so zero slope cancels to exactly 1 for ANY lamp geometry. A searchlight sweeping a
            // dead-calm sea therefore leaves the §11 mirror exactly as it is today. Twin: LightMath.
            // WaveReliefFactor (guarded against drift by a source assertion on this file's text).
            //
            //   slopeXY -- the shared field's analytic dh/dx, dh/dy at this pixel.
            //   toLamp  -- pixel -> lamp, UNNORMALIZED, metres; .z = lamp height above THIS pixel's surface.
            //   RETURNS the relief factor: 1 = as flat water, >1 = tilted into the beam, 0 = turned away.
            float BeamRelief(float2 slopeXY, float3 toLamp)
            {
                float lenSq = dot(toLamp, toLamp);
                if (lenSq < 1e-10) return 1.0;              // at the lamp itself the direction is undefined
                float3 L = toLamp * rsqrt(lenSq);

                // Floor the elevation ONCE and reuse the SAME lz below, so the zero-slope cancellation stays
                // EXACT even for a lamp under the floor (a grazing beam). Bounds the runaway contrast of a
                // light sinking to the water plane.
                float lz = max(L.z, max(_BeamReliefMinElevation, 1e-4));

                // N ∝ (-sx, -sy, 1)  =>  N.L = (lz - slope.L_xy) / |N|, then / lz (the flat-water reference).
                float sDotL = dot(slopeXY, L.xy);
                float invN  = rsqrt(1.0 + dot(slopeXY, slopeXY));
                return clamp((lz - sDotL) * invN / lz, 0.0, max(_BeamReliefMaxGain, 1.0));
            }

            float BoatLightWeight(float4 lightPos, float4 lightDir, float4 lightParams, float4 lightParams2,
                                  float2 worldXY, float2 waveSlopeXY, float waveHeightM)
            {
                float intensity = lightParams.x;
                if (intensity <= 0.001)
                    return 0.0;                             // light off / not lighting water / no boat -> nothing

                float range    = max(lightParams.y, 1e-4);
                float cosHalf  = lightParams.z;
                float cosInner = max(lightParams.w, cosHalf + 1e-4);
                float edgeSoft = lightParams2.x;

                // pixel-snap the world position so the lit pool reads as pixel art like every other layer (§3).
                float2 p = Pixelize(worldXY);
                float2 toPixel = p - lightPos.xy;
                float dist = length(toPixel);
                if (dist >= range)
                    return 0.0;                             // beyond the throw -> dark

                // RADIAL falloff (mirrors LightMath.RadialFalloff): (1 - d)^power, power eased by edge softness.
                float nd = saturate(dist / range);
                float power = lerp(2.0, 0.6, saturate(edgeSoft));
                float radial = pow(saturate(1.0 - nd), power);

                // ANGULAR (cone) falloff in COSINE space (mirrors LightMath.ConeFalloffCos): on-axis = full, at
                // the half-angle = 0. At the lamp itself the direction is undefined -> treat as on-axis (the core).
                float2 ndir = dist > 1e-5 ? toPixel / dist : float2(0, 0);
                float2 bdir = normalize(lightDir.xy + float2(0, 1e-4));
                float cosAngle = dist > 1e-5 ? dot(ndir, bdir) : 1.0;
                float cone = smoothstep(cosHalf, cosInner, cosAngle);

                float shape = saturate(radial * cone);
                if (shape <= 0.0)
                    return 0.0;

                // NIGHT-GATE (mirrors LightMath.NightGate): off by day so the beam can't wash daylight water out,
                // full at deep night, off-by-dawn. Reads the SAME global day/night tint the land cone gates on, so
                // tuning the day/night cycle fades land + water together. When the cycle is NOT running the tint is
                // near-black (unset) -> use the cycle-off FALLBACK (default 1 = show, for tuning / the demo), the
                // same convention the reflection/palette layers use for an unset tint.
                float threshold = lightParams2.y;
                float softness  = lightParams2.z;
                float fallback  = lightParams2.w;
                float dnSum = _DayNightTint.r + _DayNightTint.g + _DayNightTint.b;
                float gate;
                if (dnSum > 1e-3)
                {
                    // Rec.601 luma inline (PaletteLuma is defined later in the file; HLSL needs define-before-use).
                    float tintLum = max(0.0, dot(_DayNightTint.rgb, float3(0.299, 0.587, 0.114)));
                    float darkness = saturate(1.0 - tintLum);
                    gate = smoothstep(saturate(threshold), saturate(threshold + max(softness, 1e-4)), darkness);
                }
                else
                {
                    gate = saturate(fallback);             // no cycle -> show (tuning / demo / edit-mode preview)
                }

                // Return the cone WEIGHT (a scalar), NOT a colour: intensity × shape × gate, scaled by the
                // per-material gain the owner tunes (how strongly the cone weight ramps before the caller's
                // multiply-brighten lift). >= 0; the caller lifts the water's OWN col.rgb by this (reveal, not
                // paint). max() keeps it non-negative even if a tunable is set negative in the inspector.
                // ---- WAVE RELIEF: the beam lights the SEA'S SHAPE, not a flat disc ------------------------
                // Scale the cone weight by how this pixel's wave facet is turned relative to THIS lamp (see
                // BeamRelief). TWO independent EXACT passthroughs guard the shipped look: a lamp with no
                // published height (.z == 0 — a legacy publisher, a bare material) and a strength of 0 both
                // leave the weight bit-identical to the flat cone above. Twin: LightMath.WaveReliefFactor +
                // LightMath.ApplyReliefStrength.
                float relief = 1.0;
                float reliefStrength = max(_BeamReliefStrength, 0.0);
                if (lightPos.z > 1e-4 && reliefStrength > 0.001)
                {
                    // toLamp.z is the lamp's height above THIS pixel's OWN water surface, so a crest riding up
                    // toward the lamp is genuinely closer to it than the trough beside it.
                    float3 toLamp = float3(lightPos.xy - p, lightPos.z - waveHeightM);
                    relief = 1.0 + (BeamRelief(waveSlopeXY, toLamp) - 1.0) * reliefStrength;
                }

                return max(0.0, intensity * shape * gate * relief * max(_BoatLightGain, 0.0));
            }

            // The TOTAL water-light cone weight at this pixel: every live light the bridge published, summed.
            // Count 0 => no bridge is running (a bare art scene, a legacy scene, an EditMode harness) => fall
            // back to the ONE _BoatLight* singleton, which is EXACTLY the ADR 0016 path this file shipped with.
            // The singleton is deliberately NOT added on top of the array — it is the same primary lamp, kept
            // published for SpriteLitDecor.hlsl's sake (the other lit path), so summing both would double it.
            // ⚠️ It also returns the COLOUR-WEIGHTED sum, and that is not a convenience: the WEIGHT comes
            // from the array while the singleton _BoatLightColor is published only by BoatSpotlight, so a
            // consumer that took the weight from here and the colour from the singleton would be reading two
            // different publishers. In a scene driven purely by the bridge (an EditMode harness, the plate
            // sweep) the singleton is simply UNSET — the new lit-water term measured exactly zero that way
            // before this out-parameter existed — and in a world with two lamps of different colours it
            // would paint both of them in the first lamp's colour. Summed here, per light, once.
            float BoatLightTerm(float2 worldXY, float2 waveSlopeXY, float waveHeightM, out float3 litColor)
            {
                int n = (int)(_WaterLightCount + 0.5);
                if (n <= 0)
                {
                    float one = BoatLightWeight(_BoatLightPos, _BoatLightDir, _BoatLightParams, _BoatLightParams2,
                                                worldXY, waveSlopeXY, waveHeightM);
                    litColor = _BoatLightColor.rgb * one;
                    return one;
                }

                float total = 0.0;
                litColor = float3(0.0, 0.0, 0.0);
                [unroll]
                for (int i = 0; i < WATER_MAX_LIGHTS; i++)      // FIXED bound; the count masks inside
                {
                    if (i < n)
                    {
                        float w = BoatLightWeight(_WaterLightPos[i], _WaterLightDir[i], _WaterLightParams[i],
                                                  _WaterLightParams2[i], worldXY, waveSlopeXY, waveHeightM);
                        total += w;
                        litColor += _WaterLightColor[i].rgb * w;
                    }
                }
                return total;
            }


            // ====================================================================================================
            // PALETTE GUARD-RAIL — the final soft colour-grade stage (ADR 0015). Mirrors WaterPaletteGrade.cs
            // exactly (the headless determinism twin). Everything here is col.rgb-ONLY: it bounds + nudges the
            // composited colour and NEVER touches depth/clip/_WaterLevel/the height read/the sim (P1 integrity,
            // CLAUDE.md rule 5). _PaletteGradeStrength = 0 is an EXACT passthrough (today's look).
            // ====================================================================================================

            // Rec.601 luma — the SAME weights the painted-foam luminance fallback uses, so look stays consistent.
            float PaletteLuma(float3 rgb) { return dot(rgb, float3(0.299, 0.587, 0.114)); }

            // DAY/NIGHT-AWARE value floor: pre-compensate for the day/night overlay's downstream MULTIPLY so the
            // ON-SCREEN water lands at ~paletteFloor in daylight, yet dusk and night ride DOWN with the scene.
            // The overlay multiplies the whole frame by _DayNightTint AFTER the water renders (ADR 0013), so we
            // floor the water's PRE-overlay value at min(1, paletteFloor / max(dayNightLuma, KNEE)):
            //   * dnLuma >= the knee (daylight + overcast): == paletteFloor / dnLuma — the exact ADR 0015
            //     pre-compensation; on-screen the floor lands at paletteFloor. Never muddy.
            //   * dnLuma < the knee (dusk .. night): the divisor HOLDS at the knee, so the pre-overlay floor
            //     stops growing and the ON-SCREEN floor rides down with the scene (× dnLuma/knee).
            // WHY THE KNEE (owner playtest 2026-07-23, "the whole sea becomes white"): the un-kneed quotient
            // saturated toward 1 through dusk — at a dusk tint (~0.17..0.34 luma) it clamped MOST of the sea's
            // pre-overlay values to one high floor, so the on-screen sea held DAYLIGHT-floor brightness while
            // the whole scene dimmed around it AND lost its value structure to the clamp — a uniform flat
            // bright sheet (rendered-frame evidence in the fix PR: the dusk-storm frame was 99.7% flat at the
            // floor). With the knee the clamp level stays at the BOTTOM of the value distribution, so dusk
            // keeps its crest/trough/foam structure and genuinely darkens. _PaletteFloorKnee = 0 restores the
            // pre-fix saturating curve EXACTLY (max(dn, 0) == dn — the legacy passthrough contract).
            // nightFloor (on-screen) is UNTOUCHED: its whole job is to survive deep night, so it keeps the
            // saturating divide. Mirrors WaterPaletteGrade.ValueFloorDayNight — change both in lockstep.
            float PaletteValueFloorDayNight(float paletteFloor, float dayNightLuma, float nightFloor)
            {
                float dn = max(dayNightLuma, 1e-3);
                float kneeDn   = max(dn, saturate(_PaletteFloorKnee));
                float dayPre   = min(1.0, max(paletteFloor, 0.0) / kneeDn);
                float nightPre = min(1.0, max(nightFloor, 0.0) / dn);
                return min(1.0, max(dayPre, nightPre));
            }

            // Re-scale rgb so its luminance moves to `toLuma` while keeping hue/chroma ratios (multiplicative,
            // not a desaturating lerp). A (near) black pixel is lifted to a neutral grey of the target luma.
            float3 PaletteScaleToLuma(float3 rgb, float fromLuma, float toLuma)
            {
                if (fromLuma <= 1e-4) return float3(toLuma, toLuma, toLuma);
                return rgb * (toLuma / fromLuma);
            }

            // HSV-style saturation: (max - min) / max, 0 for black.
            float PaletteSaturation(float3 rgb)
            {
                float mx = max(rgb.r, max(rgb.g, rgb.b));
                float mn = min(rgb.r, min(rgb.g, rgb.b));
                return mx <= 1e-5 ? 0.0 : (mx - mn) / mx;
            }

            // Cap saturation at `satCap`: pull every channel toward the colour's own grey (its luminance) by
            // exactly the amount that lands the resulting HSV-style saturation ON the cap (closed form, so the
            // cap is EXACT, not approximate). Pulling toward the LUMINANCE preserves perceived brightness — the
            // cap desaturates without darkening. Mirrors WaterPaletteGrade.CapSaturation.
            float3 PaletteCapSaturation(float3 rgb, float satCap)
            {
                float cap = saturate(satCap);
                float mx = max(rgb.r, max(rgb.g, rgb.b));
                float mn = min(rgb.r, min(rgb.g, rgb.b));
                float chroma = mx - mn;
                float sat = mx <= 1e-5 ? 0.0 : chroma / mx;
                if (sat <= cap || sat <= 1e-5) return rgb;
                float grey = PaletteLuma(rgb);
                // f solves newSat == cap: f = (chroma - cap*mx) / (chroma - cap*(mx - grey)).
                float denom = chroma - cap * (mx - grey);
                float f = abs(denom) < 1e-6 ? 1.0 : saturate((chroma - cap * mx) / denom);
                return lerp(rgb, float3(grey, grey, grey), f);
            }

            // Pick the palette ANCHOR to pull toward, by luminance: darkest -> deep, then mid, shallow, foam.
            // A piecewise-linear blend across the four anchors (continuous, no banding); breakpoints are the
            // anchors' own luminances, forced strictly increasing so the lerps are stable.
            float3 PaletteAnchorForLuma(float luma)
            {
                float lDeep    = PaletteLuma(_PaletteDeep.rgb);
                float lMid     = max(PaletteLuma(_PaletteMid.rgb),     lDeep + 1e-3);
                float lShallow = max(PaletteLuma(_PaletteShallow.rgb), lMid  + 1e-3);
                float lFoam    = max(PaletteLuma(_PaletteFoam.rgb),    lShallow + 1e-3);
                if (luma <= lDeep)    return _PaletteDeep.rgb;
                if (luma <  lMid)     return lerp(_PaletteDeep.rgb,    _PaletteMid.rgb,     (luma - lDeep)    / (lMid - lDeep));
                if (luma <  lShallow) return lerp(_PaletteMid.rgb,     _PaletteShallow.rgb, (luma - lMid)     / (lShallow - lMid));
                if (luma <  lFoam)    return lerp(_PaletteShallow.rgb, _PaletteFoam.rgb,    (luma - lShallow) / (lFoam - lShallow));
                return _PaletteFoam.rgb;
            }

            // The full soft palette guard-rail: value clamp (day/night-aware floor + ceiling) -> sat cap ->
            // anchor pull, the whole thing lerped back toward the raw colour by the master strength so 0 = today.
            // dayNightLuma is the luminance of the day/night multiply tint (1 = full daylight; the global falls
            // back to (1,1,1,1) when the cycle is not running -> dnLuma 1 -> the daylight rail, never a dark one).
            float3 PaletteGrade(float3 rgb, float dayNightLuma)
            {
                float strength = saturate(_PaletteGradeStrength);
                if (strength <= 0.0) return rgb;           // EXACT passthrough — opt-in, revertible (rule 6)

                float3 graded = rgb;

                // (1) VALUE clamp: day/night-aware floor + ceiling (no mud, no blowout).
                float luma = PaletteLuma(graded);
                float floorPre = PaletteValueFloorDayNight(_PaletteValueFloor, dayNightLuma, _PaletteNightFloor);
                // NOTE: not named `ceil` — that shadows the HLSL ceil() intrinsic (a magenta-class trap).
                float ceilLvl = max(_PaletteValueCeil, floorPre);       // ceiling never below the floor
                float targetLuma = clamp(luma, floorPre, ceilLvl);
                graded = PaletteScaleToLuma(graded, luma, targetLuma);

                // (2) SATURATION cap.
                graded = PaletteCapSaturation(graded, _PaletteSatCap);

                // (3) ANCHOR pull (soft, by luminance).
                float3 anchor = PaletteAnchorForLuma(PaletteLuma(graded));
                graded = lerp(graded, anchor, saturate(_PalettePullStrength));

                // master strength: lerp the whole grade back toward the raw colour (the soft rail).
                return lerp(rgb, graded, strength);
            }

            // ---- SURFACE RAIN RINGS (col.rgb-only dressing; NIGHT-VISIBLE via post-grade compensation) -------
            // One strike per successful draw. The four corners of the containing square each own a
            // jittered site within half a square of that corner. No other site can reach this pixel:
            // the outer radius plus the half-pixel centre snap fits in the other half of the span.
            float SingleRainRings(float2 worldXY, float t, float seaReach)
            {
                float ppu = max(_PixelsPerUnit, 1.0);
                float spanPx = max(4.0, ppu * _RainRingSpan / max(_RainRingScale, 1e-4));
                float2 pixel = floor(worldXY * ppu) + 0.5;
                float2 baseSite = floor(pixel / spanPx);
                float chance = saturate(_RainRingDensity) * saturate(_RainIntensity);
                // Admit more of the same draws at sea. Cut-off water keeps the original strikes.
                if (_RainRingSeaBoost > 0.0 && seaReach > 0.0)
                    chance = saturate(chance * (1.0 + saturate(_RainRingSeaBoost) * seaReach));
                float tones = max(1.0, round(_RainRingTones));
                float light = 0.0;
                [unroll]
                for (int j = 0; j < 4; j++)
                {
                    float2 site = baseSite + float2(j % 2, j / 2);
                    float phase = FoamHash21(site + 0.5);
                    float cycle = t * max(_RainRingSpeed, 0.0) + phase;
                    // Only the integer cycle re-seeds the lottery and centre. The salts separate
                    // the two coordinates from the draw. A live drop never moves with the clock.
                    float2 seed = site + FoamHash21(float2(floor(cycle), phase));
                    if (FoamHash21(seed) >= chance) continue;
                    float2 jitter = float2(FoamHash21(seed + 1.3), FoamHash21(seed + 7.9)) - 0.5;
                    float2 centre = floor((site + jitter) * spanPx) + 0.5;
                    float2 delta = pixel - centre;
                    float life = frac(cycle);
                    // Each strike grows between linear and quadratic ease-out. Advance by whole
                    // pixels so tiny changes of radius cannot flicker the corners of a young ring.
                    float growth = life + FoamHash21(seed + 3.7) * life * (1.0 - life);
                    float radius = round(growth * floor(0.5 * spanPx - 1.0));
                    float2 axes = 0.5 + radius * float2(1.0, saturate(_RainRingAspect));
                    // One art pixel of rim: inside the ellipse with at least one cardinal neighbour
                    // outside. By symmetry only the two neighbours farther from the centre matter.
                    float2 q = abs(delta) / axes;
                    float2 adjacent = (abs(delta) + 1.0) / axes;
                    float2 outside = adjacent * adjacent + q.yx * q.yx;
                    float rim = step(dot(q, q), 1.0) * (1.0 - step(max(outside.x, outside.y), 1.0));
                    // Keep the far arc a tone dimmer until the last fade. Then turn the cut
                    // about the centre by a fixed angle per strike. Crossings keep the brighter rim.
                    // A strike opens from one dim speck: brightest as the ring forms, not at the first cell.
                    float tone = min(ceil((1.0 - life) * tones), radius + 1.0);
                    float fade = step(1.0, delta.y);
                    if (_RainRingArcSpread > 0.0 && tone == 1.0)
                    {
                        const float fullTurn = 6.28318530718;
                        // Mixed coordinate salts give a separate draw from the two jitter hashes.
                        float angle = (FoamHash21(seed + float2(1.3, 7.9)) - 0.5) * fullTurn * saturate(_RainRingArcSpread);
                        // Choose the angle on the unflattened ring so side arcs don't dominate.
                        float2 axis = normalize(float2(sin(angle), cos(angle)) / axes);
                        // Cut at the edge of the centre pixel, keeping the impact itself lit.
                        fade = step(0.5, dot(delta, axis));
                    }
                    tone -= fade;
                    light = max(light, rim * tone / tones);
                }
                return light;
            }

            // Legacy concentric dimples at zero span. _RainIntensity is DERIVED in
            // C# (AmbientParticleMath.RainIntensity of sea-state + visibility) and pushed as the uniform - this
            // helper NEVER re-derives it (WaterSurface owns the physics; the shader just draws). Mechanism, all
            // deterministic (reuses the shader ValueNoise/Hash21/Pixelize/_Time.y - no new RNG, rule 5):
            //   * CELLS: a pixelized grid at _RainRingScale; each cell that passes the _RainRingDensity lottery
            //     (a stable per-cell Hash21) hosts one raindrop strike, its CENTRE jittered inside the cell and
            //     its phase offset per-cell so the rings do not pulse in lockstep.
            //   * RINGS: RAINRING_TAPS concentric rings expand from the centre - radius = frac(strike phase) so
            //     each ring is born at the centre, grows, then recycles; a thin bright edge (a narrow band around
            //     the growing radius) is the ring line, fading as the ring grows (a dying ripple).
            //   * The tap count is a COMPILE-TIME constant (RAINRING_TAPS), NEVER an [unroll] over a runtime
            //     count - the #96 magenta trap. Masked to open water by the READ-ONLY depth key (dt passed in).
            // Returns the additive RGB (BEFORE the day/night compensation the caller applies). col.rgb ONLY:
            // never depth/clip/_WaterLevel/the height read/the sim (P1 integrity, CLAUDE.md rule 5).
            #define RAINRING_TAPS 3
            float3 RainRings(float2 worldXY, float dt, float t, float seaReach)
            {
                if (_RainRingStrength <= 0.001 || _RainIntensity <= 0.001)
                    return float3(0, 0, 0);                 // EXACT passthrough - opt-in (rule 6): today's look

                if (_RainRingSpan > 0.0)
                {
                    // Rain lands on the surface even in shallow ponds. Keep the dry exclusion
                    // but let intensity set the strike count and the glint set each rim's light.
                    if (dt <= 0.0) return float3(0, 0, 0);
                    return _RainRingColor.rgb * (SingleRainRings(worldXY, t, seaReach) * saturate(_RainRingGlint) * saturate(_RainRingStrength));
                }

                float2 pp   = Pixelize(worldXY * max(_RainRingScale, 1e-4));
                float2 cell = floor(pp);                    // the ring-centre cell
                float2 fr   = pp - cell;                    // 0..1 position inside the cell

                // Per-cell strike: a stable lottery (density) + a jittered centre + a phase offset (no lockstep).
                float present = step(1.0 - saturate(_RainRingDensity), Hash21(cell + 0.5));
                float2 centre = float2(Hash21(cell + 1.3), Hash21(cell + 7.9));   // jittered inside the cell
                float phase0  = Hash21(cell + 3.7);                               // per-cell phase offset
                float d = length(fr - centre);              // distance (cell units) from this drop's strike

                // A family of concentric ripples at different points in their life (compile-time tap count).
                float rings = 0.0;
                [unroll]                                     // bare [unroll] over the #define bound (the FBM idiom; not a runtime count => no #96)
                for (int i = 0; i < RAINRING_TAPS; i++)
                {
                    float life   = frac(phase0 + t * max(_RainRingSpeed, 0.0) + (float)i / RAINRING_TAPS);
                    float radius = life * 0.5;              // grow from centre out to ~half a cell
                    float edge   = 1.0 - saturate(abs(d - radius) / 0.05);  // narrow band around the radius
                    edge = pow(edge, 3.0);                  // thin the ring line to a crisp stipple
                    rings += edge * (1.0 - life);           // a dying ripple fades as it expands
                }

                // Masked to OPEN water via the READ-ONLY depth key so rings do not stipple the dry shore.
                float openWater = saturate(dt);
                float amount = rings * present * openWater
                             * saturate(_RainIntensity) * saturate(_RainRingStrength);
                return _RainRingColor.rgb * amount;
            }

            // ---- STORM FOAM LANES (col.rgb-only dressing; DIMS with the night like the rest of the foam) -----
            // Long downwind foam streaks that come up in a building sea (P1) - the storm sibling of DriftLines,
            // but keyed to the WIND (the _WindDir aniso basis reused from the whitecaps) not the current, and
            // gated by _Roughness (a MONOTONE rise: gone on calm, strong in a blow - not a bell). Reuses the
            // EvolvingField (the living whitecap field) + the pow(saturate(1-|g1-g2|k)) ridged-lane streak idiom,
            // the coord STRETCHED along the wind by _StormFoamLaneStretch so a round cell reads as a long thin
            // lane. Depth is read ONLY via dt (the depth key). Placed PRE-grade next to the whitecaps so it dims
            // with the night like the foam it belongs to (opposite of the night-visible rain rings). Returns the
            // additive RGB (tinted to the foam colour). col.rgb ONLY: never depth/clip/_WaterLevel/the height
            // read/the sim (P1 integrity, rule 5). Deterministic (ValueNoise/EvolvingField, no RNG).
            // THE ONE FOAM SHEET (2026-11-19): the lanes' AMOUNT (where the blow strings foam out downwind and
            // how much) is this function; the compose hands it to the sheet (FoamSheetTear/Cover at the
            // streaks' own age) unless _FoamSheetStorm.x = 0, where StormFoamLanes below adds it as before.
            // One storm-lane pattern's signed difference (g1 - g2, centred on 0) with its long axis along
            // alongDir: the same arithmetic as the wind lanes below, for the shore whitecaps' crest bases.
            float StormFoamLaneDiff(float2 pp, float wander, float2 alongDir, float stretch, float t)
            {
                float laneAlong  = (dot(pp, alongDir) + wander * 0.6) / stretch - t * _Flow * 0.6;
                float laneAcross = dot(pp, float2(-alongDir.y, alongDir.x));
                float2 laneUV = float2(laneAlong, laneAcross);
                float g1 = EvolvingField(laneUV, float2(0, 0), 1.0, _FoamEvolveSpeed, t);
                float g2 = ValueNoise(Pixelize(laneUV * 1.7 + 5.1));
                return g1 - g2;
            }

            // THE LANE FORM (the open-sea audit's foam tracks: long even ridges joined into H, U and zigzag shapes,
            // because a ridge at |g1 - g2| = 0 is a CONTOUR of a 2D field, and contours close and join). The new
            // form lays the lanes as the whole-number lines of a phase that only ever grows across the wind (a bend
            // whose slope is under 1 by construction, so two lanes can never meet), gives each lane its own place
            // in its cell and its own strength off the foam lattice, and cuts it along its length into pieces
            // whose ends taper (width and amount both go to 0 at a piece's end). _StormFoamLaneForm: x = the share
            // of the new form (0 = the ridge, bit-exact: not read), y = pieces per lane-along unit (one unit is
            // _StormFoamLaneStretch / _StormFoamLaneScale metres), z = the piece noise level below which a lane is
            // broken (higher = more broken), w = the blow's exponent over _Roughness (2 = the older ease-in;
            // higher keeps a moderate blow milder while a full storm is unchanged).
            #define STORM_LANE_BEND       0.6  // how far a lane bends across the wind, in lane spacings
            #define STORM_LANE_BEND_FREQ  0.35 // the bend's frequency in lane units: 0.6 x 0.35 x 1.5 (the
                                               // value noise's steepest slope) = 0.32 < 1, so the phase is
                                               // monotone across the wind and lanes never join.
            #define STORM_LANE_JITTER     0.5  // how far a lane sits off its cell's middle (x its hash - 0.5)
            #define STORM_LANE_HALF       0.12 // a full lane's half-width, in lane spacings
            #define STORM_LANE_TAPER      0.2  // the piece noise span over which a piece's end tapers in
            #define STORM_LANE_VARY       0.6  // how much the lanes' strengths differ (0 = all equal)
            #define STORM_LANE_LONG       0.9  // a lane whose hash is over this is one of the rare long streaks…
            #define STORM_LANE_LONG_EASE  0.25 // …and is broken this much less
            #define STORM_LANE_SWELL_FREQ 2.0  // how often a trimmed piece swells and pinches, against its pieces
            float StormFoamLaneRidge(float2 pp, float wander, float2 alongDir, float stretch, float t)
            {
                float ridge = 0.0;
                [branch] if (_StormFoamLaneForm.x < 1.0)
                    ridge = pow(saturate(1.0 - abs(StormFoamLaneDiff(pp, wander, alongDir, stretch, t)) * 2.2), 5.0);
                [branch] if (_StormFoamLaneForm.x <= 0.0)
                    return ridge;
                float laneAlong  = (dot(pp, alongDir) + wander * 0.6) / stretch - t * _Flow * 0.6;
                float laneAcross = dot(pp, float2(-alongDir.y, alongDir.x));
                float bend = (FoamValueNoise(float2(laneAlong, laneAcross) * STORM_LANE_BEND_FREQ) - 0.5) * STORM_LANE_BEND;
                float ph = laneAcross + bend;
                float idx = floor(ph);
                float h = FoamHash21(float2(idx, 3.7));
                float h2 = FoamHash21(float2(idx, 11.3));
                float d = abs(frac(ph) - 0.5 - (h - 0.5) * STORM_LANE_JITTER);
                // BETWEEN THE LANES, past the widest a piece can swell to, there is none; and where the trim below has the
                // whole say (share 1) a dropped lane has none either. No piece noise is read there.
                float kept = step(saturate(_StormLaneVary.w), FoamHash21(float2(idx, 23.9)));
                float widest = STORM_LANE_HALF * (_StormLaneVary.x > 0.0 ? 1.0 + abs(_StormLaneVary.y) : 1.0) + 1e-5;
                [branch] if (d >= widest || (_StormLaneVary.x >= 1.0 && kept <= 0.0))
                    return lerp(ridge, 0.0, saturate(_StormFoamLaneForm.x));
                float broken = saturate(_StormFoamLaneForm.z) - (h2 > STORM_LANE_LONG ? STORM_LANE_LONG_EASE : 0.0);
                float s = FoamValueNoise(float2(laneAlong * max(_StormFoamLaneForm.y, 1e-3) + h2 * 17.0,
                                                idx * 1.37 + t * _FoamEvolveSpeed));
                float piece = smoothstep(broken, broken + STORM_LANE_TAPER, s);
                float lane = pow(saturate(1.0 - d / max(STORM_LANE_HALF * piece, 1e-3)), 2.0) * piece
                           * lerp(1.0 - STORM_LANE_VARY, 1.0, h);
                // WHAT THE CAPS LEAVE (_StormLaneVary / _StormLaneTrim): the pieces above are all one width and
                // long, so the lanes read as a second foam beside the caps' and all alike. Here a share w of the
                // lanes is dropped, the rest are cut shorter (x _StormLaneTrim.x pieces, broken y more) and their
                // width swells and pinches along each piece by y. Share 0 skips it, bit-exact.
                [branch] if (_StormLaneVary.x > 0.0)
                {
                    float pieces = max(_StormFoamLaneForm.y, 1e-3) * max(_StormLaneTrim.x, 1e-3);
                    float sT = FoamValueNoise(float2(laneAlong * pieces + h2 * 17.0, idx * 1.37 + t * _FoamEvolveSpeed));
                    float brokenT = saturate(broken + _StormLaneTrim.y);
                    float pieceT = smoothstep(brokenT, brokenT + STORM_LANE_TAPER, sT);
                    float swell = FoamValueNoise(float2(laneAlong * pieces * STORM_LANE_SWELL_FREQ + h * 31.0, idx * 2.11));
                    float halfW = STORM_LANE_HALF * pieceT * lerp(1.0 - _StormLaneVary.y, 1.0 + _StormLaneVary.y, swell);
                    float trimmed = pow(saturate(1.0 - d / max(halfW, 1e-3)), 2.0) * pieceT
                                  * lerp(1.0 - STORM_LANE_VARY, 1.0, h) * kept;
                    lane = lerp(lane, trimmed, saturate(_StormLaneVary.x));
                }
                return lerp(ridge, lane, saturate(_StormFoamLaneForm.x));
            }

            float StormFoamLaneAmount(float2 worldXY, float dt, float t)
            {
                if (_StormFoamLaneStrength <= 0.001)
                    return 0.0;                             // EXACT passthrough - opt-in (rule 6): today's look
                if (dt <= 0.0)
                    return 0.0;                             // the openWater factor below is 0 here: the same 0

                // MONOTONE wind gate: gone on calm, rising with _Roughness (the wind uniform), eased in so the
                // lanes come up as the blow builds rather than snapping on.
                float blow = saturate(_Roughness);
                [branch] if (_StormFoamLaneForm.x > 0.0)     // the lane form's own rise (2 = this ease-in)
                    blow = lerp(blow * blow, pow(blow, max(_StormFoamLaneForm.w, 1.0)), saturate(_StormFoamLaneForm.x));
                else
                    blow = blow * blow;                      // ease-in: they belong to a real wind, not a breeze
                if (blow <= 0.001)
                    return 0.0;
                // Where the one foam sheet alone draws the lanes (_FoamSheetStorm.x 1) it draws nothing at or under its
                // threshold: a blow whose strongest lane would not pass it has none to work out.
                [branch] if (_FoamSheetStorm.x >= 1.0
                             && blow * saturate(_StormFoamLaneStrength) * _FoamSheetStorm.y <= saturate(_WakeFoamThreshold))
                    return 0.0;

                // wind aniso basis (same idiom as the whitecaps): keep along-wind, compress cross-wind.
                float2 wdir  = normalize(_WindDir.xy + float2(0, 1e-4));   // safe axis on a zero wind
                float2 pp = Pixelize(worldXY * max(_StormFoamLaneScale, 1e-4));

                // WANDER: a slow low-freq noise nudge along the wind so lanes drift/bend, not a ruler grid.
                float wander = (ValueNoise(Pixelize(worldXY * max(_StormFoamLaneScale, 1e-4) * 0.35)) - 0.5) * 2.0;

                // advance ALONG the wind over time; stretch the along-axis so lanes read long + thin.
                float stretch = max(_StormFoamLaneStretch, 1.0);
                // THIN LANES across the wind: at _StormFoamLaneForm.x 0 the ridged-noise lanes (the
                // pow(saturate(1-|g1-g2|k)) streak idiom, EVOLVING in place via EvolvingField, streaming
                // downwind), the same arithmetic as before; above 0 the lane form (StormFoamLaneRidge's note).
                float lanes = StormFoamLaneRidge(pp, wander, wdir, stretch, t);
                // SHORE WHITECAPS: inside the shore band, blob by blob, the lanes swing onto the turned crest
                // line (the same lanes laid in the two fixed crest bases either side of the shore's direction)
                // and fewer of them stay as the water shallows. Share 0 and keep 1 leave them exactly as before.
                float laneKeep;
                float2 laneOffshore;
                float laneTurn = ShoreCapShare(worldXY, laneKeep, laneOffshore);
                [branch] if (laneTurn > 0.0)
                {
                    float2 ln0, ln1;
                    float lw;
                    ShoreCapBins(laneOffshore, ln0, ln1, lw);
                    float l0 = StormFoamLaneRidge(pp, wander, float2(-ln0.y, ln0.x), stretch, t);
                    float l1 = StormFoamLaneRidge(pp, wander, float2(-ln1.y, ln1.x), stretch, t);
                    float crestLanes = lerp(l0, l1, ShoreCapDissolve(ShoreCapNoise(worldXY, 41.7), lw));
                    lanes = lerp(lanes, crestLanes, ShoreCapDissolve(ShoreCapNoise(worldXY, 17.3), laneTurn));
                }
                [branch] if (laneKeep < 1.0)
                    lanes *= ShoreCapThin(ShoreCapNoise(worldXY, 63.1), laneKeep);

                // gates: the wind blow (monotone) * open-water (fade at the wet shore edge, dt read-only).
                float openWater = saturate(dt);
                return lanes * blow * openWater * saturate(_StormFoamLaneStrength);
            }

            // The older separate look: the amount added as a faint foam tint.
            float3 StormFoamLanes(float2 worldXY, float dt, float t)
            {
                float amount = StormFoamLaneAmount(worldXY, dt, t);
                return _FoamColor.rgb * amount * 0.25;                        // crisp streaks (was 0.4), tinted to the foam
            }

            // SOFTER RAIN SPECKS (_RainSpeckSoft; twin: WaterReflection.RainSpeckKept): a ring here is a few art
            // cells across, so up close a storm's rings drew as pale crosses and specks that read as snow over the
            // wave faces. x takes that share of their brightness away (0 = the rings as RainRings draws them).
            float3 RainSpecks(float2 worldXY, float dt, float t, float seaReach)
            {
                float3 rings = RainRings(worldXY, dt, t, seaReach);
                [branch] if (_RainSpeckSoft.x > 0.0)
                    rings *= 1.0 - saturate(_RainSpeckSoft.x);
                return rings;
            }

            // ---- CURRENT DRIFT LINES (col.rgb-only dressing; reads the tidal set — Arc C, default OFF) --------
            // Faint foam streaks aligned with the tidal CURRENT so the player reads which way the sea is setting
            // (P1). The aniso basis is built from _FlowDir (the CURRENT axis, NOT the wind) — _FlowDir/_Flow are
            // already pushed from the SMOOTHED EnvironmentSample.CurrentVector, so the lines track the tide's set
            // for free (no new C# push). Depth is read ONLY via `dt` (the depth key) — never depth/clip/
            // _WaterLevel/the height read/the sim (P1 integrity, CLAUDE.md rule 5).
            //   * ALONG the flow: advance the sample downstream over time (t * _Flow * _DriftLineSpeed).
            //   * ACROSS the flow: thin ridged-noise lanes (the pow(saturate(1-|g1-g2|k)) streak idiom), the
            //     coord STRETCHED along-flow by _DriftLineStretch so a round cell reads as a long thin lane.
            //   * WANDER: a low-freq ValueNoise nudges the along-coord so the lanes aren't a marching ruler grid.
            //   * SEA-STATE WINDOW (a BELL, not a fade): 0 on dead glass, peak on calm-to-moderate, 0 by storm —
            //     rises from _DriftLineSeaStateLo, holds, falls to 0 by _DriftLineSeaStateHi over _Chop.
            //   * FOAM-DODGE: fade down as wind roughness (_Roughness) rises (in scope; foamCoverage is not).
            //   * DEPTH: fade out at the very shore (dt) so the lines live on open, navigable water, not the wet
            //     foam edge. All coords Pixelized (pixel-art faithful); noise is the shader's own ValueNoise
            //     (deterministic — no new RNG). Returns the additive RGB (faint, tinted toward the foam colour).
            // the pieces' taper (noise units: soft, so a cut through a broad lane is a fading end, never a hard
            // stair-stepped block), their across scale against the piece length (coarse, for the same reason) and
            // the noise seed (twin: WaterDriftLines)
            #define DRIFT_BREAK_TAPER 0.25
            #define DRIFT_BREAK_ACROSS 2.0
            #define DRIFT_BREAK_SEED float2(23.9, 61.3)
            float3 DriftLines(float2 worldXY, float dt, float depth, float t, float waveFreqScale,
                              FetchFactors waveFetchFactors)
            {
                if (_DriftLineStrength <= 0.001)
                    return float3(0, 0, 0);                 // EXACT passthrough — opt-in (rule 6): today's look
                if (dt <= 0.0)
                    return float3(0, 0, 0);                 // the openWater factor below is 0 here: the same 0

                // (1) SEA-STATE BELL over _Chop: rise (Lo -> mid), hold, fall to 0 by Hi. Zero on glass + storm.
                float lo = saturate(_DriftLineSeaStateLo);
                float hi = max(_DriftLineSeaStateHi, lo + 1e-3);
                float mid = (lo + hi) * 0.5;
                float rise = smoothstep(lo, mid, _Chop);            // 0 below Lo -> 1 at the middle
                float fall = 1.0 - smoothstep(mid, hi, _Chop);      // 1 at the middle -> 0 by Hi
                float seaState = rise * fall;                       // a band (bell), NOT a monotone fade
                if (seaState <= 0.001)
                    return float3(0, 0, 0);                 // dead glass or full storm => no lines

                // (2) the aniso basis. TODAY: the raw CURRENT (_FlowDir) — §18.1's deliberate correction
                // against using _WindDir. THE UPGRADE: dial toward the SHARED FoamDriftDir(), the same
                // wind/current blend (plus shoreward bias) that the foam and whitecaps on this very
                // surface already drift along. §18.1 was right that the wind is not the answer, and
                // incomplete in that neither is the current alone: a real windrow follows the blend, and
                // until now the lines and the foam they are MADE of read two different directions.
                // Blend 0 returns the normalized current EXACTLY (twin: WaterDriftLines.DriftDirection).
                float2 flowdir = normalize(_FlowDir.xy + float2(1e-4, 0));  // safe axis on a zero flow
                if (_DriftLineFoamDrift > 0.001)
                {
                    float2 sharedDrift = FoamDriftDir(worldXY, depth);
                    flowdir = normalize(lerp(flowdir, sharedDrift, saturate(_DriftLineFoamDrift))
                                        + float2(1e-4, 0));
                }
                float2 flowperp = float2(-flowdir.y, flowdir.x);
                // (2b) THIS LAYER'S GRID. Divisor 1 = the shipped grid bit-for-bit. Note what the shipped
                // numbers already were: the pixelize runs on the SCALED coord, so the world cell is
                // 1/(ppu x _DriftLineScale) = 10.4 cm at PPU 32 and scale 0.3 — already 3.3x coarser than
                // the caustics' 3.1 cm raw-world cell. That hierarchy partly existed by accident; the
                // divisor makes it a choice (twin: WaterDriftLines.WorldCellMetres).
                float2 pp = PixelizeGrid(worldXY * _DriftLineScale, _DriftLineGrid);

                // WANDER: a slow low-freq noise nudge along the flow so the lanes drift/bend, not a ruler grid.
                float wander = (ValueNoise(PixelizeGrid(worldXY * _DriftLineScale * 0.35,
                                                        _DriftLineGrid)) - 0.5) * 2.0;

                // (3) advance ALONG the flow over time; stretch the along-axis so lanes read long + thin.
                float stretch = max(_DriftLineStretch, 1.0);
                float along = (dot(pp, flowdir) + wander * 0.6) / stretch
                              - t * _Flow * _DriftLineSpeed;         // downstream drift (with the current)
                float across = dot(pp, flowperp);
                float2 lineUV = float2(along, across);

                // (4) THIN RIDGED-NOISE LANES across the flow (the pow(saturate(1-|g1-g2|k)) streak idiom).
                float g1 = ValueNoise(PixelizeGrid(lineUV, _DriftLineGrid));
                float g2 = ValueNoise(PixelizeGrid(lineUV * 1.7 + 3.3, _DriftLineGrid));
                float lanes = pow(saturate(1.0 - abs(g1 - g2) * 2.4), 3.0);   // bright thin veins => streaks

                // (4b) SCUM GATHERS WHERE THE SURFACE CONVERGES. A drift line is not a long texture — it
                // is floating material COLLECTED on a convergence line, which is why real ones sit in
                // bands with clean water between them. Reuse ADR 0027 num 3 ConvergenceGate off the SAME
                // WaveFieldSample the foam's convergence term reads (four taps, central-differenced into
                // the second derivatives) so the lines and the convergence FOAM agree about where the
                // surface folds, instead of holding two opinions about one piece of physics. Weight 0
                // returns exactly 1 = today (twin: WaterDriftLines.ConvergenceWeight); the whole branch
                // is unreachable at the shipped default.
                if (_DriftLineConvergence > 0.001)
                {
                    float conv = WavePinch01(worldXY, waveFreqScale, waveFetchFactors);
                    lanes *= lerp(1.0, conv, saturate(_DriftLineConvergence));
                }

                // (4b') BROKEN INTO PIECES (_DriftLineBreak; twin: WaterDriftLines.Piece01): a lane is the zero
                // contour of |g1 - g2|, and contours close, so stretched along the flow they drew long smooth
                // loops, the "tube lights" of the open-sea audit. A slow noise read along the lane's own length
                // (y metres a piece) cuts it where it falls under z, tapering over DRIFT_BREAK_TAPER, and its
                // across term moves the cuts slowly from lane to lane. x = 0 skips this, bit-exact.
                [branch] if (_DriftLineBreak.x > 0.0)
                {
                    float metre = max(_DriftLineScale, 1e-4);
                    float pieceLen = max(_DriftLineBreak.y, 1e-3);
                    float2 pieceUV = float2(along * stretch / (metre * pieceLen),
                                            across / (metre * pieceLen * DRIFT_BREAK_ACROSS)) + DRIFT_BREAK_SEED;
                    float piece = smoothstep(_DriftLineBreak.z, _DriftLineBreak.z + DRIFT_BREAK_TAPER,
                                             ValueNoise(PixelizeGrid(pieceUV, _DriftLineGrid)));
                    lanes *= lerp(1.0, piece, saturate(_DriftLineBreak.x));
                }

                // (4c) the lanes in flat tones on the art grid (_DriftLineTones; 0 = the smooth lanes, bit for bit).
                lanes = DriftLaneTone(lanes);

                // (5) gates: sea-state bell * foam-dodge (fade down as wind rises) * open-water (fade at shore).
                float windDodge = 1.0 - saturate(_Roughness) * 0.7;          // ease off so they don't fight foam
                float openWater = saturate(dt);                              // ~0 at the wet edge -> 1 offshore
                float amount = lanes * seaState * windDodge * openWater * saturate(_DriftLineStrength);

                // (6) faint tint toward the foam colour (a=0 on _DriftLineColor reuses _FoamColor — rule 6 knob).
                float3 tint = _DriftLineColor.a > 0.001 ? _DriftLineColor.rgb : _FoamColor.rgb;
                return tint * amount * 0.35;                                  // faint: streaks, not a paint layer
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS);
                OUT.positionCS = pos.positionCS;
                OUT.uv = IN.uv;
                OUT.worldXY = pos.positionWS.xy;
                OUT.cellLift = 0.0;
                return OUT;
            }

            // Zero = native. Positive shades one pixel per shown art cell. Negative
            // replays that colour while testing depth and hull interiors at native size.
            float _HHWaterStride;

            // SHADED ONCE. The displaced sea is a mesh of 0.25 m triangles, and the card shades whole 2x2 blocks
            // for every triangle: with triangles of 8 and 4 screen pixels the sea was worked out about 1.5 and
            // 2 times for each pixel shown. Where art cells cannot be shared (_HHWaterStride 0), the mesh first
            // writes only its ground point, lift, depth and screen steps (pass HHWaterGround); one triangle over
            // the screen then shades each pixel once from those, and HHWaterResolve writes colour and depth.
            // Above 0 this draw is that one triangle, and the value is the metres across one screen pixel (the camera
            // looks straight on, so the ground's x step is that everywhere). 0 everywhere else.
            float _HHWaterOnce;
            static bool   hhHeld = false;
            static float4 hhHeldWorld = 0.0;
            static float2 hhHeldLift = 0.0;

            // Both the colour pass and the full-size cell lookup need the same
            // screen steps. The shown y step is the ground step plus the lift.
            float2 ArtCellGradients(Varyings IN)
            {
                hhWorldDx = ddx(IN.worldXY);
                hhWorldDy = ddy(IN.worldXY);
                float2 hhLiftD = float2(ddx(IN.cellLift), ddy(IN.cellLift));
                // SHADED ONCE (_HHWaterOnce): the steps the mesh had at this pixel, brought with it.
                if (hhHeld)
                {
                    hhWorldDx = hhHeldWorld.xy;
                    hhWorldDy = hhHeldWorld.zw;
                    hhLiftD = hhHeldLift;
                }
                return hhLiftD;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float t = _Time.y;
                // THE ART GRID (owner ruling 2026-11-26): shade this fragment at the centre of its art cell, so
                // every screen pixel of one art pixel gets one colour and every edge in the sea (the shore band,
                // the foam, the swell, the depth tones) falls on an art-pixel edge. The gradients are taken from
                // the unsnapped position first (see hhWorldDx). worldXY is still set exactly once.
                float2 hhLiftD = ArtCellGradients(IN);
                float artPpu = max(_PixelsPerUnit, 1.0);
                float2 worldXY = (_ArtGridSnap > 0.5) ? (floor(IN.worldXY * artPpu) + 0.5) / artPpu : IN.worldXY;
                // ON THE SCREEN'S ART CELLS (_ArtCellSnap.x; twin: WaterArtCell.ShownCellGroundY): the displaced
                // stage lifts the sea up the screen by the wave, so a GROUND art cell landed across the screen's
                // art grid, a whole cell taller or shorter than its neighbour and stepped where the lift
                // changed: foam and highlights drew in part cells. Snapped where it is SHOWN (ground + lift) and
                // read back at that cell's ground, each screen art cell is one colour. The lift is read at the
                // cell's centre (its screen gradients, linear across a triangle), so every pixel of the cell
                // lands on the same ground point. No lift (the flat pass, the shore's faded edge) is the snap
                // above, bit for bit; 0 skips it.
                [branch] if (_ArtGridSnap > 0.5 && _ArtCellSnap.x > 0.5)
                {
                    float shownY = IN.worldXY.y + IN.cellLift;
                    float cellY = (floor(shownY * artPpu) + 0.5) / artPpu;
                    float sxX = hhWorldDx.x;                       // ground x per screen pixel across
                    float syY = hhWorldDy.y + hhLiftD.y;           // shown y per screen pixel down
                    sxX = abs(sxX) > 1e-7 ? sxX : 1e-7;
                    syY = abs(syY) > 1e-7 ? syY : 1e-7;
                    float pxX = (worldXY.x - IN.worldXY.x) / sxX;
                    float pxY = (cellY - shownY - (hhWorldDx.y + hhLiftD.x) * pxX) / syY;
                    worldXY.y = cellY - (IN.cellLift + hhLiftD.x * pxX + hhLiftD.y * pxY);
                }
                // WHOLE GROUND CELLS (_ArtCellGround.x; twin: WaterArtCell.NearestGroundCellY): that read-back is
                // exact across one triangle, but a shown cell crossed by a triangle's edge took two slightly
                // different grounds, and where a layer's own cell edge fell between them a single pixel of the
                // cell drew the other colour. Rounded to its nearest ground cell's centre, a shown cell reads a
                // point half a cell from every edge, so a tiny difference cannot split it. 0 skips it.
                [branch] if (_ArtGridSnap > 0.5 && _ArtCellSnap.x > 0.5 && _ArtCellGround.x > 0.5)
                    worldXY.y = (floor(worldXY.y * artPpu) + 0.5) / artPpu;

                // Painted mips still use the native footprint, even on the cell target.
                hhWorldDx /= max(_HHWaterStride, 1.0);
                hhWorldDy /= max(_HHWaterStride, 1.0);

                // THE SEA'S REACH: a pool the falling tide has cut off gets none of the sea's swell. Zeroing
                // the fetch factors zeroes every wave-field read below (lift, slope, crests, the swell read);
                // the surf, the wash and the fringe are gated by name further down. Exactly 1 when unbound.
                float seaReach = SeaReach01(worldXY, _WaterLevel);
            #if defined(HH_SHALLOWS_FLOOR)
                hhPondTufts = seaReach == 0.0 ? saturate(_PondTuftDensity) : 0.0;
            #endif

                // ---- layer 2 surface (computed first; warps the coords every other layer reads) -------------
                // ADR 0027 #9: the octaves' shoal depth — ONE guarded, STILL (unwarped) seabed read. The
                // surf warp below feeds the depth read, so the octaves cannot consume the fragment's own
                // depth (circular); the shoal drift keys the still read instead. Free at the shipped
                // defaults (the branch never runs; 1e5 = deep = every shift term is exactly 0). READ-only
                // use of the height map — the clip()/waterline read below is untouched (rule 5).
                float dispShoalDepth = 1e5;
                if (_DispersionScale > 0.001 && _DispersionShoalBunch > 0.001)
                    dispShoalDepth = max(_WaterLevel - SeabedElevation(worldXY), 0.0);
                float surf = SurfaceNoise(worldXY, t, dispShoalDepth);   // 0..1
            #if defined(_USE_SURFACETEX)
                // Painted ripple/detail (grayscale) scrolled with the current; blend over the procedural
                // noise. At strength 1 it fully replaces the procedural surface; at 0 it's pure procedural.
                float2 sScroll = normalize(_FlowDir.xy + float2(1e-4, 0)) * (_Flow * t);
                // untile so the painted ripple's repeat grid stops reading at CALM (the headline fix).
                float surfTex = UntileSampleW(TEXTURE2D_ARGS(_SurfaceTex, sampler_SurfaceTex),
                                    worldXY, _PaintScale, sScroll, _UntileStrength).r;
                surf = lerp(surf, surfTex, _SurfaceTexStrength);
            #endif
                float swell = (surf - 0.5) * 2.0;                  // -1..1
                // chop pushes a small world-space warp into the depth read so the waterline shimmers with swell
                // ⚠️ ADR 0027 #4 deliberately does NOT scale THIS _NoiseScale read: the warp feeds
                // SeabedElevation -> depth -> clip() — the gameplay waterline. Changing its frequency with
                // sea state would move where the waterline shimmers, and Tier A must never touch the
                // height read/clip (the consumer audit's one excluded read; see the PR).
                float2 warp = float2(swell, ValueNoise(Pixelize(worldXY * _NoiseScale + 7.3)) - 0.5)
                              * _Chop * 0.5;
                warp *= seaReach;   // a cut-off pool's waterline does not shimmer with the sea's swell

                // ---- layer 1 depth gradient -------------------------------------------------------------------
                float elevation = SeabedElevation(worldXY + warp);
                float depth = _WaterLevel - elevation;             // metres; <= 0 means dry/exposed
                // ADR 0046: the water here is max(tide, still), so the REAL depth — the one the sim wades —
                // is the deeper of the two. With no still water StillLevelAt is -1e30 and depth keeps the
                // line above bit for bit. Only THIS depth composes: the swell's shore fade, the shoal read
                // above and the fetch/surf marches stay on the tide (a pond has no swell).
                depth = max(depth, StillLevelAt(worldXY + warp) - elevation);

                // Dry ground: the shader hands off to the terrain tiles below (draw nothing).
                //
                // COARSE PRE-CLIP. The swash below may advance the DRAWN wet edge onto ground the real
                // depth calls dry, by at most _SwashMaxEdgeShift metres of level — so everything beyond
                // that is unconditionally dry and can be thrown away here, before any shore work. The
                // EXACT edge is clipped once the swash is known (a few lines down). Splitting it this way
                // keeps the cheap rejection for the whole dry region and pays for the shore-gradient taps
                // only inside the narrow band the swash can actually reach.
                //
                // NOTE the swash reaches ONLY this fragment's drawn edge. The gameplay waterline —
                // ITidalTerrain / the walkability sim / _WaterLevel itself — is untouched, and the shift
                // is capped well inside the standing "wade ~0.5 m" tolerance (P1 integrity, rule 5).
                // ADR 0040 rev 3: the bore's run-up is the second thing allowed to move the drawn edge, and
                // it shares the swash's hard cap - folded into the reach here, so the pre-clip below keeps
                // its shape and the bound stays structural. _SurfRunUpStrength 0 = the swash's reach alone.
                float swashEdgeReach = max(saturate(_SwashMaxEdgeShift) * step(1e-6, saturate(_SwashEdgeShift)),
                                           saturate(_SwashMaxEdgeShift) * saturate(_SurfRunUpStrength));
                clip(depth + swashEdgeReach + 1e-4);
                // DRY GROUND STOPS HERE. The clip only throws the colour away: a card may still work through the whole
                // fragment for a clipped pixel. So everything below runs on the same test, down to the return (the body
                // is left where it stood, not indented). The marches wait for it too: nothing above reads them.
                half4 shown = half4(0.0, 0.0, 0.0, 0.0);
                [branch] if (depth + swashEdgeReach + 1e-4 >= 0.0)
                {
                // The WIND-FETCH envelope (ADR 0027 #1) — marched ONCE for this pixel and handed to every
                // WaveFieldSample below, including the finite-difference taps a few centimetres away (see the
                // cost note on WaveFieldSample). Exactly 1, and not one texture tap, while the model is off.
                float waveFetch01 = FetchMarch01(worldXY);
                FetchFactors waveFetchFactors = FetchFactorsFrom(waveFetch01, SwellShelter01(worldXY));
                waveFetchFactors.low *= seaReach;
                waveFetchFactors.high *= seaReach;
                float waveFetchEnv = FetchFactorAt(waveFetchFactors, clamp((int)(_WaveFieldParams.w + 0.5), 0, 7));
                // The SHORE's fetch: what the surf, the wash and the drawn edge read. It is this pixel's own
                // envelope until the surf block below moves it to the probe point a bore was born near.
                FetchFactors surfFetchFactors = waveFetchFactors;
                float surfFetchEnv = waveFetchEnv;
                // The BORE's fetch: the same read without the lee's ramp (the surf block below).
                FetchFactors surfBoreFactors = waveFetchFactors;
                float surfBoreEnv = waveFetchEnv;

                // ---- ORGANIC SHORE FRINGE (LOOK-ONLY prototype; cosmetic depthC — ADR 0012) ------------------
                // A revertible, defaults-off wiggle so the visible water-meets-land edge reads like a natural
                // coast even on glassy calm. `depthC` is a LOCAL cosmetic twin of `depth`, perturbed by
                // pixel-grid-quantized noise ONLY inside a thin band around the waterline. It feeds the VISIBLE
                // shore read (see-through alpha fringe + foam/shallow band) BELOW — never clip()/dt/the deep
                // tint/the caustic gate/_WaterLevel. At _ShoreNoise = 0 (the shipped property default) depthC ==
                // depth byte-for-byte, so every other material is unchanged. ALWAYS-ON (not chop-gated like the
                // `warp` above) so it reads on dead-calm glass — the whole point of the prototype.
                float shoreEdge = 1.0 - smoothstep(0.0, max(_ShoreNoiseBand, 1e-3), abs(depth));  // 1 at edge -> 0 outside the band
                // Pixel-grid-quantized value noise (organic SHAPE at the pixel scale, not sub-pixel smoothness —
                // the pixelization principle, ADR 0010 (2)); reuse the existing Pixelize + ValueNoise helpers.
                float shoreN = 0.0;
                [branch] if (shoreEdge > 0.0 || seaReach < 1.0)   // elsewhere both reads below multiply it by 0
                    shoreN = ValueNoise(Pixelize(worldXY) * max(_ShoreNoiseScale, 1e-3)) - 0.5;  // -0.5..0.5
                // ---- SLOPE-AWARE shore cosmetics (owner playtest 2026-07-23: "shoreline looks a bit
                // swirly"). The fringe wiggle and the beach swash below offset a cosmetic DEPTH, so their
                // VISIBLE contour excursion is amplitude ÷ the local beach slope — slope-blind constants
                // tuned on a steep edge painted METRES-wide swinging worm tongues on a gently painted bar
                // (excursion 5× the authored value at a 0.2 m/m beach). Scaling the depth offsets by the
                // LOCAL painted slope (saturated at the 1 m/m authoring reference) makes the authored
                // amplitudes read as CONTOUR metres on ANY coast: _SwashAmplitude / _ShoreNoise now mean
                // "metres of visible wet-edge excursion", steep shores keep today's look. Cosmetic only —
                // never depth/clip()/_WaterLevel/the sim (P1, rule 5); gated to the shore bands so the
                // gradient taps don't run on open water.
                float shoreCosmeticReach = max(max(_ShoreNoiseBand, 1e-3),
                                               max(_FoamWidth, 1e-3) * 2.0 + abs(_SwashAmplitude));
                float shoreSlope = 1.0;
                [branch] if (depth < shoreCosmeticReach)
                    shoreSlope = saturate(SeabedSlopeMag(worldXY));
                // ⚠️ The FRINGE NOISE keeps the RAW slope, deliberately. Flooring it here would put the
                // 2026-07-23 "swirly shoreline" defect straight back on the flats: that defect was chaotic
                // noise painting metres-wide worm tongues, and on a near-flat bar a floored slope is exactly
                // the licence to do it again. The lines are killed by DITHERING the band edge (below), which
                // addresses the actual cause — texture quantization — instead of drowning it in noise.
                float depthC = depth + shoreN * _ShoreNoise * shoreSlope * shoreEdge;   // cosmetic; == depth when _ShoreNoise = 0
                // A creek's and a pond's flat depth tones met on ruled seams and rings. Their edges wander here, in cut-off
                // water only, and not at all at its rim: the still edge does not move.
                depthC += shoreN * _StillBandWander * (1.0 - seaReach) * saturate(depth / 0.1);

                // The SWASH, by contrast, does get a floored slope (owner judge pass 2026-08-01). The slope
                // scaling is right in principle — it makes the authored amplitude read as CONTOUR metres on
                // any coast — but it assumed a slope that is always measurably non-zero. On the sandbar flats
                // the 8-bit height map is literally FLAT across whole texel runs, so the central difference
                // returns 0 and the swash was multiplied to nothing precisely where the owner was standing
                // when he said he could not see it. A flat beach should get a LONG, LOW run-up, not a dead
                // one. Unlike the fringe noise this is safe to floor because the swash is a COHERENT
                // travelling sine, not noise: it reads as a wash, never as worm tongues. The floor sits below
                // the 0.18 m/m reference coast the swirl guard renders, so nothing that guard measures moves.
                float swashSlope = max(shoreSlope, saturate(_ShoreSlopeFloor));

                // ==== THE SURF, RESOLVED BEFORE THE EDGE (ADR 0040 rev 3) ==================================
                // Moved up from after the sky layers so the BORE's run-up (below) can move the drawn wet
                // edge's clip and the fringe's foam depth. Its outputs are read by the fringe and the surf
                // compose further down exactly as before; nothing it reads is computed later than here.
                // ---- BREAKING WAVES (ADR 0040), resolved BEFORE the fringe so the fringe can yield ----
                // Owner ruling, 2026-08-28: "surf supersedes the fringe" where the sea is actually breaking.
                //
                // The shore-foam fringe is a band drawn at a fixed width off the waterline — it has always
                // been the STAND-IN for whitewater, drawn geometrically because nothing knew where waves
                // really break. Now something does. So where the computed whitewater is alive it takes the
                // fringe's place, and everywhere it is not (calm water, sheltered water, a coast too deep
                // to break on) the fringe is untouched.
                //
                // WARNING: it yields to `alive`, NOT to `breaking`. Breaking is 1 all the way up the beach,
                // so superseding on that would delete the foam at the water's edge — where a bore that has
                // already died becomes swash, and where there really is white. Yielding to the whitewater's
                // ENERGY hands the fringe over exactly where the physical foam exists and hands it back
                // where the bore has spent itself. The white is RELOCATED to where physics puts it, not
                // removed.
                float surfBreaking = 0.0, surfAlive = 0.0, surfCover = 0.0;
                float surfXi = 0.0, surfPlunge = 0.0, surfLip = 0.0, surfBarrel = 0.0;
                float ageM = 0.0;
                float2 surfDir = float2(0.0, 0.0);
                // v8: the ground's own uphill direction at THIS pixel (the wash line's tap reads it), and the shore
                // surf's share and cover (the breaker's band beside a beach; 0 = the open breaker's look).
                float2 groundDir = float2(0.0, 0.0);
                float surfShore = 0.0, surfCoverShore = 0.0, surfShoreBreak = 1.0;
                // The look the breaker wears: the shore zone's share, floored by _SurfShoreLook (= surfShore at 0).
                float surfLook = 0.0;
                // The shore surf by age: seconds since this pixel's sheet front passed, and how fresh it still draws.
                float surfFrontAgeS = 1e4, surfFresh = 0.0, surfAgedShare = 1.0;
                // The shore lip's own tear (the churn before its evening); 1 = whole.
                float surfLipTear = 1.0;
                // The shore surf's openings: how far behind the lip's leading edge (0 front .. 1 back), and the
                // hard open masks of the lip and of the sheet behind it (1 = whole).
                float surfLipBehind = 0.0, surfLipOpen = 1.0, surfSheetOpen = 1.0;
                // The opening field itself (0.5 where it was never read), for the residue's own openings.
                float surfOpenField = 0.5;
                float drainField = 0.5, drainShare = 0.0;
                bool drainRim = false;
                float surfLipTrail = 0.0, lipTravel = 0.0;
                float surfJoinStep = 0.0, surfJoinLip = 0.0;
                // Negative until the lip needs the wash's four-tap tent. Reuse it at the residue pass.
                float overlapCover = -1.0, overlapFresh = 0.0;
                float surfBank = 0.0, surfBankWhite = 0.0;
                // The BORE (ADR 0040 rev 3): its pulse here (1 = a crest's front is passing), the wash's
                // reach in metres of level, and the breaking face's slope for the light. All three stay at
                // their zeros — no pulse read, no reach, no face — unless their look dials are up.
                float surfBore = 1.0, surfSheet = 1.0, surfRunUpM = 0.0, anatomyAge = 0.0;
                float surfCrest = 1.0;   // how big the crest was that laid this sheet, against the swell's own (1 = whole)
                // The foam a wave leaves on the sand: the reach its crest got (metres of level, the run-up at the
                // pulse's peak) and the seconds since that crest passed. No crest read here = nothing left.
                float leftFoamReachM = 0.0, leftFoamAgeS = 0.0, leftFoamReach2M = 0.0, leftFoamPeriodS = 0.0;
                // Metres seaward of the still waterline along the ground (negative up the sand): the depth over the
                // floored ground slope, the same projection the beach band uses. The sheet's sweep reads it.
                float surfShoreX = 0.0;
                // This stretch's lobe of the wash's edge (WashLipLobes): x = level the edge stands up, y = the lip's width share.
                float2 washLobe = float2(0.0, 0.0);
                // How far this stretch holds the breaker's white off the still line: 0 in a lobe's heart, 1 in a gap.
                float lipStand01 = 0.0;
                float2 surfFrontSlope = float2(0.0, 0.0);
                // ADR 0040 rev 3: with the run-up dial up, the BEACH BAND - the metres of level the wash can
                // reach above the still-water line - is evaluated too, or the drawn edge could never move
                // onto the sand. A beach pixel reads the surf at its own WATERLINE point (projected down the
                // floored shore slope, the swash's own metres-of-contour idiom), so it inherits that bore's
                // age, phase and reach instead of marching from dry ground; the clip below then decides
                // whether the wash has actually reached it. At the dial's 0 the reach is 0 and the gate is
                // the previous 'depth > 0' exactly. The C# probe (BreakerMath.SurfAt) keeps its dry-ground
                // refusal: it answers for hulls, and a hull is never on the beach.
                float surfBeachReach = saturate(_SurfRunUpStrength) * saturate(_SwashMaxEdgeShift);
                float2 surfEvalXY = worldXY;
                float surfEvalDepth = depth;
                if (_SurfStrength > 0.001 && _BreakerOuter.w > 0.5 && depth > -surfBeachReach)
                {
                    // v9 (the fix3 editor look, the line torn round the gravel mounds): the wash's ground
                    // frame is read over ±_WashGroundScale. Read over ShoreDir's ±0.4 m, a mound turned the normal
                    // round (up its own flank), so the pixels about it projected to scattered waterline points and
                    // read different bores: hatched shards and a torn line at peak.
                    float3 groundFrame = GroundFrame(worldXY, _WashGroundScale);
                    groundDir = groundFrame.xy;
                    surfShoreX = depth / max(max(groundFrame.z, saturate(_ShoreSlopeFloor)), 1e-3);
                    [branch] if (_WashLipLobes.x > 0.0 && depth < _WashSeawardDepth)
                    {
                        washLobe = WashLipLobes(worldXY + warp, groundFrame, depth, t);
                        // The breaker's white stands off the still line where the wash's lip is narrow, and meets it in a
                        // lobe's heart. On a flat shore surfShoreX counts short metres, so the share falls with the slope. On a
                        // steep one the whole break is a metre or so wide, so it falls again there and the white keeps its body.
                        if (_SurfEdgeBend.x > 0.0)
                        {
                            float steep = groundFrame.z / max(saturate(_ShoreSlopeFloor), 1e-3);
                            lipStand01 = (1.0 - saturate(washLobe.y / _WashLipLobes.x)) * min(steep, 1.0 / max(steep, 1e-3));
                        }
                    }
                    if (depth <= 0.0)
                    {
                        // v8 (the editor look of f07a839): projected from the point the depth was READ at
                        // (worldXY + warp) by the tide depth read there. v7 projected from worldXY by the warped
                        // (and still-water) depth, so the chop warp's normal component moved the waterline point
                        // pixel by pixel: pixels on one shore normal read different bores (their march, phase and
                        // xi), the run-up was no longer one shore quantity, and the drawn edge tore at peak. Now
                        // every pixel of a normal lands on the same point of the still line wherever the beach
                        // is steeper than the floor (twin: WaterSurface.BeachSurfEvalPoint).
                        float groundSlope = max(groundFrame.z, saturate(_ShoreSlopeFloor));
                        surfEvalXY = worldXY + warp + groundDir * ((_WaterLevel - elevation) / max(groundSlope, 1e-3));
                        // v9: ONE correcting step onto the still line (a Newton step along the same normal). A mound's
                        // pixels stand above the beach's plane, so the first step sent them past the still line by
                        // their bump over the slope, onto water whose bore is at another phase: the line tore round
                        // the mounds. The ground read where the first step landed puts them back on the line their
                        // neighbours read; on a planar beach the step is 0 and nothing moves.
                        surfEvalXY += groundDir * ((_WaterLevel - SeabedElevation(surfEvalXY)) / max(groundSlope, 1e-3));
                        surfEvalDepth = 0.02;                       // BreakerMath.MinDepthMeters
                    }
                    // A shoaling wave REFRACTS toward shore-normal, which is why surf runs in parallel to
                    // the depth contours however the swell was heading offshore. The seabed gradient IS
                    // that direction and this shader already derives it per pixel. Refraction is not
                    // otherwise modelled; this is where it enters, and BreakerMath.MetersSinceBreakAlong
                    // takes the heading as a parameter so the C# reference can be handed the same one.
                    surfDir = ShoreDir(surfEvalXY);
                    // THE SHORE ZONE (v8; v9 reads it before the gate): where the ground _WashSurfReach metres
                    // shoreward stands above the run-up's reach, the surf beside it is the shore surf (below). A bar
                    // with water behind it, and the open sea, read 0 here and keep the open breaker's look, bit for bit.
                    // Twin: WaterSurface.ShoreSurfShare01.
                    if (_WashSurfReach > 0.0 && dot(surfDir, surfDir) > 1e-6)
                    {
                        float shoreTapDepth = _WaterLevel - SeabedElevation(surfEvalXY + surfDir * _WashSurfReach);
                        surfShore = saturate(-shoreTapDepth / max(surfBeachReach, 1e-3));
                    }
                    // THE ONE SURF LOOK: the zone above is a 0.35 m ramp of ground 10 m inland, so wherever the inland
                    // ground stepped, the band in the water switched look along one shore normal: a straight cut
                    // between the capped translucent sheet and the open breaker's solid one. Floored here, the look is
                    // the shore surf's on every breaker; surfShore itself still gates the box and the envelope reads.
                    // Twin: WaterSurface.ShoreSurfLook01.
                    surfLook = max(surfShore, saturate(_SurfShoreLook));
                    // v9 (the fix3 editor look, the band's ~20 px square steps): the break gate's contour IS a
                    // depth contour of the 8-bit painted height, which holds one code for ~3 texels (1.5 m, 144 px at
                    // 96 px/m) along this shore and then steps 0.047 m; at the shore's slope one code is ~0.2 m of
                    // contour, so the gate stood in squares one texel run long. In the shore zone the gate reads the
                    // depth averaged over _WashSurfSmooth metres ALONG the shore (a box over one code run), which
                    // takes the steps out and leaves the shore's own shape. "Along" is read off the ground's frame
                    // (_WashGroundScale), not the pixel's ShoreDir: at a plateau's corner the pixel gradient turns
                    // up to 90 degrees, and a box read across the shore there cut thin unbroken lenses into the band.
                    // Twin: WaterSurface.AlongShoreGateDepth.
                    float surfGateDepth = surfEvalDepth;
                    if (surfShore > 0.0 && depth > 0.0 && _WashSurfSmooth > 0.0)
                    {
                        float2 alongAxis = dot(groundDir, groundDir) > 1e-6 ? groundDir : surfDir;
                        float2 alongShore = float2(-alongAxis.y, alongAxis.x) * (_WashSurfSmooth / 3.0);
                        // The box moves the pixel's own depth by the GROUND's along-shore mean, so the wave's height
                        // in that depth is kept; and wet water stays wet: a tap on the next plateau up must not
                        // read the pixel as dry ground (SurfBreaking01's depth <= 0), which cut unbroken lenses.
                        float boxDepth = surfEvalDepth
                                       + ((elevation - SeabedElevation(worldXY + warp + alongShore))
                                          + (elevation - SeabedElevation(worldXY + warp - alongShore))) / 3.0;
                        surfGateDepth = max(lerp(surfEvalDepth, boxDepth, surfShore), 1e-3);
                    }
                    // THE ENVELOPE, ONLY WHERE SOMETHING READS IT (the Rice Point noon cost, PR 1471): the fetch
                    // reads below (the lee lattice's two, or the one) feed the break gate, which is 0 for any
                    // envelope past the deepest outer or break depth at the three anchors, and the shore's wash,
                    // edge and fringe, each of which is 0 past its own depth whatever the envelope: the wash on the
                    // sand past _WashSeawardDepth, the drawn edge's swash past the cosmetic shore band, the fringe's
                    // swash past its reach and its foam past _FoamWidth (less the dither's half), and the shore surf
                    // where the shore zone is 0. Past all of them no pixel can read the envelope, so the reads are
                    // not taken and the pixel keeps its own (as where this block never runs). Bit-exact.
                    bool surfGateCanOpen = surfGateDepth > 0.0
                        && surfGateDepth < max(max(max(_BreakerOuter.x, _BreakerOuter.y), _BreakerOuter.z),
                                               max(max(_BreakerDepths.x, _BreakerDepths.y), _BreakerDepths.z) + 1e-3);
                    float surfEnvShoreDepth = max(max(_WashSeawardDepth, 1e-3), shoreCosmeticReach);
                    float surfEnvFringeDepth = max(max(_FoamWidth, 1e-3) * 2.0 + max(abs(_SwashAmplitude), 1e-3),
                                                   max(_FoamWidth, 1e-3) + 0.5 * abs(_FoamEdgeDither));
                    bool surfEnvRead = surfGateCanOpen || surfShore > 0.0
                                    || depth < surfEnvShoreDepth || depthC < surfEnvFringeDepth;
                    // A bore carries the energy it was born with, and the beach it runs onto does not take it
                    // back. So the surf reads the wind-fetch envelope _BreakerRefract.w metres SEAWARD of here
                    // along the shore normal (BreakerSettings.BoreFetchProbeMeters). Read on the sand, a near-
                    // alongshore wind put a thin lee strip on the beach wherever the fetch march clipped it,
                    // and the drawn edge notched along that strip's ragged border (owner clip review
                    // 2026-11-15, "remove any jaggedness"). A headland's lee is wider than the probe and
                    // stays. 0 (unpublished) = the pixel's own envelope, as before.
                    float surfFetchProbeM = max(_BreakerRefract.w, 0.0);
                    float2 fetchProbeXY = surfEvalXY;
                    bool boreHardReadOwed = false;
                    if (surfEnvRead && surfFetchProbeM > 0.0 && dot(surfDir, surfDir) > 1e-6)
                    {
                        fetchProbeXY = surfEvalXY - surfDir * surfFetchProbeM;
                        // THE LEE'S EDGE, SOFTENED (the pale wedge at Rice Point, dusk): land shadows the march
                        // along the wind (or the swell) on a hard straight line, so the envelope the wash reads
                        // jumped from open sea to dead lee in one pixel and the wash stopped dead on it. With
                        // _BoreLeeFade.x metres published, the envelope is read at the two points of a world-
                        // fixed lattice that bracket the probe across the shadow and blended by the probe's
                        // place between them: the line becomes a ramp that wide, and nothing crawls with the
                        // camera. 0 = one read, as before. Twin: BreakerMath.BoreLeeLattice.
                        float leeSoftM = max(_BoreLeeFade.x, 0.0);
                        float2 leeShadowDir = BoreLeeShadowDir();
                        if (leeSoftM > 0.0 && dot(leeShadowDir, leeShadowDir) > 1e-6)
                        {
                            float2 leeAcross = float2(-leeShadowDir.y, leeShadowDir.x);
                            float leeC = dot(fetchProbeXY, leeAcross) / leeSoftM;
                            float leeC0 = floor(leeC);
                            float leeFr = leeC - leeC0;
                            float2 leeA = fetchProbeXY + leeAcross * ((leeC0 - leeC) * leeSoftM);
                            float2 leeB = leeA + leeAcross * leeSoftM;
                            FetchFactors leeFa = FetchFactorsFrom(FetchMarch01(leeA), SwellShelter01(leeA));
                            FetchFactors leeFb = FetchFactorsFrom(FetchMarch01(leeB), SwellShelter01(leeB));
                            surfFetchFactors.low = lerp(leeFa.low, leeFb.low, leeFr);
                            surfFetchFactors.high = lerp(leeFa.high, leeFb.high, leeFr);
                            // THE BORE KEEPS THE HARD READ (Rice Point, noon): the ramp is for the wash's reach and
                            // its edge. Fed to the bore, it moved the break line, the clock and the birth across the
                            // ramp, so each slab's hard foam edge cut it at its own place and the slabs broke into
                            // angular pieces, shifted cell by cell, where the one read draws them whole. The break
                            // gate, the march, the clock and the births read the probe's own envelope, as before.
                            // Where the two reads differ by no more than _BoreLeeFade.z (open water, a smooth fetch)
                            // the ramp is no shadow line and the blended envelope is the bore's too, at no third read.
                            // 0 = the hard read wherever the two differ at all. Twin: BreakerMath.BoreTakesHardRead.
                            // The read itself is taken below, once the break gate's depth is known (THE HARD READ,
                            // ONLY WHERE IT CAN BREAK).
                            surfBoreFactors = surfFetchFactors;
                            float4 leeStep = max(abs(leeFa.low - leeFb.low), abs(leeFa.high - leeFb.high));
                            if (max(max(leeStep.x, leeStep.y), max(leeStep.z, leeStep.w)) > max(_BoreLeeFade.z, 0.0))
                                boreHardReadOwed = true;
                        }
                        else
                        {
                            surfFetchFactors = FetchFactorsFrom(FetchMarch01(fetchProbeXY), SwellShelter01(fetchProbeXY));
                            surfBoreFactors = surfFetchFactors;
                        }
                        // The probe is the sea's energy, but THIS pixel's reach still decides what arrives.
                        surfFetchFactors.low *= seaReach;
                        surfFetchFactors.high *= seaReach;
                        surfFetchEnv = FetchFactorAt(surfFetchFactors, clamp((int)(_WaveFieldParams.w + 0.5), 0, 7));
                        surfBoreFactors.low *= seaReach;
                        surfBoreFactors.high *= seaReach;
                        surfBoreEnv = FetchFactorAt(surfBoreFactors, clamp((int)(_WaveFieldParams.w + 0.5), 0, 7));
                    }
                    // THE HARD READ, ONLY WHERE IT CAN BREAK (the Rice Point noon cost, PR 1471): the bore's
                    // envelope is read by the gate below and, past it, by the march and the births, and nothing
                    // else. Where the gate's depth lies past the deepest outer edge any envelope can give (the
                    // largest of the outer and break depths at the three anchors), the gate is 0 whatever the
                    // envelope, so the third read could change no pixel and is not taken. Bit-exact; the read
                    // was two fetch marches over the lee's whole shadow.
                    // The gate and the march read only the DOMINANT train's slot, which one march decides (the
                    // swell's shelter when the swell dominates, the wind's fetch otherwise), so that march alone
                    // is taken here; the other is taken only where a bore is born (the births read every slot),
                    // and the envelope there is built from the same two marches as before.
                    int boreDominant = clamp((int)(_WaveFieldParams.w + 0.5), 0, 7);
                    bool boreDominantIsSwell = _WaveSwell.x > 0.0 && boreDominant >= 6;
                    float boreHardFetch = 1.0;
                    float boreHardShelter = 1.0;
                    bool boreHardReadHalf = false;
                    if (boreHardReadOwed && _BreakerOuter.w >= 0.5 && surfGateDepth > 0.0
                        && surfGateDepth < max(max(max(_BreakerOuter.x, _BreakerOuter.y), _BreakerOuter.z),
                                               max(max(_BreakerDepths.x, _BreakerDepths.y), _BreakerDepths.z) + 1e-3))
                    {
                        if (boreDominantIsSwell) boreHardShelter = SwellShelter01(fetchProbeXY);
                        else                     boreHardFetch = FetchMarch01(fetchProbeXY);
                        boreHardReadHalf = true;
                        FetchFactors boreGateFactors = FetchFactorsFrom(boreHardFetch, boreHardShelter);
                        boreGateFactors.low *= seaReach;
                        boreGateFactors.high *= seaReach;
                        surfBoreEnv = FetchFactorAt(boreGateFactors, boreDominant);
                    }
                    surfBreaking = SurfBreaking01(surfGateDepth, surfBoreEnv);
                    // The drawn gate stands this stretch's bend further out (metres of level; see ShoreSurfEdgeBendM).
                    // Only ever OUT: the surf test's corner already starts its sheet .5 m inside the gate. Beside a beach
                    // only, and not over a shallow bank. surfStepBendM is the march's and the front's share of it.
                    float surfEdgeFall = 0.0;
                    float surfStepBendM = 0.0;
                    if (_SurfEdgeBend.x > 0.0 && surfShore > 0.0 && depth > 0.0
                        && surfGateDepth < BreakerDepthAtEnv(_BreakerOuter.xyz, _BreakerDepths.w, surfBoreEnv)
                                         + (_SurfEdgeBend.x + max(_WashDrainPatches.z, 0.0)) * max(groundFrame.z, saturate(_ShoreSlopeFloor)))
                    {
                        float edgeKeep = surfShore * (1.0 - ShoreSurfBank01(worldXY + warp, groundDir, surfLook));
                        surfEdgeFall = groundFrame.z * ShoreSurfEdgeBendM(worldXY + warp, groundFrame, depth, surfShoreX, edgeKeep, t);
                        surfBreaking = max(surfBreaking, SurfBreaking01(max(surfGateDepth - surfEdgeFall, 0.5 * surfGateDepth), surfBoreEnv));
                        // The bend the march and the front read fades in from the still line instead: 0 there, full at the
                        // lip's join, so the march's step bends wherever it falls. Its point up the shore is taken over half
                        // the slope floor at least: on a shelf the bare slope swung it metres, and the front ran back out.
                        surfStepBendM = ShoreSurfEdgeBendM(worldXY + warp,
                            float3(groundFrame.xy, max(groundFrame.z, 0.5 * saturate(_ShoreSlopeFloor))), depth,
                            max(_SurfJoin.x, 1.6 * _SurfEdgeBend.x) + surfShoreX, edgeKeep, t);
                    }
                    // The tent can still hold wash just outside the break. Limit the rim to one
                    // patch beside a breaking beach, with the same slope floor as the sweep.
                    if (_WashDrainPatches.y > 0.0 && _WashDrainPatches.z > 0.0 && surfShore > 0.0
                        && surfBreaking <= 0.002 && depth > 0.0 && _SurfShoreOpen.y > 0.0 && _SurfBeatStrength > 0.0)
                    {
                        float rimDepth = surfGateDepth - max(groundFrame.z, saturate(_ShoreSlopeFloor)) * _WashDrainPatches.z;
                        rimDepth -= surfEdgeFall;               // the rim outside the gate goes with the bent gate
                        drainRim = SurfBreaking01(max(rimDepth, 1e-3), surfBoreEnv) > 0.002;
                    }
                    if (surfBreaking > 0.002 && dot(surfDir, surfDir) > 1e-6)
                    {
                        float travelS = 0.0;
                        // THE MARCH'S STEP BENDS WITH THE EDGE. The march counts whole steps, so ageM and travelS jump (a
                        // step, and about .9 s) on one depth contour, and the front stood there a second as a ruled line.
                        // Read surfStepBendM further in, everything on the bore's clock below (births, pulse, sheet, tones,
                        // face, lip) is there what it is that much nearer the shore, so the contour bends and nothing past
                        // it changes. The same sixteen taps; 0 = where it always read, bit for bit.
                        SurfMarch(surfEvalXY + surfDir * surfStepBendM, surfDir, surfBoreEnv, ageM, travelS);
                        // The whitewater: the shipped local-speed law, blending toward the travel-time law
                        // as the run-up dial comes up (a wash that could never reach the sand is not a
                        // run-up; at 0 the sheet is today's exactly - see SurfWhitewaterByTravel01).
                        float aliveLocal = SurfWhitewater01(ageM, surfEvalDepth);
                        float aliveTravel = SurfWhitewaterByTravel01(travelS);
                        surfAlive = lerp(aliveLocal, aliveTravel, saturate(_SurfRunUpStrength));
                        anatomyAge = ageM;   // the steady anatomy stands a fixed distance past the break line

                        // ---- THE BORE'S CLOCK (ADR 0040 rev 3) --------------------------------------
                        // The break line this bore was born on is the marched distance back upwave; the
                        // field's PUBLISHED phase there, read forward at minus the travel time, is the
                        // bore's phase here. One pulse per wave period, advancing at sqrt(g*d): a crest
                        // ARRIVES, peaks and passes. Evaluated at the DRAWN scale so it leaves with the
                        // crest the eye sees. Cost when the beat dial is 0: the phase read (a dot and a
                        // wrap) and nothing else — the birth sample is skipped below.
                        // The surf-similarity number, read ONCE here (the anatomy below used to read it):
                        // the bore's run-up and the plunging weight both key on it.
                        surfXi = SurfIribarren(surfEvalXY);
                        float boreBeat = saturate(_SurfBeatStrength);
                        float boreEdge = saturate(_SurfRunUpStrength);
                        float boreFace = max(_SurfFrontSlope, 0.0);
                        if (boreBeat > 0.001 || boreEdge > 0.001 || boreFace > 0.001)
                        {
                            float surfFreqScale = max(_OceanSwellScale, 1e-4) / 0.025;   // WAVE_LEGACY_SCALE_REF
                            float2 breakLinePt = surfEvalXY - surfDir * ageM;
                            float omega = SurfBoreOmega();
                            float periodS = omega > 1e-6 ? 6.2831853 / omega : 0.0;
                            float borePhase = SurfBoreClockPhaseDeg(breakLinePt, travelS, surfFreqScale);
                            // The SHEET is born at its front and ages behind it: it is the last crest's
                            // (sheetBirth). The PULSE - the run-up, the drawn edge, the face - keeps the reach
                            // its run-in got through the front (previousBirth, one period back) and eases to
                            // the new crest's by half a period, where the pulse is 0: it never jumps.
                            // The hard read's other march, taken only here (THE HARD READ, ONLY WHERE IT CAN BREAK).
                            if (boreHardReadHalf)
                            {
                                if (boreDominantIsSwell) boreHardFetch = FetchMarch01(fetchProbeXY);
                                else                     boreHardShelter = SwellShelter01(fetchProbeXY);
                                surfBoreFactors = FetchFactorsFrom(boreHardFetch, boreHardShelter);
                                surfBoreFactors.low *= seaReach;
                                surfBoreFactors.high *= seaReach;
                            }
                            float sheetBirth = SurfBoreBirth01(SurfBoreClockPoint(breakLinePt), travelS, borePhase, periodS,
                                                               surfFreqScale, surfBoreEnv, surfBoreFactors);
                            float previousBirth = SurfBoreBirth01(SurfBoreClockPoint(breakLinePt), travelS + periodS, borePhase,
                                                                  periodS, surfFreqScale, surfBoreEnv, surfBoreFactors);
                            float birth = SurfDrawnBoreBirth01(sheetBirth, previousBirth, borePhase, periodS);
                            surfBore = SurfBorePulse01(borePhase, _BreakerBore.x) * birth;
                            // THE SHEET ARRIVES (owner, 11-29: "then just appears quickly"). The bore's clock is one
                            // value over a whole march cell, and every sand pixel reads its waterline's, so the sheet
                            // was born over a whole band in one frame: the outer band, then the run-up a second later.
                            // With the sweep on it is born where a front has got to: from _SurfSheetSweepFromMetres
                            // seaward of the waterline in to the line at _SurfSheetSweepMps, and from the line up the
                            // sand at _SurfSheetSweepUpMps. It ages and builds from its own arrival, so a tone step
                            // runs across the band behind the front, never over it at once. Off (0) = the sheet as
                            // born, bit for bit. Twins: BreakerMath.SheetSweepDelaySeconds / BoreSheetSwept01.
                            float sheetSince = SurfSecondsSinceCrest(borePhase, periodS);
                            float sheetDelay = SurfSheetSweepDelay(surfShoreX);
                            // The front runs in along the breaker's own bend, or it crossed the water as one ruled line:
                            // where a stretch stands further out its front comes that much later (a few hundredths of a
                            // second). Never more than the delay itself, so nothing waits where there is no sweep.
                            // The bend is 0 at the waterline and on the sand: the run-up starts when it always did.
                            // Measured on surfShoreX's floored slope, as the sweep is: over the bare one a gentle shelf's
                            // front was held back by more than the sweep takes to cross the bend.
                            if (surfStepBendM > 0.0)
                                sheetDelay += min(groundFrame.z * surfStepBendM / (max(max(groundFrame.z, saturate(_ShoreSlopeFloor)), 1e-3) * max(_SurfSheetSweepMps, 0.1)), sheetDelay);
                            if (sheetDelay > 0.0)
                            {
                                float sheetAge = sheetSince - sheetDelay;
                                surfSheet = (sheetAge >= 0.0) ? exp(-sheetAge / max(_BreakerParams.y, 1e-3)) * sheetBirth : 0.0;
                            }
                            else
                                surfSheet = SurfBoreSheet01(borePhase, periodS) * sheetBirth;
                            // The sheet BUILDS over _SurfSheetBuildSeconds after its front passes instead of popping
                            // on (owner, 11-28). 0 = instant, bit for bit. Twin: BreakerMath.BoreSheetBuilt01.
                            if (_SurfSheetBuildSeconds > 0.001)
                                surfSheet *= smoothstep(0.0, _SurfSheetBuildSeconds, sheetSince - sheetDelay);
                            // The shore surf by age reads how long ago this pixel's front passed (the sheet's own clock).
                            surfFrontAgeS = sheetSince - sheetDelay;
                            surfCrest = sheetBirth;

                            // The wash's reach: Hunt's law on the height the bore was BORN with (the
                            // depth-limited height at the break line, not the local one, which is 0 at the
                            // very edge where the reach matters), what is left of it, and its pulse.
                            float breakDepth = BreakerDepthAtEnv(_BreakerDepths.xyz, _BreakerDepths.w, surfFetchEnv);
                            float standingAtBreak = max(_BreakerAnatomy.y, 0.0) * max(breakDepth, 0.0);
                            surfRunUpM = SurfRunUpMeters(standingAtBreak, surfAlive, surfXi, surfBore) * boreEdge;
                            // The reach the edge got at the LAST front (its pulse at 1, scaled by the run-in's
                            // birth) and how long ago that front passed: the foam it left stays there and fades.
                            leftFoamReachM = SurfRunUpMeters(standingAtBreak, surfAlive, surfXi, previousBirth) * boreEdge;
                            leftFoamAgeS = SurfSecondsSinceCrest(borePhase, periodS);
                            // The crest before that one's foam, one period older, for the carry (its reach from the
                            // run-in two periods back). Read only while the carry is on.
                            if (_WashLeftFoamCarry > 0.001)
                            {
                                float prevPrevBirth = SurfBoreBirth01(SurfBoreClockPoint(breakLinePt), travelS + 2.0 * periodS,
                                                                      borePhase, periodS, surfFreqScale, surfBoreEnv, surfBoreFactors);
                                leftFoamReach2M = SurfRunUpMeters(standingAtBreak, surfAlive, surfXi, prevPrevBirth) * boreEdge;
                                leftFoamPeriodS = periodS;
                            }

                            // The breaking FACE: the bore's own height profile, differentiated along the
                            // travel direction, as a slope the relief light and the sun's shade can see.
                            float boreSpeed = sqrt(max(_BreakerParams.z, 0.0) * max(surfEvalDepth, 0.02));
                            // Gated by the break gate like everything else in the surf: seaward of the
                            // break line the gate is barely open and there is no front to shade.
                            surfFrontSlope = surfDir * SurfFrontSlope(borePhase, _BreakerBore.x,
                                                                      standingAtBreak * birth * surfAlive * surfBreaking * boreFace,
                                                                      boreSpeed, omega);

                            // With the beat up the anatomy TRAVELS: the lip is thrown AHEAD of the front,
                            // the barrel hollows under it and the pocket peels at the curl, all measured in
                            // metres from the front (its seconds times its speed) rather than from the
                            // break line - so the event arrives with the crest and leaves with it.
                            float aheadOfFrontM = -SurfSignedSecondsFromCrest(borePhase, periodS) * boreSpeed;
                            anatomyAge = lerp(ageM, aheadOfFrontM, boreBeat);
                        }
                        // The BEAT: where the dial is up, the sheet is born at the front and ages behind
                        // it, and the anatomy below is an EVENT at the front rather than a standing band.
                        // 0 = the steady state the surf shipped with, exactly.
                        // Two-fold: the SHEET is born at the front and ages behind it; the anatomy is an
                        // EVENT at the front (the pulse). Both blend from EXACTLY 1, the steady state.
                        float beat = lerp(1.0, surfSheet, boreBeat);
                        float boreEvent = lerp(1.0, surfBore, boreBeat);

                        // The break line is denser than the bore trailing off it. This reads the SAME
                        // marched age — it is not a second clock — so retuning the decay moves both.
                        float crest = 1.0 - smoothstep(0.0, max(_SurfCrestWidth, 0.05), ageM);
                        float density = surfAlive * lerp(1.0, max(_SurfCrestBoost, 1.0), crest) * beat;

                        // Break the band up with the SAME evolving-churn language the fringe and the
                        // whitecaps use, drifting shoreward with the bore rather than scrolling against it,
                        // so the surf reads as this sea and not as a decal laid over it.
                        float2 surfDrift = surfDir * (_Flow * t * 0.5);
                        // Normals fan out on turns. An ever longer translation along
                        // each normal stretches the fine churn into parallel threads.
                        // Keep the offset within the local patch warp. EvolvingField
                        // continues to roll the texture and the bore carries the front.
                        if (_SurfRafts.x > 0.0 && surfShore > 0.0)
                        {
                            float reach = max(_SurfRafts.x * _SurfRafts.y, 1e-3);
                            surfDrift *= reach / (reach + length(surfDrift));
                        }
                        float churn = EvolvingField(worldXY, surfDrift,
                                                    max(_SurfNoiseScale, 1e-3), _SurfEvolveSpeed, t);
                        // THE MARBLING (the owner, 11-25): beside a beach the breaker's band lies in the shallows by
                        // the shore, and this churn thresholded there drew it as milky metre-wide patches with water
                        // veined between them. By the shore share (surfShore: 0 behind a bar and on the open sea, so
                        // those breakers keep their patches bit-exact) the churn is pulled toward its middle by
                        // _WashSurfEven, so the band reads as one soft sheet that thins with the bore's own age.
                        if (surfLook > 0.0) churn = lerp(churn, 0.5, saturate(_WashSurfEven) * surfLook);

                        // Metaball soft-threshold, lifted by how live the water is here: at the break the
                        // field clears the threshold almost everywhere (solid white), and as the bore ages
                        // only the field's peaks still clear it, so the sheet breaks into drifting patches
                        // and dies. That IS the dispersal, and it is the age doing it.
                        float field = saturate(churn + density * 0.75);
                        float thr = saturate(_SurfThreshold);
                        float soft = max(_SurfThresholdSoft, 1e-3);
                        surfCover = smoothstep(thr - soft, thr + soft, field) * saturate(surfBreaking * density);

                        // ---- PLUNGING ANATOMY: the LIP, the BARREL, the POCKET ---------------------
                        // Owner's three words, and each one is a read of quantities already computed
                        // rather than a fourth model. All of them multiply by surfPlunge, which the
                        // SEABED sets: on a gentle shoal it is 0 and this whole block is inert, which is
                        // how "barrels only where the bathymetry earns them" is enforced rather than
                        // promised.
                        //
                        // The stages are keyed to ageM — metres past the break line — which is the
                        // marched geometry, not a reconstructed phase. atan2(height, slope*d/k) is exact
                        // for one pure sine and is not a phase at all when fed the real four-train
                        // sharpened field, so nothing here reconstructs one.
                        // With the beat up, the lip is thrown AT the crest's arrival and travels with the
                        // bore; the barrel's hollow shades under it and the pocket peels beside it, then all
                        // of it collapses into the bore's back. Only where xi earns it — unchanged.
                        // THE LIP STANDS WITH THE BENT EDGE: the lip, barrel and pocket below read the surf as it is
                        // surfEdgeFall of level further in, so their shoreward edge bends as one piece. The line they stall
                        // on and the crest's clock were bent with the march above. Drawn anatomy only.
                        if (surfEdgeFall > 0.0 && boreBeat > 0.001)
                        {
                            float edgeOmega = max(SurfBoreOmega(), 1e-4);
                            surfEvalDepth = max(surfEvalDepth - surfEdgeFall, 0.02);
                            surfGateDepth = max(surfGateDepth - surfEdgeFall, 1e-3);
                            anatomyAge = lerp(ageM, -SurfSignedSecondsFromCrest(90.0 - degrees(edgeOmega * leftFoamAgeS), 6.2831853 / edgeOmega)
                                                    * sqrt(max(_BreakerParams.z, 1e-3) * surfEvalDepth), boreBeat);
                        }
                        surfPlunge = SurfPlunging01(surfXi) * saturate(_SurfPlungeStrength) * boreEvent;
                        if (surfPlunge > 0.002)
                        {
                            // A broken wave stands at gamma*d — it is only as tall as the water it is
                            // running over, which is why a big day and a small day throw the same lip in
                            // the last few metres.
                            float standing = max(_BreakerAnatomy.y, 0.0) * surfEvalDepth;
                            float throwM = standing * surfPlunge * max(_SurfLipThrow, 0.0);

                            // THE LIP: the crest outruns its base and lands AHEAD of it. A band centred
                            // throwM metres past the break line is that, stated directly.
                            // Under the surf look the band is _SurfShoreLip.x as wide (1 = as before, bit-exact).
                            // Twin: WaterSurface.ShoreSurfLipWidth.
                            // Second pass (the blind verdict of 12-17: narrowed on the beach too, the arrival lost its
                            // weight): the share is taken only where the look is worn OFF the beach (the bars and
                            // ledges whose slabs it cured), so beside a beach the lip keeps its whole width.
                            float lipWidth = max(_SurfLipWidth, 0.05) * lerp(1.0, max(_SurfShoreLip.x, 0.05), saturate(surfLook - surfShore));
                            // On the sand the lip inherits its bank from the same still-line point as the bore.
                            // Twin: WaterSurface.ShoreSurfBankWidth.
                            surfBank = ShoreSurfBank01(depth > 0.0 ? worldXY + warp : surfEvalXY, groundDir, surfLook);
                            if (surfBank > 0.0)
                                lipWidth = lerp(lipWidth, min(lipWidth, max(_SurfLipWidth, 0.05) * max(_SurfBank.z, 0.05)), surfBank);
                            // Resolve the last fraction of a march step for the drawn lip only. On a plane
                            // the distance in from the outer contour increases even where ageM stands still.
                            // Use the speed there across the step so shallower pixels cannot whiten first.
                            // Twin: WaterSurface.ShoreSurfLipAgeM. Barrel and pocket keep anatomyAge.
                            float lipAgeM = anatomyAge;
                            if (_SurfLipTravel.x > 0.0 && depth > 0.0 && boreBeat > 0.001 && surfLook > 0.0)
                            {
                                float outerM = BreakerDepthAtEnv(_BreakerOuter.xyz, _BreakerDepths.w, surfBoreEnv);
                                float stepM = max(_BreakerParams.x, 0.05);
                                float slopeM = max(max(groundFrame.z, saturate(_ShoreSlopeFloor)), 1e-3);
                                float withinM = (outerM - surfGateDepth) / slopeM - ageM;
                                // Keep more of the local dwell time in the shallows. A bank can project
                                // past the step, where the estimate no longer agrees with the march.
                                float inner = lerp(1.0, saturate(_SurfLipTravel.w), saturate(ageM / stepM));
                                float resolvedM = clamp(withinM, 0.0, stepM);
                                float agreement = saturate(1.0 - abs(withinM - resolvedM) / stepM);
                                float speedRatio = sqrt(max(outerM, 0.02) / max(surfEvalDepth, 0.02));
                                float offsetM = resolvedM - saturate(_SurfLipTravel.y) * stepM;
                                float distanceM = anatomyAge * speedRatio + offsetM - throwM;
                                lipTravel = saturate(_SurfLipTravel.x) * boreBeat * surfLook * inner * agreement;
                                lipAgeM = lerp(anatomyAge, throwM + distanceM * max(_SurfLipTravel.z, 0.05), lipTravel);
                                // Meet the sand lip at the still line. Only bring the approaching edge closer,
                                // so the back cannot linger as a second crest. Twin: ShoreSurfLipJoinM.
                                if (_SurfJoin.x > 0.0 && lipAgeM > throwM)
                                    lipAgeM = lerp(lipAgeM, clamp(anatomyAge, throwM, lipAgeM),
                                                   surfShore * (1.0 - smoothstep(0.0, _SurfJoin.x, surfShoreX)));
                            }
                            surfLip = surfBreaking * surfPlunge
                                    * (1.0 - smoothstep(0.0, lipWidth, abs(lipAgeM - throwM)));
                            // Where in the lip this pixel stands: 0 at its leading (shoreward) edge, 1 at its back.
                            surfLipBehind = saturate((throwM + lipWidth - lipAgeM) / (2.0 * lipWidth));
                            // A whole march step can share the same crest time. Estimate the distance back from
                            // its shoreward edge on the local slope. The last step ends at the waterline.
                            // Twin: WaterSurface.ShoreSurfLipTrail01. No change to the gate or either clock.
                            if (_SurfLipTones.y > 0.0 && depth > 0.0)
                            {
                                float outerDepth = BreakerDepthAtEnv(_BreakerOuter.xyz, _BreakerDepths.w, surfBoreEnv);
                                float marchM = max(_BreakerParams.x, 0.05);
                                float slope = max(max(groundFrame.z, saturate(_ShoreSlopeFloor)), 1e-3);
                                float trailM = marchM + ageM + (surfGateDepth - outerDepth) / slope;
                                // The cut advances with the lip. At its centre the full step is in play.
                                // A partial march tap already resolves a narrow moving rim between two wide
                                // bands. Keep that rim white by reducing the trail at the midpoint of the crossing.
                                float crossing = frac(ageM / marchM);
                                float stepBack = saturate(min(surfShoreX, trailM) / marchM) * abs(2.0 * crossing - 1.0);
                                surfLipTrail = saturate(stepBack * (2.0 * surfLipBehind));
                            }

                            // THE BARREL: the hollow the thrown lip encloses, between the break line and
                            // where the lip lands. Dark because it is in the lip's shadow — that shadow
                            // IS what makes a tube read as a tube.
                            surfBarrel = surfBreaking * surfPlunge
                                       * (1.0 - smoothstep(throwM * 0.75, throwM * 1.15, anatomyAge))
                                       * smoothstep(0.0, max(throwM * 0.35, 0.05), anatomyAge);

                            // THE POCKET: the powerful peeling zone beside the curl — breaking hard and
                            // broken JUST now. It reads the SAME marched age the lip and barrel do.
                            float pocket = surfPlunge * surfBreaking
                                         * (1.0 - smoothstep(0.0, max(_SurfPocketWidth, 0.1), anatomyAge));
                            surfCover = saturate(surfCover * lerp(1.0, max(_SurfPocketBoost, 1.0), pocket));
                        }

                        // ---- THE SHORE SURF (v8, the editor look of f07a839) ---------------------------------
                        // Beside a beach the breaker's band drew as a flat slab: density * 0.75 lifts the churn
                        // past thr + soft wherever density >= ~0.8 (the crest boost makes it 1.6), so the cover
                        // was saturate(breaking * density) = 1 and the churn never showed; SurfBandValue then
                        // banded it with Bayer cells. Here, where the ground _WashSurfReach metres shoreward stands
                        // above the run-up's reach (a bar with water behind it reads 0 and keeps the open look),
                        // the band is the churn thresholded against the break gate, its energy's lift at
                        // _WashSurfLift: broken patches with water between them, thinning as the bore ages.
                        // v9 (the fix3 editor look): the slab at peak was the LIP, not the sheet - the lip band
                        // drew 1 across 1.5-2 m (the debug view's lip channel), smooth since v8 and capped at 0.6, so a
                        // flat pale sheet; the lip now breaks on the same churn (surfShoreBreak). And the churn is read
                        // _WashSurfDetail times finer: at the open breaker's scale its blobs were metres wide with
                        // lattice-straight edges, drawn as brown and grey patches and a straight seam in the swash.
                        // Twins: WaterSurface.ShoreSurfShare01 / ShoreSurfCover01.
                        if (surfLook > 0.0)
                        {
                            float churnShore = EvolvingField(worldXY, surfDrift,
                                                             max(_SurfNoiseScale, 1e-3) * max(_WashSurfDetail, 1.0),
                                                             _SurfEvolveSpeed, t);
                            // THE SHORE SURF BY AGE (the beach audit of 12-17, one flat white veil): the top tone is
                            // the lip, drawn only within _SurfShoreAge.x seconds of the sheet's front; behind it the
                            // sheet keeps _SurfShoreAge.y of its weight, falling on by exp(-age / _SurfShoreAge.w), so
                            // through the shore's tone ladder it steps down to the edge tone and drains to bare water.
                            // Each pixel's clock is offset by the churn read (up to half the fresh time either way), so
                            // the lip's back edge and every step tear, and holes open first where the churn is low.
                            // Read in the composite (surfAgedShare). x 0 = off. Twins: WaterSurface.ShoreSurfFresh01 /
                            // ShoreSurfAgedShare01.
                            // Only where a front was read (surfFrontAgeS keeps its 1e4 "no front" when the beat is
                            // off): the steady sheet has no age to walk and draws whole.
                            if (_SurfShoreAge.x > 0.0 && surfFrontAgeS < 1e3)
                            {
                                float ageRead = surfFrontAgeS + (0.5 - churnShore) * _SurfShoreAge.x;
                                surfFresh = 1.0 - smoothstep(0.0, _SurfShoreAge.x, ageRead);
                                surfAgedShare = lerp(saturate(_SurfShoreAge.y)
                                                     * exp(-max(ageRead - _SurfShoreAge.x, 0.0) / max(_SurfShoreAge.w, 1e-3)),
                                                     1.0, surfFresh);
                            }
                            // THE SHORE LIP's tear: the churn read here, before the evening below, kept by
                            // _SurfShoreLip.y, so the lip breaks into torn white with water through it rather
                            // than drawing one solid band. y 0 = never read (the evened break alone). Twin:
                            // WaterSurface.ShoreSurfLipTear01.
                            if (_SurfShoreLip.y > 0.0)
                                surfLipTear = smoothstep(thr - soft, thr + soft,
                                                         lerp(churnShore, 0.5, saturate(_WashSurfEven) * (1.0 - saturate(_SurfShoreLip.y))));
                            // THE SHORE SURF'S OPENINGS: the churn as read (before the evening), ragged by a finer
                            // second read SURF_OPEN_RAG_SCALE times smaller on its own clock, against a threshold
                            // that grows across the lip from its leading edge (x) to its back (y), and in the sheet
                            // behind from x while fresh to z as the age dial drains it (so the fresh sheet the
                            // arrival is read on stays as whole as the lip's front). A step, not a ramp: the pixelized field makes
                            // every opening hard-edged on the art grid, and the field boils, so they change with the
                            // water. y 0 = never read. Twins: WaterSurface.ShoreSurfOpenField / ShoreSurfOpenThreshold.
                            if (_SurfShoreOpen.y > 0.0)
                            {
                                #define SURF_OPEN_RAG_SCALE 2.3
                                #define SURF_OPEN_RAG_SALT  float2(37.1, 11.7)
                                float rag = EvolvingField(worldXY + SURF_OPEN_RAG_SALT, surfDrift,
                                                          max(_SurfNoiseScale, 1e-3) * max(_WashSurfDetail, 1.0) * SURF_OPEN_RAG_SCALE,
                                                          _SurfEvolveSpeed, t);
                                float openField = lerp(churnShore, rag, saturate(_SurfShoreOpen.w));
                                float lipThr = lerp(saturate(_SurfShoreOpen.x), saturate(_SurfShoreOpen.y), surfLipBehind);
                                float sheetThr = lerp(saturate(_SurfShoreOpen.x), max(saturate(_SurfShoreOpen.z), saturate(_SurfShoreOpen.x)),
                                                      1.0 - saturate(surfAgedShare));
                                surfOpenField = openField;
                                // The first change of march tap separates the travelling lip from the deposit.
                                // Project its neighbourhood onto the shore normal, falling to zero at the break
                                // and by the second step. Twin: WaterSurface.ShoreSurfJoinStep01.
                                if (_SurfJoin.z > 0.0 && depth > 0.0 && boreBeat > 0.001)
                                {
                                    float outer = BreakerDepthAtEnv(_BreakerOuter.xyz, _BreakerDepths.w, surfBoreEnv);
                                    float rise = max(max(groundFrame.z, saturate(_ShoreSlopeFloor)), 1e-3) * max(_BreakerParams.x, 0.05);
                                    surfJoinStep = surfShore * saturate(1.0 - abs((outer - surfGateDepth) / rise - 1.0));
                                }
                                // Share one art-cell sample between the bank tips and the draining sheet.
                                bool readDrain = _WashDrainPatches.y > 0.0 && _WashDrainPatches.z > 0.0 && depth > 0.0
                                              && surfFrontAgeS < 1e3 && _SurfShoreAge.x > 0.0;
                                if (readDrain) drainField = WashDrainField(worldXY, t);
                                // Keep a connected centre on a bank, opening first at either margin.
                                // Twin: WaterSurface.ShoreSurfBankCut.
                                if (surfBank > 0.0 && _SurfBank.w > 0.0)
                                {
                                    float margin = abs(2.0 * surfLipBehind - 1.0);
                                    float bankCut = saturate(_SurfBank.w) * (1.0 + margin);
                                    // On tight returns the local normal turns away from the bank's broader slope.
                                    // Break the lip there without thinning the swept sheet. Twin: ShoreSurfBankCut.
                                    if (_SurfBankTaper.x > 0.0 && depth > 0.0)
                                    {
                                        float turnAway = length(surfDir - groundDir);
                                        float tornCut = saturate(_SurfBankTaper.x) * (1.0 + margin + turnAway);
                                        // Centre the 0..1 drain field on its neutral midpoint so 0.5 leaves tornCut unchanged.
                                        bankCut = max(bankCut, tornCut + (0.5 - drainField));
                                    }
                                    lipThr = lerp(lipThr, max(lipThr, bankCut), surfBank);
                                    // Leave one interval of edge tone between the opening and the white core.
                                    surfBankWhite = surfBank * (bankCut + saturate(_SurfLipTones.z));
                                    // Leave another interval for thin foam along the torn edges.
                                    if (_SurfBankTaper.x > 0.0 && depth > 0.0)
                                        surfBankWhite += surfBank * saturate(_SurfLipTones.z);
                                }
                                surfLipOpen = step(lipThr, openField);
                                // Keep the lip and new sheet on their own churn. Group the cuts in the
                                // draining water with the deposit below. Twin: ShoreDrainShare01.
                                if (readDrain)
                                {
                                    drainShare = saturate(_WashDrainPatches.y) * (1.0 - surfFresh);
                                    openField = lerp(openField, drainField, drainShare);
                                }
                                surfSheetOpen = step(sheetThr, openField);
                            }
                            // The marbling dial: the churn pulled toward its middle (0.5, where the field centres),
                            // so at 1 the threshold reads one even value and the cover is the bore's energy alone.
                            // 0 = the churn as read, bit-exact (lerp(a, b, 0) is a). The twin ShoreSurfCover01 takes
                            // the churn as given, so it is handed this evened value.
                            churnShore = lerp(churnShore, 0.5, saturate(_WashSurfEven));
                            surfShoreBreak = smoothstep(thr - soft, thr + soft, churnShore);
                            surfCoverShore = smoothstep(thr - soft, thr + soft,
                                                        saturate(churnShore + density * 0.75 * saturate(_WashSurfLift))
                                                        * saturate(surfBreaking * density));
                            // A CREST TOO SMALL TO COVER ITS SHALLOWS LAYS NO SHEET (the winter beach, 12-24: loose grey
                            // lumps lying in calm water). From about a third to a half of the swell's own height only the
                            // churn's highest cells clear the cut above, and the churn stands still, so such a wave drew
                            // as separate solid pieces. A shore too steep to throw a lip has no line in front to carry
                            // them. There a crest under x lays nothing in the water (it still runs up the sand) and one
                            // over y lays its whole sheet. Taken after the cut, so the sheet goes as one, never in pieces.
                            // The size is one value per crest: nothing fades or pops while it runs in. y 0 = bit-exact.
                            // Only past the middle of the plunging range, where that weight is 1 and this is exactly 1: a gentle
                            // shore throws no lip either (it spills), and there the small crests keep their sheet.
                            if (_SurfWeakCrest.y > 0.0 && depth > 0.0 && surfXi > 0.5 * (max(_BreakerAnatomy.z, 0.0) + _BreakerAnatomy.w))
                                surfCoverShore *= lerp(1.0, smoothstep(min(_SurfWeakCrest.x, _SurfWeakCrest.y - 1e-3), _SurfWeakCrest.y, surfCrest),
                                                       surfShore * boreBeat * (1.0 - SurfPlunging01(surfXi)));
                        }
                    }
                }
                // THE SEA'S REACH on the surf: the break solve does not fall to 0 with the fetch alone, so its
                // outputs are scaled by name. Through the reconnect blend they fade in together; at 1 they are
                // untouched (x * 1.0 is exact).
                surfBreaking *= seaReach;
                surfAlive *= seaReach;
                surfCover *= seaReach;
                surfLip *= seaReach;
                surfBarrel *= seaReach;
                surfCoverShore *= seaReach;
                surfRunUpM *= seaReach;
                leftFoamReachM *= seaReach;
                leftFoamReach2M *= seaReach;
                surfFrontSlope *= seaReach;
                // How much of the fringe the physical whitewater has taken over here.
                float surfSupersede = saturate(surfBreaking * surfAlive * saturate(_SurfStrength)
                                               * saturate(_SurfSupersedeFringe));

                // ---- THE DRAWN WET EDGE runs in and out (owner: "i would like the swash in and out of the
                // water along with the tides"). Until now the swash moved ONLY the foam band — the water's
                // own edge never budged, so nothing read as water advancing and retreating. Apply the same
                // swash offset to the drawn edge, HARD-CAPPED at _SwashMaxEdgeShift metres of level.
                //
                // ⚠️ This is the deliberate, bounded SEE != FEEL divergence. It moves the drawn edge only:
                // gameplay never reads this fragment, the iso-depth frame and WaveFieldAnimator are
                // untouched, and the vertex/displaced pass and the fetch march keep the clean _WaterLevel.
                // The cap is well inside the standing "wade ~0.5 m" tolerance, so no ground the player can
                // stand on changes meaning. _SwashEdgeShift = 0 restores the previous edge exactly.
                //
                // IN A LEE the swash runs at the lee's sea state. BeachSwash carries the open sea's calm fade, and
                // behind land the per-train law leaves a far calmer sea, so the drawn edge's swash is rescaled to
                // the fade at the lee's reading (FringeLeeOpen01, FringeLeeReading). The fringe below takes the
                // same factor, so the edge and the foam on it run up and back together. Open water and light wind
                // keep the factor at exactly 1 (the select's else arm): their edge is unchanged to the bit.
                float leeOpen  = FringeLeeOpen01(surfFetchEnv);
                float leeSea   = FringeLeeReading(saturate(_Chop), _WaveFetchFringe.y, leeOpen);
                float leeSwash = leeSea < saturate(_Chop)
                               ? SwashSeaStateGateAt(leeSea) / max(SwashSeaStateGate(), 1e-3) : 1.0;
                float edgeSwash = 0.0;
                if (swashEdgeReach > 0.0 && depth < shoreCosmeticReach)
                {
                    // Scaled by the SAME floored slope the foam band uses, so the drawn edge and the foam on
                    // it travel together and the authored amplitude keeps meaning "metres of contour", then
                    // hard-capped. Without the slope term a steep rock shore and a tidal flat would both get
                    // the full cap of LEVEL, which on the flat is an unbounded horizontal sweep — the very
                    // thing the 2026-07-23 guard exists to forbid.
                    float cap = saturate(_SwashMaxEdgeShift);
                    edgeSwash = clamp(BeachSwash(worldXY, max(depth, 0.0), t)
                                          * swashSlope * saturate(_SwashEdgeShift) * leeSwash,
                                      -cap, cap);
                }
                edgeSwash *= seaReach;   // a cut-off pool's drawn edge holds still (1 = unchanged)
                // The EXACT edge. Everything past the coarse pre-clip above that the swash has not actually
                // run up onto is dry after all.
                // ADR 0040 rev 3: where a bore is alive, the drawn edge rides its RUN-UP — metres of level,
                // already capped at the swash's own ceiling — and drains between crests; elsewhere the
                // cosmetic swash keeps its beat (the fringe-supersede precedent: yield on the bore, not on
                // the gate). _SurfRunUpStrength = 0 (or no surf here) is the previous edge exactly.
                float boreFoamBlend = saturate(surfBreaking * saturate(_SurfStrength) * saturate(_SurfRunUpStrength));
                float boreEdgeShift = clamp(surfRunUpM, -saturate(_SwashMaxEdgeShift), saturate(_SwashMaxEdgeShift));
                // ⚠️ The EDGE's blend is a SHORE quantity, asked ONCE at the wet edge's own reference depth
                // — never at the fragment's. (2026-09-13, the shore-corner hairline: "very fine line effect
                // at corners when the waves pulses in and out".) surfBreaking falls 1 -> 0 across the break
                // band, and on a sheltered shore SolveBreakDepth puts that entire band within CENTIMETRES of
                // the waterline — far narrower than the metres of level the two arms differ by. Weighted with
                // it, this lerp ran a swing of up to 2*_SwashMaxEdgeShift through a ~0.05 m window, so
                // d(depth + edgeSwash)/d(depth) went NEGATIVE and the clip stopped describing one edge: it
                // drew the shallow band the bore arm still held, dropped the middle where the cosmetic arm
                // had taken over and retreated, then drew again past it — a ribbon of water stranded a
                // finger's width off the sheet. Measured on PLATE-shore-corner.png: 405 of 480 columns cut,
                // the stranded piece 5 px (0.047 m) wide standing 33 px (0.309 m) clear of the sheet.
                // Asked at SURF_EDGE_REF_DEPTH the blend is constant along the shore normal, edgeSwash is
                // single-valued in depth, and the drawn surface is ONE PIECE. That is ADR 0040 rev 3's own
                // "yield on the bore, not on the gate" — which weighting by the gate had exactly inverted.
                //
                // On the DRY side this is bit-identical to what shipped, and the predicate below is why:
                // inside the wash's reach the block above already pins surfEvalDepth to this same reference
                // for depth <= 0, and beyond that reach the block never ran, so the blend is forced to 0 and
                // the edge is the cosmetic swash exactly as before. The run-up and the drain between crests
                // are untouched — the change is confined to refusing to cut the wet band out from
                // under them. boreFoamBlend keeps the FRAGMENT gate on purpose — the foam fringe reads
                // it below, and the foam families are not this change's business.
                // Twin: WaterSurface.BoreEdgeBlend / WaterSurface.DrawnEdgeShift, pinned by
                // WaterDrawnEdgeOnePieceTests (CI has no GPU; the law is arithmetic, so it is testable).
                float boreEdgeBlend = (depth > -surfBeachReach)
                    ? saturate(SurfBreaking01(SURF_EDGE_REF_DEPTH, surfFetchEnv)
                               * saturate(_SurfStrength) * saturate(_SurfRunUpStrength))
                    : 0.0;                                  // the surf block's own reach gate (l.4613)
                // THE LEE FADE (the pale wedge's second half): the gate above is asked at a fixed 2 cm, so it
                // opens fully within a few thousandths of the envelope (the break depth crosses 2 cm there);
                // a softened lee was turned straight back into a step, and the run-up's wash and the foam it
                // leaves ended on a hard line. The run-up's share of the edge now grows with the break depth
                // from 2 cm to _BoreLeeFade.y metres, still one shore quantity. 1 where unpublished.
                float boreEdgeLeeFade = BoreEdgeLeeFade01(surfFetchEnv);
                boreEdgeBlend *= boreEdgeLeeFade;
                boreEdgeBlend *= seaReach;                  // no bore runs up a cut-off pool's rim
                float cosmeticEdgeSwash = edgeSwash;
                edgeSwash = lerp(edgeSwash, boreEdgeShift, boreEdgeBlend);
                // The drawn edge stands up by this stretch's lobe, never past the swash's own cap (+0 with the lobes off).
                edgeSwash += min(washLobe.x, max(saturate(_SwashMaxEdgeShift) - edgeSwash, 0.0)) * seaReach;
                // THE FOAM A WAVE LEAVES (owner clip review 2026-11-15): sand the last crest's run-up reached and the
                // edge has drawn back from keeps that crest's foam, which fades in place (below) while the edge drains
                // at the pulse's own pace. Its reach is the drawn edge's law at that crest's peak (a shore quantity,
                // so the left foam is one piece behind the edge). Twin: WaterSurface.LeftFoamDrawn.
                float leftFoamQ = -1.0;
                if (_WashLeftFoamOpacity > 0.001 && _WashLeftFoamSeconds > 0.001 && boreEdgeBlend > 0.0 && leftFoamReachM > 0.0)
                    leftFoamQ = depth + lerp(cosmeticEdgeSwash, clamp(leftFoamReachM, -saturate(_SwashMaxEdgeShift),
                                                                      saturate(_SwashMaxEdgeShift)), boreEdgeBlend);
                // The carry: the crest before's foam, one period older, still draining where its reach got. -1 = off.
                float leftFoamQ2 = -1.0;
                if (_WashLeftFoamCarry > 0.001 && _WashLeftFoamOpacity > 0.001 && _WashLeftFoamSeconds > 0.001
                    && boreEdgeBlend > 0.0 && leftFoamReach2M > 0.0)
                    leftFoamQ2 = depth + lerp(cosmeticEdgeSwash, clamp(leftFoamReach2M, -saturate(_SwashMaxEdgeShift),
                                                                       saturate(_SwashMaxEdgeShift)), boreEdgeBlend);
                // The left foam also covers the first row inside the edge, where the wet film is still under its own cut:
                // bare there, that row ran as a dark ruled line between the foam and the water.
                bool filmBare = _ShoreFoamTones >= 0.5 && _ShoreThinEdge.y > 0.0
                             && smoothstep(0.0, _ShoreThinEdge.y, depth + edgeSwash) < _ShoreWetFilmCut;
                bool leftFoamOnly = (depth + edgeSwash < 0.0 || filmBare) && (leftFoamQ >= 0.0 || leftFoamQ2 >= 0.0);
                // Inside the new run-up, on the sand, the carried foam keeps draining under the new sheet.
                bool leftCarryUnder = !leftFoamOnly && (leftFoamQ2 >= 0.0) && (depth < 0.0);
                // washEdgeQ: how far inside the DRAWN edge this pixel stands, in metres of level (>= 0 = wet).
                float washEdgeQ  = depth + edgeSwash;
                if (!leftFoamOnly) clip(depth + edgeSwash + 1e-4);   // a left-foam pixel has leftFoamQ >= 0
                // THE DRAWN EDGE STOPS THE WORK TOO: the sand between the swash's reach and the edge ends here, on the
                // clip's own test (not indented either, down to the return).
                [branch] if (leftFoamOnly || depth + edgeSwash + 1e-4 >= 0.0)
                {

                // ---- THE RUN-UP WASH (owner clip review 2026-11-15) -------------------------------------
                // On the sand the bore's run-up drew the whitewater as an OPAQUE posterized sheet: its low
                // cover dithered into a 1-px checker (SurfBandValue) and its high cover snapped to solid
                // white, and the fringe, gated on the fragment's own break read, came back as a white
                // sliver stranded past dry-looking water. Here the wash is ONE shore quantity, read off
                // boreEdgeBlend (the edge's own constant-along-the-normal blend), so the sheet, the line
                // and the fringe's hand-back all agree with the drawn edge. The line is a hard per-pixel test
                // on the ground (below), so its edges land on whole pixels with no dither.
                // washPresence: the wash owns this shore outright once the bore's edge blend clears a small
                // ramp, so a beach the bore only partly breaks on (blend ~0.3) gets the whole wash, not a
                // 70 % fringe whose own displacement disagrees with the edge (the notches, the sliver).
                // v4 (the owner's v3 clip review): the bore's break gate ends ABRUPTLY along the shore where
                // a lee begins (the fetch envelope crosses the break solve within a few pixels), and past it
                // the fringe came back as an opaque slab with the cosmetic swash's ragged edge, standing apart
                // from the wash beside it. In a sea that breaks, the beach beside the bore wears the wash's
                // language too (_WashLeeShare), so the shore is one line and one see-through sheet throughout.
                float washSeaBreaksOpen = (_BreakerOuter.w > 0.5 && depth > -surfBeachReach)
                                    ? saturate(_SurfStrength) * saturate(_SurfRunUpStrength) * saturate(_WashLeeShare) : 0.0;
                float washSeaBreaks = washSeaBreaksOpen * seaReach;   // a cut-off pool wears no wash
                float washPresence = max(smoothstep(0.0, max(_WashPresenceRamp, 1e-3), boreEdgeBlend), washSeaBreaks);
                // The shore's LANGUAGE (wash or fringe) is the open sea's, never scaled by the reach: the reach
                // fades the wash's and the fringe's amounts, not which of the two this shore wears. Scaling the
                // choice handed a reconnecting pool's shallows back to the fringe at part strength, a pale band
                // inside the drowned rim for the whole blend. Exactly washPresence wherever the reach is 1.
                float washPresenceSea = max(smoothstep(0.0, max(_WashPresenceRamp, 1e-3), boreEdgeBlend), washSeaBreaksOpen);
                float washOnSand = washPresence * (1.0 - smoothstep(0.0, max(_WashSeawardDepth, 1e-3), depth));
                // THE WASH BAND, as one hard per-pixel test (no ramp): a shore the wash owns, out to _WashSeawardDepth. Read by the
                // floor's gate (_WashFloorPainted) and the depth bands' dither (_DepthDitherWashMute); both 0 = no
                // change anywhere.
                float washBand = step(0.5, washPresence) * step(depth, _WashSeawardDepth);
                // THE LINE IS MEASURED ON THE GROUND, PER PIXEL (v7, the editor look of 11-15): a wet pixel is on
                // the line when the drawn edge lies within _WashLineWidth metres of ground SHOREWARD of it, i.e.
                // the seabed one line-width up the shore normal is above the same drawn level. The run-up is held
                // (a shore quantity), so only the ground decides, and the width is that many metres on a flat
                // or a slope alike. v4-v6 divided washEdgeQ by its SCREEN gradient (ddx/ddy). Those are taken per
                // 2x2 quad, so one quad-wide value decided the line for four pixels: where the edge's quad also
                // held left-foam or drained lanes its gradient read ~0, the line skipped the edge's first wet
                // row and the waterline drew on even rows only after odd columns (the 2-px stair, 97-98 % of
                // columns in the drain frames); the seaward side stepped quad by quad (the 1-px racing rows).
                // No screen derivative is read by the wash any more. Twin: WaterSurface.WashLineDrawn.
                // v8 (the editor look of f07a839, the line shredding at peak): the tap runs up the ground's OWN
                // gradient at this pixel, not the surf's direction at the waterline point metres away, and the run-up
                // it holds is now one shore quantity along the normal (the projection above). The test is then a
                // level band of the drawn edge's own margin, 0 <= depth + edgeSwash < the ground's rise over the
                // width, which borders the drawn edge wherever the ground rises.
                // THE LIP (the wet film's look at PR 1471): with the film the water is clear at the drawn edge,
                // so a line drawn there sat on sand, on a flat a metre or more past the water, smooth and even,
                // a drawn outline. It now sits _ShoreWashLip.x of the film inside the edge, where the film shows
                // (washLipInset), its width follows the one foam sheet's lace (_ShoreWashLip.w), and below it is
                // drawn through the sheet itself. All-zero = the line at the drawn edge, bit-exact.
                // Twins: BreakerMath.WashLipInsetMeters / WashLipDrawn / WashLipWidthMeters.
                float washLine = 0.0;
                float washAcross = 0.0;
                float washLipInset = max(_ShoreThinEdge.y, 0.0) * saturate(_ShoreWashLip.x);
                // In lobes the lip starts where the film first shows (the film's own cut, smoothstep solved for its level), so no
                // bare strip of film is left between the foam on the sand and the lip: that strip was the dark ruled line.
                if (_WashLipLobes.x > 0.0)
                    washLipInset = min(washLipInset, max(_ShoreThinEdge.y, 0.0)
                                                   * (0.5 - sin(asin(1.0 - 2.0 * saturate(_ShoreWetFilmCut)) / 3.0)));
                float washLipLace = 0.5;
                bool washLipSheet = _ShoreWashLip.y > 0.0 || _ShoreWashLip.z > 0.0;
                if (washOnSand > 0.001 && washEdgeQ >= washLipInset - 1e-4 && dot(groundDir, groundDir) > 1e-6)
                {
                    if (washLipSheet || _ShoreWashLip.w > 0.0) washLipLace = FoamSheetShoreLace(worldXY);
                    float washLipWidth = max(_WashLineWidth, 0.0);
                    if (_ShoreWashLip.w > 0.0) washLipWidth *= max(1.0 + _ShoreWashLip.w * (2.0 * washLipLace - 1.0), 0.0);
                    if (_WashLipLobes.x > 0.0) washLipWidth *= washLobe.y;
                    // On the tide alone, like the surf it rides (a pond has no run-up; the depth composes once).
                    float washLandDepth = _WaterLevel - SeabedElevation(worldXY + warp + groundDir * washLipWidth);
                    // Twin: WaterSurface.WashLineAcross01. Keep the inset side of a narrowing stroke.
                    if (_SurfBankTaper.w > 0.0 || _WashHighWater.x > 0.0)
                        washAcross = saturate((washEdgeQ - washLipInset) / max(depth - washLandDepth, 1e-4));
                    if (washLandDepth + edgeSwash < washLipInset)
                        washLine = washOnSand * saturate(_WashLineOpacity);
                }
                // The left foam: the run-up sheet's own metaball language (the evolving churn against a threshold
                // lifted by how fresh it is), held still on the sand, so it thins and breaks into patches as it
                // fades over _WashLeftFoamSeconds since its crest passed. Nothing travels; nothing rewinds.
                // Twin: WaterSurface.LeftFoamFade01.
                // The upper half of the rise from datum to full high wash. Read the sand once
                // at the art cell, shared by the moving contact and the two stationary crests.
                // Twins: HighWashShare01, HighWashChurn01 and HighWashLipAge01.
                float highWash = 0.0;
                float sandPatch = 0.0;
                if (_WashHighWater.x > 0.0 && _WashHighWater.y > 0.0 && boreEdgeBlend > 0.0
                    && (leftFoamOnly || leftCarryUnder || washLine > 0.0))
                {
                    // Use the upper half of the rise from chart datum to the full high-wash level.
                    highWash = smoothstep(0.5 * _WashHighWater.x, _WashHighWater.x, _WaterLevel);
                    if (highWash > 0.0) sandPatch = FoamValueNoise(worldXY / _WashHighWater.y);
                }
                float leftFoamA = 0.0;
                float leftCarryA = 0.0;
                if (leftFoamOnly || leftCarryUnder)
                {
                    if (leftFoamOnly) washLine = 0.0;           // the line belongs to the drawn edge alone
                    float leftChurn = EvolvingField(worldXY, float2(0.0, 0.0), max(_SurfNoiseScale, 1e-3), _SurfEvolveSpeed, t);
                    // The same marbling dial as the shore surf it was left by: 0 = the churn as read, bit-exact.
                    leftChurn = lerp(leftChurn, 0.5, saturate(_WashSurfEven));
                    // Its own churn, frozen at its crest's time (the last crest's, and the carry's one period before),
                    // by _WashLeftFoamForm.x. 0 = the surf's churn above for both, bit-exact.
                    float leftChurnCarry = leftChurn;
                    if (_WashLeftFoamForm.x > 0.001)
                    {
                        float leftShare = saturate(_WashLeftFoamForm.x);
                        float leftCrestT = t - leftFoamAgeS;
                        leftChurnCarry = lerp(leftChurn, LeftFoamCrestChurn(worldXY, leftCrestT - leftFoamPeriodS), leftShare);
                        leftChurn = lerp(leftChurn, LeftFoamCrestChurn(worldXY, leftCrestT), leftShare);
                    }
                    // The crest and its carry drain through their own frozen churn beside a shallow bank.
                    // Sample at the fixed art cell so chop and the live lip cannot move the openings.
                    // Twin: WaterSurface.LeftFoamBankChurn01.
                    if (_SurfBank.x > 0.0 && _SurfBank.w > 0.0)
                    {
                        float cut = ShoreSurfBank01(worldXY, groundDir, surfLook) * saturate(_SurfBank.w);
                        // Water beyond the ridge: retain more of both crests on this narrow strip.
                        // Stay on the fixed bed and use the same drain ladder and ages.
                        if (cut > 0.0 && _SurfBankTaper.y > 0.0 && _SurfBankTaper.z > 0.0)
                        {
                            float backDepth = _WaterLevel - SeabedElevation(worldXY + groundDir * _SurfBankTaper.z);
                            // Reach full recovery at the same half-clear depth where ShoreSurfBank01 starts fading the bank.
                            cut *= 1.0 - saturate(_SurfBankTaper.y) * smoothstep(0.0, 0.5 * max(_SurfBank.y, 1e-3), backDepth);
                        }
                        // Stretch the surviving range back to full scale so the densest tongues stay visible.
                        if (cut > 0.0)
                        {
                            float span = max(1.0 - cut, 1e-3);
                            leftChurn = saturate((leftChurn - cut) / span);
                            leftChurnCarry = saturate((leftChurnCarry - cut) / span);
                        }
                    }
                    // Lose cover towards each crest's own high mark, never relative to the retreating edge.
                    if (highWash > 0.0 && _WashHighWater.z > 0.0)
                    {
                        // Squaring keeps the dense centres while opening the weaker margins.
                        float gap = 1.0 - sandPatch;
                        float loss = highWash * _WashHighWater.z * gap * gap;
                        leftChurn = max(0.0, leftChurn - loss * saturate(-depth / max(leftFoamQ - depth, 1e-4)));
                        leftChurnCarry = max(0.0, leftChurnCarry - loss * saturate(-depth / max(leftFoamQ2 - depth, 1e-4)));
                    }
                    // THE ART GRID's left foam (owner, 2026-11-26: a calm high-water shore drew it as a solid pale
                    // band, rejected; the ground must show through): never the full-white core. The same shape, cut
                    // at the art cell by a hard threshold into flat translucent tones of its own ceiling: the wet
                    // film's one tone (ShoreSheetFlat), or with the drain on the drain's ladder under a top tone that
                    // _WashLeftFoamJoin moves to the sheet's edge tone. No dither, no gradient. 0 tones = smooth.
                    float leftCeil = min(saturate(_WashLeftFoamOpacity), saturate(_WashMaxCover));
                    float leftTopA = lerp(saturate(_ShoreWetFilmTone) * leftCeil, min(saturate(_ShoreFoamEdgeTone), leftCeil),
                                          saturate(_WashLeftFoamJoin));
                    // THE LEFT FOAM ARRIVES too: the new crest's foam is laid where the run-up front has got to, up
                    // the sand at the sheet's sweep, and ages from there; before its front it is not there yet (the
                    // whole reach used to be laid fresh in one frame at the crest). Sweep off = as before, bit for bit.
                    float leftFoamSweptS = leftFoamAgeS - SurfSheetSweepDelay(surfShoreX);
                    // The row inside the edge is the sand's foam too, so it keeps the sand's clock: across the still line the
                    // sweep's delay jumps from 0 to _SurfSheetSweepFromMetres / _SurfSheetSweepMps, and that row stood a whole
                    // tone brighter (or bare) as a ruled line along the beach.
                    if (_WashLipLobes.x > 0.0 && surfShoreX > 0.0) leftFoamSweptS = leftFoamAgeS;
                    if (leftFoamOnly && leftFoamQ >= 0.0 && leftFoamSweptS >= 0.0)
                        leftFoamA = LeftFoamToned(leftFoamSweptS, leftChurn, washPresence, boreEdgeLeeFade, leftCeil, leftTopA);
                    if (leftFoamQ2 >= 0.0)
                        leftCarryA = saturate(_WashLeftFoamCarry)
                                   * LeftFoamToned(leftFoamAgeS + leftFoamPeriodS, leftChurnCarry, washPresence, boreEdgeLeeFade, leftCeil, leftTopA);
                    // The left foam's upper rim is one level contour too: each stretch stands it back by its own bend.
                    // Under the next run-up too, or the hidden part of the rim came back for as long as that lasted.
                    if (_SurfEdgeBend.x > 0.0 && depth < 0.0 && surfShore > 0.0
                        && min(abs(leftFoamQ), abs(leftFoamQ2)) < 0.5 * _SurfEdgeBend.x)
                    {
                        float3 rimFrame = GroundFrame(worldXY, _WashGroundScale);
                        float rimFall = rimFrame.z * ShoreSurfEdgeBendM(worldXY + warp, rimFrame, depth, surfShoreX, surfShore, t);
                        if (leftFoamQ < rimFall) leftFoamA = 0.0;
                        if (leftFoamQ2 < rimFall) leftCarryA = 0.0;
                    }
                    if (leftFoamOnly) { leftFoamA = max(leftFoamA, leftCarryA); leftCarryA = 0.0; }
                }

                float dt = saturate((depth - _ShallowDepth) / max(_DeepDepth - _ShallowDepth, 1e-3));
                float depthBeforeBands = dt;
                // Posterize the depth ramp into N bands for the pixel read (0 bands = smooth).
                // THE ART GRID (owner ruling 2026-11-26): the band edges are dithered on the world-locked Bayer
                // cell (one art pixel) inside _DepthBandDitherWin of each rounding boundary, so a depth step is a
                // broken pixel edge, never a hard contour ring. BandValue01 over N + 1 levels is the same
                // rounding as floor(dt * N + 0.5) / N outside the window; _DepthBandDitherWin 0 is that rounding.
                // Inside the run-up wash _DepthDitherWashMute takes its share of the window off (twin:
                // WhitecapSalienceMath.WashDitherWindow); 0 = the window as before, bit for bit.
                float depthDitherWin = (_DepthDitherWashMute > 0.001)
                                     ? _DepthBandDitherWin * (1.0 - saturate(_DepthDitherWashMute) * washBand)
                                     : _DepthBandDitherWin;
                if (_DepthBands >= 1.0)
                    dt = (depthDitherWin > 0.0)
                       ? BandValue01(dt, _DepthBands + 1.0, depthDitherWin, BayerWorld(worldXY))
                       : floor(dt * _DepthBands + 0.5) / _DepthBands;
            #if defined(_USE_DEPTHRAMP)
                // Owner hand-paints the exact shallow->deep colours in a 1D ramp (shallow at u=0). When
                // assigned this REPLACES the _ShallowColor/_DeepColor lerp; alpha comes from the ramp too.
                // v=0.5 stays mid-texel on a 1px-tall ramp (Repeat wrap; clamp-equivalent for the single row).
                half4 col = SAMPLE_TEXTURE2D_LOD(_DepthRamp, sampler_DepthRamp, float2(dt, 0.5), 0);
            #else
                half4 col = lerp(_ShallowColor, _DeepColor, dt);
            #endif
                // THE WET FILM: the water thins from full to clear over the last _ShoreThinEdge.y metres of level
                // inside the drawn edge, so it ends on the sand as a film, not a hard cut. Foam keeps its own
                // cover. 0 (unpublished) = the hard cut. Twin: BreakerMath.EdgeWetFilm01.
                if (_ShoreThinEdge.y > 0.0)
                {
                    float wetFilm = smoothstep(0.0, _ShoreThinEdge.y, washEdgeQ);
                    // THE ART GRID's film (owner, 2026-11-26: the film must stay see-through): never the foam's
                    // full-white core. Inside the film it is ONE flat translucent tone, _ShoreWetFilmTone, cut at its
                    // outer edge by a hard threshold (_ShoreWetFilmCut) on the art cell; past the film the water is
                    // whole as before. No dither, no gradient. _ShoreFoamTones 0 = the smooth film.
                    if (_ShoreFoamTones >= 0.5)
                        wetFilm = ShoreWetFilmFlat(wetFilm);
                    col.a *= wetFilm;
                }

                // ---- DEEP BLUE enrichment (owner mandate: "deep blues"; col.rgb ONLY) -------------------------
                // Pull the settled BASE colour toward a rich navy as the water deepens. The shipped material
                // reads its base from the owner's HAND-PAINTED _DepthRamp (its deep end is a muted slate-teal);
                // this deepens that read WITHOUT repainting his art. Keyed to the READ-ONLY deep fraction dt
                // and applied BEFORE every additive layer — the #182 swell-read, the swell bands, spec and
                // foam all ride on top at FULL amplitude (nothing is washed out) — and BEFORE the palette
                // guard-rail (ADR 0015), which stays the final colour owner and bounds this like every other
                // layer. Pre-grade WATER colour (not light content), so it dims with the night overlay like
                // the rest of the sea. smoothstep from _DeepBlueStart leaves the shallows and the mid ramp
                // untouched. col.rgb ONLY — never depth/clip()/dt/_WaterLevel/the height read/the sim
                // (P1 integrity, CLAUDE.md rule 5). _DeepBlueStrength = 0 is an EXACT passthrough.
                if (_DeepBlueStrength > 0.001)
                {
                    // onset capped below 1 so the smoothstep interval can never degenerate (edge0 == edge1
                    // is NaN territory on some GPUs); at the cap the pull applies only at the very deepest dt.
                    float deepT = smoothstep(min(saturate(_DeepBlueStart), 0.99), 1.0, dt);
                    col.rgb = lerp(col.rgb, _DeepBlueColor.rgb, deepT * saturate(_DeepBlueStrength));
                }

                // Only mixed Bayer cells in tidal water need the bank probes. Cut-off pools keep
                // their own setting. The adjacent colour changes RGB only, preserving alpha and dt.
                float2 neighbour = DepthBandNeighbour(depthBeforeBands, dt, _DepthBands, depthDitherWin,
                                                       seaReach, _PondDepthSoftening, _CreekDepthSoftening);
                [branch]
                if (neighbour.y > 0.0 && seaReach > 0.0)
                {
                    // Average the adjacent tones across exposed water too. This preserves
                    // the 4x4 tile mean without the isolated last Bayer dot in each tile.
                    if (!CreekBanks(worldXY)) neighbour.y *= saturate(_SurfaceBreak.x) / max(_CreekDepthSoftening, 1e-4);
                }
                // In the painted wash the first ramp stop has no dither. As the
                // sand fades, bring in the darker side of that step early, or a
                // second straight line shows through the attenuated floor.
                float floodFade = 0.0;
                [branch] if (_WashSandFade.y > 0.0 && washBand * _WashFloorPainted >= 0.5
                    && depth > 0.0 && _WashHighWater.x > 0.0 && _WaterLevel > 0.5 * _WashHighWater.x)
                {
                    float flood = smoothstep(0.5 * _WashHighWater.x, _WashHighWater.x, _WaterLevel);
                    float patch = FoamValueNoise(Pixelize(worldXY) / max(_WashSandFade.z, 1e-3));
                    float onset = clamp(_WashSandFade.x + (patch - 0.5) * _WashSandFade.w, 0.0, 0.99);
                    floodFade = smoothstep(onset, 1.0, depth / max(_WashSeawardDepth, 1e-3))
                              * flood * saturate(_WashSandFade.y);
                    if (_DepthBands >= 1.0 && depthDitherWin <= 0.0 && dt == 0.0)
                        neighbour = float2(1.0 / _DepthBands, flood * smoothstep(onset, 1.0, depthBeforeBands * _DepthBands * 2.0));
                }
                [branch]
                if (neighbour.y > 0.0)
                {
            #if defined(_USE_DEPTHRAMP)
                    half3 other = SAMPLE_TEXTURE2D_LOD(_DepthRamp, sampler_DepthRamp, float2(neighbour.x, 0.5), 0).rgb;
            #else
                    half3 other = lerp(_ShallowColor.rgb, _DeepColor.rgb, neighbour.x);
            #endif
                    if (_DeepBlueStrength > 0.001)
                    {
                        float otherDeep = smoothstep(min(saturate(_DeepBlueStart), 0.99), 1.0, neighbour.x);
                        other = lerp(other, _DeepBlueColor.rgb, otherDeep * saturate(_DeepBlueStrength));
                    }
                    if (depthDitherWin <= 0.0) other = min(other, col.rgb);
                    col.rgb = lerp(col.rgb, other, neighbour.y);
                }

                // ---- THE WATER TYPE (ADR 0027 #7, gains 2; twin: WaterType) --------------------------------
                // The region's water at this pixel. Its sigma joins the mood's inside AbsorptionSigma(), set
                // here ahead of the seabed, the glow and the caustic so all see one water; its stain and silt tint the
                // body itself, an in-scatter toward the type's colour that thickens with the column. Here,
                // before every additive layer and the seabed composite (which then sees the bottom through
                // this tinted column), and under the palette grade, which bounds it like every layer. Read on
                // the world PPU grid (Pixelize), so a plume's rim is a pixel edge that stays put. A region with
                // no type reads zeros: sigma + 0 and a skipped tint, today's sea bit for bit. col.rgb ONLY —
                // never depth/clip()/_WaterLevel/the height read (P1 integrity, CLAUDE.md rule 5).
                float4 typeSigma;
                float4 typeBody;
                WaterTypeAt(Pixelize(worldXY), typeSigma, typeBody);
                hhWaterTypeSigma = max(typeSigma.rgb, 0.0);
                if (typeBody.a > 0.0)
                    col.rgb = lerp(col.rgb, typeBody.rgb / typeBody.a,
                                   WaterBodyWeight(typeSigma.a, typeBody.a, depth));

                // ---- THE SHARED WAVE FIELD's sample (W4-4b moved it up from the rolling swell below, which
                // describes it): one per pixel, taken ahead of the seabed composite so the floor in the
                // shallows bends its view by the same surface the swell draws. A pure function of the pixel
                // and the published trains, the same call on the same inputs as it was below, so the move
                // moves no pixel.
                #define WAVE_LEGACY_SCALE_REF 0.025
                float waveHeight;
                float2 waveSlope;
                float waveCrest;
                float wavePrimCos;
                float waveFreqScale = max(_OceanSwellScale, 1e-4) / WAVE_LEGACY_SCALE_REF;
                // Where the bore has replaced the swell (swellKeep 0) the three reads below are multiplied by 0,
                // and wavePrimCos feeds only the caps, which need dt > 0: there the sample is not taken.
                float swellKeep = SwellShoreKeep(surfBreaking, depth);
                WaveFieldStill(waveHeight, waveSlope, waveCrest, wavePrimCos);
                [branch] if (swellKeep > 0.0 || dt > 0.0)
                WaveFieldSample(Pixelize(worldXY), waveFreqScale, waveFetchFactors,
                                waveHeight, waveSlope, waveCrest, wavePrimCos);
                // THE SURF ZONE SHOWS THE BORE, NOT THE SWELL (owner clip review 2026-11-15: "All pulsing should
                // be with the waves and move perpendicular to the shoreline"). The swell trains keep their
                // offshore heading, so their crests cross a beach obliquely and their light slid ALONG the wash
                // at c / sin(angle) - measured 8-12 m/s on the St Peters clip. Shoreward of the break line
                // that swell has broken and the bore (refracted, shore-normal) is what is there, so its light
                // yields by the break gate, itself a function of depth and so constant along the shore.
                // col.rgb ONLY: the hull's sample (WaveMath, the vertex stage) is untouched (rule 5).
                waveHeight *= swellKeep;
                waveSlope *= swellKeep;
                waveCrest *= swellKeep;

                float3 pondColumn = 0.0;
            #if defined(_USE_SEABEDTEX)
                // ---- SEABED ABSORPTION (col.rgb ONLY; ADR 0027 #7 — SUPERSEDES the Arc C see-through) --------
                // The bottom is composited HERE by the shader itself, so col.a stays OPAQUE and the alpha-blend
                // dependency §17.1 relied on is gone. That is what dissolves §17.3's caustic/see-through
                // cancellation BY CONSTRUCTION: the caustic add below is no longer faded by a lowered alpha.
                //
                // _SeabedTex is baked over the SAME world rect as _HeightTex (ADR 0014's _HeightWorldMin /
                // _HeightWorldSize), so the bottom is registered to the elevation that decides how deep it is
                // and NO new uniform is needed. Its ALPHA is COVERAGE, not opacity: where the owner's terrain
                // painted no ground tile (the Deep / Channel types deliberately CLEAR theirs) coverage is 0 and
                // nothing is composited — open water with no baked bed is unchanged by construction.
                //
                // The sample coordinate is snapped on the WORLD PPU grid (Pixelize — the crawl law, §3), so a
                // bottom cell belongs to a place on the seabed and stays there while the camera pans; the
                // texture itself is imported Point + Clamp so nothing smears between cells.
                //
                // Applied AFTER the depth block settles the base colour (the _USE_DEPTHRAMP sample OR the
                // _ShallowColor/_DeepColor lerp) and after the deep-blue enrichment, and BEFORE every additive
                // layer — so swell tint, fbm, spec, caustics and foam all ride ON TOP of the composited bottom,
                // which is where they physically belong. depth/depthC are READ-ONLY (the sim waterline is
                // untouched — never depth/clip/_WaterLevel/the height read; P1 integrity, CLAUDE.md rule 5).
                // sigma = 0 (_Turbidity 0 and no water type) skips the whole block — the EXACT passthrough (and
                // the toggle above compiles it out entirely on the shipped material).
                float3 absSigma = AbsorptionSigma();
            #if defined(HH_SHALLOWS_FLOOR)
                // The floor's screen gradients (W4-4b), the terrain's own dwx/dwy: taken HERE, outside every
                // branch, because the floor reads the ground's kit inside its own with explicit gradients.
                // The art grid: the UNSNAPPED fragment's gradients (taken once at the top of frag), never the
                // snapped worldXY's, which are 0 inside an art cell and a whole cell across its edge.
                float2 floorDx = hhWorldDx;
                float2 floorDy = hhWorldDy;
            #endif
                if (dot(absSigma, float3(1.0, 1.0, 1.0)) > ABSORPTION_EPS)
                {
                    // depthC = the cosmetic organic-fringe depth (== depth when _ShoreNoise = 0), so the bottom
                    // fades WITH the visible shore instead of following the clean iso-contour.
                    float2 bedP  = Pixelize(worldXY);
                    float2 bedUV = (bedP - _HeightWorldMin.xy)
                                 / max(abs(_HeightWorldSize.xy), float2(1e-3, 1e-3));
                    // Off-rect reads would smear the Clamp edge texel across the whole sea — zero the coverage
                    // instead, so a region larger than its bake simply has no bottom outside it.
                    float bedIn = (bedUV.x >= 0.0 && bedUV.x <= 1.0 &&
                                   bedUV.y >= 0.0 && bedUV.y <= 1.0) ? 1.0 : 0.0;
                    float3 columnColour = col.rgb;
                    half4 bed = SAMPLE_TEXTURE2D_LOD(_SeabedTex, sampler_SeabedTex, bedUV, 0);

                    float3 bedT = AbsorptionTransmission(absSigma, max(depthC, 0.0));
                    bedT = AbsorptionBand(bedT, _AbsorptionBands);
            #if defined(HH_SHALLOWS_FLOOR)
                    // W4-4b: the floor in the shallows (ShallowsFloorBed, after the seabed readers). Off, outside
                    // the bake's rect, or where the column passes nothing (every channel's banded transmission
                    // 0, so the lerp below weighs the bed 0), the bed stays the bake's, bit for bit. On, the bed
                    // is the ground, through the SAME column below: absorbed per channel by the mood's own
                    // depths, then lit by the caustics and graded like the painted bed it replaces.
                    // Inside the run-up wash under _WashFloorPainted the bed stays the painted bake (one flat tone of
                    // the wet sand; twin: ShallowsFloorMath.ReadsFloor). 0 = the floor's gate as before, bit for bit.
                    [branch]
                    if (_ShallowsFloor > 0.5 && _DetailLoaded > 0.5 && bedIn > 0.0
                        && max(bedT.r, max(bedT.g, bedT.b)) > 0.0 && washBand * _WashFloorPainted < 0.5)
                        bed = ShallowsFloorBed(bed, worldXY, waveSlope, max(depthC, 0.0), elevation + depth,
                                               floorDx, floorDy);
                    // W4-4c: the props under the water (ShallowsPropsBed), over the floor, through the SAME
                    // column below. Lowered (the switch off, nothing under, a camera without the pass), off
                    // the rect or where the column passes nothing, the bed is the floor's, bit for bit.
                    [branch]
                    if (_HHUnderWaterLive > 0.5 && bedIn > 0.0 && max(bedT.r, max(bedT.g, bedT.b)) > 0.0)
                    {
                        float propCover;
                        bed = ShallowsPropsBed(bed, worldXY, waveSlope, max(depthC, 0.0), propCover);
                        // The weed's clarity, the column's one named exception (UnderWaterPropTransmission).
                        bedT = UnderWaterPropTransmission(bedT, propCover);
                    }
            #endif
                    // The bed's weight: per channel as before, or one banded value under _FloorFadeOneTone.
                    col.rgb = lerp(col.rgb, bed.rgb, FloorFadeWeight(bedT) * saturate(bed.a) * bedIn);
                    // Fade the excess light transmitted through the flooded wash.
                    // Leave the floor and submerged props in their common column
                    // and keep all darker details, including rock and weed.
                    col.rgb = lerp(col.rgb, min(col.rgb, columnColour), floodFade);
                    // Save the transmitted colour before any direct light, reflection or foam.
                    pondColumn = col.rgb;
                }
            #endif

                // Tint the base by the surface so the swell is visible even in flat light.
                col.rgb += swell * _SurfaceTint * 0.15;

                // ---- FBM low-frequency variance (organic patches; col.rgb ONLY — never touches depth) --------
                // One big-scale, slowly-drifting fractal field, reused below to gate the specular. It softly
                // tints the base so the sea breaks into broad slow patches instead of an even sheet — purely
                // cosmetic (col.rgb), so it cannot move the waterline/clip/deep-tint (P1 integrity, rule 5).
                float2 fbmDrift = float2(t * _FbmDriftSpeed, -t * _FbmDriftSpeed * 0.8);
                float fbm = Fbm((worldXY + fbmDrift) * _FbmScale);   // 0..1 (FBM_OCTAVES octaves)
                if (_FbmStrength > 0.001)
                {
                    // signed around the patch midpoint so some areas lift toward the tint, others sit back.
                    float fbmSigned = (fbm - 0.5) * 2.0;               // -1..1
                    col.rgb = lerp(col.rgb, _FbmTint.rgb, saturate(fbmSigned) * _FbmStrength);
                    col.rgb += fbmSigned * _FbmStrength * 0.06;        // gentle brightness wobble
                }

                // ---- ROLLING OCEAN SWELL (the cohesion keystone; col.rgb brightness ONLY) ---------------------
                // ONE big, long-wavelength swell field rolling slowly across the WHOLE surface. It lightens the
                // crests and darkens the troughs so broad light/dark BANDS read as one connected body, with the
                // small variance (above) riding on top. Computed once here and REUSED below to ride the
                // whitecaps on the crests and bias the specular. col.rgb-only — it never touches depth/clip/the
                // deep tint/the caustic gate/_WaterLevel, so the cohesion cannot move the gameplay waterline
                // (P1 integrity, CLAUDE.md rule 5). Direction comes from the (wandering) wind, so the bands
                // reorient as the weather shifts.
                // ---- THE SHARED WAVE FIELD (ADR 0018 B1) — the PRIMARY swell source when trains are live ------
                // WaveFieldBridge publishes the eased, phase-continuous trains (count >= 1) whenever the sim
                // runs; count 0 (edit mode / bare art scene / cycle off) keeps the LEGACY SwellField path
                // below byte-for-byte, so the pre-B1 look is always reachable (ADR 0018 §(6): replace over a
                // transition, the tuned look survives). The owner's tuned _OceanSwell* values MAP onto the
                // field instead of resetting:
                //   _OceanSwellStrength  -> the brightness amplitude (identical role and scale to legacy);
                //   _OceanSwellSharpness -> the crest-shaping exponent on the 0..1 crest signal (its exact
                //                           legacy role — it shaped SwellField's crest the same way);
                //   _OceanSwellScale     -> a VISUAL wavelength scale, normalized to the property's shipped
                //                           default 0.025 so that default renders the field's TRUE
                //                           wavelengths (= what the hull rocks on); bigger = shorter waves,
                //                           the knob's legacy sense (SMALL = long wavelength).
                // NOT carried over (out of Arc B scope, ADR §(5): shore breakers are a later arc): the
                // legacy path's shoreward crest-bias — the trains run downwind everywhere. The foam DRIFT
                // shoreward bias below is untouched. All of it col.rgb-only dressing (P1, rule 5).
                // (W4-4b: the field's one sample per pixel, waveHeight / waveSlope / waveCrest / wavePrimCos,
                // is taken above the seabed composite, whose floor bends its view by the slope.)
                bool trainsLive = _WaveFieldParams.x >= 0.5;

                float swellCrest;   // the 0..1 crest driver every downstream layer reads (spec bias,
                                    // whitecap crest gate, sky reflection lit faces)
                float swellSigned;  // the -1..1 brightness modulation (crests lighter, troughs darker)
                float swellReadSigned; // the -1..1 BROAD, glass-gated crest signal for the legibility band
                if (trainsLive)
                {
                    float waveTotalAmp = max(_WaveFieldParams.z, 1e-5);
                    float waveHN = saturate(waveHeight / waveTotalAmp);          // the 0..1 crest signal
                    swellCrest = pow(max(waveHN, 1e-6), max(_OceanSwellSharpness, 0.05));
                    // Brightness reads the SHARPENED crest (not raw height): a narrow bright ridge over a
                    // broad dark trough = the defined-crest look, instead of 4 summed trains smearing into a
                    // wide soft "white cloud". swellCrest is the already-sharpened 0..1 crest from the line
                    // above; remap 0..1 -> -1..1 so troughs still darken. This local feeds ONLY the
                    // brightness add below (no other consumer reads swellSigned — verified).
                    //   GLASS IS SACRED (ADR 0018 §(1)): on a truly flat field the remap would floor at -1
                    //   (waveHN 0 => swellCrest ~0 => -1) and paint a uniform dim wash on the mirror. Gate by
                    //   the field's UN-CLAMPED total amplitude (_WaveFieldParams.z, metres; 0 = dead glass)
                    //   so the band eases to 0 as the sea eases to glass. ~0.025 m of swell fully engages it;
                    //   any real sea reads the full defined-crest look. One madd + saturate, no new uniform.
                    float swellLive = saturate(_WaveFieldParams.z * 40.0);
                    swellSigned = (swellCrest * 2.0 - 1.0) * swellLive;
                    // The LEGIBILITY band reads the BROAD normalized crest (waveHN, pre-sharpen) not the
                    // pinched swellCrest, so the swell reads as the water RISING/FALLING (a wide moving
                    // band) rather than a thin spike — much easier to time a heave against. Same glass gate.
                    swellReadSigned = (waveHN * 2.0 - 1.0) * swellLive;
                }
                else
                {
                    // LEGACY noise swell — the cycle-off fallback, unchanged.
                    swellCrest = SwellField(worldXY, depth, t);   // 0..1 (rolls IN near shore)
                    swellSigned = (swellCrest - 0.5) * 2.0;       // -1..1
                    swellReadSigned = swellSigned;                // legacy path has no separate broad signal
                }
                if (_OceanSwellStrength > 0.001)
                {
                    // 0.30 (was 0.25): a pinched crest covers less area than the old wide band, so a touch
                    // more gain restores the punch without a black sea (max swing = +/-0.30*_OceanSwellStrength;
                    // at the 0.16 default that is +/-0.048 — a defined ridge, not an over-dark trough).
                    col.rgb += swellSigned * _OceanSwellStrength * 0.30;
                }

                // ---- MODELLED-SWELL CALM GATE (owner playtest 2026-07-08: "i still do see them at calm") ----
                // Shared by the SWELL READ band and the SWELL FACE SHADING below — they are one modelled
                // swell, so one gate. The wave field's amplitude gate (swellLive) engages by ~0.025 m, so a
                // small-but-real calm-day swell still earned the full amplified read; this smoothstep RISE
                // over _Chop (== SeaState01 — the drift-line window's axis) melts both terms away toward
                // glass. MONOTONE, not the drift-line bell: the read must survive a heavy sea (the haul is
                // timed against the swell exactly when the sea is up). The property-block comment carries the
                // canon band mapping for the defaults. Scales two existing pre-grade adds only (col.rgb;
                // rule 5). Both-props-0 disables the gate (hi clamps to lo + 1e-3 => 1 on any non-glass sea).
                float srLo = saturate(_SwellReadSeaStateLo);
                float srHi = max(_SwellReadSeaStateHi, srLo + 1e-3);
                float swellReadGate = smoothstep(srLo, srHi, _Chop);
                if (_WaveSwell.x > 0.0)
                    swellReadGate = max(swellReadGate, saturate((_WaveTrain6.w + _WaveTrain7.w)
                        * waveFetchFactors.high.z / max(_WaveFieldParams.z, 1e-6)));

                // ---- SWELL READ (legibility): make the passing swell VISIBLE so the player can time the
                // heave. Amplifies the crest->trough VALUE contrast of the SAME shared wave field the hull
                // rocks on and the haul times against (swellReadSigned = the broad, glass-gated crest signal),
                // so the swell reads as a raised, MOVING band of light over dark that lifts and passes under
                // the boat — SEE == FEEL (P1). Independent of _OceanSwellStrength (reads even where the stock
                // swell is dialed down). col.rgb ONLY — never depth/clip/the deep tint/_WaterLevel/the sim
                // wave field (P1 integrity, CLAUDE.md rule 5). _SwellReadStrength = 0 is an EXACT passthrough.
                if (_SwellReadStrength > 0.001 && swellReadGate > 0.001)
                {
                    float readBand = swellReadSigned;                 // -1..1, already travels with the real crest
                    // Optional pixel-art posterize: quantize the moving band into N discrete VALUE steps so
                    // it reads as a crisp marching contour (0 = smooth). Done in 0..1 space like _DepthBands.
                    if (_SwellReadBands >= 1.0)
                    {
                        float b01 = readBand * 0.5 + 0.5;
                        b01 = floor(b01 * _SwellReadBands + 0.5) / _SwellReadBands;
                        readBand = b01 * 2.0 - 1.0;
                    }
                    // 0.25 scale: at the 0.2 default the smooth, full-gate swing is +/-0.05 (owner d20,
                    // 2026-10-07); the palette guard-rail's value floor/ceiling bounds the
                    // extremes so troughs never go muddy nor crests blow out. A dedicated add (not a bump to
                    // _OceanSwellStrength) so the owner has ONE clear "how readable is the swell" knob.
                    // The calm gate scales the FINISHED layer (after the posterize), so on a falling sea the
                    // whole contour fades as one — the quantized steps never re-shuffle mid-melt.
                    // The owner prices only off/on. No intermediate blend, new wave sample or light floor.
                    if (_SwellReadRelative >= 0.5)
                        col.rgb = HHDaylightSwellReadRelative(col.rgb, readBand, _SwellReadStrength, swellReadGate);
                    else
                        col.rgb += readBand * _SwellReadStrength * swellReadGate * 0.25;
                }

                // ---- SWELL FACE SHADING (owner mandate: "better looking waves"; col.rgb ONLY) -----------------
                // The shared wave field's ANALYTIC slope (waveSlope — computed by WaveFieldSample above and
                // previously unused in the composite) tilts each swell face toward or away from the ONE implied
                // sun (_SunDir, falling back to the material's _LightDir — the ADR 0006 single-light discipline,
                // the exact fallback the specular layer uses below). The surface normal's ground component is
                // MINUS the height gradient, so a face is LIT where -slope·light is positive (its downhill side
                // looks at the sun) and SHADED behind the crest. Where the #182 swell-read band is SYMMETRIC
                // (crest bright / trough dark), this is ANTISYMMETRIC (lit face vs shaded back) — the two
                // COMPOSE into a modelled, directional wave instead of doubling one band into glare. Self-
                // gating: dead glass publishes zero amplitude => zero slope => zero term (the §11 mirror is
                // untouched), and the legacy no-trains path leaves waveSlope at 0 (the pre-B1 look is unchanged
                // there). col.rgb ONLY — never depth/clip()/the deep tint/_WaterLevel/the sim wave field
                // (P1 integrity, CLAUDE.md rule 5). _SwellFaceShade = 0 is an EXACT passthrough. Shares the
                // calm gate with the read band above — one modelled swell melts away as one on a glassy calm.
                // ONE signed facing, shared by BOTH face terms below (the VALUE shading and the row-11
                // sun-side COLOUR). Hoisted out of the shading block so neither dial can switch the other
                // off and so the sea can never grow a second normal: there is one field slope and this is
                // the only place it is turned into a facing. With _SwellFaceShade up this is the identical
                // expression, in the identical order, that shipped before — the shading is bit-unchanged.
                float faceSigned = 0.0;
                if ((_SwellFaceShade > 0.001 || _SunSideStrength > 0.001 || _CrestGlowStrength > 0.001)
                    && swellReadGate > 0.001)
                {
                    float2 shadeSunXY = dot(_SunDir.xy, _SunDir.xy) > 1e-6 ? _SunDir.xy : _LightDir.xy;
                    float2 shadeLd = normalize(shadeSunXY + float2(1e-4, 0));
                    // x2 normalizes the field's small physical slopes (amp x k, ~0.1..0.8 in a real sea,
                    // already carrying the _OceanSwellScale visual-frequency factor) to a legible -1..1
                    // signal; the clamp bounds a heavy sea.
                    // + the bore front's own face (ADR 0040 rev 3; zero unless _SurfFrontSlope is up).
                    faceSigned = clamp(-dot(waveSlope + surfFrontSlope, shadeLd) * 2.0, -1.0, 1.0);
                }
                if (_SwellFaceShade > 0.001 && swellReadGate > 0.001)
                {
                    // 0.15 is the add ceiling (the swell-read idiom): at the 0.22 default the swing is
                    // +/-0.033 — shading, not glare — and the §13 palette rail bounds the extremes like
                    // every other layer.
                    // FACES THAT READ FROM MODERATE UP (_FaceRead): the same facing, its swing raised by x at a
                    // full sea, eased in from roughness y to z, so calm and a light breeze keep today's shading
                    // and a building sea's 8-30 m waves carry light and dark across their moving faces. Share 0
                    // skips it, bit-exact. Twin: WaveFaceReadMath.Gain.
                    float faceGain = 1.0;
                    [branch] if (_FaceRead.x > 0.0)
                        faceGain = 1.0 + _FaceRead.x * smoothstep(_FaceRead.y, max(_FaceRead.z, _FaceRead.y + 1e-3),
                                                                   saturate(_Roughness));
                    col.rgb += faceSigned * saturate(_SwellFaceShade) * swellReadGate * 0.15 * faceGain;
                    // ORDINARY WEATHER (_FaceReadLow; twin: WaveFaceReadMath.LowAdd): a breeze's and a moderate sea's
                    // slopes are small, so their facing stays near 0 and a gain on it does nothing: the faces read
                    // flat, a low sun flattest. Here the facing is sharpened by x (clamped to the same -1..1) and
                    // added at the same ceiling, eased in from roughness y to z and lifted by w while the sun is
                    // low but up (SunGlitterGate). Calm stays below y. Share 0 skips it, bit-exact.
                    // _FaceReadLift.x raises that ceiling (1 = the face shade's own); y keeps the low sun's
                    // share of it in check (the sun lift is multiplied by y), so golden hour is not lifted twice.
                    [branch] if (_FaceReadLow.x > 0.0)
                        col.rgb += clamp(faceSigned * _FaceReadLow.x, -1.0, 1.0) * saturate(_SwellFaceShade) * 0.15
                                 * max(_FaceReadLift.x, 1.0)
                                 * WaveFaceLowRamp(saturate(_Roughness), _FaceReadLow, _FaceRead.z,
                                                   SunGlitterGate(_SunElevation) * saturate(_FaceReadLift.y));
                }

                // ---- THE LIGHT ON THE MOUND AT HER LEADING END (col.rgb ONLY) ----------------------------
                // The same facing as the swell's above, on the mound's own slope and with the same 0.15 add
                // ceiling, but NOT behind the calm gate: she pushes water up on a glassy sea too. Fades at
                // the shore with the lift it lights. Skipped whole while the mound's dial is 0 (as shipped).
                if (_WakeBowLiftMetres > 0.0 && _WakeBowShade > 0.0)
                {
                    float2 moundSlope = WakeBowSlope(Pixelize(worldXY));
                    if (moundSlope.x != 0.0 || moundSlope.y != 0.0)
                    {
                        float2 moundSunXY = dot(_SunDir.xy, _SunDir.xy) > 1e-6 ? _SunDir.xy : _LightDir.xy;
                        float2 moundLd = normalize(moundSunXY + float2(1e-4, 0));
                        col.rgb += clamp(-dot(moundSlope, moundLd) * _WakeBowShade, -1.0, 1.0)
                                   * ShoreFade01(depth, _ShoreFadeBand) * 0.15;
                    }
                }

                // ---- REAL WAVES FROM HULLS: light, crests, a little foam (col.rgb ONLY) -------------------
                // The rings hulls lay (HullWaveBridge). Their faces take the light on the mound's facing,
                // crests brighten and troughs darken by their height, all as a soft share of the water's
                // own colour. A tall enough crest breaks: its foam is handed to the shared foam mat below
                // (hullCrestFoam, into WakeFoamCoverage), never drawn here as a white of its own. Fades at
                // the shore with the lift. Skipped whole while hull waves are off or none are on the water.
                float hullCrestFoam = 0.0;
                float hullWaveLowLight = 0.0;   // the low-light share laid after the grade (0 at noon)
                if (_HHHullWaveParams.w > 0.5 && _HHHullWaveParams.x > 0.5)
                {
                    float hullWaveH;
                    float2 hullWaveSlope;
                    float hullWaveVFrac;
                    HullWaveSampleV(Pixelize(worldXY), hullWaveH, hullWaveSlope, hullWaveVFrac);
                    float hullWaveShore = ShoreFade01(depth, _ShoreFadeBand);
                    if (hullWaveShore > 0.0 && (hullWaveH != 0.0 || hullWaveSlope.x != 0.0 || hullWaveSlope.y != 0.0))
                    {
                        float2 hwSunXY = dot(_SunDir.xy, _SunDir.xy) > 1e-6 ? _SunDir.xy : _LightDir.xy;
                        float2 hwLd = normalize(hwSunXY + float2(1e-4, 0));
                        // A share of the water's own colour, brought SOFTLY under the ceiling (never
                        // clipped): a trough is a gentle darkening of this sea, a crest a gentle lift.
                        // Twin: HullWaveMath.SoftShade.
                        float hwRaw = -dot(hullWaveSlope, hwLd) * _HHHullWaveShade.x
                                    + max(hullWaveH, 0.0) * _HHHullWaveShade.y
                                    - max(-hullWaveH, 0.0) * _HHHullWaveShade.z;
                        float hwShade = hwRaw * _HHHullWaveLook.x / (_HHHullWaveLook.x + abs(hwRaw) + 1e-5);
                        // A trough is held to a share of the ceiling, so a dark sea never goes near black.
                        hwShade *= hwShade < 0.0 ? _HHHullWaveFoam.z : 1.0;
                        col.rgb *= 1.0 + hwShade * hullWaveShore;
                        // LOW LIGHT (the owner's dusk look of 11-19: the rowed V "invisible at dusk"): at dusk
                        // the palette grade's day/night value floor lifts the whole dark sea to one level, and
                        // the shade above, a share of a colour below that floor, is flattened with it. The
                        // same shade, scaled by how far the sun's colour has dimmed, is laid again AFTER the
                        // grade (hullWaveLowLight, below), where nothing flattens it. Noon is untouched; off
                        // while no day/night cycle runs (tint all zero). Twin: HullWaveMath.LowLightGain.
                        float hwTintLum = dot(_DayNightTint.rgb, float3(0.299, 0.587, 0.114));
                        float hwDim = (_DayNightTint.r + _DayNightTint.g + _DayNightTint.b) > 0.01
                            ? saturate((_HHHullWaveLowLight.y - hwTintLum)
                                       / max(_HHHullWaveLowLight.y - _HHHullWaveLowLight.z, 1e-3))
                            : 0.0;
                        // A motored hull's V takes its own lift (owner 11-22: hard stripes at sunset), blended
                        // by the V's share of the wave here; rowed rings alone (vFrac 0) keep .x exactly.
                        float hwLowGain = lerp(max(_HHHullWaveLowLight.x, 0.0), max(_HHHullWaveLowLight.w, 0.0),
                                               hullWaveVFrac);
                        hullWaveLowLight = hwShade * hullWaveShore * hwLowGain * hwDim;
                        // A crest breaks where it is TALL or where it is STEEP (the young crests at her
                        // quarters at speed), so the first crests of each arm carry foam and the foam and
                        // the waves are one thing. Twin: HullWaveMath.CrestFoam01.
                        float hwTall  = saturate((hullWaveH - _HHHullWaveFoam.x) / max(_HHHullWaveFoam.y, 1e-3));
                        float hwSteep = saturate((length(hullWaveSlope) - _HHHullWaveFoamAge.x)
                                                 / max(_HHHullWaveFoamAge.y, 1e-3));
                        hullCrestFoam = max(hwTall, hwSteep) * _HHHullWaveShade.w * hullWaveShore;
                        // The waves of a motored hull's V break all along their crests while they are high: a soft
                        // broken line to each side of her churn that thins out as the wave runs down.
                        hullCrestFoam = max(hullCrestFoam, _HHHullWaveFoam.w * hullWaveVFrac * hullWaveShore
                                          * smoothstep(0.4, 1.0, hullWaveH / max(_HHHullWaveV2.w, 1e-3)));
                    }
                }

                // ---- SUN SIDE (register row 11: "the light needs to affect the environment") ------------
                // The frame was multiplied orange and the SEA had no side to turn to the sun. This adds the
                // one thing that a multiply cannot: a SPLIT. On the shared facing above, the sunward face
                // takes the light's own hue and the lee face takes its complement.
                //
                // (1) THE COLOUR IS NOT AUTHORED. _DayNightTint is the sun’s colour this hour, already
                //     published on every material by the shipped day/night maths. Its deviation from its
                //     OWN grey is what "warm" means at this hour and nothing else: at the register’s 17:00
                //     the tint is (0.866, 0.529, 0.356), grey 0.584, so the deviation is
                //     (+0.282, -0.055, -0.228) — orange, derived, never typed. The lee face takes MINUS
                //     that, which is the complement the sky throws into a shadow (warm sun / cool shade,
                //     the actual physics of a low sun), so there is no second colour to author either.
                //     ⛔ Deliberately NOT a new palette constant: a wholesale preset that forgot to carry
                //     one would draw a sun side in another sea's colours (the §13 preset trap). And it is
                //     deliberately NOT normalized — a colourless light has a zero deviation and the term
                //     self-cancels to nothing, with no divide, no epsilon and no guard.
                //
                // (2) THE GATE IS THE SUN’S HEIGHT. _SunElevation is cos(solarX * pi/2), so (1 - e*e) is
                //     sin^2 of the solar arc angle and this gate is sin^4: exactly 0 at solar noon, 1 at
                //     the horizon, and — the number that matters — 0.0025 at the plates’ 12:00 (e = 0.975,
                //     solar noon being 13:00) against 0.374 at the 17:00 golden hour. That 152x separation
                //     is what makes the noon control byte-identical rather than merely faint: at the
                //     shipped strength the largest noon channel moves 0.000008 (MEASURED, on the drawn
                //     swell at the blow reference sea) -- two thousandths of one 8-bit code, because the
                //     noon light is very nearly colourless (0.980, 1.000, 1.000) as well as high.
                //     ⚠ sin^4 alone is NOT enough — it is symmetric about the horizon and reads 0.151 at
                //     02:00 (e = -0.78), i.e. a sun side at night. The smoothstep is what puts a sun below
                //     the horizon out of the term, and it fades in over the first sliver of elevation so
                //     nothing pops at sunrise.
                //
                // Shares the swell CALM gate with the two terms above — one modelled swell, and a glassy
                // calm keeps the §11 mirror untouched. col.rgb ONLY — never depth/clip()/the deep tint/
                // _WaterLevel/the sim wave field (P1 integrity, CLAUDE.md rule 5).
                // _SunSideStrength = 0 is an EXACT passthrough. ~25 scalar ops, no new texture read.
                // The elevation gate is hoisted out of the block (gains 3): the crest glow below shares it, so
                // the sea has one sun gate as it has one facing. Same expressions, same order: bit-unchanged.
                float  e        = _SunElevation;
                float  sinSq    = 1.0 - e * e;
                float  elevGate = smoothstep(0.0, 0.12, e) * sinSq * sinSq;
                if (_SunSideStrength > 0.001 && swellReadGate > 0.001)
                {
                    float3 tintRGB   = _DayNightTint.rgb;
                    float  tintGrey  = (tintRGB.r + tintRGB.g + tintRGB.b) * (1.0 / 3.0);
                    float3 sunChroma = tintRGB - tintGrey;

                    float  amt = faceSigned * max(_SunSideStrength, 0.0) * elevGate * swellReadGate;
                    col.rgb += sunChroma * amt;
                }

                // ---- CREST GLOW (gains 3; twin: CrestGlow) ------------------------------------------------
                // Low sun lights the thin TOP of a crest above the envelope-relative _CrestGlowTop.
                // Its slope is not a gate: a crest's top has almost no slope. The sun side's shared
                // elevation gate supplies the low-light window. The colour is the sun seen through the
                // water's own sigma over _CrestGlowThickness metres: jade offshore, warmer in a stain.
                // Light, not foam. Rounded bands, then strength and the shared calm gate; fog takes
                // strength to zero. Trains only (no envelope without the field), under the palette grade.
                // 0.15 is the swell-read add ceiling. col.rgb ONLY: never depth, clip, or the sim field.
                // The material's _CrestGlowStrength = 0 remains an EXACT passthrough.
                if (_CrestGlowStrength > 0.001 && swellReadGate > 0.001 && trainsLive)
                {
                    float glowTop  = smoothstep(min(saturate(_CrestGlowTop), 0.99), 1.0,
                                                saturate(waveHeight / max(_WaveFieldParams.z, 1e-5)));
                    float glowAmt  = glowTop * elevGate;
                    if (_CrestGlowBands >= 1.0)
                        glowAmt = floor(saturate(glowAmt) * _CrestGlowBands + 0.5) / _CrestGlowBands;
                    glowAmt *= max(_CrestGlowStrength, 0.0) * swellReadGate;
                    float3 glowRGB = _DayNightTint.rgb * exp(-AbsorptionSigma() * max(_CrestGlowThickness, 0.0));
                    col.rgb += glowRGB * glowAmt * 0.15;
                }

                // ---- ENVELOPE VALUE BANDS (ADR 0023 §(4) — the big wave is marked by SHADE as well as foam)
                // The displaced-water arc's named shading component: posterize the field's ENVELOPE-RELATIVE
                // height (waveHeight / _WaveFieldParams.z — the same normalizer the crest factor uses) into
                // SOLID value steps shaded from the owner's palette anchors (_PaletteDeep/Mid/Shallow — the
                // ADR 0015 anchors, so the bands wear his colours and the guard-rail below still bounds
                // them), Bayer-dithered ONLY at the band edges on world-locked PPU cells (the style law
                // §(3): full-range dither = airbrush, forbidden — spike-measured). Because the value axis is
                // envelope-relative, the TOP band is reachable only by a near-envelope crest — the rare big
                // wave is marked by shade even before its foam core (the spike's still-frame keystone; bands
                // 7 and window 0.4 are the spike's tuned values). SHARED fragment: the flat pass gains the
                // banded read, the displaced pass shades its own lifted geometry with the same bands.
                // Gates: trains only (no envelope without the field), the glass gate (dead-flat sea shows no
                // bands — the swellSigned constant, reused) and the shared modelled-swell CALM gate (the
                // bands melt away with the swell they mark; one modelled swell, one gate). col.rgb ONLY —
                // never depth/clip()/the deep tint/_WaterLevel/the height read/the sim (P1 integrity,
                // CLAUDE.md rule 5). _EnvelopeBandStrength = 0 is an EXACT passthrough (today's look).
                float bay = BayerWorld(worldXY);   // ONE world-locked dither read; the caps below reuse it
                // Broad rafts of churn open in uneven patches, in flat steps on the art grid. Two noises of
                // different size and turn give the shape and the draining water moves it: no seam lattice,
                // which read as a net lying still over the moving foam. The openings close over a shallow bank.
                // Only the drawn foam is affected. Keep the swash and bore clocks separate.
                float raftKeep = 1.0, crestKeep = 1.0;
                [branch] if (_SurfRafts.x > 0.0 && surfShoreX > _SurfJoin.x && surfBank < 0.5
                    && (surfBreaking > 0.002 || drainRim) && surfLook > 0.0 && _WashDrainPatches.y > 0.0)
                {
                    float2 q = worldXY / _SurfRafts.x;
                    float2 axis = normalize(float2(1.0, sqrt(2.0)));
                    float2 uv = float2(dot(q, axis), dot(q, float2(-axis.y, axis.x)));
                    float afloat = saturate((surfShoreX - _SurfJoin.x) / max(_SurfJoin.x, 1e-3))
                                 * surfLook * (1.0 - saturate(2.0 * surfBank));
                    float patches = 0.4 * FoamValueNoise(q) + 0.25 * FoamValueNoise(uv * 0.5) + 0.35 * drainField;
                    // THE OPENINGS CLOSE UNEVENLY TOWARD THE SHORE. Clamped at 0, the whole deep middle of a wide opening was
                    // open the moment afloat left 0, so it ended on the join's own depth contour: a ruled top with square
                    // corners. Kept below 0, and raised toward the join over the edge bend's own reach, the pattern closes
                    // there on its own uneven depth, as it does at the sides. Off a bank, from _SurfEdgeBend.x metres outside the
                    // join on, every opening is what it was, so a steep beach, whose surf is a metre wide, keeps its holes.
                    // Nothing more is read. _SurfEdgeBend.x 0 = clamped at 0, bit for bit. Twin: BeachSurfLookTests.RaftOpening.
                    float shut = saturate(_SurfEdgeBend.x / max(_SurfJoin.x, 1e-3));
                    patches = clamp(0.5 + 3.0 * (patches - 0.5), -shut, 1.0) + max(shut - afloat, 0.0);
                    float opened = _SurfRafts.z * afloat;
                    float gaps = patches < opened ? 1.0 : patches < opened * (1.0 + 3.0 * _SurfUndertone.z / max(_SurfRafts.z, 1e-4)) ? 0.5 : 0.0;
                    // The leading-edge coordinate is also zero outside the lip.
                    // Cutting there would erase the whole incoming sheet and the
                    // separate reef breakers, well before the crest reaches them.
                    // These bites shorten the individual white tops.
                    if (surfLip > 0.0 && surfShore > 0.0 && surfLipBehind < 0.5 * _SurfRafts.z && drainField >= 1.0 - 0.5 * afloat)
                    {
                        // THE OLD FOAM MUST NOT BLINK. The leading edge reaches a place about a tenth of a second before any
                        // white is drawn there, and on a flat shore one whole march step at once. A bite taken from all the
                        // foam put out the heart of the last wave's deposit over that band, once a beat, ending on the step's
                        // ruled line. The bite is the crest's own: with w at 1 it cuts the crest (crestKeep) and nothing
                        // under it. _SurfShoreLip.w 0 = it cuts everything, bit for bit. Twin: BeachSurfLookTests.LeadingBite.
                        float spare = saturate(_SurfShoreLip.w);
                        crestKeep = 1.0 - spare * saturate(_SurfRafts.w);
                        gaps = max(gaps, 1.0 - spare);
                    }
                    raftKeep -= gaps * saturate(_SurfRafts.w);
                }

                float sheetBay = FoamSheetBandDither(worldXY, bay);   // the one foam sheet's band edges
                if (_EnvelopeBandStrength > 0.001 && trainsLive && swellReadGate > 0.001)
                {
                    float bandLive = saturate(_WaveFieldParams.z * 40.0);   // the glass gate (~0.025 m engages)
                    if (bandLive > 0.001)
                    {
                        // 0 = full trough .. 0.5 = mean level .. 1 = the full envelope crest.
                        float vN = saturate(waveHeight / max(_WaveFieldParams.z, 1e-5) * 0.5 + 0.5);
                        // ---- DE-REGULARIZE (owner: "the large white bands are too regular like a pattern")
                        // TWO low-frequency world noise reads (patch mask + value warp, different UVs).
                        // Wind-STRETCHED: patches on a real sea are drawn out downwind, and stretching also
                        // stops the mask itself reading as a second regular grid laid over the first.
                        float2 patchAxis = normalize(_WindDir.xy + float2(1e-4, 0));
                        float2 patchPerp = float2(-patchAxis.y, patchAxis.x);
                        float patchFreq = max(_EnvelopeBandPatchScale, 1e-4);
                        // 0.45 along-wind = patches ~2.2x longer downwind than across it.
                        float2 patchUV = float2(dot(worldXY, patchAxis) * patchFreq * 0.45,
                                                dot(worldXY, patchPerp) * patchFreq);
                        // (a) WANDER the value axis before posterizing. A slowly-varying offset moves where
                        // each band boundary falls, so the contours meander instead of running parallel.
                        // The field itself is untouched — bands still mark the real crests, they just stop
                        // marking them on a ruler.
                        vN = saturate(vN + (ValueNoise(patchUV * 2.3 + 31.7) - 0.5) * _EnvelopeBandWarp);
                        // (a2) THE TONES LAP INTO EACH OTHER. On a long calm swell the value climbs so slowly that a
                        // band's edge crossed the whole view as one clean curve. Flat ripple-shaped pieces of each
                        // tone now lie in the next, on the art grid, carried with the ripples. The reach is in VALUE,
                        // so a steep sea, whose bands are narrow, only frays by a few cells. Where the swell yields to
                        // the surf, and on cut-off water, there is no tone edge to lap. x 0 skips it.
                        // Twin: WaterJoinedLookTests.EdgeLap.
                        [branch] if (_EnvelopeEdgeLap.x * swellKeep * seaReach > 0.0)
                        {
                            float2 lapAt = Pixelize(worldXY) - patchAxis * (_RippleSpeed * t);
                            float2 lapCell = max(_EnvelopeEdgeLap.yz, 0.05);
                            float lapBroad = FoamValueNoise(lapAt / lapCell + float2(41.3, 7.7));
                            float lapFine  = FoamValueNoise(lapAt / (lapCell * float2(0.37, 0.45)) + float2(11.9, 23.1));
                            vN = saturate(vN + _EnvelopeEdgeLap.x * swellKeep * seaReach
                                             * (lerp(lapBroad, lapFine, saturate(_EnvelopeEdgeLap.w)) - 0.5));
                        }
                        float q = BandValue01(vN, _EnvelopeBands, _EnvelopeBandDitherWin, bay);
                        // EASED TROUGH EDGES (_EnvelopeTroughEase; twin: WaterRipple.TroughEased): each dark band
                        // (under the mean level) met the next in one solid step, so a dark trough ended in a hard
                        // stepped edge that read as land under the water. A dark band's rim, the last y of a band
                        // before the next, takes x of a step up toward it, so the dark eases out in half steps;
                        // each band's heart keeps its shade, so the swell keeps its contrast.
                        // RIM AND FOOT (_EnvelopeTroughRim; twin: WaterRipple.TroughRimmed): the eased rim was a
                        // cell or two wide, so a dark face still met the water above it in a hard scalloped cut.
                        // Here the dark band's top x rises one tone of z, and the next band's foot y (bands under
                        // the mean) falls one, so the step is crossed in tones a few art cells wide and each dark
                        // face keeps its heart. On, it takes the ease's place; x and y both 0 skips it.
                        bool troughRimOn = _EnvelopeTroughRim.x > 0.0 || _EnvelopeTroughRim.y > 0.0;
                        [branch] if (troughRimOn)
                        {
                            float rimSpan = max(_EnvelopeBands, 2.0) - 1.0;
                            float inBand = saturate(vN) * rimSpan - q * rimSpan;   // -0.5 .. 0.5 across a band
                            float rimUp = q < 0.5 ? step(0.5 - _EnvelopeTroughRim.x, inBand) : 0.0;
                            float footDown = (q > 0.0 && q < 0.5 + 0.5 / rimSpan)
                                           ? step(inBand, _EnvelopeTroughRim.y - 0.5) : 0.0;
                            q += (rimUp - footDown) / (max(_EnvelopeTroughRim.z, 1.0) * rimSpan);
                        }
                        [branch] if (!troughRimOn && _EnvelopeTroughEase.x > 0.0 && q < 0.5)
                        {
                            float troughSpan = max(_EnvelopeBands, 2.0) - 1.0;
                            q += step(q * troughSpan + 0.5 - _EnvelopeTroughEase.y, saturate(vN) * troughSpan)
                               * saturate(_EnvelopeTroughEase.x) / troughSpan;
                        }
                        // (b) PATCHINESS of the band's local contribution: full inside a patch, fading to
                        // _EnvelopeBandPatchMin between them. At patchMin = 1 this is exactly 1 everywhere,
                        // i.e. today's wall-to-wall banding, bit for bit.
                        float patchMask = lerp(saturate(_EnvelopeBandPatchMin), 1.0,
                                               smoothstep(0.35, 0.75, ValueNoise(patchUV)));
                        float3 bandShade = q < 0.5
                            ? lerp(_PaletteDeep.rgb, _PaletteMid.rgb, q * 2.0)
                            : lerp(_PaletteMid.rgb, _PaletteShallow.rgb, (q - 0.5) * 2.0);
                        // ---- the SEAM fades the bands, exactly as it fades the caps (owner playtest
                        // 2026-07-23: "shoreline looks a bit swirly"). The displaced surface dies at the
                        // walkable waterline (ShoreFade01 — the seam twin, §21), so envelope-relative
                        // shade on the dying edge marked waves that visibly are not there — the band-edge
                        // dither drew worm contours crowding along the shore over the bright shallow ramp.
                        // Same curve, same band as capShoreFade below (_ShoreFadeBand: pushed DERIVED per
                        // tick on the displaced pass; the material default 0.5 m gives the flat pass a
                        // thin graceful band; a zeroed band degrades to "no fade", never a divide). The
                        // C# twin is WhitecapSalienceMath.BandShoreSalience — change both in lockstep.
                        // Depth is READ-ONLY here (P1, rule 5).
                        float bandSeam = ShoreFade01(depth, _ShoreFadeBand);
                        col.rgb = lerp(col.rgb, bandShade,
                                       saturate(_EnvelopeBandStrength) * swellReadGate * bandLive
                                           * bandSeam * patchMask);
                    }
                }

                // ---- CAPILLARY RIPPLES (ADR 0027 #10; col.rgb BRIGHTNESS only) --------------------------------
                // The finest band on the sea: a ~0.12 m octave riding ON the larger waves, which is what makes
                // water read as WATER close up (the shader's previous finest layer, _WindChopScale 0.7, is a
                // 1.4 m band — chop, not ripples). Drawn AFTER the envelope value bands deliberately: those
                // LERP col.rgb toward the palette anchors, so ripples added before them would be partly washed
                // away — texture belongs on top of shade. Still under the foam/whitecaps/specular below, which
                // is where breaking water and glints physically belong.
                //
                // TIER A PERMANENTLY (ADR 0027's own words): this never touches depth/clip()/_WaterLevel/the
                // height read/_WaveFieldParams/the sim — a ripple is surface texture, not a force, and must
                // never enter the field the hulls ride (P1 integrity, CLAUDE.md rule 5). Nothing is saved.
                // Three gates, each with an explicit off end, all twinned by WaterRipple.
                // _RippleStrength = 0 is an EXACT passthrough: the whole block is skipped.
                float faceRipple = 0.0;
                if (_RippleStrength > 0.001)
                {
                    float rWind = RippleWindGate();          // (1) no wind, no ripples — glass stays glass
                    if (rWind > 0.001)
                    {
                        float2 rWindN = normalize(_WindDir.xy + float2(0, 1e-4));
                        // (2) the windward-face term reads the SHARED field's slope — waveSlope, already
                        // sampled above for the face shading, so no new uniform and no second opinion about
                        // the same surface. SKIPPED when the trains are not live: a dead field publishes ZERO
                        // slope, which the gate would read as "not a windward face" and would erase the band
                        // on the legacy / edit-mode / bare-art-scene path.
                        float rFace = trainsLive ? RippleWindwardGate(dot(waveSlope, rWindN)) : 1.0;
                        // (3) the framing fade — the anti-density guard that REPLACED the ADR's per-zoom-tier
                        // amplitude fade (see RippleFramingFade: there is nothing sub-pixel to fade).
                        float rAmp = saturate(_RippleStrength) * rWind * rFace * RippleFramingFade();
                        // (4) the patches: ripples in cat's paws with quiet water between (share 0 skips it).
                        [branch] if (_RipplePatch.x > 0.0 && rAmp > 0.001)
                            rAmp *= RipplePatchMask(worldXY, t, rWindN);
                        if (rAmp > 0.001)
                        {
                            float rBand = RippleField(worldXY, t, rWindN);
                            // Golden light catches only the tips of the existing wind patches. Take a
                            // hard signed cut before the old band's dither. Leave the sky hues alone.
                            [branch] if (_SunGlintGroups.x > 0.0 && _SunElevation > _NightSunCutoff)
                            {
                                float glintSea = _SunGlintSea.y > 0.0 ? smoothstep(_SunGlintSea.x, _SunGlintSea.y, _Chop) : 1.0;
                                float tip = step(_SunStreakBreak.z, rBand) - step(_SunStreakBreak.z, 1.0 - rBand);
                                float lift = rAmp * GlintGroupShare(glintSea) * max(_SunGlintGroups.w, 0.0)
                                           * max(LowSunWeight(), WarmLightWeight()) * ReflectionStrength();
                                // Reserve the old band's full amplitude within the shared ripple ceiling.
                                col.rgb += tip * min(lift, 1.0 - rAmp) * RIPPLE_ADD_CEIL;
                            }
                            // The layer's OWN quantization (ADR 0027's condition), DEFAULT ON — it matters
                            // most here because _DepthBands is 0, so the base ramp lends no pixel character
                            // and a smooth ripple would read as airbrushed shimmer. Dithered at the step EDGE
                            // only, on the world-locked Bayer cell already read above (bay) — zero crawl by
                            // construction. Below 2 steps the band is left smooth (the _DepthBands idiom).
                            if (_RippleBands >= 2.0)
                                rBand = BandValue01(rBand, _RippleBands, _RippleDitherWin, bay);
                            // Remap 0..1 -> -1..1 so troughs darken as well as crests lightening, bounded by
                            // RIPPLE_ADD_CEIL; the ADR 0015 palette guard-rail still owns the final colour.
                            col.rgb += (rBand * 2.0 - 1.0) * rAmp * RIPPLE_ADD_CEIL;
                            [branch] if (_SwellFaceEdge.x > 0.0)
                                faceRipple = (rBand * 2.0 - 1.0) * rAmp * RIPPLE_ADD_CEIL;
                        }
                    }
                }

                // ---- layer 5 caustics (shallows only; under the foam/spec so it reads as the seabed) ----------
                // Optional _CausticShallowBias pushes the caustic band a little DEEPER off the very edge (m),
                // so the day-dapple doesn't fight the see-through band where lowered alpha would fade it. 0 =
                // today's band (the veins still gate off at _CausticDepth). col.rgb dressing only (rule 5).
                float causticDepth = depth - _CausticShallowBias;
                float causticGate = 1.0 - saturate(causticDepth / max(_CausticDepth, 1e-3));   // 1 shallow -> 0 deep
                causticGate = saturate(causticGate);
                if (causticGate > 0.001 && _CausticAmount > 0.001)
                {
                #if defined(_USE_CAUSTICTEX)
                    float caustic = HHCausticVeins(worldXY, t, 1.0,
                        TEXTURE2D_ARGS(_CausticTex, sampler_CausticTex));
                #else
                    float caustic = HHCausticVeins(worldXY, t, 0.0,
                        TEXTURE2D_ARGS(_CausticTex, sampler_CausticTex));
                #endif
                    // Cut-off pools: the seabed light holds still. The drifting veins are the moving sea's;
                    // a stranded pool shows the same net frozen, cross-faded by the reach (no pop on
                    // reconnection). Exactly the drifting veins wherever the reach is 1.
                    if (seaReach < 0.999)
                    {
                    #if defined(_USE_CAUSTICTEX)
                        float causticStill = HHCausticVeins(worldXY, 0.0, 1.0,
                            TEXTURE2D_ARGS(_CausticTex, sampler_CausticTex));
                    #else
                        float causticStill = HHCausticVeins(worldXY, 0.0, 0.0,
                            TEXTURE2D_ARGS(_CausticTex, sampler_CausticTex));
                    #endif
                        caustic = lerp(causticStill, caustic, seaReach);
                    }
                    // ---- ADR 0027 #2: FIELD-DRIVEN caustics (default OFF = the independent noise above) ----
                    // Caustics are focused light: brightest where the surface is locally CONVEX toward the
                    // sun (a dome focuses). The local curvature is the finite-difference LAPLACIAN of the
                    // SAME WaveFieldSample() the swell bands/whitecaps/hull ride — 4 axis taps at
                    // _CausticCurvatureStep metres around the centre height already sampled above
                    // (waveHeight, at Pixelize(worldXY) and the SAME waveFreqScale), each tap itself on the
                    // pixelized world grid (the crawl law, §3) — so the seabed shimmer finally belongs to
                    // the swell rolling over it. The curvature signal replaces only the vein VALUE via the
                    // blend: the _CausticDepth gate, the _CausticDayGate sun gate below, _CausticAmount,
                    // _CausticColor and the painted-tex blend above all keep their exact roles. Gated by
                    // the field's amplitude (the swellLive idiom): no live trains (edit mode / a bare art
                    // scene) or a dead-glass sea eases the blend back to the noise — a bare scene never
                    // loses its dapple, and physically a flat surface focuses nothing. col.rgb only —
                    // never depth/clip()/_WaterLevel/the height read/the sim (P1 integrity, rule 5). NO
                    // new sim-pushed uniform (ADR 0027's "no new uniform": the curvature needs no new
                    // data; the three knobs are material props, rule 6). Cost at the shipped default: the
                    // whole block is unreachable (_CausticCurvatureBlend = 0) — exact passthrough.
                    if (_CausticCurvatureBlend > 0.001)
                    {
                        float ce = max(_CausticCurvatureStep, 1e-3);
                        float chx1 = 0.0, chx0 = 0.0, chy1 = 0.0, chy0 = 0.0;
                        [branch] if (swellKeep > 0.0)   // at 0 the yield below makes all four 0
                        {
                            WaveFieldTaps(worldXY, ce, waveFreqScale, waveFetchFactors);
                            chx1 = hhTapH.x; chx0 = hhTapH.y; chy1 = hhTapH.z; chy0 = hhTapH.w;
                        }
                        // The taps read the SAME yielded field as the centre (waveHeight carries swellKeep):
                        // a raw tap around a yielded centre is a false curvature, and a raw field in the
                        // shallows focuses the oblique offshore crests into light that runs along the beach.
                        chx1 *= swellKeep; chx0 *= swellKeep; chy1 *= swellKeep; chy0 *= swellKeep;
                        caustic = HHCausticPattern(caustic, waveHeight, chx1, chx0, chy1, chy0,
                            ce, _CausticCurvatureGain, _CausticCurvatureBlend, _WaveFieldParams.z);
                    }
                    // DAY GATE (Arc C, default OFF): fade the sun-dappled caustic add out at night so the light
                    // nets only show when the sun is UP. Driver is saturate(_SunElevation) — 1 at noon, 0 below
                    // the horizon (the RIGHT curve; NOT SunGlitterGate, which peaks at golden hour and is 0 by
                    // high sun, backwards for caustics). When the day/night cycle is NOT running (_DayNightTint
                    // sum ~ 0: editor / bare art scene) treat as full day — the same "unset" convention as
                    // NightFactor / the palette grade (NOT _SunElevation == 0, a real value at sunrise/sunset).
                    // _CausticDayGate = 0 = OFF (caustics always on = today's look). col.rgb only (rule 5).
                    float causticDnSum = _DayNightTint.r + _DayNightTint.g + _DayNightTint.b;
                    float causticSunUp = (causticDnSum > 1e-3) ? saturate(_SunElevation) : 1.0;
                    float causticDay = lerp(1.0, causticSunUp, saturate(_CausticDayGate));
                    // A still pool focuses less light. Use the same reconnection as the frozen net.
                    // Seabed only, after both pattern sources. Twin: CausticMath.ShelteredPattern.
                    if (_CausticShelter > 0.0 && seaReach < 1.0)
                        caustic *= 1.0 - saturate(_CausticShelter) * (1.0 - seaReach);
                    // Even a translucent sprite shadow blocks direct sunlight on the bed.
                    if (_CausticShadow > 0.0 && _HHCausticShadowRect.z > 0.0)
                    {
                        float2 cell = floor(worldXY * artPpu) - _HHCausticShadowRect.xy;
                        if (all(cell >= 0.0) && all(cell < _HHCausticShadowRect.zw))
                        {
                            if (_HHCausticShadow.Load(int3(cell, 0)) < 1.0)
                                caustic *= 1.0 - saturate(_CausticShadow);
                        }
                    }
                    // C2a: real column depth, RGB down-and-back absorption, same bands as the seabed.
                    // Owner look policy, ships at 1; zero clarity or inactive sigma is exactly one.
                    // One exp per channel only inside this shallow branch when clarity and sigma are active.
                    float3 causticTransmission = float3(1.0, 1.0, 1.0);
                    if (_CausticClarity > 0.0)
                    {
                        float3 causticSigma = AbsorptionSigma();
                        if (dot(causticSigma, float3(1.0, 1.0, 1.0)) > ABSORPTION_EPS)
                        {
                            float3 causticT = AbsorptionTransmission(causticSigma, depth);
                            causticT = AbsorptionBand(causticT, _AbsorptionBands);
                            causticTransmission = lerp(float3(1.0, 1.0, 1.0), causticT, saturate(_CausticClarity));
                        }
                    }
                    col.rgb += _CausticColor.rgb * caustic * _CausticAmount * causticGate * causticDay * causticTransmission;
                }

                // ---- layer 4 specular glints (implied single sun; pixelized so it sparkles, not smears) -------
                if (_SpecAmount > 0.001)
                {
                    // Prefer the LIVE day/night sun (_SunDir, pushed by DayNightController) so the glints face
                    // the same sun that casts the shadows; fall back to the material's authored _LightDir when
                    // the cycle is not running (_SunDir == 0). ADR 0013.
                    float2 sunXY = dot(_SunDir.xy, _SunDir.xy) > 1e-6 ? _SunDir.xy : _LightDir.xy;
                    float2 ld = normalize(sunXY + float2(1e-4, 0));
                    // a cheap surface "normal tilt" from the noise gradient, facing the implied light
                    // ADR 0027 #4: the spec's normal-tilt read follows the surface band's effective
                    // frequency (BandFreq) — glints coarsen with the same growing sea, one meaning.
                    float2 gp = Pixelize(worldXY * BandFreq(_NoiseScale));
                    // GLINTS THAT RIDE (_SpecRide; twin: WaterReflection.SpecRidePoint): the tilt noise above has no
                    // time in it, so its sparkles stood in the same places while the swell passed under them, a
                    // pale layer of grime. They now run downwind with the waves at x metres a second (0 = still).
                    [branch] if (_SpecRide.x > 0.0)
                        gp = Pixelize((worldXY - normalize(_WindDir.xy + float2(1e-4, 0)) * (_SpecRide.x * t))
                                      * BandFreq(_NoiseScale));
                    float nx = ValueNoise(gp + float2(0.05, 0)) - ValueNoise(gp - float2(0.05, 0));
                    float ny = ValueNoise(gp + float2(0, 0.05)) - ValueNoise(gp - float2(0, 0.05));
                    float facing = saturate(dot(normalize(float2(nx, ny) + 1e-4), ld) * 0.5 + 0.5);
                    float glint = pow(facing, max(_SpecSharpness, 1.0));
                    // posterize into _SpecBands steps -> pixel sparkles (tunable band count, was a hard 4).
                    float bands = max(_SpecBands, 1.0);
                    glint = floor(glint * bands + 0.5) / bands;
                #if defined(_USE_SPARKLETEX)
                    // Painted glint pattern (white-on-black), drifted with the current and still gated by
                    // `facing` so sparkles only land where the implied sun hits (one-sun discipline, ADR 0006).
                    float2 kScroll = normalize(_FlowDir.xy + float2(1e-4, 0)) * (_Flow * t * 0.5);
                    float sparkle = UntileSampleW(TEXTURE2D_ARGS(_SparkleTex, sampler_SparkleTex),
                                        worldXY, _SparkleTexScale, kScroll, _UntileStrength).r * facing;
                    glint = lerp(glint, sparkle, _SparkleTexStrength);
                #endif
                    // FBM SCATTER: gate the glint by the low-freq field so sparkles CLUSTER in patches
                    // organically instead of an even grid (the marching-grid fix for the highlights). The
                    // gate is BEFORE the additive so it only thins col.rgb's sparkle — never the depth/clip.
                    float specGate = smoothstep(_FbmGateLo, _FbmGateHi, fbm);
                    // SWELL-FACE BIAS: lean the sparkle toward the lit faces of the rolling swell so the glints
                    // ride the same bands as the cohesion brightness (one body catching one sun). The swell
                    // crest factor stands in for "this face rises toward the light"; _SpecSwellBias dials how
                    // much (0 = even across the swell, 1 = crest-led). col.rgb-only, like every spec term.
                    float swellSpec = lerp(1.0, swellCrest, saturate(_SpecSwellBias));
                    col.rgb += _SpecColor.rgb * glint * _SpecAmount * specGate * swellSpec;
                }

                // ---- SKY REFLECTIONS (sea-state-driven; col.rgb-only dressing) ---------------------------------
                // A faked, single-pass mirror sheen: STRONG + SHARP on glassy/CALM water (reflects the current
                // day/night sky + a sun streak as a vertical smear), breaking up and FADING toward NONE as the
                // sea-state (_Chop) rises (a storm doesn't mirror), wind (_Roughness) dimming/scattering it
                // further. Added AFTER caustics + specular (so the mirror sits over them) but BEFORE the foam
                // (so whitecaps/fringe read on top of the reflection). col.rgb ONLY — it never touches depth/
                // clip()/the deep tint/the caustic gate/_WaterLevel (P1 integrity, CLAUDE.md rule 5). The whole
                // layer dials to nothing with _ReflectionStrength = 0 (today's look). See SkyReflection() above.
                // LOW SUN: one weight for the sheen here and the hue hold after the grade. 0 at high sun and at
                // night, so both are exact passthroughs there.
                float lowSun = LowSunWeight();
                // WARM LIGHT: its weight outside the low-sun window, for the mirror below and the hue hold
                // after the grade. 0 at noon, overcast, night and with no cycle; 0 inside the window.
                hhWarmLight = WarmLightWeight() * (1.0 - lowSun);
                col.rgb += SkyReflection(worldXY, waveSlope, surf, swellCrest, t);
                // LOW SUN: the glowing sky on the sea (see the LOW SUN header). Under the foam, like the mirror,
                // so foam is laid over it and ages back to it. 0 at weight 0.
                // The hull waves' low-light shade was sized on the dark sea; it is scaled by how far the sheen
                // lifted the sea (lowSunDilute): _LowSunWakeHold 0 keeps the swing a wake had in levels, 1 keeps it
                // as a share of the now brighter sea.
                float3 lowSunSheen = LowSunSheen(Pixelize(worldXY), faceSigned, lowSun);
                float  lowSunBase = dot(col.rgb, float3(0.299, 0.587, 0.114));
                float  lowSunAdd = dot(lowSunSheen, float3(0.299, 0.587, 0.114));
                float  lowSunDilute = lowSunAdd > 0.0 ? lerp(saturate(lowSunBase / max(lowSunBase + lowSunAdd, 1e-4)), 1.0, saturate(_LowSunWakeHold)) : 1.0;
                col.rgb += lowSunSheen;

                // ---- SKY CONTENT: drifting CLOUDS + the living MOON glitter path + faint STARS ----------------
                // This is a ¾ top-down game, so the water's reflection is the ONLY place the sky appears. On top
                // of the sky-COLOUR + sun mirror above, reflect SKY CONTENT: clouds drifting along the shared sim
                // wind (day + night), the MOON (a phase-shaped disc + a shimmering vertical glitter path that
                // RISES/ARCS/SETS across the night), and faint twinkling STARS. The moon/stars gate ON by night
                // (darkness from _DayNightTint); clouds read day + night. ALL of it inherits the SAME sea-state
                // fade as the mirror (strong on CALM/glassy water, gone in chop/storm — a storm doesn't mirror).
                // col.rgb ONLY, never depth/clip/the deep tint/the caustic gate/_WaterLevel (P1 integrity,
                // rule 5). The whole layer dials to nothing with _SkyReflectionStrength = 0.
                //
                // The content comes back SPLIT (see SkyContentReflection() above): the DAY share is added here —
                // after the sky-colour mirror but BEFORE the foam (whitecaps read over the sky), exactly where
                // the whole layer used to sit, so daylight is pixel-identical. The COMPENSATED share (the night
                // content: moon/glitter/stars + the clouds' night portion, PLUS the golden-hour SUN glitter
                // path, which is sun-gated rather than night-gated) is held back and added AFTER the palette
                // grade, compensated for the day/night multiply overlay — the complete-dark fix (see the
                // post-grade add below).
                float3 skyDayRGB;
                float3 skyNightRGB;
                SkyContentReflection(worldXY, surf, swellCrest, t, skyDayRGB, skyNightRGB);
                col.rgb += skyDayRGB;

                // ---- OBJECT REFLECTIONS (ADR 0027 #8; col.rgb only) --------------------------------------------
                // OVER the sky mirror (a boat reads on top of reflected cloud — hence the premultiplied
                // over-operator here rather than an add) and UNDER the foam below (whitecaps read on top of the
                // boat). PRE-grade, so it dims with the night like the rest of the sea — except the night-lit
                // share, which is held back and added AFTER the palette grade with the moon glitter (§11.6).
                // The lookup is warped by the SAME wave field the hull rides and snapped on the WORLD grid.
                // Zero cost at the shipped default (_ObjectReflectStrength = 0 returns immediately), and zero
                // cost even when dialled in until something in the scene carries a ReflectiveObject.
                float4 objReflPre;
                float3 objReflPost;
                ObjectReflection(worldXY, IN.worldXY, waveSlope, IN.positionCS.xy, depth, objReflPre, objReflPost);
                col.rgb = col.rgb * (1.0 - objReflPre.a) + objReflPre.rgb;

                // ---- BREAKING WAVES (ADR 0040): evaluated EARLIER now (before the drawn edge's clip), so the
                // bore's run-up can move the wet edge. See 'THE SURF, RESOLVED BEFORE THE EDGE' above.

                // ---- layer 3 foam fringe (depth ~ 0 band that hugs the moving waterline) ----------------------
                // ALWAYS-ON swash: a cosmetic, _Time-driven depth offset that advances/recedes the wet edge.
                // GATED to the depth~0 band (full at the wet edge, 0 by ~2x the foam width) and applied ONLY
                // to a LOCAL foam-only depth — the real `depth` (clip/dt/caustics) is never touched, so deep
                // water and the gameplay waterline don't move. Pure foam dressing (P1 integrity, rule 5).
                // depthC (the cosmetic organic-fringe depth; == depth when _ShoreNoise = 0) drives the VISIBLE
                // foam band so the wet edge reads wiggly on calm water — while the real `depth`/clip() (the
                // gameplay waterline) stays the clean iso-contour. depthC is local + foam-only (P1, rule 5).
                float swashReach = max(_FoamWidth, 1e-3) * 2.0 + max(abs(_SwashAmplitude), 1e-3);
                float swashGate  = 1.0 - smoothstep(0.0, swashReach, depthC);   // 1 at the wet edge -> 0 deeper
                // THE FRINGE IN A LEE: its roughness, density and swash read the open sea's wind through the
                // local fetch factor (FringeLeeOpen01). Open water and light wind keep every reading, so their
                // fringe is unchanged to the bit; a dead lee reads the lee's ceilings, the light breeze the
                // per-train law leaves there. Its swash takes the drawn edge's lee factor (leeSwash, above), so
                // the foam and the edge under it run up and back together.
                float fringeRoughness = FringeLeeReading(_Roughness, _WaveFetchFringe.x, leeOpen);
                swashGate *= leeSwash;
                swashGate *= seaReach;   // a cut-off pool's foam band does not run up and back
                // shoreSlope (computed with the fringe above) turns the swash's depth amplitude into a
                // CONTOUR excursion in metres — on a gently painted bar the run-up no longer sweeps a
                // metres-wide worm tongue (the 2026-07-23 swirl defect); a steep edge keeps today's look.
                // NOT WORKED OUT WHERE NONE OF IT IS LEFT: on a shore the wash owns and in a cut-off pool its cover is
                // multiplied by exactly 0 below, and past the swash's reach, the bore's run-up and the dither together
                // its band is empty. (A tone cut of 0 would draw a cover of 0, so with one it always runs. The body
                // is left where it stood, not indented.)
                float fringeFar = swashReach + max(surfRunUpM, 0.0) + abs(_FoamEdgeDither);
                [branch] if (ShoreToneHard(0.0) > 0.0
                             || (seaReach > 0.0 && depthC < fringeFar
                                 && washPresenceSea * step(0.001, _WashLineOpacity) < 1.0))
                {
                // B1 FRINGE DEPTH BEGIN
                // Reuse the EDGE's reference-depth domain: a local break gate leaves the wide
                // offshore fringe white. Only foam moves here; the exact edge/clip above is settled.
                float fringeDisplacement = lerp(BeachSwash(worldXY, depthC, t) * swashSlope * swashGate,
                                                surfRunUpM, boreFoamBlend);
                float fringeHandoff = saturate(_SurfFringeSequenceStrength)
                                    * saturate(_SurfBeatStrength) * boreEdgeBlend;
                if (fringeHandoff > 0.0)
                    fringeDisplacement = lerp(fringeDisplacement, surfRunUpM, fringeHandoff);
                float foamDepth = depthC - fringeDisplacement;
                // B1 FRINGE DEPTH END
                // ---- DITHER the band edge (owner judge pass 2026-08-01: "the shoreline foam sometimes gets
                // these artifact lines"). foamEdge is an ISO-CONTOUR of foamDepth, and foamDepth descends
                // from the seabed height TEXTURE — 8 bits over a -4..+6 m range, i.e. 3.91 cm per code,
                // bilinear at ~2 px/m. Where the seabed is near-flat (the sandbar flats — the exact spot in
                // his screenshot) a single code step spans METRES of ground, so an entire texel row crosses
                // the smoothstep at the same instant and the band edge snaps to the texture lattice: a
                // straight, axis-aligned line that no amount of foam noise hides, because the noise rides
                // ON the contour rather than across it.
                //
                // Offsetting the contour by a world-locked Bayer cell scatters the crossing depth across the
                // row, so the lattice row breaks into a dithered edge. This is the SAME instrument the
                // envelope bands, the ripple posterize, the cap gate and the wake coverage already use —
                // the shore path was the one band in the shader with no dither at all. Reuses the single
                // `bay` read from above (no second BayerWorld tap). _FoamEdgeDither = 0 = the old contour.
                float foamEdgeDither = (bay - 0.5) * _FoamEdgeDither;
                // smoothstep across a thin band just inside the water: 1 at the wet edge -> 0 by foamWidth deep.
                // THE BAND, BOUNDED ON THE GROUND (2026-11-26, the Whelps shelf sheets): _FoamWidth is a DEPTH, so a
                // near-flat shelf drew it metres wide. Its depth is capped at _FoamBandMaxMetres of plan times the
                // local slope (shoreSlope, already sampled above: no extra tap). Twin: WaterSurface.FoamBandDepth.
                float foamBandDepth = max(_FoamWidth, 1e-3);
                if (_FoamBandMaxMetres > 0.0)
                    foamBandDepth = max(min(foamBandDepth, _FoamBandMaxMetres
                                                           * max(shoreSlope, saturate(_FoamBandSlopeFloor))), 1e-3);
                float foamEdge = 1.0 - smoothstep(0.0, foamBandDepth, foamDepth + foamEdgeDither);
                if (foamEdge > 0.001)
                {
                    // FOAM FLOWS WITH THE BODY: the churn drifts along FoamDriftDir() — a blend of the wind and
                    // the tidal current (both sim-driven, both wandering) — NOT the old fixed counter-diagonal
                    // float2(-t*_Flow, t*_Flow) that scrolled AGAINST the surface. So the foam moves with the
                    // one connected surface and reorients as the weather shifts.
                    float2 foamDrift = FoamDriftDir(worldXY, depth) * (_Flow * t);
                    // LIVING foam: the churn is now an EVOLVING field (boils in place) instead of one ValueNoise
                    // that only slid rigidly — so the fringe foam shapes MORPH (appear/grow/shrink/vanish) while
                    // still drifting with the body. _FoamBlobScale sizes the blobs; _FoamEvolveSpeed the boil rate.
                    float churn = EvolvingField(worldXY, foamDrift, _FoamNoise * _FoamBlobScale * 0.5,
                                                _FoamEvolveSpeed, t);
                #if defined(_USE_FOAMTEX)
                    // Painted foam pattern (white-on-transparent) scrolled WITH the body (same FoamDriftDir as
                    // the churn); its coverage (alpha, falling back to luminance for an opaque tile) replaces the
                    // procedural churn so the owner's foam shape breaks the line. Still masked to the band.
                    float2 fScroll = foamDrift;
                    half4 foamSample = UntileSampleW(TEXTURE2D_ARGS(_FoamTex, sampler_FoamTex),
                                           worldXY, _PaintScale, fScroll, _UntileStrength);
                    float foamPat = max(foamSample.a, dot(foamSample.rgb, float3(0.299, 0.587, 0.114)));
                    churn = lerp(churn, foamPat, _FoamTexStrength);
                #endif
                    // SOFT-THRESHOLD (metaball merge/separate): build the foam from a smoothstep around a
                    // threshold on the evolving field, NOT a hard step. Wind roughness + the depth-band edge LIFT
                    // the field (more foam reaches in when it's rough / right at the wet edge) so the threshold is
                    // crossed by more of the field there. As two field maxima grow toward each other the valley
                    // between them rises above (thr - soft) and the blobs MERGE; when the field dips below they
                    // SEPARATE — organic, in-place, not a sliding stamp. col.a only blends the foam (P1, rule 5).
                    float foamField = saturate(churn + foamEdge * 0.5 + fringeRoughness * 0.4);
                    float thr  = saturate(_FoamThreshold);
                    float soft = max(_FoamThresholdSoft, 1e-3);
                    float bandGate = saturate(foamEdge + fringeRoughness * 0.4);
                    // the MILKY soft mask (the #101 metaball look): partial coverage across the soft band — kept
                    // as the LIGHT/dissipating end (the soft edge of every blob).
                    float milky = smoothstep(thr - soft, thr + soft, foamField);
                    // DUAL-ZONE: a SOLID-WHITE CORE where the field is WELL above threshold lifts the coverage to
                    // FULL (the painted solid-white _FoamTex shows through at the heart), leaving the milky band
                    // only near the boundary. Density (driven by sea-state) sets how strongly the core lifts and
                    // how wide the solid zone is: CALM => barely lifted (milky), ROUGH => a dense solid heart.
                    float dens = FoamDensityAt(fringeRoughness);
                    float core = SolidCore(foamField, thr, dens);
                    float foamCoverage = lerp(milky, 1.0, core) * bandGate;
                    // ---- THE SHORE LINE IS THE SEA'S ONE FOAM SHEET (the owner, 2026-11-19: "yes unify the
                    // shore foam line with the wake foam"). The fringe keeps its own COVERAGE logic, where the
                    // foam is: the swash-displaced band on the wet edge (foamEdge), lifted by the lee-read
                    // wind as before. Its AMOUNT is that band sharpened toward the wet edge
                    // (_FoamSheetShore.y), so the line stays a thin line that advances and retreats with the
                    // swash, never a wide mat. Its AGE is fresh at the leading edge and older to seaward
                    // (_FoamSheetShore.z), and older on the backwash than on the run-up (_FoamSheetShore.w,
                    // BeachSwashBackwash01). Then the sheet's own lace, age tear, threshold and bands, and the
                    // one colour walk below, exactly as the wake's foam. _FoamSheetShore.x = 0 is the older
                    // separate fringe, bit-exact.
                    float fringeAge01 = 0.0;
                    if (_FoamSheetShore.x > 0.001)
                    {
                        float lineAmount = saturate(pow(foamEdge, max(_FoamSheetShore.y, 0.1))
                                                    + fringeRoughness * 0.4 * foamEdge) * bandGate;
                        fringeAge01 = saturate(_FoamSheetShore.z * (1.0 - foamEdge)
                                               + _FoamSheetShore.w * BeachSwashBackwash01(worldXY, depthC, t));
                        float lineSheet = FoamSheetCover(FoamSheetTear(lineAmount, FoamSheetShoreLace(worldXY),
                                                                       fringeAge01, 0.0), sheetBay);
                        foamCoverage = lerp(foamCoverage, lineSheet, saturate(_FoamSheetShore.x));
                    }
                    // THE FRINGE YIELDS to the physical whitewater (owner ruling 2026-08-28). At
                    // _SurfSupersedeFringe = 0 this is exactly today's fringe — the passthrough the dial
                    // ships under, and the A/B a reviewer can take.
                    foamCoverage *= (1.0 - surfSupersede);
                    // ...and to the run-up wash on a shore the bore runs up: the wash's own leading line
                    // is the foam at this edge. Asked through washPresence (of boreEdgeBlend, the edge's
                    // shore quantity), so it cannot leave a stranded strip where the fragment gate dips.
                    // A wash with its line dialled off (_WashLineOpacity 0) keeps the fringe as its edge.
                    // The open sea's presence (washPresenceSea): the reach below fades the fringe, it does not
                    // hand the wash's shore back to it.
                    foamCoverage *= 1.0 - washPresenceSea * step(0.001, _WashLineOpacity);
                    // The shore line (both looks, the older fringe and the one sheet) is the SEA's surf: a
                    // cut-off pool's rim carries none. 1 = unchanged.
                    foamCoverage *= seaReach;
                    // B1 FRINGE COVER BEGIN
                    // The remaining fringe announces the born front; the existing sheet carries
                    // its trail. Older deposited foam is untouched (ADR 0040, B1).
                    if (fringeHandoff > 0.0)
                    {
                        float frontPresence = saturate(surfBreaking * surfAlive * surfBore);
                        foamCoverage *= lerp(1.0, frontPresence, fringeHandoff);
                    }
                    // B1 FRINGE COVER END
                    // THE ART GRID's tones (owner ruling 2026-11-26): the shore line keeps its lace shape, its
                    // extent and its motion, read at the art cell's centre; its coverage is drawn in flat tones
                    // chosen by a hard threshold, so each lace stroke is a continuous run of whole art pixels.
                    if (_ShoreFoamTones >= 0.5)
                        foamCoverage = ShoreToneHard(foamCoverage);
                    // The one colour walk at the line's own age (FoamAgedColor, the wake's, caps' and surf's
                    // walk); at _FoamSheetShore.x = 0 it returns _FoamColor, the older flat white, bit-exact.
                    float3 fringeFoam = FoamAgedColor(fringeAge01, _FoamColor.rgb, _FoamSheetShore.x, col.rgb);
                    col.rgb = lerp(col.rgb, fringeFoam, foamCoverage * _FoamColor.a);
                    col.a = max(col.a, foamCoverage * _FoamColor.a);
                }
                }   // NOT WORKED OUT WHERE NONE OF IT IS LEFT

                if (_HHCurlEnabled > 0.5)
                {
                    // ADR 0040 B2: a live curl (CurlingBreakerPasses) carries the lip and barrel under its mask.
                    float2 curlUV = IN.positionCS.xy * _HHCurlHandoffScaleBias.xy + _HHCurlHandoffScaleBias.zw;
                    float curlCover = saturate(SAMPLE_TEXTURE2D_LOD(_HHCurlHandoffTex,
                        sampler_HHCurlHandoffTex, curlUV, 0).r);
                    surfLip *= 1.0 - curlCover;
                    surfBarrel *= 1.0 - curlCover;
                }
                // ---- BREAKING WAVES (ADR 0040): draw the surf the block above resolved -------------
                // Owner, 2026-08-27: "our waves are missing something. i want them to be even more
                // physics based." Nothing here decides WHERE the surf is — the painted seabed and the
                // tide do, through the contour solved on the sim tick. This only dresses it.
                //
                // The band is brightest AT the break line and thins shoreward as the bore ages, which is
                // a spilling breaker: the crest crumbles white at the top and runs in as whitewater. The
                // plunging anatomy (the lip thrown forward, the barrel, the pocket) is the second drop.
                //
                // The WIDTH is not a knob, deliberately (owner ruling 2026-08-28: "leave it — the
                // bathymetry decides"). It is the depth band divided by the local slope, so a gentle
                // shoal gets wide surf and a steep edge gets a thin line, and that difference is
                // information the player can read straight off the water.
                //
                // Glass stays sacred: _BreakerOuter.w is 0 on a dead-calm sea, so surfCover is 0 and this
                // is one compare and out — no taps, no cost, no surf.
                // The old sheet resets across a whole tap at the crest. Let its passing lip finish
                // over the sheet build interval, at the ordinary cap. Never hold it up for the entire
                // sweep delay, which painted a second solid band across shallow bars.
                // Twin: WaterSurface.ShoreSurfLipCarry01. leftFoamAgeS is seconds since this crest, on the bent march.
                bool lipOnly = lipTravel > 0.0 && surfCover <= 0.001 && surfBarrel <= 0.001
                            && surfFrontAgeS < 0.0 && leftFoamAgeS < _SurfSheetBuildSeconds;
                if (lipOnly)
                {
                    surfLip *= lipTravel * (1.0 - smoothstep(0.0, _SurfSheetBuildSeconds, leftFoamAgeS));
                    surfFresh = 0.0;
                }
                if (surfCover > 0.001 || surfBarrel > 0.001 || (lipOnly && surfLip > 0.001))
                {
                    float strength = saturate(_SurfStrength);

                    // ---- ONE FOAM LANGUAGE (register row 2) ---------------------------------------
                    // Owner, 2026-08-27: foam should churn *"through different shades of blue, distort
                    // and fade into the ambient ocean over time."* The wake buffer has walked that ramp
                    // since #665 and the caps since #719; the surf composited a flat _SurfColor — (1,1,1)
                    // on all nine materials, a NEUTRAL white no preset has ever moved — and stayed that
                    // white out to its dying edge. Two foam languages meeting at a seam, which is exactly
                    // what the register's row 2 says the plates show.
                    //
                    // THE AGE IS THE ENERGY, READ BEFORE ANYTHING CONSUMES IT. surfAlive is
                    // exp(-(marched metres / sqrt(g*d)) / tau) — a smooth, strictly decreasing function of
                    // the march's own geometry, taken here BEFORE the density lift, the metaball threshold
                    // and the posterize that the coverage goes through. That ordering is the whole of the
                    // decaying-quantity law (#665): saturation destroys ordering, thresholding destroys
                    // range, quantization destroys resolution — and none of the three is upstream of this
                    // read. BreakerWhitewaterAgeMeasurementTests measures what the band actually spans
                    // rather than asserting that it must.
                    //
                    // The LIP is composed at age 0 on purpose: it is the crest that has this instant
                    // pitched forward, the newest water in the frame. So it stops being its own pure white
                    // and becomes the sea's own foam anchor — the brightest thing in the surf still, but
                    // the brightest thing in THIS sea. The BARREL is untouched: it is a hollow, a shadow
                    // in the water, not foam, and it has no age to walk.
                    //
                    // Each walk is chosen AT its own composite, on col.rgb there (W4-1 C2): the whitewater
                    // ends on the water the barrel has shaded, the lip on the whitewater it is thrown over.
                    float surfAge01 = saturate(1.0 - surfAlive);

                    // THE BREAKER'S ANATOMY STAYS IN THE WATER (v7, the editor look of 11-15). A beach pixel reads
                    // the surf at its own WATERLINE point (the surf block), so every pixel of the wash inherited
                    // the waterline's lip and barrel. On a steep plunging shore (the NMC gravel) the lip band
                    // reaches the waterline, so the whole run-up wore the lip at its top band: an opaque white
                    // slab 3-4 m deep, its sparse dots the 4x4 Bayer cells of SurfBandValue one band down (16 px
                    // apart at 96 px/m). The lip and the barrel are a crest pitching over water; the sand gets
                    // the wash. They give way over _WashAnatomyFade metres of level above the still line.
                    // Twin: WaterSurface.WashBeachShare01.
                    float washBeach = saturate(washPresence) * saturate(-depth / max(_WashAnatomyFade, 1e-3));
                    surfBarrel *= 1.0 - washBeach;
                    surfLip    *= 1.0 - washBeach;
                    // The strip on the sand ends in the same lobes, not on one level: only ever sooner.
                    if (lipStand01 > 0.0) surfLip *= saturate(1.0 - 1.5 * lipStand01 * washBeach);
                    float3 washUnder = col.rgb;   // the ground as the wash finds it, for the cap below
                    // v8: the shore surf's share (0 on open water and behind a bar: every line below is then the
                    // open breaker's, bit for bit). washThin: where the wash's smooth, unbanded language is drawn.
                    float shoreSurf = surfShore * saturate(washPresence);
                    // The one surf look: the band stands seaward of the beach's reach, where washPresence is 0, so the
                    // floor is not gated on it (that gate left the band the open breaker's opaque, uncapped sheet).
                    shoreSurf = max(shoreSurf, surfLook * saturate(_SurfShoreLook));   // floor 0 = bit-exact
                    float washThin = max(saturate(washOnSand), shoreSurf);
                    float surfCoverDrawn = lerp(surfCover, surfCoverShore, shoreSurf);

                    // THE BARREL FIRST, under everything: it is a hollow in the water, so it shades the
                    // sea itself before any foam is laid on top. Drawn as a colour rather than a
                    // brightness scale so it stays inside the ADR 0015 water grade like every other
                    // layer here.
                    float barrelV = saturate(surfBarrel * saturate(_SurfBarrelShade));
                    float barrel = lerp(SurfBandValue(barrelV, washThin > 0.001 ? 0.5 : bay), barrelV, washThin) * strength;
                    // Inside the wash the hollow is drawn in the shore's flat tones, never a smooth ramp.
                    float barrelCeil = strength * saturate(_SurfBarrelShade);
                    if (washThin > 0.001) barrel = WashSurfTone(barrel, barrelCeil, barrelCeil);
                    // The hollow is ITS OWN WATER, darkened: _SurfBarrelBodyShare of its colour comes from the
                    // water under it (at _SurfBarrelBodyDark of its brightness) and the rest from the fixed
                    // _SurfBarrelColor, so a warm evening sea shades into a warm hollow rather than a cold blue
                    // band. 0 = the fixed colour alone, as before.
                    float3 barrelTone = lerp(_SurfBarrelColor.rgb, col.rgb * saturate(_SurfBarrelBodyDark), saturate(_SurfBarrelBodyShare));
                    col.rgb = lerp(col.rgb, barrelTone, barrel * _SurfBarrelColor.a);

                    // THE WHITEWATER: the sheet, pocket-boosted where it is young and violent.
                    // On the run-up wash: hard bands (no Bayer checker) at the wash's own opacity.
                    // v4: inside the wash the sheet is SMOOTH, not hard bands either - the bands drew each bore's
                    // aging sheet as a hard-edged patch racing along the shore; smooth, it thins where it lies.
                    // THE ONE FOAM SHEET (2026-11-19): the whitewater's amount takes the sheet's lace, tear (at
                    // the surf's own age, so old whitewater breaks into drifting lace like an old wake) and bands
                    // wherever it is not the wash's smooth sheet. _FoamSheetCaps.z = 0 is the surf's own bands.
                    float surfBay = washThin > 0.001 ? 0.5 : bay;
                    float surfSheetBay = washThin > 0.001 ? 0.5 : sheetBay;   // the sheet's band edges
                    float surfTorn = _FoamSheetCaps.z > 0.001 ? FoamSheetLace(worldXY) : 0.5;
                    // Beside a beach the breaker's lace reads fainter by the shore share, like the wash's
                    // (_ShoreLaceContrast; its size is left alone so the pattern does not warp across the share).
                    if (surfLook > 0.0) surfTorn = 0.5 + (surfTorn - 0.5) * lerp(1.0, saturate(_ShoreLaceContrast), surfLook);
                    float surfBanded = FoamSheetJoin(SurfBandValue(surfCoverDrawn, surfBay), surfCoverDrawn * _FoamSheetCaps.w,
                                                     surfAge01, surfTorn, surfSheetBay, _FoamSheetCaps.z);
                    // THE WASH JOINS THE SHEET TOO (the owner, 11-19: "Yes, unify surf"): the run-up's smooth
                    // sheet takes the same lace, tear, threshold and bands, aged by the surf's own age and
                    // older still as it drains back down the sand, so the swash is the same foam as the wake
                    // and the line. _FoamSheetWash.x = 0 is the older smooth sheet, bit-exact.
                    float washAge01 = surfAge01;
                    float washTorn = 0.5;
                    if (_FoamSheetWash.x > 0.001)
                    {
                        washAge01 = saturate(surfAge01 + _FoamSheetWash.z * BeachSwashBackwash01(worldXY, depthC, t));
                        washTorn = FoamSheetShoreLace(worldXY);
                    }
                    float lipLace = washTorn;
                    if (drainShare > 0.0)
                        washTorn = lerp(washTorn, 0.5 + (drainField - 0.5) * saturate(_ShoreLaceContrast), drainShare);
                    float washSheet = FoamSheetJoin(saturate(surfCoverDrawn), surfCoverDrawn * _FoamSheetWash.y,
                                                    washAge01, washTorn, surfSheetBay, _FoamSheetWash.x);
                    float cover = lerp(surfBanded, washSheet,
                                       washThin) * strength
                                * lerp(1.0, saturate(_WashSheetOpacity), saturate(washOnSand));
                    // THE SHORE SURF BY AGE, in the water only (the run-up on the sand is the wash's own): the sheet's
                    // weight takes its aged share before the tone ladder, so the lip keeps the top tone and the sheet
                    // behind it steps down and drains. x 0 = bit-exact (the share is never read).
                    if (_SurfShoreAge.x > 0.0) cover *= lerp(1.0, surfAgedShare, shoreSurf * (1.0 - washBeach));
                    // The sheet's openings, growing with its age (_SurfShoreOpen.y 0 = untouched, bit-exact).
                    if (_SurfShoreOpen.y > 0.0) cover *= lerp(1.0, surfSheetOpen, shoreSurf * (1.0 - washBeach));
                    // In the wash: read against its smooth ceiling, laid at a stepped one (the sand's opacity on
                    // the sand, the full sheet off it), so the sheet is flat tones and its edge is a step.
                    if (washThin > 0.001)
                        cover = WashSurfTone(cover, strength * lerp(1.0, saturate(_WashSheetOpacity), saturate(washOnSand)),
                                             strength * (washOnSand >= 0.5 ? saturate(_WashSheetOpacity) : 1.0));
                    // Mid-tide: tone rounding and the lip floor used to fill each other's gaps.
                    // Cut the two layers on the same churn, after rounding. The deposited
                    // foam retains its own clock and openings. Leave sand and shallow bars alone.
                    float brokenCover = 1.0;
                    if (_SurfUndertone.x > 0.0 && surfShoreX >= _SurfJoin.x && surfBank < 0.5
                        && lipTravel > 0.0 && _SurfShoreOpen.y > 0.0)
                    {
                        float field = lerp(surfOpenField, drainField, saturate(_SurfUndertone.w));
                        // The holes shrink to nothing up a shallow bank, and their rim is one flat tone.
                        float bankOpen = 1.0 - saturate(2.0 * surfBank);
                        float cut = (_SurfUndertone.x + _SurfUndertone.y * surfLipBehind) * bankOpen;
                        float edge = field >= cut + _SurfUndertone.z * bankOpen ? 1.0 : field >= cut ? saturate(_ShoreFoamEdgeTone) : 0.0;
                        brokenCover = lerp(1.0, edge, shoreSurf);
                        cover *= brokenCover;
                    }
                    float3 surfFoam = FoamAgedColor(lerp(surfAge01, washAge01, washThin), _SurfColor.rgb, _SurfAgeStrength, col.rgb);
                    col.rgb = lerp(col.rgb, surfFoam, cover * _SurfColor.a);
                    col.a   = max(col.a, cover * _SurfColor.a);

                    // THE LIP LAST, over the hollow it is throwing across — the brightest thing in the
                    // surf, and the thing that reads as the wave pitching forward.
                    // The lip is the newest foam in the frame: the sheet at age 0 (the lace only, no age tear).
                    float lipBanded = FoamSheetJoin(SurfBandValue(saturate(surfLip), surfBay), surfLip * _FoamSheetCaps.w,
                                                    0.0, surfTorn, surfSheetBay, _FoamSheetCaps.z);
                    washTorn = lipLace;
                    float washLip = FoamSheetJoin(saturate(surfLip), surfLip * _FoamSheetWash.y,
                                                  0.0, washTorn, surfSheetBay, _FoamSheetWash.x);
                    float lip = lerp(lipBanded, washLip, washThin)
                              * strength * lerp(1.0, surfShoreBreak, shoreSurf);
                    // The shore lip torn on its own churn (_SurfShoreLip.y; 0 = untouched, bit-exact).
                    if (_SurfShoreLip.y > 0.0) lip *= lerp(1.0, surfLipTear, shoreSurf);
                    // The lip's openings: small at its leading edge, larger behind (_SurfShoreOpen.y 0 = untouched).
                    if (_SurfShoreOpen.y > 0.0) lip *= lerp(1.0, surfLipOpen, shoreSurf);
                    if (washThin > 0.001) lip = WashSurfTone(lip, strength, strength);
                    // A TEAR IN A WHOLE CREST IS ONE THIN TONE (the beach, 12-25: dark spots with soft, burnt rims in the white
                    // front). The tear is a smooth field, so the ladder above drew every hole as a ring of tones round bare
                    // water. The crest's floor below (ShoreCrestUnderlay) closes such holes, but it stops at the least trace of
                    // a bank, and the last metre of a plain beach reads one: four metres out it is still shallow. Below z of a
                    // bank, a cell under the edge tone takes the thin tone at once, so the crest is white, edge and thin only.
                    // Before the cuts and the lip's drain, which still open it, with hard edges. The same on the sand, which
                    // reads the still line's bank: the lip there wears the same rings, and a hole on the still line would keep
                    // its dark half. A real bank keeps its tears. z 0 = bit-exact. Twin: BeachSurfLookTests.TornLip.
                    if (_SurfShoreLip.z > 0.0 && surfShore > 0.0 && surfBank < _SurfShoreLip.z && _SurfLipTones.y > 0.0
                        && _SurfBeatStrength > 0.001 && washLip > 0.0 && washLip >= _ShoreFoamCut && lip < strength * saturate(_ShoreFoamEdgeTone))
                        lip = strength * min(saturate(_ShoreFoamEdgeTone), saturate(_SurfLipTones.w));
                    // Only limit the thrown white, never refill a tear or cut the swept sheet underneath.
                    // Twin: WaterSurface.ShoreSurfLipTone01. Zero back cut leaves the original lip intact.
                    if (_SurfLipTones.y > 0.0 && _SurfShoreOpen.y > 0.0 && shoreSurf > 0.0 && depth > 0.0)
                    {
                        // A partial tap can hold the entire lip white where it meets the old foam.
                        // Protect the outer tap through the lip centre. Across the next quarter of the lip
                        // let its back take the same cut even where the marched distance drops to zero.
                        // Twins: ShoreSurfJoinBack01 and ShoreSurfJoinTrail01.
                        if (_SurfJoin.w > 0.0 && surfJoinStep > 0.0)
                        {
                            float stepM = max(_BreakerParams.x, 0.05);
                            float trailing = saturate(4.0 * (surfLipBehind - 0.5));
                            float surfJoinBack = saturate(_SurfJoin.w) * surfJoinStep * saturate(surfShoreX / stepM)
                                               * max(saturate(2.0 * ageM / stepM), trailing);
                            surfLipTrail = max(surfLipTrail, surfJoinBack);
                        }
                        float whiteCut = lerp(saturate(_SurfLipTones.x), saturate(_SurfLipTones.y), surfLipTrail);
                        if (surfBankWhite > 0.0) whiteCut = max(whiteCut, surfBankWhite);
                        float edgeTone = saturate(_ShoreFoamEdgeTone);
                        float lipTone = surfOpenField >= whiteCut ? 1.0
                                      : surfOpenField >= whiteCut - saturate(_SurfLipTones.z) ? edgeTone
                                      : min(edgeTone, saturate(_SurfLipTones.w));
                        lip = min(lip, strength * lerp(1.0, lipTone, shoreSurf));
                    }
                    // The projected lip misses the water's trail cut. As the crest passes, its signed
                    // distance falls and surfLipBehind rises even before the swept sheet clock resets.
                    // Carry the cut across the still line only as the last lip fades after a reset.
                    // Twins: WaterSurface.ShoreSurfLipRelease01 and ShoreSurfSandLip01.
                    // The sand's cut used to begin on the still line itself while the wave ran in, so the solid white
                    // ended on that one level contour: a ruled line. Let the cut reach out over the water, whole at the
                    // still line (the join is unmoved) and gone lipStandM metres out, a different reach on each stretch
                    // (WashLipLobes). It is longest under the lip's front and closes in behind it. _SurfEdgeBend.x 0 or
                    // _WashLipLobes.x 0 = no reach, bit for bit. Twins: ShoreSurfLipStandM and ShoreSurfLipStand01.
                    float lipStandM = 0.0;
                    if (lipStand01 > 0.0 && depth > 0.0 && _WashDrainPatches.y > 0.0 && _SurfShoreOpen.y > 0.0
                        && _SurfShoreAge.x > 0.0)
                        lipStandM = 2.0 * _SurfEdgeBend.x * lipStand01 * (1.5 - surfLipBehind);
                    if (_SurfLipDrain.x > 0.0 && lip > 0.0 && shoreSurf > 0.0 && _SurfBeatStrength > 0.001
                        && _WashDrainPatches.z > 0.0 && (depth <= 0.0 || (lipOnly && surfShoreX < _SurfJoin.x
                            && _WashDrainPatches.y > 0.0 && _SurfShoreOpen.y > 0.0 && _SurfShoreAge.x > 0.0)
                            || surfShoreX < lipStandM))
                    {
                        float release = depth <= 0.0 ? 1.0 : smoothstep(0.0, _SurfSheetBuildSeconds, leftFoamAgeS)
                                      * (1.0 - smoothstep(0.0, _SurfJoin.x, surfShoreX));
                        float bareShare = release;
                        // The larger of the two, so nothing jumps as the crest resets and the last carry takes over. The bare
                        // cut gives way sooner than the thin tones: it notches the edge, it opens no dark spots behind it.
                        if (lipStandM > 0.0 && surfShoreX < lipStandM)
                        {
                            float stand = 1.0 - smoothstep(0.0, lipStandM, surfShoreX);
                            release = max(lipOnly ? release : 0.0, stand);
                            bareShare = max(lipOnly ? bareShare : 0.0, stand * stand);
                        }
                        float drainSample = depth <= 0.0 ? WashDrainField(worldXY, t) : drainField;
                        float cut = _SurfLipDrain.x + max(_SurfLipDrain.y, 0.0) * surfLipBehind
                                  + max(_SurfLipDrain.z, 0.0) * washBeach;
                        float edge = saturate(_SurfLipDrain.w);
                        float sandTone = release < 1.0 && drainSample >= release ? 1.0
                                       : drainSample < bareShare * cut ? 0.0
                                       : drainSample < release * (cut + saturate(_SurfLipTones.z))
                                       ? min(edge, saturate(_SurfLipTones.w)) : edge;
                        lip = min(lip, strength * sandTone);
                    }
                    // Hold a thin tone inside the crest where the break and the openings both cut out.
                    // Use the same sheet as the visible lip. Leave its fading back and bank tears alone.
                    // Twin: ShoreCrestUnderlay.
                    if (_SurfContrast.w > 0.0 && surfShore > 0.0 && surfBank <= 0.0 && _SurfLipTones.y > 0.0
                        && _SurfBeatStrength > 0.001 && washLip > 0.0 && washLip >= _ShoreFoamCut)
                    {
                        lip = max(lip, strength * saturate(_SurfContrast.w) * saturate(_SurfLipTones.w));
                        // Give the moving crest a solid body. Keep its white cut, banks and sand carry intact.
                        // Twin: WaterSurface.ShoreArrivalLip.
                        if (_SurfArrivalCover > 0.0 && lipTravel > 0.0 && surfShoreX >= _SurfJoin.x)
                        {
                            // As the body approaches the edge tone, keep a step up to the torn rim.
                            float body = saturate(_SurfArrivalCover);
                            float rim = body + saturate(_ShoreFoamEdgeTone) - saturate(_SurfLipTones.w);
                            if (lip >= strength * saturate(_ShoreFoamEdgeTone))
                                body = max(body, min(rim, saturate(_WashMaxCover)));
                            lip = max(lip, strength * body);
                        }
                    }
                    // Let old foam through the back of the travelling lip across the first march step.
                    // The drain patches choose where the white ends. Keep the leading edge and sand intact.
                    // Twins: ShoreOverlapCut01 and ShoreOverlapLip. The reach matches ShoreResidueReachM below.
                    if (_SurfOverlap.x > 0.0 && surfJoinStep > 0.0 && lip > 0.0 && lipTravel > 0.0
                        && _WashDrainPatches.y > 0.0 && _WashDrainPatches.z > 0.0 && _SurfShoreAge.x > 0.0)
                    {
                        float trail = smoothstep(_SurfOverlap.y, max(_SurfOverlap.z, _SurfOverlap.y + 1e-3), surfLipBehind);
                        float water = smoothstep(0.0, max(_BreakerParams.x, 0.05), surfShoreX);
                        float cut = saturate(_SurfOverlap.x * surfJoinStep * trail * surfBore * water);
                        if (drainField < cut && _SurfShoreResidue.z > 0.0 && _SurfShoreLook > 0.0)
                        {
                            float reach = _SurfShoreResidue.z * saturate(_SurfJoin.z) * surfJoinStep * surfOpenField;
                            float2 depositXY = worldXY - groundDir * (reach * saturate(_SurfShoreLook));
                            overlapCover = WashResidueCoverage(depositXY, overlapFresh);
                            float deposited = ShoreDepositShare01(overlapFresh);
                            if (overlapCover >= saturate(_WakeFoamStrength) * saturate(_ShoreFoamEdgeCut) && drainField < cut * deposited)
                                lip = min(lip, strength * (deposited >= 0.5 ? 0.0 : saturate(_SurfLipTones.w))); // Fixed midpoint of the freshness share, set by rounding to the nearest tone.
                        }
                    }
                    lip *= brokenCover;
                    lip *= crestKeep;   // the leading edge's bites, out of the crest alone
                    float3 lipFoam = FoamAgedColor(0.0, _SurfLipColor.rgb, _SurfAgeStrength, col.rgb);
                    col.rgb = lerp(col.rgb, lipFoam, lip * _SurfLipColor.a);
                    col.a   = max(col.a, lip * _SurfLipColor.a);

                    // THE CAP: on the sand the surf's layers together never hide more than _WashMaxCover of the
                    // ground, whatever the sheet, the pocket boost or a stray band reads at a peak. The heaviest
                    // layer's weight is scaled down to the cap (the line, laid next, is the wash's one stroke
                    // and is not capped). Twin: WaterSurface.WashCapScale.
                    float washHeaviest = max(cover * _SurfColor.a, max(lip * _SurfLipColor.a, barrel * _SurfBarrelColor.a));
                    float washCapScale = washHeaviest > saturate(_WashMaxCover)
                                       ? saturate(_WashMaxCover) / max(washHeaviest, 1e-4) : 1.0;
                    // The fresh lip may be brighter than the cap: up to _SurfShoreAge.z by how fresh the shore surf is.
                    // z 0 (or no fresh surf) = the cap above, bit-exact. Twin: WaterSurface.ShoreSurfFreshCap.
                    if (_SurfShoreAge.z > 0.0 && surfFresh * shoreSurf > 0.0)
                    {
                        float freshCap = lerp(saturate(_WashMaxCover), max(saturate(_SurfShoreAge.z), saturate(_WashMaxCover)),
                                              saturate(surfFresh * shoreSurf));
                        washCapScale = washHeaviest > freshCap ? freshCap / max(washHeaviest, 1e-4) : 1.0;
                    }
                    // The travelling lip can still be white after the swept sheet starts ageing.
                    // Lift only its surviving top tone. Twin: ShoreCrestCapScale.
                    if (_SurfContrast.z > 0.0 && lipTravel > 0.0 && surfShore > 0.0 && surfBank <= 0.0
                        && lip >= strength && lip * _SurfLipColor.a > 0.0)
                    {
                        // Let the brightest patches meet the sand at different points on the join.
                        float cut = saturate(_ShoreFoamCut - surfShoreX / max(_SurfJoin.x, 1e-3));
                        if (surfOpenField >= cut)
                            washCapScale = max(washCapScale, saturate(_SurfContrast.z / max(washHeaviest, 1e-4)));
                    }
                    // v8: the shore surf in the water wears the same cap, so the sea reads through its foam too.
                    col.rgb = lerp(washUnder, col.rgb, raftKeep);
                    col.rgb = lerp(washUnder, col.rgb, lerp(1.0, washCapScale, max(washBeach, shoreSurf)));
                    surfJoinLip = lip * _SurfLipColor.a * lerp(1.0, washCapScale, max(washBeach, shoreSurf));
                }
                // THE WASH'S LEADING LINE: the one foam stroke on the run-up's edge, in the fringe's colour.
                // THE LIP IS THE ONE FOAM (the owner's ruling of 11-19: one foam look): with a lip age published
                // the line's presence is drawn through the sheet's own lace, age tear, threshold and bands, aged
                // _ShoreWashLip.y at rest and older by _ShoreWashLip.z on the backwash, so it breaks along its
                // length, whole as the wash runs up and torn as it draws back, and it takes the one colour walk
                // (FoamAgedColor at the shore line's strength), so it is lit like the foam beside it. Both 0 =
                // the solid line in _FoamColor, bit-exact. Twin: BreakerMath.WashLipAge01.
                // A straight beach has equal heights along the tangent, even on a steep slope.
                // Where the contour turns away, thin the stroke and drop the sharpest tips.
                // Only the line already drawn can lose cover. Twin: WaterSurface.WashBendCap01.
                float washBendCap = 1.0;
                if (_WashBend.x > 0.0 && washLine > 0.0)
                {
                    float2 along = float2(-groundDir.y, groundDir.x) * _WashBend.x;
                    float leftRise = abs(SeabedElevation(worldXY + warp - along) - elevation);
                    float rightRise = abs(SeabedElevation(worldXY + warp + along) - elevation);
                    float turn = max(leftRise, rightRise) / max(_WashBend.x * max(shoreSlope, saturate(_ShoreSlopeFloor)), 1e-3);
                    washBendCap = turn < _WashBend.y ? 1.0 : turn < _WashBend.z ? saturate(_WashBend.w) : 0.0;
                    // Peel the seaward side off the stroke as it approaches a tight bend.
                    if (_SurfBankTaper.w > 0.0 && washBendCap > 0.0 && _WashBend.z > _SurfBankTaper.w)
                    {
                        // Look one more span along the tangent on either side for an approaching corner.
                        float farLeft = abs(SeabedElevation(worldXY + warp - 2.0 * along) - elevation);
                        float farRight = abs(SeabedElevation(worldXY + warp + 2.0 * along) - elevation);
                        float farTurn = max(farLeft, farRight) / max(2.0 * _WashBend.x * max(shoreSlope, saturate(_ShoreSlopeFloor)), 1e-3);
                        float remaining = saturate((_WashBend.z - max(turn, farTurn)) / (_WashBend.z - _SurfBankTaper.w));
                        if (remaining < 1.0)
                        {
                            if (washAcross >= remaining) washBendCap = 0.0;
                            else if (washAcross >= remaining * remaining) washBendCap = min(washBendCap, saturate(_ShoreFoamEdgeTone));
                        }
                    }
                    washLine = min(washLine, washBendCap);
                }
                // Keep short white cores inside the surviving stroke. The cut rises across
                // the line so each end tapers. Use the live wash here, never on the dry sand.
                bool highWhite = false;
                if (highWash > 0.0 && washLine > 0.0 && washLipSheet && _WashHighWater.w > 0.0)
                {
                    // Take the mean of the fixed sand patch and the live drain field.
                    float contact = 0.5 * (sandPatch + WashDrainField(worldXY, t));
                    highWhite = contact >= lerp(1.0, _WashHighWater.w, highWash) + washAcross * _ShoreFoamEdgeCut;
                }
                float3 washLineColor = _FoamColor.rgb;
                if (washLine > 0.0 && washLipSheet)
                {
                    float washLipAge01 = saturate(saturate(_ShoreWashLip.y)
                                                  + saturate(_ShoreWashLip.z) * BeachSwashBackwash01(worldXY, depthC, t));
                    // THE LIP OVER STILL WATER (the bar head, the owner's word of 11-23: "it can be stronger wash
                    // lip"): where the shore rises steeply the lip's width reaches past the film onto full water,
                    // and an aged lip walks onto the colour of that water, so on a shore no bore runs up it was all
                    // but gone. There it reads younger by _ShoreThinEdge.z of its age, scaled by how far past the
                    // film it lies and by the share of the edge no bore holds. A flat (the lip stays in the film)
                    // and a bore's run-up keep their age. 0 = the age above, bit-exact.
                    // Twins: BreakerMath.WashLipOverWater01 / WashLipStillAge01.
                    washLipAge01 *= 1.0 - saturate(_ShoreThinEdge.z)
                                        * smoothstep(washLipInset, max(max(_ShoreThinEdge.y, 0.0), washLipInset + 1e-4), washEdgeQ)
                                        * (1.0 - saturate(boreEdgeBlend));
                    if (highWhite) washLipAge01 = min(washLipAge01, saturate(_WakeFoamWhiteHold));
                    washLine = saturate(_WashLineOpacity)
                             * FoamSheetCover(FoamSheetTear(washOnSand, washLipLace, washLipAge01, 0.0), sheetBay);
                    if (washBendCap < 1.0) washLine = min(washLine, washBendCap);
                    washLineColor = FoamAgedColor(washLipAge01, _FoamColor.rgb, _FoamSheetShore.x, col.rgb);
                }
                col.rgb = lerp(col.rgb, washLineColor, washLine);
                col.a   = max(col.a, washLine);
                if (leftFoamOnly)
                {
                    // In the film's bare row the next wave's sheet may already lie: keep the heavier of the two.
                    float leftW = leftFoamA * _SurfColor.a;
                    if (washEdgeQ < 0.0 || leftW >= col.a) { col.rgb = _SurfColor.rgb; col.a = leftW; }
                    else leftFoamOnly = false;
                }
                else if (leftCarryA > 0.0)
                {
                    // The carried foam under the new run-up: laid where the new sheet is thinner than it, in the
                    // same flat tone, so the old crest's foam drains on beneath the new one instead of vanishing.
                    float carryW = leftCarryA * _SurfColor.a;
                    float carryOver = saturate((carryW - col.a) / max(1.0 - col.a, 1e-3));
                    col.rgb = lerp(col.rgb, _SurfColor.rgb, carryOver);
                    col.a   = max(col.a, carryW);
                }

                // Whitecaps out on open water when it's rough (wind-driven). WIND-STREAKED + swell-coupled:
                // the speckle is sampled on a coord COMPRESSED perpendicular to the wind, so features
                // ELONGATE into long thin streaks ALONG the wind (wind rows) instead of round speckle; it
                // drifts WITH the body (the foam drift blend, not a counter-scroll); and it is preferentially
                // placed on the swell CRESTS so the foam rides the rolling swell. All col.rgb-only dressing.
                // Every cap below ends in saturate(dt): where the depth key is 0 none can draw, so none is worked out.
                // NOR WHERE NONE CAN PASS THE SHEET. With the caps all in the one foam sheet (_FoamSheetCaps.x 1) a cap
                // at or under its threshold draws exactly nothing. The most a whole cap can hand it is the wave gate
                // times the depth key times capLift: the clumps raise it by a quarter of their strength at most, the
                // sheet's amount scales it, and every other step only takes away. So a sea near glass, and the thin
                // water at the edge, have no caps to work out at all.
                bool capsAllSheet = _FoamSheetCaps.x >= 1.0;
                float capLift = (1.0 + 0.25 * saturate(_FoamClumpStrength)) * max(_FoamSheetCaps.y, 0.0);
                float capMost = smoothstep(_WhitecapOnsetAmp * 0.1, max(_WhitecapOnsetAmp, 1e-3), _WaveFieldParams.z)
                              * saturate(dt) * capLift;
                bool capsDraw = _Roughness > 0.01 && dt > 0.0
                             && (!trainsLive || !capsAllSheet || capMost > saturate(_WakeFoamThreshold));
                // THE PINCH IS ASKED FIRST. A wind at or under _CapCrest.z breaks no crest (`on` is 0 in CapOnCrest and
                // CapLip), which leaves the pinch foam alone: where that is too faint too, the rest is not worked out.
                float capPinch = 0.0;
                [branch] if (capsDraw && trainsLive && _FoamConvergenceStrength > 0.001)
                    capPinch = WavePinch01(worldXY, waveFreqScale, waveFetchFactors)
                             * saturate(_FoamConvergenceStrength);
                capsDraw = capsDraw && (!trainsLive || !capsAllSheet || _CapCrest.x < 1.0
                                        || saturate(_Roughness) > _CapCrest.z
                                        || capPinch * capMost > saturate(_WakeFoamThreshold));
                [branch] if (capsDraw)
                {
                    // wind-aligned anisotropic basis: keep the along-wind axis, COMPRESS the cross-wind axis
                    // by _FoamStreakStretch so a round noise cell reads as a streak stretched down the wind.
                    float2 wdir   = normalize(_WindDir.xy + float2(0, 1e-4));
                    float2 wperp  = float2(-wdir.y, wdir.x);
                    float2 capDrift = FoamDriftDir(worldXY, depth) * (_Flow * t);
                    float2 wp = worldXY + capDrift;
                    float stretch = max(_FoamStreakStretch, 1.0);
                    // project onto the wind basis: along-wind unchanged, cross-wind multiplied (compressed UV).
                    // The drift is folded into wp here, so the field both EVOLVES and travels along the wind/current.
                    float2 aniso = float2(dot(wp, wdir), dot(wp, wperp) * stretch);
                    // LIVING whitecaps: the cap field now EVOLVES IN PLACE (the boil) instead of one ValueNoise
                    // that only TRANSLATED — that fixed-shape sliding stamp was exactly the "repeating pattern /
                    // shapes never change" the owner saw. Built on the wind-streaked aniso coord so the streaks
                    // are preserved while the whitecaps morph (appear/grow/drift/shrink/vanish). drift=0 here
                    // because it is already baked into wp above (avoids double-drifting the coord).
                    // ADR 0027 #4: the cap field's blob scale follows the surface band's effective
                    // frequency (BandFreq) — storm foam blobs grow with the same growing sea.
                    float cap = EvolvingField(aniso, float2(0, 0), BandFreq(_NoiseScale) * 3.0 * _FoamBlobScale,
                                              _FoamEvolveSpeed, t);
                    // SHORE WHITECAPS: inside the shore band, blob by blob, the cap streaks swing from the wind
                    // onto the turned crest line (the same field in the two fixed crest bases either side of the
                    // shore's direction) and fewer caps stay as the water shallows (capKeep, applied with the seam
                    // fade below). Share 0 and keep 1 leave the caps exactly as before.
                    float capKeep;
                    float2 capOffshore;
                    float capTurn = ShoreCapShare(worldXY, capKeep, capOffshore);
                    [branch] if (capTurn > 0.0)
                    {
                        float2 cn0, cn1;
                        float cw;
                        ShoreCapBins(capOffshore, cn0, cn1, cw);
                        float capFreq = BandFreq(_NoiseScale) * 3.0 * _FoamBlobScale;
                        float c0 = EvolvingField(float2(dot(wp, float2(-cn0.y, cn0.x)), dot(wp, cn0) * stretch),
                                                 float2(0, 0), capFreq, _FoamEvolveSpeed, t);
                        float c1 = EvolvingField(float2(dot(wp, float2(-cn1.y, cn1.x)), dot(wp, cn1) * stretch),
                                                 float2(0, 0), capFreq, _FoamEvolveSpeed, t);
                        float capCrest = lerp(c0, c1, ShoreCapDissolve(ShoreCapNoise(worldXY, 41.7), cw));
                        cap = lerp(cap, capCrest, ShoreCapDissolve(ShoreCapNoise(worldXY, 17.3), capTurn));
                    }
                    // SOFT-THRESHOLD (metaball merge/separate) instead of the hard step(): smoothstep around a
                    // threshold lowered by wind (rougher => more sea is above the threshold => more caps). As the
                    // evolving field's maxima rise toward each other the valley crosses (thr - soft) and caps
                    // MERGE; when it dips they SEPARATE and fade — organic whitecaps, not a sliding speckle grid.
                    float capThr  = saturate(_FoamThreshold - _Roughness * 0.25);
                    float capSoft = max(_FoamThresholdSoft, 1e-3);
                    // the MILKY soft coverage (the #101 metaball look): the merge/separate band, kept as the
                    // light/dissipating end. The SOLID core (below) lifts it to dense white on the breaking crest.
                    float capMilky = smoothstep(capThr - capSoft, capThr + capSoft, cap);
                #if defined(_USE_WHITECAPTEX)
                    // Painted whitecap STAMP SHEET (white-on-transparent) drifted WITH the body (the foam
                    // drift blend, not a fixed current scroll). Routed through UntileSampleW (like the other
                    // painted slots) so what remains of the sheet's repeat stops reading — dialed by
                    // _UntileStrength, kept pixel-snapped (PaintUV inside). Sampled ONCE here; each path
                    // below folds it in.
                    // ⚠️ _WhitecapTexScale, NOT _PaintScale: this slot PLACES the caps, so its repeat period
                    // IS the whitecap lattice the owner saw. See the property's note — the sheet is 4x the
                    // old tile in each axis at 1/4 the scale, so the mark's size, coverage and pixel grid are
                    // unchanged and only the periodicity is gone. Untiling never fixed this and never could.
                    // Read only while its strength is up: at 0 both paths below lerp it away whole.
                    float capPat = 0.0;
                    [branch] if (_WhitecapTexStrength != 0.0)
                    {
                        half4 capSample = UntileSampleW(TEXTURE2D_ARGS(_WhitecapTex, sampler_WhitecapTex),
                                              worldXY, _WhitecapTexScale, capDrift, _UntileStrength);
                        capPat = max(capSample.a, dot(capSample.rgb, float3(0.299, 0.587, 0.114)));
                    }
                #endif
                    // SWELL-CREST GATE: lift the caps toward the swell crests so the foam rides the swell
                    // instead of speckling evenly. _FoamCrestGate dials it (0 = even, 1 = crest-only). With
                    // live trains, swellCrest IS the real advancing crest, so the tuned value now reads as
                    // "how tightly the foam hugs the moving crest" — the same knob, a truer crest.
                    float crestGate = lerp(1.0, swellCrest, saturate(_FoamCrestGate));
                    float capDens = FoamDensity();
                    // peak opacity ceiling for a NEWBORN cap (replaces the old hard 0.6); the milky residual
                    // sits below it.
                    float capPeak = saturate(_WhitecapPeakDensity);

                    float capOpacity;
                    // 0 = a fresh break (white), 1 = milky residual (walked toward the palette's blues).
                    // Stays 0 on the LEGACY path below: that branch is the no-trains fallback for edit
                    // mode and bare art scenes, deliberately kept at the pre-B1 look, and it has no
                    // lifecycle pair to read an age from.
                    float capAge01 = 0.0;
                    if (trainsLive)
                    {
                        // ==== ADR 0018 B1 — WHITECAPS RIDE REAL CRESTS (the "foggy white soup" fix) ===========
                        // The LIFECYCLE places the foam on the advancing wave — FORMS on the front face as the
                        // crest builds, BREAKS crisp and bright at the tip, FADES to milky residual behind —
                        // and the evolving wind-streaked cap field TEXTURES it (patches along the crest line;
                        // the aniso coord above streaks the residual downwind — _FoamStreakStretch, reused).
                        // Because the crests ADVANCE (they ride the published trains), the foam visibly
                        // TRAVELS with the wave. Nothing here is a field-wide veil: every term is keyed to the
                        // crest's position and life, which is exactly what kills the static-soup read.
                        // The cap field TEXTURE source; the painted slot replaces it at its blend strength.
                        float capField = cap;
                    #if defined(_USE_WHITECAPTEX)
                        capField = lerp(capField, capPat, _WhitecapTexStrength);
                    #endif
                        float capMilkyT = smoothstep(capThr - capSoft, capThr + capSoft, capField);
                        float capCoreT  = SolidCore(capField, capThr, capDens);  // the dense, crisp-edged heart
                        float breakCore;
                        float residualLife;
                        WhitecapLifecycleWave(waveCrest, wavePrimCos, capDens, breakCore, residualLife);
                        // THE CAP'S AGE, out of the lifecycle's own two ends: where the break dominates the
                        // foam is new and white, where only the residual is left it has been on the water a
                        // while. Nothing accumulated and nothing re-derived — the two numbers the lifecycle
                        // already returns ARE the age (the decaying-quantity law: read it from geometry).
                        capAge01 = residualLife / max(breakCore + residualLife, 1e-4);
                        // sea-state coupling THROUGH THE TRAINS' AMPLITUDES: full caps by _WhitecapOnsetAmp of
                        // total amplitude, first foam from ~10% of it. Glass = zero amplitude = zero foam,
                        // automatically (and crestF is already exactly 0 on a dead-glass sea).
                        float waveGate = smoothstep(_WhitecapOnsetAmp * 0.1, max(_WhitecapOnsetAmp, 1e-3),
                                                    _WaveFieldParams.z);
                        // BREAK: bright and crisp on the crest tip — the solid core's tight edge over the
                        // pixelized field reads as pixel-art foam edges, not soft alpha fog.
                        // ==== ENVELOPE SALIENCE (ADR 0023 phase 2 step 2 — retire the uniform speckle) ====
                        // Yesterday every local crest tip earned the same dense core, which is exactly what
                        // hid the big one (the spike's control image). The SOLID core is now RESERVED for
                        // near-envelope crests: waveCrest (the sharpened crest factor — already
                        // height/envelope) gates it at the spike-tuned threshold (0.62) — hard past the
                        // solid margin, Bayer-dithered across the fringe (edges only, the style law), zero
                        // below. Ordinary chop keeps only the thin milky residual streaks (milkyPart below,
                        // itself already envelope-keyed through crestF). _CapSalienceStrength 0 restores the
                        // legacy even salience EXACTLY.
                        float envGate = CapEnvelopeGate(waveCrest, _CapEnvelopeThreshold, _CapSolidMargin,
                                                        _CapDitherBand, bay);
                        float solidPart = capCoreT * breakCore * capPeak
                                          * lerp(1.0, envGate, saturate(_CapSalienceStrength));
                        // RESIDUAL: milky, trailing BEHIND the crest, streaked downwind by the aniso coord.
                        float milkyPart = capMilkyT * residualLife * lerp(0.45, capPeak, capDens);
                        // ---- ADR 0027 #3: CONVERGENCE (Jacobian) FOAM — an ADDITIONAL placement driver
                        // ALONGSIDE the crest-keyed lifecycle, never replacing it. Where crossing trains
                        // PINCH the surface (J < 1) foam may now appear even off the primary crest — the
                        // confused-sea read the tall-wave-only gate could not produce. Four taps of the
                        // SAME WaveFieldSample (at the same waveFreqScale, each on the pixelized world
                        // grid) central-difference the field's ANALYTIC slope into the three second
                        // derivatives; ConvergenceGate (C#-twinned by WaterFoam.Convergence) turns them
                        // into the 0..1 pinch term. The term is TEXTURED by the same thresholded cap
                        // field (capMilkyT — already banded/dithered), so it feeds the existing foam
                        // threshold and inherits the existing quantization (no new one). Still inside
                        // waveGate (glass = zero foam) and the shore fade below; col.rgb-only dressing
                        // (rule 5). At the shipped default (_FoamConvergenceStrength = 0) the branch is
                        // unreachable and the composite below is BIT-IDENTICAL to the pre-#3 line
                        // (same left-to-right multiply order).
                        float lifecyclePart = saturate(max(solidPart, milkyPart)) * crestGate;
                        // CAPS ON EACH WAVE'S OWN CREST (_CapCrest): the main foam offshore, REPLACING the envelope
                        // lifecycle above at full share. That lifecycle asked for a near-envelope crest and drew
                        // mostly old residual, which the one-foam walk ends on the water's own colour, so no cap was
                        // seen at Moderate or in a storm. Not under crestGate, which reads the same summed envelope.
                        // Share 0 skips it, bit-exact.
                        [branch] if (_CapCrest.x > 0.0)
                        {
                            float ccCover, ccAge, ccCrest, ccFace, ccLocalAmp;
                            float2 ccDir;
                            // the crest of the steep waves (WaveCapCrest), and caps only where the sea HERE is big
                            // enough to break: past CAP_LOCAL_LO of the onset amplitude, whole by CAP_LOCAL_HI (a
                            // short threshold, not a fade: a faint cap is eaten by the sheet), so a sheltered
                            // corner's small waves stay uncapped however hard it blows
                            WaveCapCrest(Pixelize(worldXY), waveFreqScale, waveFetchFactors,
                                         ccCrest, ccFace, ccLocalAmp, ccDir);
                            // BROKEN CRESTS (_CapCrestBreak): one train's crest is a long line, and caps torn
                            // along it still read as one. A slow noise y metres across, drifting with the foam,
                            // lowers the crest by up to x where it is high, so the caps come in uneven runs with
                            // clear water between. x = 0 skips this, bit-exact.
                            [branch] if (_CapCrestBreak.x > 0.0)
                                ccCrest -= _CapCrestBreak.x * smoothstep(CAP_BREAK_LO, CAP_BREAK_HI,
                                    FoamValueNoise(wp / max(_CapCrestBreak.y, 1e-3) + CAP_BREAK_SEED));
                            // SHORT SECTIONS BETWEEN (_CapCrestLift; twin: WhitecapCrestMath.CrestLifted): a moderate
                            // sea's caps all followed the big crests, so some moments showed almost none. Small
                            // patches y metres across, past z of a second slow noise riding with the foam, raise
                            // the crest by up to x, so a lower crest breaks in a short separate section; the lift
                            // fades out toward a storm, which has its own count. In a lull between wave groups the
                            // local height kept every cap shut, so inside a patch w of the onset height is added to
                            // the local height too. x 0 skips it, bit-exact.
                            float ccLiftPatch = 0.0;
                            [branch] if (_CapCrestLift.x > 0.0 && saturate(_Roughness) < max(_CapCrest.w, _CapCrest.z + 1e-3))
                            {
                                ccLiftPatch = (1.0 - smoothstep(_CapCrest.z, max(_CapCrest.w, _CapCrest.z + 1e-3), saturate(_Roughness)))
                                            * smoothstep(saturate(_CapCrestLift.z), 1.0,
                                                         FoamValueNoise(wp / max(_CapCrestLift.y, 1e-3) + CAP_BREAK_SEED * 2.3));
                                ccCrest += _CapCrestLift.x * ccLiftPatch;
                                ccLocalAmp += _CapCrestLift.w * _WhitecapOnsetAmp * ccLiftPatch;
                            }
                            CapOnCrest(saturate(ccCrest), ccFace,
                                       capField, capSoft, saturate(_Roughness), ccCover, ccAge);
                            // CREST LIPS (_CapLip): the same crest, torn by a field laid along it (CapLip's note).
                            // Share 0 skips it, bit-exact.
                            [branch] if (_CapLip.x > 0.0)
                            {
                                float2 lipAcross = normalize(ccDir + float2(1e-5, 0.0));
                                float2 lipAlong = float2(-lipAcross.y, lipAcross.x);
                                float lipField = EvolvingField(
                                    float2(dot(wp, lipAlong) / max(_CapLip.y, 1.0), dot(wp, lipAcross)), float2(0, 0),
                                    BandFreq(_NoiseScale) * 3.0 * _FoamBlobScale * max(_CapLip.z, 1e-3), _FoamEvolveSpeed, t);
                                // Trade some cross-cutting wind streaks for narrow strands along the crest.
                                // The wind bends them across the lip. Its tear leaves shorter tips as the field
                                // falls away (WhitecapCrestMath.TipStrandUV / StrandField). x 0 keeps pass 7.
                                [branch] if (_CapTipStrands.x > 0.0)
                                {
                                    float2 strandUV = float2(dot(wp, lipAlong), dot(wp, lipAcross))
                                                    * max(_PixelsPerUnit, 1.0) / max(_CapTipStrands.yz, 1.0);
                                    strandUV.y += capField;
                                    float strand = FoamValueNoise(strandUV);
                                    lipField += _CapTipStrands.x * (strand - capField + _CapTipStrands.w);
                                }
                                float lipCover, lipAge;
                                CapLip(saturate(ccCrest), ccFace, lipField, capField, capSoft, saturate(_Roughness),
                                       lipCover, lipAge);
                                ccCover = lerp(ccCover, lipCover, saturate(_CapLip.x));
                                ccAge = lerp(ccAge, lipAge, saturate(_CapLip.x));
                            }
                            ccCover *= smoothstep(_WhitecapOnsetAmp * CAP_LOCAL_LO,
                                                  max(_WhitecapOnsetAmp * CAP_LOCAL_HI, 1e-3), ccLocalAmp);
                            capAge01 = lerp(capAge01, ccAge, saturate(_CapCrest.x));
                            lifecyclePart = lerp(lifecyclePart, ccCover, saturate(_CapCrest.x));
                        }
                        if (_FoamConvergenceStrength > 0.001)
                        {
                            float conv = capPinch;   // taken before the block
                            float convPart = capMilkyT * conv;
                            // THE ONE FOAM SHEET (2026-11-19): the pinch says WHERE and HOW MUCH; its texture is
                            // the sheet's lace (the caps' sheet step below tears it), not the cap field's own
                            // blobs, and where it is the larger foam the cap's age reads the convergence age
                            // (_FoamSheetConv.y: foam gathered on a pinch line has drifted there, so it is not
                            // fresh). _FoamSheetConv.x = 0 is the older capMilkyT-textured term, bit-exact.
                            if (_FoamSheetConv.x > 0.001)
                            {
                                float convJoin = saturate(_FoamSheetConv.x);
                                convPart = conv * lerp(capMilkyT, 1.0, convJoin);
                                float convShare = saturate((convPart - lifecyclePart) * 4.0 + 0.5)
                                                * saturate(convPart * 8.0) * convJoin;
                                capAge01 = lerp(capAge01, saturate(_FoamSheetConv.y), convShare);
                            }
                            lifecyclePart = max(lifecyclePart, convPart);
                        }
                        capOpacity = lifecyclePart * waveGate * saturate(dt);
                    }
                    else
                    {
                        // ==== LEGACY path (no trains published — edit mode / bare art scene / cycle off) ======
                        // The pre-B1 noise-keyed dual-zone + lifecycle, unchanged (design doc §5.11): kept
                        // intact through the ADR 0018 §(6) transition so the tuned look is always reachable.
                        float capMask = capMilky * saturate(dt);  // deeper water
                    #if defined(_USE_WHITECAPTEX)
                        // coverage SCALES BY ROUGHNESS (the wind uniform) so caps appear/intensify with wind.
                        float capTexMask = capPat * saturate(_Roughness) * saturate(dt);
                        capMask = lerp(capMask, capTexMask, _WhitecapTexStrength);
                    #endif
                        capMask *= crestGate;
                        // DUAL-ZONE DENSITY + WAVE LIFECYCLE (form -> peak -> collapse) off the noise swell:
                        // a SOLID-WHITE CORE where the cap field is WELL above threshold, lifted by sea-state
                        // DENSITY, shaped by WhitecapLifecycle — born dense on the crest, aging into milky
                        // residual. col.rgb-only dressing — drives no depth/clip/_WaterLevel (P1, rule 5).
                        float capCore   = SolidCore(cap, capThr, capDens);            // 0..1: the dense solid heart
                        float life      = WhitecapLifecycle(swellCrest, capDens);     // form/peak/collapse density scale
                        float capSolid  = capCore * life * capPeak;                   // dense white on the breaking crest
                        float capMilkyOpacity = capMask * lerp(0.45, capPeak, capDens); // milky residual (scales gently with sea-state)
                        capOpacity = saturate(max(capMilkyOpacity, capMask * capSolid));
                    }

                    // The same bound for the cap that stands here: one that cannot pass the threshold even in the heart
                    // of a clump draws nothing, so its clumps, its lace and its colour are not worked out.
                    [branch] if (!capsAllSheet || capOpacity * capLift > saturate(_WakeFoamThreshold))
                    {
                    // ---- FOAM CLUMPING (owner mandate: rafts + windrows, not an even sprinkle) ----------------
                    // A second, much BROADER and SLOWER evolving field REDISTRIBUTES the cap coverage so the
                    // foam gathers into patches with bare water between, instead of speckling uniformly. It is
                    // stretched along the WIND like the caps (windrows are wind-aligned lanes) and sampled on
                    // the same drifted coord (wp = worldXY + capDrift) so the rafts TRAVEL with the foam and
                    // reorient as the weather wanders. Evolves at 0.35x the foam boil rate — big rafts morph
                    // slower than the flecks riding them (a documented shaping constant, like the lifecycle's
                    // band edges). Reuses EvolvingField + Pixelize: no new noise machinery, pixel-art faithful
                    // (§3). col.rgb/col.a foam dressing ONLY — never depth/clip()/dt/_WaterLevel/the sim
                    // (P1 integrity, CLAUDE.md rule 5). _FoamClumpStrength = 0 is an EXACT passthrough.
                    float clumpGate = 1.0;
                    if (_FoamClumpStrength > 0.001)
                    {
                        float2 clumpAniso = float2(dot(wp, wdir), dot(wp, wperp) * max(_FoamClumpStretch, 1.0));
                        float clumpField = EvolvingField(clumpAniso, float2(0, 0), max(_FoamClumpScale, 1e-4),
                                                         _FoamEvolveSpeed * 0.35, t);
                        // A soft patch mask around the evolving field's midline (its values centre on ~0.5, so
                        // the 0.35..0.65 band yields roughly half patch coverage at full strength): high field
                        // = a foam raft, low field = the clear lane between windrows.
                        float patch = smoothstep(0.35, 0.65, clumpField);
                        // REDISTRIBUTE rather than merely thin: in-patch coverage lifts x1.25 (denser hearts —
                        // the caller saturates), between-patch coverage falls toward bare water, the whole gate
                        // dialed by the master strength so 0 = today's even sprinkle.
                        clumpGate = lerp(1.0, patch * 1.25, saturate(_FoamClumpStrength));
                    }
                    // FOAM CLUMPING: gather the coverage into the rafts/windrows (both paths; see the gate
                    // above). The saturate bounds the x1.25 in-patch lift so the lerp below never overshoots.
                    // ---- the SEAM fades the caps (ADR 0023 §"Whitecap salience retune") -------------------
                    // Near shore the displaced surface dies at the walkable waterline (ShoreFade01 — the
                    // seam twin, design doc §21); its dying edge must not wear open-sea caps. The cap
                    // opacity fades with the SAME curve over the SAME band the displaced vertex stage reads
                    // (_ShoreFadeBand: pushed DERIVED per tick on the displaced pass; the material default
                    // 0.5 m gives the flat pass a thin graceful band, and ShoreFade01's own floor degrades a
                    // zeroed band to "no fade", never a divide). Shore foam/swash above is the separate
                    // production dressing layer — untouched. Scaled by the master so _CapSalienceStrength 0
                    // remains an EXACT legacy passthrough. Depth is READ-ONLY here (P1, rule 5).
                    float capShoreFade = lerp(1.0, ShoreFade01(depth, _ShoreFadeBand),
                                              saturate(_CapSalienceStrength));
                    capOpacity = saturate(capOpacity * clumpGate) * capShoreFade;
                    [branch] if (capKeep < 1.0)                  // the shore whitecaps' thinning (1 = untouched)
                        capOpacity *= ShoreCapThin(ShoreCapNoise(worldXY, 63.1), capKeep);
                    // ---- THE ONE FOAM SHEET (2026-11-19): the caps are the sea's foam, not their own -------
                    // The cap's lifecycle, its wind and crest gates and its clumping still say WHERE and HOW
                    // MUCH; that opacity, scaled by the cap amount (_FoamSheetCaps.y: lower = smaller, sparser
                    // caps, the sheet's threshold eats the faint milky residue), takes the sheet's lace, its
                    // tear at the cap's own age (an old residual breaks into flecks like an old wake) and its
                    // threshold and bands. _FoamSheetCaps.x = 0 is the older soft-alpha cap, bit-exact.
                    if (_FoamSheetCaps.x > 0.001)
                    {
                        float capSheet = FoamSheetCover(FoamSheetTear(saturate(capOpacity * _FoamSheetCaps.y),
                                                                      FoamSheetLace(worldXY), capAge01, 0.0), sheetBay);
                        capOpacity = lerp(capOpacity, capSheet, saturate(_FoamSheetCaps.x));
                    }
                    // ---- ONE FOAM LANGUAGE (row 2): the caps take the shared walk, at their own age ------
                    // Not a second palette, not a second set of dials and — since row 2 — not a second
                    // transcription either: FoamAgedColor is the ONE function the wake buffer and the
                    // surf's whitewater also compose through. A cap and a wake at the same age are the
                    // same colour because there is one walk, not because two copies of it currently
                    // agree. capAge01 comes from the cap's own lifecycle (the breaking core against the
                    // milky residual behind it), which is geometry, not an accumulated clock.
                    // _CapAgeStrength 0 restores the single flat _FoamColor, bit for bit. The walk ends on
                    // col.rgb, the lit water under the cap (W4-1 C2).
                    col.rgb = lerp(col.rgb, FoamAgedColor(capAge01, _FoamColor.rgb, _CapAgeStrength, col.rgb),
                                   capOpacity);
                    }   // the cap that can pass the threshold
                }

                // ---- ADVECTED FOAM BUFFER (ADR 0027 #6): the wake, as a mark left on the sea ----------------
                // Added in the SAME pre-grade dressing zone the fringe foam + whitecaps occupy, so the
                // palette guard-rail below bounds it AND it dims with the night like the rest of the foam.
                // It is placed AFTER both, deliberately: this layer ADDS foam the field cannot produce
                // (a trail that persists and drifts after the boat has gone; churn around a hull that is
                // merely bobbing at her mooring) and must never replace either — see the ADR's #6 note that
                // BoatWakeEmitter stays. It lerps toward the SAME _FoamColor every other foam layer uses, so
                // wake foam and sea foam are one material rather than two whites.
                //
                // col.rgb ONLY — the whitecap convention, deliberately: never depth/clip()/_WaterLevel/the
                // height read/the sim (P1 integrity, rule 5), and it leaves col.a's transmission contract
                // (ADR 0027 #7) untouched. _WakeFoamStrength = 0 makes WakeFoamCoverage return 0 on its
                // first line, so the shipped look is byte-identical until the owner dials it in.
                float wakeFresh;
                // Where the bore's wash owns the shore, its residue takes the wash's read (above). Asked
                // through the wash's own shore quantity, not the fragment's break gate: on the sand that
                // gate reads 0, and the residue left there came back as the opaque point-read lattice.
                // v9 (the fix3 editor look, the band's ~20 px seaward steps): the steps were THIS layer, not
                // the surf - the debug view of the colour before it has a smooth band edge, the colour after it
                // the stair. The bore deposits whole buffer cells, and seaward of the wash the open-water point
                // read drew them as squares at the band's foot. The shore surf's zone (v8's shoreSurf, the same
                // share the band itself is drawn by) now takes the residue's smooth read too; open water and a
                // bar with water behind it (share 0) keep the point read, bit for bit.
                float washZone = max(saturate(washOnSand), surfShore * saturate(washPresence));
                // The one surf look reads the residue the same way: one shore language, no point-read slab on a bar.
                // Only where a wave is breaking (or its wash still drains): surfLook is floored on ALL water, so without
                // this weight every boat's trail offshore was drawn as thin beach residue, untorn and nearly invisible.
                washZone = max(washZone, surfLook * saturate(_SurfShoreLook) * (drainRim ? 1.0 : surfBreaking));
                // The breaker's outer shoulder: on a flat shore or a bar the share above falls back with the gate there, and
                // the open-water lace came through at the full tone under one depth contour (a ruled line with bright teeth
                // hanging from it). _SurfShoreResidue.w is the least share wherever a wave breaks, so the deposit thins out
                // in its own edge tone. Keep it at 0.85: at 1 the deposit's own outer edge is the next ruled line. 0 = off.
                washZone = max(washZone, surfLook * saturate(_SurfShoreLook) * (surfBreaking > 0.002 ? saturate(_SurfShoreResidue.w) : 0.0));
                // v4: across the hand-off the open-water read is taken WITHOUT its Bayer, so the blend of the
                // two reads never shows a checker (the owner's "screen door" band in the wash).
                float wakeFoam = WakeFoamCoverage(worldXY, washZone > 0.001 ? 0.5 : sheetBay, hullCrestFoam,
                                                  washZone > 0.001 || surfBreaking > 0.002 ? 0.0 : 1.0, wakeFresh);
                if (washZone > 0.001)
                {
                    float washFresh;
                    bool joinResidue = (_SurfJoin.y > 0.0 || _SurfJoin.z > 0.0) && depth > 0.0
                                    && surfBreaking > 0.002 && surfFrontAgeS < 1e3 && _SurfShoreOpen.y > 0.0;
                    // Read both residue taps from the same place, up to one freshness footprint
                    // seaward. Only the wash's drawing moves. Leave the wake read at worldXY.
                    float2 residueXY = worldXY;
                    if (joinResidue && surfJoinStep > 0.0 && _SurfShoreResidue.z > 0.0 && _SurfShoreLook > 0.0)
                    {
                        float reach = _SurfShoreResidue.z * saturate(_SurfJoin.z) * surfJoinStep * surfOpenField;
                        residueXY -= groundDir * (reach * saturate(_SurfShoreLook));
                        if (overlapCover >= 0.0)
                        {
                            washFresh = overlapFresh;
                            wakeFoam = lerp(wakeFoam, overlapCover, washZone);
                        }
                        else
                            wakeFoam = lerp(wakeFoam, WashResidueCoverage(residueXY, washFresh), washZone);
                    }
                    else if (drainRim && washZone == 1.0 && _SurfShoreLook > 0.0)
                    {
                        // The full tent sits exactly on the edge cut. Read it directly here:
                        // lerp(wake, tent, 1) can round below that cut in stripes of wake lace.
                        wakeFoam = WashResidueCoverage(worldXY, washFresh);
                        if (wakeFoam > 0.0)
                            surfOpenField = lerp(surfOpenField, WashDrainField(worldXY, t), saturate(_WashDrainPatches.y));
                    }
                    else
                        wakeFoam  = lerp(wakeFoam, WashResidueCoverage(worldXY, washFresh), washZone);
                    wakeFresh = lerp(wakeFresh, washFresh, washZone);
                    // Keep the join's original reach. Group the deposit's freshness and cuts
                    // only after the tap, easing the extremes under freshly deposited foam.
                    // Twins: ShoreDrainField01, ShoreDrainRimDepth and ShoreDrainCut.
                    if (joinResidue && _WashDrainPatches.y > 0.0 && _WashDrainPatches.z > 0.0 && _SurfShoreAge.x > 0.0)
                    {
                        // The lip can pass before the sheet clock wraps. Keep a deposit in its
                        // newest tone through that reset, releasing it over one freshness step.
                        float deposited = ShoreDepositShare01(washFresh);
                        float heldFresh = max(surfFresh, deposited) * surfBreaking * saturate(washFresh);
                        float residueField = lerp(drainField, 0.5, heldFresh * saturate(_WashSurfEven));
                        surfOpenField = lerp(surfOpenField, residueField, saturate(_WashDrainPatches.y));
                    }
                    // THE SHORE SURF'S OLDER FOAM (_SurfShoreResidue; each part 0 = untouched, bit-exact), under the
                    // one surf look only: its freshness read broad (no lone fresh cell lifts a dot), its colour in
                    // flat tones, and water opening through it on the surf's own field as it ages, before the tone
                    // ladder below, so the openings are hard and the veil steps down into growing gaps.
                    float residueLook = surfLook * saturate(_SurfShoreLook);
                    if (_SurfShoreResidue.z > 0.0 && residueLook > 0.0)
                        wakeFresh = lerp(wakeFresh, WashResidueFreshBroad(residueXY, _SurfShoreResidue.z), residueLook);
                    // The broad tap can straddle bare water at the back of the lip. Let the local tent
                    // hold fresh patches across it. Vary the age cut, never the output colour or clock.
                    // Twins: ShoreResidueJoin01, ShoreResidueJoinCover and ShoreResidueReachM.
                    if (joinResidue && _SurfShoreResidue.y >= 1.0 && wakeFoam > 0.0)
                    {
                        // The full tent lands exactly on the edge cut. Give it headroom on the same
                        // churn so the wake lace's rounding cannot decide which cells survive.
                        wakeFoam *= 1.0 + saturate(_SurfJoin.z) * surfOpenField * residueLook * surfBreaking;
                        float held = lerp(wakeFresh, max(wakeFresh, washFresh), saturate(_SurfJoin.z));
                        float varied = held + (surfOpenField - 0.5) * max(_SurfJoin.y, 0.0);
                        // Where the broad read straddles bare water, carry the deposit's own freshness
                        // into the hard tone cut. Older patches keep draining. Twin: ShoreOverlapFreshness.
                        if (_SurfOverlap.w > 0.0 && surfJoinStep > 0.0)
                            varied += max(washFresh - wakeFresh, 0.0) * _SurfOverlap.w * surfJoinStep * ShoreDepositShare01(washFresh);
                        wakeFresh = lerp(wakeFresh, saturate(varied), residueLook * surfBreaking);
                    }
                    if (_SurfShoreResidue.y >= 1.0)
                        wakeFresh = lerp(wakeFresh, floor(saturate(wakeFresh) * _SurfShoreResidue.y + 0.5) / _SurfShoreResidue.y,
                                         residueLook);
                    if (_SurfShoreResidue.x > 0.0 && _SurfShoreOpen.y > 0.0)
                    {
                        float residueThr = lerp(saturate(_SurfShoreOpen.x),
                                                max(saturate(_SurfShoreResidue.x), saturate(_SurfShoreOpen.x)),
                                                1.0 - saturate(wakeFresh));
                        // Thin the outermost deposit through the sheet's old cut as the break
                        // falls away. This keeps the clean tent from drawing a straight strip.
                        if ((drainRim || joinResidue) && _WashDrainPatches.y > 0.0 && _WashDrainPatches.z > 0.0)
                            residueThr = max(residueThr, saturate(_SurfShoreOpen.z) * (1.0 - surfBreaking) * saturate(_WashDrainPatches.y));
                        wakeFoam *= lerp(1.0, step(residueThr, surfOpenField), residueLook);
                    }
                    // THE ART GRID's tones on the wash's residue (owner ruling 2026-11-26): the blended
                    // coverage, relative to its own opacity ceiling, in flat tones chosen by a hard threshold.
                    // The residue's read itself stays smooth (its tent and its shape are untouched).
                    float washCeil = saturate(_WakeFoamStrength);
                    if (_ShoreFoamTones >= 0.5 && washCeil > 1e-4)
                        wakeFoam = ShoreToneHard(wakeFoam / washCeil) * washCeil;
                    // Held freshness can leave the whole deposit in one tone. Use the original drain
                    // patches to thin it before the lip tops up, without punching through to bare water.
                    // Twin: ShoreDepositTone.
                    if (_SurfContrast.x > 0.0 && joinResidue && surfShore > 0.0 && residueLook > 0.0
                        && _WashDrainPatches.y > 0.0 && _WashDrainPatches.z > 0.0 && _SurfShoreAge.x > 0.0)
                    {
                        float cut = saturate(_SurfContrast.x) * surfShore * surfBreaking;
                        if (drainField < cut) wakeFoam *= saturate(_SurfContrast.y);
                        // Carry the crest's body tone into the first deposit tone. Keep its openings
                        // and let the existing top-up join it to the lip. Twin: WaterSurface.ShoreArrivalWash.
                        if (_SurfArrivalCover > 0.0 && wakeFoam > 0.0 && surfBank <= 0.0 && _SurfBeatStrength > 0.001
                            && _SurfDepositStrength > 0.0)
                        {
                            // Release different patches through the newest half of the freshness interval.
                            // The same cut feathers the two margins without a new shore-parallel seam.
                            float hold = min(ShoreDepositShare01(washFresh), min(surfBreaking, surfShoreX / max(_SurfJoin.x, 1e-3)));
                            if (hold >= 1.0 - 0.5 * drainField)
                                wakeFoam = max(wakeFoam, min(washCeil, saturate(_SurfStrength) * saturate(_SurfArrivalCover)));
                        }
                    }
                    // At the join the two tones describe one layer. Top the lip up to the residue's
                    // coverage instead of doubling the white at its back. Twin: ShoreResidueOverLip.
                    if (joinResidue && surfJoinStep > 0.0 && surfJoinLip > 0.0 && _SurfJoin.w > 0.0)
                    {
                        float topUp = saturate((wakeFoam - surfJoinLip) / max(1.0 - surfJoinLip, 1e-3));
                        wakeFoam = lerp(wakeFoam, topUp, saturate(_SurfJoin.w) * residueLook);
                    }
                    // The deposited layer must not fill the same gaps back in.
                    if (joinResidue || drainRim) wakeFoam *= raftKeep;
                }
                if (wakeFoam > 0.001)
                {
                    // AGED (owner ask 2026-08-27): white only where the hull is working the water right
                    // now, then into the lit water under it (col.rgb here; W4-1 3A, C2) as the freshness clock runs
                    // down. The two channels do different jobs and must not be confused: FRESHNESS picks
                    // the colour, COVERAGE is the weight - so the oldest foam is both the most like its
                    // water and the faintest, which is what "fades into the ambient ocean over time" is.
                    col.rgb = lerp(col.rgb, WakeFoamAgedColor(wakeFresh, col.rgb), saturate(wakeFoam) * _FoamColor.a);
                }

                // ---- STORM FOAM LANES: long downwind foam streaks in a blow (col.rgb ONLY; Arc C, default OFF)
                // Added in the SAME pre-grade dressing zone the foam + whitecaps occupy (so the palette
                // guard-rail below bounds them AND so they DIM with the night like the rest of the foam - the
                // opposite of the night-visible rain rings added post-grade below). Keyed to the WIND
                // (_WindDir/_Roughness - the blow), a MONOTONE gate: gone on calm, strong in a gale. dt (the
                // depth key) is READ-ONLY here (never depth/clip/_WaterLevel/the sim - P1, rule 5).
                // THE ONE FOAM SHEET (2026-11-19): the streaks are the sea's foam strung out by the wind, so
                // their amount (scaled by _FoamSheetStorm.y) takes the sheet's lace, its tear at the streaks'
                // age (_FoamSheetStorm.z: old foam, so they break into chains of lace patches) and its
                // threshold and bands, and walks the one colour ramp at that age. _FoamSheetStorm.x = 0 is
                // the older faint additive tint, bit-exact.
                float contact, bowRipple;
                hhSlowBowBreak = _SlowBowBreak;
                float hullKeep = HullFootprintKeep(worldXY, _HullBreak.x, _SlowBow, contact, bowRipple);
                // Break short facets of the existing wind lace against exposed hulls.
                // Use the actual passing slope, never alter displacement or the sea state.
                [branch] if (contact > 0.0 && _HullBreak.w > 0.0 && trainsLive)
                {
                    float lace = FoamSheetLace(worldXY);
                    float face = dot(waveSlope, normalize(_WindDir.xy + float2(0, 1e-4)));
                    float crest = lace + face * _HullBreak.z;
                    float weight = contact * hullKeep * seaReach * _HullBreak.w;
                    col.rgb *= 1.0 - weight * saturate(0.5 - crest);
                    col.rgb = lerp(col.rgb, _FoamColor.rgb, weight * smoothstep(_HullBreak.y, 1.0, crest));
                }
                if (_FoamSheetStorm.x <= 0.001)
                    col.rgb += StormFoamLanes(worldXY, dt, t) * hullKeep;
                else
                {
                    float stormAmount = StormFoamLaneAmount(worldXY, dt, t) * hullKeep;
                    float stormJoin = saturate(_FoamSheetStorm.x);
                    col.rgb += _FoamColor.rgb * stormAmount * 0.25 * (1.0 - stormJoin);
                    [branch] if (stormAmount * _FoamSheetStorm.y > saturate(_WakeFoamThreshold))   // under it the sheet draws nothing
                    {
                        float stormAge01 = saturate(_FoamSheetStorm.z);
                        // the trimmed lanes' ages spread by z: a piece's thick heart younger, its tapered ends
                        // older, so the streaks walk the one foam's tones instead of one grey (share 0: exact)
                        [branch] if (_StormLaneVary.x > 0.0)
                            stormAge01 = lerp(stormAge01, saturate(stormAge01 + _StormLaneVary.z
                                              * (0.5 - saturate(stormAmount * _FoamSheetStorm.y))), saturate(_StormLaneVary.x));
                        // LANES AGE ON THE WATER (_StormLaneAge; twin: StormFoamLaneMath.Aged): a piece's heart
                        // stayed young, so it slid along as one pale lens that never changed. A slow field, y metres
                        // across and changing z times the foam's boil, adds up to x to its age as it travels, so
                        // the sheet's age tear opens it and the walk fades it, part by part. x 0 skips it, bit-exact.
                        [branch] if (_StormLaneAge.x > 0.0)
                            stormAge01 = saturate(stormAge01 + _StormLaneAge.x * EvolvingField(worldXY, float2(0, 0),
                                                  1.0 / max(_StormLaneAge.y, 1e-3), _FoamEvolveSpeed * _StormLaneAge.z, t));
                        float stormSheet = FoamSheetCover(FoamSheetTear(saturate(stormAmount * _FoamSheetStorm.y),
                                                                        FoamSheetLace(worldXY), stormAge01, 0.0), sheetBay);
                        float3 stormFoam = FoamAgedColor(stormAge01, _FoamColor.rgb, stormJoin, col.rgb);
                        col.rgb = lerp(col.rgb, stormFoam, stormSheet * stormJoin * _FoamColor.a);
                    }
                }

                // ---- CURRENT DRIFT LINES: faint streaks tracing the tidal set (col.rgb ONLY; Arc C, default OFF)
                // Added in the same pre-grade dressing zone the foam + whitecaps occupy, so the palette guard-rail
                // below bounds them. Reads the CURRENT (_FlowDir/_Flow — the SMOOTHED tidal set) so the lines
                // "read the tide" for free; a BELL over _Chop keeps them off dead glass AND out of a storm.
                // dt (the depth key) is READ-ONLY here (never depth/clip/_WaterLevel/the sim — P1, rule 5).
                col.rgb += DriftLines(worldXY, dt, depth, t, waveFreqScale, waveFetchFactors);

                // ---- PALETTE GUARD-RAIL: the final soft grade of the SEA itself (col.rgb ONLY; ADR 0015) -------
                // Bound + gently pull the composited colour into the art-directed palette so it never washes out
                // or goes muddy, while keeping the dynamic diversity. The value FLOOR is DAY/NIGHT-AWARE — it
                // pre-compensates for the day/night overlay's downstream MULTIPLY (ADR 0013) so daylight never
                // goes muddy while true night still goes genuinely dark. dayNightLuma is the luminance of the
                // global _DayNightTint the overlay multiplies the frame by; when the cycle is NOT running the
                // global is near-black (the same "unset" convention the reflection/specular use) -> treat it as
                // full daylight (dnLuma = 1, the daylight rail) so a bare art scene / editor preview grades to
                // the daylight palette, never a phantom-dark one. col.rgb ONLY: this never touches depth/clip()/
                // _WaterLevel/the height read/the sim (P1 integrity, CLAUDE.md rule 5). Strength 0 = today.
                // (dnSum/dayNightLuma are computed BEFORE the light content below — both stages read them.)
                float dnSum = _DayNightTint.r + _DayNightTint.g + _DayNightTint.b;
                float dayNightLuma = (dnSum > 1e-3)
                    ? PaletteLuma(_DayNightTint.rgb)   // cycle running: the real multiply luminance (1 day .. ~0 night)
                    : 1.0;                             // cycle off / unset: full daylight rail (no phantom dark floor)

                // THE SEA'S OWN ALBEDO, kept from BEFORE the grade — what a lamp actually has to light.
                // Pre-grade on purpose: at deep night the guard-rail's value floor saturates and pulls every
                // pre-overlay pixel toward luma 1, lit and unlit alike, so a lit term built on the GRADED
                // colour would light foam and open water by nearly the same amount. The un-graded composite
                // still carries the contrast the sea authored — white surf against a dark body — which is
                // the whole difference between a beam that reveals a break line and a beam that paints a
                // disc. Read-only; the grade below is unchanged.
                float3 waterAlbedo = col.rgb;

                col.rgb = PaletteGrade(col.rgb, dayNightLuma);

                // OPEN-SEA SWELL FACE EDGE (WaterRipple.FaceEdgeDelta). At the near-black cutoff of
                // PaletteScaleToLuma a ripple can switch the whole floor from grey to saturated blue.
                // Cross that colour gap in flat steps on the broad face. Keep the ripple's value,
                // the palette anchors and the deep centre. No change to the shared grade or albedo.
                // Keep dusk and dawn exact. Fade with the existing sky weight as the sun climbs.
                [branch] if (_SwellFaceEdge.x > 0.0 && lowSun < 1.0 && trainsLive && _SwellFaceShade > 0.001
                            && _Chop > srLo && _Chop < _FaceRead.z && _SunElevation > _NightSunCutoff
                            && dt >= 1.0 && swellKeep >= 1.0 && wakeFoam <= 0.001)
                {
                    float faceLuma = PaletteLuma(waterAlbedo);
                    float faceFloor = PaletteValueFloorDayNight(_PaletteValueFloor, dayNightLuma, _PaletteNightFloor);
                    float faceSteps = max(1.0, floor(_SwellFaceEdge.z + 0.5));
                    float broad = faceLuma - 1e-4 - faceRipple * saturate(_SwellFaceEdge.w);
                    float share = saturate(0.5 + 0.5 * broad / max(_SwellFaceEdge.y, 1e-5));
                    float change = floor(share * faceSteps + 0.5) / faceSteps - (faceLuma > 1e-4 ? 1.0 : 0.0);
                    if (change != 0.0 && faceLuma < faceFloor)
                    {
                        // Solve the saturation cap for the length of the colour vector at the floor.
                        // The difference from grey has zero luma, so neither value nor anchor moves.
                        float3 hue = waterAlbedo - faceLuma;
                        float hiHue = max(hue.r, max(hue.g, hue.b));
                        float loHue = min(hue.r, min(hue.g, hue.b));
                        float cap = saturate(_PaletteSatCap);
                        float gain = min(1.0 / max(faceLuma, 1e-4), cap / max((1.0 - cap) * hiHue - loHue, 1e-6));
                        col.rgb += hue * (gain * faceFloor * change * saturate(_SwellFaceEdge.x) * (1.0 - lowSun)
                                          * saturate(_PaletteGradeStrength) * (1.0 - saturate(_PalettePullStrength)));
                    }
                }

                // Very quiet facets between piles. Carry the art grid with the same
                // surface clock as the wind patches. Preserve the silty hue and shade.
                [branch] if (_ShelteredGrain.x > 0.0 && _Chop < _ShelteredGrain.w && seaReach > 0.0)
                {
                    float2 drift = normalize(_WindDir.xy + float2(1e-4, 0)) * (_RippleSpeed * t);
                    float2 p = (Pixelize(worldXY) - drift) * _ShelteredGrain.y;
                    p.y *= _ShelteredGrain.z;
                    float body = FoamValueNoise(p);
                    float flick = FoamValueNoise(p * _ShelteredGrain.z + body);
                    float quiet = 1.0 - smoothstep(0.0, max(_ShelteredGrain.w, 1e-4), _Chop);
                    col.rgb *= 1.0 + _ShelteredGrain.x * quiet * seaReach
                              * (step(1.25, body + flick) - step(body + flick, 0.75));   // three flat tones on the art grid
                }

                // Her waves' low-light share (see REAL WAVES FROM HULLS): after the grade, so the dusk
                // value floor cannot flatten it. Exactly 0, and so a no-op, at noon or with no cycle.
                col.rgb *= 1.0 + hullWaveLowLight * lowSunDilute;
                // A little contrast after the grade, which otherwise flattens
                // the low crests at noon. The existing fast wake is untouched.
                [branch] if (bowRipple > 0.0)
                {
                    // Torn into separate flat pieces by the sea's own lace, never one drawn line.
                    float bowMark = bowRipple * FoamSheetLace(worldXY / 1.5);
                    float bowTone = (step(0.46, bowMark) + step(0.60, bowMark)) * 0.5;
                    col.rgb = lerp(col.rgb, _FoamColor.rgb, bowTone * _SlowBow.w * seaReach * lowSunDilute);
                }
                // LOW SUN: the sea keeps its own hue under the coloured light (see the LOW SUN header). After
                // the grade, so the rail's ceiling cannot clip the held channels. Exactly 1 at weight 0.
                // WARM LIGHT: above the window the sea keeps _WarmLight.x of its hue the same way; the two
                // weights are complements across the window's edge, so neither look is moved by the other.
                col.rgb *= LowSunHueHoldFactor(_LowSunHueHold * lowSun + saturate(_WarmLight.x) * hhWarmLight);

                // ---- THE BOAT SPOTLIGHT: REVEAL the water inside the cone (searchlight, not floodlamp) ----------
                // The beam no longer PAINTS an amber slab (the old purely-additive _BoatLightColor term that
                // over-wrote the few-percent night sea into a flat wash — the owner's 2026-07-05 night playtest).
                // Instead it REVEALS: BoatLightTerm returns a SCALAR cone weight, and we MULTIPLY-BRIGHTEN the
                // water's OWN col.rgb inside the cone — so crests/foam/troughs/depth all scale up TOGETHER and stay
                // readable, merely LIT. A FAINT warm additive tint (scaled by the same weight) rides the SAME
                // post-grade overlay-compensated bucket as the sky content below (so it survives the deep-night
                // multiply). The multiply-lift itself operates on the ALREADY-COMPOSITED (post-grade) water and is
                // NOT separately compensated: a multiply of the water scales with the water through the downstream
                // day/night overlay, so lit water tracks the sea it lights (a floodlamp-flat compensation would
                // re-introduce the wash). Weight 0 (by day / outside the cone / no boat) => an EXACT passthrough.
                // col.rgb ONLY — never depth/clip/_WaterLevel/the height read/the sim (P1 integrity, rule 5).
                // The lamp's relief sees the bore front's face as well as the swell's (ADR 0040 rev 3).
                float3 beamLitColor;
                float beamW = BoatLightTerm(worldXY, waveSlope + surfFrontSlope, waveHeight, beamLitColor);
                col.rgb *= (1.0 + beamW * max(_BoatLightBrighten, 0.0));   // the REVEAL: lift the water's own colour

                // ---- LIGHT CONTENT, post-grade + overlay-compensated: BEAM WARM TINT + the NIGHT SKY ------------
                // The beam's faint warm TINT (a small additive warmth biased by the cone weight, NOT a slab) and
                // the compensated sky share (the night content — moon disc/glitter/stars + the clouds' night share
                // — plus the golden-hour SUN glitter path, which rides this bucket so the dusk tint can't mute its
                // warm gold) are added LAST, after the palette grade, pre-compensated for the day/night multiply
                // overlay — the complete-dark fix. Two crushers demanded this exact position:
                //  (1) The OVERLAY: the whole frame is multiplied by _DayNightTint after this shader (ADR 0013);
                //      at deepest night that is ~(0.022, 0.029, 0.061) — an uncompensated add survived at ~3-6%,
                //      blue-shifted (the owner's "spotlight/moon vanish in complete dark"). Dividing the add by
                //      max(_DayNightTint.rgb, DN_COMP_MIN_CHANNEL) cancels the multiply exactly at the shipped
                //      deepest night (all channels exceed the floor; see the constant's comment + HDR dependency).
                //  (2) The GRADE: at deep night PaletteValueFloorDayNight saturates (floorPre = 1) and pulls ALL
                //      pre-overlay water toward luma 1 at _PaletteGradeStrength — lit and unlit alike — which
                //      FLATTENS the beam/moon against their surroundings. Post-grade, the lit pool keeps its
                //      authored contrast; the rail still bounds the SEA the light sits on. (With HDR on, the >1
                //      compensated values also must NOT pass through the grade's value ceiling.)
                // The cycle-off branch (dnSum ~ 0: edit mode / bare art scene / demo) adds the content RAW — no
                // overlay is running, so there is nothing to compensate (preserves the tuning/preview look).
                // Every term is its own gate: the beam's warm tint carries the night-gate + intensity-0 the cone
                // weight already applied (0 by day / no boat); skyNightRGB is 0 at HIGH SUN (the night content
                // gates off by day, the sun glitter gates off by ~0.5 elevation) — so at MIDDAY this whole block
                // adds 0 and the look is pixel-identical; at golden hour it carries the intended sun glitter, at
                // night the moon/stars + the beam's faint warmth.
                // Sorting-INDEPENDENT (part of the water's own frag) — it cannot fail the way the land quad did
                // over water. col.rgb ONLY — never depth/clip/_WaterLevel/the height read/the sim (P1, rule 5).
                // OWNER RULING (2026-07-05): the SURFACE RAIN RINGS join this POST-GRADE, overlay-COMPENSATED
                // bucket (beside the beam's warm tint + moon/sun glitter) - NOT the pre-grade dressing - so the
                // downstream day/night MULTIPLY (ADR 0013) cancels and a night squall STILL shows rain on black
                // water (day AND night). They ride the exact same dnSum branch below: compensated when the cycle
                // runs (divided by max(_DayNightTint.rgb, DN_COMP_MIN_CHANNEL)), raw when it is off (edit mode /
                // bare art / demo). _RainIntensity is the C#-DERIVED gate (0 => the rings add nothing, so a
                // clear/calm sea is pixel-identical). col.rgb ONLY (P1, rule 5).
                // The beam's WARM TINT is the cone weight × _BoatLightColor × _BoatLightTintAmount — a faint warmth
                // biased to the lit pool, NOT the old colour slab; the REVEAL (multiply-lift) already happened above.
                float3 beamTint = _BoatLightColor.rgb * (beamW * max(_BoatLightTintAmount, 0.0));
                // ---- LIT WATER (the night ruling): the lamp's colour laid ON the sea's own albedo --------
                // The reveal above MULTIPLIES, and a multiply cannot light a black sea: the downstream
                // day/night overlay takes ~(0.016, 0.020, 0.040) of whatever it produced. This term ADDS,
                // in the compensated bucket below, so it survives — and because it carries waterAlbedo it
                // is not a slab: surf, foam and whitecaps (bright in the sea's own colour) light up hard,
                // the open body takes a faint sheen, and troughs stay dark. The 2026-07-05 floodlamp
                // complaint is answered by that factor and not by turning the brightness down.
                //
                // It is strongest where the night is blackest, by construction: the compensation divides by
                // the tint, so a moonlit night (a brighter tint) needs less lamp — which is the physics and
                // the ruling agreeing. 0 = the pre-PR look, exactly. col.rgb ONLY (P1, rule 5).
                float3 beamLit = beamLitColor * waterAlbedo * max(_BeamLitStrength, 0.0);
                // ADR 0027 #8: the NIGHT-LIT share of an object reflection joins this bucket for exactly the
                // reason the moon glitter does. A lit wheelhouse reflected in black water is LIGHT content;
                // left in the pre-grade composite the downstream multiply would crush it to ~3% and the boat
                // would appear to have doused her lamps in her own reflection. Ordinary reflected surfaces
                // (hull planking, a tree, a wharf pile) are NOT light and stay pre-grade, dimming with the
                // sea — that split is `post` vs `pre` from ObjectReflection, and it is 0 here by day because
                // the compensation factor is ~1 then and the whole sample lands in `pre`.
                float3 lightContent = beamTint + beamLit + skyNightRGB + objReflPost + RainSpecks(worldXY, dt, t, seaReach);
                col.rgb += (dnSum > 1e-3)
                    ? lightContent / max(_DayNightTint.rgb,
                                         float3(DN_COMP_MIN_CHANNEL, DN_COMP_MIN_CHANNEL, DN_COMP_MIN_CHANNEL))
                    : lightContent;

                // Only the water receives this colour. An opaque sprite in front of it takes
                // the original shade. Cancel the later shadow at its actual screen pixel and
                // leave a lighter one on the caustic map's art cell. Both masks multiply on
                // overlap, so cap each at one crown to match the visible pass's stencil.
                // The still map includes a brook above the ebb. Below spring high water
                // keep its own cast tone, independent of pond weather and column relief.
                // At zero reach the warp is zero and depth + elevation is the still level.
                bool creekShade = _CreekShadowKeep > 0.0 && _CreekBankLevel > 0.0 && depth + elevation <= _CreekBankLevel;
                [branch]
                if ((_HHPondShadow.w > 0.0 || (creekShade && _HHPondShadow.r > 0.0)) && seaReach == 0.0 &&
                    depth > 0.0 && _HHCausticShadowRect.z > 0.0 && depth > (_WaterLevel - elevation))
                {
                    float2 cell = floor(worldXY * artPpu) - _HHCausticShadowRect.xy;
                    uint width, height;
                    _HHPondScreen.GetDimensions(width, height);
                    if (all(cell >= 0.0) && all(cell < _HHCausticShadowRect.zw) && all(uint2(width, height) == uint2(_ScreenParams.xy)))
                    {
                        float artLoss = 1.0 - _HHCausticShadow.Load(int3(cell, 0));
                        float screenLoss = 1.0 - _HHPondScreen.Load(int3(int2(IN.positionCS.xy), 0));
                        float2 cast = saturate(float2(artLoss, screenLoss) / max(_HHPondShadow.r, 1e-6));
                        // Spare the same share of the column under the remaining shade. The
                        // shadow can never make a channel brighter than the unshaded water.
                        // Twin: ShadowOnWater.PondChannel.
                        float3 shade = _HHPondShadow.rgb * (cast.x * (1.0 - _HHPondShadow.w));
                        float3 floorShare = min(pondColumn, col.rgb) * saturate(_PondShadowRelief);
                        float3 loss = shade * (col.rgb - floorShare);
                        if (creekShade)
                            loss = _HHPondShadow.rgb * (cast.x * saturate(_CreekShadowKeep)) * col.rgb;
                        else if (_PondRainShadowKeep > 0.0 && _PondRainShadowReach > 0.0 && _RainIntensity > 0.0)
                        {
                            // A short silhouette meets the foot. Overlap takes the stronger tone once.
                            _HHPondCanopy.GetDimensions(width, height);
                            if (all(uint2(width, height) == uint2(_HHCausticShadowRect.zw)))
                            {
                                float localLoss = 1.0 - _HHPondCanopy.Load(int3(cell, 0));
                                float canopy = saturate(localLoss / max(_HHPondShadow.r, 1e-6));
                                // Ease in from dry. The caster already fades with the grey sky.
                                float keep = min(sqrt(saturate(_RainIntensity)), saturate(_PondRainShadowKeep));
                                loss = max(loss, _HHPondShadow.rgb * (canopy * keep) * col.rgb);
                            }
                        }
                        col.rgb = (col.rgb - loss) / max(1.0 - _HHPondShadow.rgb * cast.y, 1e-6);
                    }
                }

                if (leftFoamOnly) col.a = leftFoamA * _SurfColor.a;
                shown = col;
                }   // the drawn edge
                }   // DRY GROUND STOPS HERE
                return shown;
            }

            // ==== THE DISPLACED VERTEX STAGE (ADR 0023) ===============================================
            // Each vertex lifts by
            //     lift = height * _WaveExaggeration * ShoreFade01(stillDepth, _ShoreFadeBand)
            // — Core ShoreFadeMath.DisplacedHeight, verbatim (the twin). The height comes from the
            // SAME WaveFieldSample the fragment paints with (the ONE-SEA rule: one deterministic
            // field, two sampling densities — the vertex grid instead of the pixel grid), at the
            // SAME visual frequency scale, so the geometry's crests sit under the painted crests.
            // The still depth is the SAME painted-seabed read the fragment's clip() gates on.
            //
            // THE SEAM (P1 integrity): the fade is EXACTLY 0 at and beyond the walkable waterline,
            // so displacement dies before it can contradict the clip() contour — which still reads
            // the UNDISPLACED ground position (worldXY carries the ground coords, not the lifted
            // ones). The walkable waterline and the clip contour stay byte-identical to the flat
            // pass's, at every tide, by construction.
            //
            // View z: a lifted crest also steps NEARER in the private z-buffer and the ground y
            // recedes at the iso elevation's cosine (_WaterIsoDepth = (cos elev, sin elev), the
            // spike's convention) — so if the screen mapping ever overlaps (it is provably monotone
            // at x1.5 for the reference sea, ADR 0023 §(2)), the nearer surface wins. Calibrating
            // hull-vs-water z (the waterline climbing the planking) is phase 3's work; within the
            // water itself this ordering is already correct. The y reference is the height map's
            // world-rect min (_HeightWorldMin) — ONE constant for the whole sea, so chunked meshes
            // share a continuous depth ramp with no seams at chunk borders.
            Varyings vertDisplaced(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS);
                float3 ws = pos.positionWS;
                float2 ground = ws.xy;                       // the UNDISPLACED ground position

                float vHeight;
                float2 vSlope;
                float vCrest;
                float vPrimCos;
                float vFreqScale = max(_OceanSwellScale, 1e-4) / WAVE_LEGACY_SCALE_REF;
                // The fetch envelope marched with the EXPLICIT-LOD seabed sampler — the vertex stage has no
                // derivatives. _HeightTex carries no mips, so LOD 0 IS the texture and this reads the same
                // elevations the fragment does: the displaced surface rides the lee the fragment draws.
                float vFetchEnv = FetchMarch01Lod(ground);
                // THE SEA'S REACH (the fragment's twin): a cut-off pool's vertices ride no swell.
                FetchFactors vFetchFactors = FetchFactorsFrom(vFetchEnv, SwellShelter01Lod(ground));
                float vSeaReach = SeaReach01(ground, _WaterLevel);
                vFetchFactors.low *= vSeaReach;
                vFetchFactors.high *= vSeaReach;
                WaveFieldSample(ground, vFreqScale, vFetchFactors, vHeight, vSlope, vCrest, vPrimCos);

                float stillDepth = _WaterLevel - SeabedElevationLod(ground);
                float fade = ShoreFade01(stillDepth, _ShoreFadeBand);
                float lift = vHeight * _WaveExaggeration * fade;   // UNCHANGED, operation for operation

                // ⭐ THE WAKE LIFT (water PR F, row 27) — the hull's own wave train, in the SAME frame the
                // swell displaces, added to the SAME height. Exactly 0.0 at either dial's passthrough and
                // for every hull at rest, so the sea a dial-0 plate photographs is bit-identical.
                //   * NOT multiplied by _WaveExaggeration: exaggeration means "draw the simulated sea
                //     taller than it is", and this train has no simulated twin to be taller than. The dial
                //     is in DRAWN metres, which is what makes an elevation plate readable.
                //   * DOES carry `fade`, so the train dies at the walkable waterline exactly as the swell
                //     does. Anything else would tear the coast that ShoreFade01 exists to keep whole.
                // While real hull waves are on (HullWaveBridge), they ARE the wake: the older hull-frame
                // train, which stood still on her like drawn lines, steps aside. Off, it draws as before.
                if (_HHHullWaveParams.w < 0.5)
                lift += WakeLiftHeight(ground) * fade;
                // REAL WAVES FROM HULLS: the rings every hull has laid, lifting the same height the swell
                // does, faded at the shore with it, so they run out where the sea runs out.
                if (_HHHullWaveParams.w > 0.5 && _HHHullWaveParams.x > 0.5)
                {
                    float hullWave;
                    float2 hullWaveSlope;
                    HullWaveSample(ground, hullWave, hullWaveSlope);
                    lift += hullWave * _HHHullWaveParams.y * fade;
                }

                ws.y += lift;
                ws.z += (ground.y - _HeightWorldMin.y) * _WaterIsoDepth.x - lift * _WaterIsoDepth.y;

                OUT.positionCS = TransformWorldToHClip(ws);
                OUT.uv = IN.uv;
                OUT.worldXY = ground;   // frag paints AND clips at the ground position — the lift
                OUT.cellLift = lift;    // (the art grid reads it: frag's ON THE SCREEN'S ART CELLS)
                return OUT;             // moves pixels, never the waterline contour.
            }
        ENDHLSL

        Pass
        {
            // Unlit transparent: the 2D renderer draws this; we light it ourselves (one implied sun, ADR 0006).
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // multi_compile (not shader_feature) so the height-map branch is ALWAYS compiled — WaterSurface
            // toggles _USE_HEIGHTTEX at runtime after baking, and a shader_feature variant absent from the
            // build would silently fall back to the off (uniform-deep) path.
            #pragma multi_compile_local _ _USE_HEIGHTTEX
            // Painted-texture branches: shader_feature (not multi_compile) — these toggles are baked into
            // the MATERIAL by the owner in the Inspector (NOT flipped by a runtime script, unlike
            // _USE_HEIGHTTEX), so only the combinations a shipped material actually uses need to compile.
            // shader_feature keeps the variant count minimal AND preserves the material's chosen keywords;
            // every branch is still syntax-checked by the importer. One _local keyword per slot.
            #pragma shader_feature_local _ _USE_SURFACETEX
            #pragma shader_feature_local _ _USE_FOAMTEX
            #pragma shader_feature_local _ _USE_CAUSTICTEX
            #pragma shader_feature_local _ _USE_SPARKLETEX
            #pragma shader_feature_local _ _USE_DEPTHRAMP
            #pragma shader_feature_local _ _USE_WHITECAPTEX
            #pragma shader_feature_local _ _USE_SEABEDTEX
            #pragma multi_compile_instancing
            ENDHLSL
        }

        // ==== PASS 2: THE DISPLACED SURFACE (ADR 0023 phase 2 — off-screen only) ==============
        // The sea as a real displaced mesh, drawn ONLY by IsoFacetHullFeature's HHWater renderer
        // list into the ADR 0022 off-screen recording: its own colour target (_HHWaterScreenTex;
        // alpha = the water's own translucency) sharing the facet pass's PRIVATE depth buffer —
        // never the scene depth buffer (a depth-writing mesh there punches holes in every later
        // sprite that z-tests; the ADR 0022 lesson, verbatim). The in-scene face of this pass is
        // the WaterOverlay quad (HiddenHarboursWaterOverlay.shader), which re-composes these
        // pixels through a SortingGroup exactly where the flat sprite sorts. The 2D renderer
        // never draws this pass (unknown LightMode) and the flat pass never draws off-screen —
        // the A/B toggle (DisplacedWaterSurface) shows exactly one of the two.
        // ZTest LEqual / clear-1 semantics on purpose: this is the STANDARD camera-matrices
        // RenderGraph path, where URP handles reversed-Z. The GEqual / clear-0 convention
        // belongs to raw hand-built command-buffer harnesses ONLY (ADR 0023's calibrated trap).
        Pass
        {
            Name "HHWaterDisplaced"
            Tags { "LightMode" = "HHWater" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertShown
            #pragma fragment fragDisplaced
            // multi_compile (not shader_feature) so the height-map branch is ALWAYS compiled — WaterSurface
            // toggles _USE_HEIGHTTEX at runtime after baking, and a shader_feature variant absent from the
            // build would silently fall back to the off (uniform-deep) path.
            #pragma multi_compile_local _ _USE_HEIGHTTEX
            // Painted-texture branches: shader_feature (not multi_compile) — these toggles are baked into
            // the MATERIAL by the owner in the Inspector (NOT flipped by a runtime script, unlike
            // _USE_HEIGHTTEX), so only the combinations a shipped material actually uses need to compile.
            // shader_feature keeps the variant count minimal AND preserves the material's chosen keywords;
            // every branch is still syntax-checked by the importer. One _local keyword per slot.
            #pragma shader_feature_local _ _USE_SURFACETEX
            #pragma shader_feature_local _ _USE_FOAMTEX
            #pragma shader_feature_local _ _USE_CAUSTICTEX
            #pragma shader_feature_local _ _USE_SPARKLETEX
            #pragma shader_feature_local _ _USE_DEPTHRAMP
            #pragma shader_feature_local _ _USE_WHITECAPTEX
            #pragma shader_feature_local _ _USE_SEABEDTEX
            #pragma multi_compile_instancing


            // ---- THE INTERIOR MASK (ADR 0023) -----------------------------------------------
            // The sea may not draw inside a boat. IsoFacetHullFeature's guard pass has already
            // written, for every pixel, whether the NEAREST hull surface there is an open interior
            // (cockpit sole, hold floor, working deck); this discards against it.
            //
            // `discard` kills the depth write as well as the colour, which is the whole point: the
            // pixel keeps the hull's depth, the hull fragment survives its own z-test, and the hull
            // overlay composes it — an interior that simply cannot be reached by the sea, at any
            // heading, with no footprint scan and no radius to guess wrong.
            //
            // Everything OUTSIDE the boat is deliberately left alone, so the waterline climbs her
            // planking truthfully and an outboard's leg and prop stay wettable. Declared in THIS
            // pass only — never at SubShader scope, where it would reach the Universal2D pass that
            // draws the in-scene Sea sprite and the owner's eight water presets.
            //
            // ⚠️ Reads a GLOBAL bound by the feature (and to a 1x1 BLACK fallback by
            // IsoFacetHullRegistry before it has ever run). Unbound, a sampler returns Unity's grey
            // placeholder ~0.5 and this test becomes a coin flip on whether the whole sea vanishes.
            Texture2D<float> _HHHullGuardTex;
            Texture2D<half4> _HHWaterCells;
            Texture2D<float4> _HHWaterGround;
            Texture2D<float4> _HHWaterSteps;

            Varyings vertShown(Attributes IN)
            {
                [branch] if (_HHWaterOnce > 0.0)
                {
                    // One triangle over the whole target; the fragment loads its place by pixel.
                    Varyings OUT = (Varyings)0;
                    OUT.positionCS = float4(IN.positionOS.xy, 0.5, 1.0);
                    return OUT;
                }
                return vertDisplaced(IN);
            }

            half4 fragDisplaced (Varyings IN) : SV_Target
            {
                // Reflection, curl and pond reads are in full camera pixels.
                if (_HHWaterStride > 0.0)
                    IN.positionCS.xy *= _HHWaterStride;
                else if (_HHHullGuardTex.Load(int3(int2(IN.positionCS.xy), 0)) > 0.5)
                    discard;
                [branch] if (_HHWaterStride < 0.0)
                {
                    // The camera may pan a fraction of a cell. Project the centre of
                    // this shown cell instead of anchoring a grid to the viewport.
                    float2 shown = IN.worldXY + float2(0, IN.cellLift);
                    float2 centre = (floor(shown * _PixelsPerUnit) + 0.5) / _PixelsPerUnit;
                    float2 liftD = ArtCellGradients(IN);
                    float2 stepXY = float2(hhWorldDx.x, hhWorldDy.y + liftD.y);
                    float2 px = IN.positionCS.xy + (centre - shown) / stepXY;
                    int2 cell = int2(clamp(floor(px / -_HHWaterStride), 0.0,
                                           _ScreenParams.xy / -_HHWaterStride - 1.0));
                    half4 shaded = _HHWaterCells.Load(int3(cell, 0));
                    if (shaded.a < 0.0) discard; // transparent wet pixels still write depth
                    return shaded;
                }
                [branch] if (_HHWaterOnce > 0.0)
                {
                    int3 at = int3(int2(IN.positionCS.xy), 0);
                    float4 ground = _HHWaterGround.Load(at);
                    if (ground.w < 0.0) discard;   // no sea here
                    IN.worldXY = ground.xy;
                    IN.cellLift = ground.z;
                    float4 steps = _HHWaterSteps.Load(at);
                    hhHeldWorld = float4(_HHWaterOnce, steps.x, 0.0, steps.y);
                    hhHeldLift = steps.zw;
                    hhHeld = true;
                }
                return frag(IN);
            }
            ENDHLSL
        }

        // The displaced sea's ground point, lift, depth and screen steps, nothing else (_HHWaterOnce).
        Pass
        {
            Name "HHWaterGround"
            Tags { "LightMode" = "HHWaterGround" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertDisplaced
            #pragma fragment fragGround
            #pragma multi_compile_local _ _USE_HEIGHTTEX
            #pragma multi_compile_instancing

            // One case is not the mesh's own: a trough on a steep bank with the land below it on the screen can lay
            // wet sea behind dry ground, and here the nearest sheet is kept even if dry. No weather at hand has shown it.
            void fragGround(Varyings IN, out float4 ground : SV_Target0, out float4 steps : SV_Target1)
            {
                float2 liftStep = ArtCellGradients(IN);
                steps = float4(hhWorldDx.y, hhWorldDy.y, liftStep);
                ground = float4(IN.worldXY, IN.cellLift, IN.positionCS.z);
            }
            ENDHLSL
        }

        // The shaded sea into its target with the mesh's own depth; a pixel the sea does not cover writes neither.
        Pass
        {
            Name "HHWaterResolve"
            Tags { "LightMode" = "HHWaterResolve" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertResolve
            #pragma fragment fragResolve
            Texture2D<half4> _HHWaterCells;
            Texture2D<float4> _HHWaterGround;

            float4 vertResolve(float3 positionOS : POSITION) : SV_POSITION
            {
                return float4(positionOS.xy, 0.5, 1.0);
            }

            half4 fragResolve(float4 positionCS : SV_POSITION, out float depth : SV_Depth) : SV_Target
            {
                int3 at = int3(int2(positionCS.xy), 0);
                half4 shaded = _HHWaterCells.Load(at);
                depth = _HHWaterGround.Load(at).w;
                if (shaded.a < 0.0) discard; // transparent wet pixels still write depth
                return shaded;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
