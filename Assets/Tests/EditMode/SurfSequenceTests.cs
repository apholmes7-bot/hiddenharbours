using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>B1: source/default guards run on CI. Render acceptance is deliberately NOT a
    /// C# reimplementation of the HLSL gate. Null-device cases skip, never certify the look.
    /// GPU measurements use the shipped shore fixture, actual production shaders and public maths.
    /// No dependency on the uncommitted B1Capture assembly or its evidence.</summary>
    public class SurfSequenceTests
    {
        // feat/water-combined-2, the two picture judges' second look at the joined water: { the line Water.mat
        // ships now, the line it replaced ("" = a key the material did not carry) }. Exactly these values are
        // authorized; each maps back before the older checks. WaterJoinedLookTests pins the direction of each.
        static readonly string[][] JoinedLookMoves =
        {
            new[] { "    - _PondShadowRelief: 0.15\n", "    - _PondShadowRelief: 0.56\n" },
            new[] { "    - _PondShadowWeather: 1\n", "    - _PondShadowWeather: 3\n" },
            new[] { "    - _CapCrest: {r: 1, g: 0.4, b: 0.2, a: 0.9}\n", "    - _CapCrest: {r: 1, g: 0.7, b: 0.38, a: 1}\n" },
            new[] { "    - _StormLaneVary: {r: 1, g: 0.6, b: 0.3, a: 0.2}\n", "    - _StormLaneVary: {r: 1, g: 0.6, b: 0.3, a: 0.6}\n" },
            new[] { "    - _StormFoamLaneForm: {r: 1, g: 9, b: 0.45, a: 2}\n", "    - _StormFoamLaneForm: {r: 1, g: 9, b: 0.55, a: 3}\n" },
            new[] { "    - _RippleStrength: 0.36\n", "    - _RippleStrength: 0.12\n" },
            // The look judged against the game (feat/water-pass-6-1): the fine ripples ran as a fingerprint grain over all
            // dark water, the slow bow ripple was one drawn double line, the moon's path showed at a tenth of its strength
            // and rain rings had all but gone from the sea. Exactly these values are authorized.
            new[] { "    - _RipplePatch: {r: 1, g: 0.72, b: 0.4, a: 0.12}\n", "    - _RipplePatch: {r: 1, g: 0.15, b: 0.5, a: 0.12}\n" },
            new[] { "    - _SurfaceBreak: {r: 1, g: 1.2, b: 2.5, a: 1}\n", "    - _SurfaceBreak: {r: 1, g: 2.35, b: 3, a: 1}\n" },
            new[] { "    - _SlowBow: {r: 0.13, g: 1.4, b: 0.07, a: 0.45}\n", "    - _SlowBow: {r: 0.44, g: 1.65, b: 0.13, a: 0.42}\n" },
            new[] { "    - _MoonGlitter: 2\n", "    - _MoonGlitter: 1\n" },
            new[] { "    - _MoonStrength: 1.8\n", "    - _MoonStrength: 0.9\n" },
            new[] { "    - _RainSpeckSoft: {r: 0.45, g: 0, b: 0, a: 0}\n", "    - _RainSpeckSoft: {r: 0.75, g: 0, b: 0, a: 0}\n" },
            new[] { "    - _CloudStrength: 0.15\n", "    - _CloudStrength: 0.3\n" },
            new[] { "    - _SunGlintSea: {r: 0.6, g: 0.36, b: 0, a: 0}\n", "    - _SunGlintSea: {r: 0.3, g: 0.36, b: 0, a: 0}\n" },
            new[] { "    - _EnvelopeBandDitherWin: 0\n", "" },
            new[] { "    - _SurfArrivalCover: 0.1\n", "    - _SurfArrivalCover: 0.47\n" },
            new[] { "    - _SurfShoreLip: {r: 0.12, g: 0.6, b: 0.5, a: 1}\n", "    - _SurfShoreLip: {r: 0.25, g: 0, b: 0, a: 0}\n" },
            new[] { "    - _SurfShoreAge: {r: 1, g: 0.3, b: 0.9, a: 1.5}\n", "    - _SurfShoreAge: {r: 1, g: 0.45, b: 0.9, a: 1.5}\n" },
            new[] { "    - _BeamLitStrength: 1.2\n", "    - _BeamLitStrength: 1.6\n" },
            new[] { "    - _BeamReliefMaxGain: 2\n", "    - _BeamReliefMaxGain: 2.5\n" },
            new[] { "    - _BeamReliefStrength: 1.4\n", "    - _BeamReliefStrength: 1\n" },
            // Lamp glow on the moonlit night sea: the clouds there take their full share of the moonlight (the shader default is 0.35). Exactly that value is authorized.
            new[] { "    - _CloudMoonlitVis: 1\n", "" },
        };

        const string WaterPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string AdvectPath = "Assets/_Project/Art/Shaders/HiddenHarboursFoamBufferAdvect.shader";
        const string Dial = "_SurfFringeSequenceStrength";
        // Approved calmer St Peters swell (fix/harbour-shelters-swell). The control pins the whole
        // shader outside B1 and F2, including the new uniform, SwellHarbourTransmission and its
        // call in SWELL_MARCH_BODY before the terrain march. No surf or bore calculation changed.
        // Mid-tide beach 01: the shared lip and sheet mask leaves the bore and deposited front intact.
        // Add rough-water contact in the storm composite, separate from the bore and beach.
        // Depth step colour, ripple phase and moon facets only. The surf clock is unchanged.
        // Add slow hull contact after the grade. The surf source and control share that path.
        // Vary sheltered water colour only. No change to the drawn edge, tide or bore.
        // Share displaced colour on the shown art grid. Native hull depth, both clip gates and bore paths unchanged.
        // One shared colour entry point, with the interior mask on the native pass only.
        // Break up visible breaker colour and residue after tone rounding. No change to the march, front or clocks.
        // Round the slow pressure ridge inside the moving-hull gate. No surf or fast-wake arithmetic changed.
        // Use the forebody length for the lead and keep the echo nearer the stem.
        // Share the existing art-cell gradients and leave the wash cap last.
        // Keep the harbour transmission and feather before the shared swell march.
        // Attenuate excess column light only inside the existing flooded wash band.
        // Bound the shore churn drift on bends and vary the breaks across the drawn front and residue.
        // Ease the first undithered depth stop under the high wash without raising any channel.
        // Limit the torn rim to the live beach lip and fade after the common bed composite.
        // Keep boat foam its own look off the breakers; open the breaking foam and the lip in uneven patches; read the swash's
        // offset at the waterline, not along the shore tangent; leave the slow bow ripple as two shoulders;
        // flat tones and scattered glints on calm water; no march, front, clock or height changed.
        // The changes after that do move the breaker as drawn: its march step and sheet front bend by _SurfEdgeBend, the wash
        // lip stands in lobes (_WashLipLobes), a weak crest on a steep shore lays no sheet (_SurfWeakCrest), and old foam keeps
        // a least wash share at the breaker's outer edge (_SurfShoreResidue.w). Each dial at 0 is the arithmetic before it.
        // The sea shaded once where art cells cannot be shared: the displaced vertex stage moved unchanged into the shared block,
        // two passes added (HHWaterGround, HHWaterResolve). No surf, bore, march, clip or clock term moved.
        // Work whose result is multiplied by 0 or thrown away is skipped, and the four side samples of the waves are taken once and shared.
        // Same arithmetic wherever it is drawn; the card rounds a handful of pixels in rough views one step the other way.
        // The loops over the wave trains, the lifted wakes and the marches stay loops ([loop], not [unroll]), with the same fixed
        // bounds and the same arithmetic in them: the compiler is done in two thirds of the time. No term moved.
        // The boats' wake: old wake foam crumbles into flecks (FoamFlecks) and a motor boat's V breaks along its crests
        // (MotorVCrestFoam). Both are off wherever the surf rules. No surf, bore, march, clip or clock term moved.
        const string BaseWaterHash = "c03a498857ae447231b73030c79749e1a522d19fe5086f879277c321f41ac533";
        // Re-approved at the water merge (feat/water-combined, 12-20): the open sea (b9b3b396), the beach surf (0207ab0d)
        // and the sheltered water (2360d802) joined in one file, each region's dials as approved; RainSpecks passes the
        // sheltered sea reach through to RainRings; the storm lanes multiply by HullFootprintKeep, exactly 1 with no hull
        // published. No surf, bore, march, clock or B1 term moved.
        // Re-approved at the beach arrival (feat/beach-surf, 12-18). _SurfArrivalCover lifts the crest body
        // and new wash while keeping the torn rim brighter. Its default (0) keeps the older arithmetic.
        // Re-approved at the beach crest (feat/beach-surf, 12-18). _SurfContrast thins deposited foam in patches
        // and lifts the travelling lip's white tone. Its default (0, 0, 0, 0) keeps the older arithmetic.
        // Re-approved at the high-water fringe (feat/beach-surf, 12-18). _WashHighWater varies the sand foam
        // and keeps short white strokes along the wash. Its default (0, 0, 0, 0) keeps the older arithmetic.
        // Re-approved at the low-tide bank tips (feat/beach-surf, 12-18). _SurfBankTaper breaks the wet lip
        // at turns, retains broken foam on narrow banks and narrows the stroke approaching a bend.
        // Its zero default keeps the older arithmetic. The sweep, wet edge and deposit clock are unchanged.
        // Re-approved at the surf overlap (feat/beach-surf, 12-18). The deposit shows through the lip in patches
        // and keeps its local freshness at the join. _SurfOverlap at its default (0, 0, 0, 0) keeps the older arithmetic.
        // Re-approved at the flooded sand lip (feat/beach-surf, 12-18). The projected lip and its last carry
        // at the still line drain in patches. _SurfLipDrain at its default (0, 0, 0, 0) keeps the older arithmetic.
        // Re-approved at the finer beach drain (feat/beach-surf, 12-18). _WashDrainDetail splits the
        // sample grids for smaller gaps in the wash and sand foam. Its default (0, 0, 0, 0) keeps the older arithmetic.
        // Re-approved at the beach drain (feat/beach-surf, 12-18). _WashDrainPatches groups the frozen sand
        // remnants and the ageing wash through the rim beyond the break. Its default (0, 0, 0, 0) keeps
        // the older arithmetic. The travelling lip, sweep and deposit clock are unchanged.
        // Re-approved at low tide and the bars (feat/beach-surf, 12-18). _SurfBank tapers the lip and opens
        // the foam left on shallow banks. _WashBend caps the wash line at tight turns. Both at their defaults
        // (x 0) keep the older arithmetic. No edge, clip, march, clock or deposit term moved.
        // Re-approved at the beach surf join (feat/beach-surf, 12-18). The travelling lip meets the sand
        // at the still line and overlaps the older wash on the surf's opening field. _SurfJoin at its default
        // (0, 0, 0, 0) keeps the older arithmetic. No march, deposit or clock moved.
        // Re-approved at the travelling breaker lip (feat/beach-surf, 12-18). The lip advances within each march
        // step and carries across a crest reset for at most the sheet build interval. _SurfLipTravel at its
        // default (x 0) keeps the older arithmetic and draw gate. No bore, sheet or deposit clock moved.
        // Re-approved at the breaker band (feat/beach-surf, 12-17). The thrown lip over water steps down behind
        // the crest after its wash tones (twins ShoreSurfLipTrail01 and ShoreSurfLipTone01). _SurfLipTones at
        // its default (y 0) keeps the older arithmetic bit-exact. No bore, march, clock or sweep term moved.
        // Re-approved at the beach surf's second pass (feat/beach-surf, the blind verdict of 12-17: the arrival lost its
        // weight, the lip's holes were round soft stains, the sheet behind an even veil): the shore surf opens where its churn,
        // read before the evening and ragged by a finer second read, falls under a threshold growing from the lip's leading
        // edge through its back into the older sheet (_SurfShoreOpen, a hard step; twins ShoreSurfLipBehind01,
        // ShoreSurfOpenField, ShoreSurfOpenThreshold), and the bore's residue under the look opens on the same field as it
        // ages, its colour in flat tones from a broad freshness read (_SurfShoreResidue; twins ShoreResidueOpenThreshold,
        // ShoreResidueFreshTone); and the lip's width share is taken by the look worn off the beach only (surfLook less
        // surfShore; twin ShoreSurfLipWidth gains the shore share). Both new dials at 0 are the first pass's arithmetic; no bore, march, clock, sweep,
        // gate or run-up term moved and the hull reads nothing new.
        // Re-approved at the beach surf (feat/beach-surf, the beach audit of 12-17: a solid white band, a straight cut across
        // it, slabs on the bars at low tide, like-sized bites in the foam left on the sand): the shore surf's look is floored by
        // _SurfShoreLook on every breaker (surfLook; the shore zone still gates the box and the envelope reads, twin
        // WaterSurface.ShoreSurfLook01), and the bore's residue in the foam buffer is read by the same look (washZone); in the water its weight takes an aged share before the tone ladder, the top tone kept
        // within _SurfShoreAge.x seconds of the sheet's own front and the fresh lip capped up to _SurfShoreAge.z (twins
        // ShoreSurfAgeRead, ShoreSurfFresh01, ShoreSurfAgedShare01, ShoreSurfFreshCap); and the left foam reads its own churn
        // frozen at its crest's time through _WashLeftFoamForm (LeftFoamCrestChurn, twins LeftFoamCrestSeconds and
        // LeftFoamChurnMix01). Every dial at its default (0; x 0; x 0) is the older arithmetic bit-exact; no bore, march, clock,
        // sweep, gate or run-up term moved, the hull reads nothing new, and the B1 blocks are byte-identical.
        // Re-approved at the shore steer's dry-land reach (fix/water-swell-steer-near-shore-only, the spring-low pale lines
        // over the deepened St Peters shelf, under the owner's ruling of 12-04 to deepen the seabed): SwellDir and
        // FoamDriftDir read ShoreSteerDir in place of ShoreDir, which keeps the shore direction only where dry land at
        // _WaterLevel lies uphill within _ShorewardDryReach (full within _ShorewardDryFull; twin WaterSurface.ShoreDryDistance
        // and ShoreDryKeep); reach 0 is ShoreDir bit-exact. Only the steer's direction moved: the breaker refraction, the beach
        // swash and the shore helpers copied into the foam pass still read ShoreDir; no surf, bore or wash term moved, and the
        // B1 blocks are byte-identical.
        // Re-approved at the shore finish (fix/shore-wash-colour, the take-six look: a teal strip at the rock foot and a
        // checker in the backwash): one hard wash band (washBand) gates the floor in the shallows off inside the run-up wash
        // under _WashFloorPainted (the bed stays the painted bake; twin ShallowsFloorMath.ReadsFloor) and mutes the depth
        // bands' Bayer window there under _DepthDitherWashMute (twin WhitecapSalienceMath.WashDitherWindow); both 0 are the
        // older arithmetic bit-exact; no surf, bore, wash or foam term moved, and the B1 blocks are byte-identical.
        // Re-approved at the arrival (fix/shore-wash-colour, the owner's look of 11-29: "then just appears quickly"): the bore's
        // sheet is born where a front has got to, from _SurfSheetSweepFromMetres seaward of the waterline in at _SurfSheetSweepMps
        // and up the sand at _SurfSheetSweepUpMps (SurfSheetSweepDelay, twin BreakerMath.SheetSweepDelaySeconds / BoreSheetSwept01),
        // and the foam a crest leaves on the sand ages from that same arrival; every dial 0 is the older arithmetic, bit-exact,
        // and the B1 blocks are byte-identical.
        // Re-approved at the drain (fix/shore-wash-colour, the owner's look of 11-28: the shore foam "vanishes then just
        // appears quickly, its like theres two foam bands"): the foam left on the sand steps down through flat tones
        // (LeftFoamDrainStep under _WashLeftFoamDrainTones, spread in time by the churn through _WashLeftFoamBreakup, its top
        // tone moved to the sheet's edge tone by _WashLeftFoamJoin), the crest before's foam keeps draining one period older
        // (_WashLeftFoamCarry, its reach from the run-in two periods back), the wash's surf tones step on down the same
        // ladder under the edge cut (ShoreToneDrain), and the bore's sheet builds over _SurfSheetBuildSeconds; every dial 0
        // is the older arithmetic, and the B1 blocks are byte-identical.
        // Re-approved at the flat-toned sea (fix/shore-wash-colour, second pass): the bed under the water fades as one banded value
        // through FloorFadeWeight under _FloorFadeOneTone with _FloorFadeTint of the per-channel fade kept as a tint, the cloud
        // reflection goes to _CloudTones flat tones through CloudToneFlat, and the drift lanes to _DriftLineTones flat tones through
        // DriftLaneTone; 0, 0 and 0 are the older arithmetic bit-exact; no surf, bore, wash or foam term moved.
        // Re-approved at the shore wash colour (fix/shore-wash-colour, the owner's look at the shoreline of 11-28, the orange and
        // blue water at the edge): the barrel's hollow takes _SurfBarrelBodyShare of its colour from its own water at
        // _SurfBarrelBodyDark of its brightness, the wake walk's mid stop keeps _WakeBodyLiftChroma of the lifted water's colour
        // (BodyLiftChroma, twin WakeFoamAgeing.BodyLiftChroma), and inside the wash the surf's sheet, lip and barrel weights go to
        // the shore's flat tones through WashSurfTone under _WashSurfTones; 0, 1 and 0 are the older arithmetic bit-exact; no bore,
        // march, timing or gate term moved, and the B1 blocks are byte-identical.
        // Re-approved at the shared art-grid gradients (fix/water-on-the-art-grid): hhWorldDx and hhWorldDy move into the
        // caustic include so its vein reads take the same explicit gradients as the sea's; only that declaration moved.
        // Re-approved at the sea on the art grid (fix/water-on-the-art-grid, the no-mixels ruling of 11-26): the fragment
        // shades at the art cell's centre behind _ArtGridSnap, the implicit-mip reads read level 0 or explicit gradients
        // from the true world point, the shore foam's coverage and the wet film go to hard-threshold tones (ShoreToneHard, no dither),
        // and the depth ramp's bands are dithered inside _DepthBandDitherWin; the B1 blocks are byte-identical.
        // Re-approved at the foam band's ground bound (fix/stp-shoreline-repeat, the Whelps shelf sheets of 11-26): the
        // shore fringe's foamEdge reads its depth through foamBandDepth, _FoamWidth capped at _FoamBandMaxMetres x the
        // local slope already sampled (shoreSlope), floored at _FoamBandSlopeFloor; _FoamBandMaxMetres 0 is the older
        // band bit-exact; no surf, bore, wash, march or gate term moved, and the B1 blocks are byte-identical.
        // Approved b5825e1f; re-approved at W1 Phase D (#932, owner d20) and C2a Phase D (owner, clarity 1) and at water gains B7 (#992, the seat's lean under the standing word of 10-29) and at crest glow L1 (#1004, the owner's ruling of 11-01) and at the foam lattice hash (the open-sea repeat fix, a named moved premise) and at the run-up wash (fix/shore-runup-foam, the owner's shore clip review of 11-15) and at the run-up wash v4 (fix/shore-runup-foam, the owner's v3 clip review of 11-15) and at the shore-normal pulse (fix/shore-runup-foam, the owner's v4 clip review of 11-15) and at the wash v7 (fix/shore-runup-foam, the PR 1225 editor look of 11-15) and at the wash v8 (the f07a839 editor look of 11-15) and at the wash v9 (the 7e16896 editor look of 11-15) and at the kelp under the water (feat/kelp-reads-under-water, the weed's clarity in the seabed composite, outside the surf paths) and at real hull waves (feat/real-wake-waves, the owner's ask of 11-17) and at the hull waves' soft look (feat/real-wake-waves, the owner's look of 11-19) and at the one foam sheet (feat/one-foam-everywhere, the owner's rulings of 11-19: the shore line, then the caps and surf, then the storm streaks, then the convergence foam, then the caps' and streaks' amounts tuned from the looks, then main merged in under the same ruling, then the wash in the run-up through the sheet under the owner's ruling of 11-19, "Yes, unify surf": its join, amount and backwash age, join 0 the older smooth sheet bit-exact, then the wash's amount tuned from the looks, then the owner's oar look of 11-19: the open-water foam read soft and torn through _FoamSheetEdge, both dials 0 the older point read bit-exact, and the hull waves' low-light share laid after the palette grade, 0 at noon, then the owner's oar look of 11-19 again: the one sheet's band edges broken by a fixed torn world noise through _FoamSheetDither (x 0 the Bayer cell, bit-exact), and a short hull's rings packed with a negative width drawn as broken arcs through _HHHullWaveArcs, every other ring bit-exact; no surf, bore or wash term moved) and at the cut-off pools (fix/cut-off-pools-stay-still-impl, the owner's ask of 11-19 that a pool the falling tide has cut off stays still: the sea's reach multiplies the swell, the surf's outputs, the drawn edge's swash, the wash and the shore line; exactly 1, so bit-exact, wherever no reach map is bound or the water is joined to the sea) and at the shore-wave turn (feat/waves-follow-the-seabed: each train cross-faded toward a copy along the shoreline contours inside the shore band, bend 0 or no field the straight sum bit-exact; no surf, bore or wash term moved) and at the shore whitecaps (feat/whitecaps-meet-the-shore, the owner's ruling of 11-20 that the whitecaps turn and fade near shore: inside the same shore band the wind caps and storm streaks thin out by area and swing blob by blob onto the turned crest line, both dials 0 or no field the caps and streaks bit-exact; no surf, bore or wash term moved) and at the dusk lighting pass (fix/dusk-lighting-pass, the owner's ruling of 11-20 that dusk may be fixed with game lighting changes: NightFactor gains a sun-elevation cutoff through _NightSunCutoff so the moon and stars stay off while the sun is up, 0 the older darkness-only gate bit-exact; no surf, bore, wash or foam term moved) and at main merged into the shore whitecaps (the dusk lighting pass, the shore-wave turn and the shore whitecaps together, each as approved; no term of any moved) and at the motor V wake (feat/motor-v-wake, the owner's ask of 11-21 to make motored boats a V wake: a hull wave ring packed with its hull's travel keeps only the arcs on the arms of her V through _HHHullWaveV, the reach slot now carries that travel and the reach is worked out of the band radius and width, the same number; a ring with no travel, the rowed dory's and every splash's, bit-exact; no surf, bore, wash or foam term moved) and at the smooth V arms (feat/motor-v-wake, the owner's look of 11-21 to smooth the arms and drop the repeating half circles: a V ring draws the straight piece of her arm it touches, its crests locked to its front, its arm span in the width slot and its width from k and its least length from that span through _HHHullWaveV2; a ring with no travel bit-exact; no surf, bore, wash or foam term moved) and at the V's dusk lift (feat/motor-v-wake, the owner's look of 11-22 that the V's waves read too hard at sunset: the low-light share is lerped toward its own gain in _HHHullWaveLowLight.w by the V's share of the wave, summed by height in the loop; where only rowed rings reach, bit-exact; noon untouched; no surf, bore, wash or foam term moved) and at main merged into the motor V wake (the boat reflection and the motor V wake together, each as approved; no term of either moved) and at the low-sun sea (fix/sunset-row-water-and-foam, the owner's ask of 11-21 to fix the sunset water colour and the foam on it: inside one window over the sun's elevation the sky's glow is added with the sky mirror through _LowSunSheen, the finished sea keeps a share of its own hue through _LowSunHueHold, the hull waves' low-light share is scaled by the sheen's lift, and the sun path may be drawn as sparkles through _SunGlitterForm; every default the older arithmetic, and the window's weight exactly 0 at high sun and at night; no surf, bore, wash or foam term moved) and at the rejoin pale band (fix/pool-rejoin-no-pale-band, under the owner's ask of 11-20 that cut-off pools stay still: the fringe's hand-back to the wash reads the open sea's presence, so a reconnecting pool's shallows are no longer handed back to the fringe at part strength while the reach blends; exactly the older arithmetic wherever the reach is 1, so the open sea is bit-exact; no surf, bore or wash amount moved) and at the young ring's tear (fix/pale-block-ahead-of-bow, the sunset rowing clip's pale block ahead of the bow: a short hull's ring is torn into arcs only as it opens, over _HHHullWaveArcs.z band widths of its front, HullWaveMath.ArcTearShare's twin; z 0 tears from birth bit-exact, a whole ring and every V ring untouched; no surf, bore, wash or foam term moved) and at main merged into the young ring's tear (the shore wash lee fade of fix/shore-wash-hard-edge, _BoreLeeFade growing the lee lattice and the run-up's share of the edge and its left foam with the break depth, and the young ring's tear together, each as approved; no term of either moved) and at the thin edge (fix/thin-edge-marbling, under the owner's ask of 11-20 for a shore that reads natural: the swash's along-shore desync fades out on near-flat beds and the drawn edge ends in a thin film, both dials 0 bit-exact; the caustic include takes its full path; no surf, bore or wash amount moved) and at the wash lip (fix/thin-edge-marbling, the second pass: the wash's white line sat on clear film past the water, so it moves inside the film and is drawn through the one foam sheet, and the bore keeps the probe's own envelope while only the wash reads the lee lattice's ramp; the lip dials 0 are bit-exact, and with the lee width 0 the bore and the wash read one envelope as before) and at main merged into the wash lip (the young ring's tear of fix/pale-block-ahead-of-bow and the thin edge and wash lip together, each as approved; the shore wash lee fade was already on both sides, so it is taken once; no term of either moved) and at the still-water lip and the envelope read (fix/thin-edge-marbling, the final pass: under the owner's word of 11-23 that the wash lip may read stronger, the lip reads younger through _ShoreThinEdge.z where its width reaches past the film onto full water on a shore no bore runs up, a flat and a bore's run-up keeping their age, 0 bit-exact; and the shore zone and the gate's depth are worked out before the fetch reads, which are taken only where the break gate can open or a shore consumer of the envelope can be non-zero, past which no pixel reads them, so the picture is unchanged; no surf, bore or wash amount moved) and at the calm mirror (feat/water-true-mirror, under the owner's ruling of 11-23 that the calm mirror is a true reflection: the water's blend writes its own alpha with Zero OneMinusSrcAlpha so the mirror can find the water's pixels, the colour blend unchanged, and the object reflection's strength is multiplied by 1 - _HHCalmMirrorHandover, a global that stays 0 while the mirror dial is 0, as it ships, so the share is x1 exactly; no surf, bore, wash or foam term moved) and at the smooth shore foam (fix/shore-foam-smooth, the owner's ask of 11-25 that the shoreline foam lose its marbling: the shore surf's churn and the left foam's churn are flattened toward their middle through _WashSurfEven before the threshold, and the shore's own foam, the wash, its lip and the shore line, reads the one lace broader and fainter through FoamSheetShoreLace (_ShoreLaceSize, _ShoreLaceContrast); the breaker's own churn and lace beside a beach are evened and calmed by the same dials times the shore share, which is 0 behind a bar and on the open sea; 0, 1 and 1 are the older arithmetic bit-exact; no bore, march, timing or gate term moved, and the wake, caps and streaks keep the full lace) and at the warm light (fix/dusk-sea-reads-as-water, under the owner's ruling of 11-20 that sunset lighting may be changed through data: above the low-sun window, under a coloured day/night tint, the sky mirror keeps a share of its own sky colour and the finished sea a share of its hue through _WarmLight, weighed by the tint's saturation and by 1 - the low-sun weight; x = y = 0, a grey tint, no cycle, or inside the low-sun window are the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the drifting sun sparkles (fix/water-reflection-faults, the dusk clip's fixed yellow dashes: the sparkle grid is read at the world point plus SunSparkleDrift, the wind chop's own direction and speed times _SunGlitterDrift, twin WaterLowSun.SparkleDrift; 0 is the world-fixed grid bit-exact; no surf, bore, wash or foam term moved) and at the night stars off the short lattice (feat/open-sea-water, the open-sea audit's grid of night glints: the star cell and its twinkle phase read FoamHash21 in place of Hash21, whose 50 x 20 cell period put the same stars back every 2.9 m up the screen; Hash21 itself is untouched; no surf, bore, wash or foam term moved) and at the open-sea ripple patches (feat/open-sea-water, the open-sea audit's even grating of fine stripes: the ripple band's amplitude is multiplied by RipplePatchMask, two octaves of the foam lattice carried downwind and thresholded through _RipplePatch, twin WaterRipple.PatchMask01; x 0 skips the read, bit-exact; the PPU 24 note on the wavelength is brought up to the shipped PPU 32; no surf, bore, wash or foam term moved) and at the open-sea lane form (feat/open-sea-water, the audit's foam tracks joined into H, U and zigzag shapes: the storm lanes and the shore crest bins read StormFoamLaneRidge, which under _StormFoamLaneForm lays never-joining lanes on a monotone cross-wind phase cut into tapered pieces, and the blow rises by its own exponent, twin StormFoamLaneMath; x 0 is the older ridge and ease-in bit-exact; the lanes still reach the one foam sheet as before; no surf, bore or wash term moved) and at the open-sea cloud anchor (feat/open-sea-water, the audit's pale bands that rode the glass: the cloud reflection is measured from _CloudCameraShare of the camera's ground position, twin WaterReflection.CloudAnchor; 1 is the camera, bit-exact; no surf, bore, wash or foam term moved) and at the mirror's soft knee (feat/open-sea-water, the audit's thin bright scratches over a calm sea: the mirror's tilt is read through its square under _MirrorTiltSoft, twin WaterReflection.MirrorShare, so the cusp at zero slope no longer draws a line along every crest and trough; 0 is the cusp bit-exact; mirror strength, sheen and the object reflection untouched; no surf, bore, wash or foam term moved) and at the caps on the steep waves' crests (feat/open-sea-water, second pass: no whitecap could be seen at Moderate or in a storm: under _CapCrest the envelope lifecycle's caps give way to CapOnCrest read on WaveCapCrest, each train's unsharpened phase scaled by its fetched steepness against the steepest's, the highest winning and its turned copy blended as WaveFieldSample blends it, the onset falling to _CapCrestStorm with the sea, broken by _CapCrestBreak and gated on the local fetched amplitude, twin WhitecapCrestMath; x 0 skips it bit-exact; the caps still reach the one foam sheet and its age walk as before; no surf, bore or wash term moved) and at the wave faces (feat/open-sea-water, second pass: the travelling waves could not be followed from Moderate up: the relative swell read's face shade is lifted by _FaceRead over the roughness, twin WaveFaceReadMath; x 0 is the shipped read bit-exact; no surf, bore, wash or foam term moved) and at the broken ripples (feat/open-sea-water, second pass: an 18 px period inside the patches: under _RippleBreak two side trains at their own spacing and direction mix in by slow noise at constant power and the crests are staggered, twin WaterRipple.BrokenSine and BreakWaveNumbers; x 0 is the single train bit-exact; no surf, bore, wash or foam term moved) and at the drift line pieces (feat/open-sea-water, second pass: the long smears like tube lights: under _DriftLineBreak the lanes are cut into tapered pieces along the flow and dimmed, twin WaterDriftLines.Piece01; x 0 is the whole lane bit-exact; no surf, bore, wash or foam term moved) and at the night glints (feat/open-sea-water, second pass: square blocks of light on the night sea: under _StarGlint each star is a small irregular glint lit by the surface tilt, twin StarGlintMath; x 0 is the older star bit-exact; no surf, bore, wash or foam term moved) and at the sun glint's ceiling (feat/open-sea-water, second pass: a soft gold speck off the art grid, one glint bloomed by the grade: under _SunGlitterCeil one glint adds at most y, twin WaterLowSun.GlintCeiling; x 0 is the older glint bit-exact; no surf, bore, wash or foam term moved) and at the crest lips (feat/open-sea-water, third pass: the caps read as flakes and shards all leaning one way: under _CapLip the crest's whole band is torn by a field laid along the winning train's crest, which WaveCapCrest now hands out, its edges roughened by the wind field through _CapLipShape, fresh at the core, older at the foot and past the crest, the residual walking on into the one sheet's holes, twin WhitecapCrestMath.Lip; x 0 is the torn caps bit-exact; no surf, bore or wash term moved) and at the lanes the caps leave (feat/open-sea-water, third pass: long grey ribbons all alike: under _StormLaneVary the lanes are cut shorter and more broken by _StormLaneTrim, swell and pinch along each piece, a share is dropped, and their age spreads with their amount, twin StormFoamLaneMath.Trimmed; x 0 is the older lane bit-exact; no surf, bore or wash term moved) and at the faces in ordinary weather (feat/open-sea-water, third pass: a breeze and golden hour too flat: under _FaceReadLow the facing is sharpened and added at the face shade's own ceiling over a roughness window that closes before a storm and lifts at a low sun, twin WaveFaceReadMath.LowAdd; x 0 adds nothing, bit-exact; no surf, bore, wash or foam term moved) and at the moon's facets (feat/open-sea-water, third pass: a blurred disc with smoke under it: under _MoonFacet the disc's edge and the path are art-pixel runs lit by the surface tilt where a hash falls under the old envelope, so the old shape and darkness are kept, twin StarGlintMath.MoonFacet; x 0 is the older disc and path bit-exact; no surf, bore, wash or foam term moved) and at the swell's relief (feat/open-sea-water, fourth pass: a breeze, golden hour and Moderate read as drifting grey haze: under _FaceReadLift the ordinary-weather face add's ceiling is raised by x and the low sun keeps y of its gain, twin WaveFaceReadMath.LowAddLifted; (1, 1) is the third pass's add bit-exact; no surf, bore, wash or foam term moved) and at the caps' ageing (feat/open-sea-water, fourth pass: solid brilliant caps, a storm's like floating ice with empty water between: under _CapLipAge a lip's inside ages where the wind field is low, above a floor, and a storm lays old torn remnants between its caps, twin WhitecapCrestMath.LipAged; (0, 0, 0, any) is the third pass's lip bit-exact; no surf, bore, wash or foam term moved) and at the storm lanes' ageing (feat/open-sea-water, fourth pass: pale lenses that slid along without changing: under _StormLaneAge a slow field adds to the lanes' age as they travel, so the one sheet's age tear opens them and the walk fades them, twin StormFoamLaneMath.Aged; x 0 is the third pass's lanes bit-exact; no surf, bore, wash or foam term moved) and at the caps' tapered ends and trail (feat/open-sea-water, closing pass: caps read as rows of upright blunt teeth and a storm left little behind its breaking crests: under _CapLipTaper a lip's height up the band is cut toward a flake's ends, and under _CapTrail torn foam lies down a storm crest's back, fresh at the crest and older toward the trough, twin WhitecapCrestMath.LipShaped; both x 0 is the fourth pass's lip bit-exact; no surf, bore, wash or foam term moved) and at the sun streak's glints (feat/open-sea-water, closing pass: a breeze drew looping hairlines: under _SunStreakBreak the streak's ridge is cut into short pieces that ride its drift, a share dropped and the rest drawn flat, twin WaterReflection.StreakPiece; x 0 is the ridge bit-exact; no surf, bore, wash or foam term moved) and at the crisp sun glints (feat/open-sea-water, sixth pass: the breeze's glints too faint and its sea like fog, golden hour empty: under _SunGlintCrisp a kept streak piece facing the sun shines x brighter and keeps z of a low sun in the glitter's warm colour, and the tilted share of the sky reflection takes light and dark from the surface noise by w, twin WaterReflection.CrispGlint, GlintSkyShare and FaceLight; both kept by a smoothstep of the sea state over _SunGlintSea so a calm keeps its mirror and a fog its grey, twin WaterReflection.GlintSeaGate; x and w 0 is the closing pass bit-exact; no surf, bore, wash or foam term moved) and at the caps' thinned and broken ends (sixth pass: cap ends still blunt: under _CapLipEnds the tearing field grows by z, the lip's height is cut on the square of its distance from the tear within y, and the last cells within w of the tear are kept by a hash, twin WhitecapCrestMath.LipEnded; x and w 0 is the closing pass's lip bit-exact; no surf, bore or wash term moved) and at the screen's art cells (sixth pass: foam and highlights drawn in part art cells: under _ArtCellSnap the fragment is snapped where the displaced stage shows it, ground plus the lift it passes in TEXCOORD2, and read back at that cell's ground, twin WaterArtCell.ShownCellGroundY; x 0, the flat pass and no lift are the ground grid bit-exact; the clip still reads the ground; no surf, bore, wash or foam term moved) and at the softer rain specks (sixth pass: a storm close-up like snow: RainSpecks wraps RainRings and keeps 1 - x of it under _RainSpeckSoft, twin WaterReflection.RainSpeckKept; x 0 is the rings bit-exact; RainRings itself unchanged; no surf, bore, wash or foam term moved) and at the eased trough edges (sixth pass: dark wave faces ending in a hard edge like land: under _EnvelopeTroughEase a dark envelope band's rim is lifted x of a step toward the next, twin WaterRipple.TroughEased; x 0 is the bands bit-exact; no surf, bore, wash or foam term moved) and at the riding sparkles (sixth pass: pale marks standing still while the swell passed: under _SpecRide the specular tilt noise runs downwind at x m/s, twin WaterReflection.SpecRidePoint; x 0 is the still field bit-exact; no surf, bore, wash or foam term moved) and at the envelope band wander (sixth pass: fine stripes and ribbing: the material's _EnvelopeBandWarp 0.18 to 0.27; no shader line) and at the shorter cloud bands (sixth pass: a broad diagonal sweep on calm water: under _CloudForm the cloud field's cross-wind squeeze is x instead of 2.5, twin WaterReflection.CloudSqueeze; x 0 is the clouds bit-exact; no surf, bore, wash or foam term moved) and at the tamed glints (seventh pass: a light breeze's glints read as scattered whitecaps: under _SunGlintTame the streak is cut into hashed cells kept at z, the crisp glint's facing test eased by x and its add capped at w, twins WaterReflection.GlintCutKept and GlintTamed; z 1, x 0 and w 0 are the glints bit-exact; no surf, bore, wash or foam term moved) and at the short sections between (seventh pass: a moderate sea's near-empty moments: under _CapCrestLift slow noise patches raise the cap crest by x and the local height by w of the onset, twin WhitecapCrestMath.CrestLifted; x 0 is the caps bit-exact; no surf, bore, wash or foam term moved) and at the frayed ends (seventh pass: cap ends in thick regular teeth: under _CapEndsFray a lip's last cells narrow and are kept by a hash under their share of the reach, twin WhitecapCrestMath.LipFrayed; x 0 is the lips bit-exact; no surf, bore, wash or foam term moved) and at the rim and foot (seventh pass: a hard scalloped cut over the dark faces: under _EnvelopeTroughRim a dark band's top rises and the next band's foot falls by a part tone, in place of the ease, twin WaterRipple.TroughRimmed; x and y 0 are the bands bit-exact; no surf, bore, wash or foam term moved) and at the whole ground cells (seventh pass: stray off-grid pixels at closest zoom: under _ArtCellGround the shown cell's ground y is read at its ground art cell's centre, twin WaterArtCell.NearestGroundCellY; x 0 is the art grid bit-exact; no surf, bore, wash or foam term moved) and at the whitecap tips (eighth pass: blunt teeth at the ends of breaking sections. Under _CapTipStrands the lip trades part of the wind tear for narrow strands along the crest, twins WhitecapCrestMath.TipStrandUV and StrandField. At x 0 the seventh pass lip field is bit-exact. No surf, bore or wash term moved) and at the dark swell edges (eighth pass, ripples cut scallops into the faces. Under _SwellFaceEdge the broad face sets the colour in flat steps at the palette floor, twin WaterRipple.FaceEdgeDelta. At the default x 0 the seventh pass face arithmetic is bit-exact. No surf, bore, wash or foam term moved) and at the grouped sun glints (eighth pass, isolated flecks in a breeze and faint golden ripples. Under _SunGlintGroups short strokes follow the slope and warm ripple tips gain contrast. At the default x 0 the seventh pass arithmetic is bit-exact. No surf, bore, wash or foam term moved) and at the sheltered light nets (feat/sheltered-water, the bright net in Nine Mile Creek and its pond and the light under trees and houses: the seabed pattern eases down with the loss of sea reach through _CausticShelter and cuts out under projected sun silhouettes through _CausticShadow, twins CausticMath.ShelteredPattern and ShadowedPattern; both dials at their default of 0 give the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the individual rain rings (feat/sheltered-water, the flecks on the open sea and the missing rings in shallow ponds: each strike draws one expanding oval a pixel wide on the art grid, fading through flat tones, and heavier rain brings more strikes; _RainRingSpan at its default of 0 is the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the pond reeds (feat/sheltered-water, the square foot of the Nine Mile Creek reeds: only the grass shader separates the wet stems and fades their submerged ends, leaving the water hash unchanged; either _PondRootRows or _PondRootOpacity at its default of 0 gives the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the extra rain strikes at sea (feat/sheltered-water, sustained rain looked sparse on the open sea: single-drop strike chance rises with sea reach by a quarter at full reach, leaving cut-off ponds and the size and light of each ring unchanged; _RainRingSeaBoost at its default of 0 is the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the varied last arc of each rain ring (feat/sheltered-water, dying rings all ended in the same upward U: each strike's hash picks which part of the rim survives the last tone, accounting for the oval's aspect; _RainRingArcSpread at its default of 0 is the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the quieter pond depth edges (feat/sheltered-water, the checkerboard beside the reeds and across the calm pond: only in cut-off water the two adjacent ramp colours draw closer to their Bayer-weighted mean, keeping the same ordered cells and solid bands, twin WaterAbsorption.PondDepthNeighbour; _PondDepthSoftening at its default of 0 is the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the quieter tidal creek depth edges (feat/sheltered-water, the coarse checkerboard across the calm creek: where two pairs of opposite banks stand above spring high water, the mixed depth colours draw closer to their Bayer-weighted mean as in the pond, twins WaterAbsorption.CreekBanks and DepthBandNeighbour; _CreekDepthSoftening at its default of 0 is the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the varied pond floor tufts (feat/sheltered-water, the repeated dark fans on the bed of the Nine Mile Creek pond: only in cut-off water the submerged marram trades its painted fans for six tuft shapes scattered and mirrored on the art grid; _PondTuftDensity at its default of 0 is the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the lighter pond shadows (feat/sheltered-water, solid tree shadows across the pond even in gloomy rain: only where the one composed depth exceeds tidal depth in cut-off water the cast shade follows the caustic grid, keeps a share of the transmitted bottom colour and fades with cloud or rain while the shadow still blocks direct caustics, twins ShadowOnWater.PondChannel and PondReduction; _PondShadowRelief and _PondShadowWeather at their defaults of 0 give the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the creek gable and the rainy pond shade (feat/sheltered-water, the house shadow faded with the pond at ebb and the trees lost their shade in rain: the creek keeps its own share of the cast shade through spring high water and the rainy pond keeps a short crown at each trunk, twin ShadowOnWater.PondChannel; _CreekShadowKeep, _PondRainShadowKeep and _PondRainShadowReach at their defaults of 0 give the older arithmetic bit-exact; no surf, bore, wash or foam term moved) and at the staggered pond shoots (feat/sheltered-water, the repeated paired Vs in the Nine Mile Creek shallows: neighbouring pond tufts take different silhouettes and their smaller shoots vary in spacing and height on the art grid; _PondTuftVariation at its default of 0 is the older arithmetic bit-exact; no surf, bore, wash or foam term moved). UTF-8 without BOM, LF. These are scope guards, not copies of physics.
        const string LegacyDepth =
            "                float foamDepth  = depthC - lerp(BeachSwash(worldXY, depthC, t) * swashSlope * swashGate,  // local, foam-only\n" +
            "                                                 surfRunUpM, boreFoamBlend);   // …and the foam rides the bore's wash too\n";
        static string Read(string path) => File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n");
        static string Hash(string text)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }
        static string Code(string text) => Regex.Replace(
            Regex.Replace(text, @"/\*[\s\S]*?\*/|//[^\n]*", ""), @"\s+", "");
        static string Section(string text, string part)
        {
            var match = Regex.Match(text, @"(?m)^ *// B1 FRINGE " + part + @" BEGIN\n([\s\S]*?)^ *// B1 FRINGE " + part + @" END\n");
            Assert.That(match.Success, Is.True, "missing B1 block " + part);
            return match.Groups[1].Value;
        }
        static string MainSource(string source)
        {
            foreach (string part in new[] { "PROPERTY", "UNIFORM", "DEPTH", "COVER" })
            {
                Section(source, part); // A missing marker must not silently change the reconstruction.
                source = Regex.Replace(source, @"(?m)^ *// B1 FRINGE " + part + @" BEGIN\n[\s\S]*?^ *// B1 FRINGE " + part + @" END\n",
                    part == "DEPTH" ? LegacyDepth : "");
            }
            // Approved F2 declarations only: require each exact line before reconstructing B1's control.
            foreach (string line in new[] {
                "        // ADR 0027 F2: CPU-read owner policy. Zero leaves the existing history path untouched.",
                "        _FoamTransportStrain (\"Foam transport strain (m/s)\", Float) = 0",
                "        _FoamTransportCurl (\"Foam transport curl (m/s)\", Float) = 0",
                "        _FoamTransportCollection (\"Foam transport collection (m/s)\", Float) = 0",
                "                float _FoamTransportStrain, _FoamTransportCurl, _FoamTransportCollection;" })
            {
                Assert.That(Regex.Matches(source, "(?m)^" + Regex.Escape(line) + "$").Count, Is.EqualTo(1), line);
                source = source.Replace(line + "\n", "");
            }
            Assert.That(Hash(source), Is.EqualTo(BaseWaterHash),
                "The reconstructed control must be EXACTLY approved main, not another candidate arm.");
            return source;
        }

        sealed class Coast : ITidalTerrain
        {
            readonly int kind;
            public Coast(int kind) { this.kind = kind; }
            public float ElevationAt(Vector2 p) =>
                (kind == 0 ? .04f : kind == 1 ? .25f : .12f) * p.x - 3f +
                (kind == 2 ? .002f * p.y * p.y : 0f);
        }
        static WaveTrains Field(WaveTrain train) => WaveTrains.From(new[] { train }, 1, 2.6f, 0);

        [TestCase(0, TestName = "SurfSequence_ImpactAndResidueShareBorePhase_Spilling")]
        [TestCase(1, TestName = "SurfSequence_ImpactAndResidueShareBorePhase_Plunging")]
        [TestCase(2, TestName = "SurfSequence_ImpactAndResidueShareBorePhase_ObliqueCorner")]
        public void SurfSequence_ImpactAndResidueShareBorePhase(int kind)
        {
            var bed = new Coast(kind);
            var settings = BreakerSettings.Default;
            var train = new WaveTrain(kind == 2 ? new Vector2(1f, .5f).normalized : Vector2.right, 18f, .5f, 0f, 9.81f);
            var field = Field(train);
            var contour = BreakerMath.ContourFor(train, 1f, settings);
            Vector2 at = default;
            float best = 0f;
            for (float x = 0f; x < 75f; x += .125f)
            {
                var p = new Vector2(x, kind == 2 ? 4f : 0f);
                var s = BreakerMath.SurfAt(p, 0f, bed, contour, 1f, field, 9.81f, settings);
                float spatial = s.Breaking01 * s.Whitewater01;
                if (spatial > best) { best = spatial; at = p; }
            }
            Assert.That(best, Is.GreaterThan(.1f), "non-vacuous active coast");
            var first = BreakerMath.SurfAt(at, 0f, bed, contour, 1f, field, 9.81f, settings);
            train = new WaveTrain(train.Direction, train.Wavelength, train.Amplitude,
                train.PhaseOffset + Mathf.DeltaAngle(first.BorePhaseDegrees, 90f) * Mathf.Deg2Rad, 9.81f);
            field = Field(train);
            var crest = BreakerMath.SurfAt(at, 0f, bed, contour, 1f, field, 9.81f, settings);
            float period = BreakerMath.PeriodSeconds(train);
            var trough = BreakerMath.SurfAt(at, 0f, bed, contour, 1f, field, 9.81f, settings, 1f, period / 2);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(crest.BorePhaseDegrees, 90f)), Is.LessThan(.05f));
            Assert.That(crest.Bore01, Is.GreaterThan(.9f));
            Assert.That(trough.Bore01, Is.LessThan(.001f));
            Assert.That(crest.Bore01, Is.EqualTo(BreakerMath.BorePulse01(crest.BorePhaseDegrees,
                settings.BorePulseSharpness) * crest.BirthEnergy01).Within(1e-6f));
            const double now = 17.25;
            var published = new WaveTrain(train.Direction, train.Wavelength, train.Amplitude,
                train.PhaseOffset - (float)(2 * Math.PI / train.Wavelength * train.PhaseSpeed * now), 9.81f);
            var a = BreakerMath.SurfAt(at, 0f, bed, contour, 1f, field, 9.81f, settings, 1f, now);
            var b = BreakerMath.SurfAt(at, 0f, bed, contour, 1f, Field(published), 9.81f, settings);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(a.BorePhaseDegrees, b.BorePhaseDegrees)), Is.LessThan(.05f));
            Assert.That(a.Bore01, Is.EqualTo(b.Bore01).Within(.0001f));
            Assert.That(a.RunUpMeters, Is.EqualTo(b.RunUpMeters).Within(.0001f));
            string deposit = Code(Read(AdvectPath));
            foreach (string expression in new[] {
                "floatphase=SurfBoreClockPhaseDeg(breakLinePt,travelS,fs);",
                "floatpulsePhase=phase;",                                     // the arrival sweep reads the pulse later where the front has further to come; off = the bore phase itself
                "floatbore=SurfBorePulse01(pulsePhase,_BreakerBore.x)*birth;",
                "floatfront=breaking*alive*bore;",
                "foam+=front*depositStrength*SURF_DEPOSIT_RATE*max(_HHSurfDeposit.z,0.0);" })
                StringAssert.Contains(expression, deposit);
        }

        static bool CorrectConsumers(string source)
        {
            string depth = Code(Section(source, "DEPTH")), cover = Code(Section(source, "COVER"));
            return depth == "floatfringeDisplacement=lerp(BeachSwash(worldXY,depthC,t)*swashSlope*swashGate,surfRunUpM,boreFoamBlend);" +
                "floatfringeHandoff=saturate(_SurfFringeSequenceStrength)*saturate(_SurfBeatStrength)*boreEdgeBlend;" +
                "if(fringeHandoff>0.0)fringeDisplacement=lerp(fringeDisplacement,surfRunUpM,fringeHandoff);" +
                "floatfoamDepth=depthC-fringeDisplacement;" &&
                cover == "if(fringeHandoff>0.0){floatfrontPresence=saturate(surfBreaking*surfAlive*surfBore);" +
                "foamCoverage*=lerp(1.0,frontPresence,fringeHandoff);}";
        }
        [Test]
        public void SurfSequence_FringeUsesExistingBoreAndReferenceDomain()
        {
            string src = Read(WaterPath);
            Assert.That(CorrectConsumers(src), Is.True, "inspect actual executable producer AND consumer blocks");
            foreach (var mutation in new[] {
                src.Replace("* boreEdgeBlend;", "* boreFoamBlend;"),
                src.Replace("foamCoverage *= lerp(1.0, frontPresence", "unusedCoverage *= lerp(1.0, frontPresence"),
                src.Replace("float foamDepth = depthC - fringeDisplacement;", "float foamDepth = depthC;"),
                src.Replace("surfAlive * surfBore", "surfAlive * _Time.y") })
                Assert.That(CorrectConsumers(mutation), Is.False, "the wiring guard must reject disconnected/wrong-clock consumers");
            string code = Code(src);
            StringAssert.Contains("surfBore=SurfBorePulse01(borePhase,_BreakerBore.x)*birth;", code);
            StringAssert.Contains("float3fringeFoam=FoamAgedColor(fringeAge01,_FoamColor.rgb,_FoamSheetShore.x,col.rgb);", code);
            StringAssert.Contains("col.rgb=lerp(col.rgb,fringeFoam,foamCoverage*_FoamColor.a);", code);
            StringAssert.Contains("col.a=max(col.a,foamCoverage*_FoamColor.a);", code);
            MainSource(src); // Also rules out additional hidden consumers, time reads, samples or loops.
        }

        [Test]
        public void SurfSequence_FringeDialShipsAtZeroOnAllNineMaterials()
        {
            string src = Read(WaterPath);
            StringAssert.Contains("Range(0,1))=0", Code(Section(src, "PROPERTY")));
            Assert.That(Code(Section(src, "UNIFORM")), Is.EqualTo("float_SurfFringeSequenceStrength;"));
            var files = new[] { "Assets/_Project/Art/Materials/Water.mat" }.Concat(
                Directory.GetFiles("Assets/_Project/Art/Materials/WaterPresets", "*.mat").OrderBy(p => p, StringComparer.Ordinal)).ToArray();
            // Re-pinned at the run-up wash (fix/shore-runup-foam): each file gains exactly the four
            // _Wash* keys at the shader defaults (ShoreRunUpWashTests reads them); nothing else moved. Again at v4:
            // three more keys (_WashLeeShare, _WashResidueSoften, _WashLineSlopeCap) and _WashSheetOpacity 0.4 -> 0.2.
            // Again at the shore-normal pulse: two more keys (_SurfSwellYield 1, _SwellShoalDepth 1.5).
            // Again at the snap-back fix (owner v5 clip review 11-15): two more keys (_WashLeftFoamOpacity 0.6, _WashLeftFoamSeconds 2).
            // Again at the wash v7 (the PR 1225 editor look 11-15): _WashLineSlopeCap leaves with the screen-gradient line; two keys join (_WashAnatomyFade 0.05, _WashMaxCover 0.6).
            // Again at the wash v8 (the f07a839 editor look 11-15): two keys join (_WashSurfLift 0, _WashSurfReach 10).
            // Again at the wash v9 (the 7e16896 editor look 11-15): three keys join (_WashGroundScale 1.5, _WashSurfDetail 3, _WashSurfSmooth 1.5).
            string[] originalHashes = {
                "5dd039cd8a55c67e318e045fccebc8fee692051cc85e8aedc54b6cb51a222308",
                "ac4483c482ea5eb691b8c27eb4e14e15c6859c89577f7625060edaa6aa18a02e",
                "39c178b1a846e124e371240b2626f2632979b821b56d77f1efeea520b37d9133",
                "7b99b0cdd901c7b6ed250b9706c1df838e9ea42d92d27a6284aeb6bc5c934fc5",
                "128bbd72d5a9239308a2e8faa1058702eba4accd984b34ba5af617219466a50c",
                "9d725267a945bb41485f1006f04637fded71477b9fe426111f3dee0444151db0",
                "bcb666a283cdc1636ef072814d1f862e2290f570e69a1d6e2a7ef8ddd4ba0226",
                "6e5db5c75dca1fbc78d0bc1e5096763e0a5fce6c2f631aa92a013718e99d42bb",
                "8c19476dc3284362fc6fee40e08b27acc9c59bc280b068bf1254f8d9b26e9b44" };
            Assert.That(files.Length, Is.EqualTo(9));
            for (int i = 0; i < files.Length; i++)
            {
                string yaml = Read(files[i]);
                Assert.That(Regex.Matches(yaml, @"(?m)^    - " + Dial + @": 0$").Count, Is.EqualTo(1), files[i]);
                foreach (string key in new[] { "_FoamTransportStrain", "_FoamTransportCurl", "_FoamTransportCollection" })
                {
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - " + key + @": 0$").Count, Is.EqualTo(1), files[i] + ": " + key);
                    yaml = yaml.Replace("    - " + key + ": 0\n", "");
                }
                // Owner pick (f+e) of 11-20, the sea too dark in a blow: every sea material gains
                // _SwellReadRelative 1 and Water_StormGrey's _PaletteValueFloor goes 0.07 -> 0.16.
                // Exactly those two values are authorized; they are stripped back before the hash.
                Assert.That(Regex.Matches(yaml, @"(?m)^    - _SwellReadRelative: 1$").Count, Is.EqualTo(1), files[i] + ": f+e relative read");
                yaml = yaml.Replace("    - _SwellReadRelative: 1\n", "");
                if (files[i].EndsWith("Water_StormGrey.mat", StringComparison.Ordinal))
                {
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _PaletteValueFloor: 0\.16$").Count, Is.EqualTo(1), files[i] + ": f+e floor");
                    yaml = yaml.Replace("    - _PaletteValueFloor: 0.16\n", "    - _PaletteValueFloor: 0.07\n");
                    // The storm's foam as a comb of upright dashes (feat/water-pass-6-1): its streak stretch 3.5 -> 2.2.
                    // Exactly that value is authorized; it maps back before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _FoamStreakStretch: 2\.2$").Count, Is.EqualTo(1), files[i] + ": storm foam stretch");
                    yaml = yaml.Replace("    - _FoamStreakStretch: 2.2\n", "    - _FoamStreakStretch: 3.5\n");
                }
                // [fogswell] Fog and rain keep a little swell (feat/open-sea-water, seventh pass: the centre water
                // nearly featureless): Water_FoggySmother's _SwellFaceShade 0 -> 0.2 and _OceanSwellStrength
                // 0.05 -> 0.1. Exactly those values are authorized; they map back before the hash.
                // OpenSeaSeventhPassTests pins them.
                if (files[i].EndsWith("Water_FoggySmother.mat", StringComparison.Ordinal))
                {
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SwellFaceShade: 0\.2$").Count, Is.EqualTo(1), files[i] + ": fog face shade");
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _OceanSwellStrength: 0\.1$").Count, Is.EqualTo(1), files[i] + ": fog swell");
                    yaml = yaml.Replace("    - _SwellFaceShade: 0.2\n", "    - _SwellFaceShade: 0\n")
                               .Replace("    - _OceanSwellStrength: 0.1\n", "    - _OceanSwellStrength: 0.05\n");
                }
                // Sunset water fix (11-21): the base Water.mat's ripple band 0.45 -> 0.25 (the diagonal
                // grating it ruled across the sea) and its sun-glitter column 0.6 -> 0.25 (the orange
                // worms at dusk). Exactly those two values are authorized; they are mapped back before the hash.
                if (files[i].EndsWith("Materials/Water.mat", StringComparison.Ordinal))
                {
                    foreach (string[] moved in JoinedLookMoves)
                    {
                        Assert.That(Regex.Matches(yaml, Regex.Escape(moved[0])).Count, Is.EqualTo(1), files[i] + ": joined look " + moved[0].Trim());
                        yaml = yaml.Replace(moved[0], moved[1]);
                    }
                    // The open-sea ribs (feat/open-sea-water, the open-sea audit's even grating of fine stripes): the
                    // ripple band goes 0.25 -> 0.12 and gathers into patches through _RipplePatch (1, 0.15, 0.5, 0.12),
                    // share 1 at 0.15 patches a metre, quiet below 0.5. Exactly those values are authorized; the
                    // strength maps back to the sunset fix's 0.25 and the new key is stripped. WaterRippleTests pins them.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _RippleStrength: 0\.12$").Count, Is.EqualTo(1), files[i] + ": open-sea ripple");
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _RipplePatch: \{r: 1, g: 0\.15, b: 0\.5, a: 0\.12\}$").Count, Is.EqualTo(1), files[i] + ": ripple patches");
                    yaml = yaml.Replace("    - _RippleStrength: 0.12\n", "    - _RippleStrength: 0.25\n")
                               .Replace("    - _RipplePatch: {r: 1, g: 0.15, b: 0.5, a: 0.12}\n", "");
                    // The open-sea foam tracks (feat/open-sea-water, the audit's H, U and zigzag lanes): the base Water.mat
                    // gains the lane form _StormFoamLaneForm (1, 9, 0.55, 3): never-joining lanes cut into tapered pieces,
                    // rising as roughness cubed. Exactly that value is authorized; it is stripped before the hash.
                    // StormFoamLaneFormTests pins the form.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _StormFoamLaneForm: \{r: 1, g: 9, b: 0\.55, a: 3\}$").Count, Is.EqualTo(1), files[i] + ": lane form");
                    yaml = yaml.Replace("    - _StormFoamLaneForm: {r: 1, g: 9, b: 0.55, a: 3}\n", "");
                    // The open-sea clouds (feat/open-sea-water, the audit's pale bands that rode the glass): the base
                    // Water.mat anchors the cloud reflection to 0.4 of the camera (_CloudCameraShare, new) and lowers it
                    // 0.5 -> 0.3 (the broad diagonal bands across the harbour). Exactly those values are authorized; the
                    // new key is stripped and the strength maps back. WaterReflectionTests pins the anchor.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CloudCameraShare: 0\.4$").Count, Is.EqualTo(1), files[i] + ": cloud anchor");
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CloudStrength: 0\.3$").Count, Is.EqualTo(1), files[i] + ": cloud strength");
                    yaml = yaml.Replace("    - _CloudCameraShare: 0.4\n", "").Replace("    - _CloudStrength: 0.3\n", "    - _CloudStrength: 0.5\n");
                    // Broad sky reflections through the soft knee must leave pale topsides distinct.
                    // Only the diffuse sky sheen changes. Reflected objects and their lights keep full strength.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _MirrorSheen: 0\.278$").Count, Is.EqualTo(1), files[i]);
                    yaml = yaml.Replace("    - _MirrorSheen: 0.278\n", "    - _MirrorSheen: 0.3125\n");
                    // The open-sea calm scratches (feat/open-sea-water): the base Water.mat reads the mirror's tilt
                    // through the round knee, _MirrorTiltSoft 1 (new). Exactly that value is authorized; it is
                    // stripped before the hash. WaterReflectionTests pins the knee.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _MirrorTiltSoft: 1$").Count, Is.EqualTo(1), files[i] + ": mirror knee");
                    yaml = yaml.Replace("    - _MirrorTiltSoft: 1\n", "");
                    // [caps] The caps on the steep waves' crests (feat/open-sea-water, second pass: no cap could be seen at
                    // Moderate or in a storm): the base Water.mat gains _CapCrest (1, 0.7, 0.38, 1), _CapTear (0.8, 0.7, 0.5,
                    // 0.35), _CapCrestSpan 0.25, _CapCrestStorm 0.4 and _CapCrestBreak (0.4, 6, 0, 0). Exactly those values
                    // are authorized; they are stripped before the hash. WhitecapCrestTests pins them.
                    foreach (string capKey in new[] { "    - _CapCrestSpan: 0.25\n", "    - _CapCrestStorm: 0.4\n",
                                 "    - _CapCrest: {r: 1, g: 0.7, b: 0.38, a: 1}\n", "    - _CapTear: {r: 0.8, g: 0.7, b: 0.5, a: 0.35}\n",
                                 "    - _CapCrestBreak: {r: 0.4, g: 6, b: 0, a: 0}\n" })
                    {
                        Assert.That(Regex.Matches(yaml, Regex.Escape(capKey)).Count, Is.EqualTo(1), files[i] + ": " + capKey.Trim());
                        yaml = yaml.Replace(capKey, "");
                    }
                    // [faces] The wave faces from Moderate up (feat/open-sea-water, second pass): _FaceRead (3, 0.3, 0.9, 0).
                    // Exactly that value is authorized; it is stripped before the hash. WaveFaceReadTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _FaceRead: \{r: 3, g: 0\.3, b: 0\.9, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": face read");
                    yaml = yaml.Replace("    - _FaceRead: {r: 3, g: 0.3, b: 0.9, a: 0}\n", "");
                    // [ripples] The broken ripples (feat/open-sea-water, second pass: an 18 px period inside the patches):
                    // _RippleBreak (1, 0.45, 0.25, 0.24). Exactly that value is authorized; it is stripped before the hash.
                    // OpenSeaSecondPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _RippleBreak: \{r: 1, g: 0\.45, b: 0\.25, a: 0\.24\}$").Count, Is.EqualTo(1), files[i] + ": ripple break");
                    yaml = yaml.Replace("    - _RippleBreak: {r: 1, g: 0.45, b: 0.25, a: 0.24}\n", "");
                    // [drift] The broken drift lines (feat/open-sea-water, second pass: the long smears like tube lights):
                    // _DriftLineBreak (1, 1, 0.6, 0), and the lines dimmed 0.35 -> 0.2 (a whole lit piece still read as a
                    // tube light). Exactly those values are authorized; the new key is stripped and the strength maps
                    // back. OpenSeaSecondPassTests pins them.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _DriftLineBreak: \{r: 1, g: 1, b: 0\.6, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": drift line break");
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _DriftLineStrength: 0\.2$").Count, Is.EqualTo(1), files[i] + ": drift line strength");
                    yaml = yaml.Replace("    - _DriftLineBreak: {r: 1, g: 1, b: 0.6, a: 0}\n", "")
                               .Replace("    - _DriftLineStrength: 0.2\n", "    - _DriftLineStrength: 0.35\n");
                    // [stars] The night glints (feat/open-sea-water, second pass: 12 to 15 px square blocks): _StarGlint
                    // (1, 32, 3, 1). Exactly that value is authorized; it is stripped before the hash. StarGlintTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _StarGlint: \{r: 1, g: 32, b: 3, a: 1\}$").Count, Is.EqualTo(1), files[i] + ": star glint");
                    yaml = yaml.Replace("    - _StarGlint: {r: 1, g: 32, b: 3, a: 1}\n", "");
                    // [glint] The sun glint's ceiling (feat/open-sea-water, second pass: a soft gold speck off the art
                    // grid): _SunGlitterCeil (1, 0.6, 0, 0). Exactly that value is authorized; it is stripped before the
                    // hash. OpenSeaSecondPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SunGlitterCeil: \{r: 1, g: 0\.6, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": glint ceiling");
                    yaml = yaml.Replace("    - _SunGlitterCeil: {r: 1, g: 0.6, b: 0, a: 0}\n", "");
                    // [lips] The crest lips (feat/open-sea-water, third pass: the caps read as flakes and shards all
                    // leaning one way): _CapLip (1, 3, 0.8, 0.06) and _CapLipShape (2.5, 0.2, 0.15, 0.2). Exactly those
                    // values are authorized; they are stripped before the hash. OpenSeaThirdPassTests pins them.
                    foreach (string lipKey in new[] { "    - _CapLip: {r: 1, g: 3, b: 0.8, a: 0.06}\n",
                                 "    - _CapLipShape: {r: 2.5, g: 0.2, b: 0.15, a: 0.2}\n" })
                    {
                        Assert.That(Regex.Matches(yaml, Regex.Escape(lipKey)).Count, Is.EqualTo(1), files[i] + ": " + lipKey.Trim());
                        yaml = yaml.Replace(lipKey, "");
                    }
                    // [lanes] The storm lanes the caps leave (feat/open-sea-water, third pass: long grey ribbons all
                    // alike): _StormLaneVary (1, 0.6, 0.3, 0.6) and _StormLaneTrim (1.8, 0.1, 0, 0). Exactly those
                    // values are authorized; they are stripped before the hash. OpenSeaThirdPassTests pins them.
                    foreach (string laneKey in new[] { "    - _StormLaneVary: {r: 1, g: 0.6, b: 0.3, a: 0.6}\n",
                                 "    - _StormLaneTrim: {r: 1.8, g: 0.1, b: 0, a: 0}\n" })
                    {
                        Assert.That(Regex.Matches(yaml, Regex.Escape(laneKey)).Count, Is.EqualTo(1), files[i] + ": " + laneKey.Trim());
                        yaml = yaml.Replace(laneKey, "");
                    }
                    // [facelow] The faces in ordinary weather (feat/open-sea-water, third pass: a breeze and golden hour
                    // too flat): _FaceReadLow (4, 0.1, 0.3, 2). Exactly that value is authorized; it is stripped before
                    // the hash. OpenSeaThirdPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _FaceReadLow: \{r: 4, g: 0\.1, b: 0\.3, a: 2\}$").Count, Is.EqualTo(1), files[i] + ": face read low");
                    yaml = yaml.Replace("    - _FaceReadLow: {r: 4, g: 0.1, b: 0.3, a: 2}\n", "");
                    // [moon] The moon's facets (feat/open-sea-water, third pass: a blurred disc with smoke under it):
                    // _MoonFacet (1, 32, 3, 3). Exactly that value is authorized; it is stripped before the hash.
                    // OpenSeaThirdPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _MoonFacet: \{r: 1, g: 32, b: 3, a: 3\}$").Count, Is.EqualTo(1), files[i] + ": moon facet");
                    yaml = yaml.Replace("    - _MoonFacet: {r: 1, g: 32, b: 3, a: 3}\n", "");
                    // [lift] The swell's relief in ordinary weather (feat/open-sea-water, fourth pass: a breeze, golden
                    // hour and Moderate read as drifting grey haze): _FaceReadLift (3.5, 0.4, 0, 0). Exactly that value
                    // is authorized; it is stripped before the hash. OpenSeaFourthPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _FaceReadLift: \{r: 3\.5, g: 0\.4, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": face read lift");
                    yaml = yaml.Replace("    - _FaceReadLift: {r: 3.5, g: 0.4, b: 0, a: 0}\n", "");
                    // [capage] Caps that age inside and leave remnants (feat/open-sea-water, fourth pass: solid brilliant
                    // caps, a storm's like floating ice with empty water between): _CapLipAge (0.35, 0.08, 0.6, 0.5).
                    // Exactly that value is authorized; it is stripped before the hash. OpenSeaFourthPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CapLipAge: \{r: 0\.35, g: 0\.08, b: 0\.6, a: 0\.5\}$").Count, Is.EqualTo(1), files[i] + ": cap lip age");
                    yaml = yaml.Replace("    - _CapLipAge: {r: 0.35, g: 0.08, b: 0.6, a: 0.5}\n", "");
                    // [laneage] The storm lanes age on the water (feat/open-sea-water, fourth pass: pale lenses that
                    // slid along without changing): _StormLaneAge (0.6, 3, 2, 0). Exactly that value is authorized; it is
                    // stripped before the hash. OpenSeaFourthPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _StormLaneAge: \{r: 0\.6, g: 3, b: 2, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": storm lane age");
                    yaml = yaml.Replace("    - _StormLaneAge: {r: 0.6, g: 3, b: 2, a: 0}\n", "");
                    // [taper] Caps that taper and leave a trail (feat/open-sea-water, closing pass: caps read as rows of
                    // upright blunt teeth, and a storm left little foam behind its breaking crests): _CapLipTaper
                    // (0.3, 0.03, 0, 0) and _CapTrail (1, 0.5, 0.15, 0). Exactly those values are authorized; they are
                    // stripped before the hash. OpenSeaClosingPassTests pins them.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CapLipTaper: \{r: 0\.3, g: 0\.03, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": cap lip taper");
                    yaml = yaml.Replace("    - _CapLipTaper: {r: 0.3, g: 0.03, b: 0, a: 0}\n", "");
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CapTrail: \{r: 1, g: 0\.5, b: 0\.15, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": cap trail");
                    yaml = yaml.Replace("    - _CapTrail: {r: 1, g: 0.5, b: 0.15, a: 0}\n", "");
                    // [glints] The sun streak in short crisp glints (feat/open-sea-water, closing pass: a breeze drew
                    // looping hairlines): _SunStreakBreak (1, 0.2, 0.7, 0.4). Exactly that value is authorized; it is
                    // stripped before the hash. OpenSeaClosingPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SunStreakBreak: \{r: 1, g: 0\.2, b: 0\.7, a: 0\.4\}$").Count, Is.EqualTo(1), files[i] + ": sun streak break");
                    yaml = yaml.Replace("    - _SunStreakBreak: {r: 1, g: 0.2, b: 0.7, a: 0.4}\n", "");
                    // [glints] Crisp sun glints and faces that catch the light (feat/open-sea-water, sixth pass: the
                    // breeze's glints too faint, the breeze sea read as fog, golden hour empty): _SunGlintCrisp
                    // (2, 0.75, 1, 2). Exactly that value is authorized; it is stripped before the hash.
                    // OpenSeaSixthPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SunGlintCrisp: \{r: 2, g: 0\.75, b: 1, a: 2\}$").Count, Is.EqualTo(1), files[i] + ": crisp glints");
                    yaml = yaml.Replace("    - _SunGlintCrisp: {r: 2, g: 0.75, b: 1, a: 2}\n", "");
                    // ... and they need a sea, so a calm keeps its mirror and a fog its grey: _SunGlintSea
                    // (0.3, 0.36, 0, 0). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SunGlintSea: \{r: 0\.3, g: 0\.36, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": glints need a sea");
                    yaml = yaml.Replace("    - _SunGlintSea: {r: 0.3, g: 0.36, b: 0, a: 0}\n", "");
                    // [ends] Cap ends that thin and break (sixth pass: cap ends still blunt): _CapLipEnds
                    // (0.15, 0.05, 0.065, 0.012). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CapLipEnds: \{r: 0\.15, g: 0\.05, b: 0\.065, a: 0\.012\}$").Count, Is.EqualTo(1), files[i] + ": cap lip ends");
                    yaml = yaml.Replace("    - _CapLipEnds: {r: 0.15, g: 0.05, b: 0.065, a: 0.012}\n", "");
                    // [cells] The art grid where the sea is shown (sixth pass: foam and highlights in part art
                    // cells): _ArtCellSnap (1, 0, 0, 0). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _ArtCellSnap: \{r: 1, g: 0, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": art cells where shown");
                    yaml = yaml.Replace("    - _ArtCellSnap: {r: 1, g: 0, b: 0, a: 0}\n", "");
                    // [rain] Softer rain specks (sixth pass: a storm close-up like snow): _RainSpeckSoft
                    // (0.75, 0, 0, 0). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _RainSpeckSoft: \{r: 0\.75, g: 0, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": rain specks");
                    yaml = yaml.Replace("    - _RainSpeckSoft: {r: 0.75, g: 0, b: 0, a: 0}\n", "");
                    // [trough] Eased trough edges (sixth pass: a dark trough ending in a hard edge like land):
                    // _EnvelopeTroughEase (0.75, 0.35, 0, 0). Exactly that value is authorized; it is stripped.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _EnvelopeTroughEase: \{r: 0\.75, g: 0\.35, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": trough ease");
                    yaml = yaml.Replace("    - _EnvelopeTroughEase: {r: 0.75, g: 0.35, b: 0, a: 0}\n", "");
                    // [ride] Sparkles that ride the waves (sixth pass: pale marks standing still under the swell):
                    // _SpecRide (1.5, 0, 0, 0). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SpecRide: \{r: 1\.5, g: 0, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": sparkles ride");
                    yaml = yaml.Replace("    - _SpecRide: {r: 1.5, g: 0, b: 0, a: 0}\n", "");
                    // [stripes] The envelope bands wander further (sixth pass: fine stripes in a trough up close and
                    // ribbing over the rain): _EnvelopeBandWarp 0.18 -> 0.27. Exactly that value is authorized; it
                    // maps back before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _EnvelopeBandWarp: 0\.27$").Count, Is.EqualTo(1), files[i] + ": band wander");
                    yaml = yaml.Replace("    - _EnvelopeBandWarp: 0.27\n", "    - _EnvelopeBandWarp: 0.18\n");
                    // [clouds] Shorter cloud bands (sixth pass: a broad diagonal sweep on calm open water):
                    // _CloudForm (1.2, 0, 0, 0). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CloudForm: \{r: 1\.2, g: 0, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": cloud squeeze");
                    yaml = yaml.Replace("    - _CloudForm: {r: 1.2, g: 0, b: 0, a: 0}\n", "");
                    // [tame] Tamed sun glints (seventh pass: a light breeze's glints read as scattered whitecaps,
                    // busier than a moderate sea): _SunGlintTame (1, 2, 0.2, 0.16). Exactly that value is authorized;
                    // it is stripped before the hash. OpenSeaSeventhPassTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SunGlintTame: \{r: 1, g: 2, b: 0\.2, a: 0\.16\}$").Count, Is.EqualTo(1), files[i] + ": tamed glints");
                    yaml = yaml.Replace("    - _SunGlintTame: {r: 1, g: 2, b: 0.2, a: 0.16}\n", "");
                    // [crestlift] Short breaking sections in a moderate sea's lulls (seventh pass: near-empty moments):
                    // _CapCrestLift (0.6, 3, 0.3, 4). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CapCrestLift: \{r: 0\.6, g: 3, b: 0\.3, a: 4\}$").Count, Is.EqualTo(1), files[i] + ": cap crest lift");
                    yaml = yaml.Replace("    - _CapCrestLift: {r: 0.6, g: 3, b: 0.3, a: 4}\n", "");
                    // [fray] Frayed cap ends (seventh pass: some caps still ended in thick regular teeth):
                    // _CapEndsFray (0.05, 2, 0.5, 0.03). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CapEndsFray: \{r: 0\.05, g: 2, b: 0\.5, a: 0\.03\}$").Count, Is.EqualTo(1), files[i] + ": cap ends fray");
                    yaml = yaml.Replace("    - _CapEndsFray: {r: 0.05, g: 2, b: 0.5, a: 0.03}\n", "");
                    // [rim] A dark face's rim and the next band's foot (seventh pass: a hard scalloped cut over the dark
                    // faces, and golden hour's dark patch cut off against the warm water): _EnvelopeTroughRim
                    // (0.35, 0.35, 3, 0). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _EnvelopeTroughRim: \{r: 0\.35, g: 0\.35, b: 3, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": trough rim");
                    yaml = yaml.Replace("    - _EnvelopeTroughRim: {r: 0.35, g: 0.35, b: 3, a: 0}\n", "");
                    // [ground] Whole ground cells (seventh pass: stray off-grid pixels at closest zoom):
                    // _ArtCellGround (1, 0, 0, 0). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _ArtCellGround: \{r: 1, g: 0, b: 0, a: 0\}$").Count, Is.EqualTo(1), files[i] + ": whole ground cells");
                    yaml = yaml.Replace("    - _ArtCellGround: {r: 1, g: 0, b: 0, a: 0}\n", "");
                    // [glints] Short strokes along the slope (eighth pass: isolated flecks and faint golden ripples):
                    // _SunGlintGroups (1, 17, 3.8, 2.5). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SunGlintGroups: \{r: 1, g: 17, b: 3\.8, a: 2\.5\}$").Count, Is.EqualTo(1), files[i] + ": grouped sun glints");
                    yaml = yaml.Replace("    - _SunGlintGroups: {r: 1, g: 17, b: 3.8, a: 2.5}\n", "");
                    // [face] Flat colour steps on the broad swell (eighth pass: ripples cut scallops into dark faces):
                    // _SwellFaceEdge (1, 0.01, 6, 1). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SwellFaceEdge: \{r: 1, g: 0\.01, b: 6, a: 1\}$").Count, Is.EqualTo(1), files[i] + ": swell face edge");
                    yaml = yaml.Replace("    - _SwellFaceEdge: {r: 1, g: 0.01, b: 6, a: 1}\n", "");
                    // [tips] Strands along the crest (eighth pass: blunt teeth at the ends of breaking sections):
                    // _CapTipStrands (0.23, 6, 2, -0.02). Exactly that value is authorized; it is stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _CapTipStrands: \{r: 0\.23, g: 6, b: 2, a: -0\.02\}$").Count, Is.EqualTo(1), files[i] + ": cap tip strands");
                    yaml = yaml.Replace("    - _CapTipStrands: {r: 0.23, g: 6, b: 2, a: -0.02}\n", "");
                    // The beach surf (feat/beach-surf, the beach audit of 12-17): the base Water.mat gains the one surf look
                    // _SurfShoreLook 1, the shore surf by age _SurfShoreAge (1, 0.45, 0.9, 1.5) with a full second of
                    // fresh sheet to keep the breaker visible at spring low, and the left foam's own churn
                    // _WashLeftFoamForm (1, 2, 8, 0.5), and the shore lip _SurfShoreLip (0.25, 0, 0, 0: narrowed off the beach only,
                    // the round tear off after the blind verdict of 12-17), the openings _SurfShoreOpen (0.06, 0.3, 0.5, 0.5) and the older foam
                    // _SurfShoreResidue (0.65, 3, 1, 0.85), and the breaker's stepped lip _SurfLipTones (0.27, 1, 0.14, 0.27).
                    // _SurfLipTravel (1, 0.36, 0.68, 0.85) resolves the lip within a step so its whitening travels shoreward.
                    // _SurfJoin (0.75, 0.83, 0.6, 0.78) joins the lip at the still line and overlaps the older wash.
                    // _SurfBank tapers the lip and opens the foam left on shallow banks. _WashBend trims the wash stroke on tight bends.
                    // _WashDrainPatches groups the sand cuts and the old wash without changing the lip.
                    // _WashDrainDetail splits the two drain samples across scales without narrowing the deposit rim.
                    // _SurfLipDrain breaks the projected white cord on flooded sand as the crest passes.
                    // _SurfOverlap breaks the back of the travelling lip over the older wash.
                    // _SurfBankTaper breaks bank lips, keeps remnants over narrow bars and tapers the wash stroke.
                    // _WashHighWater varies the outer sand foam and keeps short fresh sections of the wash line.
                    // _SurfContrast separates the travelling crest from patches of thinner deposited foam.
                    // _SurfArrivalCover 0.47 restores weight inside the travelling beach crest and the newest wash.
                    // Also remove the exact joined-water keys for hulls, shelter and wind before comparing the base hash.
                    foreach (string beachKey in new[] { "    - _SurfShoreLook: 1\n",
                                 "    - _SurfShoreAge: {r: 1, g: 0.45, b: 0.9, a: 1.5}\n",
                                 "    - _WashLeftFoamForm: {r: 1, g: 2, b: 8, a: 0.5}\n",
                                 "    - _WashDrainPatches: {r: 1.48, g: 1, b: 0.74, a: 0.88}\n",
                                 "    - _WashDrainDetail: {r: 0.36, g: 0.165, b: 0.14, a: 0.85}\n",
                                 "    - _SurfShoreLip: {r: 0.25, g: 0, b: 0, a: 0}\n",
                                 "    - _SurfShoreOpen: {r: 0.06, g: 0.3, b: 0.5, a: 0.5}\n",
                                 "    - _SurfLipTones: {r: 0.27, g: 1, b: 0.14, a: 0.27}\n",
                                 "    - _SurfLipDrain: {r: 0.07, g: 0.76, b: 0.18, a: 0.52}\n",
                                 "    - _SurfLipTravel: {r: 1, g: 0.36, b: 0.68, a: 0.85}\n",
                                 "    - _SurfJoin: {r: 0.75, g: 0.83, b: 0.6, a: 0.78}\n",
                                 "    - _SurfOverlap: {r: 1.58, g: 0.24, b: 0.6, a: 0.57}\n",
                                 "    - _SurfaceBreak: {r: 1, g: 2.35, b: 3, a: 1}\n",
                                 "    - _RippleDitherWin: 0\n",
                                 "    - _HullBreak: {r: 1.1, g: 0.72, b: 1.3, a: 0.48}\n",
                                 // _SlowBowBreak broadens a hull's slow bow crest by her size so it breaks into pieces. Never in the surf.
                                 "    - _SlowBowBreak: {r: 0.14, g: 0.7, b: 1, a: 1.2}\n",
                                 "    - _SlowBow: {r: 0.44, g: 1.65, b: 0.13, a: 0.42}\n",
                                 "    - _ShelteredGrain: {r: 0.15, g: 0.66, b: 3.4, a: 0.36}\n",
                                 "    - _WashSandFade: {r: 0.29, g: 0.64, b: 1.15, a: 0.54}\n",
                                 "    - _SurfRafts: {r: 1.72, g: 0.22, b: 0.17, a: 0.86}\n",
                                 // _EnvelopeEdgeLap lays pieces of each calm-sea tone into the next one. Never in the surf.
                                 "    - _EnvelopeEdgeLap: {r: 0.16, g: 2.6, b: 0.35, a: 0.5}\n",
                                 "    - _SurfUndertone: {r: 0.37, g: 0.16, b: 0.075, a: 0.32}\n",
                                 // _SurfEdgeBend stands neighbouring stretches of the drawn breaker further out, or not.
                                 "    - _SurfEdgeBend: {r: 0.38, g: 1.6, b: 0.7, a: 0.05}\n",
                                 // _CapLife lets an open-sea whitecap stay and break up behind its crest. Never in the surf.
                                 "    - _CapLife: {r: 1, g: 0.75, b: 0.08, a: 0.01}\n",
                                 "    - _SurfContrast: {r: 0.46, g: 0.79, b: 0.73, a: 1}\n",
                                 // _SurfWeakCrest: on a shore too steep for a lip a small crest lays no sheet, not loose lumps.
                                 "    - _SurfWeakCrest: {r: 0.6, g: 0.75, b: 0, a: 0}\n",
                                 "    - _SurfArrivalCover: 0.47\n",
                                 "    - _SurfBank: {r: 4, g: 0.46, b: 0.38, a: 0.36}\n",
                                 "    - _SurfBankTaper: {r: 0.41, g: 0.85, b: 2.6, a: 0.08}\n",
                                 "    - _WashBend: {r: 0.5, g: 0.18, b: 0.38, a: 0.16}\n",
                                 // _WashLipLobes breaks the still line's ruled stripes into lobes. Never offshore.
                                 "    - _WashLipLobes: {r: 2.4, g: 0.1, b: 1, a: 0.4}\n",
                                 "    - _WashHighWater: {r: 0.8, g: 0.34, b: 0.98, a: 0.48}\n",
                                 "    - _SurfShoreResidue: {r: 0.65, g: 3, b: 1, a: 0.85}\n" })
                    {
                        Assert.That(Regex.Matches(yaml, Regex.Escape(beachKey)).Count, Is.EqualTo(1), files[i] + ": " + beachKey.Trim());
                        yaml = yaml.Replace(beachKey, "");
                    }
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _RippleStrength: 0\.25$").Count, Is.EqualTo(1), files[i] + ": sunset ripple");
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SunGlitterStrength: 0\.25$").Count, Is.EqualTo(1), files[i] + ": sunset glitter");
                    yaml = yaml.Replace("    - _RippleStrength: 0.25\n", "    - _RippleStrength: 0.45\n")
                               .Replace("    - _SunGlitterStrength: 0.25\n", "    - _SunGlitterStrength: 0.6\n");
                    // Boat reflections show at dusk (11-21, the owner's look at PR 1370): the base Water.mat
                    // gains the object reflection's own chop fade 0.75 and its low-light lift 4. Exactly
                    // those two new keys are authorized; they are stripped before the hash.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _ObjectReflectFadeChop: 0\.75$").Count, Is.EqualTo(1), files[i] + ": object reflection chop fade");
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _ObjectReflectLowLight: 4$").Count, Is.EqualTo(1), files[i] + ": object reflection low-light lift");
                    yaml = yaml.Replace("    - _ObjectReflectFadeChop: 0.75\n", "").Replace("    - _ObjectReflectLowLight: 4\n", "");
                    // The sea at sunset (11-22, the rowing clip): the base Water.mat gains the low-sun sheen,
                    // the hue hold and the sun sparkles. Exactly these ten new keys are authorized; they are
                    // stripped before the hash. WaterLowSunTests pins what the look-bearing ones hold.
                    foreach (string lowSunKey in new[] { "_SunGlitterForm", "_SunGlitterSpark", "_LowSunHueHold", "_LowSunWakeHold",
                                 "_SunGlitterCell", "_SunGlitterDash", "_LowSunWindow", "_LowSunSheen",
                                 "_LowSunSkyNear", "_LowSunSkyFar" })
                    {
                        string line = @"(?m)^    - " + lowSunKey + @": [^\n]*\n";
                        Assert.That(Regex.Matches(yaml, line).Count, Is.EqualTo(1), files[i] + ": " + lowSunKey);
                        yaml = Regex.Replace(yaml, line, "");
                    }
                    // The smooth shore foam (11-25, the owner's ask that the shoreline foam lose its marbling):
                    // the base Water.mat gains the shore surf's evenness and the shore lace's contrast and size.
                    // Exactly these three new keys are authorized; they are stripped before the hash.
                    // FoamSheetTests pins what they hold.
                    // The warm light (fix/dusk-sea-reads-as-water, the sunset lighting ruling of 11-20): the base Water.mat
                    // gains _WarmLight, the mirror's own sky and the sea's hue above the low-sun window. Exactly this
                    // one new key is authorized; it is stripped before the hash. WaterLowSunTests pins what it holds.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _WarmLight: [^\n]*\n").Count, Is.EqualTo(1), files[i] + ": _WarmLight");
                    yaml = Regex.Replace(yaml, @"(?m)^    - _WarmLight: [^\n]*\n", "");
                    foreach (string shoreKey in new[] { "_WashSurfEven", "_ShoreLaceContrast", "_ShoreLaceSize" })
                    {
                        string line = @"(?m)^    - " + shoreKey + @": [^\n]*\n";
                        Assert.That(Regex.Matches(yaml, line).Count, Is.EqualTo(1), files[i] + ": " + shoreKey);
                        yaml = Regex.Replace(yaml, line, "");
                    }
                    // The shore steer's dry-land reach (fix/water-swell-steer-near-shore-only): the base Water.mat gains
                    // _ShorewardDryFull 40 and _ShorewardDryReach 55 (the presets keep the shader's 0, the older steer).
                    // Exactly those two values are authorized; they are stripped before the hash. ArtRenderingTests pins
                    // what the steer does with them.
                    foreach (string steerKey in new[] { "    - _ShorewardDryFull: 40\n", "    - _ShorewardDryReach: 55\n" })
                    {
                        Assert.That(Regex.Matches(yaml, Regex.Escape(steerKey)).Count, Is.EqualTo(1), files[i] + ": " + steerKey.Trim());
                        yaml = yaml.Replace(steerKey, "");
                    }
                    // The sun sparkles ride the wind chop (fix/water-reflection-faults, the dusk clip's fixed dashes):
                    // the base Water.mat gains _SunGlitterDrift 1 (the presets keep the shader's 0, the fixed grid).
                    // Exactly that value is authorized; it is stripped before the hash. WaterLowSunTests pins it.
                    Assert.That(Regex.Matches(yaml, @"(?m)^    - _SunGlitterDrift: 1$").Count, Is.EqualTo(1), files[i] + ": sparkle drift");
                    yaml = yaml.Replace("    - _SunGlitterDrift: 1\n", "");
                }
                // The foam band's ground bound (fix/stp-shoreline-repeat, 11-26): every sea material gains
                // _FoamBandMaxMetres 2.5 and _FoamBandSlopeFloor 0.02. Exactly those two values are authorized; they
                // are stripped before the hash. WaterFoamBandBoundTests pins what they hold.
                foreach (string bandKey in new[] { "    - _FoamBandMaxMetres: 2.5\n", "    - _FoamBandSlopeFloor: 0.02\n" })
                {
                    Assert.That(Regex.Matches(yaml, Regex.Escape(bandKey)).Count, Is.EqualTo(1), files[i] + ": " + bandKey.Trim());
                    yaml = yaml.Replace(bandKey, "");
                }
                // The sea on the art grid (no-mixels ruling 11-26): every sea material's _PixelsPerUnit goes 24 -> 32,
                // the art's 32 px a metre. Exactly that value is authorized; it is mapped back before the hash.
                Assert.That(Regex.Matches(yaml, @"(?m)^    - _PixelsPerUnit: 32$").Count, Is.EqualTo(1), files[i] + ": art grid");
                yaml = yaml.Replace("    - _PixelsPerUnit: 32\n", "    - _PixelsPerUnit: 24\n");
                // And the shore band on that grid: every sea material gains _ArtGridSnap 1 (shade at the art cell's
                // centre) and the shore foam's hard tones: _ShoreFoamTones 2, _ShoreFoamCut 0.5, _ShoreFoamEdgeCut 0.2,
                // _ShoreFoamEdgeTone 0.5 (a full core and one softer edge, by threshold, no dither), and the shore lace
                // read over the art cell's corners, _ShoreLaceCellMax 1, and the wet film's one flat translucent tone,
                // _ShoreWetFilmCut 0.2 and _ShoreWetFilmTone 0.5. Exactly those eight values are authorized; they
                // are stripped before the hash.
                foreach (string gridKey in new[] { "    - _ArtGridSnap: 1\n", "    - _ShoreFoamCut: 0.5\n", "    - _ShoreFoamEdgeCut: 0.2\n",
                             "    - _ShoreFoamEdgeTone: 0.5\n", "    - _ShoreFoamTones: 2\n", "    - _ShoreLaceCellMax: 1\n",
                             "    - _ShoreWetFilmCut: 0.2\n", "    - _ShoreWetFilmTone: 0.5\n" })
                {
                    Assert.That(Regex.Matches(yaml, Regex.Escape(gridKey)).Count, Is.EqualTo(1), files[i] + ": " + gridKey.Trim());
                    yaml = yaml.Replace(gridKey, "");
                }
                // And the depth colour on that grid: _DepthBands 0 -> 5 with _DepthBandDitherWin 0.5 (the band edges
                // world-Bayer dithered, no contour rings). Exactly those two values are authorized; the bands map
                // back to 0 and the new window is stripped before the hash.
                Assert.That(Regex.Matches(yaml, @"(?m)^    - _DepthBands: 5$").Count, Is.EqualTo(1), files[i] + ": depth bands");
                Assert.That(Regex.Matches(yaml, @"(?m)^    - _DepthBandDitherWin: 0\.5$").Count, Is.EqualTo(1), files[i] + ": depth band dither");
                yaml = yaml.Replace("    - _DepthBands: 5\n", "    - _DepthBands: 0\n").Replace("    - _DepthBandDitherWin: 0.5\n", "");
                // The shore wash colour (fix/shore-wash-colour, the owner's look at the shoreline of 11-28): every sea material
                // gains the barrel's own-water share _SurfBarrelBodyShare 1 at _SurfBarrelBodyDark 0.6, the wake walk's lift
                // chroma _WakeBodyLiftChroma 0.5 and the wash's flat surf tones _WashSurfTones 1. Exactly those four values are
                // authorized; they are stripped before the hash. ShoreRunUpWashTests and OneFoamLanguageTests pin what they hold.
                foreach (string washKey in new[] { "    - _SurfBarrelBodyDark: 0.6\n", "    - _SurfBarrelBodyShare: 1\n",
                             "    - _WakeBodyLiftChroma: 0.5\n", "    - _WashSurfTones: 1\n" })
                {
                    Assert.That(Regex.Matches(yaml, Regex.Escape(washKey)).Count, Is.EqualTo(1), files[i] + ": " + washKey.Trim());
                    yaml = yaml.Replace(washKey, "");
                }
                // The flat-toned sea (fix/shore-wash-colour, second pass): every sea material gains the bed's one-value fade
                // _FloorFadeOneTone 1 with _FloorFadeTint 0.15; the cloud reflection's flat tones _CloudTones and the drift
                // lines' flat tones _DriftLineTones ship at 0 (the older look) with _DriftLineCut 0.5, _DriftLineEdgeCut 0.25 and
                // _DriftLineEdgeTone 0.5 ready. Exactly those seven values are authorized; they are stripped before the hash.
                // WaterFlatToneTests pins them.
                foreach (string toneKey in new[] { "    - _CloudTones: 0\n", "    - _DriftLineCut: 0.5\n", "    - _DriftLineEdgeCut: 0.25\n",
                             "    - _DriftLineEdgeTone: 0.5\n", "    - _DriftLineTones: 0\n", "    - _FloorFadeOneTone: 1\n",
                             "    - _FloorFadeTint: 0.15\n" })
                {
                    Assert.That(Regex.Matches(yaml, Regex.Escape(toneKey)).Count, Is.EqualTo(1), files[i] + ": " + toneKey.Trim());
                    yaml = yaml.Replace(toneKey, "");
                }
                // The drain (fix/shore-wash-colour, the owner's look of 11-28: the foam "vanishes then just appears quickly,
                // its like theres two foam bands"): every sea material gains the left foam's drain through three flat tones
                // _WashLeftFoamDrainTones 3 with _WashLeftFoamBreakup 1, the carry _WashLeftFoamCarry 1, the join
                // _WashLeftFoamJoin 1 and the sheet's build _SurfSheetBuildSeconds 0.3, and _WashLeftFoamSeconds moves 2 -> 3.
                // Exactly those values are authorized; the new keys are stripped and the seconds map back before the hash.
                // WaterFlatToneTests pins them.
                // The arrival (fix/shore-wash-colour, the owner's look of 11-29: "then just appears quickly"): the sheet sweeps in
                // _SurfSheetSweepFromMetres 10 at _SurfSheetSweepMps 5 and up the sand at _SurfSheetSweepUpMps 1, and the foam pass
                // lays the bore's residue by the same sweep from _SurfDepositSweepFromMetres 2. Exactly those values are authorized
                // and stripped before the hash. WaterFlatToneTests pins them.
                foreach (string drainKey in new[] { "    - _SurfSheetSweepFromMetres: 10\n", "    - _SurfSheetSweepMps: 5\n",
                             "    - _SurfSheetSweepUpMps: 1\n", "    - _SurfDepositSweepFromMetres: 2\n",
                             "    - _SurfSheetBuildSeconds: 0.3\n", "    - _WashLeftFoamBreakup: 1\n",
                             "    - _WashLeftFoamCarry: 1\n", "    - _WashLeftFoamDrainTones: 3\n", "    - _WashLeftFoamJoin: 1\n" })
                {
                    Assert.That(Regex.Matches(yaml, Regex.Escape(drainKey)).Count, Is.EqualTo(1), files[i] + ": " + drainKey.Trim());
                    yaml = yaml.Replace(drainKey, "");
                }
                Assert.That(Regex.Matches(yaml, @"(?m)^    - _WashLeftFoamSeconds: 3$").Count, Is.EqualTo(1), files[i] + ": left foam seconds");
                yaml = yaml.Replace("    - _WashLeftFoamSeconds: 3\n", "    - _WashLeftFoamSeconds: 2\n");
                // The shore finish (fix/shore-wash-colour, the take-six look): inside the run-up wash the bed stays the painted
                // bake, _WashFloorPainted 1 (the teal strip at the rock foot was the floor in the shallows' wet rock), and the
                // depth bands lose their Bayer window there, _DepthDitherWashMute 1 (the backwash checker). Exactly those two
                // values are authorized and stripped before the hash. WaterShoreFinishTests pins them.
                foreach (string finishKey in new[] { "    - _DepthDitherWashMute: 1\n", "    - _WashFloorPainted: 1\n" })
                {
                    Assert.That(Regex.Matches(yaml, Regex.Escape(finishKey)).Count, Is.EqualTo(1), files[i] + ": " + finishKey.Trim());
                    yaml = yaml.Replace(finishKey, "");
                }
                // The sheltered light nets (feat/sheltered-water): keep 38% of the net in cut-off water and
                // none under a projected sun shadow. Only Water.mat gains these two fixed, non-mood dials.
                if (Path.GetFileName(files[i]) == "Water.mat")
                {
                    foreach (string causticKey in new[] { "    - _CausticShadow: 1\n", "    - _CausticShelter: 0.62\n" })
                    {
                        Assert.That(Regex.Matches(yaml, Regex.Escape(causticKey)).Count, Is.EqualTo(1), files[i] + ": " + causticKey.Trim());
                        yaml = yaml.Replace(causticKey, "");
                    }
                    // Only Water.mat reduces the cut-off pond's checker contrast by three quarters.
                    const string pondKey = "    - _PondDepthSoftening: 0.75\n";
                    Assert.That(Regex.Matches(yaml, Regex.Escape(pondKey)).Count, Is.EqualTo(1), files[i] + ": " + pondKey.Trim());
                    yaml = yaml.Replace(pondKey, "");
                    // Only Water.mat lets still water's depth tones wander (feat/water-pass-6-1: ruled seams across the creek,
                    // rings in the pond). Exactly that value is authorized; it is stripped before the hash.
                    const string wanderKey = "    - _StillBandWander: 0.14\n";
                    Assert.That(Regex.Matches(yaml, Regex.Escape(wanderKey)).Count, Is.EqualTo(1), files[i] + ": " + wanderKey.Trim());
                    yaml = yaml.Replace(wanderKey, "");
                    // Still water keeps a lighter cast tone, fading further in overcast and rain.
                    // At ebb the creek keeps 62% of the gable shade independently of pond weather.
                    // In rain the pond keeps up to 52% of a tree's shade at a tenth of its reach.
                    foreach (string shadeKey in new[] { "    - _PondShadowRelief: 0.56\n", "    - _PondShadowWeather: 3\n",
                                 "    - _CreekShadowKeep: 0.62\n", "    - _PondRainShadowKeep: 0.52\n",
                                 "    - _PondRainShadowReach: 0.1\n" })
                    {
                        Assert.That(Regex.Matches(yaml, Regex.Escape(shadeKey)).Count, Is.EqualTo(1), files[i] + ": " + shadeKey.Trim());
                        yaml = yaml.Replace(shadeKey, "");
                    }
                    // Only Water.mat scatters tufts over the submerged marram in cut-off ponds.
                    const string tuftKey = "    - _PondTuftDensity: 0.52\n";
                    Assert.That(Regex.Matches(yaml, Regex.Escape(tuftKey)).Count, Is.EqualTo(1), files[i] + ": " + tuftKey.Trim());
                    yaml = yaml.Replace(tuftKey, "");
                    // Every occupied pond cell uses the varied drawings, at the same density.
                    const string variationKey = "    - _PondTuftVariation: 1\n";
                    Assert.That(Regex.Matches(yaml, Regex.Escape(variationKey)).Count, Is.EqualTo(1), files[i] + ": " + variationKey.Trim());
                    yaml = yaml.Replace(variationKey, "");
                    // Match the pond's contrast only where opposite banks rise above spring high water.
                    foreach (string creekKey in new[] { "    - _CreekDepthSoftening: 0.75\n",
                                 "    - _CreekBankReach: 32\n", "    - _CreekBankLevel: 2.2\n" })
                    {
                        Assert.That(Regex.Matches(yaml, Regex.Escape(creekKey)).Count, Is.EqualTo(1), files[i] + ": " + creekKey.Trim());
                        yaml = yaml.Replace(creekKey, "");
                    }
                }
                // Single rain impacts replace subpixel flecks. Preset Apply copies the whole material,
                // so each carries the same settings pinned by RainActivationTests, including
                // the extra quarter of strikes at full sea reach, tapering to none added in cut-off pools.
                // A full turn of arc spread keeps preset Apply from restoring identical U-shaped fades.
                foreach (string ringKey in new[] { "    - _RainRingSpan: 3\n", "    - _RainRingAspect: 0.53\n",
                             "    - _RainRingGlint: 0.22\n", "    - _RainRingTones: 4\n",
                             "    - _RainRingSeaBoost: 0.25\n", "    - _RainRingArcSpread: 1\n" })
                {
                    Assert.That(Regex.Matches(yaml, Regex.Escape(ringKey)).Count, Is.EqualTo(1), files[i] + ": " + ringKey.Trim());
                    yaml = yaml.Replace(ringKey, "");
                }
                Assert.That(Hash(yaml.Replace("    - " + Dial + ": 0\n", "")), Is.EqualTo(originalHashes[i]),
                    files[i] + ": only the new zero key is authorized");
            }
            StringAssert.DoesNotContain(Dial, Read("Assets/_Project/Code/Art/WaterSurface.cs"));
        }

        [Test]
        public void SurfSequence_ProtectedBorePathsRemainUnchanged()
        {
            // Stage C changes shelter inputs and the birth read; the pinned source includes that change.
            // ADR 0040 B2 adds the curl handoff under the lip and barrel and the nearest-crest birth read; the pinned source includes them.
            // Water gains 2 and 3 (#992, ADR 0027 number 7) add the water type, its plumes and the crest glow outside the surf paths; the pinned source includes them.
            // Crest glow L1 (#1004, ADR 0027) lights the thin top on either facing and ships through the water type, outside the surf paths; the pinned source includes it.
            // The shore-normal pulse (fix/shore-runup-foam, owner clip review 11-15) reads the bore's phase and birth on the refracted bore clock (BoreClockPoint, a static jitter) and the fetch seaward of the pixel; the pinned sources include it.
            // The snap-back fix (fix/shore-runup-foam, owner v5 clip review 11-15) keeps the bore's run-in exactly and drains the DRAWN pulse from the reach the run-in got, easing to the new crest's birth by half a period (SurfDrawnBoreBirth01, twin WaterSurface.DrawnPulseBirth01; BreakerMath and SurfAt unchanged) so the run-up no longer jumps at a lull's front, and leaves the last crest's foam on the sand to fade in place (WaterSurface.LeftFoamDrawn / LeftFoamFade01); the pinned sources include it.
            // The wash v10 copies TWIN A (its new GroundFrame) verbatim into the advect pass, which never calls it, so the bore it deposits is unchanged; the pinned sources include it.
            // The wash v9 (fix/shore-runup-foam, the 7e16896 editor look 11-15) breaks the shore lip with a finer churn, boxes the break gate along the shore, reads the bore's deposited foam smooth beside a beach and steps the beach projection back onto the still line (_WashSurfDetail, _WashSurfSmooth, _WashGroundScale); the pinned source includes it.
            // The wash v8 (fix/shore-runup-foam, the f07a839 editor look 11-15) projects the beach's surf read from the warped point, so one shore normal reads one bore, and draws the surf beside a beach as churn thresholded against the break gate, smooth and capped like the wash (_WashSurfReach, _WashSurfLift); the pinned source includes it.
            // The wash v7 (fix/shore-runup-foam, the PR 1225 editor look 11-15) measures the leading line on the ground up the shore normal instead of the screen gradient (no ddx/ddy in the wash), hands the breaker's lip and barrel to the wash above the still line, and caps what the surf's layers hide of the sand (_WashMaxCover); the pinned source includes it.
            // The wake seam fix (fix/bow-foam-and-hull-sorting, owner 11-16 "the two lines that persist ... behind the stern") changes only the HULL dispersal block of the advect pass: its edge starts at half the band's radius and lays (1 - FoamProfile01) of the envelope. That block runs only for a hull injector (disp.x > 0) and adds to foam independently of the bore's deposit, which reads neither foam nor fresh, so the bore it deposits is unchanged; the pinned source includes it.
            // The kelp under the water (feat/kelp-reads-under-water) adds the global _HHUnderWaterClarity, a cover out-parameter on ShallowsPropsBed and UnderWaterPropTransmission, which raises the seabed column's banded transmission (bedT, local to the absorption block) only where a prop under the water covers the bed. It sits in the seabed composite, reads no surf, bore, foam, wash or clock term, and nothing in the surf paths reads it; the B1 blocks are byte-identical; the pinned source includes it.
            // The cut-off pools (fix/cut-off-pools-stay-still-impl, the owner's ask of 11-19) multiply the bore's deposit front by the sea's reach after the front line: exactly 1 wherever the water is joined to the sea, so the bore deposited on every open shore is unchanged, and a pool the tide has cut off takes no new surf residue; the pinned source includes it.
            // Boat reflections at dusk (fix/hull-reflection-shows, the owner's look at PR 1370, 11-21) give the object-reflection block in ObjectReflection() its own chop fade and a low-light lift (_ObjectReflectFadeChop, _ObjectReflectLowLight, both 0 = today's weight exactly) and clamp its final weight to 1. It composites col.rgb only, after the sky mirror, and reads no surf, bore, foam, wash or clock term; the pinned source includes it.
            // The shore wash lee fade (fix/shore-wash-hard-edge) adds _BoreLeeFade: the lee lattice in the surf probe and the run-up's share of the edge and its left foam growing with the break depth (BreakerMath.BoreEdgeLeeFade01 and BoreLeeLattice). With both settings at 0 the older arithmetic is bit-exact; no B1 block moved; the pinned sources include it.
            // The thin edge (fix/thin-edge-marbling) adds _ShoreThinEdge: on beds flatter than its slope the beach swash's along-shore desync fades out (BreakerMath.SwashDesyncKeep01, in BeachSwash and its rate twin alike), and the water's alpha thins to a film over the last centimetres of level inside the drawn edge (BreakerMath.EdgeWetFilm01). It also includes the caustic pattern by its full path, so the shader compiles in memory. With both settings at 0 the older arithmetic is bit-exact; no B1 block moved; the pinned sources include it.
            // The wash lip (fix/thin-edge-marbling, second pass) adds _ShoreWashLip: the leading line sits a share of the film inside the drawn edge, its width follows the one foam's lace, and it is drawn through the one sheet's tear, cover and colour walk, older on the backwash (BreakerMath.WashLipInsetMeters, WashLipDrawn, WashLipWidthMeters, WashLipAge01). The bore's break gate, march and births read the probe's own envelope (surfBoreEnv) where the two lee reads step by more than _BoreLeeFade.z (BreakerMath.BoreTakesHardRead), and only the wash reads the lee lattice's ramp. With the lip dials at 0 the line is bit-exact; no B1 block moved; the pinned sources include it.
            // The final pass (fix/thin-edge-marbling) reads the lip younger over full water where no bore runs up (_ShoreThinEdge.z, BreakerMath.WashLipOverWater01 and WashLipStillAge01; 0 bit-exact), and takes the surf probe's fetch reads only where the gate can open or a shore consumer of the envelope can be non-zero (surfEnvRead), the shore zone and the gate's depth worked out first; no B1 block moved; the pinned sources include it.
            MainSource(Read(WaterPath)); // Pins the edge, clip, sheet and both twins to approved main.
            Assert.That(Hash(Read(AdvectPath)),
                // The arrival (fix/shore-wash-colour, 11-29) reads the deposit's pulse later where its front has further to come, by the sheet's
                // sweep from _HHSurfDepositSweep (0 = as before, bit-exact), outside both twins; the pinned source includes it.
                // Approved calmer St Peters swell (fix/harbour-shelters-swell), same input edits as Water.
                // Previous full shader SHA256: 354a3d77df445d3f4340cd9ec2b84410358236d0aa406095456aa6c1813efeb0
                // The wave block copied from Water keeps its four loops as [loop], as Water does; the same sums, no setting moved.
                Is.EqualTo("c144b0f30e74f2ab2d63f2fd9908e34b638fd4e196669cbc9e2e5b3d8242ad29"));
            Assert.That(Hash(Read("Assets/_Project/Code/Core/Environment/BreakerMath.cs")),
                // The drain (fix/shore-wash-colour, 11-28) adds BoreSheetBuilt01, the CPU twin of the shader's sheet build; BoreSheet01 unchanged; the pinned source includes it.
                // The arrival (fix/shore-wash-colour, 11-29) adds SheetSweepDelaySeconds and BoreSheetSwept01, the CPU twins of the shader's sheet sweep; BoreSheet01 unchanged; the pinned source includes them.
                // The still-water lip reads less fresh (feat/water-pass-6-1): WashLipStillFresh 0.75 -> 0.25; the pinned source includes it.
                Is.EqualTo("11a9c26f51b04fd16db7d0ef38bd053f414bfadcce94203a1a0ad0980ac3e16d"));
            Assert.That(Hash(Read("Assets/_Project/Code/Art/WaterSurface.cs")),
            // Intro at sea PR 2 moves the wind-shape lookup to the hour clock; the pinned source includes it.
            // The shore-normal pulse adds SwellShoreKeep, the CPU twin of the shader's swell yield; the pinned source includes it.
            // The snap-back fix adds DrawnPulseBirth01, LeftFoamDrawn and LeftFoamFade01, the CPU twins of the shader's drawn pulse birth and left foam; the pinned source includes them.
            // The wash v7 adds WashLineDrawn, WashBeachShare01 and WashCapScale, the CPU twins of the shader's ground-measured line, the anatomy's hand-over on the sand and the wash's cover cap; the pinned source includes them.
            // The wash v8 adds BeachSurfEvalPoint, ShoreSurfShare01, ShoreSurfCover01 and OpenSurfCover01, the CPU twins of the shader's beach projection and its shore surf; the pinned source includes them.
            // The wash v9 adds BeachSurfEvalPointRefined, AlongShoreGateDepth and ShoreLip01, the CPU twins of the shader's correcting step onto the still line, the break gate's along-shore box and the lip broken by the churn; the pinned source includes them.
            // The kelp under the water pushes _HHUnderWaterClarity (GameConfig.UnderWaterWeedClarity) beside the shallows floor's switch in PushShallowsFloor; no surf twin moved; the pinned source includes it.
            // The one foam sheet (feat/one-foam-everywhere, the owner's rulings of 11-19) adds PushFoamSheet, the GameConfig.FoamSheet dials pushed beside the shallows floor (the shore line, then the caps and surf, then the storm streaks, then the convergence foam, then the wash under the 11-19 ruling "Yes, unify surf"); the pinned source includes it.
            // The owner's oar look of 11-19 adds IdFoamSheetEdge and pushes GameConfig.FoamSheet.EdgeVector in PushFoamSheet; no surf twin moved; the pinned source includes it.
            // The owner's oar look of 11-19 (the band edges) adds IdFoamSheetDither and pushes GameConfig.FoamSheet.DitherVector in PushFoamSheet; no surf twin moved; the pinned source includes it.
            // The cut-off pools publish the sea's reach from the seabed the water draws (SeaReachGlobals.PublishPainted / PublishElevations, released in OnDisable, its blend refreshed in PushUniforms); no surf twin moved; the pinned source includes it.
            // The shore-wave turn (feat/waves-follow-the-seabed) adds FeedShoreWaveField, built once from the seabed beside the height texture and bound as _ShoreWaveTex; no surf twin moved; the pinned source includes it.
            // The weather walls (feat/st-peters-weather-walls) pass the sampled weather through LocalWeather.Shade in SampleSimTargets and the rain strength through LocalWeather.Rain in PushUniforms: two lines, no surf twin moved, BreakerMath and both shaders untouched. With no local weather set, Shade returns the sample it was given and Rain returns the strength it was given (StPetersWeatherWallsTests.WithNoLocalWeather_TheWaterSurfaceIsFedExactlyWhatTheSimGave), so every value the surface pushes, the bore's inputs included, is bit-exact; the pinned source includes it.
            // The weather walls, second pass: the surface now asks LocalWeather.ShadeSurface, which shades only for an effect that asked for the water surface as data (CampaignBarrierDef.StormShadesWaterSurface, on for the four St Peters walls, off by default and off for the storm authored before them), and it reads the sim again at once when LocalWeather.SurfaceEdition changes, so a shade that lifts is not drawn on from a kept sample. No surf twin moved, BreakerMath and both shaders untouched. With no local weather, or with the earlier storm standing at full strength, ShadeSurface returns the sample it was given, Rain the strength it was given, and the edition never moves (StPetersWeatherWallsTests.WithNoLocalWeather_TheWaterSurfaceIsFedExactlyWhatTheSimGave and WithTheEarlierStormStandingAtFull_TheWaterSurfaceIsStillFedExactlyWhatTheSimGave); the pinned source includes it.
                // The foam band's ground bound (fix/stp-shoreline-repeat, 11-26) adds FoamBandDepth, the CPU twin of the shader's foamBandDepth; no surf twin moved; the pinned source includes it.
                // The shore wash colour (fix/shore-wash-colour) adds _WakeBodyLiftChroma to the mood floats and publishes 1 - it as
                // SeaPaletteState.BodyLiftGrey, so the wake sprites' mid stop greys with the band's; no surf twin moved; the pinned source includes it.
                // The drain (fix/shore-wash-colour, 11-28) adds ShoreToneHard01, ShoreToneDrain01, LeftFoamDrainStep01, LeftFoamTopAlpha,
                // LeftFoamToned01 and LeftFoamCarried01, the CPU twins of the shader's tones, drain ladder and carry; no surf twin moved; the pinned source includes them.
                // The arrival (fix/shore-wash-colour, 11-29) publishes the sheet's sweep speed, _SurfDepositSweepFromMetres, the slope floor and the ground scale for the foam pass (FoamInjectionRegistry.PublishSurfDepositSweep); no surf twin moved; the pinned source includes it.
                // The shore steer's dry-land reach (fix/water-swell-steer-near-shore-only) adds ShoreDrySamples, ShoreDryDistance and
                // ShoreDryKeep, the CPU twins of the shader's ShoreSteerDir march and fade; no surf twin moved; the pinned source includes them.
                // The beach surf (feat/beach-surf, 12-17) adds ShoreSurfLook01, ShoreSurfAgeRead, ShoreSurfFresh01, ShoreSurfAgedShare01,
                // ShoreSurfFreshCap, LeftFoamCrestSeconds and LeftFoamChurnMix01, the CPU twins of the shader's one surf look, shore surf by age
                // and the left foam's own churn; no existing twin moved; the pinned source includes them.
                // Its second pass adds ShoreSurfLipBehind01, ShoreSurfOpenField, ShoreSurfOpenThreshold, ShoreResidueOpenThreshold
                // and ShoreResidueFreshTone, the twins of the shore surf's openings and older foam; no existing twin moved.
                // The breaker band (feat/beach-surf, 12-17) adds ShoreSurfLipTrail01 and ShoreSurfLipTone01 for the lip's
                // moving tone cuts. No existing twin moved. The _SurfLipTones default keeps the older arithmetic.
                // The travelling breaker lip adds ShoreSurfLipAgeM and ShoreSurfLipCarry01. ShoreSurfLipBehind01
                // takes the resolved lip age. The _SurfLipTravel default keeps the older arithmetic.
                // The shore join adds ShoreSurfLipJoinM, ShoreSurfJoinStep01, ShoreSurfJoinBack01,
                // ShoreSurfJoinTrail01, ShoreSurfJoinLip01, ShoreResidueReachM, ShoreResidueOverLip,
                // ShoreResidueJoinCover and ShoreResidueJoin01. The _SurfJoin default keeps the older arithmetic.
                // The low-tide pass adds ShoreSurfBank01, ShoreSurfBankWidth, ShoreSurfBankCut,
                // LeftFoamBankChurn01 and WashBendCap01. ShoreSurfLipTone01 takes the bank's white cut.
                // The _SurfBank and _WashBend defaults keep the older arithmetic.
                // Beach drainage adds LeftFoamPatchChurn01, ShoreDrainShare01, ShoreDrainField01,
                // ShoreDrainCut and ShoreDrainRimDepth for the sand remnants and the offshore wash.
                // The _WashDrainPatches default keeps the older arithmetic.
                // _WashDrainDetail changes only shader sampling. The twins still take the field as given.
                // The flooded sand lip adds ShoreSurfLipRelease01 and ShoreSurfSandLip01 for the last carry
                // and the projected lip's tone cap. The _SurfLipDrain default keeps the older arithmetic.
                // The surf overlap adds ShoreOverlapCut01, ShoreOverlapLip, ShoreDepositShare01 and ShoreOverlapFreshness.
                // ShoreResidueJoin01 recovers freshness before clamping. The _SurfOverlap default keeps the older arithmetic.
                // The bank tips extend ShoreSurfBankCut, LeftFoamBankChurn01 and WashBendCap01 and add
                // WashLineAcross01. The optional inputs preserve the previous results with _SurfBankTaper off.
                // The high-water fringe adds HighWashShare01, HighWashChurn01 and HighWashLipAge01 for
                // sand cover and wash lip age. The _WashHighWater default keeps the older arithmetic.
                // The beach crest adds ShoreCrestUnderlay, ShoreCrestCapScale and ShoreDepositTone for the lip
                // and the wash behind it. The _SurfContrast default keeps the older arithmetic.
                // The beach arrival adds ShoreArrivalLip and ShoreArrivalWash for the crest tones and the
                // release of the new wash in patches. The _SurfArrivalCover default keeps the older arithmetic.
                // The bare film row (feat/water-pass-6-1): LeftFoamDrawn also covers the row where the wet film is under its cut; the pinned source includes it.
                // The landing breaker (feat/water-pass-6-1): ShoreSurfLipStandM and ShoreSurfLipStand01, and optional inputs on ShoreSurfLipRelease01 and
                // ShoreSurfSandLip01 that give the older results when left out; twins of drawn foam only, read by tests; the pinned source includes it.
            // The surfaces shown now sign on and off, and Newest is the one that came in last (the splashes follow it); nothing it draws or pushes moved; the pinned source includes it.
                Is.EqualTo("69440d0039a99e4f8e878a80bb3a07cd3ecbdc3d693b47e4db6e10b4fc4104c1"));
        }

        static void RequireGpu()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED: B1 sequence acceptance requires a GPU slot.");
        }
        // The shipped look and the broken arms its two sequence checks must reject. Every arm draws the same shipped
        // material, history and fixture; a broken arm changes only the test's own in-memory material (see Compile).
        public enum Arm { Shipped, SheetOff, Instant, HalfPeriodLate, HalfOpacity }
        readonly Dictionary<(int, Arm), Measurements> measured = new Dictionary<(int, Arm), Measurements>();
        Measurements Sequence(int site, Arm arm = Arm.Shipped)
        {
            RequireGpu();
            if (!measured.TryGetValue((site, arm), out var result))
            {
                using (var rig = new RenderRig()) { rig.Initialize(site, arm); result = rig.Measure(); }
                measured.Add((site, arm), result);
            }
            return result;
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SurfSequence_FringeDrainsBetweenEvents(int site)
        {
            var m = Sequence(site);
            foreach (float quiet in m.FringeQuiet)
                Assert.That(quiet, Is.GreaterThanOrEqualTo(.1f), "<5% fringe cover must last .1T in [.35,.65] on BOTH arrivals");
        }

        // ADR 0040 criteria 2 and 3, RESET TO THE SHIPPED SWEPT SHEET (owner decision, 2026-12-05: keep today's water
        // exactly as shipped and make these two checks guard it). The old bars (a .08 rise over the FOLLOWING quiet median
        // in >=75% of bins; the strongest luminance edge within .5 m of the front for >=75% of .25T) were written for a
        // sheet drawn all at once; the shipped sheet sweeps in (BreakerMath.SheetSweepDelaySeconds, 1.4-1.9 s after the
        // crest at the surf's seaward edge, across to the waterline in about .5 s), its quiet window lands on the next
        // crest's flash, and it adds .01-.03 behind its front over a residue near .80. No honest placement met them.
        //
        // ARRIVAL (criterion 2, reset): every 1 m contour bin's strip, 1 m along the contour and StripMetres shoreward from
        // the surf's seaward edge (the first point, in from the sea, where the twin's break gate is half open), timed by
        // the twin: the peak strip luminance from PeakFromT before the swept sheet reaches the strip to PeakToT after it
        // has built, minus the median over the window just before (BeforeFromT to PeakFromT before the sheet), i.e. the
        // residue it arrives over. Measured on the shipped look (rise min / median, share of active strips >= the bar):
        //   sand (261,-165)   event 0: .031 / .046, 1.00   event 1: .057 / .068, 1.00
        //   ledge (200,178)   event 0: .022 / .040, 1.00   event 1: .046 / .068, 1.00
        //   corner (174,16)   event 0: -.090 / .018, .595  event 1: -.021 / .031, .757
        // Bar: a rise of .012 (.65 x the weakest site/event median, the corner's first arrival .018) in >= .45 of active
        // strips (the weakest shipped share, .595, less .15). Sheet off: every strip at every site rises < .008, share 0.
        // Inside the full EditMode suite the strip luminances move a little (state left by earlier tests); measured there:
        // corner .541 / .676, sand and ledge 1.00, sheet off still 0. The front numbers do not move.
        //
        // FRONT (criterion 3, reset): across the crossing (the twin's leading point from the half-open gate to
        // FrontWaterMarginMetres short of the still waterline, on the aim's shore normal), the observed front is read
        // from the colour-isolated sheet-and-lip contribution by a fixed rule that never reads the prediction (see
        // ObservedFront) and then compared with the twin: within FrontToleranceMetres of the span from the sheet's fully
        // built point to its leading point, every scheduled sample counted (a missing front is a miss), and the observed
        // front must travel FrontTravelBar of the twin's travel. Measured on the shipped look (share within .375 m,
        // observed / twin travel): sand .706 / .765, 1.59 / 1.72 m and 1.66 / 1.72 m; ledge .647 / .706, 1.56 / 1.84 m
        // twice; corner .860 / .884, 1.84 and 1.88 / 2.28 m. Bars: share >= .50 (the weakest, .647, less ~.15) and
        // travel >= .6 of the twin's (weakest shipped .81). Instant sheet: share <= .235, travel <= .38 m. Half a period
        // late: no front is found in any crossing sample (share 0).
        const float StripMetres = .5f, PeakFromT = .1f, PeakToT = .1f, BeforeFromT = .3f;
        const float ArrivalRiseBar = .012f, ArrivalShareBar = .45f;
        const float CoverFloor = .02f, FrontToleranceMetres = .375f, FrontBackMetres = .25f, FrontJumpMetres = 1f, FrontGapMetres = .25f, FrontWaterMarginMetres = .5f;
        const float FrontShareBar = .5f, FrontTravelBar = .6f, FrontMinTwinTravel = .5f;
        const int MinActiveBins = 3, MinFrontSamples = 6;
        const string Unverified = "unverified: ";

        // null when the arrival reads; otherwise why not. An "unverified" answer is never a pass and never a rejection.
        static string ArrivalFault(Measurements m)
        {
            Assert.That(m.ArrivalMeasured, Is.True, "this arm was not measured for the arrival");
            for (int e = 0; e < 2; e++)
            {
                int active = m.Rise[e].Count;
                if (active < MinActiveBins) return Unverified + $"event {e} has {active} active strips (< {MinActiveBins})";
                float share = m.RiseShare(e, ArrivalRiseBar);
                if (share < ArrivalShareBar)
                    return FormattableString.Invariant($"event {e}: {share:F3} of {active} active strips rise >= {ArrivalRiseBar} over the residue just before the sheet (bar {ArrivalShareBar})");
            }
            return null;
        }
        static string FrontFault(Measurements m)
        {
            Assert.That(m.FrontMeasured, Is.True, "this arm was not measured for the front");
            for (int e = 0; e < 2; e++)
            {
                if (m.FrontSamples[e] < MinFrontSamples) return Unverified + $"event {e} has {m.FrontSamples[e]} crossing samples (< {MinFrontSamples})";
                if (m.TwinTravel[e] < FrontMinTwinTravel) return Unverified + FormattableString.Invariant($"event {e}: the twin's front travels {m.TwinTravel[e]:F2} m");
                float share = m.FrontGood[e] / (float)m.FrontSamples[e];
                if (share < FrontShareBar)
                    return FormattableString.Invariant($"event {e}: the observed front is within {FrontToleranceMetres} m of the swept sheet's front on {share:F3} of {m.FrontSamples[e]} samples (bar {FrontShareBar})");
                if (m.FrontTravel[e] < FrontTravelBar * m.TwinTravel[e])
                    return FormattableString.Invariant($"event {e}: the observed front travels {m.FrontTravel[e]:F2} m of the twin's {m.TwinTravel[e]:F2} m (bar {FrontTravelBar})");
            }
            return null;
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SurfSequence_ArrivalReadableOverRetainedResidue(int site)
        {
            var m = Sequence(site);
            Assert.That(ArrivalFault(m), Is.Null, "the swept sheet's arrival must read over the residue at its seaward-edge strip: " + m.Summary(0) + " | " + m.Summary(1));
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SurfSequence_FrontTracksBorePhase(int site)
        {
            var m = Sequence(site);
            Assert.That(FrontFault(m), Is.Null, "the observed sheet front must follow the twin's swept front across the band: " + m.Summary(0) + " | " + m.Summary(1));
        }
        // THE TEETH. Each broken arm must be REJECTED by the same check the shipped look passes, for a measured reason
        // (not for want of samples): if a broken arm passed, the check would be too loose to guard today's look.
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SurfSequence_ArrivalCheckRejectsSheetOff(int site)
        {
            var m = Sequence(site, Arm.SheetOff);
            string fault = ArrivalFault(m);
            Assert.That(fault, Is.Not.Null, "with the sheet off the arrival check must fail: " + m.Summary(0) + " | " + m.Summary(1));
            Assert.That(fault.StartsWith(Unverified, StringComparison.Ordinal), Is.False, fault);
            TestContext.WriteLine("REJECTED (as it must be): " + fault);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SurfSequence_FrontCheckRejectsInstantSheet(int site)
        {
            var m = Sequence(site, Arm.Instant);
            string fault = FrontFault(m);
            Assert.That(fault, Is.Not.Null, "a sheet drawn all at once must fail the front check: " + m.Summary(0) + " | " + m.Summary(1));
            Assert.That(fault.StartsWith(Unverified, StringComparison.Ordinal), Is.False, fault);
            TestContext.WriteLine("REJECTED (as it must be): " + fault);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SurfSequence_FrontCheckRejectsHalfPeriodLateSheet(int site)
        {
            var m = Sequence(site, Arm.HalfPeriodLate);
            string fault = FrontFault(m);
            Assert.That(fault, Is.Not.Null, "a sheet half a period late must fail the front check: " + m.Summary(0) + " | " + m.Summary(1));
            Assert.That(fault.StartsWith(Unverified, StringComparison.Ordinal), Is.False, fault);
            TestContext.WriteLine("REJECTED (as it must be): " + fault);
        }
        // Reported, not judged: how a sheet at half its opacity scores against both bars.
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SurfSequence_HalfOpacitySheetMarginIsReported(int site)
        {
            var m = Sequence(site, Arm.HalfOpacity);
            string arrival = ArrivalFault(m), front = FrontFault(m);
            Assert.Pass("half-opacity sheet: arrival " + (arrival ?? "PASSES") + "; front " + (front ?? "PASSES") + " | " + m.Summary(0) + " | " + m.Summary(1));
        }
        [TestCase(0, TestName = "SurfSequence_FringeControlArmsPreserveMain_Glass")]
        [TestCase(1, TestName = "SurfSequence_FringeControlArmsPreserveMain_BeatOff")]
        [TestCase(2, TestName = "SurfSequence_FringeControlArmsPreserveMain_RunUpOff")]
        public void SurfSequence_FringeControlArmsPreserveMain(int control)
        {
            RequireGpu();
            using (var rig = new RenderRig())
            {
                rig.InitializeAt(new Vector2(128f, -71f));
                rig.Control = control;
                for (int i = 0; i < 8; i++)
                {
                    rig.Publish(i * rig.Period / 4f);
                    var baseline = rig.Shot(true, 0f);
                    CollectionAssert.AreEqual(baseline, rig.Shot(false, 0f), "zero vs pinned MAIN");
                    CollectionAssert.AreEqual(baseline, rig.Shot(false, 1f), "disabled arm vs pinned MAIN");
                }
            }
        }
        // W4-3's lee law made the old site 2 a dead lee: no fetch upwind of the rig's wind, so a storm swell's long
        // trains have no room to grow there and break. The bar is read off the W4-3 lee plates (LeeSeaPlatePlayTests,
        // the storm at 0 m off the lee waterline): under the single lee factor the storm's broken surf covered at least
        // 6.5 % of the water within 4 m of the waterline on every shore shot (the least: Nine Mile Creek at high
        // water); under the lee law, none. A third of that least share still fails, and the bar stays above zero: the
        // claim is next to no surf, not none. The control arm, the same storm with the fetch model off, must clear the
        // same bar, so the square is shown able to draw surf.
        static readonly Vector2 DeadLee = new Vector2(50f, -22f);
        const float DeadLeeSurfBar = .02f;
        [Test]
        public void SurfSequence_DeadLeeDrawsNextToNoSurf()
        {
            RequireGpu();
            using (var rig = new RenderRig())
            {
                rig.InitializeAt(DeadLee);
                Assert.That(rig.StormSurfShare(default(WaveFetchSettings)), Is.GreaterThanOrEqualTo(DeadLeeSurfBar),
                    "control: with the fetch model off the storm must break surf in this square");
                Assert.That(rig.StormSurfShare(GameServices.WaveFetch), Is.LessThan(DeadLeeSurfBar),
                    "a dead lee under the storm swell must draw next to no surf");
            }
        }

        sealed class Measurements
        {
            public Arm Arm; public int Site; public bool ArrivalMeasured, FrontMeasured;
            public readonly float[] FringeQuiet = new float[2];
            // Per event: the rise of every ACTIVE strip (peak minus the residue just before the sheet), and every strip.
            public readonly List<float>[] Rise = { new List<float>(), new List<float>() };
            public readonly int[] Bins = new int[2];
            public readonly int[] FrontSamples = new int[2], FrontTracked = new int[2], FrontGood = new int[2];
            public readonly float[] FrontTravel = new float[2], TwinTravel = new float[2];
            public float RiseShare(int e, float bar) => Rise[e].Count == 0 ? 0f : Rise[e].Count(r => r >= bar) / (float)Rise[e].Count;
            public string Summary(int e)
            {
                var text = new StringBuilder(FormattableString.Invariant($"site {Site} {Arm} event {e}:"));
                if (ArrivalMeasured)
                {
                    var sorted = Rise[e].OrderBy(r => r).ToList();
                    float Q(float q) => sorted.Count == 0 ? float.NaN : sorted[Mathf.Clamp(Mathf.FloorToInt(q * sorted.Count), 0, sorted.Count - 1)];
                    text.Append(FormattableString.Invariant(
                        $" arrival active {Rise[e].Count}/{Bins[e]}, rise min {Q(0f):F3} p25 {Q(.25f):F3} median {Q(.5f):F3} max {Q(1f):F3}, share>=bar {RiseShare(e, ArrivalRiseBar):F3}, share>=.02 {RiseShare(e, .02f):F3} >=.04 {RiseShare(e, .04f):F3} >=.06 {RiseShare(e, .06f):F3};"));
                }
                if (FrontMeasured)
                    text.Append(FormattableString.Invariant(
                        $" front samples {FrontSamples[e]}, tracked {FrontTracked[e]}, within {FrontGood[e]} ({(FrontSamples[e] == 0 ? 0f : FrontGood[e] / (float)FrontSamples[e]):F3}), travel {FrontTravel[e]:F2} of twin {TwinTravel[e]:F2} m;"));
                return text.ToString();
            }
        }
        sealed class BakedBed : ITidalTerrain
        {
            public Texture2D Texture;
            public Vector4 Rect, Range;
            public float ElevationAt(Vector2 p) => Mathf.Lerp(Range.x, Range.y,
                Texture.GetPixelBilinear((p.x - Rect.x) / Rect.z, (p.y - Rect.y) / Rect.w).r);
        }

        // The existing fixture builds the real NMC shore and publishes the production field. Reflection
        // keeps this PR within its approved files; missing private helpers fail loudly rather than skip.
        // Test-only shader instrumentation redirects time/history bindings and RGB consumers, never
        // phase, geometry, coverage, alpha or deposit maths. All variants are in-memory, not assets.
        sealed class RenderRig : IDisposable
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            const int Pixels = 1120, Steps = 128;
            const float Span = 35f, Level = -2.2f, Extent = 96f;
            static readonly Vector2 Wind = new Vector2(6f, -5.3f);
            // The sites stand on the creek's real ground, G3 (the 1520x1120 R16 map the fixture registers since NMC H2,
            // 0.5 m texels, BakedBed reads it within one code). The older sites were picked on the analytic premise and
            // its 256-texel bake: on G3 at Level, (128, -71) lies on a flat terrace with no shoreward direction,
            // (109, 157.5) is dry land, and the break contour at (104.5, -65.5) does not converge. Each site below is a
            // point of a 1 m search over the whole map where the CPU gates of Initialize, Bins and Measure all hold: a
            // shoreward direction, a connected break contour across the frame with surf active along it, and an ROI of
            // water inside the full shore domain. Site 2's old corner at (50, -22) is a dead lee under W4-3's lee law;
            // SurfSequence_DeadLeeDrawsNextToNoSurf guards it.
            static readonly Vector2[] Sites = { new Vector2(261f, -165f), new Vector2(200f, 178f), new Vector2(174f, 16f) };
            // The storm the W4-3 lee plates were shot in (10 m/s), blown along Wind so _WindDir is unchanged.
            static readonly Vector2 StormWind = Wind.normalized * 10f;
            readonly List<Object> owned = new List<Object>();
            BreakerBoreLookTests fixture;
            GameConfig previousConfig;
            Camera camera;
            SpriteRenderer sprite;
            Material candidate, baseline, advect;
            MaterialPropertyBlock original;
            RenderTexture output, history, next;
            Texture2D readback;
            BakedBed bed;
            WaveTrains trains;
            BreakerContour contour;
            Vector2 aim, normal, origin, residual, drift;
            Vector4 historyWorld;
            float scale, halfLife, ageHalfLife, seconds, oldLook, oldDeposit, oldScale;
            // The sheet's arrival as the shipped material draws it (fix/shore-wash-colour, kept by the owner's look decision
            // of 12-05): born where its front has got to, in at _SurfSheetSweepMps from _SurfSheetSweepFromMetres seaward of
            // the waterline and up the sand at _SurfSheetSweepUpMps, then built over _SurfSheetBuildSeconds. Read from the
            // SHIPPED material at Initialize, never from the arm under test, so a drawing that strays from its own dials fails.
            float sweepMps, sweepFrom, sweepUp, sheetBuild, slopeFloor, groundScale;
            // Whatever an earlier test left loaded (in a full suite run, a whole region scene with its own water, terrain,
            // player and cameras) draws into this camera with its own real-time animation, so two renders of one arm
            // differ. Every renderer and 2D light that existed before the rig is switched off for its life, and back on
            // at Dispose.
            readonly List<Behaviour> silencedLights = new List<Behaviour>();
            readonly List<Renderer> silencedRenderers = new List<Renderer>();
            bool registrySaved;
            int resolution, site;
            Arm arm;
            public int Control = -1;
            public float Period { get; private set; }
            T Own<T>(T value) where T : Object { owned.Add(value); return value; }
            T Get<T>(string name) => (T)typeof(BreakerBoreLookTests).GetField(name, Private).GetValue(fixture);
            object Call(string name, params object[] args) => typeof(BreakerBoreLookTests).GetMethod(name, Private).Invoke(fixture, args);

            static Shader Compile(string source, string name)
            {
                source = Regex.Replace(source, "Shader\\s+\"[^\"]+\"", "Shader \"Hidden/B1Sequence/" + name + "\"", RegexOptions.None);
                source = Regex.Replace(source, @"\b_Time\b", "_B1Time");
                source = source.Replace("_HHFoamBufferTex", "_B1HistoryTex").Replace("_HHFoamBufferWorld", "_B1HistoryWorld");
                source = source.Replace("CBUFFER_START(UnityPerMaterial)",
                    "float4 _B1Time; float4 _B1Fringe; float4 _B1Event; float4 _B1Sheet;\nCBUFFER_START(UnityPerMaterial)");
                // Only the fringe's RGB target changes. _FoamColor also colours other layers: setting
                // that shared material colour would NOT isolate the fringe.
                source = source.Replace("col.rgb = lerp(col.rgb, fringeFoam, foamCoverage * _FoamColor.a);",
                    "col.rgb = lerp(col.rgb, lerp(fringeFoam, _B1Fringe.rgb, _B1Fringe.a), foamCoverage * _FoamColor.a);");
                // The broken arms the checks must reject (test material only, never an asset): _B1Sheet.x cuts that share
                // of the sheet's composite (colour and alpha; 1 = sheet off, .5 = half opacity), _B1Sheet.y delays the
                // sheet's front by that many seconds. Both are read only behind a > 0 branch, so at 0 (every shipped and
                // main shot) the arithmetic is the shipped arithmetic, untouched.
                source = Instrument(source, "float sheetDelay = SurfSheetSweepDelay(surfShoreX);",
                    "float sheetDelay = SurfSheetSweepDelay(surfShoreX); if (_B1Sheet.y > 0.0) sheetDelay += _B1Sheet.y;");
                source = Instrument(source, "col.rgb = lerp(col.rgb, surfFoam, cover * _SurfColor.a);",
                    "float b1SheetW = cover * _SurfColor.a; if (_B1Sheet.x > 0.0) b1SheetW *= 1.0 - _B1Sheet.x;\n" +
                    "col.rgb = lerp(col.rgb, lerp(surfFoam, _B1Event.rgb, _B1Event.a), b1SheetW);");
                source = Instrument(source, "col.a   = max(col.a, cover * _SurfColor.a);", "col.a   = max(col.a, b1SheetW);");
                source = source.Replace("col.rgb = lerp(col.rgb, lipFoam, lip * _SurfLipColor.a);",
                    "col.rgb = lerp(col.rgb, lerp(lipFoam, _B1Event.rgb, _B1Event.a), lip * _SurfLipColor.a);");
                var create = typeof(ShaderUtil).GetMethod("CreateShaderAsset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                    null, new[] { typeof(string), typeof(bool) }, null);
                Assert.That(create, Is.Not.Null, "Unity's in-memory shader compiler API is required; no fake render pass");
                var shader = (Shader)create.Invoke(null, new object[] { source, false });
                Assert.That(shader, Is.Not.Null);
                Assert.That(ShaderUtil.ShaderHasError(shader), Is.False, "instrumented production shader must compile");
                shader.hideFlags = HideFlags.HideAndDontSave;
                return shader;
            }

            static string Instrument(string source, string exact, string replacement)
            {
                Assert.That(Regex.Matches(source, Regex.Escape(exact)).Count, Is.EqualTo(1), "instrumentation anchor: " + exact);
                return source.Replace(exact, replacement);
            }

            public void Initialize(int index, Arm under = Arm.Shipped)
            {
                site = index; arm = under; InitializeAt(Sites[index]);
                normal = Surf(aim).ShorewardDirection;
                Assert.That(normal.sqrMagnitude, Is.GreaterThan(.5f));
            }
            // A dead lee breaks no surf, so it has no shoreward direction to assert: its case starts here.
            public void InitializeAt(Vector2 at)
            {
                aim = at;
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (r.enabled) { r.enabled = false; silencedRenderers.Add(r); }
                foreach (var b in Object.FindObjectsByType<Behaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (b.enabled && b.GetType().Name == "Light2D") { b.enabled = false; silencedLights.Add(b); }
                previousConfig = GameServices.Config;
                var shippedConfig = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
                Assert.That(shippedConfig, Is.Not.Null);
                // The shipped dials, with the calm mirror held off: these cases compare water shader arms, and the
                // mirror's full-screen pass (and its alpha classes) is not the water under test.
                GameServices.Config = Own(Object.Instantiate(shippedConfig)); GameServices.Config.WaterMirrorStrength = 0f;
                fixture = new BreakerBoreLookTests(); fixture.SetUp(); Call("BuildTheShore"); Call("PublishTheSea", 0f);
                camera = Get<Camera>("_cam"); sprite = Get<GameObject>("_seaGo").GetComponent<SpriteRenderer>();
                original = new MaterialPropertyBlock(); sprite.GetPropertyBlock(original);
                var shipped = sprite.sharedMaterial;
                string src = Read(WaterPath), main = MainSource(src);
                candidate = Own(new Material(shipped) { shader = Own(Compile(src, "Candidate")), hideFlags = HideFlags.HideAndDontSave });
                baseline = Own(new Material(shipped) { shader = Own(Compile(main, "Main")), hideFlags = HideFlags.HideAndDontSave });
                bed = new BakedBed { Texture = (Texture2D)Shader.GetGlobalTexture(SeabedGlobals.Tex),
                    Rect = Shader.GetGlobalVector(SeabedGlobals.Rect), Range = Shader.GetGlobalVector(SeabedGlobals.Range) };
                Assert.That(bed.Texture, Is.Not.Null);
                trains = Get<WaveTrains>("_trainsNow"); Period = BreakerMath.PeriodSeconds(trains.Dominant);
                contour = BreakerMath.ContourFor(trains.Dominant, WaveFetch.TrainEnvelope01(0f, trains.Dominant.Wavelength, GameServices.WaveFetch), GameServices.Breakers);
                scale = shipped.GetFloat("_OceanSwellScale") / (float)typeof(DisplacedWaterSurface).GetField("WaveLegacyScaleRef",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);
                output = Get<RenderTexture>("_rt"); camera.targetTexture = null; output.Release();
                output.width = Pixels; output.height = Pixels; output.Create(); camera.targetTexture = output;
                camera.orthographicSize = Span / 2; camera.transform.position = new Vector3(aim.x, aim.y, -1000f);
                camera.nearClipPlane = 1f; camera.farClipPlane = 2000f;
                readback = Own(new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false));
                resolution = FoamBuffer.ResolutionForExtent(Extent);
                var format = FoamBuffer.SelectFormat(SystemInfo.SupportsRenderTextureFormat);
                history = MakeHistory(format); next = MakeHistory(format);
                origin = FoamBuffer.WorldCellOrigin(aim, Extent);
                historyWorld = new Vector4(origin.x, origin.y, Extent, 1f / Extent);
                advect = Own(new Material(Shader.Find("Hidden/HiddenHarbours/FoamBufferAdvect")) { hideFlags = HideFlags.HideAndDontSave });
                advect.SetVector(FoamShaderIds.Resolution, new Vector4(resolution, resolution, 1f / resolution, 1f / resolution));
                advect.SetVectorArray(FoamShaderIds.InjectSeg, new Vector4[FoamBuffer.MaxInjectors]);
                advect.SetVectorArray(FoamShaderIds.InjectShape, new Vector4[FoamBuffer.MaxInjectors]);
                advect.SetVector("_BlitScaleBias", new Vector4(1, 1, 0, 0));
                // Read shipped lifetime data without taking a URP assembly dependency or changing it.
                var renderer = AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/Renderer2D.asset");
                Object feature = renderer.Single(x => x != null && x.GetType().Name == "IsoFacetHullFeature");
                halfLife = (float)feature.GetType().GetField("_foamHalfLifeSeconds", Private).GetValue(feature);
                ageHalfLife = (float)feature.GetType().GetField("_foamAgeHalfLifeSeconds", Private).GetValue(feature);
                drift = WaterSurface.FoamDriftDirection(Wind, Vector2.right, shipped.GetFloat("_FoamDriftWindVsCurrent")) * shipped.GetFloat("_Flow");
                sweepMps = shipped.GetFloat("_SurfSheetSweepMps"); sweepFrom = shipped.GetFloat("_SurfSheetSweepFromMetres");
                sweepUp = shipped.GetFloat("_SurfSheetSweepUpMps"); sheetBuild = shipped.GetFloat("_SurfSheetBuildSeconds");
                slopeFloor = shipped.GetFloat("_ShoreSlopeFloor"); groundScale = shipped.GetFloat("_WashGroundScale");
                oldLook = FoamInjectionRegistry.LookStrength; oldDeposit = FoamInjectionRegistry.SurfDepositStrength;
                oldScale = FoamInjectionRegistry.DrawnWaveScale; registrySaved = true;
                FoamInjectionRegistry.PublishLookStrength(0f); // Manual history pass, no automatic double step.
            }
            RenderTexture MakeHistory(RenderTextureFormat format)
            {
                var rt = Own(new RenderTexture(resolution, resolution, 0, format) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp });
                rt.Create(); var previous = RenderTexture.active; RenderTexture.active = rt; GL.Clear(false, true, Color.clear); RenderTexture.active = previous;
                return rt;
            }
            SurfState Surf(Vector2 p) => BreakerMath.SurfAt(p, Level, bed, contour,
                LeeEnvelopeAt(p), trains,
                GameServices.WaveField.Gravity, GameServices.Breakers, scale);
            // The published surf's twin: the dominant train's own lee factor, as GameServices.FetchEnvelopeAt and the
            // shader's break gate read it; the contour above anchors at its fetch-0 value, as WaveFieldBridge does.
            float LeeEnvelopeAt(Vector2 p) => WaveFetch.At(p, Wind, Level, bed, GameServices.WaveFetch).ForWavelength(trains.Dominant.Wavelength);
            // Metres seaward of the still waterline along the ground, as the shader's surfShoreX reads it: the depth over
            // the ground frame's slope across +/-_WashGroundScale, floored at _ShoreSlopeFloor (the shader's GroundFrame).
            float ShoreX(Vector2 p)
            {
                float h = Mathf.Max(groundScale, 1e-3f);
                float ex = bed.ElevationAt(p + new Vector2(h, 0f)) - bed.ElevationAt(p - new Vector2(h, 0f));
                float ey = bed.ElevationAt(p + new Vector2(0f, h)) - bed.ElevationAt(p - new Vector2(0f, h));
                float g = Mathf.Sqrt(ex * ex + ey * ey), slope = g > 1e-5f ? g / (2f * h) : 0f;
                return (Level - bed.ElevationAt(p)) / Mathf.Max(Mathf.Max(slope, Mathf.Clamp01(slopeFloor)), 1e-3f);
            }
            // Seconds after its crest the shipped sheet's front reaches p: the public twin of the shader's sweep delay.
            float SheetLag(Vector2 p) => BreakerMath.SheetSweepDelaySeconds(ShoreX(p), sweepMps, sweepFrom, sweepUp);
            public void Publish(float time)
            {
                seconds = time; Call("PublishTheSea", time); trains = Get<WaveTrains>("_trainsNow");
                if (Control == 0) { WaveFieldBridge.PublishGlobals(PackedWaveField.Empty); WaveFieldBridge.PublishBreakersOff(); }
                Shader.SetGlobalVector("_HHSeaLevelWorld", new Vector4(Level, 1, 1, 1));
            }
            // The fixture's PublishTheSea for the storm: the same packing and the same fetch and breaker calls, each
            // train's travel riding in its phase. The fetch settings are the dead-lee case's arm: shipped, or off.
            void PublishStorm(in WaveTrains storm, float time, in WaveFetchSettings fetch)
            {
                var advanced = new WaveTrain[WaveTrains.MaxTrains];
                for (int i = 0; i < storm.Count; i++)
                {
                    WaveTrain tr = storm[i];
                    float k = 2f * Mathf.PI / Mathf.Max(tr.Wavelength, WaveTrain.MinWavelengthMeters);
                    advanced[i] = new WaveTrain(tr.Direction, tr.Wavelength, tr.Amplitude, tr.PhaseOffset - k * tr.PhaseSpeed * time,
                        GameServices.WaveField.Gravity);
                }
                seconds = time; trains = WaveTrains.From(advanced, storm.Count, storm.CrestSharpening, storm.DominantIndex);
                WaveFieldBridge.PublishGlobals(WaveFieldBridge.Pack(in trains));
                WaveFieldBridge.PublishFetchGlobals(fetch, StormWind);
                WaveFieldBridge.PublishBreakerGlobals(trains.Dominant, fetch, GameServices.Breakers);
                Shader.SetGlobalVector("_HHSeaLevelWorld", new Vector4(Level, 1, 1, 1));
            }
            // The peak, over two of the storm's periods, of the share of this test's water in the axis-aligned 8 m
            // square on the aim (every 2nd pixel, as the ROI loop samples) where the shipped dial draws surf or lip.
            public float StormSurfShare(in WaveFetchSettings fetch)
            {
                var water = new List<int>();
                for (int y = 0; y < Pixels; y += 2)
                for (int x = 0; x < Pixels; x += 2)
                {
                    Vector2 p = aim + new Vector2((x + .5f) * Span / Pixels - Span / 2, (y + .5f) * Span / Pixels - Span / 2);
                    if (Mathf.Abs(p.x - aim.x) <= 4 && Mathf.Abs(p.y - aim.y) <= 4 && bed.ElevationAt(p) < Level) water.Add(y * Pixels + x);
                }
                Assert.That(water.Count, Is.GreaterThan(10));
                var storm = WaveMath.TrainsFrom(StormWind, WeatherModel.SeaState01(StormWind.magnitude), GameServices.WaveField);
                float period = BreakerMath.PeriodSeconds(storm.Dominant), peak = 0f;
                for (int frame = 0; frame < 2 * Steps; frame += 4)
                {
                    PublishStorm(storm, frame * period / Steps, fetch);
                    var black = Shot(false, 0f, 3); var white = Shot(false, 0f, 4);
                    peak = Mathf.Max(peak, water.Count(i => Contribution(black[i], white[i]) > .1f) / (float)water.Count);
                }
                return peak;
            }
            void Step(float dt)
            {
                var cells = FoamBuffer.AdvectCells(ref residual, drift * dt);
                var offset = FoamBuffer.SourceOffsetCells(origin, origin, cells);
                var draw = FoamBuffer.DrawOrigin(origin, residual);
                historyWorld = new Vector4(draw.x, draw.y, Extent, 1f / Extent);
                advect.SetTexture(FoamShaderIds.Prev, history); advect.SetVector(FoamShaderIds.BufferWorld, historyWorld);
                advect.SetVector(FoamShaderIds.Shift, new Vector4(offset.x, offset.y, 0, 0));
                advect.SetFloat(FoamShaderIds.Decay, FoamBuffer.DecayFactor(halfLife, dt));
                advect.SetFloat(FoamShaderIds.AgeDecay, FoamBuffer.DecayFactor(ageHalfLife, dt));
                advect.SetVector(FoamShaderIds.SurfDeposit, new Vector4(candidate.GetFloat("_SurfDepositStrength"), scale, dt, 0));
                using (var cmd = new CommandBuffer { name = "B1 sequence history" })
                {
                    cmd.SetRenderTarget(next); cmd.DrawProcedural(Matrix4x4.identity, advect, 0, MeshTopology.Triangles, 3, 1);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                var swap = history; history = next; next = swap;
            }
            // armed: draw the rig's arm (a measured shot of the candidate); unarmed shots are the shipped candidate or main.
            public Color32[] Shot(bool main, float dial, int isolation = 0, bool armed = false)
            {
                var mat = main ? baseline : candidate; sprite.sharedMaterial = mat;
                bool broken = armed && !main && arm != Arm.Shipped;
                mat.SetVector("_B1Time", new Vector4(seconds / 20, seconds, seconds * 2, seconds * 3));
                mat.SetVector("_B1Sheet", !broken ? Vector4.zero
                    : arm == Arm.SheetOff ? new Vector4(1f, 0f, 0f, 0f)
                    : arm == Arm.HalfOpacity ? new Vector4(.5f, 0f, 0f, 0f)
                    : arm == Arm.HalfPeriodLate ? new Vector4(0f, Period / 2, 0f, 0f) : Vector4.zero);
                mat.SetTexture("_B1HistoryTex", history); mat.SetVector("_B1HistoryWorld", historyWorld);
                mat.SetVector("_B1Fringe", isolation == 1 ? new Vector4(0, 0, 0, 1) : isolation == 2 ? Vector4.one : Vector4.zero);
                mat.SetVector("_B1Event", isolation == 3 ? new Vector4(0, 0, 0, 1) : isolation == 4 ? Vector4.one : Vector4.zero);
                sprite.SetPropertyBlock(original); var block = new MaterialPropertyBlock(); sprite.GetPropertyBlock(block);
                block.SetFloat("_WaterLevel", Level); block.SetVector("_WindDir", new Vector4(Wind.normalized.x, Wind.normalized.y, 0, 0));
                block.SetFloat("_Flow", mat.GetFloat("_Flow"));
                if (!main) block.SetFloat(Dial, dial);
                if (Control == 1) block.SetFloat("_SurfBeatStrength", 0f);
                if (Control == 2) block.SetFloat("_SurfRunUpStrength", 0f);
                // The instant arm: the sweep disabled and no build, so the sheet is drawn over its band all at once.
                if (broken && arm == Arm.Instant) { block.SetFloat("_SurfSheetSweepMps", 0f); block.SetFloat("_SurfSheetBuildSeconds", 0f); }
                // Historical residue diagnostic, unchanged: residue-vs-bare, with surf disabled in BOTH.
                if (isolation == 5 || isolation == 6) block.SetFloat("_SurfStrength", 0f);
                if (isolation == 6) block.SetFloat("_WakeFoamStrength", 0f);
                sprite.SetPropertyBlock(block); camera.Render();
                var old = RenderTexture.active;
                try { RenderTexture.active = output; readback.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0); readback.Apply(); }
                finally { RenderTexture.active = old; }
                return readback.GetPixels32();
            }
            int Pixel(Vector2 p)
            {
                int x = Mathf.FloorToInt((p.x - aim.x + Span / 2) * Pixels / Span);
                int y = Mathf.FloorToInt((p.y - aim.y + Span / 2) * Pixels / Span);
                return x >= 0 && y >= 0 && x < Pixels && y < Pixels ? y * Pixels + x : -1;
            }
            static float Luma(Color32 c) => (.2126f * c.r + .7152f * c.g + .0722f * c.b) / 255f;
            static float Contribution(Color32 black, Color32 white) => Mathf.Max(0f, Luma(white) - Luma(black));
            static bool Visible(Color32 a, Color32 b) => Math.Abs(a.r - b.r) > 2 || Math.Abs(a.g - b.g) > 2 || Math.Abs(a.b - b.b) > 2;

            sealed class Bin
            {
                public Vector2 Point, Normal;
                public float Arrival, Lag, SeawardEdge;
                public readonly List<int> Pixels = new List<int>();
                public readonly List<Vector2> Samples = new List<Vector2>();
                public readonly List<float>[] Before = { new List<float>(), new List<float>() };
                public readonly float[] Peak = { float.NegativeInfinity, float.NegativeInfinity }, Active = new float[2];
            }
            float FirstArrival(Vector2 p, float after)
            {
                // Read the PUBLIC phase at the current published time, then follow that crest identity.
                float t = seconds + Mathf.Repeat(Surf(p).BorePhaseDegrees - 90f, 360f) / 360f * Period;
                while (t < after) t += Period;
                return t;
            }
            Vector2 Root(Vector2 guess)
            {
                for (int i = 0; i < 24; i++)
                {
                    Vector2 n = BreakerMath.ShorewardDirection(guess, GameServices.Breakers.SlopeProbeMeters, bed);
                    float env = LeeEnvelopeAt(guess);
                    float target = BreakerMath.DepthAtEnvelope(contour.BreakDepths, contour.LeeEnvelope, env);
                    float error = Level - bed.ElevationAt(guess) - target;
                    if (Mathf.Abs(error) < .001f) return guess;
                    float slope = BreakerMath.BedSlopeAlong(guess, n, GameServices.Breakers.SlopeProbeMeters, bed);
                    Assert.That(slope, Is.GreaterThan(.0001f), "contour lost on a flat bed");
                    guess += n * Mathf.Clamp(error / slope, -.5f, .5f);
                }
                Assert.Fail("Contour root did not converge; cannot score an invented break contour.");
                return guess;
            }
            // The surf's seaward edge on a shore normal, from the twin alone: the first point, coming in from the sea,
            // where the public break gate (Breaking01FromContour at the dominant train's own lee factor) is half open.
            // Shoreward of it the sheet is drawn; the swept sheet is born there first, because its front comes in from
            // _SurfSheetSweepFromMetres seaward of the waterline and reaches the gate before any shallower water.
            float SeawardEdge(Vector2 p, Vector2 n)
            {
                for (float s = -3f; s <= 2f; s += 1f / 32)
                {
                    Vector2 q = p + n * s;
                    if (BreakerMath.Breaking01FromContour(Level - bed.ElevationAt(q), contour, LeeEnvelopeAt(q)) >= .5f) return s;
                }
                Assert.Fail("no half-open break gate within 3 m of the contour; cannot place the seaward-edge strip");
                return float.NaN;
            }
            float Waterline(Vector2 p, Vector2 n, float from)
            {
                for (float s = from; s <= 12f; s += 1f / 32)
                    if (bed.ElevationAt(p + n * s) >= Level) return s;
                Assert.Fail("no waterline within 12 m along the aim's shore normal");
                return float.NaN;
            }
            List<Bin> Bins()
            {
                var points = new List<Vector2> { Root(aim) };
                // Small steps follow one connected contour; reject jumps instead of choosing another root.
                foreach (int direction in new[] { -1, 1 })
                {
                    Vector2 p = points[0]; float arc = 0f;
                    for (int i = 0; i < 160; i++)
                    {
                        Vector2 n = BreakerMath.ShorewardDirection(p, GameServices.Breakers.SlopeProbeMeters, bed);
                        Vector2 q = Root(p + direction * new Vector2(-n.y, n.x) * .125f);
                        float length = Vector2.Distance(p, q);
                        Assert.That(length, Is.LessThan(.5f), "disconnected contour root");
                        if (Pixel(q) < 0 || Mathf.Abs(q.x - aim.x) > Span / 2 - 1 || Mathf.Abs(q.y - aim.y) > Span / 2 - 1) break;
                        arc += length; p = q;
                        if (arc >= 1f) { arc -= 1f; points.Add(p); }
                    }
                }
                var bins = new List<Bin>();
                foreach (Vector2 p in points)
                {
                    Vector2 n = BreakerMath.ShorewardDirection(p, GameServices.Breakers.SlopeProbeMeters, bed);
                    Vector2 tangent = new Vector2(-n.y, n.x);
                    // Every 1 m contour bin, its strip at the sheet's seaward edge: 1 m along the contour, StripMetres
                    // shoreward from the half-open gate. Its arrival is its own crest's, read at the strip's centre.
                    float edge = SeawardEdge(p, n);
                    var bin = new Bin { Point = p + n * (edge + StripMetres / 2), Normal = n, SeawardEdge = edge };
                    bin.Arrival = FirstArrival(bin.Point, 8.1f * Period);
                    for (float across = -.5f; across < .5f; across += 1f / 32)
                    for (float shore = 0f; shore < StripMetres; shore += 1f / 32)
                    {
                        int px = Pixel(p + tangent * across + n * (edge + shore));
                        if (px >= 0) bin.Pixels.Add(px);
                    }
                    // Fixed 1/8m quadrature of the same strip for the public-maths activity gate and the sweep delay.
                    for (float across = -.4375f; across < .5f; across += .125f)
                    for (float shore = .0625f; shore < StripMetres; shore += .125f)
                        bin.Samples.Add(p + tangent * across + n * (edge + shore));
                    // The strip's mean sweep delay: when the shipped sheet's front reaches it after its crest.
                    bin.Lag = bin.Samples.Average(SheetLag);
                    Assert.That(bin.Pixels.Count, Is.GreaterThan(0)); bins.Add(bin);
                }
                return bins;
            }

            public Measurements Measure()
            {
                float dt = Period / Steps;
                for (int i = 0; i < 8 * Steps; i++) { Publish(i * dt); Step(dt); }
                Publish(8 * Period);
                bool shipped = arm == Arm.Shipped;
                var m = new Measurements { Arm = arm, Site = site,
                    ArrivalMeasured = arm != Arm.Instant && arm != Arm.HalfPeriodLate, FrontMeasured = arm != Arm.SheetOff };
                float arrival = FirstArrival(aim, 8.1f * Period);
                var bins = Bins(); var roi = new List<int>();
                Vector2 tangent = new Vector2(-normal.y, normal.x);
                for (int y = 0; shipped && y < Pixels; y += 2)
                for (int x = 0; x < Pixels; x += 2)
                {
                    Vector2 p = aim + new Vector2((x + .5f) * Span / Pixels - Span / 2, (y + .5f) * Span / Pixels - Span / 2);
                    Vector2 d = p - aim;
                    if (Mathf.Abs(Vector2.Dot(d, tangent)) <= 4 && Vector2.Dot(d, normal) >= 0 && Vector2.Dot(d, normal) <= 4 && bed.ElevationAt(p) < Level)
                    {
                        float env = LeeEnvelopeAt(p);
                        Assert.That(BreakerMath.Breaking01FromContour(.02f, contour, env), Is.GreaterThan(.999f), "criterion requires full shore domain");
                        roi.Add(y * Pixels + x);
                    }
                }
                Assert.That(!shipped || roi.Count > 10, Is.True, "fringe ROI too small");
                // The crossing the front check follows, on the aim's shore normal: from the surf's seaward edge (the
                // half-open gate) to the still waterline. Both are fixed geometry, read once; neither moves with time.
                float edgeS = SeawardEdge(aim, normal), waterS = Waterline(aim, normal, edgeS);
                float[] streak = new float[2], oldStreak = new float[2], oldQuiet = new float[2];
                float[] lastFront = { float.NaN, float.NaN }, firstFront = { float.NaN, float.NaN };
                float[] firstLead = { float.NaN, float.NaN }, lastLead = { float.NaN, float.NaN };
                float aimLag = SheetLag(aim), lastLag = Mathf.Max(aimLag, bins.Max(b => b.Lag));
                int frames = 3 * Steps + Mathf.CeilToInt((lastLag + sheetBuild) / dt);
                string dir = "Evidence~/b1-sequence-tests/" + new[] { "sand", "ledge", "corner" }[site] + (shipped ? "" : "-" + arm);
                Directory.CreateDirectory(dir);
                File.WriteAllText(dir + "/provenance.txt", FormattableString.Invariant(
                    $"base=b5825e1f772b66adf0b7c4cdabc82416888c02d7\narm={arm}\nwater={Hash(Read(WaterPath))}\nheight={bed.Texture.width}x{bed.Texture.height}:{bed.Texture.format}\nheightBytes={Hash(Convert.ToBase64String(bed.Texture.GetRawTextureData()))}\nGPU={SystemInfo.graphicsDeviceName}\nT={Period:R}\nstepsPerT={Steps}\nwarmupT=8\nrecordT=3+sheet lag\nsize={Pixels}\nspan={Span}\nedgeS={edgeS:R}\nwaterS={waterS:R}\nflat NMC fixture; displaced/tide/mood/cost acceptance still requires Phase C\n"));
                // Warm both compiled arms, then prove the test time binding holds the same frame.
                Shot(true, 0f); Shot(false, 0f); Shot(false, 1f);
                CollectionAssert.AreEqual(Shot(false, 1f, 0, true), Shot(false, 1f, 0, true), "controlled render time must be stable");
                using (var profiles = new StreamWriter(dir + "/front-profiles.csv"))
                using (var csv = new StreamWriter(dir + "/frames.csv"))
                {
                    csv.WriteLine("seconds,phase,fringeCover,originalResidueCover,lead0,built0,front0,lead1,built1,front1");
                    for (int frame = 0; frame <= frames; frame++)
                    {
                        Publish((8 * Steps + frame) * dt); Step(dt);
                        // The twin's front for each crest is worked out BEFORE any render, and only the shots a window
                        // below reads are taken. A shot changes no state (the history steps above regardless), so skipping
                        // an unread one changes no measure; it keeps the run inside the device's per-frame upload memory.
                        float[] lead = { float.NaN, float.NaN }, built = { float.NaN, float.NaN };
                        bool[] crossing = new bool[2];
                        bool needQuiet = false, needBins = false;
                        for (int e = 0; e < 2; e++)
                        {
                            float age = (seconds - arrival) / Period - e;
                            needQuiet |= shipped && age >= .35f && age <= .65f;
                            if (m.FrontMeasured && age >= 0f && age <= .75f)
                            {
                                lead[e] = SweptFront(arrival + e * Period, 0f);
                                crossing[e] = !float.IsNaN(lead[e]) && lead[e] >= edgeS && lead[e] <= waterS - FrontWaterMarginMetres;
                                if (crossing[e]) built[e] = SweptFront(arrival + e * Period, sheetBuild);
                            }
                            foreach (var bin in bins)
                            {
                                float v = (seconds - bin.Arrival - bin.Lag) / Period - e;
                                needBins |= m.ArrivalMeasured && v >= -BeforeFromT && v <= PeakToT + sheetBuild / Period;
                            }
                        }
                        var dressed = needBins ? Shot(false, 1f, 0, true) : null;
                        float fringe = float.NaN, oldCover = float.NaN;
                        if (needQuiet)
                        {
                            var black = Shot(false, 1f, 1); var white = Shot(false, 1f, 2);
                            fringe = roi.Count(i => Contribution(black[i], white[i]) > .1f) / (float)roi.Count;
                            var residue = Shot(false, 1f, 5); var bare = Shot(false, 1f, 6);
                            oldCover = roi.Count(i => Visible(residue[i], bare[i])) / (float)roi.Count;
                        }
                        bool needFront = crossing[0] || crossing[1];
                        var eventBlack = needFront ? Shot(false, 1f, 3, true) : null;
                        var eventWhite = needFront ? Shot(false, 1f, 4, true) : null;
                        float[] observed = { float.NaN, float.NaN };
                        for (int e = 0; e < 2; e++)
                        {
                            float age = (seconds - arrival) / Period - e;
                            if (shipped && age >= .35f && age <= .65f)
                            {
                                streak[e] = fringe < .05f ? streak[e] + 1f / Steps : 0f;
                                oldStreak[e] = oldCover < .05f ? oldStreak[e] + 1f / Steps : 0f;
                                m.FringeQuiet[e] = Mathf.Max(m.FringeQuiet[e], streak[e]);
                                oldQuiet[e] = Mathf.Max(oldQuiet[e], oldStreak[e]);
                            }
                            if (crossing[e])
                            {
                                // Every scheduled sample counts, a lost or missing front included.
                                m.FrontSamples[e]++;
                                if (float.IsNaN(firstLead[e])) firstLead[e] = lead[e];
                                lastLead[e] = lead[e];
                                observed[e] = ObservedFront(eventBlack, eventWhite, edgeS, waterS, lastFront[e]);
                                profiles.WriteLine(FormattableString.Invariant($"{e},{seconds:R},{lead[e]:R},{built[e]:R},{observed[e]:R},") + string.Join(",",
                                    CoverProfile(eventBlack, eventWhite, edgeS, waterS).Select(c => c.ToString("F4", System.Globalization.CultureInfo.InvariantCulture))));
                                if (!float.IsNaN(observed[e]))
                                {
                                    m.FrontTracked[e]++;
                                    if (float.IsNaN(firstFront[e])) firstFront[e] = observed[e];
                                    lastFront[e] = observed[e];
                                    // Between where the sheet has fully built and where its leading point has got to;
                                    // seaward of the gate the twin's built point is not drawn, so the gate stands for it.
                                    float behind = float.IsNaN(built[e]) ? edgeS : Mathf.Min(built[e], lead[e]);
                                    if (observed[e] >= behind - FrontToleranceMetres && observed[e] <= lead[e] + FrontToleranceMetres)
                                        m.FrontGood[e]++;
                                }
                            }
                            if (!m.ArrivalMeasured) continue;
                            foreach (var bin in bins)
                            {
                                float u = (seconds - bin.Arrival) / Period - e;
                                if (u >= -.1f && u <= .1f)
                                {
                                    foreach (Vector2 p in bin.Samples)
                                    {
                                        var s = Surf(p);
                                        bin.Active[e] = Mathf.Max(bin.Active[e], s.Breaking01 * s.Whitewater01 * s.Bore01);
                                    }
                                }
                                // The swept sheet's arrival at the strip: its peak window opens PeakFromT before the
                                // sheet's front reaches the strip and closes PeakToT after it has built; the residue it
                                // arrives over is the median of the window just before that.
                                float v = (seconds - bin.Arrival - bin.Lag) / Period - e;
                                if (v >= -PeakFromT && v <= PeakToT + sheetBuild / Period)
                                    bin.Peak[e] = Mathf.Max(bin.Peak[e], bin.Pixels.Average(i => Luma(dressed[i])));
                                else if (v >= -BeforeFromT && v < -PeakFromT)
                                    bin.Before[e].Add(bin.Pixels.Average(i => Luma(dressed[i])));
                            }
                        }
                        csv.WriteLine(FormattableString.Invariant(
                            $"{seconds:R},{Surf(aim).BorePhaseDegrees:R},{fringe:R},{oldCover:R},{lead[0]:R},{built[0]:R},{observed[0]:R},{lead[1]:R},{built[1]:R},{observed[1]:R}"));
                        if (frame % 32 == 0)
                        {
                            if (shipped) { Shot(false, 1f); File.WriteAllBytes(dir + "/" + frame.ToString("D3") + ".png", readback.EncodeToPNG()); }
                            var main = Shot(true, 0f);
                            CollectionAssert.AreEqual(main, Shot(false, 0f), "zero passthrough against hash-pinned main, same frame/history");
                            csv.Flush(); Debug.Log($"B1_SEQUENCE_PROGRESS site={site} arm={arm} frame={frame}/{frames}");
                        }
                    }
                }
                using (var csv = new StreamWriter(dir + "/bins.csv"))
                {
                    csv.WriteLine("event,x,y,seawardEdge,arrival,sheetLag,active,peak,before,rise");
                    for (int e = 0; e < 2; e++)
                    {
                        m.FrontTravel[e] = m.FrontTracked[e] >= 2 ? lastFront[e] - firstFront[e] : 0f;
                        m.TwinTravel[e] = float.IsNaN(firstLead[e]) ? 0f : lastLead[e] - firstLead[e];
                        if (!m.ArrivalMeasured) continue;
                        foreach (var bin in bins)
                        {
                            Assert.That(bin.Before[e].Count, Is.GreaterThan(0), "incomplete window before the arrival");
                            bin.Before[e].Sort(); float before = bin.Before[e][bin.Before[e].Count / 2], rise = bin.Peak[e] - before;
                            m.Bins[e]++;
                            if (bin.Active[e] >= .1f) m.Rise[e].Add(rise);
                            csv.WriteLine(FormattableString.Invariant($"{e},{bin.Point.x:R},{bin.Point.y:R},{bin.SeawardEdge:R},{bin.Arrival + e * Period:R},{bin.Lag:R},{bin.Active[e]:R},{bin.Peak[e]:R},{before:R},{rise:R}"));
                        }
                    }
                }
                for (int e = 0; e < 2; e++)
                    Debug.Log($"B1_SEQUENCE site={site} arm={arm} event={e}: {m.Summary(e)}" + (shipped
                        ? $"; fringe quiet={m.FringeQuiet[e]:F4}T; original residue quiet={oldQuiet[e]:F4}T ({(oldQuiet[e] >= .1f ? "PASS" : "FAIL")})" : "")
                        + $"; sheet lag aim={aimLag:F3}s strips={bins.Min(b => b.Lag):F3}-{bins.Max(b => b.Lag):F3}s, seaward edge {bins.Min(b => b.SeawardEdge):F3}-{bins.Max(b => b.SeawardEdge):F3}m, crossing {edgeS:F3}..{waterS:F3}m, build={sheetBuild:F3}s, T={Period:F3}s. Older foam diagnostic is NOT relabeled.");
                return m;
            }
            float SweptFront(float crestArrival, float behindSeconds)
            {
                // Follow the same unwrapped crest arrival-time field, not whichever 90-degree root is nearest, and read
                // where that crest's SWEPT sheet is behindSeconds old: the crest reaches each point at its public phase-90
                // time, and the shipped sheet's front SheetLag after it. Sweep 0 and behindSeconds 0 is the phase-90 front.
                float best = float.MaxValue, distance = float.NaN;
                for (float s = -3f; s <= 12f; s += 1f / 32)
                {
                    Vector2 p = aim + normal * s;
                    var state = Surf(p);
                    if (state.Breaking01 <= 0f) continue;
                    float localArrival = seconds + Mathf.DeltaAngle(90f, state.BorePhaseDegrees) / 360f * Period;
                    if (Mathf.Abs(localArrival - crestArrival) > Period * .49f) continue;
                    float error = Mathf.Abs(localArrival + SheetLag(p) + behindSeconds - seconds);
                    if (error < best) { best = error; distance = s; }
                }
                return best < Period / Steps * 2 ? distance : float.NaN;
            }
            // The colour-isolated sheet-and-lip contribution along the aim's shore normal, averaged over 1 m across it,
            // every 1/32 m from a metre seaward of the gate to 1.5 m up the sand.
            List<float> CoverProfile(Color32[] black, Color32[] white, float edgeS, float waterS)
            {
                Vector2 tangent = new Vector2(-normal.y, normal.x);
                var profile = new List<float>();
                for (float s = edgeS - 1f; s <= waterS + 1.5f; s += 1f / 32)
                {
                    float sum = 0f; int count = 0;
                    for (float across = -.5f; across < .5f; across += 1f / 16)
                    {
                        int px = Pixel(aim + normal * s + tangent * across);
                        if (px < 0) continue;
                        sum += Contribution(black[px], white[px]); count++;
                    }
                    profile.Add(count > 0 ? sum / count : 0f);
                }
                return profile;
            }
            // The observed front: a fixed image rule on that profile. The sheet is born at the surf's seaward edge, so
            // its front is the shoreward end of the covered run (contribution >= CoverFloor, gaps up to FrontGapMetres
            // bridged) that starts within half a metre of the gate. Foam lying further up the beach and not joined to
            // that run (the last crest's sheet near the waterline) is not this crest's front. The twin's front is never
            // read here: the prediction does not choose the point, it is only compared with it afterwards. Crest
            // identity: a point more than FrontBackMetres behind or FrontJumpMetres ahead of the previous observed front
            // of the same crest is a lost front, scored as a miss.
            float ObservedFront(Color32[] black, Color32[] white, float edgeS, float waterS, float previous)
            {
                var profile = CoverProfile(black, white, edgeS, waterS);
                float front = float.NaN, gap = 0f; bool started = false;
                for (int i = 0; i < profile.Count; i++)
                {
                    float s = edgeS - 1f + i / 32f;
                    bool covered = profile[i] >= CoverFloor;
                    if (!started)
                    {
                        if (s > edgeS + .5f) break;
                        if (covered && s >= edgeS - .5f) { started = true; front = s; gap = 0f; }
                        continue;
                    }
                    if (covered) { front = s; gap = 0f; }
                    else if ((gap += 1f / 32) > FrontGapMetres) break;
                }
                if (!float.IsNaN(front) && !float.IsNaN(previous) && (front < previous - FrontBackMetres || front > previous + FrontJumpMetres))
                    return float.NaN;
                return front;
            }            public void Dispose()
            {
                try { if (fixture != null) fixture.TearDown(); }
                finally
                {
                    foreach (Object obj in owned.AsEnumerable().Reverse())
                    {
                        if (obj is RenderTexture rt) rt.Release();
                        if (obj != null) Object.DestroyImmediate(obj);
                    }
                    if (registrySaved) { FoamInjectionRegistry.PublishLookStrength(oldLook); FoamInjectionRegistry.PublishSurfDeposit(oldDeposit, oldScale); }
                    GameServices.Config = previousConfig;
                    foreach (var r in silencedRenderers) if (r != null) r.enabled = true;
                    foreach (var b in silencedLights) if (b != null) b.enabled = true;
                }
            }
        }
    }
}
