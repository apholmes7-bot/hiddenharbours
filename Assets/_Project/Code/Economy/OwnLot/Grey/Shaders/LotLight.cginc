#ifndef LOT_LIGHT_INCLUDED
#define LOT_LIGHT_INCLUDED
#include "UnityCG.cginc"

float4 _LotHour;             // what the hour does to each colour
float _LotLamps;             // how far the lamps are lit, 0 to 1
float4 _LotPools[8];         // where a lamp shines: x, y, reach, strength
float _LotPoolCount;

float3 Painted(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    c = saturate(c);
    return c <= 0.0031308 ? c * 12.92 : 1.055 * pow(c, 1.0 / 2.4) - 0.055;
#endif
}

float3 Shown(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    c = saturate(c);
    return c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4);
#endif
}

// The hour's colour, and the warm pools of the lamps in seven plain steps.
float3 InTheLight(float3 painted, float2 world)
{
    float2 at = (floor(world * 32 + 0.001) + 0.5) / 32;
    float g = 0;
    for (int n = 0; n < 8; n++)
    {
        if (n >= _LotPoolCount) break;
        float2 away = at - _LotPools[n].xy;
        float d = length(float2(away.x, away.y / 0.72)) / max(0.01, _LotPools[n].z);
        if (d < 1) g += (1 - d * d) * _LotPools[n].w;
    }
    g = floor(min(1, g) * 7 + 0.5) / 7 * _LotLamps;
    return min(1, painted * (_LotHour.rgb + g * float3(1, 0.7, 0.34) * 0.75));
}
#endif
