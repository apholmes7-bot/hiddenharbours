#ifndef HH_SUN_RECEIVER_INCLUDED
#define HH_SUN_RECEIVER_INCLUDED
// One green code per two art pixels (1/16 m), spanning just under 16 m.
// Zero is ground. Only compare against the opaque row at this screen pixel,
// never a bounding rectangle. Allow half a code for rounding on the write.
Texture2D<float4> _HHSilhouetteMaskTex;
static const float HHHeightToMask = 16.0 / 255.0;
void HHCheckSunReceiver(float2 pixel, float casterHeight)
{
    float receiver = _HHSilhouetteMaskTex.Load(int3(int2(pixel), 0)).g;
    clip(max(0.0, casterHeight) * HHHeightToMask + 0.5 / 255.0 - receiver);
}
#endif
