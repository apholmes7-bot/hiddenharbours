// THE VILLAGE RECEDES (the evening light, item 4): while the cutaway shows a roofed room, everything on screen
// outside that room's sheet is dimmed and pulled a little toward grey, so the room reads as where the player is.
// One full-screen pass after the 2D world, recorded by VillageRecede.cs only while it changes a pixel (strength
// 0 or no room shown: never recorded, so it costs nothing and the frame is today's).
//
// A pixel is the room's where it lies on a shown room's sheet with the sheet's own alpha at or above the room
// light's cut (the same shape the room light takes): those pixels are written back exactly as they were. Every
// other pixel: c.rgb pulled toward its own Rec. 709 luminance by _HHRecedeParams.y, then multiplied by .x.
// Flat per pixel, point sampled: no dither, no blur, no new edge. The colour target's alpha (the calm mirror's
// pixel class) is kept. VillageRecedeMath.Recede is the C# twin of the fragment.
Shader "Hidden/HiddenHarbours/VillageRecede"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "VillageRecede"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _HHRecedeRect;       // the view: xy world min, zw world size
            float4 _HHRecedeParams;     // x brightness kept, y share toward grey, z the sheet's alpha cut
            float4 _HHRecedeRoomRect0;  // a shown room's sheet: world min xy, max zw (all 0: no room in the slot)
            float4 _HHRecedeRoomUv0;    // its UV rect on the texture, flips applied (all 0: test the rectangle alone)
            float4 _HHRecedeRoomRect1;
            float4 _HHRecedeRoomUv1;
            TEXTURE2D(_HHRecedeSheet0);
            TEXTURE2D(_HHRecedeSheet1);

            float OnSheet(float2 world, float4 rect, float4 uvRect, TEXTURE2D_PARAM(sheet, samp))
            {
                float2 size = rect.zw - rect.xy;
                if (size.x <= 0.0 || size.y <= 0.0) return 0.0;
                float2 t = (world - rect.xy) / size;
                if (any(t < 0.0) || any(t > 1.0)) return 0.0;
                if (all(uvRect == 0.0)) return 1.0;
                float2 uv = lerp(uvRect.xy, uvRect.zw, t);
                float a = SAMPLE_TEXTURE2D_LOD(sheet, samp, uv, 0).a;
                return a >= _HHRecedeParams.z ? 1.0 : 0.0;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float4 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0);
                float2 world = _HHRecedeRect.xy + uv * _HHRecedeRect.zw;
                float room = max(OnSheet(world, _HHRecedeRoomRect0, _HHRecedeRoomUv0, TEXTURE2D_ARGS(_HHRecedeSheet0, sampler_PointClamp)),
                                 OnSheet(world, _HHRecedeRoomRect1, _HHRecedeRoomUv1, TEXTURE2D_ARGS(_HHRecedeSheet1, sampler_PointClamp)));
                if (room > 0.5) return c;
                float l = dot(c.rgb, float3(0.2126, 0.7152, 0.0722));
                float3 rgb = lerp(c.rgb, l.xxx, saturate(_HHRecedeParams.y)) * max(_HHRecedeParams.x, 0.0);
                return float4(rgb, c.a);
            }
            ENDHLSL
        }
    }
}
