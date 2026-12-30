// HiddenHarboursIsoFacetOverlay.shader — the in-scene face of a mesh hull (ADR 0022 phase 3).
//
// A cell-sized quad drawn by the 2D renderer's ordinary Universal2D pass. It re-composes THIS
// hull's pixels (keyline included) from the feature's resolved screen texture
// (_HHHullScreenTex, alpha = hull id/255) at its own SV_Position — a 1:1 texel fetch that is
// convention-proof, because the offscreen passes and this quad render through the same camera
// projection and viewport transform.
//
// The quad is the thing that SORTS: it sits in the hull's SortingGroup like a sprite would, so
// a crew sprite above the boat covers hull AND keyline, and the water below is covered by both
// — whole-object sorting, exactly as good as the baked-sprite path (ADR 0022 "Unchanged").
//
// The hull-id filter is what keeps two OVERLAPPING mesh hulls honest: each quad re-composes
// only its own hull's pixels, so hull A's image never rides along at hull B's sorting position.
//
// ⚠️ A HULL HAS A BLOCK OF IDS, and this quad composes ALL of them (see the facet shader's
// deck-occupant note). While anybody stands on her deck, the geometry nearer the camera than each of
// them is written with one of her FORE ids — one per occupancy band — so those figures' own shaders
// can discard behind her. It is still HER image and still belongs in HER sorting slot, so nothing
// about what this quad draws changes. Accepting only _HullId here would delete the wheelhouse from
// the boat the moment anyone climbed aboard.
Shader "HiddenHarbours/IsoFacetOverlay"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "HHHullOverlay"
            Tags { "LightMode" = "Universal2D" }

            Blend One Zero   // the same colour as SrcAlpha OneMinusSrcAlpha at alpha 1; the alpha carries the calm mirror's mesh tag
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Global, bound by IsoFacetHullFeature after the keyline resolve. Before the feature
            // has ever run, IsoFacetHullRegistry binds a 1x1 CLEAR fallback so this discards
            // everywhere instead of sampling the grey unbound placeholder.
            Texture2D<float4> _HHHullScreenTex;
            Texture2D<float4> _HHHullCausticTex;
            float4 _HHHullCausticSettings;
            float _HHHullCausticGain;
            float4 _CausticColor;

            // Per draw via MaterialPropertyBlock: this hull's ids, already divided by 255.
            // _HullIdFore is the BASE of her reserved FORE BLOCK — the deck-occupant split (see the
            // header) — and _HullIdForeSpan is how many ids that block holds. 0 when she is not
            // registered for one, which no id ever is, so the block test never matches.
            float _HullId;
            float _HullIdFore;
            float _HullIdForeSpan;
            float _HHFigureOverlay;       // 1 on the overlay of a figure standing on her own feet, else unset = 0
            float _HHCalmMirrorMeshTag;   // global: 1 while the calm mirror runs (CalmMirror), else unset = 0

            // The figure pixel look (route 1, GameConfig.FigurePixelTarget; IsoFacetFigureTarget): the
            // figures at one texel per art pixel, and the map from a screen pixel to its texel,
            // (offset x, offset y, 1/m, m). Both GLOBAL, never material properties. The map is zero for
            // every camera the look did not run for, and zero returns the pixel untouched.
            Texture2D<float4> _HHFigureScreenTex;
            float4 _HHFigurePixelMap;

            // A non-empty texel takes the place of the resolved pixel BEFORE the id test, so the test
            // keeps it for the overlay whose id it carries and drops it from every other: the
            // art-pixel image sorts exactly where the full-size one did.
            float4 HHFigureOver(float4 c, float2 pos, out bool isFigure)
            {
                isFigure = false;
                if (_HHFigurePixelMap.w < 0.5) return c;
                int2 t = int2(floor((pos - _HHFigurePixelMap.xy) * _HHFigurePixelMap.z));
                uint w, h;
                _HHFigureScreenTex.GetDimensions(w, h);
                if (any(t < 0) || t.x >= (int)w || t.y >= (int)h) return c;
                float4 f = _HHFigureScreenTex.Load(int3(t, 0));
                isFigure = f.a >= 0.5 / 255.0;
                return isFigure ? f : c;
            }

            // True when a resolved alpha is one of THIS hull's ids. Ids are small integers over
            // 255, so the comparison is done in id space with a half-step tolerance — 8-bit alpha
            // rounding must not be able to drop a pixel of the boat.
            //
            // The fore ids are a CONTIGUOUS BLOCK (one per occupancy band), so membership in them is
            // one range rather than one compare per band — cheaper than the two-id test it replaces
            // once the span is above two, and identical to it at span 1.
            bool HHIsThisHull(float a)
            {
                if (abs(a - _HullId) * 255.0 < 0.5) return true;
                if (_HullIdFore <= 0.0) return false;
                float d = (a - _HullIdFore) * 255.0;
                return d > -0.5 && d < _HullIdForeSpan - 0.5;
            }

            // ---- A LAMP LIGHTS THE FACES OF HER IT CAN SEE (ADR 0016, "lamps light what they can see") -----
            // The ceiling pool (HiddenHarboursLampPool.shader) multiplies EVERY pixel as ground. A mesh pixel is
            // not ground: it has its own height and its own face. So this overlay, which draws her at her own
            // place in the sort, hands the frame her colour times faceTerm / groundTerm for each pool; the
            // pool's ground multiply then leaves her lit by her face, and anything drawn over her afterwards
            // (the dock in front of a moored dory) is lit as ground, because it never carried the ratio.
            // Done in the pool from the hull pass's texture, a dory behind the St Peters dock showed her lit
            // silhouette on the planks (the owner, 2026-11-25).
            // CPU twins: LightMath.HullHeightPlane / HullPoint / HullViewDirection / HullFaceNormal /
            // HullFaceGain. Globals from LampPoolSystem and IsoFacetHullFeature, outside the CBUFFER.
            #define HH_LAMP_FACE_MAX 32
            Texture2D<float>  _HHHullDepthTex;
            float  _HHHullDepthLive;
            float  _HHHullMarksLive;     // 1 while _HHHullCausticTex is this frame's (its alpha marks the figures)
            float4 _HHLampHullPlane;     // h = y*P.y + z*P.z + P.w (LightMath.HullHeightPlane); all 0 = no sea frame
            // Ashore figures only. RGB is warm fill and W follows the room's lamp gate.
            float4 _HHRoomFigure;
            float4 _HHRoomFoot;
            TEXTURE2D(_HHRoomSheet);
            SAMPLER(sampler_HHRoomSheet);

            float  _HHLampFaceCount;     // pools this frame whose faces are lit here (0 = none)
            float  _HHLampFaceScale;     // how far up the screen one metre of height draws (IsoGround.HeightScale)
            float4 _HHLampFaceColor[HH_LAMP_FACE_MAX];   // rgb colour, a gain ceiling (the pool's _PoolColor)
            float4 _HHLampFaceLamp[HH_LAMP_FACE_MAX];    // xy foot, z height, w reach (the pool's _PoolLamp)
            float4 _HHLampFaceCone[HH_LAMP_FACE_MAX];    // the pool's _PoolCone
            float4 _HHLampFaceSea[HH_LAMP_FACE_MAX];     // x the fitting's height above the still sea, y/z its throw (m)
            float4 _HHLampFaceWall[HH_LAMP_FACE_MAX];    // the pool's _PoolWall
            float  _HHPoolHoldCount;     // the pools are held together (0 = the hold is off)
            float4 _HHPoolHold;          // rgb the lift at the hold, per channel; w the ease past it

            // The pool's own term, RESTATED LINE FOR LINE from HiddenHarboursLampPool.shader (LampPoolTests
            // holds the two copies equal): the edge, the cone and the wall, given the incidence.
            float HHLampPoolGain(float incidence, float2 toFrag, float d, float reach, float gainCeiling,
                                 float4 _PoolCone, float4 _PoolWall)
            {
                // 2 · THE EDGE: 1 out to reach*(1-soft), smoothly to 0 at reach. LightMath.PoolFalloff.
                float soft  = saturate(_PoolCone.x);
                float inner = reach * (1.0 - soft);
                float edge  = 1.0 - smoothstep(inner, reach, d);
                // 3 · THE CONE, for a lamp that is aimed (the searchlight sweeping a dock). LightMath.PoolCone.
                // ⚠️ A RADIAL lamp (cosHalf <= -1) is a BRANCH to 1: run through the feather below, cosHalf -1
                // dimmed every direction within ~45 deg of straight away from the axis, and the axis is up the
                // screen, so every radial lamp cut a dark wedge out of the ground directly SOUTH of it.
                float cosHalf = _PoolCone.y;
                float2 axis   = _PoolCone.zw;
                float  aligned = d > 1e-4 ? dot(toFrag / d, axis) : 1.0;
                float coneBand = max(1.0 - cosHalf, 1e-3) * soft;
                float cone = cosHalf <= -0.9999 ? 1.0 : smoothstep(cosHalf, cosHalf + coneBand, aligned);
                // 4 · THE WALL, for a lamp on one: light falls OUT and DOWN, so nothing behind the wall line is
                // lit. LightMath.PoolWallGate.
                float wall = 1.0;
                if (dot(_PoolWall.xy, _PoolWall.xy) > 1e-6)
                {
                    float ahead = dot(toFrag, normalize(_PoolWall.xy)) + _PoolWall.z;
                    float ws = max(_PoolWall.w, 1e-3);
                    wall = smoothstep(-ws, ws, ahead);
                }
                float gain = incidence * edge * cone * wall * gainCeiling;
                return gain <= 1e-4 ? 0.0 : gain;
            }

            // The pool's own rule for the hold, the same text again (LampPoolTests).
            float3 HHHeldFactor(float3 own, float3 all)
            {
                float3 over = all - 1.0;
                float3 room = max(_HHPoolHold.rgb - 1.0, 0.0) / max(over, 1e-4);
                float share = min(1.0, min(room.r, min(room.g, room.b)));
                if (share >= 1.0) return own;
                share *= 1.0 - _HHPoolHold.w * log(max(share, 1e-4));
                // Each pool gives up the same share of its logarithm, so their product is the held light exactly.
                return pow(own, log(1.0 + over * share) / max(log(all), 1e-4));
            }

            // One neighbour tap: in the target, on the same mesh (its id within half a step), and its depth.
            bool HullTap(int2 q, int2 size, float id, out float z)
            {
                z = 0.0;
                if (any(q < 0) || any(q >= size)) return false;
                if (abs(_HHHullScreenTex.Load(int3(q, 0)).a - id) * 255.0 >= 0.5) return false;
                z = _HHHullDepthTex.Load(int3(q, 0));
                return true;
            }

            float3 HullPoint(float2 world, float z)   // LightMath.HullPoint
            {
                float h = _HHLampHullPlane.y * world.y + _HHLampHullPlane.z * z + _HHLampHullPlane.w;
                return float3(world.x, world.y - h * _HHLampFaceScale, h);
            }

            // On one axis: the step to the neighbour with the smaller depth jump, so an edge between two
            // faces does not bend the normal. False when neither neighbour is on this mesh.
            bool HullStep(int2 p, int2 axisPx, float2 axisWorld, int2 size, float id, float2 world, float z,
                          out float3 step)
            {
                float zp, zm;
                bool hp = HullTap(p + axisPx, size, id, zp);
                bool hm = HullTap(p - axisPx, size, id, zm);
                float3 c = HullPoint(world, z);
                step = float3(0, 0, 0);
                if (!hp && !hm) return false;
                bool usePlus = hp && (!hm || abs(zp - z) <= abs(z - zm));
                step = usePlus ? HullPoint(world + axisWorld, zp) - c : c - HullPoint(world - axisWorld, zm);
                return true;
            }

            // What this pixel of her must carry so that the ceiling's GROUND multiply leaves her lit by her
            // FACE: the product over the pools of (1 + colour·faceGain) over that of (1 + colour·groundGain), each
            // held as the ground is: the pools multiply the ground by the HELD product, so a face turned away from
            // three lamps, divided by the whole of it, went to a quarter of plain night. Exactly 1
            // where no pool reaches her or her face cannot be read, so she is then lit as ground, as before.
            float3 HHLampFaceRatio(float2 world, float2 stepX, float2 stepY, int2 p, float id)
            {
                float3 ratio = float3(1, 1, 1);
                if (_HHLampFaceCount < 0.5 || _HHHullDepthLive < 0.5 || _HHLampHullPlane.z == 0.0) return ratio;
                uint tw, th;
                _HHHullDepthTex.GetDimensions(tw, th);
                int2 size = int2(tw, th);
                if (any(p < 0) || any(p >= size) || id < 0.5 / 255.0) return ratio;

                float z = _HHHullDepthTex.Load(int3(p, 0));
                float3 sx, sy;
                bool okX = HullStep(p, int2(1, 0), stepX, size, id, world, z, sx);
                bool okY = HullStep(p, int2(0, 1), stepY, size, id, world, z, sy);
                if (!(okX && okY)) return ratio;
                float3 view = float3(0.0, -_HHLampHullPlane.z * _HHLampFaceScale, _HHLampHullPlane.z);
                float3 n = cross(sx, sy);
                float nl = length(n);
                n = nl > 1e-8 ? n / nl : float3(0, 0, 1);
                if (dot(n, view) > 0.0) n = -n;
                float3 pt = HullPoint(world, z);
                float3 onFace = ratio, onGround = ratio;

                int count = (int)min(_HHLampFaceCount, (float)HH_LAMP_FACE_MAX);
                for (int k = 0; k < HH_LAMP_FACE_MAX; k++)
                {
                    if (k >= count) break;
                    float4 L = _HHLampFaceLamp[k];
                    float2 lamp = L.xy;
                    float  h = L.z;
                    float  reach = max(L.w, 1e-4);
                    if (h <= 0.0) continue;
                    // The pool's quad spans its foot +- reach: outside it the pool never drew, so neither term.
                    float2 toG = world - lamp;
                    if (max(abs(toG.x), abs(toG.y)) > reach) continue;
                    float dG = length(toG);
                    float g = HHLampPoolGain(h * rsqrt(h * h + dG * dG), toG, dG, reach,
                                             _HHLampFaceColor[k].a, _HHLampFaceCone[k], _HHLampFaceWall[k]);
                    float3 toLamp = float3(lamp - pt.xy, _HHLampFaceSea[k].x - pt.z);
                    float dl = length(toLamp);
                    float incF = dl > 1e-5 ? saturate(dot(n, toLamp) / dl) : 1.0;
                    float2 toF = pt.xy - lamp;
                    float dF = length(toF);
                    float f = HHLampPoolGain(incF, toF, dF, reach,
                                             _HHLampFaceColor[k].a, _HHLampFaceCone[k], _HHLampFaceWall[k]);
                    // A tilted lamp's THROW (the worn headlamp; LightMath.ThrowGate), on both terms so the
                    // ground the pool drew and the face lit here agree: y = lit from, z = full at, metres.
                    float4 S = _HHLampFaceSea[k];
                    if (S.z > S.y + 1e-4)
                    {
                        float2 ax = _HHLampFaceCone[k].zw;
                        g *= smoothstep(S.y, S.z, dot(toG, ax));
                        f *= smoothstep(S.y, S.z, dot(toF, ax));
                    }
                    float3 col = _HHLampFaceColor[k].rgb;
                    onFace   *= 1.0 + col * f;
                    onGround *= 1.0 + col * g;
                }
                if (_HHPoolHoldCount > 0.5)
                {
                    onFace   = HHHeldFactor(onFace, onFace);
                    onGround = HHHeldFactor(onGround, onGround);
                }
                return onFace / onGround;
            }

            // ---- A BOAT'S OWN LAMPS LIGHT HER (owner, 2026-12-15: "should boat lights iluminate the hull/mesh
            // objects around them? ambient glow") ----------------------------------------------------------------
            // A small FIXED set of lit boat lamps (BoatLampGlowSystem: the ones nearest the camera, at most
            // HH_BOAT_GLOW_MAX). A mesh pixel (a hull, a fitting, gear on her deck, a figure standing there) takes
            // the light by its OWN FACE and its 3D distance from the lens: the face's normal is read from the hull
            // depth exactly as the pools' face term reads it, so a coaming or a hatch side turned toward the lamp
            // catches it and one turned away stays dark. A lamp may be SHAPED: a deck light's pool is drawn out
            // aft along her length, a searchlight lights only ahead of its lens (a cone). A lamp's LENS is self-lit.
            //
            // ⭐ ADDED, IN THE LAMP'S OWN COLOUR. The light is ADDED to the pixel (albedo x lamp, part of the
            // albedo's hue taken out so a blue-grey deck goes warm rather than olive, plus a small floor so dark
            // planking still shows the wash), not multiplied into it. The night tint multiplies the whole frame
            // AFTER this pass, so the lamp colour is divided by the tint's HUE here (its brightness is already
            // divided out in the gain, LightMath.PoolBaseGain): what comes out of the night is the lamp's colour,
            // not the lamp's colour graded blue.
            //
            // ⭐ FLAT STEPS ON THE ART'S GRID. The light is cut into a few flat bands, the faintest barely above
            // the dark, so no disc edge shows. Every decision is taken at the centre of the ART pixel the screen
            // pixel lies in (_HHBoatGlowSurface.w per metre, projected), so a band edge is a staircase of whole art
            // pixels, like everything else drawn. No gradient, no dither.
            //
            // No pool, no quad, no real-time light: globals only, and nothing at all by day (count 0).
            #define HH_BOAT_GLOW_MAX 16
            float  _HHBoatGlowCount;                     // live lamps this frame (0 = none: by day, no sea frame)
            float4 _HHBoatGlowPlane;                     // LightMath.HullHeightPlane, this system's own copy
            float  _HHBoatGlowScale;                     // IsoGround.HeightScale
            float4 _HHBoatGlowParams;                    // x bands, y lens radius (m), z lens gain multiple, w band curve
            float4 _HHBoatGlowSurface;                   // x albedo hue taken out, y floor, z tint-hue compensation, w art px per metre
            float4 _HHBoatGlowLamp[HH_BOAT_GLOW_MAX];    // xyz the lens in the pool frame (x, ground y, height), w reach (m)
            float4 _HHBoatGlowColor[HH_BOAT_GLOW_MAX];   // rgb colour, a gain (night-gated, over the ambient)
            float4 _HHBoatGlowAim[HH_BOAT_GLOW_MAX];     // xyz axis x stretch (0 = round), w cone cosine (< -1 = no cone)
            float4 _HHBoatGlowFalloff;                   // x: the share is (1 - distance/reach)^x before the bands; y facing wrap; z share through cloth
            float  _HHBoatGlowCloth[HH_BOAT_GLOW_MAX];   // everything more than this far above the lens is her sail (m; 0 = she has none)
            #define HH_DECK_FIGURE_MAX 32
            float  _HHDeckFigureCount;                   // figures standing on a boat with a lamp lit (0 = none)
            float4 _HHDeckFigure[HH_DECK_FIGURE_MAX];    // xy its feet (world), z the id of the hull it stands on / 255
            float4 _HHDeckFigureLight[HH_DECK_FIGURE_MAX];   // rgb the one light it takes from her lamps (0 = none reaches it)
            float4 _HHBoatGlowOwner[HH_BOAT_GLOW_MAX];   // whose lamp: x hull id, y fore-block base (both /255), z fore span

            // True when the pixel's id is one of the lamp's own boat's (a boat's lamps light HER, not a neighbour).
            bool HHGlowOwns(float4 o, float id)
            {
                if (abs(id - o.x) * 255.0 < 0.5) return true;
                if (o.y <= 0.0) return false;
                float d = (id - o.y) * 255.0;
                return d > -0.5 && d < o.z - 0.5;
            }
            float4 _DayNightTint;                        // GLOBAL (DayNightController): multiplies the frame after this pass

            float3 HHGlowPoint(float2 world, float z)    // LightMath.HullPoint on this system's plane
            {
                float h = _HHBoatGlowPlane.y * world.y + _HHBoatGlowPlane.z * z + _HHBoatGlowPlane.w;
                return float3(world.x, world.y - h * _HHBoatGlowScale, h);
            }

            bool HHGlowStep(int2 p, int2 axisPx, float2 axisWorld, int2 size, float id, float2 world, float z,
                            out float3 step)
            {
                float zp, zm;
                bool hp = HullTap(p + axisPx, size, id, zp);
                bool hm = HullTap(p - axisPx, size, id, zm);
                float3 c = HHGlowPoint(world, z);
                step = float3(0, 0, 0);
                if (!hp && !hm) return false;
                bool usePlus = hp && (!hm || abs(zp - z) <= abs(z - zm));
                step = usePlus ? HHGlowPoint(world + axisWorld, zp) - c : c - HHGlowPoint(world - axisWorld, zm);
                return true;
            }

            // The screen pixel at the centre of the art pixel this one lies in, and its ground point. The quad is
            // flat, so world = world0 + a·stepX + b·stepY exactly; solved for whole pixel offsets.
            void HHGlowArtCentre(float2 world, float2 stepX, float2 stepY, int2 p, int2 size, float id,
                                 out int2 q, out float2 worldQ)
            {
                q = p;
                worldQ = world;
                float ppm = _HHBoatGlowSurface.w;
                if (ppm <= 0.0) return;
                float2 centre = (floor(world * ppm) + 0.5) / ppm;
                float2 off = centre - world;
                float det = stepX.x * stepY.y - stepX.y * stepY.x;
                if (abs(det) < 1e-12) return;
                float a = ( off.x * stepY.y - off.y * stepY.x) / det;
                float b = (-off.x * stepX.y + off.y * stepX.x) / det;
                int2 cand = p + int2(round(a), round(b));
                float zc;
                if (!HullTap(cand, size, id, zc)) return;   // the art pixel's centre is off her: keep this pixel
                q = cand;
                worldQ = world + round(a) * stepX + round(b) * stepY;
            }

            // The night's hue, divided out of the lamp colour (its brightness already is, in the gain).
            float3 HHGlowHueLift()
            {
                float3 tint = max(_DayNightTint.rgb, 1e-3);
                float tintLuma = max(dot(tint, float3(0.2126, 0.7152, 0.0722)), 1e-3);
                return 1.0 / lerp(float3(1, 1, 1), tint / tintLuma, saturate(_HHBoatGlowSurface.z));
            }

            // ⭐ A FIGURE ON HER DECK TAKES ONE LIGHT, the one the deck under its feet takes, over its OWN paint.
            // BoatLampGlowSystem works it out once per figure (FigureLight); here the pixel only finds whose it is:
            // of the figures on this hull, the one whose upright line from the feet is nearest. Lit face by face
            // like the planking it came out in specks (its folds are finer than a pixel), and lit with the
            // planking's grey answer it came out the deck's colour.
            float3 HHFigureGlow(float2 world, float id)
            {
                float3 light = float3(0, 0, 0);
                float best = 1e6;
                int count = (int)min(_HHDeckFigureCount, (float)HH_DECK_FIGURE_MAX);
                for (int k = 0; k < HH_DECK_FIGURE_MAX; k++)
                {
                    if (k >= count) break;
                    float4 F = _HHDeckFigure[k];
                    if (abs(F.z - id) * 255.0 >= 0.5) continue;
                    float2 d = world - F.xy;
                    float off = abs(d.x) + max(-d.y, 0.0) + max(d.y - 2.0, 0.0);
                    if (off >= best) continue;
                    best = off;
                    light = _HHDeckFigureLight[k].rgb;
                }
                return light * HHGlowHueLift();
            }

            // The light this pixel of her receives from her own lamps, ADDED to its colour (see above).
            float3 HHBoatGlowAdd(float3 albedo, float2 world, float2 stepX, float2 stepY, int2 p, float id)
            {
                float3 add = float3(0, 0, 0);
                if (_HHBoatGlowCount < 0.5 || _HHHullDepthLive < 0.5 || _HHBoatGlowPlane.z == 0.0) return add;
                uint tw, th;
                _HHHullDepthTex.GetDimensions(tw, th);
                int2 size = int2(tw, th);
                if (any(p < 0) || any(p >= size) || id < 0.5 / 255.0) return add;

                int2 q;
                float2 wq;
                HHGlowArtCentre(world, stepX, stepY, p, size, id, q, wq);
                float z = _HHHullDepthTex.Load(int3(q, 0));
                float3 pt = HHGlowPoint(wq, z);
                float3 sx, sy;
                bool okX = HHGlowStep(q, int2(1, 0), stepX, size, id, wq, z, sx);
                bool okY = HHGlowStep(q, int2(0, 1), stepY, size, id, wq, z, sy);
                bool hasFace = okX && okY;
                float3 n = float3(0, 0, 1);
                if (hasFace)
                {
                    float3 view = float3(0.0, -_HHBoatGlowPlane.z * _HHBoatGlowScale, _HHBoatGlowPlane.z);
                    n = cross(sx, sy);
                    float nl = length(n);
                    n = nl > 1e-8 ? n / nl : float3(0, 0, 1);
                    if (dot(n, view) > 0.0) n = -n;
                }

                // How the surface answers a lamp: its albedo with part of its hue taken out, plus a floor.
                float luma = dot(albedo, float3(0.2126, 0.7152, 0.0722));
                float3 surface = lerp(albedo, luma.xxx, saturate(_HHBoatGlowSurface.x)) + _HHBoatGlowSurface.y;
                float3 hueLift = HHGlowHueLift();

                float bands = max(_HHBoatGlowParams.x, 1.0);
                float lensR = _HHBoatGlowParams.y;
                float curve = max(_HHBoatGlowParams.w, 0.01);
                int count = (int)min(_HHBoatGlowCount, (float)HH_BOAT_GLOW_MAX);
                for (int k = 0; k < HH_BOAT_GLOW_MAX; k++)
                {
                    if (k >= count) break;
                    if (!HHGlowOwns(_HHBoatGlowOwner[k], id)) continue;
                    float4 L = _HHBoatGlowLamp[k];
                    float4 A = _HHBoatGlowAim[k];
                    float3 fromL = pt - L.xyz;
                    float dTrue = length(fromL);
                    float reach = max(L.w, 1e-4);
                    float g = _HHBoatGlowColor[k].a;
                    float level;
                    if (dTrue <= lensR)
                    {
                        level = 1.0;                               // the lens: self-lit, whichever way it faces
                        g *= _HHBoatGlowParams.z;
                    }
                    else
                    {
                        if (!hasFace) continue;
                        float stretch = length(A.xyz);
                        float3 axis = stretch > 1e-4 ? A.xyz / stretch : float3(0, 0, 0);
                        // A cone (the searchlight): nothing behind or beside its lens.
                        if (A.w >= -1.0 && dot(fromL / dTrue, axis) < A.w) continue;
                        // A drawn-out pool (the deck light): distance along her length, on the axis side, shrunk.
                        float3 shaped = fromL;
                        float along = dot(fromL, axis);
                        if (stretch > 1.0 && along > 0.0) shaped -= axis * (along * (1.0 - 1.0 / stretch));
                        float d = length(shaped);
                        if (d >= reach) continue;
                        // Facing taken along the SHAPED direction, so a drawn-out pool is drawn out on the deck too.
                        // Only a face the lamp stands in front of (none through a roof from below), wrapped a little,
                        // so a face side-on to the lamp (a figure under it, a coaming) still takes some.
                        float nl = dot(n, -fromL / dTrue);
                        // A SAIL is cloth: lit from behind it glows, less than from in front. A lantern under the boom
                        // stands almost in the sail's own plane, so with the far side dark the line where the belly
                        // turns past the lamp was a hard edge two bands high; here the light carries on across it.
                        bool cloth = _HHBoatGlowCloth[k] > 0.0 && pt.z - L.z > _HHBoatGlowCloth[k];
                        if (nl <= 0.0 && !cloth) continue;
                        float wrap = saturate(_HHBoatGlowFalloff.y);
                        float toward = dot(n, -shaped / max(d, 1e-5));
                        if (cloth && toward < 0.0) toward *= -saturate(_HHBoatGlowFalloff.z);
                        float facing = saturate((toward + wrap) / (1.0 + wrap));
                        float t = pow(saturate(1.0 - d / reach), max(_HHBoatGlowFalloff.x, 0.05)) * facing;
                        if (t <= 0.0) continue;
                        // FLAT BANDS: whole steps, the faintest at (1/bands)^curve, then dark.
                        level = pow(ceil(t * bands - 1e-3) / bands, curve);
                    }
                    add += _HHBoatGlowColor[k].rgb * hueLift * surface * (g * level);
                }
                return add;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 worldXY    : TEXCOORD0;   // the ground point under the pixel (ortho, looking down +Z)
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(wp);
                o.worldXY = wp.xy;
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                // The world step of one pixel across and one down, before any branch (a derivative inside
                // divergent flow is undefined). The quad is flat, so these are exact.
                float2 stepX = ddx(i.worldXY);
                float2 stepY = ddy(i.worldXY);
                int2 p = int2(i.positionCS.xy);
                float4 hull = _HHHullScreenTex.Load(int3(p, 0));
                float hullIdAtPixel = hull.a;
                if (_HHHullCausticSettings.z > 0.5 && HHIsThisHull(hull.a))
                {
                    float encoded = _HHHullCausticTex.Load(int3(p, 0)).a;
                    if (encoded >= 0.5 && encoded < 1.0)
                        hull.rgb += _CausticColor.rgb * ((1.0 - encoded) * 2.0 * _HHHullCausticGain);
                }
                bool isFigure;
                float4 c = HHFigureOver(hull, i.positionCS.xy, isFigure);
                // At one screen pixel per art pixel a figure is drawn with the hulls: the facet pass marked its pixels
                // under 0.5 where a hull writes 0.5 or more (the ink flag). An outline is marked too, and has no depth.
                if (!isFigure && _HHHullMarksLive > 0.5 && _HHLampFaceCount + _HHBoatGlowCount > 0.5 && hull.a > 0.0
                    && _HHHullCausticTex.Load(int3(p, 0)).a < 0.5 && _HHHullDepthTex.Load(int3(p, 0)) != 0.0)
                    isFigure = true;
                // Only THIS hull's pixels — either of her ids.
                clip(HHIsThisHull(c.a) ? 1.0 : -1.0);
                clip(c.a - 0.5 / 255.0);
                // Her faces, lit by the lamps that reach her (see HHLampFaceRatio). 1 by day and with no pool.
                // A native figure carries a mesh id, a magnified one normally has empty floor beneath.
                // Let both take the room's projected pools once. The hull ratio divides by outdoor gain.
                float room = _HHRoomFigure.w;
                if (room > 0.0 && SAMPLE_TEXTURE2D_LOD(_HHRoomSheet, sampler_HHRoomSheet, _HHRoomFoot.xy, 0).a < _HHRoomFoot.z)
                    room = 0.0;
                float3 paint = c.rgb;
                // Not for a figure: it keeps the light the pool gives the ground it stands on. Magnified, the depth
                // and the id here belong to the mesh BEHIND it, so somebody in front of a truck wore the truck's
                // dark side; at one screen pixel per art pixel they are its own, but its folds are finer than a
                // pixel and its height is not the lamp's, and somebody beside a lamp went black.
                if (room < 1.0 && !isFigure && _HHFigureOverlay < 0.5)
                    c.rgb *= HHLampFaceRatio(i.worldXY, stepX, stepY, p, hullIdAtPixel);
                if (room > 0.0)
                {
                    c.rgb = lerp(c.rgb, paint, room);
                    c.rgb += room * _HHRoomFigure.rgb * c.rgb * saturate(1.0 - c.rgb);
                }
                // Her own lamps' light on her faces, her fittings and her gear, ADDED (see HHBoatGlowAdd). Her crew
                // keep their own colours under it: their paint times one light each (see HHFigureGlow).
                if (_HHBoatGlowCount > 0.5)
                {
                    if (isFigure)
                        c.rgb += c.rgb * HHFigureGlow(i.worldXY, c.a);
                    else
                        c.rgb += HHBoatGlowAdd(c.rgb, i.worldXY, stepX, stepY, p, hullIdAtPixel);
                }
                // While the calm mirror runs, a mesh pixel carries alpha 0.875 so the mirror leaves it to the mesh mirror pass.
                return float4(c.rgb, _HHCalmMirrorMeshTag > 0.5 ? 0.875 : 1.0);
            }
            ENDHLSL
        }

        // ================================================================================================
        // HHReflect — this hull's REFLECTION in the water (ADR 0027 #8)
        // ================================================================================================
        // Recorded by IsoFacetHullFeature into _HHReflectTex and sampled by the water shader, which warps
        // the lookup by the SAME wave field the hull rides.
        //
        // ⚠️ THE REFLECTION IS THE OVERLAY'S JOB, NOT THE FACET PASS'S. A mesh hull's visible image is not
        // what the facet MRT holds — it is what the KEYLINE RESOLVE made of it, which this quad re-composes
        // from _HHHullScreenTex. Mirroring the facet pass would reflect raw facet colour with no keyline,
        // no darkening and no hull-id filter: recognisably the wrong boat. So the reflection mirrors THIS
        // quad and re-composes from the SAME resolved texture.
        //
        // ⚠️ …which means the quad rasterises MIRRORED but must SAMPLE UNMIRRORED. _HHHullScreenTex holds
        // the hull where the hull actually is; there is nothing at the reflection's screen position. The
        // mirror is a vertical flip about the pivot's screen row, so the fetch flips back about that same
        // row: sampleY = 2*pivotRow - fragmentY. The pivot's row is computed ONCE in the vertex stage
        // through ComputeScreenPos (which carries the render target's Y-flip convention) and is constant
        // across the quad under this project's unrotated orthographic camera.
        //
        // ⚠️ MEMBERSHIP IS THE RENDERING-LAYER BIT, NOT THIS TAG — every mesh hull shares this shader.
        // Only hulls carrying ReflectionRegistry.RenderingLayer (i.e. those a ReflectiveObject was put on)
        // are in the filtered list.
        Pass
        {
            Name "HHHullReflect"
            Tags { "LightMode" = "HHReflect" }

            Blend One OneMinusSrcAlpha   // premultiplied: overlapping reflectors composite in ONE target
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex reflectVert
            #pragma fragment reflectFrag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_Project/Art/Shaders/Include/ReflectMirror.hlsl"

            Texture2D<float4> _HHHullScreenTex;

            float  _HullId;
            float  _HullIdFore;        // her fore BLOCK base (the deck-occupant split) — see the header
            float  _HullIdForeSpan;    // how many ids that block holds
            float4 _HHReflectOrigin;   // xy = the published ground-contact pivot, w = 1 when published
            float  _HHReflectLit;      // 1 = night light content (rides the post-grade bucket, §11.6)
            float4 _DayNightTint;      // GLOBAL (DayNightController) — the overlay this pass compensates for

            // The figure pixel look's texture and map, restated for this pass (see the in-scene pass).
            Texture2D<float4> _HHFigureScreenTex;
            float4 _HHFigurePixelMap;

            // The in-scene pass's figure substitution, restated in this pass's own HLSL block. Same
            // rule; zero map, untouched pixel.
            float4 HHFigureOverReflect(float4 c, float2 pos)
            {
                if (_HHFigurePixelMap.w < 0.5) return c;
                int2 t = int2(floor((pos - _HHFigurePixelMap.xy) * _HHFigurePixelMap.z));
                uint w, h;
                _HHFigureScreenTex.GetDimensions(w, h);
                if (any(t < 0) || t.x >= (int)w || t.y >= (int)h) return c;
                float4 f = _HHFigureScreenTex.Load(int3(t, 0));
                return f.a >= 0.5 / 255.0 ? f : c;
            }

            // The in-scene pass's membership test, restated in this pass's own HLSL block (the two
            // passes do not share one). Same rule, same tolerance.
            bool HHIsThisHullReflect(float a)
            {
                if (abs(a - _HullId) * 255.0 < 0.5) return true;
                if (_HullIdFore <= 0.0) return false;
                float d = (a - _HullIdFore) * 255.0;
                return d > -0.5 && d < _HullIdForeSpan - 0.5;
            }

            struct ReflectAttributes { float4 positionOS : POSITION; };

            struct ReflectVaryings
            {
                float4 positionCS : SV_POSITION;
                // The screen ROW of the mirror axis, in the same pixel space as SV_POSITION. One scalar,
                // constant across the quad — the fetch flips back about it.
                float  pivotRow   : TEXCOORD0;
            };

            ReflectVaryings reflectVert (ReflectAttributes v)
            {
                ReflectVaryings o;
                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = HHReflectPositionCS(wp, _HHReflectOrigin);

                // The axis, projected. ComputeScreenPos carries the render-target Y flip, so this stays
                // the same row on every graphics API.
                float4 axisCS = TransformWorldToHClip(float3(_HHReflectOrigin.xy, wp.z));
                float4 axisSP = ComputeScreenPos(axisCS);
                o.pivotRow = (axisSP.y / max(axisSP.w, 1e-6)) * _ScreenParams.y;
                return o;
            }

            float4 reflectFrag (ReflectVaryings i) : SV_Target
            {
                // Flip the fetch back about the axis row: this fragment is drawing the reflection of the
                // hull pixel that sits as far ABOVE the waterline as this one is below it.
                int2 px = int2(i.positionCS.x, 2.0 * i.pivotRow - i.positionCS.y);
                if (any(px < 0) || any(px >= int2(_ScreenParams.xy))) discard;

                float4 c = HHFigureOverReflect(_HHHullScreenTex.Load(int3(px, 0)), float2(px) + 0.5);
                // Only THIS hull's pixels — the same either-id filter the in-scene pass uses, for
                // the same reason: two overlapping hulls must not reflect each other's image, and a
                // boat must not lose her wheelhouse out of the water the moment anyone boards her.
                clip(HHIsThisHullReflect(c.a) ? 1.0 : -1.0);
                clip(c.a - 0.5 / 255.0);

                // The resolved texture stores the hull OPAQUE (the in-scene pass returns alpha 1), so the
                // reflection's coverage is 1 wherever the id matched.
                return HHReflectPremultiply(c.rgb, 1.0, _HHReflectLit, _DayNightTint.rgb);
            }
            ENDHLSL
        }
    }
}
