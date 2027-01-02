// The ground a lot lies on: the game's own grass and path pictures, the lane before the lot and the trodden way
// from it to the door, with an edge that is broken in clumps of whole pixels.
Shader "HiddenHarbours/OwnLot/Ground"
{
    Properties
    {
        _MainTex ("Grass", 2D) = "white" {}
        _PathTex ("Path", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "LotLight.cginc"

            sampler2D _MainTex, _PathTex;
            float _Metres, _PathHalf, _LaneHalf, _LaneDown, _WayCount;
            float4 _FloorX, _FloorY;      // world to floor: across = dot(_FloorX.xy, world) + _FloorX.z, the same for down
            float4 _Way[24];              // the middle of the trodden way, square by square, in floor metres
            float4 _Origin;

            struct Seen { float4 at : SV_POSITION; float2 world : TEXCOORD0; };
            Seen vert(float4 at : POSITION)
            {
                Seen o;
                o.at = UnityObjectToClipPos(at);
                o.world = mul(unity_ObjectToWorld, at).xy;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 57.31); }
            float Smooth(float2 p)
            {
                float2 a = floor(p), t = frac(p); t = t * t * (3 - 2 * t);
                return lerp(lerp(Hash(a), Hash(a + float2(1, 0)), t.x), lerp(Hash(a + float2(0, 1)), Hash(a + float2(1, 1)), t.x), t.y);
            }

            fixed4 frag(Seen i) : SV_Target
            {
                float2 px = floor((i.world - _Origin.xy) * 32 + 0.001), at = (px + 0.5) / 32;
                float2 uv = at / _Metres;
                float2 to = float2(dot(_FloorX.xy, at) + _FloorX.z, dot(_FloorY.xy, at) + _FloorY.z);
                float r = _LaneHalf - abs(to.y - _LaneDown);
                for (int n = 0; n + 1 < 24; n++)
                {
                    if (n + 1 >= _WayCount) break;
                    float2 a = _Way[n].xy, b = _Way[n + 1].xy - a, p = to - a;
                    float along = saturate(dot(p, b) / max(0.0001, dot(b, b)));
                    r = max(r, _PathHalf - length(p - b * along));
                }
                bool way = r > 0;
                if (way && r < 0.42)
                {
                    float clump = Smooth(px / float2(13, 9)) * 0.62 + Hash(floor(px / float2(4, 3)) + 900) * 0.16;
                    way = clump <= r + 0.18;
                }
                float3 c = way ? tex2Dlod(_PathTex, float4(uv, 0, 0)).rgb : tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                return fixed4(Shown(InTheLight(Painted(c), i.world)), 1);
            }
            ENDCG
        }
    }
}
