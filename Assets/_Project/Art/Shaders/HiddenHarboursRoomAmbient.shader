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
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _RoomFactor;
                float _Cutoff;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = GetVertexPositionInputs(IN.positionOS).positionCS;
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).a;
                clip(a - _Cutoff);   // the same cut the lamp pools take "inside the room" by
                return half4(_RoomFactor.rgb, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
