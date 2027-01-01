// HiddenHarboursTerrainSplat.shader — the ground as a painted FIELD, not a grid of tiles (ADR 0028).
//
// One full-region quad replaces the per-cell ground/fringe tilemaps. The fragment reads the SAME
// painted height data the water shader and the walk gate read (the _HeightTex vocabulary of
// HiddenHarboursWater.shader, verbatim), classifies elevation into the StPetersShoreMap band
// ladder with SOFT metre-scale edges, and shades each material from the terrain material kit
// (docs/art/rigs/terrain — 24 plan-projection materials plus two grass variants, three steps each, packed into ONE
// Texture2DArray by TerrainTexArrayBuilder). World-space sampling with per-cell hashed offsets
// on the kit's offset-allowed materials means repetition cannot align by construction.
//
// PAINTED OVERRIDES (PR 2): six splat maps carry twenty-four 0..1 channels, one per material. A
// channel's value is BOTH the blend weight against the height-derived bands AND the position on
// that material's intensity ladder (_Lo -> base -> _Hi; the kit designs low intensity to READ
// sparse — README §2 — so one number does both jobs honestly). Unpainted ground renders the
// height bands at the ladder's base step. The kit's two FACE-projection materials (Sandstone,
// Bank — cliff faces) are imported but deliberately not wired here; they await cliff geometry.
//
// KIT V2 added four shoreline materials (Foreshore, Talus, Ledge, Rockweed) at indices 10..13.
// Ten channels no longer fit three RGBA maps, so _SplatD joined A/B/C.
//
// KIT V3 added the four REEF BEDS (Musselbed, Oysterreef, Eelgrass, Irishmoss) at 14..17. They
// took D's two free slots and needed _SplatE for the rest (E.b went to the mown Lawn, 18, on
// 2026-08-26). A bed is a ground MATERIAL, not scatter, and that is the kit's ruling (README §6): at
// 32 px/m a mussel is two texels long, so the animals ARE the substrate and what reads is grain,
// clumping and gaps. Nothing here is bed-specific — they sample through the same ladder as every
// other material, which is exactly why four new materials cost this shader four table entries.
//
// THE PX FLIP (2026-09-17, owner rulings A2 and M1). The live albedo is the greenery px kit's bytes,
// and that kit ships every plan material at 256 px / 8 m, so the seven that were 512 px / 16 m
// (Shingle, Ripple, Silt, Foreshore, Talus, Musselbed, Oysterreef) moved into the one 256 array and
// the 512 array retired: one array, one sampler, 8 m tiles everywhere. The kit's Mud took index 19,
// E.a, the last channel of the five maps.
//
// TERRAIN PASS 9 (PR 2, the cliff & rock kit v6). The kit's tiles now carry baked MAPS beside their
// albedo (the normal and pond depth, sky visibility and height, the marks and their tips) and a palette
// ramp, and TerrainLight6 relights a tile per texel under the sky: Include/TerrainLight6.hlsl, statement
// for statement from docs/art/rigs/terrain/pass9/terrainLight6.js, whose C# twin the tests hold to the
// rig byte for byte. With the maps bound (_RelightLoaded, pushed by TerrainSplatSurface.ConfigureRelight)
// a channel picks one step and both paths use the same slice. Tiles without maps and
// every material while _RelightLoaded is 0 use albedo. Snow follows the relight, and the
// sea plane owns shoreline foam and tide. The
// three inputs TerrainLight6 added default to unset: occ 0 and skyv 1 (_TLOccSkyv black), seaDir 1
// (_TLSeaDir 0). The pass 9 kit's Path took index 20, F.r, the first channel of a sixth map, _SplatF,
// when Path's tiles joined the array (slice 60).
//
// The kit's five EDGE STRIPS (the sod lip, scarp, wrack line, weed line, reef margin) are imported
// under Terrain/Edges, sampled by load-derived distance and along-shore phase, separately from
// world-XZ material tiling (Include/TerrainShoreLines.hlsl). A region Def opts in; no splat slot.
//
// The band constants are NOT owned here: the builder pushes StPetersShoreMap's numbers through
// TerrainSplatSurface at build time, and TerrainSplatBandPinTests holds this shader's DEFAULTS to
// the same constants so the two implementations cannot drift silently. The material/slice tables
// below are mirrored by TerrainTexArrayBuilder — the same pin tests hold those together too.
//
// THE FLOOR IN THE SHALLOWS (W4-4). The ground's albedo (the bands, the meander, the sector, the bar,
// the splat unpack, the kit ladder, the macro drift and the wet band) lives in
// Include/TerrainSplatAlbedo.hlsl, which the water shader includes too: in clear shallow water the sea
// draws this same ground as its floor (W4-4b). And where the sea's own pixels are opaque the ground is
// never seen, so it stops there before its first read (W4-4a, the underwater clip, behind
// GameConfig.TerrainUnderwaterClip): the test is the sea's drawn coverage in this camera, published by
// IsoFacetHullFeature, never a waterline of the ground's own.
//
// THE ROAD FLOOR (NMC H4, road / path kit v4). Where RoadFloorStreamer has bound a region's road chunks
// (_RoadLoaded, pushed by TerrainSplatSurface.ConfigureRoadFloor) the kit's bytes, relit under the same sky by
// Include/RoadFloor4.hlsl, replace the ground's colour wherever a route or one of its faces covers the pixel:
// over the macro drift (the ground kit's half of its bargain; the road kit's bytes are its own look) and under
// the wet band (the live tide line darkens a road as it does the ground). A chunk not resident shows the
// ground. A ground given no road floor (every region but Nine Mile Creek) keeps _RoadLoaded 0 and never reads
// a road map.
//
// Sorts through a SortingGroup (the ADR 0023 pattern) BELOW the Sea plane, so the ADR 0012 tide
// reveal keeps working unchanged. The wet band above the live waterline reads _WaterLevel — the
// same number the sea clips by. With no detail arrays bound (_DetailLoaded = 0) the shader falls
// back to the PR-1 flat two-tone colours, so a fresh checkout renders sanely before the first
// array build.
Shader "HiddenHarbours/TerrainSplat"
{
    Properties
    {
        [Header(Height field. Shared vocabulary with the water shader)]
        [NoScaleOffset] _HeightTex ("Seabed height map. R is elevation", 2D) = "black" {}
        _HeightMin      ("Height map min in metres", Float) = -4.0
        _HeightMax      ("Height map max in metres", Float) = 6.0
        _HeightWorldMin ("Height map world min xy", Vector) = (-380, -260, 0, 0)
        _HeightWorldSize("Height map world size xy", Vector) = (760, 520, 0, 0)
        _WaterLevel     ("Water level in metres. Sim driven", Float) = 0.5

        [Header(Detail texture array. Built by TerrainTexArrayBuilder)]
        [NoScaleOffset] _DetailArr256 ("Detail array 256 class", 2DArray) = "" {}
        _DetailLoaded ("Detail arrays loaded", Float) = 0.0
        _DetailOffsetCellMetres ("Hashed offset cell in metres", Float) = 32.0

        [Header(Terrain light 6. The kit relit from its baked maps. Built by TerrainTexArrayBuilder)]
        [NoScaleOffset] _RelightNormal ("Relight normal and pond", 2DArray) = "" {}
        [NoScaleOffset] _RelightLight  ("Relight sky visibility and height", 2DArray) = "" {}
        [NoScaleOffset] _RelightDetail ("Relight marks and tips", 2DArray) = "" {}
        [NoScaleOffset] _RelightRamp   ("Relight palettes and slice parameters", 2D) = "black" {}
        _RelightLoaded ("Relight maps loaded", Float) = 0.0
        [NoScaleOffset] _TLOccSkyv ("Occlusion R and hidden sky G in height uv. Black is unset", 2D) = "black" {}

        [Header(Terrain light 6 sky. The rig afternoon until the engine feeds it)]
        _TLSunF         ("Sun toward floor xyz with y south. Used while no cycle runs", Vector) = (-0.538986, -0.196175, 0.819152, 0)
        _TLSunI         ("Sun intensity", Float) = 1.0
        _TLSkyI         ("Sky intensity", Float) = 0.6
        _TLExpo         ("Exposure", Float) = 1.0
        _TLWet          ("Wet", Range(0, 1)) = 0.0
        _TLRain         ("Rain", Range(0, 1)) = 0.0
        _TLFog          ("Fog", Range(0, 1)) = 0.0
        _TLWind         ("Wind", Range(0, 1)) = 0.22
        _TLGrade        ("Grade on", Float) = 1.0
        _TLKey          ("Key colour in sRGB bytes", Vector) = (255, 240, 207, 0)
        _TLAmbient      ("Ambient colour in sRGB bytes", Vector) = (29, 59, 74, 0)
        _TLWash         ("Wash colour in sRGB bytes", Vector) = (255, 244, 221, 0)
        _TLFogColour    ("Fog colour in sRGB bytes", Vector) = (186, 203, 211, 0)
        _TLSkyColour    ("Sky colour in sRGB bytes", Vector) = (176, 201, 216, 0)
        _TLGradeWeights ("Grade weights aa amb ka wa", Vector) = (0.3, 0.62, 0.16, 0.03)
        _TLSeaDir       ("Swell direction. Zero is unset and reads as one", Float) = 0.0
        _TLFrameRate    ("Loop frames per second", Float) = 8.0
        _TLOrigin       ("Pixel grid origin xy in world metres", Vector) = (0, 0, 0, 0)

        [Header(Road floor. Road path kit v4 chunks streamed by RoadFloorStreamer)]
        [NoScaleOffset] _RoadNormal ("Road floor normal and pond", 2DArray) = "" {}
        [NoScaleOffset] _RoadLight  ("Road floor sky visibility role height and palette", 2DArray) = "" {}
        [NoScaleOffset] _RoadDetail ("Road floor marks and tips", 2DArray) = "" {}
        [NoScaleOffset] _RoadRamp   ("Road floor palettes and chunk parameters", 2D) = "black" {}
        [NoScaleOffset] _RoadIndex  ("Road floor chunk slots", 2D) = "black" {}
        _RoadLoaded ("Road floor loaded", Float) = 0.0
        _RoadOrigin ("Road floor grid origin xy in world metres and z px per metre", Vector) = (0, 0, 32, 0)
        _RoadGrid   ("Road floor grid in chunks", Vector) = (0, 0, 0, 0)

        [Header(Painted splat maps. Twenty four channels across six textures)]
        [NoScaleOffset] _SplatA ("Splat A. Grass Marram Sand Shingle", 2D) = "black" {}
        [NoScaleOffset] _SplatB ("Splat B. Ripple Shelf Silt Dirt", 2D) = "black" {}
        [NoScaleOffset] _SplatC ("Splat C. Marsh Sedge Foreshore Talus", 2D) = "black" {}
        [NoScaleOffset] _SplatD ("Splat D. Ledge Rockweed Musselbed Oysterreef", 2D) = "black" {}
        [NoScaleOffset] _SplatE ("Splat E. Eelgrass Irishmoss Lawn Mud", 2D) = "black" {}
        [NoScaleOffset] _SplatF ("Splat F. Path Woodsfloor Heath Tilled", 2D) = "black" {}

        [Header(Band floors in metres. Builder pushes StPetersShoreMap)]
        _FloorPaint   ("Paint floor", Float) = -1.95
        _FloorRipple  ("Ripple floor", Float) = -1.7
        _FloorSand    ("Sand floor", Float) = -0.4
        _FloorMarram  ("Marram floor", Float) = 1.6
        _FloorGrass   ("Grass floor", Float) = 4.2
        _FloorShingle ("Shingle floor. Weather coast", Float) = -0.4
        _BandBlendMetres ("Band edge blend in metres", Float) = 0.35
        _EdgeFadeMetres  ("Fade below paint floor in metres", Float) = 0.6

        [Header(Band meander. Same parameters as the CPU classifier)]
        _BandWiggleMetres ("Wiggle amplitude in metres", Float) = 0.8
        _BandWiggleScale  ("Wiggle scale in metres", Float) = 16.0
        _BandDetailMetres ("Detail amplitude in metres", Float) = 0.3
        _BandDetailScale  ("Detail scale in metres", Float) = 6.0

        [Header(Weather sector)]
        _IslandCenter  ("Island centre xy", Vector) = (70, 0, 0, 0)
        _IslandAspect  ("Island aspect. RadiusX over radiusY", Float) = 1.7308
        _WeatherFacing ("Weather facing xy", Vector) = (1, -1, 0, 0)
        _SectorFeather ("Sector feather", Float) = 0.12
        _SectorBlend   ("Sector blend width", Float) = 0.08

        [Header(Sandbar. Half width zero disables)]
        _BarFrom          ("Bar from xy", Vector) = (0, 0, 0, 0)
        _BarTo            ("Bar to xy", Vector) = (0, 0, 0, 0)
        _BarHalfWidth     ("Bar half width in metres", Float) = 0.0
        _BarSpineHalfWidth("Spine half width in metres", Float) = 8.0
        _BarSpineFloor    ("Spine floor in metres", Float) = 0.377
        _BarEdgeBlend     ("Bar edge blend in metres", Float) = 2.0

        [Header(Grain and macro variation)]
        _PixelsPerMetre ("Pixels per metre", Float) = 32.0
        _GrainScale     ("Grain cell in metres", Float) = 0.75
        _MacroScale     ("Macro scale in metres", Float) = 48.0
        _MacroStrength  ("Macro strength", Range(0, 1)) = 0.22
        _MacroTint      ("Macro tint", Color) = (0.72, 0.66, 0.55, 1)

        [Header(Pixel true blends. Zero on the first line is the soft blend as it was)]
        _BlendPixelTrue   ("Pixel true blends on", Float) = 1.0
        _BlendFringe      ("Fringe. Share of a blend that breaks into pixels", Range(0, 1)) = 0.75
        _BlendRagged      ("Ragged. Clumps over the ordered pattern", Range(0, 1)) = 0.9
        _BlendClumpMetres ("Clump scale in metres", Float) = 0.4

        [Header(Wet band above the waterline)]
        _DuneFloor ("Minimum elevation for dune grass (m)", Float) = -100
        _DuneRetreat ("Additional dune clearance (m elevation)", Float) = 0
        _DunePatch ("Dune clump scale (m)", Float) = 1
        _DuneFringe ("Dune clump fringe", Range(0.01, 0.5)) = 0.25
        _WetBandMetres ("Wet band in metres", Float) = 0.45
        _WetStrength   ("Wet strength", Range(0, 1)) = 0.45
        _WetTint       ("Wet tint", Color) = (0.45, 0.52, 0.58, 1)
        _SandFilm ("Damp sand multiplier (linear RGB) and strength", Vector) = (1, 1, 1, 0)
        _SandPatch ("Damp patch scale (m)", Float) = 0.4
        _SandTones ("Damp sand steps", Float) = 4
        _SandLipPixels ("Reflective sand width (art pixels)", Float) = 0
        _SandBackwash ("Exposed lip below still tide (art pixels)", Float) = 0
        _SandGlintScale ("Glint scale (m)", Float) = 0.1
        _SandGloss ("Gloss gain (linear RGB) and coverage", Vector) = (0, 0, 0, 0)

        [Header(Fallback colours when no detail arrays. A base and B grain)]
        _GrassColA   ("Grass A", Color) = (0.30, 0.46, 0.22, 1)
        _GrassColB   ("Grass B", Color) = (0.38, 0.55, 0.27, 1)
        _MarramColA  ("Marram A", Color) = (0.47, 0.52, 0.28, 1)
        _MarramColB  ("Marram B", Color) = (0.56, 0.60, 0.33, 1)
        _SandColA    ("Sand A", Color) = (0.80, 0.72, 0.48, 1)
        _SandColB    ("Sand B", Color) = (0.87, 0.79, 0.56, 1)
        _ShingleColA ("Shingle A", Color) = (0.48, 0.47, 0.44, 1)
        _ShingleColB ("Shingle B", Color) = (0.58, 0.56, 0.52, 1)
        _RippleColA  ("Ripple A", Color) = (0.56, 0.31, 0.20, 1)
        _RippleColB  ("Ripple B", Color) = (0.66, 0.40, 0.26, 1)
        _ShelfColA   ("Shelf A", Color) = (0.30, 0.29, 0.25, 1)
        _ShelfColB   ("Shelf B", Color) = (0.37, 0.35, 0.30, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "HHTerrainSplat"
            Tags { "LightMode" = "Universal2D" }

            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB   // The calm mirror: ground cover leaves the alpha class under it alone
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_HeightTex); SAMPLER(sampler_HeightTex);
            TEXTURE2D(_SplatA); SAMPLER(sampler_SplatA);
            TEXTURE2D(_SplatB); SAMPLER(sampler_SplatB);
            TEXTURE2D(_SplatC); SAMPLER(sampler_SplatC);
            TEXTURE2D(_SplatD); SAMPLER(sampler_SplatD);
            TEXTURE2D(_SplatE); SAMPLER(sampler_SplatE);
            TEXTURE2D(_SplatF); SAMPLER(sampler_SplatF);
            TEXTURE2D_ARRAY(_DetailArr256); SAMPLER(sampler_DetailArr256);
            TEXTURE2D(_TLOccSkyv); SAMPLER(sampler_TLOccSkyv);

            CBUFFER_START(UnityPerMaterial)
                float  _HeightMin, _HeightMax;
                float4 _HeightWorldMin, _HeightWorldSize;
                float  _WaterLevel;

                float _DetailLoaded, _DetailOffsetCellMetres;
                float _ShoreLoaded, _ShoreStep4, _ShoreBlendMetres, _ShoreSourceBlendMetres;
                float4 _ShoreSteps0123;
                float4 _ShoreGrid;
                float4 _ShoreRange01, _ShoreRange23, _ShoreRange4;
                int _ShoreSeed;
                float4 _ShoreWrack, _ShorePattern, _ShoreLip, _ShoreLipShadow;
                float _ShoreWallsLoaded;
                float4 _ShoreWallGrid;
                float _ShoreProofKind;
                // The region's ledge calm (TerrainLedgeCalm): strength, saturation kept, contrast kept, pivot.
                float4 _ShoreLedgeCalm;

                float  _RelightLoaded;
                float4 _TLSunF;
                float  _TLSunI, _TLSkyI, _TLExpo, _TLWet, _TLRain, _TLFog, _TLWind, _TLGrade;
                float4 _TLKey, _TLAmbient, _TLWash, _TLFogColour, _TLSkyColour, _TLGradeWeights;
                float  _TLSeaDir, _TLFrameRate;
                float4 _TLOrigin;

                float  _RoadLoaded;
                float4 _RoadOrigin, _RoadGrid;

                float _FloorPaint, _FloorRipple, _FloorSand, _FloorMarram, _FloorGrass, _FloorShingle;
                float _BandBlendMetres, _EdgeFadeMetres;
                float _BandWiggleMetres, _BandWiggleScale, _BandDetailMetres, _BandDetailScale;

                float4 _IslandCenter, _WeatherFacing;
                float  _IslandAspect, _SectorFeather, _SectorBlend;

                float4 _BarFrom, _BarTo;
                float  _BarHalfWidth, _BarSpineHalfWidth, _BarSpineFloor, _BarEdgeBlend;

                float  _PixelsPerMetre, _GrainScale, _MacroScale, _MacroStrength;
                float4 _MacroTint;
                float  _BlendPixelTrue, _BlendFringe, _BlendRagged, _BlendClumpMetres;
                float  _WetBandMetres, _WetStrength, _DuneFloor;
                float4 _WetTint;
                float  _DuneRetreat, _DunePatch, _SandPatch, _SandLipPixels;
                float  _DuneFringe, _SandTones, _SandBackwash, _SandGlintScale;
                float4 _SandFilm, _SandGloss;

                float4 _GrassColA, _GrassColB, _MarramColA, _MarramColB, _SandColA, _SandColB;
                float4 _ShingleColA, _ShingleColB, _RippleColA, _RippleColB, _ShelfColA, _ShelfColB;
            CBUFFER_END

            #include "Include/TerrainShoreLines.hlsl"

            // The ledge calm on one texel's colour. Twin: TerrainLedgeCalmMath.Calm.
            float3 TerrainLedgeCalm(float3 col, float rock, float4 calm)
            {
                float k = saturate(calm.x) * saturate(rock);
                float l = dot(col, float3(0.2126, 0.7152, 0.0722));
                float3 muted = lerp(float3(l, l, l), col, calm.y);
                float target = lerp(calm.w, l, calm.z);
                float3 drawn = l > 1e-4 ? muted * (target / l) : float3(target, target, target);
                return lerp(col, drawn, k);
            }

            // The day/night cycle's sun, DayNightController's globals (set per frame, never material
            // properties, so they live outside UnityPerMaterial, as in CliffFace and SpriteLitDecor):
            // _SunDir.xy the unit ground direction TOWARD the sun, +y north, and (0, 0) while no cycle
            // runs; _SunElevation 1 at noon, 0 at the horizon, negative at night; _ShadowStrength the
            // elevation folded with the live weather (DayNightMath.ShadowStrength).
            float4 _SunDir;
            float  _SunElevation;
            float  _ShadowStrength;
            // Hash integer texels directly. Multiplying large world coordinates
            // by a fractional constant loses the low bits near the creek.
            float SnowGrain(float2 pixel)
            {
                uint2 p = asuint(int2(pixel));
                uint h = (p.x * 374761393u + p.y * 668265263u);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (h >> 8) * (1.0 / 16777216.0);
            }
            TEXTURE2D(_SnowBanks);
            float4 _SnowBankRect;
            float _FoliageSnow;
            float4 _WindWorld;
            float4 _SnowDusk, _SnowCoast, _SnowGround, _SnowShade, _SnowMiddle, _SnowLight;

            // (W4-4a) The UNDERWATER CLIP's two globals, outside UnityPerMaterial like the sun's: the
            // sea's drawn coverage in this camera (IsoFacetHullFeature's displaced-water target, alpha 1
            // exactly where the sea is opaque), read with Load() at the pixel like the overlay that
            // composes it; and the flag that says the coverage is this camera's, lowered for every camera
            // before its passes are added and raised only by its own water pass while
            // GameConfig.TerrainUnderwaterClip is on. 0 is the ground as it has always drawn.
            Texture2D<float4> _HHWaterScreenTex;
            float _HHTerrainUnderwaterClip;

            #include "Assets/_Project/Art/Shaders/Include/TerrainLight6.hlsl"
            #include "Assets/_Project/Art/Shaders/Include/RoadFloor4.hlsl"

            // =========================================================================================
            //  THE MATERIAL TABLE — canonical order 0..19. Mirrored by TerrainTexArrayBuilder (C#) and
            //  by the splat channel packing (A.rgba, B.rgba, C.rgba, D.rgba, E.rgba). A pin test holds
            //  all three together. APPEND ONLY: committed splat PNGs and this unpack agree on index
            //  meaning.
            //    0 grass   1 marram   2 sand       3 shingle   4 ripple     5 shelf      6 silt
            //    7 dirt    8 marsh    9 sedge     10 foreshore 11 talus    12 ledge     13 rockweed
            //   14 musselbed  15 oysterreef  16 eelgrass  17 irishmoss          (kit v3 reef beds)
            //   18 lawn                                                          (the mown dooryard)
            //   19 mud                                                           (the px kit, E.a)
            //   20 path                                                          (terrain pass 9, F.r)
            //   21 woodsfloor 22 heath 23 tilled (F.gba). Two more grass triplets start at 72 and 75.
            //  ONE array since the px flip (2026-09-17, owner ruling A2): every material samples
            //  _DetailArr256 at 8 m, and the old MAT_ARRAY selector retired with the 512 array.
            //  MAT_SLICE: base slice (the _Lo step; +1 base, +2 _Hi — the kit ladder, README §2). The
            //  seven that left the 512 array were appended after lawn (36..54); mud is 57 and path 60.
            //  MAT_OFFSET: hashed per-cell UV offset allowed (README §4: NEVER on a directional
            //  material — an offset slices a ripple train, a wind-combed stand, a bedding plane, a
            //  lie of fronds, a MUSSEL LIE or an EELGRASS RIBBON apart at the cell border. That list
            //  is ripple, marram, foreshore, ledge, rockweed, musselbed and eelgrass; all seven carry
            //  enough low-frequency variation to hide the repeat alone. Oysterreef and Irishmoss DO
            //  take an offset — oyster clusters are near-isotropic and moss cushions scatter — which
            //  is why the four beds do not share one flag. Mud and path take one too, like dirt: a
            //  cracked skin, a churned flood or a gravel track has no lie to slice.)
            //  The relight's maps (terrain pass 9) are built in the albedo array's slice order, so
            //  MAT_SLICE addresses them too, and TSA_MatUV's offset moves a material's maps with its albedo.
            // =========================================================================================
            static const float MAT_SLICE[24]  = { 0, 3, 6, 36, 39, 9, 42, 12, 15, 18, 45, 48, 21, 24, 51, 54, 27, 30, 33, 57, 60, 63, 66, 69 };
            static const float MAT_METRES[24] = { 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8 };
            static const float MAT_OFFSET[24] = { 0, 0, 1, 1, 0, 1, 1, 1, 1, 1, 0, 1, 0, 0, 0, 1, 0, 1, 1, 1, 1, 1, 1, 1 };

            // The one place the material count lives for the fragment's local arrays and loops. The
            // three tables above must stay LITERAL-sized (the pin test parses their declared length
            // out of this source), but an array declared 18 and walked to 14 renders nothing for the
            // beds and says nothing about it — so the loops read this instead of a repeated digit.
            #define HH_MAT_COUNT 24
            // The shared include's copy of the tables stands down (W4-4): these, pinned literal here,
            // are the ones, and ShallowsFloorShaderTests hold that copy equal to them.
            #define TSA_TABLES_DEFINED

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 worldXY    : TEXCOORD0;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.worldXY = posWS.xy;
                return o;
            }

            // The ground's albedo, shared with the sea's floor (W4-4): the helpers that were here (the
            // hash, the value noise, the three octaves, the bar's distance, the soft band, the tile
            // coordinates and the kit ladder), the frag's weights, the albedo sum, the macro drift and
            // the wet band, all in Include/TerrainSplatAlbedo.hlsl now. The terrain samples through each
            // texture's own sampler, as it always has.
            #define TSA_SAMPLE_SPLAT(tex, smp, uv) SAMPLE_TEXTURE2D(tex, smp, uv)
            #define TSA_SAMPLE_KIT(uv, slice, duvx, duvy) SAMPLE_TEXTURE2D_ARRAY_GRAD(_DetailArr256, sampler_DetailArr256, uv, slice, duvx, duvy)
            #include "Assets/_Project/Art/Shaders/Include/TerrainSplatAlbedo.hlsl"
            // The blends drawn: one material per art texel where the weights are fractions (terrain blends).
            #include "Assets/_Project/Art/Shaders/Include/TerrainPixelTrueBlend.hlsl"

            // Relight the same slice that TSA_SampleMat would use. The
            // rig returns sRGB bytes; the albedo array samples sRGB into linear, so the bytes are
            // linearised to land where the albedo would. The maps are LOADed whole texels (data, never
            // filtered), so no derivatives are needed inside the branch.
            float3 RelightMat(int i, float2 wp, float intensity, TL6Sky sky, int2 W, float occ, float skyv)
            {
                float2 t = floor(frac(TSA_MatUV(i, wp)) * TL6_TILE);
                int2 T = int2((int)t.x, (TL6_TILE - 1) - (int)t.y);   // the array's rows run up the tile, the rig's down

                int slice = (int)TSA_Slice(i, wp, intensity);
                return TL6SrgbToLinear(TL6Relight(slice, T, W, sky, occ, skyv));
            }

            // The relight's sky, once per fragment. The sun is the day/night cycle's while it runs,
            // turned into the rig's floor space (x east, y SOUTH, z up; the elevation as the sine), and
            // the material's _TLSunF while it does not. The cycle's weather rides on the sun's strength:
            // _ShadowStrength is the elevation times what the weather lets through, so over the
            // elevation it is that share. The loop's frame follows the clock at the kit's rate.
            TL6Sky TerrainSky()
            {
                float3 l = _TLSunF.xyz;
                float sunI = _TLSunI;
                if (length(_SunDir.xy) > 1e-4)
                {
                    float e = _SunElevation;
                    float2 g = normalize(_SunDir.xy) * sqrt(saturate(1.0 - e * e));
                    l = float3(g.x, -g.y, e);
                    sunI *= e > 0.0 ? saturate(_ShadowStrength / e) : 1.0;
                }
                int fi = (int)floor(_Time.y * _TLFrameRate) & (TL6_LOOP - 1);
                return TL6MakeSky(l, sunI, _TLSkyI, _TLExpo, _TLWet, _TLRain, _TLFog, _TLWind, _TLGrade > 0.5,
                                  _TLKey.rgb, _TLAmbient.rgb, _TLWash.rgb, _TLFogColour.rgb, _TLSkyColour.rgb,
                                  _TLGradeWeights, _TLSeaDir, fi);
            }

            // The rain on open ground (RainLanding): x how full the puddles stand, y the rain falling now, z running
            // seconds, w the metres from one puddle's place to the next. All zero with no rain about: not a texel changes.
            // _GroundPuddleSize: x y the shortest and longest half length in metres, z the share of places that hold one.
            float4 _GroundRain, _GroundPuddle, _GroundPuddleSize;

            // How deep in a puddle this texel lies (over 0 is water). Each place on a loose grid holds one small puddle or
            // none, wholly inside its own cell, so they never run together and never cross a path. from is the texel from
            // the puddle's middle, in texels.
            float PuddleDepth(float2 px, out float2 from, out float halfLong, out float full)
            {
                float2 p = (px + 0.5) / 32.0;
                float2 place = max(_GroundRain.w, 0.5) * float2(1.0, 0.72);
                float2 g = floor(p / place);
                float has = TSA_Hash21(g + float2(89.9, 23.1));
                halfLong = lerp(_GroundPuddleSize.x, _GroundPuddleSize.y, TSA_Hash21(g + float2(3.7, 67.3)));
                float2 reach = halfLong * float2(1.0, 0.48);
                float2 mid = g * place + reach * 1.2 + (place - reach * 2.4) * float2(TSA_Hash21(g + float2(7.3, 1.7)), TSA_Hash21(g + float2(41.1, 13.9)));
                // The deep ones fill first and dry last.
                float from01 = has / max(_GroundPuddleSize.z, 1e-3) * 0.5;
                full = has < _GroundPuddleSize.z ? sqrt(saturate((_GroundRain.x - from01) / (1.0 - from01))) : 0.0;
                if (full < 0.3) full = 0.0;
                from = floor((p - mid) * 32.0);
                float ragged = (TSA_VNoise(p * float2(3.3, 4.6), 71.0) - 0.5) * 0.75 + (TSA_VNoise(p * float2(9.0, 12.0), 73.0) - 0.5) * 0.2;
                return full > 0.0 ? full - length((p - mid) / reach) - ragged : -1.0;
            }

            // Bare ground in the rain: dark and a little shiny all over, and in its dips a few small puddles that show the
            // ground through them, a line of the sky, and a ring where a drop lands. On the art's own pixels.
            float3 RainPuddles(float3 col, float2 wpx, float bare)
            {
                float2 px = floor(wpx * 32.0 + 0.01);
                float wet = saturate(_GroundRain.x * 1.8);
                float3 dry = col;
                col *= lerp(1.0, 0.72, wet * bare);
                float3 sky = _GroundPuddle.rgb;
                if (bare > 0.4 && fmod(abs(px.x + px.y), 2.0) < 0.5 && TSA_VNoise(px / float2(7.0, 3.0), 75.0) > 0.72)
                    col += sky * 0.1 * wet;
                float2 from, f2; float halfLong, full, h2, u2;
                float deep = PuddleDepth(px, from, halfLong, full);
                if (deep < -0.2 || full <= 0.0 || bare < 0.45) return col;
                if (deep <= 0.0) return lerp(col, dry * 0.5, 0.8);
                // Its far bank stands dark over the water.
                if (PuddleDepth(px + float2(0.0, 2.0), f2, h2, u2) <= 0.0) return dry * 0.4;
                float k = _GroundPuddle.a * (deep > 0.3 ? 1.0 : deep > 0.12 ? 0.75 : 0.5);
                float3 pool = lerp(dry * 0.5, sky, k);
                float turn = TSA_Hash21(floor(px / 32.0 / max(_GroundRain.w, 0.5) / float2(1.0, 0.72)) + float2(17.3, 5.9));
                float row = floor((turn - 0.6) * halfLong * 12.0);
                float x = from.x + (turn - 0.5) * halfLong * 24.0;
                if (deep > 0.14 && (from.y == row && abs(x) < halfLong * (6.0 + 6.0 * turn) || from.y == row - 2.0 && abs(x - halfLong * 13.0) < halfLong * 5.0))
                    pool = lerp(pool, sky * 1.35, 0.7);
                float2 tile = floor(px / 11.0), at = px - tile * 11.0 - 5.0;
                float n = TSA_VNoise(tile * 3.7 + 0.5, 79.0), age = frac(_GroundRain.z * 0.9 + n * 7.0);
                float r = length(at * float2(1.0, 1.7));
                if (n < _GroundRain.y * 0.75 && abs(r - age * 5.5) < 0.6) pool += 0.13 * (1.0 - age);
                return pool;
            }

            half4 frag (Varyings i) : SV_Target
            {
                // (W4-4a) THE UNDERWATER CLIP, first: under the sea's opaque pixels this fragment
                // changes nothing (the overlay composes them with alpha 1, which replaces whatever
                // lies below), so it stops before its first read. The sea's own coverage, not a
                // level: still water, the swash, the shore fringe, the lift and the hull guard are in
                // it by construction, and wherever the sea draws nothing, or draws translucent, the
                // ground draws exactly as before.
                [branch]
                if (_HHTerrainUnderwaterClip > 0.5)
                {
                    if (_HHWaterScreenTex.Load(int3(int2(i.positionCS.xy), 0)).a >= 1.0)
                        discard;
                }

                float2 wp = i.worldXY;

                // Quantise the NOISE domain to the art's pixel grid so procedural grain reads as
                // pixel-art texture (the kit itself is sampled Point, already on the grid).
                float ppm = max(_PixelsPerMetre, 1.0);
                float2 wpx = floor(wp * ppm) / ppm;

                // Elevation from the shared painted field — the water shader's mapping, verbatim.
                float2 uv = (wp - _HeightWorldMin.xy) / max(_HeightWorldSize.xy, float2(1e-3, 1e-3));
                float r = SAMPLE_TEXTURE2D(_HeightTex, sampler_HeightTex, uv).r;
                float e = lerp(_HeightMin, _HeightMax, r);

                // The painting's outer hem: fade out below the paint floor, where the ground hands
                // off to the sea's own seabed rendering. Raw elevation — the footprint is a ruling,
                // not scenery (StPetersShoreMap's clamp comment).
                float alpha = TSA_Hem(e);
                clip(alpha - 0.003);

                // The ground's weights and ladder intensities: the height bands under the painted
                // splats (Include/TerrainSplatAlbedo.hlsl, the sea's floor reads the same).
                float w[HH_MAT_COUNT], intensity[HH_MAT_COUNT];
                float2 suv = TSA_WarpUV(wpx, uv);
                TSA_GroundWeights(wp, wpx, suv, e, w, intensity);
                // Keep the continuous track edge before pixel-true blending chooses a
                // material. Snow must not alternate with bare mud inside a worn path.
                float track = w[7] + w[19] + w[20];
                float4 shoreAddresses[5];
                // seat ruling s15, 11-07: physical protection on a wall's strand;
                // the S11 procedural foot exclusion elsewhere, including fixtures without walls.
                float protectedFoot = SL_FootGuard(uv, max(w[5], max(w[11], w[12])));
                float2 weightWP = SL_Prepare(wp, uv, protectedFoot, w[0] + w[7] + w[18] + w[19] + w[21] + w[22] + w[23],
                    max(w[2], w[3]), shoreAddresses);
                float2 weightUV = (weightWP - _HeightWorldMin.xy) / max(_HeightWorldSize.xy, float2(1e-3, 1e-3));
                float weightE = e;
                [branch] if (any(weightWP != wp))
                {
                    float weightHeight01 = SAMPLE_TEXTURE2D_LOD(_HeightTex, sampler_HeightTex, weightUV, 0).r;
                    weightE = lerp(_HeightMin, _HeightMax, weightHeight01);
                    // The re-read takes the same warp at its own point (one law): the weights stay continuous
                    // where the shore offset fades to zero at its band's edge.
                    float2 weightWPX = floor(weightWP * ppm) / ppm;
                    TSA_GroundWeights(weightWP, weightWPX, TSA_WarpUV(weightWPX, weightUV), weightE, w, intensity);
                }

                // Where the two painted channels become one sand material, combine
                // their ladder intensities before the pixel pick discards one weight.
                float strandIntensity = saturate((w[1] > 0 ? intensity[1] : 0) + (w[2] > 0 ? intensity[2] : 0));
                // THE BLENDS, DRAWN (terrain blends; Include/TerrainPixelTrueBlend.hlsl). Where the weights
                // above are fractions, the ground is read once more at the centre of the art texel this pixel
                // lies in (the same law at its own point, as the shore re-read is) and one material takes the
                // texel: every screen pixel of a texel reaches the same answer, so a blend edge lands on the
                // sprites' pixel grid at any zoom and stays put under the camera. The reads above are left as
                // they were: the shore lines take the soft weights they always have, and with _BlendPixelTrue
                // at 0 this block never runs and the ground is the soft blend, bit for bit.
                [branch] if (_BlendPixelTrue > 0.5 && TPB_Blended(w))
                {
                    float2 texel = floor(weightWP * ppm);
                    float2 texelWPX = texel / ppm;
                    float2 texelWP = (texel + 0.5) / ppm;
                    float2 texelUV = (texelWP - _HeightWorldMin.xy) / max(_HeightWorldSize.xy, float2(1e-3, 1e-3));
                    float texelHeight01 = SAMPLE_TEXTURE2D_LOD(_HeightTex, sampler_HeightTex, texelUV, 0).r;
                    float texelE = lerp(_HeightMin, _HeightMax, texelHeight01);
                    TSA_GroundWeights(texelWP, texelWPX, TSA_WarpUV(texelWPX, texelUV), texelE, w, intensity);
                    TPB_Pick(TPB_Fringe(TPB_Threshold(texel, texelWPX, _BlendRagged, _BlendClumpMetres), _BlendFringe), w);
                }

                // Keep the roots of dune marram above spring high even on a painted
                // or warped blend. Use the strand's seeded grains independently
                // of the terrain blend mode. Marsh sedge can flood.
                int2 strandPixel = int2(floor(wp * ppm));
                [branch] if (e < _DuneFloor + _DuneRetreat + _BandBlendMetres && (w[1] > 0 || w[2] > 0))
                {
                    // Retreat in clumps, never pushing roots below the dry minimum.
                    float duneNoise = TSA_VNoise(wpx / max(_DunePatch, 1e-3), 5.0);
                    float retreat = _DuneRetreat * smoothstep(0.5 - _DuneFringe, 0.5 + _DuneFringe, duneNoise);
                    float dry = smoothstep(_DuneFloor, _DuneFloor + max(_BandBlendMetres, 1e-3), e - retreat);
                    if (e <= _DuneFloor || dry < SL_Random(strandPixel.x, SL_Hash(asuint(strandPixel.y))))
                    {
                        w[2] += w[1];
                        w[1] = 0;
                        intensity[2] = strandIntensity;
                    }
                }

                // --- SHADE ------------------------------------------------------------------------
                // Tool-only float target: the same layer and distance used below, before lighting.
                [branch] if (_ShoreProofKind > 0.5)
                {
                    int proofKind = clamp((int)round(_ShoreProofKind) - 1, 0, 4);
                    float3 proofColour;
                    float opacity = SL_Layer(shoreAddresses[proofKind], proofKind, float3(1, 1, 1), proofColour);
                    return float4(opacity, shoreAddresses[proofKind].r, protectedFoot, 1);
                }
                float3 col = float3(0, 0, 0);
                if (_DetailLoaded > 0.5)
                {
                    // The kit path: sample only the materials actually present (paint is spatially
                    // coherent, so the branch stays cheap — most pixels carry one or two materials).
                    // Derivatives once, outside all flow control (see TSA_SampleMat).
                    float2 dwx = ddx(wp);
                    float2 dwy = ddy(wp);
                    [branch]
                    if (_RelightLoaded > 0.5)
                    {
                        // Terrain pass 9, the maps bound: the relight's sky, the texel on the world's
                        // pixel grid (the rig's X east and Y SOUTH, where it anchors its noise and
                        // hashes) and the two per-texel inputs, once per fragment. Then every material
                        // present, relit when its tiles have maps and from the albedo otherwise.
                        // A real loop: unrolled, the relight would be inlined twenty-four times.
                        TL6Sky sky = TerrainSky();
                        int2 W = int2((int)floor((wp.x - _TLOrigin.x) * ppm), (int)floor((_TLOrigin.y - wp.y) * ppm));
                        float2 os = SAMPLE_TEXTURE2D_LOD(_TLOccSkyv, sampler_TLOccSkyv, uv, 0).rg;
                        float occ = os.r, skyv = 1.0 - os.g;
                        // The loop indexes its arrays at run time, which puts them in indexable memory:
                        // copied HERE, so that cost stays inside this branch and the albedo path below
                        // keeps w and intensity in registers, as before pass 9.
                        float rw[HH_MAT_COUNT], ri[HH_MAT_COUNT];
                        for (int ci = 0; ci < HH_MAT_COUNT; ci++) { rw[ci] = w[ci]; ri[ci] = intensity[ci]; }
                        [loop]
                        for (int mi = 0; mi < HH_MAT_COUNT; mi++)
                        {
                            [branch]
                            if (rw[mi] > 0.004)
                            {
                                [branch]
                                if (TL6Params((int)MAT_SLICE[mi]).w > 0.5)
                                    col += rw[mi] * RelightMat(mi, wp, ri[mi], sky, W, occ, skyv);
                                else
                                    col += rw[mi] * TSA_SampleMat(mi, wp, ri[mi], dwx, dwy);
                            }
                        }
                    }
                    else
                    {
                        // The kit's albedo alone, as before pass 9 (and so no relight map is ever
                        // loaded while _RelightLoaded is 0).
                        col = TSA_KitAlbedo(wp, w, intensity, dwx, dwy);
                    }
                }
                else
                {
                    // PR-1 fallback: flat two-tone colours so the ground renders before the first
                    // array build (fresh checkout, or the guard test's bare material).
                    float grain = saturate(TSA_VNoise(wpx / max(_GrainScale, 1e-3), 11.0) * 0.65
                                         + TSA_VNoise(wpx / max(_GrainScale * 3.7, 1e-3), 23.0) * 0.35);
                    col += w[0] * lerp(_GrassColA.rgb,   _GrassColB.rgb,   grain);
                    col += w[1] * lerp(_MarramColA.rgb,  _MarramColB.rgb,  grain);
                    col += w[2] * lerp(_SandColA.rgb,    _SandColB.rgb,    grain);
                    col += w[3] * lerp(_ShingleColA.rgb, _ShingleColB.rgb, grain);
                    col += w[4] * lerp(_RippleColA.rgb,  _RippleColB.rgb,  grain);
                    col += w[5] * lerp(_ShelfColA.rgb,   _ShelfColB.rgb,   grain);
                    // The twelve paint-only materials borrow their nearest band cousin's colours —
                    // the kit's own substrate pairings (README §5): foreshore is on the Island sand
                    // ramp, talus/ledge/rockweed on the red-bed rock ramps, and the four beds sit on
                    // the anoxic bed mud (mussel/oyster), the silted sand ramp (eelgrass) and the red
                    // cobble (irish moss). Approximate by construction — this path only renders on a
                    // fresh checkout, before the first array build.
                    col += w[6]  * lerp(_RippleColA.rgb,  _RippleColB.rgb,  grain);   // silt
                    col += w[7]  * lerp(_ShelfColA.rgb,   _SandColB.rgb,    grain);   // dirt
                    col += w[8]  * lerp(_GrassColA.rgb,   _MarramColB.rgb,  grain);   // marsh
                    col += w[9]  * lerp(_MarramColA.rgb,  _GrassColB.rgb,   grain);   // sedge
                    col += w[10] * lerp(_SandColA.rgb,    _RippleColB.rgb,  grain);   // foreshore
                    col += w[11] * lerp(_ShingleColA.rgb, _ShelfColB.rgb,   grain);   // talus
                    col += w[12] * lerp(_ShelfColA.rgb,   _ShingleColB.rgb, grain);   // ledge
                    col += w[13] * lerp(_ShelfColA.rgb,   _GrassColB.rgb,   grain);   // rockweed
                    col += w[14] * lerp(_ShelfColA.rgb,   _ShelfColB.rgb,   grain);   // musselbed
                    col += w[15] * lerp(_ShelfColA.rgb,   _ShingleColB.rgb, grain);   // oysterreef
                    col += w[16] * lerp(_MarramColA.rgb,  _GrassColB.rgb,   grain);   // eelgrass
                    col += w[17] * lerp(_RippleColA.rgb,  _ShelfColB.rgb,   grain);   // irishmoss
                    col += w[18] * lerp(_GrassColA.rgb, _GrassColB.rgb, grain);
                    col += w[21] * lerp(_ShelfColA.rgb, _GrassColA.rgb, grain);
                    col += w[22] * lerp(_MarramColA.rgb, _GrassColB.rgb, grain);
                    col += w[23] * lerp(_ShelfColA.rgb, _SandColB.rgb, grain);
                    col += w[19] * lerp(_ShelfColA.rgb,   _SandColB.rgb,    grain);   // mud, on dirt's pair
                    col += w[20] * lerp(_ShingleColA.rgb, _SandColB.rgb,    grain);   // path, stones on sand
                }

                // Macro variation: tens-of-metres tint drift that kills any large-scale flatness.
                // The kit flattens each tile's low-frequency mean on purpose (README §4) — this
                // layer is the shader's half of that bargain.
                col = TSA_Macro(col, wp);

                // NMC H4: the road floor over the ground, where its chunks are resident (see the header).
                [branch]
                if (_RoadLoaded > 0.5)
                    col = RF4Over(col, wp, TerrainSky());

                // Read the same relit floor and bank field as the bare ground.
                // The margin may move inland, never seaward.
                [branch] if (_FoliageSnow > 0 && e > _SnowCoast.x)
                {
                    float2 px = floor(wp * ppm);
                    float fleck = SnowGrain(px);
                    float chip = SnowGrain(floor(px / 3));
                    float bank = TSA_VNoise(wpx * _SnowCoast.z * 5.0, 41.0);
                    float field = w[0] + w[1] + w[8] + w[9] + w[12] + w[18] + w[21] + w[22] + w[23];
                    float eligible = field + w[2] * _SnowGround.x + (w[3] + w[5] + w[11]) * _SnowGround.y;
                    float crumble = .22 * (chip - .5) + .15 * (fleck - .5);
                    float2 bankUV = (wp - _SnowBankRect.xy) * _SnowBankRect.zw;
                    float2 coverBank = _SnowBankRect.z > 0 && all(saturate(bankUV) == bankUV) ?
                        SAMPLE_TEXTURE2D_LOD(_SnowBanks, sampler_LinearClamp, bankUV, 0).rg : 0;
                    [branch] if (RF4Covered)
                    {
                        // RoadKit4's vegetation class covers sedge, ditches and verges.
                        // The gutter is unmarked conc2. Leave paint, brick, kerb faces
                        // and wheel paths clear except within the foot of a wall or post.
                        int2 grid = RF4Pixel(wp);
                        int slot = RF4Slot(grid);
                        float4 light = RF4LoadLight(slot, grid);
                        float4 detail = RF4LoadDetail(slot, grid);
                        float3 swatch = RF4Pal(slot, (int)light.a >> 3, 2);
                        bool gutter = all(abs(swatch - float3(142,143,135)) < .5) && !any(detail.rg);
                        // The road kit carries its own ditch water. Freeze those texels
                        // along a world-locked, broken edge before applying the snow grain.
                        bool ice = detail.b == TL6_CL_WATER * 28;
                        if (ice)
                        {
                            float freeze = smoothstep(.12, .66, _FoliageSnow + crumble);
                            col = lerp(col, float3(.34,.46,.51) * (.8 + .2 * chip), freeze);
                        }
                        bool soft = detail.b == 0 || detail.b == 112 || ice;
                        field = soft ? 1 : 0;
                        // A little slush on the road kit's gravel fines.
                        bool fines = all(abs(swatch - float3(151,138,116)) < .5);
                        eligible = soft ? .80 : gutter ? .61 : fines ? .28 : 0;
                        if (light.g != RF4_ROLE_FLOOR) eligible = 0;
                        track = 0;
                    }
                    float winter = saturate(4 * _FoliageSnow);
                    float melt = 1 - smoothstep(.38,.95,_FoliageSnow);
                    // Winter stubble keeps the native ground's grain. A surviving
                    // bank favours lee sides, hedges and local depressions.
                    float value = dot(col,float3(.26,.62,.12));
                    col = lerp(col, value * float3(1.32,1.03,.62), winter * saturate(w[1] + w[9] + w[12]));
                    // Only soften the three-pixel gaps in settled, open snow.
                    // Keep the original crumble for coasts, tracks and drift texture.
                    if (!RF4Covered && field >= .999 && track <= 0 && !any(coverBank)
                        && e > _SnowCoast.x + _SnowCoast.y)
                        chip = lerp(chip, .5, smoothstep(.58, .8, _FoliageSnow));
                    float threshold = .65 * bank + .35 * chip + crumble * .25;
                    [branch] if (melt > 0)
                    {
                        float shelter = coverBank.r;
                        float2 d = 1.5 / max(_HeightWorldSize.xy, float2(.01,.01));
                        float ne = SAMPLE_TEXTURE2D_LOD(_HeightTex, sampler_HeightTex, uv + d, 0).r;
                        float sw = SAMPLE_TEXTURE2D_LOD(_HeightTex, sampler_HeightTex, uv - d, 0).r;
                        float se = SAMPLE_TEXTURE2D_LOD(_HeightTex, sampler_HeightTex, uv + float2(d.x,-d.y), 0).r;
                        float nw = SAMPLE_TEXTURE2D_LOD(_HeightTex, sampler_HeightTex, uv - float2(d.x,-d.y), 0).r;
                        float mean = (ne + sw + se + nw) * .25;
                        float hollow = saturate((mean-r)*(_HeightMax-_HeightMin)*3);
                        float bankScale = TSA_VNoise(wpx*_SnowCoast.z,37);
                        float island = .32*bankScale + .48*bank + .20*chip + .22*crumble;
                        threshold = lerp(threshold, max(.025,island + .04 - .48*shelter - .25*hollow), melt);
                    }
                    // A low broken lip sits against foundations, including on paving.
                    float foot = coverBank.g;
                    eligible = max(eligible, foot);
                    float scallop = TSA_VNoise(wpx * 1.7, 57);
                    threshold += .16 * (scallop - .5) + .13 * saturate(track * 3);
                    if (e > _SnowCoast.x + _SnowCoast.y * saturate(bank + crumble))
                    {
                        if (track >= _SnowGround.z + crumble && foot < .35)
                            col *= lerp(float3(1,1,1), float3(0.49,0.57,0.65) * (1-.23*melt), winter);
                        else if (eligible > 0 && eligible * _FoliageSnow > max(.01, threshold))
                        {
                            // Eight compass bearings, locked to world texels so wind
                            // shifts cannot slide the drift marks across the ground.
                            float2 wind = _WindWorld.xy;
                            float2 axis = sign(wind) * step(.414 * abs(wind.yx), abs(wind));
                            if (dot(axis,axis) < .5) axis = float2(1,0);
                            float2 drift = float2(dot(px,axis),dot(px,float2(-axis.y,axis.x)));
                            float driftMark = SnowGrain(floor(drift / float2(9,1)));
                            float wave = TSA_VNoise(drift / float2(160,13), 59);
                            float lee = .27 * bank + .60 * wave + .13 * scallop;
                            float3 snow = lee > .76 ? _SnowShade.rgb :
                                lee > .61 || driftMark < .045 ? _SnowMiddle.rgb : _SnowLight.rgb;
                            snow = lerp(_SnowLight.rgb, snow, .48);
                            float tuft = SnowGrain(floor(px / float2(2,4)));
                            float bare = saturate((threshold - eligible * _FoliageSnow + .26) * 4);
                            if (field > .3 && tuft < .13 * bare && fleck < .72)
                                snow = lerp(snow, col, .76);
                            col = snow * lerp(_SnowDusk.rgb, float3(1,1,1), saturate(1 + 5 * _SunElevation));
                        }
                    }
                }

                // THE LEDGE CALM (owner 11 27): the shelf, talus and ledge rock at a cliff's foot lose some of
                // their colour and spread, so the face over them reads as the wall and they as the floor. A
                // function of the texel's colour alone, so it keeps the texel grid. Strength 0 = as before.
                // It runs after the road floor, which follows the macro directly; a road texel over ledge rock is
                // calmed with it.
                [branch] if (_ShoreLedgeCalm.x > 0.0)
                    col = TerrainLedgeCalm(col, w[5] + w[11] + w[12], _ShoreLedgeCalm);

                col = SL_Over(col, shoreAddresses, strandPixel);

                // The wet band: ground just above the live waterline darkens — the tide line
                // breathes with the SAME _WaterLevel the sea clips by. (Live water/wet effects are
                // deliberately NOT in the kit's albedo — README §1.)
                col = TSA_Wet(col, e, _WaterLevel);
                [branch] if (_GroundRain.x > 0.0 && e > _WaterLevel + _WetBandMetres)
                    col = RainPuddles(col, wpx, saturate(w[7] + w[19] + w[20]) * (1.0 - saturate(4.0 * _FoliageSnow)));

                // The last film on sand catches light in short steps. Convert the
                // local rise to metres per art pixel so the lip never spreads across
                // a flat shelf. Use the centre of the world texel at every zoom.
                float2 dx = ddx(wp), dy = ddy(wp);
                float2 slope = (dx * ddx(e) + dy * ddy(e)) / max(dot(dx, dx), 1e-9);
                float rise = length(slope) / ppm;
                float above = e - _WaterLevel + dot(wpx + 0.5 / ppm - wp, slope);
                float sand = saturate(w[2] + w[10]);
                [branch] if (sand > 0 && above >= -rise * _SandBackwash && above < _WetBandMetres)
                {
                    float film = TSA_VNoise(wpx / max(_SandPatch, 1e-3), 9.0);
                    float damp = saturate(1.0 - above / max(_WetBandMetres, 1e-3));
                    float tones = max(_SandTones, 1.0);
                    float pools = floor(saturate(damp + (film - 0.5) * damp) * tones) / tones;
                    col *= lerp(1.0.xxx, _SandFilm.rgb, pools * sand * _SandFilm.a);
                    // Only the exposed fragments catch light as the swash drains.
                    // Vary reach and coverage together to avoid a second outline.
                    float glint = TSA_VNoise(wpx / max(_SandGlintScale, 1e-3), 13.0);
                    if (above < rise * _SandLipPixels * glint && max(glint, film) < _SandGloss.a)
                        col += col * _SandGloss.rgb * sand;
                }

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
