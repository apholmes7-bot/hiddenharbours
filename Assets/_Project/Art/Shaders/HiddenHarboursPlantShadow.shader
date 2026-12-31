// Field sun shade shares the plants' wind. Foot bending deliberately does not move the shadow:
// a plant parting around a boot does not justify running the walker/trail loop again here.
Shader "HiddenHarbours/PlantShadow"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Caster page", 2D) = "white" {}
        _Sway ("Wind bend metres", Float) = 0.16
        _ShadowColor ("Shadow", Color) = (0.04,0.05,0.10,0.45)
        _ShadowDir ("Shadow direction", Vector) = (-1,0,0,0)
        _ShadowLen ("Shadow length multiple", Float) = 0
        _EdgeSoftness ("Edge softness", Float) = 0
        [HideInInspector] _ScreenShade ("Screen shade", Float) = 1
        [HideInInspector] _StencilRef ("Stencil ref", Int) = 1
        [HideInInspector] _StencilComp ("Stencil comparison", Int) = 6
        [HideInInspector] _StencilPass ("Stencil pass op", Int) = 2
        [HideInInspector] _SrcBlend ("Source blend", Int) = 0
        [HideInInspector] _DstBlend ("Destination blend", Int) = 3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend [_SrcBlend] [_DstBlend]
        ColorMask RGB   // The calm mirror: ground cover leaves the alpha class under it alone
        Cull Off ZWrite Off ZTest LEqual
        // The shade's low seven bits only; 128 is the lamp pool's roof mask (see HiddenHarboursSpriteShadow).
        Stencil { Ref [_StencilRef] ReadMask 127 WriteMask 127 Comp [_StencilComp] Pass [_StencilPass] }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #include "Include/SunReceiver.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _PLANT_GIVE   // as in HiddenHarboursPlant.shader
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_Project/Art/Shaders/Include/PlantWind.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _ShadowColor, _ShadowDir;
            float _ShadowLen, _EdgeSoftness, _Sway;
            CBUFFER_END
            float4 _ShadowUVPerUnit, _WindWorld;
            #include "Assets/_Project/Art/Shaders/Include/GaleBend.hlsl"
            #if defined(_PLANT_GIVE)
            #include "Assets/_Project/Art/Shaders/Include/PlantGive.hlsl"
            #endif
            float4 _SnowGround;
            float _FoliageSnow;
            struct Input { float3 vertex : POSITION; float2 uv : TEXCOORD0; float4 root : TEXCOORD1; float4 cell : TEXCOORD2; };
            struct Output { float4 vertex : SV_POSITION; float height : TEXCOORD3; float2 uv : TEXCOORD0; float2 shearUV : TEXCOORD1; float4 cell : TEXCOORD2; };
            Output Vert(Input v)
            {
                Output o;
                o.height = TransformObjectToWorld(v.vertex).y - v.root.y;
                float3 wp = TransformObjectToWorld(v.vertex);
                float bend = v.root.z * v.root.z;
                wp.xy += PlantWindOffset(v.root.xy, _SwaySeconds, _WindWorld.xy, _Sway) * bend * (1 - saturate(_FoliageSnow) * 0.8);
                wp.xy += GaleBend(v.root.xy, dot(v.root.xy, float2(12.9, 7.8)), _WindWorld, _GaleBend.xy)
                       * (min(bend * 2.0, 1.5) * (1 - saturate(_FoliageSnow) * 0.8));
                #if defined(_PLANT_GIVE)
                // Its plant's own give, so a pressed or swinging plant keeps its shade.
                wp.xy += PlantGive(TransformObjectToWorld(v.vertex).xy, v.root.xy, v.root.z * _GivePress.w, v.root.w)
                       * (1 - saturate(_FoliageSnow) * 0.8);
                #endif
                float2 shear = _ShadowDir.xy * (_ShadowLen * (wp.y - v.root.y));
                wp.xy += shear;
                o.vertex = TransformWorldToHClip(wp); o.uv = v.uv;
                o.shearUV = shear * _ShadowUVPerUnit.xy; o.cell = v.cell; return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                // Bury the bottom of low plants and their matching shadow together.
                if (_FoliageSnow > 0) clip(i.height - _SnowGround.w * _FoliageSnow);
                half srcA = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                half mask = srcA;
                if (_EdgeSoftness > 0.0) mask = smoothstep(0.0, max(_EdgeSoftness, 1e-3), srcA);
                float2 uvSelf = i.uv + i.shearUV;
                if (all(uvSelf >= i.cell.xy) && all(uvSelf <= i.cell.xy + i.cell.zw) &&
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvSelf).a > 0.5) discard;
                half a = _ShadowColor.a * mask;
                if (a <= 0.0) discard;
                HHCheckSunReceiver(i.vertex.xy, i.height);
                return half4(lerp(half3(1.0,1.0,1.0), _ShadowColor.rgb, a), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
