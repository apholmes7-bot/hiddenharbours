// The camera's soft background (PhotoSoftBackgroundFeature). The animals in focus are stamped into a mask with
// their own pictures; the ground is blurred on the world's art pixels from what is NOT animal, so none of an
// animal's light runs out round it, and laid in flat steps of light. Worked in display values, as the kept picture
// is (PhotoSoftBackground), so the two look alike.
Shader "Hidden/HiddenHarbours/PhotoSoftBackground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        [PerRendererData] _HeightTex ("Swimmer height", 2D) = "white" {}
        _Cut ("Swimmer cut", Float) = -1
        _Above ("Swimmer half", Float) = 1
    }

    HLSLINCLUDE
    #pragma target 3.5
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "SpriteMask"
            BlendOp Max
            Blend One One
            HLSLPROGRAM
            #pragma vertex MaskVertex
            #pragma fragment MaskFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            TEXTURE2D(_HeightTex);
            SAMPLER(sampler_HeightTex);
            float _Cut, _Above, _HHPhotoSharp;

            Varyings MaskVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                return CommonUnlitVertex(input);
            }

            half4 MaskFragment(Varyings input) : SV_Target
            {
                float red = SAMPLE_TEXTURE2D(_HeightTex, sampler_HeightTex, input.uv).r;
                if ((red > _Cut) != (_Above > 0.5)) discard;
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a - 0.5);
                return _HHPhotoSharp;
            }
            ENDHLSL
        }

        Pass
        {
            Name "MeshMask"
            BlendOp Max
            Blend One One
            HLSLPROGRAM
            #pragma vertex MeshVertex
            #pragma fragment MeshFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _HHPhotoSharp;
            float4 MeshVertex(float3 at : POSITION) : SV_POSITION { return TransformObjectToHClip(at); }
            half4 MeshFragment() : SV_Target { return _HHPhotoSharp; }
            ENDHLSL
        }

        Pass
        {
            // The view on the world's grid of art pixels, each with how much of it is ground (all or nothing).
            Name "Ground"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment GroundFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            TEXTURE2D_X(_PhotoMask);
            float4 _PhotoCells;     // art pixels across and up the view, and how far into the first one it starts
            float4 _PhotoSize;      // art pixels of the target

            half4 GroundFragment(Varyings input) : SV_Target
            {
                float2 cell = floor(input.texcoord * _PhotoSize.xy);
                float2 uv = saturate((cell + 0.5 - _PhotoCells.zw) / _PhotoCells.xy);
                float ground = SAMPLE_TEXTURE2D_X_LOD(_PhotoMask, sampler_PointClamp, uv, 0).r > 0 ? 0 : 1;
                float3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0).rgb;
                return half4(LinearToSRGB(saturate(c)), 1) * ground;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Blur"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment BlurFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _PhotoSize;
            float4 _PhotoBlur;      // one step along x and y, how far it reaches, 1 / (2 spread squared)

            half4 BlurFragment(Varyings input) : SV_Target
            {
                int2 cell = (int2)floor(input.texcoord * _PhotoSize.xy);
                int2 along = (int2)_PhotoBlur.xy;
                int reach = (int)_PhotoBlur.z;
                int2 last = (int2)_PhotoSize.xy - 1;
                float4 sum = 0;
                float weights = 0;
                [loop] for (int d = -reach; d <= reach; d++)
                {
                    int2 at = cell + along * d;
                    if (any(at < 0) || any(at > last)) continue;
                    float w = exp(-d * d * _PhotoBlur.w);
                    weights += w;
                    sum += LOAD_TEXTURE2D_X(_BlitTexture, at) * w;
                }
                return sum / weights;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Compose"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment ComposeFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            TEXTURE2D_X(_PhotoMask);
            TEXTURE2D_X(_PhotoView);
            float4 _PhotoCells, _PhotoFrame;
            float4 _PhotoCalm;      // the ground's colour and light, the animal's light, how far in
            float4 _PhotoNear;      // up to where is at the animal, and near it; how soft it is there; steps of light

            float Light(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

            half4 ComposeFragment(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                if (any(uv < _PhotoFrame.xy) || any(uv >= _PhotoFrame.zw)) discard;
                float4 view = SAMPLE_TEXTURE2D_X_LOD(_PhotoView, sampler_PointClamp, uv, 0);
                float3 sharp = LinearToSRGB(saturate(view.rgb));
                float mine = SAMPLE_TEXTURE2D_X_LOD(_PhotoMask, sampler_PointClamp, uv, 0).r;

                float3 ground = sharp;
                float4 s = LOAD_TEXTURE2D_X(_BlitTexture, (int2)floor(uv * _PhotoCells.xy + _PhotoCells.zw));
                if (s.a > 0.0001)
                {
                    float3 soft = s.rgb / s.a;
                    float light = Light(soft);
                    if (_PhotoNear.w >= 1 && light >= 0.004)
                        soft *= min(_PhotoNear.w - 0.5, floor(light * _PhotoNear.w) + 0.5) / _PhotoNear.w / light;
                    float how = s.a < _PhotoNear.x ? _PhotoNear.z : s.a < _PhotoNear.y ? (_PhotoNear.z + 1) * 0.5 : 1;
                    ground = lerp(sharp, soft, how);
                }
                ground = lerp(Light(ground).xxx, ground, _PhotoCalm.x) * _PhotoCalm.y;
                ground = lerp(sharp, ground, _PhotoCalm.w);
                float3 animal = saturate(sharp * lerp(1, _PhotoCalm.z, _PhotoCalm.w));
                return half4(SRGBToLinear(lerp(ground, animal, mine)), view.a);
            }
            ENDHLSL
        }
        Pass
        {
            // The kept picture carries the mask out in its alpha; it is made soft on its own, larger, pixels.
            Name "MaskToAlpha"
            ColorMask A
            Blend One Zero
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment AlphaFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 AlphaFragment(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord, 0).r;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Copy"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment CopyFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 CopyFragment(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord, 0);
            }
            ENDHLSL
        }
    }
}