Shader "HiddenHarbours/SwimmerWaterline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Coat", 2D) = "white" {}
        [PerRendererData] _HeightTex ("Linear height", 2D) = "black" {}
        _Cut ("Red at water level", Float) = 0
        _Above ("Visible half", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex SwimmerVertex
            #pragma fragment SwimmerFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            TEXTURE2D(_HeightTex);
            SAMPLER(sampler_HeightTex);
            CBUFFER_START(UnityPerMaterial)
                float _Cut;
                float _Above;
            CBUFFER_END
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_LIT_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            Varyings SwimmerVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonLitVertex(input);
                o.color = input.color * unity_SpriteColor;
                return o;
            }

            half4 SwimmerFragment(Varyings input) : SV_Target
            {
                // All three sheets have identical cells and nearest sampling. Equality belongs
                // to exactly one half. A submerged-only frame has its cut above the range.
                float red = SAMPLE_TEXTURE2D(_HeightTex, sampler_HeightTex, input.uv).r;
                if ((red > _Cut) != (_Above > 0.5)) discard;
                half4 coat = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                SurfaceData2D surface;
                InputData2D lighting;
                InitializeSurfaceData(coat.rgb, coat.a, half4(1,1,1,1), half3(0,0,1), surface);
                InitializeInputData(input.uv, input.lightingUV, lighting);
                return CombinedShapeLightShared(surface, lighting);
            }
            ENDHLSL
        }
    }
}
