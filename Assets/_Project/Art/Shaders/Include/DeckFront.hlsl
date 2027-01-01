#ifndef HH_DECK_FRONT_INCLUDED
#define HH_DECK_FRONT_INCLUDED

// What stands in front of a sprite aboard a mesh hull, per pixel: the one test for the sprite and for whatever is
// laid over it (HiddenHarboursDeckOccludedSprite, HiddenHarboursInteractAffordance).

// The hull screen texture the facet pass resolves, bound globally BEFORE any sprite draws (IsoFacetHullFeature
// injects at BeforeRenderingSprites on the lowest sorting layer), with a 1x1 CLEAR fallback bound before it has
// ever run, so an early Load reads alpha 0 and matches nothing.
Texture2D<float4> _HHHullScreenTex;

// The figures are drawn at art-pixel size in a picture of their own (IsoFacetFigureTarget), so whoever
// stands in front of this sprite is there and not in the hulls' picture. A zero map: not drawn so.
Texture2D<float4> _HHFigureScreenTex;
float4 _HHFigurePixelMap;

float HHFrontAlpha(float2 pos)
{
    float hull = _HHHullScreenTex.Load(int3(int2(pos), 0)).a;
    if (_HHFigurePixelMap.w < 0.5) return hull;
    int2 t = int2(floor((pos - _HHFigurePixelMap.xy) * _HHFigurePixelMap.z));
    uint w, h;
    _HHFigureScreenTex.GetDimensions(w, h);
    if (any(t < 0) || t.x >= (int)w || t.y >= (int)h) return hull;
    float figure = _HHFigureScreenTex.Load(int3(t, 0)).a;
    return figure >= 0.5 / 255.0 ? figure : hull;
}

// low = 0: not aboard, never hidden, and no texture is read.
bool HHHiddenOnDeck(float2 pos, float low, float top)
{
    if (low <= 0.0) return false;
    float id = HHFrontAlpha(pos) * 255.0;
    return id > low * 255.0 - 0.5 && id < top * 255.0 + 0.5;
}

#endif
