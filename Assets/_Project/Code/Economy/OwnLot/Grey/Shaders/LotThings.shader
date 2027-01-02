// One thing of a lot: its picture in the light of the hour, with lamps on it, its own windows and flames
// shining, or as the ghost of something not yet set down. Every step is taken on whole art pixels and on
// colours as they are painted, so the result is what the art's own review sheets show.
Shader "HiddenHarbours/OwnLot/Things"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        [PerRendererData] _Shines ("Shines", 2D) = "black" {}
        [PerRendererData] _Ghost ("Ghost: 1 fits, 2 does not", Float) = 0
        [PerRendererData] _Pivot ("Where it stands", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "LotLight.cginc"

            sampler2D _MainTex, _Shines;
            float _Ghost;
            float4 _Pivot;

            struct Corner { float4 at : POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; };
            struct Seen { float4 at : SV_POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };

            Seen vert(Corner v)
            {
                Seen o;
                o.at = UnityObjectToClipPos(v.at);
                o.world = mul(unity_ObjectToWorld, v.at).xy;
                o.uv = v.uv;
                o.colour = v.colour;
                return o;
            }

            float3 Tone(float3 c, float3 dark, float3 low, float3 high, float3 light)
            {
                float l = dot(c, float3(0.30, 0.59, 0.11)) * 255;
                return l < 70 ? dark : l < 115 ? low : l < 165 ? high : light;
            }

            fixed4 frag(Seen i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                clip(c.a * i.colour.a - 0.01);
                float3 painted = Painted(c.rgb) * i.colour.rgb;
                if (_Ghost > 0.5)
                {
                    if (_Ghost < 1.5) painted = Tone(painted, float3(44, 95, 117) / 255, float3(79, 142, 166) / 255, float3(134, 192, 212) / 255, float3(196, 236, 246) / 255);
                    else
                    {
                        float2 px = floor((i.world - _Pivot.xy) * 32 + 0.001);
                        float stripe = px.x - px.y;
                        clip(stripe - floor(stripe / 12) * 12 - 3.5);
                        painted = Tone(painted, float3(107, 42, 18) / 255, float3(163, 74, 30) / 255, float3(204, 101, 38) / 255, float3(232, 138, 69) / 255);
                    }
                    return fixed4(Shown(painted), c.a * i.colour.a);
                }
                painted = InTheLight(painted, i.world);
                float b = floor(Painted(tex2D(_Shines, i.uv).rrr).r * 255 + 0.5);
                if (b > 0.5)
                {
                    float fire = floor(b / 32), l = fmod(b, 32) / 31;
                    bool flame = abs(fire - 5) < 0.5;
                    float3 to = !flame ? float3(255, 208, 118) / 255 : l < 0.3 ? float3(214, 104, 36) / 255 : l < 0.75 ? float3(248, 170, 70) / 255 : float3(255, 236, 176) / 255;
                    painted = lerp(painted, to, flame ? min(1, _LotLamps * 1.2) : _LotLamps * (0.35 + 0.65 * l));
                }
                return fixed4(Shown(painted), c.a * i.colour.a);
            }
            ENDCG
        }
    }
}
