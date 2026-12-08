// HiddenHarbours/ContactShade — the dark patch on the GROUND under a prop's footprint (ContactShade.cs).
//
// WHAT IT DRAWS. A rounded rectangle (the prop's footprint, snapped to the art grid) in the CORE tone, ringed
// by flat lighter bands out to _HHContactShape.x art pixels: a flat stepped ramp, never a gradient, never a
// dither. The shape is evaluated at the CENTRE OF THE ART PIXEL (the 1/ppu world grid) a fragment falls in,
// so every shaded cell is one whole art pixel whatever the camera zoom: no mixels.
//
// NO PROPERTY BLOCK, ON PURPOSE. Every shade in the frame shares this material, one unit-quad texture and one
// sorting order, so they draw in one batch. What differs per prop arrives without breaking that:
//   * the quad's SIZE: recovered from screen-space derivatives (world units per uv). The quad is axis-aligned
//     and unrotated (ContactShade poses it so), so ddx(world.x)/ddx(uv.x) is exact, batched or not;
//   * roundness and weight: the renderer's COLOUR (r = roundness, a = weight; per-draw unity_SpriteColor),
//     read as numbers;
//   * the look: globals ContactShade.PublishLook pushes from the profile once;
//   * the light: the _SunDir / _SunElevation / _ShadowStrength globals DayNightController publishes.
//
// MIRRORED IN C#: ContactShadeMath.ShadeAlphaAt is this fragment stage line for line. Change both.
Shader "HiddenHarbours/ContactShade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unit quad (texels unused)", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB   // leave the frame's alpha class (the calm mirror) alone, as the other ground cover does
        Cull Off
        ZWrite Off
        ZTest LEqual
        // No stencil: the sun's shade owns the shadow stencil, and a contact shade must never stop a cast
        // shadow from landing on the same ground.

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
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float2 worldXY    : TEXCOORD1;
                half4  color      : COLOR;
            };

            // Published by DayNightController.
            float4 _SunDir;
            float  _SunElevation;
            float  _ShadowStrength;
            // Published by ContactShade.PublishLook from the ContactShadeProfile.
            float4 _HHContactLook;    // x = max alpha, y = ambient floor, z = tones, w = pixels per unit
            float4 _HHContactShape;   // x = spread px, y = sun offset px, z = margin px
            float4 _HHContactColor;   // rgb

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs placed = GetVertexPositionInputs(IN.positionOS);
                OUT.positionCS = placed.positionCS;
                OUT.worldXY = placed.positionWS.xy;
                OUT.uv = IN.uv;
                // A SpriteRenderer's colour reaches the shader as the per-draw unity_SpriteColor (the vertex
                // colour is white), exactly as URP's own sprite passes take it.
                OUT.color = IN.color * unity_SpriteColor;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float ppu = max(_HHContactLook.w, 1.0);

                // The quad's world size and centre, from the derivatives (see the header).
                float2 dUv = float2(ddx(IN.uv.x), ddy(IN.uv.y));
                float2 dW  = float2(ddx(IN.worldXY.x), ddy(IN.worldXY.y));
                float2 quad = abs(dW) / max(abs(dUv), 1e-8);
                float2 centre = IN.worldXY - (IN.uv - 0.5) * quad;
                // Back to the footprint: ContactShade sized the quad as footprint + margin on every side, and
                // centred it on a pixel corner, so halfPx comes back as whole pixels (rounded against float).
                float2 halfPx = max(round(quad * 0.5 * ppu) - _HHContactShape.z, 1.0);

                // Shift away from a low sun, in whole pixels (none with no day cycle running).
                float2 sun = _SunDir.xy;
                float2 offsetPx = 0.0;
                if (dot(sun, sun) > 1e-6)
                    offsetPx = round(-normalize(sun) * (_HHContactShape.y * (1.0 - saturate(_SunElevation))));

                // THE ART PIXEL this fragment lies in, evaluated at its centre: one answer per whole pixel.
                float2 cellCentrePx = floor(IN.worldXY * ppu) + 0.5;
                float2 p = cellCentrePx - (round(centre * ppu) + offsetPx);

                // Rounded rectangle, signed distance in pixels (ContactShadeMath.RoundedRectDistancePx).
                // unity_SpriteColor arrives converted to LINEAR in this linear-space project (measured by the
                // mirror plate: a written 0.5 drew as 0.21). Roundness is a number, so undo the conversion.
                // (Alpha, the weight, is not converted.)
                float roundness = saturate(IN.color.r);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    roundness = saturate(roundness <= 0.0031308 ? 12.92 * roundness
                                                                : 1.055 * pow(roundness, 1.0 / 2.4) - 0.055);
                #endif
                float r = roundness * min(halfPx.x, halfPx.y);
                float2 q = abs(p) - (halfPx - r);
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;

                // Flat stepped tones (ContactShadeMath.ToneFraction).
                float tones = max(_HHContactLook.z, 1.0);
                float spread = _HHContactShape.x;
                float tone = 0.0;
                if (d <= 0.0)
                    tone = 1.0;
                else if (tones < 1.5 || spread <= 0.0 || d > spread)
                    discard;
                else
                {
                    float band = 1.0 + min(tones - 2.0, floor((d - 1e-4) / spread * (tones - 1.0)));
                    tone = 1.0 - band / tones;
                }

                // The light (ContactShadeMath.LightFactor): sky occlusion keeps a floor under cloud and at night.
                bool cycle = dot(_SunDir.xy, _SunDir.xy) > 1e-6 || abs(_SunElevation) > 1e-6;
                float light = cycle ? lerp(saturate(_HHContactLook.y), 1.0, saturate(_ShadowStrength)) : 1.0;

                half a = (half)(_HHContactLook.x * saturate(IN.color.a) * light * tone);
                if (a <= 0.0) discard;
                return half4(_HHContactColor.rgb, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
