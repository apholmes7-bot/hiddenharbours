// HiddenHarboursLitSprite.shader — the SHARED lit sprite. Any rig family that bakes a light channel gets
// lit by attaching this material and binding its sheets; nothing here is specific to a plant, a shrub or a
// rock.
//
// A custom URP 2D UNLIT sprite shader (text HLSL, builds headless — no Shader Graph). It is deliberately
// the SMALLEST possible consumer of Include/SpriteLitDecor.hlsl: sample the albedo, add the shared
// response, done. There is no wind here (the tree and the grass own their own motion), no tide, no
// season — a consumer that needs those keeps its own shader and includes the same header, exactly as
// HiddenHarboursTreeWind does.
//
// ⚠️ WHY THIS EXISTS RATHER THAN A TREE-SHADER VARIANT. The tree shader's vertex stage requires a
// TESSELLATED (Mesh Type Tight) sprite to bend correctly, and it carries a reflection pass. The shoreline
// plants and shrubs need neither, and inheriting a bend they cannot satisfy is how a "reuse" becomes a
// silent visual bug. Sharing the LIGHTING and not the geometry is the seam that actually holds.
//
// ⚠️ WHAT A CONSUMER MUST BIND. A light sheet is required; the normal sheet and the rim gate are
// optional and their absence is a supported path, not a degraded one — see SpriteLitDecor.hlsl's header,
// which is where the per-rig channel contracts are written down. Binding is per RENDERER through
// HiddenHarbours.Art.SpriteLightBinder, never per material: every species is its own sheet.
//
// ⚠️ IT SHIPS WITH THE RESPONSE ON (_LightResponse 1), and that is the opposite of Tree.mat's call for a
// deliberate reason. Tree.mat ships at 0 because a forest was placed and approved under the FLAT look and
// turning the response on would change art the owner had already signed off. The plants and shrubs have
// never been lit at all — an unlit default here would ship the exact dead channel this work exists to
// fix. Both are one slider, both are the owner's to move.
//
// ⚠️ A SECOND PASS, HHUnderWater (W4-4c). It draws the sprite's albedo alone, unlit and premultiplied, into
// the target the sea reads its props from (IsoFacetHullFeature's under-water list). Only a renderer carrying
// UnderWaterRegistry.RenderingLayer is drawn by it (a shore plant wholly under the live water, with
// GameConfig.ShallowsSubmergedProps on), and the sea lights what it draws: the column's absorption, the
// caustics and the grade, the one law the floor beside it takes. No other renderer ever runs it.
//
// SHADER CAUTIONS honoured: NO operator characters in any [Header(...)] label or Property string
// (ShaderLab parse error -> magenta); helpers declared BEFORE use; NO loops (so no [unroll] over a runtime
// bound); globals OUTSIDE the per-material CBUFFER, tunables INSIDE it; point-sampled, PPU 32. Visual
// only: drives no sim, saves nothing (rule 5), and every number is a material property (rule 6). The
// shipped variants are force-compiled headless by
// Assets/Tests/EditMode/Art/LitSpriteShaderCompileGuardTests.cs.
Shader "HiddenHarbours/LitSprite"
{
    Properties
    {
        [Header(Sprite)]
        [NoScaleOffset] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        // Sprites are cut out, not blended, so a plant reads crisp at PPU 32.
        _AlphaClip ("Alpha clip", Range(0, 1)) = 0.01

        [Header(Light response master (0 is off and the sprite draws flat))]
        [HideInInspector] _PlantKind ("Seasonal plant channels", Float) = 0
        _LightResponse ("Light response", Range(0, 2)) = 1

        [Header(Baked channels (bound per renderer by SpriteLightBinder))]
        // R key light, G back rim, B depth, A coverage. OURS, not the reference technique's order.
        [NoScaleOffset] _LightMask ("Light sheet", 2D) = "black" {}
        // OPTIONAL. Only the tree rig bakes one; the plants and shrubs resolve their normals at bake and
        // ship the light channel alone. Unbound reads as no normal, which every term already handles.
        [NoScaleOffset] _LightNormal ("Light normal sheet (optional)", 2D) = "black" {}
        // OPTIONAL. The state sheet whose one channel says "this pixel may not rim" (255 where forbidden).
        // Which sheet and which channel is the RIG's decision, published by the binder as the selector
        // below — plants use their tide sheet's blue, shrubs their calendar sheet's red.
        [NoScaleOffset] _LightRimGate ("Rim gate sheet (optional)", 2D) = "black" {}
        [HideInInspector] _LightRimGateChannel ("Rim gate channel selector", Vector) = (0, 0, 0, 0)
        // 1 only when a renderer has bound the light sheet. The fallback texture is opaque black, which
        // would read as "coverage everywhere" — a flag is honest where sniffing is not.
        _LightChannels ("Baked channels bound", Range(0, 1)) = 0
        // PUBLISHED, not tuned. xy is where this sprite stands in world space and w is 1 once a renderer
        // has said so. A SpriteRenderer's unity_ObjectToWorld is IDENTITY, so the shader cannot work it
        // out and every sprite would light from the world origin.
        [HideInInspector] _SpriteRootWS ("Sprite root world xy (published per renderer)", Vector) = (0, 0, 0, 0)

        [Header(Response shape)]
        // 0 = brighten where the rig's fixed key already put light. 1 = recompute the catch for the LIVE
        // light. Families with no normal sheet are pinned at the baked catch whatever this says, because
        // there is no surface to recompute against — see SpriteLightKey.
        _KeyRelight ("Key relight (0 baked .. 1 live)", Range(0, 1)) = 0.75
        _RimSteerAmount ("Rim steer toward the light", Range(0, 1)) = 0.8
        // How softly a light crosses from lighting the front to rimming the back. The shipped sun stays in
        // the south all day, so this width is what buys the grazing dawn and dusk rim.
        _LightFrontBand ("Front to back changeover width", Range(0.02, 1)) = 0.6
        _LightDepthBias ("Depth bias (near masses catch more)", Range(0, 1)) = 0.45

        [Header(Sun and moon key (added PRE grade so it dims with the world))]
        _SunKeyColor ("Sun catch colour", Color) = (0.91, 0.69, 0.42, 1)
        _SunKeyStrength ("Sun key strength", Range(0, 2)) = 0.16
        _SunRimStrength ("Sun rim strength", Range(0, 2)) = 0.28

        [Header(Boat lamp (pre compensated so it survives the night grade))]
        _LampKeyStrength ("Lamp key strength", Range(0, 3)) = 0.18
        _LampRimStrength ("Lamp rim strength", Range(0, 3)) = 0.9
        // The lamp sits above the water and this decor stands on the bank: a small positive elevation
        // keeps the beam from reading as a light buried in the ground. Metres are not needed, only the sine.
        _LampElevation ("Lamp elevation (sine)", Range(0, 1)) = 0.12

        [Header(Emitter glow (a rig night glow from its own sheet))]
        // OPTIONAL. One byte per texel: the low five bits the glow level and the high three a source that
        // is RESERVED (see SpriteLightResponse.hlsl's EMITTER section). Only the village houses bake one.
        [NoScaleOffset] _SnowMask ("Snow threshold", 2D) = "black" {}
        [NoScaleOffset] _LightEmit ("Emitter sheet (optional)", 2D) = "black" {}
        // 1 only when a renderer has bound the emitter sheet. At 0 the glow is never computed, so a sprite
        // with no emitter sheet draws exactly as it did before the glow existed.
        _LightEmitChannels ("Emitter sheet bound", Range(0, 1)) = 0
        // The rig's own window light (houseIsoRig lightRig, ffc673). The strength lifts the top of the
        // bake's level to the rig's brightest warm step, measured against this colour.
        _EmitColor ("Glow colour", Color) = (1, 0.7765, 0.451, 1)
        _EmitStrength ("Glow strength", Range(0, 3)) = 1
        // The same shape of gate the boat lamp takes: off in daylight, fading in as the frame darkens.
        _EmitGateThreshold ("Glow gate threshold (frame darkness)", Range(0, 1)) = 0.35
        _EmitGateSoftness ("Glow gate softness", Range(0.01, 1)) = 0.3
        // With no day and night cycle running (EditMode, a bare art scene) the glow shows at this.
        _EmitGateNoCycle ("Glow with no cycle running", Range(0, 1)) = 0
        // How much of each light SOURCE (the emitter byte's high three bits) shows: sources 0..3 in Lo, 4..7 in
        // Hi. A building that keeps hours of its own (the tavern) writes them per renderer through Core's
        // EmitterSourceGains; every other house leaves them at 1 and glows by the dark alone, as before.
        [HideInInspector] _EmitSourceGainLo ("Glow per source 0-3", Vector) = (1, 1, 1, 1)
        [HideInInspector] _EmitSourceGainHi ("Glow per source 4-7", Vector) = (1, 1, 1, 1)
        // The dusk stagger: each source's own phase (written per renderer by SpriteLightBinding from where the
        // building stands), so a street's windows light one by one. Off (0) = the one shared ramp. A building
        // that keeps its own hours (EmitterSourceGains) marks itself and keeps the shared ramp.
        [HideInInspector] _EmitStaggerLo ("Dusk phase per source 0-3", Vector) = (0, 0, 0, 0)
        [HideInInspector] _EmitStaggerHi ("Dusk phase per source 4-7", Vector) = (0, 0, 0, 0)
        [HideInInspector] _EmitStaggerOn ("Dusk stagger on", Float) = 0
        [HideInInspector] _EmitOwnHours ("Keeps its own hours", Float) = 0
        // The stencil bit a BUILDING marks where it draws, so the lamp pools (a light on the GROUND) skip its
        // walls and roof. 0 = marks nothing, which is every material that does not set it: the default draws
        // exactly as before. The pool material reads the same bit (LampPool.mat).
        [HideInInspector] _PoolMaskStencil ("Pool mask stencil bit (0 = none)", Int) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            // A building marks its drawn pixels (the alpha clip keeps the empty cell out) so a ground pool
            // cannot paint its roof. WriteMask is the bit itself, so a material that leaves it 0 writes nothing.
            Stencil { Ref [_PoolMaskStencil] WriteMask [_PoolMaskStencil] Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragLean
            #pragma multi_compile_instancing
            // On only for a bush somebody is in or has just left (PlantField.SceneBushes.cs). Without it, and with
            // nobody by, the picture is the same to the pixel.
            #pragma multi_compile_local _ _PLANT_GIVE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_Project/Art/Shaders/Include/PlantYear.hlsl"
            #if defined(_PLANT_GIVE)
            #include "Assets/_Project/Art/Shaders/Include/PlantGive.hlsl"
            float4 _GiveBush;   // the bush's height, the furthest its picture may lean (metres), and how much more it leans than the field's plants
            #endif
            // The SHARED lit-decor consumer — the sheet declarations, the sun / day-night / boat-lamp
            // globals, the per-material rows and the assembled response. The same file the tree calls.
            #include "Assets/_Project/Art/Shaders/Include/SpriteLitDecor.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                // Where this sprite STANDS, for the lamp's distance and direction. Published per renderer
                // (see _SpriteRootWS); the fallback is the fragment's own world xy, which is off by the
                // sprite's drawn height but never off by the whole scene.
                float2 rootWS     : TEXCOORD1;
                #if defined(_PLANT_GIVE)
                float2 rest       : TEXCOORD2;                  // this place, from the root, metres
                nointerpolation float2 give : TEXCOORD3;        // how far the top leans
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            // The light sheets and every lighting global come from the shared include.

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float  _AlphaClip;
                // Every lighting row, from the SHARED include. Two passes here (HHUnderWater below), and
                // the SRP Batcher requires ONE UnityPerMaterial layout across a shader's passes: both take
                // the rows from the same macros, which also keeps this shader and the tree on
                // ONE property set as the family grows.
                float _PlantKind;
                SPRITE_LIT_DECOR_MATERIAL_ROWS
                // The emitter glow's rows. This shader opts in; the tree does not (see
                // SpriteLitDecor.hlsl's EMIT section), so its layout is untouched by them.
                SPRITE_LIT_DECOR_EMIT_ROWS
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                // ⚠️ A SpriteRenderer submits vertices ALREADY IN WORLD SPACE with an IDENTITY
                // object-to-world matrix. TransformObjectToWorld is therefore the identity here — correct,
                // and the same call the tree shader makes, but do not read a stand position out of it.
                float3 wp = TransformObjectToWorld(IN.positionOS);

                OUT.positionCS = TransformWorldToHClip(wp);
                OUT.color = IN.color * _Color;
                OUT.uv = IN.uv;
                OUT.rootWS = _SpriteRootWS.w > 0.5 ? _SpriteRootWS.xy : wp.xy;
                #if defined(_PLANT_GIVE)
                OUT.rest = wp.xy - OUT.rootWS;
                OUT.give = _SpriteRootWS.w > 0.5
                    ? _GiveBush.y * tanh(PlantGive(OUT.rootWS, OUT.rootWS, 1, _GiveBush.x) * (1 - saturate(_FoliageSnow) * 0.8) * _GiveBush.z / _GiveBush.y) : 0;
                #endif
                return OUT;
            }

            TEXTURE2D(_SnowMask);
            SAMPLER(sampler_SnowMask);
            // _FoliageSnow is declared in PlantYear.hlsl.
            float4 _SnowShade, _SnowMiddle, _SnowLight, _SnowDusk, _SnowSurfaces;

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 col = tex * IN.color;
                clip(col.a - _AlphaClip);

                [branch] if (_FoliageSnow > 0)
                {
                    // R8 baked by house-snow.cjs. Two relief bits, six cover bits.
                    uint mask = (uint)round(SAMPLE_TEXTURE2D(_SnowMask, sampler_SnowMask, IN.uv).r * 255);
                    float threshold = (mask & 63u) / 63.0;
                    // Zero threshold with a nonzero tag belongs to the yard
                    // kit. Bury blooms, brown off stems and the hedge underside.
                    if (mask == 128u && _FoliageSnow >= .25) discard;
                    if (mask == 64u || mask == 128u)
                    {
                        float value = dot(col.rgb, float3(.28,.57,.15));
                        col.rgb = lerp(col.rgb, value * float3(.86,.76,.65), saturate(4*_FoliageSnow));
                    }
                    if (threshold > 0 && threshold <= _FoliageSnow)
                    {
                        uint tone = mask >> 6;
                        float3 snow = tone == 0 ? _SnowLight.rgb : tone == 1 ? _SnowMiddle.rgb : _SnowShade.rgb;
                        snow *= lerp(_SnowDusk.rgb, float3(1,1,1), saturate(1 + 5 * _SunElevation));
                        col.rgb = lerp(col.rgb, snow * IN.color.rgb, _SnowSurfaces.x * lerp(.62,1,_FoliageSnow) * (tone == 3 ? 0.46 : 1.0));
                    }
                }

                // Skipped entirely unless a renderer bound the light sheet AND the master is up, so an
                // unbound sprite costs two scalar compares and nothing else.
                if (_LightResponse > 1e-4 && _LightChannels > 0.5)
                {
                    SPRITE_LIT_DECOR_PARAMS(litParams)
                    col.rgb += _LightResponse * SpriteLitDecorResponse(IN.uv, IN.rootWS, litParams);
                }

                // ---- the emitter glow (village return drop 14, L2) ----------------------------------
                // The rig's own night glow: a lit window, a porch lantern. Its own flag and its own
                // strength, outside the light master, because it is not a surface catching a light.
                // A UNIFORM branch on a flag that is 0 unless a renderer bound an emitter sheet, so
                // every sprite without one adds nothing and draws exactly as it did before.
                if (_LightEmitChannels > 0.5)
                {
                    SPRITE_LIT_DECOR_EMIT_PARAMS(emitParams)
                    col.rgb += SpriteLitDecorEmit(IN.uv, emitParams) * WindowGlassShape(IN.uv, emitParams) * SpriteLitDecorEmitSourceGain(IN.uv, emitParams);
                }

                // ---- the fisher, read through this foliage (owner ruling 2026-08-16) ---------------
                // The shrubs and the shoreline plants take the SAME treatment the tree does, from the
                // same shared function, for the same reason: a path cut through dense woods is only
                // walkable if stepping off it does not lose the character. LAST, on the final colour,
                // and outside the light block — a silhouette is compositing, not lighting.
                //
                // ⚠️ This shader is the general lit-decor consumer, so it reaches families that are
                // not foliage at all as they are adopted. That is correct and deliberate: anything the
                // fisher can walk BEHIND should let her read through it. If a family ever wants out,
                // the exit is its own material dial, not a second copy of this function.
                // Legacy shrub and tidal sheets retain their UVs, so the light, tide and
                // calendar channels continue to address the same cell when the water moves.
                if (any(_PlantYear.xyz > 0) && _PlantKind > 0)
                {
                    bool green = tex.g > max(tex.r,tex.b) * 1.06;
                    bool bare = _PlantYear.z > 0 || (_PlantYear.x > 0 && _PlantYear.w < .22);
                    if (_PlantKind == 1)
                    {
                        half3 calendar = SAMPLE_TEXTURE2D(_LightRimGate, sampler_LightRimGate, IN.uv).rgb;
                        if (bare && (green || calendar.g > .1)) discard;
                        if (green || calendar.g > .1) col.rgb = PlantStraw(col.rgb, calendar.b);
                        else col.rgb = lerp(col.rgb, half3(.71,.8,.85) * (1.0 + _SnowEdgeGrade.rgb), calendar.b * _FoliageSnow);
                    }
                    else if (_PlantKind == 2)
                        col.rgb = PlantStraw(col.rgb, saturate(tex.g * 4));
                    else if (_PlantKind == 3)
                    {
                        // homeDetails: the ivy has a much warmer green than the blue-green
                        // shutter paint. Compare unlit linear channels, never the lit result.
                        bool ivy = tex.g > tex.r*1.63 && tex.g > tex.b*1.4;
                        bool bloom = tex.r > tex.g*3 && tex.r > tex.b*3;
                        if (ivy || bloom) col.rgb = PlantStraw(col.rgb, saturate(tex.g * 4));
                    }
                }
                col.rgb = SilhouetteThrough(col.rgb, IN.positionCS.xy);

                return col;
            }

            half4 fragLean(Varyings IN) : SV_Target
            {
                #if defined(_PLANT_GIVE)
                // The foot stands, the top leans: each row of art pixels moves by a whole number of them, so nothing
                // smears. Every sheet below is read at the same moved place.
                float row = (floor(IN.rest.y * 32) + 0.5) / 32;
                float z = saturate(row / max(_GiveBush.x, 0.1));
                z = saturate((row - IN.give.y * z * z) / max(_GiveBush.x, 0.1));
                float2 lean = round(IN.give * z * z * 32) / 32;
                IN.uv -= lean * float2(ddx(IN.uv.x) / ddx(IN.rest.x), ddy(IN.uv.y) / ddy(IN.rest.y));
                #endif
                return frag(IN);
            }
            ENDHLSL
        }

        // ---- W4-4c: the sprite UNDER the water ------------------------------------------------------
        // Drawn only by IsoFacetHullFeature's under-water list, into the target the sea composites over
        // its floor. ALBEDO ONLY: the light under the water is the sea's (absorption, caustics, grade), so
        // this pass adds no response and no glow, and stamps no fisher into the sea either. The placement
        // is the pass above's, so the copy lands on the sprite's own pixels; the UnityPerMaterial rows are
        // the pass above's, from the same macros.
        Pass
        {
            Name "HHLitSpriteUnderWater"
            Tags { "LightMode" = "HHUnderWater" }
            Blend One OneMinusSrcAlpha      // premultiplied: overlapping plants composite in ONE target
            Cull Off
            ZWrite Off
            ZTest Always                    // no depth buffer here; the list's sort orders the plants

            HLSLPROGRAM
            #pragma vertex underWaterVert
            #pragma fragment underWaterFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // For the rows alone: this pass lights nothing.
            #include "Assets/_Project/Art/Shaders/Include/SpriteLitDecor.hlsl"

            struct UnderWaterAttributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct UnderWaterVaryings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float  _AlphaClip;
                float _PlantKind;
                SPRITE_LIT_DECOR_MATERIAL_ROWS
                SPRITE_LIT_DECOR_EMIT_ROWS
            CBUFFER_END

            UnderWaterVaryings underWaterVert(UnderWaterAttributes IN)
            {
                UnderWaterVaryings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                // A SpriteRenderer submits world-space vertices (see the pass above): the same placement.
                OUT.positionCS = TransformWorldToHClip(TransformObjectToWorld(IN.positionOS));
                OUT.color = IN.color * _Color;
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 underWaterFrag(UnderWaterVaryings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color;
                clip(col.a - _AlphaClip);
                return half4(col.rgb * col.a, col.a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
