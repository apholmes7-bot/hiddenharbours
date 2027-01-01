// Washing on a line and a flag on a staff, moved on the art's own pixels by the wind the grass reads (_WindWorld, and
// _SwaySeconds, which stands still in a pause). It takes the sheet as drawn and looks up each pixel a little way off:
// posts, line and staff never move.
//   _ClothPin  x = the line's row (washing) or the staff's column (flag), y, z = first and last column (washing) or
//              row (flag) that may move, w = 0 washing, 1 flag. All in pixels inside the drawn frame.
Shader "HiddenHarbours/WindCloth"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sheet", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _ClothFrame ("Frame on the sheet, uv", Vector) = (0, 0, 1, 1)
        [HideInInspector] _ClothPin ("Pin", Vector) = (0, 0, 0, 0)
        [HideInInspector] _ClothPhase ("Its own step", Float) = 0
        _ClothLean ("Lean: full wind x, gale more y, lift z, flap w", Vector) = (0.45, 0.35, 0.3, 0.16)
        _FlagFly ("Flag: hang x, ripple px y, waves per px z, speed w", Vector) = (0.95, 2.2, 0.34, 9)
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
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            float4 _WindWorld;
            float _SwaySeconds;

            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _ClothFrame, _ClothPin, _ClothLean, _FlagFly;
                float _ClothPhase;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS));
                o.color = v.color * _Color;
                o.uv = v.uv;
                return o;
            }

            half4 At(float2 px, float2 size)
            {
                if (any(px < 0.0) || any(px >= size)) return 0;
                return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, _ClothFrame.xy + (px + 0.5) * _MainTex_TexelSize.xy, 0);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 size = _ClothFrame.zw * _MainTex_TexelSize.zw;
                float2 px = floor((i.uv - _ClothFrame.xy) * _MainTex_TexelSize.zw);
                float wind = saturate(length(_WindWorld.xy)), gale = saturate(_WindWorld.z);
                float t = _SwaySeconds + _ClothPhase;
                half4 col;

                if (_ClothPin.w < 0.5)
                {
                    float below = _ClothPin.x - px.y;
                    bool still = below <= 0.0 || px.x < _ClothPin.y || px.x > _ClothPin.z;
                    if (still) col = At(px, size);
                    else
                    {
                        // Each piece a little behind the last, all of them the way the wind goes.
                        float beat = sin(t * lerp(1.3, 5.2, wind) - px.x * 0.055) * 0.6 + sin(t * lerp(2.1, 9.7, wind) - px.x * 0.13) * 0.4;
                        float sway = _WindWorld.x * (_ClothLean.x + gale * _ClothLean.y) + beat * _ClothLean.w * (0.12 + wind + gale);
                        float lift = (wind * wind) * _ClothLean.z * (0.75 + 0.25 * beat);
                        float2 from = float2(px.x - round(sway * below), _ClothPin.x - round(below / max(1.0 - lift, 0.3)));
                        // Nothing is borrowed from a post.
                        col = from.x < _ClothPin.y || from.x > _ClothPin.z ? 0 : At(from, size);
                    }
                }
                else
                {
                    float off = abs(px.x - _ClothPin.x);
                    if (off <= 2.6 || px.y < _ClothPin.y) col = At(px, size);
                    else
                    {
                        float hang = (1.0 - saturate(wind * 2.4)) * _FlagFly.x * off;
                        float ripple = sin(off * _FlagFly.z - t * _FlagFly.w * (0.35 + wind + 0.5 * gale)) * _FlagFly.y * saturate(off / 9.0) * saturate(wind * 1.6);
                        col = At(float2(px.x, px.y + round(hang + ripple)), size);
                    }
                }
                col *= i.color;
                clip(col.a - 0.01);
                return col;
            }
            ENDHLSL
        }
    }
}
