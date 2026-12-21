Shader "HiddenHarbours/RoomAmbient"
{
    // A lit room's even light (RoomAmbient). The room's own sheet drawn once more, just above the
    // day/night overlay, as a MULTIPLY by _RoomFactor: the frame under the sheet is multiplied by the
    // ratio of the room's ambient to the outdoor tint, so those pixels end up lit by the room light
    // instead of the evening. It clips on the sheet's alpha, so nothing outside the room's footprint
    // is touched. _RoomFactor is a plain vector (no colour-space conversion); RoomAmbient computes it
    // in the project's colour space.
    Properties
    {
        [PerRendererData] _MainTex ("Room sheet (mask)", 2D) = "white" {}
        _RoomFactor ("Room factor (multiply)", Vector) = (1, 1, 1, 1)
        _Cutoff ("Mask alpha cutoff", Range(0.01, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        // MULTIPLY: result = SrcColor * DstColor.
        Blend DstColor Zero
        Cull Off
        ZWrite Off
        ZTest Always

        // THE ROOF. Every pixel this draws claims the sun shade's one-shade-per-pixel stencil (ref 1 in the low
        // seven bits, the value every sun-shade material tests NotEqual against; SpriteShadow's header), and it
        // draws in the rung under the sun shade, so no sun shade lands on the room afterwards: the roof is over
        // it even while the cutaway hides the roof. RoomRoofShade draws the shown room's sheet with this at
        // factor 1 (a multiply by one: the colour is untouched) for exactly that. The top bit (the lamp pool's
        // roof mask) is neither read nor written.
        Stencil
        {
            Ref 1
            ReadMask 127
            WriteMask 127
            Comp Always
            Pass Replace
        }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 worldXY : TEXCOORD1;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _RoomFactor;
                float4 _StagePool;
                float4 _StageLift;
                float _Cutoff;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = GetVertexPositionInputs(IN.positionOS).positionCS;
                OUT.uv = IN.uv;
                OUT.worldXY = GetVertexPositionInputs(IN.positionOS).positionWS.xy;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).a;
                clip(a - _Cutoff);   // the same cut the lamp pools take "inside the room" by
                float3 factor = _RoomFactor.rgb;
                if (_StagePool.z > 0.0)
                {
                    float2 offset = (IN.worldXY - _StagePool.xy) / _StagePool.zw;
                    factor *= 1.0 + _StageLift.rgb * (1.0 - smoothstep(0.0, 1.0, dot(offset, offset)));
                }
                return half4(factor, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
