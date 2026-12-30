// HiddenHarboursTidalFace.shader — a DRAWN VERTICAL FACE THAT THE SEA COVERS AND UNCOVERS.
//
// THE DEFECT (owner playtest 2026-09-06, Nine Mile Creek north wall, 06:11): "boats arent touching
// but not sitting in water". #751 pulled the berth line off the timber and #753 taught a hull's
// picture to ride the tide — and the fleet still read as models set on a shelf. Measured on the
// owner's own scene and the committed sheet: the quay face is a static sprite whose ink runs 2.625
// units BELOW its pivot, so the wall's picture covers the sea from world y 82.00 up to its lip at
// 87.00 — five units of solid timber standing over the water, AT EVERY STATE OF THE TIDE. The five
// wall hulls lie at y 84.00-84.50. So the sea's drawn edge was 2.0-2.5 units below every hull at
// mean water and 3.7-4.2 below her at spring high, and what she was drawn against was wall.
//
// THE FIX IS ONE LINE: the face does not draw where the sea is over it. What shows through is the
// sea that is already drawn there and was being hidden — the water quad covers the whole basin and
// sorts below this (SortingBands.Sea = -5 against the face's -3), so this shader ADDS no water. It
// stops covering it up. The wall's exposed height then falls straight out of the arithmetic: 0.61
// units at spring high (this wharf's authored 0.80 m of freeboard) and 3.98 at spring low (its 5.2 m
// of bared face), and the growth bands the pack re-baked at #478 — barnacle 1.76-3.52 m, rockweed
// 0.26-1.76 m above chart datum — are covered and uncovered by the water they were painted for.
//
// ⭐ IT DOES NOT GET ITS OWN SEA. The level arrives on _HHSeaLevelWorld, the ONE global WaterSurface
// publishes for "every surface that meets the sea without being it" — the same one the cliff faces
// ride (CliffWaterlineMath's opening rule, and the reason it is written down there). A second read
// of the tide here is exactly how a cliff, a quay and a hull start disagreeing about where the water
// is by a few centimetres per metre of range.
//
// ⭐ AND THE ARITHMETIC IS Core TidalRide's, PUSHED IN RATHER THAN SPELLED HERE. _HHFaceTide carries
// (lip world y, lip elevation, screen units per metre of height, on) and the waterline row is
//     lipWorldY + (seaLevel - lipElevation) * heightScale
// which IS TidalRide.ScreenRise(seaLevel, lipElevation) added to the one line the placement
// guarantees. The scale is PUSHED, not written here as 0.766, so IsoGround.HeightScale stays the
// single definition and no shader constant can drift from the camera (rule 6).
//
// ⚠️ THE TIDE, NOT THE SURGE. The cliff face adds the shared wave field's surge to its own waterline;
// this one does not, and Nine Mile Creek is the reason it is defensible — a creek behind a
// breakwater, where the drawn crests inside the basin are centimetres. Adding it later is one more
// term on the same line and the same published freqScale/exaggeration in _HHSeaLevelWorld.yz; adding
// it by transcribing the train loop a second time is what CliffWaterlineMath forbids.
//
// ⭐ STILL WATER (ADR 0046). Where a pond or a brook's fresh reach stands ABOVE the tide, the water over
// the face is max(tide, still) at the pixel, read from the same still map the water shader and the
// on-foot sim read (Include/StillWater.hlsl). TidalFaceWaterline's C# stays on the tide — it configures
// the lip and never samples a level per pixel. With no still map the read is -1e30 and nothing changes.
//
// ⚠️ EVERYTHING ELSE IS URP'S OWN Sprite-Unlit-Default, structurally verbatim — the same Core2D /
// 2DCommon includes, the same UnityFlipSprite and SetUpSpriteInstanceProperties, the same
// `input.color * _Color * unity_SpriteColor`, the same blend, the same legacy fallback properties.
// That is deliberate and load-bearing, exactly as it is in HiddenHarboursDeckOccludedSprite: this
// material replaces the one the quay already draws through, so any difference in tint, flip,
// instancing or premultiplication would show up as the wall changing colour. Re-derive from URP's
// shader, never from memory, if this ever needs to move. (The project's sprites are unlit and night
// is a full-screen multiply overlay — ADR 0016, SceneLight's opening note — so an unlit clone is the
// like-for-like swap here and not a downgrade.)
//
// _HHFaceTide.w == 0 is a PIXEL-IDENTICAL passthrough: no publisher, no clip, and the face draws
// exactly the picture it draws today. So is _HHSeaLevelWorld.w == 0, the "there is no sea here"
// state WaterSurface publishes on disable — a wall must not stay cut by a sea that has stopped.
//
// Visual only: drives no sim, saves nothing (rule 5). SHADER CAUTIONS honoured (this project has
// lost hours to magenta shaders): no operator characters in Property display strings; no loops and
// no [unroll] over a runtime bound; globals declared OUTSIDE the per-material CBUFFER and the
// per-renderer values outside it too; force-compiled headless by TidalFaceShaderCompileGuardTests.
Shader "HiddenHarbours/TidalFace"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Written per renderer by TidalFaceWaterline. See the header for the packing; w is 0 until a
        // publisher has configured this face, and at 0 nothing is clipped.
        [HideInInspector] _HHFaceLine ("Oblique lip origin slope and shear", Vector) = (0,0,0,0)
        [HideInInspector] _HHFaceTide ("Face lip y and elevation and height scale and on", Vector) = (0,0,0,0)
        [HideInInspector] _HHFaceHeight ("Retained rig height", 2D) = "black" {}
        [HideInInspector] _HHFaceHeightDecode ("Rig height minimum range datum and on", Vector) = (0,0,0,0)
        // Written per renderer by TidalFaceWaterline: x = the face's MATERIAL (0 none, 1 timber crib,
        // 2 concrete quay, 3 rock breakwater), w = 1 when dressed. 0 draws the shipped picture.
        [HideInInspector] _HHFaceDress ("Face dressing kind and on", Vector) = (0,0,0,0)

        // THE DRESSING (owner 2026-11-25, the wharf face "very dark and plain"). Only a face whose
        // _HHFaceDress.w is 1 reads any of these; every other face on this material draws as before.
        // Heights are metres; elevations are metres above the game's datum, the frame the sea level is in.
        _DressPixelsPerUnit ("Dress art pixels per unit", Float) = 32
        _DressGain ("Dress face light gain", Float) = 1.9
        _DressRockGain ("Dress rock light gain", Float) = 1.0
        _DressTintAmount ("Dress tint amount", Range(0,1)) = 0.45
        _DressTimberTint ("Dress timber tint", Color) = (0.42, 0.36, 0.29, 1)
        _DressConcreteTint ("Dress concrete tint", Color) = (0.47, 0.47, 0.45, 1)
        _DressRockTint ("Dress rock tint", Color) = (0.44, 0.42, 0.39, 1)
        _DressCourse ("Dress timber course height and log length metres and shade and grain", Vector) = (0.32, 3.4, 0.22, 0.10)
        _DressPour ("Dress concrete pour lift and panel width metres and line shade and mottle", Vector) = (0.6, 2.1, 0.16, 0.07)
        _DressUnderLip ("Dress under cap shade depth metres and darkness and face top screen metres above the lip", Vector) = (0.4, 0.6, 2.9, 0)
        _DressBarnacle ("Dress barnacle band low high elevation and density", Vector) = (1.0, 1.6, 0.10, 0)
        _DressBarnacleColor ("Dress barnacle color", Color) = (0.66, 0.64, 0.58, 1)
        _DressWeed ("Dress weed band low high elevation and cover and strand metres", Vector) = (-2.6, 0.25, 0.65, 0.6)
        _DressWeedColor ("Dress weed color", Color) = (0.27, 0.25, 0.11, 1)
        _DressWet ("Dress wet band metres and darkness and glint pixels", Vector) = (0.5, 0.62, 1, 0)
        _DressGlintColor ("Dress waterline glint color", Color) = (0.62, 0.68, 0.70, 1)
        _DressScuff ("Dress fender scuff top and bottom metres below the face top and density", Vector) = (0.8, 3.6, 0.18, 0)
        _DressScuffColor ("Dress scuff color", Color) = (0.58, 0.52, 0.44, 1)
        _DressRock ("Dress rock waterline relief metres and noise metres and luma mid and stone lie metres", Vector) = (0.9, 0.3, 0.32, 1.2)
        _DressFoamColor ("Dress rock foam color", Color) = (0.92, 0.97, 1, 1)
        _DressFoam ("Dress rock foam pixels and strength", Vector) = (2, 0.7, 0, 0)

        // Legacy properties, kept exactly as URP's own sprite shader keeps them, so a material using
        // this can gracefully fall back to the legacy sprite shader.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma target 3.5
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                // The fragment's WORLD XY. Y is the axis the whole rule is stated on: this camera
                // draws the ground unforeshortened in y (a flat quad's world y IS its screen y), so a
                // world-y threshold is a screen row. X joins it only so the still water (ADR 0046) is
                // read at this pixel — the same place the water shader beneath reads it. TEXCOORD4
                // because COMMON_2D_OUTPUTS itself takes 2 and 3 under DEBUG_DISPLAY.
                float2 faceWorldXY : TEXCOORD4;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            // THE DRAWN WATERLINE, published by WaterSurface for everything that meets the sea without
            // being it: x = the eased sea level in metres above the game's datum, w = 1 once published.
            // All-zero is the unset state and means there is no sea here.
            float4 _HHFaceTide;
            float4 _HHFaceLine;
            float4 _HHSeaLevelWorld;
            Texture2D<float4> _HHHullScreenTex;
            float _HHHullDepthLive;
            float4 _HHBerthRows[256];

            // Follow the actual column of the posed hull up from the face. The
            // camera has already depth-tested her against the displaced surface.
            // Keep the lip and anything in front of her. Never move the sea.
            bool BehindHull(float2 pixel, float worldY, float metresPerRow)
            {
                if (_HHHullDepthLive < 0.5 || worldY > _HHFaceTide.x) return false;
                // Afloat, the anchor moves up by the same screen rise as the water.
                // Compare it to the lip in plan space even on a spring high.
                float ride = _HHSeaLevelWorld.x * _HHFaceTide.z;
                float rise = _HHFaceTide.x - worldY + max(0, ride);
                // Bounded probes across the remaining height of the face, including
                // both ends. The sign of ddy follows this target's screen convention.
                const int samples = 16;
                [loop] for (int j = 0; j <= samples; ++j)
                {
                    int2 p = int2(pixel.x, pixel.y + rise * j / (samples * metresPerRow));
                    if (p.y < 0 || p.y >= _ScreenParams.y) break;
                    uint id = (uint)round(_HHHullScreenTex.Load(int3(p,0)).a * 255);
                    if (id == 0) continue;
                    float4 row = _HHBerthRows[id];
                    if (row.w > 0 && row.x - ride < _HHFaceTide.x) return true;
                }
                return false;
            }

            // THE STILL WATER above the tide (ADR 0046), the water shader's own read: ponds and a
            // brook's fresh reach stand ABOVE the sea, and a face standing in one is wet to the pond's
            // level, not the tide's. Globals outside the CBUFFER; unset answers -1e30, so the face
            // draws exactly today's picture in every region without a still map.
            #include "Assets/_Project/Art/Shaders/Include/StillWater.hlsl"

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _DressPixelsPerUnit, _DressGain, _DressRockGain, _DressTintAmount;
                half4 _DressTimberTint, _DressConcreteTint, _DressRockTint;
                float4 _DressCourse, _DressPour, _DressUnderLip, _DressBarnacle, _DressWeed, _DressWet;
                float4 _DressScuff, _DressRock, _DressFoam;
                half4 _DressBarnacleColor, _DressWeedColor, _DressGlintColor, _DressScuffColor, _DressFoamColor;
            CBUFFER_END

            // Per RENDERER (MaterialPropertyBlock), deliberately outside UnityPerMaterial: one wharf
            // draws six runs of face off one material and each run stands on its own lip, so folding
            // this into the batched block would cut every wall at one wall's waterline.
            TEXTURE2D(_HHFaceHeight);
            SAMPLER(sampler_HHFaceHeight);
            float4 _HHFaceHeightDecode;
            float4 _HHFaceDress;
            float4 _SnowPlankRows, _SnowMiddle, _SnowSurfaces;
            float _FoliageSnow;

            #include "Assets/_Project/Art/Shaders/Include/TidalFaceDress.hlsl"

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                // Uncompress the diagonal run in plan, keeping vertical boards vertical.
                float dx = TransformObjectToWorld(input.positionOS).x - _HHFaceLine.x;
                input.positionOS.y += dx * _HHFaceLine.z;
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                o.faceWorldXY = TransformObjectToWorld(input.positionOS).xy;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                // THE WATERLINE, and the only lines that are not URP's. Guarded on BOTH flags: an
                // unconfigured face and a scene with no published sea must each draw the shipped
                // picture rather than a wall cut at zero.
                // THE DRESSING's two halves read the same waterline; a face that is not dressed (w 0)
                // takes neither and draws exactly the shipped cut below.
                bool dressed = _HHFaceDress.w > 0.5 && _HHFaceTide.w > 0.5 && _HHSeaLevelWorld.w > 0.5 &&
                               _HHFaceHeightDecode.w < 0.5;
                // The uv step per screen pixel, taken here in uniform flow: the dressing's rock relief
                // samples its neighbours inside branches, where a gradient instruction may not run.
                float2 uvStep = fwidth(input.uv);
                float metresPerRow = ddy(input.faceWorldXY.y);
                float waterlineWorldY = -1e30;
                // The water over this pixel is max(tide, still) — the level the water shader
                // draws beneath it (ADR 0046). No still water: -1e30, and sea IS the tide.
                float sea = max(_HHSeaLevelWorld.x, StillLevelAt(input.faceWorldXY));
                if (_HHFaceTide.w > 0.5 && _HHSeaLevelWorld.w > 0.5)
                {
                    if (_HHFaceHeightDecode.w > 0.5)
                    {
                        float height = _HHFaceHeightDecode.x +
                            SAMPLE_TEXTURE2D(_HHFaceHeight, sampler_HHFaceHeight, input.uv).r * _HHFaceHeightDecode.y -
                            _HHFaceHeightDecode.z;
                        if (height < sea) discard;
                    }
                    else
                    {
                        waterlineWorldY =
                            _HHFaceTide.x + (sea - _HHFaceTide.y) * _HHFaceTide.z;
                        // A dressed ROCK face cuts on its own silhouette (TidalFaceDress.hlsl), not this row.
                        waterlineWorldY += (input.faceWorldXY.x - _HHFaceLine.x) * _HHFaceLine.y;
                        if (!(dressed && _HHFaceDress.x > 2.5) && input.faceWorldXY.y < waterlineWorldY) discard;
                    }
                    if ((_HHFaceHeightDecode.w > 0.5 || (dressed && _HHFaceDress.x < 2.5)) &&
                        BehindHull(input.positionCS.xy, input.faceWorldXY.y, metresPerRow)) discard;
                }

                half4 drawn = CommonUnlitFragment(input, input.color);
                if (dressed)
                    drawn.rgb = HHDressFace(drawn.rgb, input.uv, uvStep, input.faceWorldXY, sea, waterlineWorldY,
                                            _HHFaceTide.x, _HHFaceTide.y, _HHFaceTide.z, _HHFaceDress.x);
                if (_FoliageSnow > 0 && _SnowPlankRows.w > 0)
                {
                    float row = floor((1 - input.uv.y) * _SnowPlankRows.z);
                    float along = (row - _SnowPlankRows.x) / (_SnowPlankRows.y - _SnowPlankRows.x);
                    // Leave the centre walk worn through. Carry the plank joints through the cap.
                    float board = floor(input.faceWorldXY.x * 4);
                    float edge = frac(board * 0.618) * 0.045;
                    if (along >= 0 && along <= 1 && abs(along - 0.5) > 0.5 - (0.5 * (1 - _SnowSurfaces.z) + edge) * _FoliageSnow)
                        drawn.rgb = lerp(drawn.rgb, _SnowMiddle.rgb, _SnowSurfaces.y);
                }
                return drawn;
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
