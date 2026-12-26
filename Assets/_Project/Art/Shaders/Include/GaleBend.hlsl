#ifndef HH_GALE_BEND_INCLUDED
#define HH_GALE_BEND_INCLUDED

// What a gale adds to a plant's ordinary sway, metres at its tip. _WindWorld.z is 0 under a fresh breeze, so
// below it this is exactly nothing. The beats never change speed with the wind (that would jump), only size.
// _GaleBend (GrassWindBridge): plant lean, plant shake, tree lean, tree shake.
float4 _GaleBend;
// The plants' own time, seconds (GrassWindBridge): it runs like _Time.y and stands still in a pause.
float _SwaySeconds;

float2 GaleBend(float2 root, float phase, float4 windWorld, float2 leanShake)
{
    float gale = saturate(windWorld.z);
    float len = length(windWorld.xy);
    float2 dir = len > 1e-4 ? windWorld.xy / len : float2(0.0, 0.0);
    float travel = dot(root, dir);
    float press = 0.7 + 0.3 * sin(_SwaySeconds * 2.1 - travel * 0.45);
    float shake = sin(_SwaySeconds * 13.0 - travel * 1.7 + phase) * 0.6 + sin(_SwaySeconds * 19.0 + phase * 1.7) * 0.4;
    return dir * (gale * (leanShake.x * press + leanShake.y * shake));
}

// The same for a tree, by how high above its foot a point stands: the trunk is planted, a crown five metres up
// lies over by the whole of it.
float2 GaleTreeBend(float2 wp, float4 root, float uvY, float4 windWorld, float2 leanShake)
{
    if (windWorld.z <= 0.0) return float2(0.0, 0.0);
    float h = root.w > 0.5 ? saturate((wp.y - root.y) / 5.0) : saturate(uvY);
    float2 at = root.w > 0.5 ? root.xy : wp;
    return GaleBend(at, frac(sin(dot(at, float2(12.9898, 78.233))) * 43758.5) * 6.2831853, windWorld, leanShake) * (h * h);
}

#endif
