Shader "HiddenHarbours/GardenYear"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _Palette("Season rows", 2D) = "black" {}
        _Row("Season", Float) = 0
        _Basket("Use source pigments", Float) = 0
        [HideInInspector] _NormalMap("Normal", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Row;
            float _Basket;
        CBUFFER_END
        TEXTURE2D(_Palette);

        // Exact point lookup. RGB holds three nibbles on a linear page. Alpha
        // remains a cutout so the shared shadow shaders can use it directly.
        half4 GardenColour(float4 texel)
        {
            if (_Basket > 0)
            {
                // Lamps and the bridge retain their original sRGB textures.
                // Red selects a candidate. Reject paint sharing only its red.
                float3 rgb = texel.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = LinearToSRGB(rgb);
                #endif
                int red = (int)round(rgb.r * 255);
                float4 source = LOAD_TEXTURE2D(_Palette, int2(red, 7));
                if (source.a == 0 || any(abs(source.rgb - texel.rgb) > 0.0001))
                    return texel;
                return LOAD_TEXTURE2D(_Palette, int2(red, (int)_Row)) * texel.a;
            }
            int code = (int)dot(round(texel.rgb * 15), float3(1,16,256));
            return LOAD_TEXTURE2D(_Palette, int2(code, (int)_Row)) * texel.a;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex GardenVertex
            #pragma fragment GardenFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_LIT_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            Varyings GardenVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonLitVertex(input);
                o.color = input.color * unity_SpriteColor;
                return o;
            }
            half4 GardenFragment(Varyings input) : SV_Target
            {
                half4 colour = input.color * GardenColour(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv));
                SurfaceData2D surface;
                InputData2D lighting;
                InitializeSurfaceData(colour.rgb, colour.a, half4(1,1,1,1), half3(0,0,1), surface);
                InitializeInputData(input.uv, input.lightingUV, lighting);
                return CombinedShapeLightShared(surface, lighting);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="NormalsRendering" }
            HLSLPROGRAM
            #pragma vertex GardenNormalsVertex
            #pragma fragment GardenNormalsFragment
            #pragma multi_compile_instancing
            struct Attributes { COMMON_2D_NORMALS_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_NORMALS_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"
            Varyings GardenNormalsVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonNormalsVertex(input);
                o.color = input.color * unity_SpriteColor;
                return o;
            }
            half4 GardenNormalsFragment(Varyings input) : SV_Target
            {
                SetUpSpriteInstanceProperties();
                return CommonNormalsFragment(input, input.color);
            }
            ENDHLSL
        }
    }
}
