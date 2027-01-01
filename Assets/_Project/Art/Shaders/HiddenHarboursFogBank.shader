// A bank of fog lying on the water round a region (FogBank), and the clear round the one looking out of it. One flat
// quad over the view, drawn on the art's own pixels in a few steps of grey, in the day's own light.
Shader "HiddenHarbours/FogBank"
{
    Properties
    {
        [HideInInspector] _FogTint ("Tint", Color) = (0.78, 0.82, 0.84, 1)
        [HideInInspector] _FogEdge0 ("Edge", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FogEdge1 ("Edge", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FogEdge2 ("Edge", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FogEdge3 ("Edge", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FogBank ("Bank x, feather y, edges z, strength w", Vector) = (0, 1, 0, 0)
        [HideInInspector] _FogEyes ("Eyes xy, sees z, blind w", Vector) = (0, 0, 20, 0)
        [HideInInspector] _FogClear ("Never here: from xy, to zw", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FogDrift ("Drift near xy, far zw", Vector) = (0, 0, 0, 0)
        _FogPixels ("Pixels per metre", Float) = 32
        _FogLumps ("Lumps: big metres x, small metres y, big reach z, small reach w", Vector) = (46, 11, 34, 12)
        _FogBites ("Bites in the end of sight: metres across x, up y, depth as a share z, most metres w", Vector) = (9, 5.5, 1.4, 13)
        _FogShade ("Light and shade in it", Range(0, 0.4)) = 0.14
        _FogSteps ("Steps of grey", Range(4, 40)) = 14
        _FogNight ("Its own light by night", Color) = (0.12, 0.145, 0.185, 1)
        _FogNightFrom ("Dark from x, day from y, brightness", Vector) = (0.3, 0.75, 0, 0)
        _FogLampReach ("How far a lamp stands in it: metres x, how strongly y, bands z", Vector) = (9, 0.4, 5, 0)
        _FogLampWarm ("What the fog does to a lamp's colour", Color) = (1, 0.86, 0.62, 1)
        [HideInInspector] _FogLamps ("Lamps x, night y", Vector) = (0, 0, 0, 0)
        _FogSoft ("How soft the end of sight is, metres", Float) = 7
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB
        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FogTint, _FogEdge0, _FogEdge1, _FogEdge2, _FogEdge3, _FogBank, _FogEyes, _FogClear, _FogDrift, _FogLumps, _FogBites;
                float4 _FogNight, _FogNightFrom, _FogLampReach, _FogLamps;
                float _FogPixels, _FogShade, _FogSteps, _FogSoft;
            CBUFFER_END
            float4 _FogLampAt[4], _FogLampColour[4];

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

            // LocalFog.Nearer, to the letter.
            float Nearer(float a, float b)
            {
                float h = max(60.0 - abs(a - b), 0.0) / 60.0;
                return min(a, b) - h * h * 15.0;
            }

            float Fog(Varyings i, out float shade)
            {
                float grid = max(_FogPixels, 1.0);
                float2 cell = floor(i.positionWS * grid);
                float2 p = (cell + 0.5) / grid;

                float inside = dot(p, _FogEdge0.xy) - _FogEdge0.z;
                if (_FogBank.z > 1.5) inside = Nearer(inside, dot(p, _FogEdge1.xy) - _FogEdge1.z);
                if (_FogBank.z > 2.5) inside = Nearer(inside, dot(p, _FogEdge2.xy) - _FogEdge2.z);
                if (_FogBank.z > 3.5) inside = Nearer(inside, dot(p, _FogEdge3.xy) - _FogEdge3.z);

                float big = Lumps((p + _FogDrift.zw) / _FogLumps.x);
                float small = Lumps((p + _FogDrift.xy) / _FogLumps.y) * 0.65 + Lumps((p + _FogDrift.xy * 1.6) / (_FogLumps.y * 0.38) + 9.1) * 0.35;
                float2 lump = float2(big, small) - 0.5;
                // Long low streaks lying across it, the way a bank lies on water.
                float streak = Lumps((p + _FogDrift.xy * 1.3) * float2(0.16, 0.9) + 31.7) * 0.6 + Lumps((p + _FogDrift.xy * 1.9) * float2(0.4, 2.1) + 5.3) * 0.4 - 0.5;

                float bank = saturate((_FogBank.x - inside + lump.x * _FogLumps.z + lump.y * _FogLumps.w) / _FogBank.y);
                if (_FogClear.z > _FogClear.x)
                {
                    // Off this ground it thins away before the ground's own edge, never over it.
                    float from = length(max(max(_FogClear.xy - p, p - _FogClear.zw), 0.0));
                    bank = min(bank, saturate((from - _FogLumps.w * (0.5 + lump.y)) / _FogBank.y));
                }
                bank = bank * bank * (3.0 - 2.0 * bank);

                // The end of sight, ragged; and near him the bank gives way to it, so he keeps his bow until the last.
                // The drifting banks bite into it by a share of its own size, so it is never a round hole.
                float2 off = p - _FogEyes.xy;
                float wide = Lumps((p + _FogDrift.xy * 0.5) / _FogBites.xy + 2.2) - 0.5;
                float fine2 = Lumps((p + _FogDrift.xy * 0.9) / (_FogBites.xy * 0.45) + 7.7) - 0.5;
                // They bite less close to him, and he keeps a boat's width longer than the rest: blind is short.
                float bite = (wide + fine2 * 0.4) * _FogBites.z * min(_FogEyes.z + 3.5, _FogBites.w);
                float r = length(off * float2(0.88, 1.12)) - 1.5 + bite * lerp(0.45, 1.0, saturate(length(off) / 5.0));
                float sight = smoothstep(_FogEyes.z, _FogEyes.z + _FogSoft, r);
                bank *= smoothstep(0.0, _FogEyes.z + _FogSoft * 0.7, r);
                float near = sight * saturate((20.0 - _FogEyes.z) * 0.5);
                float thick = 1.0 - (1.0 - bank) * (1.0 - near);
                thick = (1.0 - (1.0 - thick) * (1.0 - _FogEyes.w)) * _FogBank.w;

                // The step between two greys is broken up on the pixels, in the order the art's own dither takes.
                float2 o2 = fmod(abs(cell), 2.0);
                float odd = o2.x == o2.y ? o2.x * 0.25 : 0.5 + o2.y * 0.25;
                float steps = max(_FogSteps, 1.0);
                shade = floor((lump.y * 0.5 + lump.x * 0.4 + streak * 0.9) * steps + odd * 0.75) / steps;
                // Thin fog over dark water shows every step, so how thick it is goes in many, broken up four by four.
                float2 o4 = fmod(abs(floor(cell * 0.5)), 2.0);
                float order = odd + (o4.x == o4.y ? o4.x * 0.25 : 0.5 + o4.y * 0.25) * 0.25;
                float fine = steps * 8.0;
                return saturate(floor(thick * fine + order) / fine);
            }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float shade;
                float thick = Fog(i, shade);
                // The dark hides its light and shade first, so by night there is more of it.
                float3 col = _FogTint.rgb * max(0.0, 1.0 + shade * _FogShade * (2.0 + 3.0 * _FogLamps.y));
                float2 cell = floor(i.positionWS * max(_FogPixels, 1.0)), o2 = fmod(abs(cell), 2.0);
                float odd = o2.x == o2.y ? o2.x * 0.25 : 0.5 + o2.y * 0.25;
                for (int k = 0; k < (int)_FogLamps.x; k++)
                {
                    float near = saturate(1.0 - length(((cell + 0.5) / max(_FogPixels, 1.0) - _FogLampAt[k].xy) * float2(0.85, 1.15)) / _FogLampReach.x);
                    near = floor(near * near * saturate(1.0 + shade * 1.2) * _FogLampReach.z * 16.0 + odd) / (_FogLampReach.z * 16.0);
                    col += _FogLampColour[k].rgb * (near * _FogLampReach.y * _FogLamps.y);
                }
                return half4(col, thick);
            }
            ENDHLSL
        }

        // The calm sea's mirror (CalmMirror) is laid over the finished picture, on pixels whose alpha says water. Where
        // the fog hides the water it says ground, or a boat's reflection would lie on top of the fog.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend Off
            ColorMask A
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment mask
            half4 mask(Varyings i) : SV_Target
            {
                float shade;
                // Broken up on the pixels, so the reflection thins into the fog and is not cut off at a line.
                float2 cell = floor(i.positionWS * max(_FogPixels, 1.0)), o2 = fmod(abs(cell), 2.0), o4 = fmod(abs(floor(cell * 0.5)), 2.0);
                float order = (o2.x == o2.y ? o2.x * 0.25 : 0.5 + o2.y * 0.25) + (o4.x == o4.y ? o4.x * 0.25 : 0.5 + o4.y * 0.25) * 0.25;
                clip(Fog(i, shade) - (0.05 + 0.75 * order));
                return half4(0, 0, 0, 0.5);
            }
            ENDHLSL
        }
    }
}
