// Lightning's light over the finished picture (StormLightning). Two uses of one pass, by the material's blend:
//   StormFlash.mat  DstColor One   lifts what is already there: dark stays dark, nothing turns to a white sheet
//   StormGlow.mat   One One        the cloud itself lit, on the weather's side only
// Drawn on the art's own pixels (32 to the metre) in a few steps, broken by lumps of cloud.
Shader "HiddenHarbours/StormFlash"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _FlashSrc ("Source blend", Float) = 2
        _FlashIsGlow ("Glow in the cloud only", Float) = 0
        [HideInInspector] _FlashLevel ("Level", Float) = 0
        [HideInInspector] _FlashTint ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _FlashToward ("Toward xy, half view along it z, seed w", Vector) = (0, 1, 8, 0)
        [HideInInspector] _FlashLook ("Away side x, lumps per metre y, pixels per metre z", Vector) = (0.3, 0.2, 32, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend [_FlashSrc] One
        ColorMask RGB
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FlashTint, _FlashToward, _FlashLook;
                float _FlashSrc, _FlashIsGlow, _FlashLevel;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 positionWS : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(ws);
                o.positionWS = ws.xy;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            float Lumps(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float grid = max(_FlashLook.z, 1.0);
                float2 cell = floor(i.positionWS * grid);
                float2 p = (cell + 0.5) / grid;
                float along = dot(p - _WorldSpaceCameraPos.xy, _FlashToward.xy) / max(_FlashToward.z, 0.01);
                float side = saturate(0.5 + 0.5 * along);

                float2 at = (p + _FlashToward.w * 7.31) * _FlashLook.y;
                float cloud = Lumps(at) * 0.62 + Lumps(at * 2.3 + 11.7) * 0.38;

                float shape = lerp(_FlashLook.x, 1.0, side * side) * lerp(1.0, cloud * 1.6, 0.25);
                float glow = saturate((side - 0.55) / 0.45);
                glow = glow * glow * lerp(0.45, 1.0, cloud);
                shape = lerp(shape, glow, _FlashIsGlow);

                // A few steps with the edge between two broken up on the pixels, as the rest of the art shades.
                float2 o2 = fmod(abs(cell), 2.0);
                float odd = (o2.x == o2.y ? o2.x * 0.25 : 0.5 + o2.y * 0.25);
                float steps = 20.0;
                shape = floor(saturate(shape) * steps + odd * 0.75) / steps;
                return half4(_FlashTint.rgb * shape * _FlashLevel, 0);
            }
            ENDHLSL
        }
    }
}
