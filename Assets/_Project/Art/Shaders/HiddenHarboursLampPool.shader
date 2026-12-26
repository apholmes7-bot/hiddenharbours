// ================================================================================================
// HIDDEN HARBOURS — THE LAMP'S GROUND POOL (ADR 0016 amendment, world-lighting PR 2c)
// ================================================================================================
// The owner, 2026-09-04: "dock lights are just a round glow, it should glow from within the lamp
// reasilitcally." #733 answered the first half — the additive quad came down to the size of the lit
// fitting, so a lamp reads as a lamp. This is the second half: the PATCH OF GROUND the lamp makes
// brighter, which nothing in the game has ever drawn.
//
// ⭐⭐ IT MULTIPLIES UP. `Blend DstColor One` computes dst + src*dst = dst * (1 + src), so this pass
// SCALES what the frame already returned instead of adding a sheet of its own over it. That single
// choice is the whole difference from the disc the owner refused:
//
//   * A plank stays a plank and a dark gap stays dark. Relative contrast is a ratio, and a uniform
//     scale multiplies both of its terms — so the deck's texture survives BY CONSTRUCTION, not by
//     tuning. An additive quad cannot make that promise at any strength that reads.
//   * ⚠️⚠️ AND THE GAIN ARRIVES ALREADY DIVIDED BY THE NIGHT'S OWN LUMINANCE. A multiply is bounded
//     by what it multiplies, and ADR 0013's tint has crushed the frame long before this pass runs —
//     dst × 1.6 on a pier at 0.04 lifts a plank by six values in 255, and the first measured run of
//     this shader reported ZERO pixels changed. LampPoolSystem divides by the tint on the CPU (once
//     per lamp per frame, not per pixel), which is what reconstructs albedo × (ambient + lamp) from
//     a frame holding albedo × ambient.
//   * It is exactly the mirror of the sun's shade arm (#727), which multiplies DOWN with
//     `Blend Zero SrcColor`. Shade darkens what is there; a lamp brightens it. One ladder, two
//     directions, and the two now compose: a bollard's lamp shadow (#698) draws AFTER this pass and
//     multiplies it back down, so the shadow is the ABSENCE of this term rather than a separate
//     picture laid beside it.
//
// ⚠️ THE COST, STATED RATHER THAN BOUNDED AWAY. A screen-space multiply brightens whatever occupies
// the pixel — including something that is ABOVE the ground rather than standing on it: a boat's
// upper works passing through, a gull, the top of a stack of traps. The lamp SHADOW system already
// accepts precisely this cost, and so does the shade arm. It is the price of lighting a wharf whose
// planks, bollards and hulls are plain unlit sprites and a mesh, none of which is on any lit path.
//
// ⚠️ IT NEEDS A LAMP HEIGHT AND HAS NO OPINION WITHOUT ONE. The shape is h/sqrt(h²+d²) — the cosine
// between the lamp's ray and the ground's normal — so a lamp that publishes no height draws nothing
// at all rather than falling back to a flat disc. That fallback IS the bug this replaces.
Shader "HiddenHarbours/LampPool"
{
    Properties
    {
        // Colour × intensity of the lamp, and the gain ceiling.
        _PoolColor      ("Pool colour (rgb) x gain (a)", Color) = (1, 0.88, 0.62, 1)
        // xy = lamp world position on the ground plane, z = lamp height (m), w = reach (m).
        _PoolLamp       ("Lamp (xy world, z height m, w reach m)", Vector) = (0, 0, 2.5, 3.6)
        // x = edge softness, y = cos(cone half-angle) (<= -1 for a radial), z/w = cone axis xy.
        _PoolCone       ("x soft, y cosHalf, zw axis", Vector) = (0.35, -1, 0, 1)
        // The night gate, resolved on the CPU and handed in: x = gate 0..1. A pool is a night thing.
        // y/z = a tilted lamp's throw along the cone axis, metres (lit from y, full at z; 0/0 = none).
        _PoolGate       ("x = night gate, y/z throw start/full m", Vector) = (1, 0, 0, 0)
        // x = fitting height above the still sea (m), y = light mesh faces (1) or not (0), z = height scale.
        _PoolLampSea    ("x sea height, y mesh faces on, z height scale", Vector) = (0, 0, 0.766, 0)
        // A lamp on a wall: xy = the way the wall faces (0 = a free-standing lamp, no wall), z = how far
        // behind the lamp's foot the wall line stands (m), w = the soft edge (m).
        _PoolWall       ("xy wall facing, z wall back m, w soft m", Vector) = (0, 0, 0, 0.35)
        // A lamp in a lit room (RoomAmbient): the room's world rectangle (xy min, zw max; zero = none) and
        // the colour x gain the pool uses INSIDE it, where the frame holds the room's ambient.
        _PoolRoom       ("Lit room rect (xy min, zw max)", Vector) = (0, 0, 0, 0)
        // 1 = the one quad that draws every held pool together (LampPoolSystem, the hold); 0 = one pool's own quad.
        _PoolAll        ("Draw every held pool", Float) = 0
        _PoolRoomColor  ("In-room colour (rgb) x gain (a)", Color) = (1, 0.88, 0.62, 1)
        // The room sheet, so "inside" is the sheet's own drawn pixels: its texture, the UV rect that maps
        // the room rect onto it (zw <= xy = no sheet, the rectangle alone) and the alpha cut.
        [NoScaleOffset] _PoolRoomTex ("Room sheet", 2D) = "white" {}
        _PoolRoomUv     ("Room sheet UV (xy min, zw max)", Vector) = (0, 0, 0, 0)
        _PoolRoomCutoff ("Room sheet alpha cut", Float) = 0
        // A pool lights the GROUND, so it skips every pixel a building marked with this stencil bit (the
        // LitSprite's _PoolMaskStencil): a porch lamp never paints the roof standing over its pool. Set on
        // LampPool.mat; 0 with comparison Always (8) = no mask, as before.
        [HideInInspector] _PoolMaskStencil ("Pool mask stencil bit", Int) = 0
        [HideInInspector] _PoolMaskComp ("Pool mask comparison (6 = skip marked, 8 = off)", Int) = 8
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        // dst * (1 + src): a MULTIPLICATIVE brighten. See the header — this is the whole design.
        Blend DstColor One
        ColorMask RGB   // The calm mirror: ground cover leaves the alpha class under it alone
        Cull Off
        ZWrite Off
        ZTest Always   // a compositing element above the world, like the quads it brightens under

        Pass
        {
            Name "LampPool"
            // ⚠️⚠️ WITHOUT THIS TAG URP DRAWS NOTHING, AND EVERYTHING ELSE LOOKS RIGHT. The 2D renderer
            // dispatches passes by LightMode; a pass that declares none is not in any pass list, so it is
            // silently skipped. The symptom is a renderer that is enabled, correctly posed, at the right
            // sorting order, carrying a material whose shader has the name you expect — and contributing
            // exactly zero pixels. There is no error, no magenta and no warning anywhere.
            Tags { "LightMode" = "Universal2D" }
            // Draw only where no building marked the pixel: (stencil & bit) != bit.
            Stencil { Ref [_PoolMaskStencil] ReadMask [_PoolMaskStencil] Comp [_PoolMaskComp] Pass Keep }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            // No keywords at all, deliberately: nothing for a variant stripper to drop out of a player
            // build, which is the trap a runtime-built material otherwise walks into.
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 positionCS : SV_POSITION; float2 worldXY : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                float4 _PoolColor;
                float4 _PoolLamp;
                float4 _PoolCone;
                float4 _PoolGate;
                // The mesh-face numbers (x = the fitting's height above the still sea, y = faces on, z = the
                // height scale). NOT READ HERE any more: every pixel of this pass is ground, and the hull's own
                // overlay lights her faces from the same numbers (LampPoolSystem's _HHLampFace* globals).
                float4 _PoolLampSea;
                // A wall-mounted lamp: xy = the way the wall faces, z = the wall line's distance behind
                // the lamp's foot, w = soft edge, metres. xy zero = free-standing (no wall, gate 1).
                float4 _PoolWall;
                // A lamp in a lit room: its rectangle (xy min, zw max; zero width = none) and the colour x
                // gain used inside it (RoomAmbient). Outside the rectangle the pool is _PoolColor, unchanged.
                float4 _PoolRoom;
                float4 _PoolRoomColor;
                float4 _PoolRoomUv;
                float  _PoolRoomCutoff;
                float  _PoolAll;
            CBUFFER_END
            TEXTURE2D(_PoolRoomTex);
            SAMPLER(sampler_PoolRoomTex);

            // ---- THE GAIN OF ONE POOL AT ONE POINT (ADR 0016) -----------------------------------------------
            // Given how squarely the lamp's ray meets the surface (incidence) and where the point stands from
            // the lamp's foot (toFrag, d), this is the pool's whole term: the edge, the cone and the wall.
            // ⚠️ RESTATED, LINE FOR LINE, in HiddenHarboursIsoFacetOverlay.shader (HHLampPoolGain), which
            // lights a hull's FACES with it; LampPoolTests holds the two copies equal.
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

            // THE HOLD (LampShadowProfile.PoolHoldAt; off = x 0). Pools stack by MULTIPLYING, so where several
            // overlap the ground went past full day to plain yellow and white. Held, the pools together lift a
            // pixel to at most that share of full day, in the light's own colour; one that is under it is left alone.
            // With an ease, light past the hold still rises, by the logarithm of how far past it is: a pool keeps
            // its bright middle, and twenty times too much light is still only a little brighter than twice.
            #define HH_POOL_HOLD_MAX 32
            float  _HHPoolHoldCount;                       // the pools drawn this frame (0 = the hold is off)
            float4 _HHPoolHold;                            // rgb the lift at the hold, per channel; w the ease past it
            float4 _HHLampFaceColor[HH_POOL_HOLD_MAX];     // the overlay's own copies of every pool drawn
            float4 _HHPoolHoldColor[HH_POOL_HOLD_MAX];     // the same colours as each pool's own quad draws them (linear)
            float4 _HHLampFaceLamp[HH_POOL_HOLD_MAX];
            float4 _HHLampFaceCone[HH_POOL_HOLD_MAX];
            float4 _HHLampFaceSea[HH_POOL_HOLD_MAX];       // w = 1: a pool in a lit room, drawn by its own quad
            float4 _HHLampFaceWall[HH_POOL_HOLD_MAX];

            // What the pools lift this pixel by together, unheld; `mine` is the part the one shared quad draws.
            // The limit is measured on _HHLampFaceColor, the lamps' colours as they are chosen, and `mine` is drawn in
            // the same colours made linear. So green and blue count for a little more here than they are drawn, and a
            // warm pool is held a little sooner than its own light alone would be. The look was chosen so: leave it.
            float3 HHPoolsTogether(float2 world, out float3 mine)
            {
                float3 all = float3(1, 1, 1);
                mine = all;
                int count = (int)min(_HHPoolHoldCount, (float)HH_POOL_HOLD_MAX);
                for (int k = 0; k < HH_POOL_HOLD_MAX; k++)
                {
                    if (k >= count) break;
                    float4 L = _HHLampFaceLamp[k];
                    float reach = max(L.w, 1e-4);
                    float2 to = world - L.xy;
                    float dd = dot(to, to);
                    if (L.z <= 0.0 || dd >= reach * reach) continue;
                    float d = sqrt(dd);
                    float g = HHLampPoolGain(L.z * rsqrt(L.z * L.z + d * d), to, d, reach,
                                             _HHLampFaceColor[k].a, _HHLampFaceCone[k], _HHLampFaceWall[k]);
                    float4 S = _HHLampFaceSea[k];
                    if (S.z > S.y + 1e-4) g *= smoothstep(S.y, S.z, dot(to, _HHLampFaceCone[k].zw));
                    if (g <= 1e-4) continue;
                    all *= 1.0 + _HHLampFaceColor[k].rgb * g;
                    if (S.w < 0.5) mine *= 1.0 + _HHPoolHoldColor[k].rgb * g;
                }
                return all;
            }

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

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(wp);
                // ⚠️ THE QUAD IS PINNED IN FRONT OF THE CAMERA (its Z is a compositing rung, not a
                // place in the world), so its own world Z is meaningless — but its XY is the honest
                // ground position under each fragment, because the camera is orthographic and looks
                // down +Z. That is what lets a screen-space pass shade by WORLD distance.
                o.worldXY = wp.xy;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 mine;
                // EVERY HELD POOL IN ONE GO: the pixel is worked out once, however many pools lie over it.
                if (_PoolAll > 0.5)
                {
                    float3 together = HHPoolsTogether(i.worldXY, mine);
                    return half4(HHHeldFactor(mine, together) - 1.0, 0);
                }

                float2 lamp = _PoolLamp.xy;
                float  h    = _PoolLamp.z;
                float  reach = max(_PoolLamp.w, 1e-4);

                // No published height ⇒ no opinion about the ground. Never a flat disc.
                if (h <= 0.0) return half4(0, 0, 0, 0);

                float2 toFrag = i.worldXY - lamp;
                float  d = length(toFrag);

                // 1 · THE SHAPE: how squarely the lamp's ray meets the ground here. LightMath.GroundIncidence.
                //
                // ⚠️ EVERY PIXEL HERE IS GROUND. A mesh pixel's own face (a deck under the lamp, a cabin side
                // turned away) is lit by the HULL'S OWN OVERLAY (HiddenHarboursIsoFacetOverlay.shader), which
                // draws at her place in the sort and so only where she is SEEN. Done here, from the hull pass's
                // texture, it lit her through whatever stands in front of her: a dory moored behind the St
                // Peters dock showed her lit silhouette on the planks (the owner, 2026-11-25).
                float incidence = h * rsqrt(h * h + d * d);

                // 5 · THE THROW, for a lamp held high and tilted down (the worn headlamp): its ground lights
                // where the beam lands, ahead of the foot, not under it. LightMath.ThrowGate. Kept OUT of
                // HHLampPoolGain so the two copies of that function stay the same text.
                float throwGate = _PoolGate.z > _PoolGate.y + 1e-4
                    ? smoothstep(_PoolGate.y, _PoolGate.z, dot(toFrag, _PoolCone.zw)) : 1.0;
                // 6 · THE ROOM: inside a lit room's rectangle the frame holds the room's ambient, so the pool
                // reads the room's colour x gain there (RoomAmbient); everywhere else, exactly _PoolColor.
                bool inRoom = _PoolRoom.z > _PoolRoom.x
                    && all(i.worldXY >= _PoolRoom.xy) && all(i.worldXY <= _PoolRoom.zw);
                // ...and on the sheet's own drawn pixels, not its transparent margin over the ground.
                if (inRoom && _PoolRoomUv.z != _PoolRoomUv.x)
                {
                    float2 k = (i.worldXY - _PoolRoom.xy) / max(_PoolRoom.zw - _PoolRoom.xy, 1e-4);
                    float2 uv = lerp(_PoolRoomUv.xy, _PoolRoomUv.zw, k);
                    inRoom = SAMPLE_TEXTURE2D_LOD(_PoolRoomTex, sampler_PoolRoomTex, uv, 0).a >= _PoolRoomCutoff;
                }
                float4 poolColor = inRoom ? _PoolRoomColor : _PoolColor;
                float gain = HHLampPoolGain(incidence, toFrag, d, reach, poolColor.a, _PoolCone, _PoolWall)
                           * saturate(_PoolGate.x) * throwGate;
                if (gain <= 1e-4) return half4(0, 0, 0, 0);

                // The colour rides the gain: a sodium lamp warms the planks it lifts, and the multiply
                // means a channel the ground does not return cannot be invented here.
                if (_HHPoolHoldCount > 0.5 && !inRoom)
                    return half4(HHHeldFactor(1.0 + poolColor.rgb * gain, HHPoolsTogether(i.worldXY, mine)) - 1.0, 0);
                return half4(poolColor.rgb * gain, 0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
