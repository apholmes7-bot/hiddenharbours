// HiddenHarboursIsoFacet.shader — the mesh-hull facet pass (ADR 0022 phase 3).
//
// Reproduces the art director's rig rasteriser on the GPU: flat per-FACE normal, fixed
// screen-space key light, palette-RAMP lookup (not continuous lighting), ordered Bayer dither
// between adjacent ramp indices, no AA, no filtering. Descends from the measured spike shader
// (spike/3d-boats, ADR 0022: 1.3–4.4% px vs the rig's own render, dither crawl 0.00%).
//
// The hull mesh is placed in world space ALREADY iso-rotated (IsoFacetMath.RigToWorld — the
// rig's projection baked into the object transform), so the game's straight-down orthographic
// 2D camera reproduces the rig's exact projection AND z-buffer. That collapses the rig's
// shadeOf() to a plain dot(worldNormal, LN): the key light is fixed in SCREEN space, which is
// what makes the shading read as pixel art rather than as lit 3D. _LN arrives with its z
// NEGATED (IsoFacetMath.ShaderLightVector) because the object matrix is a REFLECTION of the
// rig's right-handed frame — measured in the spike; do not "fix" the sign.
//
// ⚠️ The ONLY pass has LightMode "HHHullFacet", which the 2D renderer's own draw does NOT pick
// up (deliberately: a mesh writing the scene's shared depth buffer punches holes in every later
// sprite that z-tests). IsoFacetHullFeature draws it off-screen into a 4-target MRT with a
// private depth buffer; IsoFacetOverlay re-composes the resolved image in-scene.
//
// Dither is indexed in the HULL-CELL frame derived from world position — NOT SV_Position — so
// it cannot crawl when the hull translates (the 13–16% class ADR 0022 measured for
// screen-pinned dither) and needs no per-render-target phase calibration (the spike's
// _DitherPhase probe becomes unnecessary: world-derived cell coordinates are y-flip-proof).
//
// THE DECK-OCCUPANT SPLIT (owner playtest 2026-08-07: "rider/player sprites visible THROUGH
// closed cabins"). A figure standing on deck is an ordinary sprite drawn ABOVE the hull's
// whole-object sorting slot, so a wheelhouse in front of them can never cover them: sorting is per
// OBJECT and the question is per PIXEL. This pass already holds the answer — it runs against a
// private z-buffer, so every fragment knows its own view depth, and a figure standing on the deck
// has ONE depth, their feet. So a hull carrying an occupant writes a FORE id into the facet alpha
// wherever her geometry is NEARER the camera than that figure, and _HullId everywhere else. It is a
// PARTITION, never a duplication: every solid pixel still carries exactly one id, the overlay
// re-composes them all (so the hull's own picture is unchanged), and the FIGURE's shader discards
// where it reads a fore id — covered exactly where the boat is genuinely in front of them.
//
// ⚠️ N OCCUPANTS, NOT ONE — AND THE ENCODING IS THE WHOLE TRICK. The stern-deck loop puts a
// skipper, a sternman, four pieces of working furniture, two trap stacks and a carried tray on one
// deck at once, all at DIFFERENT depths, and one split plane cannot be right for two of them: hull
// geometry between two occupants is "in front" of the far one and "behind" the near one, and a
// single id cannot say both. So the plane becomes a fixed ARRAY of planes, and the id becomes a
// BAND INDEX.
//
// Per pixel: band = HOW MANY occupants this fragment is in front of. Since the occupants a pixel is
// in front of are always the deepest ones (z < d is a prefix of the depth-sorted list), that COUNT
// is all the information anyone needs, and counting is order-free — no sort on the GPU, no sort on
// the CPU to feed it. Band 0 (behind everybody) writes _HullId exactly as before; band m > 0 writes
// _HullIdFore + (m-1), the hull's fore ids being a CONTIGUOUS block reserved at registration. An
// occupant of rank r (r = how many occupants stand at or deeper than they do) is then hidden
// exactly where band >= r — a plain RANGE over that block, which is what the sprite shader tests.
//
// The nesting is why this is exact rather than approximate: the deeper occupant's fore region
// strictly contains the nearer one's, and consecutive band ids reproduce that containment in a
// single 8-bit channel.
//
// _DeckOccupantCount = 0 — nobody aboard, and every hull most of the time — means the loop never
// runs and the alpha is byte-identical to before this existed. With exactly ONE occupant the band
// can only be 0 or 1, so the pass writes _HullId / _HullIdFore, which is byte-for-byte the
// single-plane split this grew out of.
//
// SHADER CAUTIONS honoured (this project lost hours to magenta shaders): no operator characters
// in Property display strings; no [unroll] over runtime bounds; force-compiled headless by
// IsoFacetShaderCompileGuardTests so a break fails CI red.
Shader "HiddenHarbours/IsoFacet"
{
    Properties
    {
        [NoScaleOffset] _RampTex ("Palette ramps by material", 2D) = "white" {}
        [NoScaleOffset] _DarkRampTex ("RINDEX darkened ramps by material", 2D) = "white" {}
        _KeyColor ("Keyline colour, pre linearised", Color) = (0.05, 0.08, 0.09, 1)
        _Gain ("Rig GAIN", Float) = 0
        _Bias ("Rig BIAS", Float) = 0
        _PivotPx ("Cell pivot px from top left", Vector) = (0, 0, 0, 0)
        _PixelsPerMetre ("Pixels per metre", Float) = 32
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        // Both passes below share ONE vertex program, deliberately. The guard pass must land on
        // exactly the pixels the facet pass will land on — including the per-face `db` depth bias
        // — so the two cannot be allowed to drift apart as separately-maintained copies. (The
        // water shader uses this same SubShader-scope include pattern for the same reason.)
        HLSLINCLUDE
        #pragma target 3.5

        // THE CUTAWAY LEVEL GATE (owner ruling 2026-08-26), behind a keyword that is OFF by
        // default. Everything it adds lives inside #ifdef HH_LEVEL_GATE: the TEXCOORD1 vertex
        // input, the extra varying, the uniform and the two discards. With the keyword off the
        // compiled program is LITERALLY the pre-gate one — not "the same picture for a discard per
        // fragment on every hull every frame", which is a cost (rule 7) and is what the spike's
        // first version actually did. The interior-mesh spike measured the boundary both ways:
        // shipped program vs the gated variant at 0 = 0 differing px, and vs hull-plus-rooms
        // through the gate at 0 = 0 differing px (the second is what says the gate HIDES the
        // geometry rather than the geometry happening to be invisible).
        //
        // ⚠️ multi_compile_local, NOT shader_feature_local, and the difference shows up in a BUILD
        // only. shader_feature keeps only the variants some MATERIAL ASSET enables — and this
        // hull's material is never an asset: IsoFacetHullRenderer builds it at runtime with
        // `new Material(Shader.Find(...))`, so nothing in the project would carry the keyword and
        // the stripper would drop the gated variant. The cutaway would then work in the editor and
        // quietly never happen in the player: the exact shape of bug this project keeps paying for.
        // multi_compile always compiles every variant. Cost: two extra variants of this shader; the
        // OFF variant is unchanged, so no hull pays anything at run time. _local, so the keyword
        // lives per MATERIAL — Shader.EnableKeyword does not reach it (measured on the spike
        // fixture); each renderer writes its own instance material.
        //
        // THREE VARIANTS, AND ONE SET MAKES THE KEYWORDS MUTUALLY EXCLUSIVE:
        //   none           every hull without a room, and every rig 7 figure: the shipped program;
        //   HH_LEVEL_GATE  a hull whose mesh carries a room (the cutaway, above);
        //   HH_FIGURE      a v9 character (CharacterSkinDef.ToneRule.V9). Her material is runtime-
        //                  built as well (IsoCharacterFigureRenderer.BuildMaterial), so the same
        //                  stripping argument holds. Everything it adds is inside #ifdef HH_FIGURE:
        //                  two tables, the tone line and rig 9's face in the vertex stage (the face
        //                  gate, the cull by role, the head snap: character PR 2a), one fragment block
        //                  and the ink flag in the dark target's alpha. A figure never carries a room
        //                  and a hull never carries a v9 palette, so neither needs both — which is also
        //                  why the face may read TEXCOORD1, the channel HH_LEVEL_GATE's tag uses. Rig
        //                  10 (the rig 10 intake) adds one test to the same block: a point mark culls
        //                  by its own turn band, carried in TEXCOORD1.w.
        #pragma multi_compile_local _ HH_LEVEL_GATE HH_FIGURE

        // THE FLAT SEA'S CUT (a laden hull on the flat sea), a second, independent set. Everything it
        // adds lives inside #ifdef HH_FLAT_SEA_CUT: the varying and the discard. IsoFacetHullRenderer
        // and IsoFacetPropRenderer turn it on per instance material ONLY while the cut is above 0, so
        // every other hull and fitting runs the program above with no discard and keeps early-Z.
        // multi_compile_local for the same stripping reason as the set above (runtime materials).
        // It combines with HH_LEVEL_GATE (a laden hull with a room); never with HH_FIGURE (a figure
        // is never cut by this line), whose variant compiles it out regardless.
        // The pragma is declared in the FACET pass only (below), not here: the guard and reflection
        // passes never read the cut, so declaring it here would double their variants for nothing.
        // Cost: the facet pass compiles 3 x 2 = 6 variants instead of 3; the other two passes keep 3.

        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // ⚠️ THE SLOT COUNT, AND IT IS MEASURED, NOT GUESSED. The stern-deck loop's worst beat
            // (deck-loop-kit README, the twelve-beat shift; TrapIso.CAPS) puts TEN things on a
            // lobster boat's deck at once: two hands, four pieces of furniture, two trap stacks, the
            // pot in play and the fish tray. Twelve is that plus two. The cost is the ID BUDGET —
            // each hull reserves one base id plus this many contiguous fore ids out of 255, so
            // twelve leaves 19 simultaneous mesh hulls against a roadmap whose largest scene is a
            // harbour of a dozen. Raising it costs hulls; lowering it costs occupants, loudly (the
            // registry refuses the surplus claim rather than dropping it silently).
            //
            // C# HOLDS THE SAME NUMBER (IsoFacetHullRenderer.DeckOccupantSlots) and the two are
            // asserted equal by DeckOccupantSlotTests — this literal is the one a compiler sees, so
            // it cannot be an expression.
            #define HH_DECK_OCCUPANT_SLOTS 12

            // Palette lookups are integer Loads — never filtered, never mipped.
            Texture2D<float4> _RampTex;
            Texture2D<float4> _DarkRampTex;

            // Set once per hull material (IsoFacetHullRenderer.Configure). Arrays cannot be
            // Properties; they are plain uniforms via SetVectorArray. Not SRP-batcher packed —
            // hulls are few and each is one draw in a private pass.
            float4 _LN;                 // rig LN, z pre-negated for the reflected frame
            float  _Gain, _Bias;
            float4 _Bayer[4];           // BAYER[x&3][y&3], values already (v+0.5)/16, row = x
            float4 _RampMeta[16];       // per material: x = ramp length, y = index offset, z = dither weight
            float4 _KeyColor;           // pre-linearised keyline colour
            float4 _PivotPx;            // xy = cell pivot in px from the cell's top-left
            float  _PixelsPerMetre;

            // Per draw via MaterialPropertyBlock (IsoFacetHullRenderer.ApplyPose).
            float4 _HullOrigin;         // xy = world position of the rig origin (unheaved root)
            float  _HullId;             // hull id already divided by 255; the facet alpha
            // THE DECK-OCCUPANT SPLIT (see the header). _HullIdFore is the BASE of this hull's
            // contiguous fore-id block, already divided by 255 — band m writes _HullIdFore + (m-1).
            // _DeckOccupant[k].x is slot k's occupant's view depth in the same world z the fragment
            // carries, and .w is 1 only while that slot is actually claimed and standing.
            // _DeckOccupantCount is how many of them are live: 0 skips the whole thing. All default
            // to 0, so a material nobody wrote to never splits.
            float  _HullIdFore;
            float4 _DeckOccupant[HH_DECK_OCCUPANT_SLOTS];
            float  _DeckOccupantCount;
            // ADR 0033 — ONE DEPTH UNIT. x = the y→z shear g = cos(elev)(1−sin(elev))/sin(elev),
            // y = the world y it is referenced to (the water's own _HeightWorldMin.y). C# reference:
            // DisplacedWaterMath.ShearedDepth, of which the vert() line below is a transcription.
            // Defaults to 0, so a material nobody wrote to — and every hull while no displaced sea
            // is live — is byte-identical to before ADR 0033 (the A/B contract).
            float4 _HullShear;
            // THE FLAT SEA'S CUT (a laden hull). The flat face draws no water against a hull, so a load
            // that sinks her is drawn by discarding her where she is under a plane: xyz = her up in
            // the frame positionOS speaks (her rig frame, or a fitting's own, carried in by C#), w = the
            // height of the sea above that frame's origin; under means dot(xyz, positionOS) < w. The
            // gate is the normal (a unit vector when on), not w, which a fitting's frame may carry at or
            // below zero. All zero (unladen, the displaced sea, and any material nobody wrote to) leaves
            // every pass byte-identical. Facet pass only, HH_FLAT_SEA_CUT variant only. C# keeps the line
            // below her cockpit sole; a room's faces (HH_LEVEL_GATE's level tag) are never cut.
            float4 _HullFlatSeaCut;

#ifndef HH_FIGURE
            #include "Include/HullCaustics.hlsl"
#endif

#ifdef HH_LEVEL_GATE
            // WHICH LEVEL THE OCCUPANT IS INSIDE. 0 = show the exterior, which is the shipped
            // behaviour and the state every hull starts and ends in.
            //
            // ⚠️ PER DRAW, via the MaterialPropertyBlock — NOT Shader.SetGlobalFloat, which is what
            // the spike used and what a fixture with one hull on screen cannot tell apart. Eighteen
            // lobster boats can be afloat in one creek and only ONE of them has anybody below; a
            // global would cut open every sister ship in the harbour at the same instant, and the
            // sisters mostly share a def so the id in the tag would match on all of them. Same class
            // as the deck-occupant properties beside it, and set from the same ApplyPose write.
            float  _HHLevelShown;
            // The lift set removes whole levels; shown roles select faces on the occupied level.
            // The 31 role masks select further faces by level, packed in low-16/high-15 halves.
            // ADR 0048 section 11.1 ends the one-hop limit for switched hulls with this lift set.
            // Legacy lids still enter as one-bit masks from the bake.
            uint _HHLiftLevels;
            uint _HHShownRoles;
            float4 _HHRoleLiftMasks[31];

            // ⭐ THE INTERIOR'S OWN PALETTE, AND WHY IT IS A SECOND TABLE RATHER THAN A WIDER ONE.
            //
            // A full-mesh room needs 20–21 ramps of its own (measured over every hull, level and
            // facing of boatInteriorRig.js, counting distinct COLOUR ARRAYS rather than names).
            // The hull's own faces already spend 10–13. One table would therefore have to hold
            // THIRTY-THREE on the tanker — so the fleet's float4[16] cannot simply be widened to
            // 24 or 32, and widening it to 48 would have re-opened a cap that is guarded in three
            // places and that the road fleet's night-lamp slot-reuse ruling (#668) rests on.
            //
            // Measured cost of the two, on the shipped target: widening is byte-identical in the
            // compiled program (it costs 512 B of constant buffer, not instructions) but EVERY hull
            // pays it in every frame, converted or not. This table costs 384 B and ~148 B of extra
            // fragment code, and it is paid PER HULL rather than fleet-wide.
            //
            // ⚠️ AND THE SPLIT IS NOT "while a cut is live" — that was this design's first cost
            // story and its own PR refuted it. A hull whose MESH CARRIES A ROOM keeps
            // HH_LEVEL_GATE on permanently, because the discard that hides her cabin lives inside
            // this same #ifdef and nothing else hides it (measured with it off: 31-42% of her
            // inked pixels wrong, in clusters of 11k-15k px). So: an UNCONVERTED hull pays nothing
            // at all and compiles the shipped program byte for byte, and a CONVERTED hull pays
            // this always. That is the price of the room being geometry, and it would have been
            // the same price under a widened table.
            //
            // The two tables are separate INDEX SPACES: an interior face's matId counts from 0 in
            // here, so the hull's 16 stay exactly the hull's and neither side can starve the other.
            float4 _RampMetaInterior[24];
            Texture2D<float4> _RampTexInterior;
            Texture2D<float4> _DarkRampTexInterior;
#endif

#ifdef HH_FIGURE
            // ⭐ THE V9 CHARACTER'S TONE (CharacterSkinDef.ToneRule.V9: the v9.1 character kit's rules
            // 3, 5, 6, 7 and 11). Two tables behind a keyword rather than a wider _RampMeta, for the
            // reason _RampMetaInterior gives above: the fleet's float4[16] never widens, and no hull
            // pays for a figure's thirty-two.
            //
            // _RampMetaFigure[m] = (len, off, lo, hi): the ramp length, the index offset and the
            //   material's four-tone window, all whole numbers.
            // _RampToneFigure[m] = (gain, bias', 0, 0): the material's EFFECTIVE gain (def.Gain times
            //   its own) and its FOLDED bias, bias − gain·form·formMid. _LN carries the folded key
            //   LN' = (k0, k1, k2 + form), so sh·gain + bias' is the kit's s·gain + bias
            //   (IsoFacetFigureTone's class doc works it).
            //
            // 32 = CharacterSkinDef.V9RampSlots, and IsoFacetFigureToneTests holds the two equal. The
            // renderer writes both at full length every time: Unity fixes an array's size at its first set.
            float4 _RampMetaFigure[32];     // (len, off, lo, hi)
            float4 _RampToneFigure[32];     // (gain, bias', 0, 0)

            // ⭐ RIG 9'S FACE, HEAD SNAP AND INK (character PR 2a; IsoFacetFigureShaderIds names each).
            // A v9 def binds all thirteen face groups in ONE mesh, and a face change is these uniforms:
            // never a mesh edit, never a second draw call. A v9 def baked before the face writes
            // _HHFigureFaceParams.y = 0, _HHFigureHead.w = 0 and _HHFigureInkOn = 0, and this variant
            // then draws exactly the program above it did.
            float2 _HHFigurePaletteRows; // normal and dark band starts, zero on private ramps
            float4 _HHFigureFace;           // per draw: (eyes, brows, mouth, 0) — the group each slot shows
            float4 _HHFigureHead;           // per draw: the head's mid point, figure frame; w = 1 while it snaps
            float4 _HHFigureFaceMinT;       // the cull by role: (near, far, side, mouth)
            float4 _HHFigureFaceParams;     // x = the floor every face culls at, y = 1 when the def has the face,
                                            // z = rig 10's mark floor (0: no marks, every rig 9 def), w = 1 when
                                            // rig 10's smooth normal (TEXCOORD2) lights (0: every rig 9 def)
            float  _HHFigureInkOn;          // the dark target's alpha flag is 1 minus this: 1 while the rig's ink
                                            // is live with its keyline ring, 0.75 while it is live without one
                                            // (rig 10, owner ruling K4), 0 off
            // THE SEA ON HIM (ADR 0061). x = 1 while the line is live, y = its height in the figure's
            // own frame (metres, z up: the posed mesh is the figure frame, so positionOS.z IS height).
            // z = the foam band's height over the line (m, 0: a hard cut), w = how pale the foam goes.
            // Under the line the reflection never draws; the facet and the guard draw it only while
            // _HHFigureWaterLook.y is 1 (the old sprite's submerged look: tinted and dimmed toward
            // the sea), and discard it otherwise. Never written for the cast or the player ashore on
            // dry ground: x = 0, and this variant draws exactly what it drew before.
            float4 _HHFigureWater;
            float4 _HHFigureWaterTint;      // rgb = the sea colour the submerged part tints toward, a = how far
            float4 _HHFigureWaterLook;      // x = how much the submerged part dims, y = 1 while it is drawn
            // 1 while she stands aboard a hull: the interior guard then marks her as it marks the deck under her.
            // Unmarked, she is outside, and a sea standing higher than a low sole drew over her boots.
            float  _HHFigureAboard;
#endif

            float _SnowSurface, _FoliageSnow;
            float4 _SnowMiddle, _SnowShade, _SnowSurfaces;
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                // x = matId  y = faceBias b  z = depthBias db  w = INTERIOR side code (0 =
                // exterior both sides — the value every mesh baked before the interior mask
                // existed carries, so an un-rebaked hull behaves exactly as before; 1 = interior
                // both sides; 2/3 = interior on the front/back side only — see vertGuard, which
                // decodes the rendered side).
                float4 attrs      : TEXCOORD0;
#ifdef HH_LEVEL_GATE
                // x = the face's LEVEL id, from her rig's own geometry().ids (0 = hull, the
                // exterior silhouette, never cut). y = 1 on emitted INTERIOR geometry, 0 on
                // the hull's own faces. Absent on every hull baked before the cutaway kit.
                float3 levelTag   : TEXCOORD1;
                // THE ROOM'S SURFACE. xy = generator id + period, flat per face; zw = the rig's
                // own per-vertex uv, which paint() interpolates before calling the generator.
                // All zero on a hull with no room, and on every hull face of a hull that has one.
                float4 texAttr    : TEXCOORD2;
#endif
#ifdef HH_FIGURE
                // RIG 9'S FACE, per face (every corner of a face carries its face's values): x = the
                // face group, 1-based into the def's FaceGroups (0 = the body, always drawn); y = the
                // role the cull reads (0 body, 1 near, 2 far, 3 side, 4 mouth); z = 1 when the head
                // snap moves it. Absent on a v9 def baked before the face, whose material turns every
                // use of it off (_HHFigureFaceParams.y = 0), so whatever the input stage fills in for a
                // missing channel is never read. w = a rig 10 mark's turn band, the cosine its paint
                // stores as f.az (0 on every other face, and on every rig 9 face).
                float4 faceAttr   : TEXCOORD1;
                // RIG 10'S SMOOTH NORMAL (the rig 10 intake, Phase B): xyz = the face's smooth normal,
                // posed by the renderer on every re-skin (zero on a face with none); w = its mark flags,
                // which only the bake reads. Read only while _HHFigureFaceParams.w = 1. On a hull this
                // channel is HH_LEVEL_GATE's room, and a figure never carries a room.
                float4 markAttr   : TEXCOORD2;
#endif
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                // Face-flat by construction (every vertex of a face carries the face's values);
                // nointerpolation keeps them exact across the fan.
                nointerpolation float fidx : TEXCOORD0;
                nointerpolation float mat  : TEXCOORD1;
                float reflectionHeight : TEXCOORD6;
                float reflectionDepth : TEXCOORD7;
                float3 wpos : TEXCOORD2;         // xy = dither frame  z = TRUE unbiased depth
#ifndef HH_FIGURE
                nointerpolation float snowUp : TEXCOORD11;
                float3 causticPoint : TEXCOORD8; // plane-projected world XY and physical height
                nointerpolation float4 causticFace : TEXCOORD9; // exterior, upward normal, ground-plane normal
#ifdef HH_FLAT_SEA_CUT
                float hullUp : TEXCOORD10;       // height up the cut's normal, metres (see _HullFlatSeaCut)
#endif
#else
                float figureUp : TEXCOORD8;      // the posed vertex's height in the figure frame (m)
#endif
#ifdef HH_LEVEL_GATE
                // xy = the level tag, z = 1 when the camera is rendering this
                // face's FRONT (decoded from the stored normal exactly as vertGuard does).
                nointerpolation float4 lvl : TEXCOORD3;
                // xy flat (generator + period), zw INTERPOLATED — the uv has to vary across the
                // face or the pattern would be one flat value per facet.
                nointerpolation float2 texKp : TEXCOORD4;
                float2 texUv : TEXCOORD5;
#endif
            };

            #include "Include/HullReflection.hlsl"

            // THE NEAR PLANE IS NOT A CEILING. In this projection height comes toward the camera
            // twice: in the rig's own depth, then again in the ADR 0033 shear. Every scene camera
            // stands only about 10 m in front of the water with near 0.3, so anything that reached
            // past that plane was clipped flat. Sloop 88's mast stopped near 26 m of her 37, and
            // the tanker's stern house was cut the same way. Within HH_NEAR_EASE metres of the
            // plane, depth now eases toward it instead of going through. The curve is monotone, so
            // every ordering between two fragments is kept. Further than that it is the identity,
            // so the water, every waterline and everything more than 4 m behind the plane keep
            // their exact depths.
            // The rational curve, not exp, keeps depth steps measurable at 50 m (about 5 mm per metre).
            #define HH_NEAR_EASE 4.0
            float HHKeepBehindNearPlane(float z)
            {
                if (unity_OrthoParams.w < 0.5) return z;   // only the orthographic game camera
                float edge = _WorldSpaceCameraPos.z + _ProjectionParams.y + 0.01 + HH_NEAR_EASE;
                float t = edge - z;                         // the camera looks along +Z
                return t > 0.0 ? edge - HH_NEAR_EASE * t / (t + HH_NEAR_EASE) : z;
            }

            // A TWO-SIDED PANEL SHOWS ITS FRONT. The rigs draw thin parts — the oar's blade above all
            // (doryIsoRig.js buildOar) — as two faces on the same points with opposite windings, and they
            // are lit by their own normals, so the two sides are two different tones at one depth. The
            // rig's painter settles that tie the same way at every pixel (strict less-than: the face drawn
            // first, the blade's upper side). The GPU does not: the two triangles interpolate depth in a
            // different vertex order, the last bits differ pixel by pixel, and the blade came out as a
            // field of single-pixel dots of the two tones that crawled as the oar turned (the 12-17 audit:
            // "alternating single-screen-pixel gold and brown dots"). Here the face turned away from the
            // camera stands HH_BACK_FACE_TIE metres further back, so the front always wins the tie. The
            // same "front" vertGuard reads (the stored normal against the view's toward-camera axis).
            // KEEP IT TINY. It also reaches faces that are tied only where they meet: a closed part's
            // near and far faces share its silhouette, and the oar's loom box is wound INSIDE OUT in the
            // rig (buildOar's ring runs the other way round from its normals), so there the push lands on
            // the face that should win. At 2 mm that put a dotted far-face highlight along both loom edges
            // (one pixel per stair step, the 12-17 review); 0.2 mm keeps the blade's sides clean (measured
            // with 2, 0.5 and 0.2 mm on the same drift views) and leaves only a rare dot on the loom. The
            // full cure is the rig's loom winding, and that relights the loom. The reflection keeps its
            // own depth (not pushed here).
            #define HH_BACK_FACE_TIE 0.0002
            float HHBackFaceTie(float3 worldNormal)
            {
                return dot(worldNormal, UNITY_MATRIX_V[2].xyz) >= 0.0 ? 0.0 : HH_BACK_FACE_TIE;
            }

            struct FragOut
            {
                float4 facet : SV_Target0;       // rgb = facet colour, a = hull id
                float4 dark  : SV_Target1;       // rgb = RINDEX darkened colour
                float4 key   : SV_Target2;       // rgb = keyline colour
                float  depth : SV_Target3;       // true unbiased view depth (world z, metres)
            };

            Varyings HHFacetVertex (Attributes v, bool reflection)
            {
                Varyings o;
                float3 wp = mul(unity_ObjectToWorld, float4(v.positionOS.xyz, 1.0)).xyz;
                // The object matrix is orthogonal (rotation times mirror), so inverse-transpose
                // equals the matrix itself — the plain mul is exact, as in the spike.
                float3 wn = normalize(mul((float3x3)unity_ObjectToWorld, v.normalOS));

#ifndef HH_FIGURE
                float planeLength2 = max(dot(_HHHullCausticPlane.xyz, _HHHullCausticPlane.xyz), 1e-6);
                float height = dot(float4(wp, 1.0), _HHHullCausticPlane);
                o.causticPoint = float3(wp.xy - _HHHullCausticPlane.xy * (height / planeLength2), height);
#ifdef HH_FLAT_SEA_CUT
                o.hullUp = dot(v.positionOS.xyz, _HullFlatSeaCut.xyz);
#ifdef HH_LEVEL_GATE
                // A room's faces are never under the flat sea's line: the gate alone decides them.
                if (v.levelTag.y > 0.5) o.hullUp = 1.0e6;
#endif
#endif
                bool causticFront = dot(wn, UNITY_MATRIX_V[2].xyz) >= 0.0;
                int causticCode = (int)round(v.attrs.w);
                bool causticInterior = causticCode == 1 || causticCode == (causticFront ? 2 : 3);
#ifdef HH_LEVEL_GATE
                causticInterior = causticInterior || v.levelTag.y > 0.5;
#endif
                // Model Z is up. Use the side actually being viewed for two-sided faces.
                o.snowUp = causticInterior ? 0 : v.normalOS.z * (causticFront ? 1 : -1);
                o.causticFace = float4(causticInterior ? 0.0 : 1.0,
                    abs(dot(wn, _HHHullCausticPlane.xyz * rsqrt(planeLength2))),
                    HHHullHorizontalNormal(wn, _HHHullCausticBearing.xy));
#endif

                // The rig: sh = shadeOf(n, se, ce). In iso-rotated world space that is exactly a
                // dot with LN — see the header comment.
                float sh = dot(wn, _LN.xyz);
#ifdef HH_FIGURE
                o.figureUp = v.positionOS.z;
                // RIG 10 LIGHTS ON THE SMOOTH NORMAL: "a face with a smooth normal is culled on its own
                // normal and lit on the smooth one" (characterIsoRig10.js, paint). The renderer posed it
                // into markAttr.xyz; the cull below still reads normalOS, the face's own.
                if (_HHFigureFaceParams.w > 0.5 && dot(v.markAttr.xyz, v.markAttr.xyz) > 0.0)
                    sh = dot(normalize(mul((float3x3)unity_ObjectToWorld, v.markAttr.xyz)), _LN.xyz);
                // THE V9 SHADE INDEX: a gain and bias per MATERIAL, where rig 7 has one global pair.
                // With _LN the folded key, sh = s + form·formMid, and bias' took gain·form·formMid out
                // again, so this is the kit's s·gain + bias + b (kit rule 6; IsoFacetFigureTone.Tone).
                // NO BACKFACE RESCUE: the rescue below #else is rig 7's, and the kit has none.
                float4 figTone = _RampToneFigure[(int)round(v.attrs.x)];
                o.fidx = sh * figTone.x + figTone.y + v.attrs.y;
#else
                // "if(sh<0 && f.b<=-1) sh = shadeOf(-n)*0.9" — the rig's interior/backface rescue.
                if (sh < 0 && v.attrs.y <= -1) sh = -sh * 0.9;

                o.fidx = sh * _Gain + _Bias + v.attrs.y;
#endif
                o.mat  = v.attrs.x;
#ifdef HH_LEVEL_GATE
                o.lvl  = float4(v.levelTag.xy, dot(wn, UNITY_MATRIX_V[2].xyz) >= 0.0 ? 1.0 : 0.0, v.levelTag.z);
                o.texKp = v.texAttr.xy;
                o.texUv = v.texAttr.zw;
#endif
                // ⚠️ TWO DEPTHS, AND THE SPLIT IS THE DESIGN (ADR 0033).
                //
                // o.wpos.z stays the RIG's own depth (ry·cos − rz·sin, unsheared) because the two
                // things that read it are INTRA-HULL questions asked in the rig's frame: the
                // deck-occupant band (is this planking in front of the figure standing on it?) and
                // the keyline resolve's adjacent-pixel edge test, which is a transcription of the
                // art director's own post-pass over the rig's own z-buffer. Shearing either would
                // answer a different question with a worse number — the shear's gradient is a pure
                // function of screen row, so it would charge a flat surface 0.013 m of false depth
                // per pixel against the resolve's 0.30 m threshold, and would ask the occupant test
                // to compare depths taken about two different world y. Both are byte-identical
                // through this change, which is what keeps the #481 occupant suites and the golden
                // masters untouched.
                //
                // positionCS DOES take the shear, because the private z-buffer is the ONE place
                // where the hull meets water that was recorded in a different unit. Referenced to
                // the water's own ReferenceY (never anything per-hull), so any two fragments
                // sharing a pixel — same hull, another hull, or a bolted-on fitting — take the
                // identical shift and every ordering among them is preserved.
                o.reflectionHeight = dot(float4(wp, 1), _HHMeshReflectPlane);
                if (reflection) wp = HHMeshReflectPoint(wp);
                o.wpos = wp;                     // camera looks along +Z; larger z = further
                o.reflectionDepth = -mul(UNITY_MATRIX_V, float4(wp, 1)).z;
                if (!reflection)
                {
                    wp.z  -= (wp.y - _HullShear.y) * _HullShear.x;   // ADR 0033: the y→z shear
                    wp.z  -= v.attrs.z;              // f.db pulls the face toward the camera
#ifndef HH_FIGURE
                    wp.z  += HHBackFaceTie(wn);      // a two-sided panel shows its front, not both
#endif
                    wp.z   = HHKeepBehindNearPlane(wp.z);   // a tall mast is not cut by the near plane
                }
                o.positionCS = TransformWorldToHClip(wp);
                if (reflection) o.positionCS.z = HHMeshReflectClipDepth(o.reflectionDepth) * o.positionCS.w;
#ifdef HH_FIGURE
                // ⭐ RIG 9'S FACE (paint and paintSolved in characterIsoRig9.js; RigPaint9 is the port
                // a guard proves byte for byte). All thirteen face groups live in the one mesh and
                // one draw; which of them shows, and which faces turn away, is decided HERE, per
                // vertex, from uniforms the renderer sets with each pose. A face that does not draw
                // is COLLAPSED: every corner of it moves to one point outside the clip volume, so it
                // rasterises nothing in either pass (vertGuard reads this positionCS too).
                if (_HHFigureFaceParams.y > 0.5)
                {
                    int g = (int)round(v.faceAttr.x);
                    int role = (int)round(v.faceAttr.y);
                    // THE FACE GATE: a face group draws only while it is its slot's group this frame.
                    bool shown = g == 0 || g == (int)round(_HHFigureFace.x)
                                        || g == (int)round(_HHFigureFace.y)
                                        || g == (int)round(_HHFigureFace.z);
                    // THE CULL BY ROLE: "if (toward <= max(1e-4, minT)) continue". toward from the
                    // UN-renormalised normal: the renderer wrote each face's unit Newell normal (zero
                    // on a face with no area, which the rig culls as toward 0), and the object matrix
                    // is orthogonal. Body faces cull at the floor alone: rig 9 has no backface rescue.
                    float3 viewNormal = mul((float3x3)unity_ObjectToWorld, v.normalOS);
                    if (reflection) viewNormal = mul((float3x3)_HHMeshReflectMatrix, viewNormal);
                    float toward = dot(viewNormal, UNITY_MATRIX_V[2].xyz);
                    float minT = role == 1 ? _HHFigureFaceMinT.x
                               : role == 2 ? _HHFigureFaceMinT.y
                               : role == 3 ? _HHFigureFaceMinT.z
                               : role == 4 ? _HHFigureFaceMinT.w : 0.0;
                    // RIG 10'S MARKS (the rig 10 intake): a point mark culls by its own turn band as
                    // well, "if (hh < AZFLOOR || -ny/hh <= f.az) continue": its normal, laid flat on the
                    // ground, must point within the band of the way to the camera, laid flat the same
                    // way. The figure's up is its frame's z, as in the rig. Every rig 9 def writes
                    // _HHFigureFaceParams.z = 0, and every face but a mark carries w = 0: neither asks.
                    bool outOfBand = false;
                    if (_HHFigureFaceParams.z > 0.0 && v.faceAttr.w > 0.0)
                    {
                        float3 up = normalize(mul((float3x3)unity_ObjectToWorld, float3(0.0, 0.0, 1.0)));
                        float3 wnr = mul((float3x3)unity_ObjectToWorld, v.normalOS);
                        float3 flatN = wnr - dot(wnr, up) * up;
                        float3 flatV = UNITY_MATRIX_V[2].xyz - dot(UNITY_MATRIX_V[2].xyz, up) * up;
                        float hh = length(flatN);
                        float hv = length(flatV);
                        outOfBand = hh < _HHFigureFaceParams.z || hv <= 0.0
                                 || dot(flatN, flatV) / (hh * hv) <= v.faceAttr.w;
                    }
                    if (!shown || toward <= max(_HHFigureFaceParams.x, minT) || outOfBand)
                    {
                        o.positionCS = float4(2.0, 2.0, 2.0, 1.0);
                    }
                    else if (v.faceAttr.z > 0.5 && _HHFigureHead.w > 0.5)
                    {
                        // THE HEAD SNAP: the head's faces move together by the screen offset that puts
                        // the head's mid point on a pixel centre, round(s − 0.5) + 0.5 − s, which is
                        // floor(s) + 0.5 − s. Screen only: depth, tone and the cull above are the
                        // unsnapped face's, as in the rig. The facet targets are the camera target's
                        // size, which is _ScreenParams; which way the target's rows run does not
                        // matter, because a whole number of rows minus a pixel centre is a pixel centre.
                        float3 head = mul(unity_ObjectToWorld, float4(_HHFigureHead.xyz, 1.0)).xyz;
                        if (reflection) head = HHMeshReflectPoint(head);
                        float4 hc = TransformWorldToHClip(head);
                        float2 size = reflection ? _HHMeshReflectSize.xy : _ScreenParams.xy;
                        float2 px = (hc.xy / hc.w * 0.5 + 0.5) * size;
                        o.positionCS.xy += (floor(px) + 0.5 - px) * (2.0 / size) * o.positionCS.w;
                    }
                }
#endif
                return o;
            }

#ifdef HH_LEVEL_GATE
            // ONE tag, both halves of ADR 0038's swap (question B) — and the owner's cutaway.
            //   _HHLevelShown == 0 : the shipped picture. Interior faces (if any exist at
            //                        all) are off; nothing else is touched.
            //   _HHLevelShown == k : you are inside level k. The hull's own faces that
            //                        belong to level k are culled (the house you are inside
            //                        of), level k's room is drawn, every other level's room
            //                        is off. Exactly one of the two, per pixel, by
            //                        construction rather than by sorting.
            // The BACK-facing test on interior geometry is the rig's hand-written "THE CUT"
            // (near walls culled, far walls kept) falling out of the geometry for free, at
            // every heading instead of at eight.
            //
            // TWO LEVELS THIS CAN NEVER BE ASKED FOR, and both are structural rather than
            // policed here. `hull` (the exterior silhouette) is id 0 on every rig in the kit,
            // and 0 is the same value as "gate off" — so the shell can never be cut away and
            // the room always shows INSIDE her own outline, which is the whole of what
            // "cutaway" means. `rigging` (arch, aerials, gantry, masts, derricks) is id 5, and
            // 5 is outside the 1..4 band a walkable level ever occupies — so a cut can never
            // take a spar with the room it happens to stand over. Neither fact is transcribed
            // into C#: the rigs publish the ids and the bake carries them.
            //
            // ⚠️ THE SWAP ALONE IS NOT ENOUGH, once room geometry exists. Culling the house
            // does not cull the hull's own near TOPSIDES, which in a ¾ view stand between the
            // camera and a cabin sole; the spike measured a revealed room surviving at only
            // 20.3% because of them. The lever is already in the mesh — UV0.z, the rig's own
            // per-face `db`, subtracted from clip depth in vert() above — and setting it on
            // the room to the hull's bounding-sphere diameter took the same room to 97.6%.
            // Recorded here because the next person to add the shell will meet it.
            // ⭐ THE ROOM'S PROCEDURAL SURFACE — boatInteriorRig.js's plankTex / boardTex /
            // quiltTex, transcribed. paint() does `if (tex && uv) fi += tex(uu, vv)`, shifting the
            // ramp index by a small INTEGER; because the shift is an integer, adding it to `idx`
            // after the dither is exactly equivalent to adding it to `fidx` before, and leaves the
            // Bayer term untouched. Measured coverage: 28.6% of the lobster's wheelhouse faces and
            // 63.4% of her cuddy carry one, so this is most of a berth space's surface, not a
            // garnish.
            //
            // ⚠️⚠️ THE RIG'S PER-PLANK HASH IS DEAD CODE, AND THIS TRANSCRIBES WHAT IT DOES, NOT
            // WHAT IT MEANT. plankTex and quiltTex both branch on `hash2(...) < 0.5`, intending a
            // per-plank / per-cell coin flip. hash2 ends with `((h ^ (h >> 16)) >>> 0) / 4294967296`
            // — and in JS `>>` coerces to int32 and sign-extends, so bit 31 of `h ^ (h >> 16)` is
            // ALWAYS the sign bit xored with itself, i.e. always 0. The value can therefore never
            // reach 0.5. Measured in the repo's own V8 over a in [-40,40] x b in [-20,20]: 3321 of
            // 3321 samples below 0.5, max 0.49996. So the hash branch never fires, plankTex never
            // returns -1 and quiltTex never returns +1 — in the SPRITE path too.
            //
            // Transcribing the intent instead would make the mesh disagree with the shipped sheets
            // on every plank, which is the opposite of parity. If the art director fixes hash2, both
            // paths move together and this comment is the note that says where to look. Reported
            // upstream rather than fixed here: the sprite art is shipped and this is not our file.
            //
            // ⭐ WHERE EACH NUMBER BELOW CAME FROM, because nothing pixel-exact can guard this: the
            // dith gap makes sheet-parity impossible for the fit-out by design, so the owner's eye
            // is the only end-to-end check and it should know what it is confirming.
            //   - The PERIOD is PROBED, per face, off the rig's own closure at bake time
            //     (BoatInteriorGeometryExtractor.periodOf) — never scraped from a call site.
            //   - The groove half-widths (0.022 / 0.026 / 0.030) and the shift magnitudes are
            //     TRANSCRIBED from the rig's source, which is the only place they exist.
            //   - The dead hash branch is PROBED, not assumed (3321/3321 samples below 0.5).
            // InteriorTexTranscriptionTests pins all of it by evaluating the rig's own three
            // functions over a grid and comparing against this logic, so a transcription slip is a
            // red test rather than something only an eye could catch.
            float HHInteriorTex(float2 kp, float2 uv)
            {
                int kind = (int)round(kp.x);
                if (kind == 0) return 0.0;
                float p = kp.y;
                if (p <= 0.0) return 0.0;

                // JS `((x % p) + p) % p` — a true positive modulo, since JS % keeps the dividend's
                // sign and a room's uv crosses zero.
                if (kind == 1)              // plankTex(p): a groove every p in V
                    return (uv.y - p * floor(uv.y / p)) < 0.022 ? -2.0 : 0.0;
                if (kind == 2)              // boardTex(p): a groove every p in U
                    return (uv.x - p * floor(uv.x / p)) < 0.026 ? -1.0 : 0.0;
                                            // quiltTex(): a 0.20 grid, grooves on both axes
                float fu = uv.x - p * floor(uv.x / p);
                float fv = uv.y - p * floor(uv.y / p);
                return (fu < 0.030 || fv < 0.030) ? -1.0 : 0.0;
            }

            #include "Include/HullLevelGate.hlsl"
            bool HHLevelDiscards(float4 lvl)
            {
                return HHDiscardHullLevel(lvl, _HHLevelShown, _HHLiftLevels, _HHShownRoles, _HHRoleLiftMasks);
            }
#endif

            Varyings vert (Attributes v) { return HHFacetVertex(v, false); }
            Varyings vertReflection (Attributes v) { return HHFacetVertex(v, true); }

            FragOut HHFacetFragment (Varyings i, bool reflection)
            {
#ifdef HH_LEVEL_GATE
                if (reflection ? i.lvl.y > 0.5 : HHLevelDiscards(i.lvl)) discard;
#endif
#ifdef HH_FIGURE
                bool hhUnder = _HHFigureWater.x > 0.5 && i.figureUp < _HHFigureWater.y;
                if (hhUnder && (reflection || _HHFigureWaterLook.y < 0.5)) discard;
                if (reflection && !HHMeshReflectFigureCutKeeps(i.reflectionHeight)) discard;
#endif
#ifndef HH_FIGURE
#ifdef HH_FLAT_SEA_CUT
                if (!reflection && dot(_HullFlatSeaCut.xyz, _HullFlatSeaCut.xyz) > 0.25 && i.hullUp < _HullFlatSeaCut.w) discard;
#endif
                // The caustic veins' painted reads take the sea's explicit gradients (CausticPattern.hlsl),
                // taken here, ahead of every branch, from the unsnapped caustic point.
                hhWorldDx = ddx(i.causticPoint.xy);
                hhWorldDy = ddy(i.causticPoint.xy);
#endif
                // The hull-cell pixel this fragment lands on, derived from WORLD position: the
                // rig's screen grid is just world metres times PPU with y down and the pivot as
                // origin. Locked to the hull, immune to render-target conventions.
                float2 cellF = float2(
                    (i.wpos.x - _HullOrigin.x) * _PixelsPerMetre + _PivotPx.x,
                    _PivotPx.y - (i.wpos.y - _HullOrigin.y) * _PixelsPerMetre);
                int2 cell = int2(floor(cellF));
                // THE RAGGED ENDS (HullReflection.hlsl): while on, every reflection fragment, a
                // blocker included, carries its hull cell in the key colour for the resolve to
                // measure its row's end by. Off: the keyline colour (and black on a blocker), as before.
                bool hhEnds = reflection && _HHMeshReflectEnds.w > 0.5;
                float3 hhBlockerKey = hhEnds ? HHMeshReflectCellKey(cell) : float3(0, 0, 0);
                if (reflection && i.reflectionHeight < 0)
                {
                    FragOut blocker;
                    blocker.facet = 0;
                    blocker.dark = 0;
                    blocker.key = float4(0, 0, 0, HH_MESH_BLOCKER);
                    blocker.key.rgb = hhBlockerKey;
                    blocker.depth = i.reflectionDepth;
                    return blocker;
                }
                float bay = _Bayer[cell.x & 3][cell.y & 3];
                // THE REFLECTION THINS WITH DEPTH below the line, on her own cell grid: in horizontal
                // streaks along each pixel row (or her ordered dither with streaks off), a crisp pixel
                // pattern, never a blur. A thinned fragment is a BLOCKER, not a hole, so the mirrored
                // geometry behind it cannot show through. Fade off (y = 0): never taken, every
                // fragment as before.
                if (reflection && _HHMeshReflectFade.y > 0.0 &&
                    HHMeshReflectFadeKeep(i.reflectionHeight) <= HHMeshReflectFadeThreshold(cell, bay))
                {
                    FragOut thinned;
                    thinned.facet = 0;
                    thinned.dark = 0;
                    thinned.key = float4(0, 0, 0, HH_MESH_BLOCKER);
                    thinned.key.rgb = hhBlockerKey;
                    thinned.depth = i.reflectionDepth;
                    return thinned;
                }

                int m    = (int)round(i.mat);
#ifdef HH_FIGURE
                // THE V9 TONE (kit rule 6): the shade index rounded half UP — JavaScript's Math.round,
                // floor(x + 0.5), kit rule 7 — clamped into the material's four-tone window, offset,
                // then clamped into its ramp. No Bayer compare: the kit has none, and `bay` above goes
                // unread in this variant.
                float fidx = i.fidx;
                int len  = (int)_RampMetaFigure[m].x;
                int off  = (int)_RampMetaFigure[m].y;
                int lo   = (int)_RampMetaFigure[m].z;
                int hi   = (int)_RampMetaFigure[m].w;
                // ==== TWIN A (begin): the v9 tone (kit rule 6), VERBATIM in IsoFacetFigureTone.cs (Tone) ====
                int idx = clamp(clamp((int)floor(fidx + 0.5), lo, hi) + off, 0, len - 1);
                // ==== TWIN A (end) ====
#else
#ifdef HH_LEVEL_GATE
                // Which table this face reads from. lvl.y is the bake's own per-face interior
                // flag and the fragment has already used it once, in HHLevelDiscards — this is
                // the same bit asked a second time, not a new mechanism and not a new channel.
                bool hhInterior = i.lvl.y > 0.5;
                int len  = (int)(hhInterior ? _RampMetaInterior[m].x : _RampMeta[m].x);
                int off  = (int)(hhInterior ? _RampMetaInterior[m].y : _RampMeta[m].y);
                float dith = hhInterior ? _RampMetaInterior[m].z : _RampMeta[m].z;
#else
                int len  = (int)_RampMeta[m].x;
                int off  = (int)_RampMeta[m].y;
                float dith = _RampMeta[m].z;
#endif
                // Writers pack 1 for full Bayer and 0 for flat; Pack() defaults to 1 when a setup has no weights.
                float thr = dith == 1.0 ? bay : (dith <= 0.0 ? 0.5 : 0.5 + (bay - 0.5) * dith);
                // A fitting's mirror image takes the nearest tone, undithered (HullReflection.hlsl).
                if (reflection && _HHMeshReflectFlatTone > 0.5) thr = 0.5;
                float fbase = floor(i.fidx);
                int idx = (int)fbase + ((i.fidx - fbase) > thr ? 1 : 0) + off;
#ifdef HH_LEVEL_GATE
                // Integer shift, so this is the rig's `fi += tex(u,v)` moved to the other side of
                // the dither compare without changing it: floor(f + k) == floor(f) + k and the
                // fractional part is untouched. Zero on every hull face — the attribute is zero
                // there — so no hull pixel changes.
                if (hhInterior) idx += (int)HHInteriorTex(i.texKp, i.texUv);
#endif
                idx = clamp(idx, 0, len - 1);
#endif

                // WHICH OF THIS HULL'S IDS THIS PIXEL CARRIES. Camera looks along +Z, so a SMALLER
                // depth is nearer: hull geometry in front of a figure standing on the deck takes a
                // FORE id and is composed over them. Strictly less-than, so the very planking under
                // their feet (same depth) stays behind them.
                //
                // The band is a COUNT of the occupants this pixel is in front of (see the header),
                // so the slots need no ordering and the loop is order-free. The whole thing hangs
                // off one uniform that is 0 for every hull with nobody aboard, which is nearly all
                // of them nearly all of the time (rule 7); an unclaimed slot inside the loop costs
                // exactly one compare that fails. Bound is a compile-time constant, so this unrolls
                // without the [unroll] this file's cautions forbid over runtime bounds.
                float hullId = _HullId;
                if (_DeckOccupantCount > 0.5)
                {
                    int band = 0;
                    for (int k = 0; k < HH_DECK_OCCUPANT_SLOTS; k++)
                    {
                        if (_DeckOccupant[k].w > 0.5 && i.wpos.z < _DeckOccupant[k].x) band++;
                    }
                    // Band m takes the m-th id of the reserved block. 1/255 per step because every
                    // id in this channel is already divided by 255.
                    if (band > 0) hullId = _HullIdFore + (band - 1) * (1.0 / 255.0);
                }

                FragOut o;
#ifdef HH_LEVEL_GATE
                o.facet = float4(hhInterior ? _RampTexInterior.Load(int3(idx, m, 0)).rgb
                                            : _RampTex.Load(int3(idx, m, 0)).rgb, hullId);
                o.dark  = float4(hhInterior ? _DarkRampTexInterior.Load(int3(idx, m, 0)).rgb
                                            : _DarkRampTex.Load(int3(idx, m, 0)).rgb, 1.0);
#elif defined(HH_FIGURE)
                o.facet = float4(_RampTex.Load(int3(idx, m + (int)_HHFigurePaletteRows.x, 0)).rgb, hullId);
                // THE INK FLAG. While rig 9's ink is live the renderer binds the one-step-down ramp
                // here (paint's "stp[i]--") and this alpha reads 0, which is how the resolve knows the
                // pixel is a figure's and inks it by the rig's rules. Every hull writes 1, as before.
                // A figure inked without its keyline ring (rig 10, K4) reads 0.25: the resolve gives
                // it the figure's edge and no ring.
                o.dark  = float4(_DarkRampTex.Load(int3(idx, m + (int)_HHFigurePaletteRows.y, 0)).rgb, 1.0 - _HHFigureInkOn);
                // THE SEA ON HIM, its look: under the line tinted and dimmed toward the sea, and a pale
                // foam band fading up from the line. Colour only; the alpha ids are untouched.
                if (_HHFigureWater.x > 0.5)
                {
                    if (hhUnder)
                    {
                        float keep = 1.0 - _HHFigureWaterLook.x;
                        o.facet.rgb = lerp(o.facet.rgb, _HHFigureWaterTint.rgb, _HHFigureWaterTint.a) * keep;
                        o.dark.rgb  = lerp(o.dark.rgb,  _HHFigureWaterTint.rgb, _HHFigureWaterTint.a) * keep;
                    }
                    else if (_HHFigureWater.z > 0.0 && i.figureUp < _HHFigureWater.y + _HHFigureWater.z)
                    {
                        float foam = _HHFigureWater.w * (1.0 - (i.figureUp - _HHFigureWater.y) / _HHFigureWater.z);
                        o.facet.rgb = lerp(o.facet.rgb, float3(1, 1, 1), foam);
                        o.dark.rgb  = lerp(o.dark.rgb,  float3(1, 1, 1), foam);
                    }
                }
#else
                o.facet = float4(_RampTex.Load(int3(idx, m, 0)).rgb, hullId);
                o.dark  = float4(_DarkRampTex.Load(int3(idx, m, 0)).rgb, 1.0);
#endif
                o.key   = float4(hhEnds ? HHMeshReflectCellKey(cell) : _KeyColor.rgb, 1.0);
#ifndef HH_FIGURE
                if (_FoliageSnow > 0 && _SnowSurface > 0 && i.snowUp > lerp(1, _SnowSurfaces.w, _FoliageSnow))
                {
                    o.facet.rgb = lerp(o.facet.rgb, _SnowMiddle.rgb, _SnowSurfaces.x);
                    o.dark.rgb = lerp(o.dark.rgb, _SnowShade.rgb, _SnowSurfaces.x);
                }
                // Only the ordinary facet draw receives the band; reflected packets keep their original art.
                if (!reflection && _HHHullCausticSettings.z > 0.5)
                {
                    float causticWeight = HHHullCausticWeight(i.causticPoint.z, i.causticFace,
                        _HHHullCausticSettings, _SunElevation, _DayNightTint.rgb,
                        _CausticDayGate, _Chop, _CausticAmount, _HHHullCausticOptics,
                        _SunDir.xy, _HHHullCausticBearing.z, _ShadowStrength, _HHHullCausticIrradiance.xy);
                    [branch]
                    if (causticWeight > 0.0)
                    {
                        float veins = HHCausticVeins(i.causticPoint.xy, _Time.y, _HHHullCausticPainted,
                            TEXTURE2D_ARGS(_CausticTex, sampler_CausticTex));
                        // PR 1: the five field inputs are flat. No local sea sampling is reproduced here.
                        float pattern = HHCausticPattern(veins, 0, 0, 0, 0, 0, _CausticCurvatureStep,
                            _CausticCurvatureGain, _CausticCurvatureBlend, _HHHullCausticEnvelope);
                        // Hull alpha stays in [0.5,1], above the figure classifier. Keep resolved RGB
                        // unchanged for the legacy reflection; the main overlay applies this weight.
                        o.dark.a = HHHullCausticEncodeAlpha(_HHHullCausticPreGain, pattern, causticWeight);
                    }
                }
#endif
                o.depth = reflection ? i.reflectionDepth : i.wpos.z;
                return o;
            }

            FragOut frag (Varyings i) { return HHFacetFragment(i, false); }
            FragOut fragReflection (Varyings i) { return HHFacetFragment(i, true); }

            // ---- the INTERIOR GUARD (ADR 0023: the per-face interior mask) -------------------
            // Rides the SAME vert() above, so it occupies the same pixels with the same depth.
            // Its one job is to answer, per pixel, "is the nearest hull surface here an open
            // interior?" — resolved by the ordinary z-test into the guard pass's OWN depth
            // buffer, which is why no stencil is needed and why the facet pass is untouched.
            struct GuardVaryings
            {
                float4 positionCS : SV_POSITION;
                nointerpolation float interior : TEXCOORD0;
#ifdef HH_LEVEL_GATE
                nointerpolation float4 lvl : TEXCOORD1;   // see HHLevelDiscards
#endif
#ifdef HH_FIGURE
                float figureUp : TEXCOORD1;               // see _HHFigureWater
#endif
            };

            GuardVaryings vertGuard (Attributes v)
            {
                GuardVaryings o;
#ifdef HH_LEVEL_GATE
                Varyings f = vert(v);
                o.positionCS = f.positionCS;
                o.lvl = f.lvl;
#elif defined(HH_FIGURE)
                Varyings f = vert(v);
                o.positionCS = f.positionCS;
                o.figureUp = f.figureUp;
#else
                o.positionCS = vert(v).positionCS;
#endif

                // attrs.w is the PER-SIDE interior code (RigMeshInteriorClassifier.ClassifySides):
                //   0 = exterior both sides   1 = interior both sides
                //   2 = interior when the camera renders the FRONT (the side the face normal
                //       points toward)        3 = interior when it renders the BACK
                // Which side is being rendered comes from the SAME stored normal the bake labelled
                // the sides with — never from SV_IsFrontFace, whose winding convention would have
                // to survive the object matrix's deliberate reflection (det −1) and the rigs'
                // shared-winding mirror twins. Orthogonal maps preserve dot products, so
                // sign(dot(worldNormal, towardCamera)) here equals sign(dot(normalOS, eyeOS)),
                // the exact quantity the classifier sorted sides by. The third row of the view
                // matrix is the world-space toward-camera axis. A face edge-on to the camera
                // (dot 0) rasterises no pixels, so its tie-break never shows.
                float3 wn = mul((float3x3)unity_ObjectToWorld, v.normalOS);
                bool front = dot(wn, UNITY_MATRIX_V[2].xyz) >= 0.0;
                int code = (int)round(v.attrs.w);
                bool interior = code == 1 || code == (front ? 2 : 3);
#ifdef HH_LEVEL_GATE
                // A ROOM face (ADR 0041, UV1.y = 1) is inside the cabin by construction, and is only
                // drawn while its level is shown. The bake appends the room after the classifier has
                // run, so its side code is 0, and without this the sea drew on the cabin's lining
                // below the waterline. The caustic path above has always read the flag the same way.
                interior = interior || v.levelTag.y > 0.5;
#endif
#ifdef HH_FIGURE
                interior = interior || _HHFigureAboard > 0.5;
#endif
                o.interior = interior ? 1.0 : 0.0;
                return o;
            }

            float fragGuard (GuardVaryings i) : SV_Target
            {
#ifdef HH_LEVEL_GATE
                if (HHLevelDiscards(i.lvl)) discard;
#endif
#ifdef HH_FIGURE
                if (_HHFigureWater.x > 0.5 && i.figureUp < _HHFigureWater.y && _HHFigureWaterLook.y < 0.5) discard;
#endif
                return i.interior;
            }
        ENDHLSL

        Pass
        {
            Name "HHHullFacet"
            // Drawn ONLY by IsoFacetHullFeature's renderer list — see the header comment.
            Tags { "LightMode" = "HHHullFacet" }

            Cull Off            // the rig z-buffers everything; it never backface-culls
            ZWrite On
            ZTest LEqual
            Blend Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ HH_FLAT_SEA_CUT
            ENDHLSL
        }

        // The interior guard. Recorded by IsoFacetHullFeature ONLY while a displaced sea is live
        // and the mask is enabled; its single-channel output is published as _HHHullGuardTex and
        // the displaced water's fragment discards against it. Same state as the facet pass (so the
        // same fragments survive), ColorMask R because the target is R8.
        Pass
        {
            Name "HHHullGuard"
            Tags { "LightMode" = "HHHullGuard" }

            Cull Off
            ZWrite On
            ZTest LEqual
            Blend Off
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vertGuard
            #pragma fragment fragGuard
            ENDHLSL
        }
        Pass
        {
            Name "HHHullMeshReflection"
            Tags { "LightMode" = "HHHullMeshReflection" }
            Cull Off
            ZWrite On
            ZTest LEqual
            Blend Off
            HLSLPROGRAM
            #pragma vertex vertReflection
            #pragma fragment fragReflection
            ENDHLSL
        }

    }
}
