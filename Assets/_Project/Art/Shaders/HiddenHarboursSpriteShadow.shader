// HiddenHarboursSpriteShadow.shader — the stylized PROJECTED SPRITE SHADOW (PR 2, ADR 0013 §"Projected shadows").
//
// Draws a flat, dark, semi-transparent SILHOUETTE of a caster's sprite, SHEARED + LENGTH-SCALED in the VERTEX
// stage so it rakes away from the sun along the ground plane: long WEST at dawn, a short NORTHWARD stub at noon,
// long EAST at dusk — the player "reads the time from their shadow" (P1 "The Sea Has Moods"). This is the
// ADR-preferred stylized approach over URP's ShadowCaster2D: one extra sprite draw, pixel-snappable, no lights,
// no per-sprite Sprite-Lit migration.
//
// The shear is driven by the globals the DayNightController already publishes — no new wiring:
//   _SunDir        (xy, ground-plane direction TOWARD the sun; the shadow runs the OTHER way)
//   _SunElevation  (1 noon .. 0 horizon .. <=0 night; shorter shadow as the sun climbs)
// and by per-renderer tunables the SpriteShadow component pushes via a MaterialPropertyBlock (so every caster
// shares this ONE material — GPU-instance / batch friendly, CLAUDE.md rule 7):
//   _ShadowColor   (the flat dark colour, .a = the already-computed ShadowStrength*maxAlpha)
//   _ShadowDir     (xy, the ground-plane direction the shadow runs — away from the sun; from the component so
//                   the south-bias / noon-lift tuning is honoured, falls back to -_SunDir if unset)
//   _ShadowLen     (the shear distance, in the sprite's OWN local-Y units: how far ONE CASTER HEIGHT above the
//                   pivot is pushed along _ShadowDir; 0 = upright/none. The component bakes the height*length.)
//   _ShadowUV      (xy, the AFFINE MAP uv.y -> "height above the caster's PIVOT, in caster heights"; see below)
//   _EdgeSoftness  (0 = crisp pixel silhouette, up to 1 = feather the alpha toward the silhouette edge)
//
// ⚠️ THE SHEAR ANCHORS AT THE CASTER'S PIVOT, AND uv.y IS NOT THAT PIVOT. A projected shadow is anchored where
// the caster MEETS THE GROUND — its pivot, which is the feet by contract across every rig family (ADR 0026:
// trees pin the pivot at the TRUNK FOOT, characters at (0.5, GroundInsetPx/cellH), shrubs and shore plants at
// the root crown). This shader used to shear by `saturate(uv.y)`, which anchors at uv.y == 0 instead, and that
// is wrong TWICE over:
//   1. uv.y == 0 is the bottom of the sprite's CELL, not its pivot. Every rig family carries rows underneath
//      the pivot (a tree's near-root flare, a character's 10 px ground inset), so the silhouette's feet were
//      pushed off the caster's feet by len * pivotFraction.
//   2. uv IS TEXTURE SPACE, NOT CELL SPACE. Every caster in production is a sliced sheet (spriteMode 2), so a
//      cell sitting on row 3 of a 4-row shrub sheet has uv.y in [0.75, 1.0] — the shear barely varied across
//      the sprite and displaced the whole silhouette by ~0.79 of the full rake. Measured on the committed
//      geometry: up to 15.0 m on a BeakedHazelnut, 12.8 m on the fisher's iso skin.
// So the component now publishes the exact affine map from THIS sprite's uv.y to height-above-pivot:
//      upFrac = uv.y * _ShadowUV.x + _ShadowUV.y      (0 AT THE PIVOT, 1 one caster-height above it)
// derived from the sprite's own rect / pivot / sheet height / PPU. It is exact for FullRect AND Tight meshes
// (the trees are Tight) because it only inverts the sprite's texture mapping, which both share. A caster whose
// pivot IS its cell-bottom-centre AND whose sprite fills its texture gets _ShadowUV = (1, 0) — i.e. upFrac ==
// uv.y, byte-for-byte the old path. That is the negative control, and it is what the tests' fixtures are.
//
// ================================================================================================
// 🔴 ONE SHADE PER PIXEL (tree shading PR 2) — the STENCIL, and why it is render STATE and not a dial
// ================================================================================================
// Two shadows crossing used to darken the ground TWICE: alpha-over alpha-over, so a crossing read at
// 1-(1-a)^2 against a single shadow's a. Measured on the St Peters wood at 07:00, wind frozen: 7.5% of
// the frame was carrying more than twice a single shadow's darkening, which is what makes a stand's
// floor read as a patchwork of blots rather than as shade.
//
// The fix is a stencil: the FIRST shadow to reach a pixel writes 1 and draws; every later one fails the
// NotEqual test and is discarded. The ground gets one shade whoever casts it, per-caster sorting is
// untouched, and it costs a stencil test — no new pass, no buffer, no pooling.
//
// ⚠️ IT MUST BE STATE, NOT A PROPERTY BLOCK VALUE. A MaterialPropertyBlock can only feed shader
// UNIFORMS; it cannot change render state, so "stacking on/off" could never have been a per-renderer or
// per-profile dial without writing the shared material asset at runtime — which in the editor dirties
// the .mat on disk (the trap that once re-tuned Water.mat). So the stencil ships ON in the material and
// the three [HideInInspector] properties below are the escape hatch: a SECOND material with
// _StencilComp = 8 (Always) reproduces the old stacking exactly, which is what the PR's before/after
// plate is rendered with.
//
// ⚠️ THE PROJECT USES THE STENCIL NOWHERE ELSE — verified across every shader, and there is no
// SpriteMask in any scene (URP's own mask path is the other stencil consumer in a 2D project). The
// camera clears depth+stencil each frame, so the claim never outlives the frame that made it.
//
// ================================================================================================
// 🔴 GROUND CONTACT — the same material, drawing the shade a crown throws STRAIGHT DOWN
// ================================================================================================
// A sheared silhouette cannot draw it: at noon the shear is short and runs NORTH, so the trunk foot —
// the one place you are certainly under the tree — is left in full sun. _GroundContact switches this
// shader to a soft radial pool instead of a sprite silhouette, with no shear. The ELLIPSE is made by
// the component scaling the quad (x = 2r, y = 2r x 0.6428, the ground-plane squash), so nothing here
// needs to know about the camera. It writes the same stencil as the cast shadow, so a crown's pool and
// its own rake meet without doubling.
//
// ================================================================================================
// 🔴 THE SCREEN-SPACE SHADE ARM — how a RECEIVER comes to read shaded (_ScreenShade)
// ================================================================================================
// The two arms differ in ONE thing: where the shade lands in the compositing ladder, and therefore
// what it is allowed to darken.
//
//   _ScreenShade 0  (LEGACY, shipped) — Blend SrcAlpha OneMinusSrcAlpha, sorted one order UNDER the
//     caster. The shade is a dark sprite IN the world sort, so anything standing in it draws OVER it
//     at full brightness. The ground reads shaded; a fisher standing on that ground does not. That is
//     not a tuning shortfall, it is what a world-sorted dark sprite IS.
//
//   _ScreenShade 1  (the SunShade band — SortingBands.SunShade / SunShadePool) —
//     Blend Zero SrcColor, sorted ABOVE every world sprite and BELOW the lamps' additive glow. The
//     fragment outputs lerp(1, tint, a) and the frame is MULTIPLIED down, so whatever occupies the
//     pixel loses the same fraction: the ground, the fisher standing on it, a mesh hull moored in it.
//     This is LampShadowSystem's rung (ADR 0016, lights PR B) applied to the sun — the sun path never
//     needed it before, because nobody had asked the sun for a shaded receiver.
//
// THE COST, STATED: a screen-space multiply darkens whatever occupies that pixel, INCLUDING
// something that is above the shade in the world rather than standing in it — a boat's upper works, a
// roof edge, a gull. The lamp system already accepts exactly this cost. It is the owner's trade to
// weigh against today's cost (nothing standing in a sun shadow is EVER shaded), which is why the arm
// ships OFF and the profile carries the switch.
//
// A CASTER IS NEVER DARKENED BY ITS OWN CAST SILHOUETTE. Sorted under its caster the legacy arm got
// that for free; at the ceiling the shade would otherwise lie on the caster's own image and a tree
// would wear its own crown at noon. So the shade arm discards on the caster's own opaque pixels — the
// same rule HiddenHarboursLampShadow.shader states as "a shadow never darkens ITS OWN CASTER", here
// done in uv space: this fragment's own texel is IN.uv, the CASTER's texel at the same screen point is
// IN.uv + shearUV (the shear, converted to uv by _ShadowUVPerUnit = ppu / texture size), less the
// caster's FOOT OFFSET (_ShadowUVPerUnit.z): a flying gull is drawn its altitude ABOVE its shadow's
// anchor, and testing it as if it stood there cut its shadow down to a rim and two wingtips. The
// GROUND-CONTACT pool takes no such exclusion, deliberately: it is shade lying flat on the ground at
// the feet, and the trunk foot standing in it is the one place that is certainly under the crown.
//
// THE ARM IS MATERIAL STATE, NOT A KEYWORD AND NOT A PROPERTY BLOCK VALUE. Blend mode is render
// state — a MaterialPropertyBlock feeds uniforms only (the same wall the stencil hit above) — so the
// arm is two SHIPPED MATERIALS on this one shader: Resources/SpriteShadow.mat (alpha over) and
// Resources/SpriteShadowShade.mat (multiply), with Blend [_SrcBlend] [_DstBlend] read per material.
// Material FLOATS rather than a shader keyword also means there is no variant for the stripper to
// drop out of a player build — the trap a runtime-built material walks into when a keyword is
// declared shader_feature rather than multi_compile.
//
// Visual-only: drives no sim, saves nothing (rule 5). Force-compiled by WaterShaderCompileGuardTests via the
// shipped Resources/SpriteShadow.mat (the magenta guard scans every project material) — a break fails CI RED.
Shader "HiddenHarbours/SpriteShadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (caster)", 2D) = "white" {}
        _ShadowColor  ("Shadow color (a = strength*maxAlpha)", Color) = (0, 0, 0, 0.45)
        _ShadowDir    ("Shadow direction (xy, away from sun)", Vector) = (-1, 0, 0, 0)
        _ShadowLen    ("Shear length (local-Y units)", Float) = 0
        // PUBLISHED per renderer by SpriteShadow, never tuned: the affine map uv.y -> height above the caster's
        // PIVOT in caster heights. Hidden because there is nothing here for the owner to set. The default is the
        // IDENTITY map (1, 0), which reproduces the old raw-uv.y shear exactly — so a material drawn with no
        // property block (an inspector preview) looks as it always did rather than collapsing to no shear.
        [HideInInspector] _ShadowUV ("Pivot map (xy, published per renderer)", Vector) = (1, 0, 0, 0)
        _EdgeSoftness ("Edge softness (0..1)", Range(0,1)) = 0
        // GROUND CONTACT: 0 = draw the caster's sheared silhouette (the cast shadow); > 0 = draw a soft
        // radial pool with NO shear, this value being its edge softness as a fraction of the radius. Per
        // RENDERER through the property block, because one caster draws both.
        [HideInInspector] _GroundContact ("Ground contact mode (0 = silhouette, >0 = pool softness)", Float) = 0
        // TRUNK FOOT: 0 = off; > 0 = draw this renderer as the narrow shade at a trunk's foot (the pool child
        // takes this mode instead of the round pool). The shape is read from the CASTER's own sheet (_FootTex):
        // the opaque columns a few pixels up from its pivot are the trunk, and the shade is those columns,
        // widened a little, in a short band at the foot, dragged toward the shadow side. Never a disc.
        [HideInInspector] _FootShade ("Trunk foot mode (0 = off, >0 = on)", Float) = 0
        [HideInInspector] _FootTex ("Caster sheet for the trunk foot (published per renderer)", 2D) = "white" {}
        // xy = this quad's world size (m), zw = the caster's pivot in sheet uv.
        [HideInInspector] _FootMap ("Trunk foot quad size and caster pivot uv", Vector) = (1, 1, 0.5, 0)
        // x = sheet uv per metre (signed for a flipped caster), y = sheet uv per metre up, z = the sample row's
        // height above the pivot (m), w = the art grid (pixels per metre).
        [HideInInspector] _FootUV ("Trunk foot uv per metre, sample height, grid", Vector) = (1, 1, 0.125, 32)
        // x = reach in front of the foot (m), y = reach behind it, z = spread past the trunk each side,
        // w = how far it is dragged toward the shadow side.
        [HideInInspector] _FootShape ("Trunk foot front, back, spread, lean (m)", Vector) = (0.0625, 0.09375, 0.125, 0.375)
        // PUBLISHED per renderer beside _ShadowUV: uv per OBJECT unit (ppu / texture size), which is what
        // converts the vertex shear back into texture space so the shade arm can find the caster's own
        // texel under this fragment. The default (1,1) is the unit-square case.
        [HideInInspector] _ShadowUVPerUnit ("uv per object unit (published per renderer)", Vector) = (1, 1, 0, 0)
        // The caster's own CELL on its sheet in uv (xMin, yMin, xMax, yMax): the self lookup only counts a
        // texel inside it. The default is the whole sheet, the bound the lookup always had.
        [HideInInspector] _ShadowSelfRect ("caster cell uv rect (published per renderer)", Vector) = (0, 0, 1, 1)
        // THE CAST FLOOR, in the same caster heights as upFrac: rows of the caster's picture BELOW it cast no
        // silhouette. They receive the wall's shade just like the ground beyond them.
        // Published per renderer from SunCastFloor (a building's low entry steps drawn below its front wall). The
        // default is far below any picture, so a caster that names no floor casts exactly as it always did.
        [HideInInspector] _ShadowCastFloor ("cast floor in caster heights (published per renderer)", Float) = -1000000
        // THE ARM. 0 = a dark sprite sorted under the caster (the shipped look); 1 = a multiply composited
        // over the assembled frame in the SunShade band, which is what darkens a RECEIVER. See the header.
        [HideInInspector] _ScreenShade ("Screen-space shade arm (0 = under the caster, 1 = over the frame)", Float) = 0
        // The blend the arm needs, as material state. The defaults are the LEGACY arm, so a material that
        // states nothing renders exactly as this shader always has.
        [HideInInspector] _SrcBlend ("Src blend (5 = SrcAlpha, 0 = Zero)", Float) = 5
        [HideInInspector] _DstBlend ("Dst blend (10 = OneMinusSrcAlpha, 3 = SrcColor)", Float) = 10
        // THE STENCIL, as material state (see the header for why it cannot be a per-renderer dial).
        // Shipped 1 / NotEqual(6) / Replace(2): first shadow at a pixel wins, later ones are discarded.
        // A material with Comp = Always(8) reproduces the pre-PR stacking exactly.
        [HideInInspector] _StencilRef  ("Stencil ref", Int) = 1
        [HideInInspector] _StencilComp ("Stencil comparison", Int) = 6
        [HideInInspector] _StencilPass ("Stencil pass op", Int) = 2
        // ON OPEN WATER (ShadowOnWater): how much of this caster's shade the ripples break up, published per
        // renderer. 0 = land, and the shadow is exactly what it always was. The grid values come from the
        // owner's SpriteShadowProfile.
        [HideInInspector] _HHWaterBreak ("Water breakup (published per renderer)", Float) = 0
        [HideInInspector] _HHWaterGrid ("Water breakup grid (pixels per unit, row px, dash px)", Vector) = (32, 3, 7, 0)
        // A caster on LAND whose shade runs out over open water: (cut fraction in caster heights, water
        // alpha, breakup, on). Only the pixels the published seabed puts under the sea are touched.
        [HideInInspector] _HHWaterEdge ("Water edge for a land caster (cut, alpha, breakup, on)", Vector) = (0, 0, 0, 0)
        // A caster standing ON A HULL whose own parts may stand in front of it (DeckOccludedSprite): the
        // occupant's id range, copied by SpriteShadow from the caster's own block. Where the hull's resolved
        // picture puts one of those parts at this pixel (her wheelhouse roof, in front of a skipper standing
        // inside), the caster is hidden there, and so is his shade. 0 = not aboard, nothing is tested.
        [HideInInspector] _HHDeckOccluderId ("Deck occluder low id over 255 (published per renderer)", Float) = 0
        [HideInInspector] _HHDeckOccluderIdTop ("Deck occluder high id over 255 (published per renderer)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Include/SunReceiver.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _ShadowColor;
            float4 _ShadowDir;
            float4 _ShadowUV;      // xy = the affine map uv.y -> height above the caster's pivot
            float  _ShadowLen;
            float  _EdgeSoftness;
            float  _GroundContact;
            float4 _ShadowUVPerUnit;
            float4 _ShadowSelfRect;
            float  _ShadowCastFloor;
            float  _ScreenShade;
            float  _HHWaterBreak;
            float4 _HHWaterGrid;
            float4 _HHWaterEdge;
            float  _FootShade;
            float4 _FootMap;
            float4 _FootUV;
            float4 _FootShape;
            float4 _FootTex_ST;
            float  _HHDeckOccluderId;
            float  _HHDeckOccluderIdTop;
        CBUFFER_END
        ENDHLSL

        // Per MATERIAL, not per renderer: SrcAlpha/OneMinusSrcAlpha is the legacy arm (a dark sprite laid
        // over the world), Zero/SrcColor is the shade arm (a multiply laid over the frame).
        Blend [_SrcBlend] [_DstBlend]
        ColorMask RGB   // The calm mirror: ground cover leaves the alpha class under it alone
        Cull Off
        ZWrite Off
        ZTest LEqual

        // ONE SHADE PER PIXEL. See the header: the first shadow to reach a pixel claims it.
        // The shade owns the low seven bits only (127). The top bit (128) is the lamp pool's roof mask
        // (LitSprite _PoolMaskStencil): the shade neither reads it, so a marked roof still takes exactly one
        // shadow, nor clears it, so a shadow on a roof never lets a ground pool paint that roof.
        Stencil
        {
            Ref [_StencilRef]
            ReadMask 127
            WriteMask 127
            Comp [_StencilComp]
            Pass [_StencilPass]
        }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                // The vertex shear in UV units. Adding it to uv gives the CASTER's own texel at this
                // fragment's screen point, which is how the shade arm refuses to darken its own caster.
                // It interpolates correctly because the shear is affine in uv.y, exactly as uv is.
                float2 shearUV    : TEXCOORD1;
                // Where the shade lands in the world, for the water breakup (ShadowOnWater.hlsl).
                float2 worldXY    : TEXCOORD2;
                // How far along the shear this fragment is, in caster heights (0 at the feet).
                float  upFrac     : TEXCOORD3;
            };

            #include "Include/ShadowOnWater.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_FootTex);
            SAMPLER(sampler_FootTex);

            // Globals published by DayNightController (read-only here).
            float4 _SunDir;
            float  _SunElevation;

            float _FoliageSnow;

            // GLOBAL, bound by IsoFacetHullFeature after the keyline resolve (a 1x1 clear fallback before it
            // has ever run): every mesh hull's pixels, alpha = her id over 255. Read only by a deck caster.
            Texture2D<float4> _HHHullScreenTex;

            // The sea level and the seabed the water is drawing (WaterSurface / SeabedGlobals): globals, the
            // same height map the C# side's ShadowOnWater.IsOverWater reads, so the two cannot disagree.
            float4 _HHSeaLevelWorld;      // x = the drawn sea level (m), w = 1 when published
            TEXTURE2D(_HHSeabedTex); SAMPLER(sampler_HHSeabedTex);
            float4 _HHSeabedRect;         // xy = world min (m), zw = world size (m)
            float4 _HHSeabedRange;        // x = min elevation, y = max, w = 1 when bound

            // Open water under this world point: a bound seabed, inside its rect, below the published sea.
            bool OnOpenWater(float2 worldXY)
            {
                if (_HHSeabedRange.w < 0.5 || _HHSeaLevelWorld.w < 0.5) return false;
                float2 uv = (worldXY - _HHSeabedRect.xy) / max(_HHSeabedRect.zw, float2(1e-3, 1e-3));
                if (any(uv < 0.0) || any(uv > 1.0)) return false;
                float bed = lerp(_HHSeabedRange.x, _HHSeabedRange.y,
                                 SAMPLE_TEXTURE2D_LOD(_HHSeabedTex, sampler_HHSeabedTex, uv, 0).r);
                return bed < _HHSeaLevelWorld.x;
            }

            // ── THE TRUNK FOOT ──
            // The caster's alpha at a point given in metres from its pivot (y up), bounded by its own cell.
            half FootCasterAlpha(float2 metres)
            {
                float2 uv = _FootMap.zw + metres * _FootUV.xy;
                if (any(uv < _ShadowSelfRect.xy) || any(uv > _ShadowSelfRect.zw)) return 0.0;
                return SAMPLE_TEXTURE2D_LOD(_FootTex, sampler_FootTex, uv, 0).a;
            }

            // Is there trunk within the spread of this column: on the sample row a few pixels up the trunk, or
            // on this point's own row (the root flare at the very foot is wider than the trunk above it)?
            bool FootTrunkNear(float2 q)
            {
                float h = _FootUV.z, s = _FootShape.z;
                return FootCasterAlpha(float2(q.x, h)) > 0.5 || FootCasterAlpha(float2(q.x - s, h)) > 0.5 ||
                       FootCasterAlpha(float2(q.x + s, h)) > 0.5 || FootCasterAlpha(float2(q.x - s, q.y)) > 0.5 ||
                       FootCasterAlpha(float2(q.x + s, q.y)) > 0.5 || FootCasterAlpha(float2(q.x, q.y + s)) > 0.5;
            }

            // The un-dragged band: the trunk's columns, from a little in front of the foot to a little behind.
            bool FootBand(float2 q)
            {
                return q.y >= -_FootShape.x && q.y <= _FootShape.y && FootTrunkNear(q);
            }
            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                // How far above the caster's PIVOT — the feet, where it meets the ground — this vertex sits, in
                // caster heights. THE ANCHOR IS THE PIVOT, NOT uv.y == 0 (see the header): the component
                // publishes the exact affine map for this sprite's rect / pivot / sheet height / PPU, so
                // upFrac == 0 lands precisely on the feet whatever row of whatever sheet the cell was sliced
                // from. NOT saturated: rows BELOW the pivot (a tree's near-root flare) are below the ground
                // plane and must rake the other way, which is what a negative upFrac does.
                float upFrac = IN.uv.y * _ShadowUV.x + _ShadowUV.y;

                // The ground-plane direction the shadow runs. Prefer the component's _ShadowDir (honours the
                // south-bias / noon-lift); fall back to the opposite of the published sun direction.
                float2 dir = _ShadowDir.xy;
                if (dot(dir, dir) < 1e-6)
                    dir = -_SunDir.xy;
                float dlen = length(dir);
                dir = (dlen > 1e-5) ? dir / dlen : float2(-1.0, 0.0);

                // Shear: push each vertex along 'dir' proportionally to how far above the PIVOT it is, by the
                // component-baked shear length (height * ShadowLength). The feet (upFrac 0) stay anchored ON the
                // pivot; one caster-height up (upFrac 1) lands at feet + dir * _ShadowLen. _SunElevation<=0
                // means the component sent len=0.
                //
                // A GROUND-CONTACT pool takes none of this: it is a flat ellipse already lying on the ground at
                // the caster's feet, so there is nothing to project. The branch is uniform across the draw.
                float2 shear = (_GroundContact > 0.0) ? float2(0.0, 0.0) : dir * (_ShadowLen * upFrac);

                float3 posOS = IN.positionOS;
                posOS.xy += shear;

                VertexPositionInputs placed = GetVertexPositionInputs(posOS);
                OUT.positionCS = placed.positionCS;
                OUT.worldXY = placed.positionWS.xy;
                OUT.upFrac = upFrac;
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                // Object units -> uv. dpos/duv is the sprite's texture size over its PPU whatever the
                // slicing (FullRect or Tight), so its inverse is exact for both — the same reasoning that
                // makes _ShadowUV exact. It is zero when the arm is off; the fragment never reads it there.
                // z = the caster's FOOT OFFSET in object units: how far above this anchor the caster is
                // actually drawn (a gull at altitude; 0 for everything that stands on its shadow). The
                // caster's texel under this fragment is back along the shear AND down by that offset -
                // without it the self-test punched a flying bird's shadow with its own outline.
                OUT.shearUV = (shear - float2(0.0, _ShadowUVPerUnit.z)) * _ShadowUVPerUnit.xy;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // A CASTER ABOARD IS HIDDEN BY HER PARTS IN FRONT OF IT, AND SO IS ITS SHADE: the same id test
                // DeckOccludedSprite makes for the caster itself, so a skipper inside a wheelhouse throws no
                // shade over its roof. Uniform per draw; 0 (everything not aboard) skips it.
                if (_HHDeckOccluderId > 0.0)
                {
                    float hullId = _HHHullScreenTex.Load(int3(int2(IN.positionCS.xy), 0)).a * 255.0;
                    if (hullId > _HHDeckOccluderId * 255.0 - 0.5 &&
                        hullId < _HHDeckOccluderIdTop * 255.0 + 0.5) discard;
                    // AND IT FALLS ONLY ON HER: a man on her deck shades her, never the open sea past her
                    // rail (the 12-17 seventh review: a moored skipper's shade lay on the water above him).
                    if (hullId < 0.5) discard;
                }

                half mask;
                if (_GroundContact > 0.0 && _FootShade > 0.0)
                {
                    // THE TRUNK FOOT (pool child, ground mode: no shear, no self-exclusion by the cast path).
                    // Metres from the foot, at the CENTRE of the art pixel this fragment is in: the shape is
                    // decided once per art pixel, so at 3x every art pixel is one flat colour (no mixels).
                    float2 p = (IN.uv - 0.5) * _FootMap.xy;
                    p = (floor(p * _FootUV.w) + 0.5) / _FootUV.w;
                    // Never on the caster itself (the trunk's own pixels stay lit).
                    if (FootCasterAlpha(p) > 0.5) discard;
                    // Dragged toward the shadow side: the band, the band half way along, the band at the end.
                    // Only its EAST-WEST part: dragged north it climbs the trunk's sides as a dark box (a north
                    // drag lies behind the trunk anyway), so the band stays at the foot and leans sideways.
                    float2 dir = _ShadowDir.xy;
                    float dl = length(dir);
                    dir = (dl > 1e-5) ? dir / dl : float2(0.0, 1.0);
                    float2 lean = float2(dir.x * _FootShape.w, 0.0);
                    if (!(FootBand(p) || FootBand(p - 0.5 * lean) || FootBand(p - lean))) discard;
                    mask = 1.0;   // flat: one tone
                }
                else if (_GroundContact > 0.0)
                {
                    // GROUND CONTACT: a soft radial pool over the quad, which the component has already
                    // scaled into the ground-plane ellipse. d is 0 at the centre and 1 at the rim; the
                    // falloff starts one softness-fraction in, so softness 0 is a hard ellipse and 1 fades
                    // the whole way. Outside the rim smoothstep saturates and the discard below takes it.
                    half2 d2 = (IN.uv - 0.5) * 2.0;
                    half d = length(d2);
                    mask = 1.0 - smoothstep(1.0 - max(_GroundContact, 1e-3), 1.0, d);
                }
                else
                {
                    // Below the cast floor the caster's picture throws nothing: a building's low entry steps,
                    // drawn below its front wall's foot, would otherwise rake like a wall-high slab.
                    if (IN.upFrac < _ShadowCastFloor) discard;
                    // Sample the caster's sprite — we only use its ALPHA (the silhouette mask); the colour is
                    // the flat _ShadowColor. So a textured caster casts a shadow of its own shape.
                    half srcA = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).a;

                    // Optional edge feather: soften the silhouette mask so the shadow doesn't read as a hard
                    // cutout (still pixel-faithful when _EdgeSoftness = 0 -> crisp).
                    mask = srcA;
                    if (_EdgeSoftness > 0.0)
                        mask = smoothstep(0.0, max(_EdgeSoftness, 1e-3), srcA);
                }

                // A CASTER IS NEVER DARKENED BY ITS OWN CAST SILHOUETTE (shade arm only — the legacy arm
                // gets it from sorting under the caster, and must keep drawing exactly what it always
                // drew). The pool is deliberately exempt: see the header.
                if (_ScreenShade > 0.0 && _GroundContact <= 0.0)
                {
                    float2 uvSelf = IN.uv + IN.shearUV;
                    // Test the receiving texel against the same floor as the projecting texel.
                    // A low step shares the wall sprite but lies outside its standing silhouette.
                    float selfUpFrac = uvSelf.y * _ShadowUV.x + _ShadowUV.y;
                    // Bounded by the caster's own CELL: displaced by a gull's altitude the lookup would
                    // otherwise land on a neighbouring frame of the sheet and punch it into this shadow.
                    if (selfUpFrac >= _ShadowCastFloor &&
                        all(uvSelf >= _ShadowSelfRect.xy) && all(uvSelf <= _ShadowSelfRect.zw) &&
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvSelf).a > 0.5)
                        discard;   // discards the STENCIL write too, so a neighbour's shade may still land here
                }

                half a = _ShadowColor.a * mask *
                    HHShadowWaterKeep(IN.worldXY, _HHWaterBreak, _HHWaterGrid.x, _HHWaterGrid.y, _HHWaterGrid.z);
                // A LAND caster's shade where it runs out over open water: cut beyond the water cap, then
                // faded and broken exactly as a water caster's whole shade is. Land pixels are untouched.
                if (_HHWaterEdge.w > 0.5 && _GroundContact <= 0.0 && OnOpenWater(IN.worldXY))
                {
                    if (IN.upFrac > _HHWaterEdge.x) discard;
                    a *= (half)_HHWaterEdge.y *
                         HHShadowWaterKeep(IN.worldXY, _HHWaterEdge.z, _HHWaterGrid.x, _HHWaterGrid.y, _HHWaterGrid.z);
                }
                // Skylight reflected from the snow fills large cast shadows.
                // Preserve contact pools and feather only the inside of silhouettes.
                [branch] if (_FoliageSnow > 0 && _GroundContact <= 0.0)
                {
                    float2 d = _ShadowUVPerUnit.xy * .16;
                    half support = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + d).a
                                 + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv - d).a
                                 + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + float2(d.x,-d.y)).a
                                 + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv - float2(d.x,-d.y)).a;
                    a *= lerp(1.0, .014 * support * support, _FoliageSnow);
                }
                if (a <= 0.0) discard;   // no contribution -> skip (also the night/overcast = 0-alpha case)

                // A foot pool lies on the ground. A projected row can only reach
                // its original height above the pivot. Clip before stencil ownership.
                if (_ScreenShade > 0.0)
                    HHCheckSunReceiver(IN.positionCS.xy, _GroundContact > 0 ? 0 : IN.upFrac * _ShadowUV.z + _ShadowUV.w);

                // THE SHADE ARM: dst *= lerp(1, tint, a) under Blend Zero SrcColor. Every pixel under the
                // shade loses the same FRACTION of what it had, whoever drew it — which is what makes a
                // fisher standing in a tree's shadow read shaded. At a == 0 the factor is exactly 1, and
                // the discard above has already taken that case.
                if (_ScreenShade > 0.0)
                    return half4(lerp(half3(1.0, 1.0, 1.0), _ShadowColor.rgb, a), 1.0);

                return half4(_ShadowColor.rgb, a);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "HHSilhouette" }
            ColorMask G
            Blend One One
            BlendOp Max
            ZTest Always
            Stencil { Comp Always Pass Keep }
            HLSLPROGRAM
            #pragma vertex ReceiverVert
            #pragma fragment ReceiverFrag
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Row { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Row ReceiverVert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Row row;
                row.position = TransformObjectToHClip(position);
                row.uv = uv;
                return row;
            }
            half4 ReceiverFrag(Row row) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, row.uv).a - 0.5);
                float height = (row.uv.y * _ShadowUV.x + _ShadowUV.y) * _ShadowUV.z;
                return half4(0, saturate(height * HHHeightToMask), 0, 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
