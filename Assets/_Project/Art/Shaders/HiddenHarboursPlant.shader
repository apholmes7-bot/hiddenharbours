Shader "HiddenHarbours/Plant"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Albedo", 2D) = "white" {}
        [NoScaleOffset] _NormalTex ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _LightTex ("Sky (r) height (g)", 2D) = "white" {}
        [NoScaleOffset] _DetailTex ("Part (r)", 2D) = "black" {}
        _Sway ("Wind bend metres", Float) = 0.16
        _SkyAmount ("Sky amount", Float) = 0.8
        _SunAmount ("Sun amount", Float) = 1.1
        _Bounce ("Ground bounce", Float) = 0.12
        // The weed under the water (the HHUnderWater pass below). PlantField writes all six per chunk from
        // PlantFieldDefinition and PlantSpeciesDef; these defaults only show on a bare material.
        _UnderWaterSway ("Under water sway metres", Float) = 0.12
        _UnderWaterSwayPeriod ("Under water sway period seconds", Float) = 7
        _UnderWaterSwayWavelength ("Under water sway wavelength metres", Float) = 9
        _UnderWaterTint ("Under water tint", Color) = (0.4, 0.38, 0.16, 1)
        _UnderWaterTintAmount ("Under water tint amount", Range(0, 1)) = 0
        _UnderWaterShade ("Under water shade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // On only for the few chunks somebody is in or has just left (PlantField.Near.cs); all others draw
            // without a word of PlantGive.hlsl. With nobody by, both draw the same picture.
            #pragma multi_compile_local _ _PLANT_GIVE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_Project/Art/Shaders/Include/SpriteLightResponse.hlsl"
            #include "Assets/_Project/Art/Shaders/Include/PlantWind.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_NormalTex); TEXTURE2D(_LightTex); TEXTURE2D(_DetailTex);
            CBUFFER_START(UnityPerMaterial)
            float _Sway, _SkyAmount, _SunAmount, _Bounce;
            float _UnderWaterSway, _UnderWaterSwayPeriod, _UnderWaterSwayWavelength, _UnderWaterTintAmount, _UnderWaterShade;
            float4 _UnderWaterTint;
            CBUFFER_END
            float4 _WindWorld, _SunDir;
            #include "Assets/_Project/Art/Shaders/Include/GaleBend.hlsl"
            float4 _SnowGround;
            float4 _SnowEdgeGrade;
            float _FoliageSnow, _ShadowStrength, _SunElevation;
            #if defined(_PLANT_GIVE)
            #include "Assets/_Project/Art/Shaders/Include/PlantGive.hlsl"
            // The player's own shape behind a bush, as the trees read it (SpriteLitDecor.hlsl SilhouetteThrough).
            // Growth taller than this hides him, metres.
            #define HIDES_HIM 1.4
            Texture2D<float4> _HHSilhouetteMaskTex;
            float4 _HHSilhouetteParams;
            float4 _MainTex_TexelSize;
            #endif
            // The light each of this sheet's four leaf and flower parts lets through (PlantSheetPage.Through), per chunk.
            float4 _PlantThrough;
            // The clump law's tone steps (PlantClumpDef.ToneSteps), set per chunk by PlantField. Entry 0 is unused.
            #define TONES_N 8
            float4 _PlantTone[TONES_N];
            struct Input { float3 vertex : POSITION; float4 uv : TEXCOORD0; float4 root : TEXCOORD1; };
            struct Output
            {
                float4 vertex : SV_POSITION; float height : TEXCOORD3; float2 uv : TEXCOORD0;
                nointerpolation half3 tone : TEXCOORD1;
                #if defined(_PLANT_GIVE)
                float2 give : TEXCOORD2;                    // how far it gives here, art pixels
                float2 rest : TEXCOORD4;                    // where this point stands when nobody is by
                nointerpolation float3 stands : TEXCOORD5;  // height in metres; GIVE_LIES, GIVE_STANDS or 0; root y
                #endif
            };
            Output Vert(Input v)
            {
                Output o;
                o.height = TransformObjectToWorld(v.vertex).y - v.root.y;
                float3 wp = TransformObjectToWorld(v.vertex);
                // root.z is height above this cell's pivot, supplied by the mesh, independent of atlas UV.
                float bend = v.root.z * v.root.z;
                // root.w carries a family flag in its unit and the tone step in twos above it.
                // Step 0 is "as drawn": the tint is exactly 1 and the table is never read.
                float toneStep = floor(v.root.w * 0.5);
                #if defined(_PLANT_GIVE)
                // uv.z carries the plant's height in metres, and how it stands to a mover in tens above it.
                o.stands.y = floor(v.uv.z * 0.1); o.stands.x = v.uv.z - o.stands.y * 10; o.stands.z = v.root.y;
                o.rest = wp.xy;
                #endif
                float2 offset = PlantWindOffset(v.root.xy, _SwaySeconds, _WindWorld.xy, _Sway);
                wp.xy += GaleBend(v.root.xy, dot(v.root.xy, float2(12.9, 7.8)), _WindWorld, _GaleBend.xy)
                       * (min(bend * 2.0, 1.5) * (1 - saturate(_FoliageSnow) * 0.8));
                wp.xy += offset * bend * (1 - saturate(_FoliageSnow) * 0.8);
                #if defined(_PLANT_GIVE)
                float2 give = PlantGive(o.rest, v.root.xy, v.root.z * _GivePress.w, o.stands.x) * (1 - saturate(_FoliageSnow) * 0.8);
                wp.xy += give; o.give = give * 32;
                #endif
                o.tone = toneStep < 0.5 ? half3(1, 1, 1) : _PlantTone[(int)min(toneStep, TONES_N - 1)].rgb;
                o.vertex = TransformWorldToHClip(wp); o.uv = v.uv.xy;
                #if defined(_PLANT_GIVE)
                // Drawn in another part: fold the plant to nothing.
                if (!PlantDrawnHere(v.root.xy, o.stands.y)) o.vertex = float4(0, 0, 0, 1);
                #endif
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float2 uv = i.uv;
                #if defined(_PLANT_GIVE)
                // The plant's own art pixel at this place on the screen, and how far that whole pixel has moved:
                // it gives in whole art pixels, so nothing smears.
                float2 size = _MainTex_TexelSize.zw;
                float2 here = i.uv * size + i.give;
                float2 mid = floor(here) + 0.5 - here;
                float2 dx = float2(ddx(here.x), ddx(here.y)), dy = float2(ddy(here.x), ddy(here.y));
                float2 gx = ddx(i.give), gy = ddy(i.give);
                float2 rest = i.rest;
                if (dot(i.give, i.give) > 1e-6)
                {
                    float det = dx.x * dy.y - dx.y * dy.x;
                    float2 give = i.give;
                    if (abs(det) > 1e-8)
                    {
                        float2 toMid = float2(mid.x * dy.y - mid.y * dy.x, mid.y * dx.x - mid.x * dx.y) / det;
                        give += gx * toMid.x + gy * toMid.y;
                    }
                    float2 texel = floor(here) + 0.5 - round(give);
                    rest += (texel - i.uv * size) / 32;
                    uv = texel / size;
                }
                #endif
                // Bury the bottom of low plants and their matching shadow together.
                if (_FoliageSnow > 0) clip(i.height - _SnowGround.w * _FoliageSnow);
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv); clip(albedo.a - 0.01);
                // The import moves height from the light map's b to g (PlantRig5Baker.Load), so Standalone keeps it as RG16.
                float2 light = SAMPLE_TEXTURE2D(_LightTex, sampler_MainTex, uv).rg;
                #if defined(_PLANT_GIVE)
                bool hides = i.stands.x > HIDES_HIM;
                if (_GivePart.x > 0.5)
                {
                    // light.g is this pixel's height in the plant, so the stalk under it is known: the ground it
                    // grows from says which side of the mover it stands.
                    int m = (int)_GivePart.y;
                    float2 ground = float2(rest.x, rest.y - light.g * i.stands.x * HEIGHT_UP);
                    int side = PlantSide(m, ground);
                    if (_GivePart.x > 1.5)
                    {
                        float2 up = rest + round(i.give) / 32 - _PlantMover[m].xy;
                        float ragged = frac(sin(floor(here.x) * 12.9898) * 43758.5453) * _PlantGiveLook.x;
                        if (side != 1 || abs(up.x) > _PlantMoverSplit[m].x + 0.2 ||
                            up.y > _PlantMoverSplit[m].z - ragged + PlantCoverRise(m, i.stands.z, i.stands.x)) discard;
                        hides = hides && up.y > _PlantMoverSplit[m].z;
                    }
                    else if (side == 2 && _PlantMoverBody[m].w > 0) discard; // under a machine there is nothing to see
                }
                #endif
                // One tone step for the whole plant: a discrete tint, never a gradient across it.
                albedo.rgb *= i.tone;
                float3 n = normalize(SAMPLE_TEXTURE2D(_NormalTex, sampler_MainTex, uv).rgb * 2 - 1);
                // The import moves part from the detail map's b to r (PlantRig5Baker.Load), so Standalone keeps it as R8.
                float part = SAMPLE_TEXTURE2D(_DetailTex, sampler_MainTex, uv).r;
                float sunUp;
                // Plant map depth runs opposite the shared sprite normal axis.
                float3 sun = SpriteLightSunDirection(float2(_SunDir.x, -_SunDir.y), _SunElevation, sunUp);
                float sunAmount = SpriteLightSunAmount(_SunDir.xy, sunUp, _ShadowStrength);
                float up = saturate(dot(n, float3(0, 0.76604444, 0.64278761)));
                float nl = dot(n, sun);
                float skyTerm = _SkyAmount * (0.3 + 0.7 * light.r) * (0.45 + 0.55 * up);
                float direct = _SunAmount * sunAmount * pow(max(0, nl), 1.25);
                float through = part < 0.4 ? 0 : _PlantThrough[(int)round((part - 0.5) * 6)];
                through *= sunAmount * pow(max(0, -nl), 0.7) * 0.24;
                float level = skyTerm + direct + through + _Bounce * (0.5 - 0.5 * up);
                // Four-map approximation: the voxel sun transmission and palette ramps stay in the rig.
                albedo.rgb *= clamp(level, 0.2, 1.6);
                if (_FoliageSnow > 0)
                {
                    float stem = dot(albedo.rgb, float3(.28,.57,.15));
                    albedo.rgb = lerp(albedo.rgb, stem * float3(1.1,.94,.76), saturate(_FoliageSnow * 3));
                }
                float snow = step(1.02 - saturate(_FoliageSnow) * 0.95, up) * step(0.2, light.r) * step(0.4, part);
                albedo.rgb = lerp(albedo.rgb, half3(0.81, 0.87, 0.89) * (1.0 + _SnowEdgeGrade.rgb), snow * saturate(_FoliageSnow));
                #if defined(_PLANT_GIVE)
                // Behind a bush, the player reads as behind a tree. The strength is the gate.
                if (_HHSilhouetteParams.a > 1e-4 && hides)
                    albedo.rgb = lerp(albedo.rgb, _HHSilhouetteParams.rgb,
                        saturate(_HHSilhouetteMaskTex.Load(int3(int2(i.vertex.xy), 0)).r * _HHSilhouetteParams.a));
                #endif
                // The scene overlay applies the day and night grade after this pass.
                return albedo;
            }
            ENDHLSL
        }
        // ---- THE WEED UNDER THE WATER (the sea's HHUnderWater list) -----------------------------------
        // Drawn only for a chunk carrying UnderWaterRegistry.RenderingLayer (PlantField.JoinsUnderWater: a
        // tidal species under the sea plane, both switches on), into the target the sea lays over its floor
        // (IsoFacetHullFeature). ALBEDO ONLY, premultiplied, as HiddenHarboursLitSprite's pass draws a placed
        // shore plant: the sea's column darkens and blues it with depth, bends it with the floor, adds the
        // caustics and grades it, the one law the floor beside it takes, so nothing of that is copied here.
        // No walker push and no wind bend: under the surface the weed rocks with the swell's surge instead.
        // The rows are the pass above's, in the same order, so both passes share one UnityPerMaterial.
        Pass
        {
            Name "HHPlantUnderWater"
            Tags { "LightMode"="HHUnderWater" }
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex UnderWaterVert
            #pragma fragment UnderWaterFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_Project/Art/Shaders/Include/GaleBend.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float _Sway, _SkyAmount, _SunAmount, _Bounce;
            float _UnderWaterSway, _UnderWaterSwayPeriod, _UnderWaterSwayWavelength, _UnderWaterTintAmount, _UnderWaterShade;
            float4 _UnderWaterTint;
            CBUFFER_END
            float4 _WindWorld;
            #define TONES_N 8
            float4 _PlantTone[TONES_N];
            // The HLSL twin of PlantField.UnderWaterSurge: along the wind (east when it is calm), a sine of
            // the swell's period travelling one wavelength across the bed. 0.1 is
            // PlantFieldDefinition.MinUnderWaterSwaySpan.
            float2 PlantUnderWaterSurge(float2 root, float time, float2 windWorld, float sway, float period, float wavelength)
            {
                float2 dir = dot(windWorld, windWorld) > 1e-8 ? normalize(windWorld) : float2(1.0, 0.0);
                float phase = 6.28318530718 * (time / max(period, 0.1) - dot(root, dir) / max(wavelength, 0.1));
                return dir * (sway * sin(phase));
            }
            // The HLSL twin of PlantField.UnderWaterTint: the species' hue at the pixel's own brightness, then its
            // shade (1 as bright as the sheet, less toward a dark silhouette over the lighter floor).
            float3 PlantUnderWaterTint(float3 albedo, float3 tint, float amount, float shade)
            {
                const float3 lumaWeights = float3(0.299, 0.587, 0.114);
                float luma = dot(albedo, lumaWeights);
                float3 hue = tint * (luma / max(dot(tint, lumaWeights), 1e-3));
                return lerp(albedo, saturate(hue), saturate(amount)) * saturate(shade);
            }
            struct Input { float3 vertex : POSITION; float2 uv : TEXCOORD0; float4 root : TEXCOORD1; };
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation half3 tone : TEXCOORD1; };
            Output UnderWaterVert(Input v)
            {
                Output o;
                float3 wp = TransformObjectToWorld(v.vertex);
                // The pass above's bend: 0 at the holdfast, the full sway at the frond tips.
                float bend = v.root.z * v.root.z;
                float toneStep = floor(v.root.w * 0.5);
                wp.xy += PlantUnderWaterSurge(v.root.xy, _SwaySeconds, _WindWorld.xy, _UnderWaterSway,
                                              _UnderWaterSwayPeriod, _UnderWaterSwayWavelength) * bend;
                o.tone = toneStep < 0.5 ? half3(1, 1, 1) : _PlantTone[(int)min(toneStep, TONES_N - 1)].rgb;
                o.vertex = TransformWorldToHClip(wp); o.uv = v.uv; return o;
            }
            half4 UnderWaterFrag(Output i) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(albedo.a - 0.01);
                albedo.rgb *= i.tone;
                albedo.rgb = PlantUnderWaterTint(albedo.rgb, _UnderWaterTint.rgb, _UnderWaterTintAmount, _UnderWaterShade);
                // Premultiplied: overlapping fronds composite in ONE target, as the sea's read expects.
                return half4(albedo.rgb * albedo.a, albedo.a);
            }
            ENDHLSL
        }
    }
}
