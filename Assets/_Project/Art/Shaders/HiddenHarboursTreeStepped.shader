// HiddenHarboursTreeStepped.shader — the pass-6 trees: stepped light from the sheets, a year of states.
//
// A custom URP 2D sprite shader (text HLSL, builds headless), the sibling of HiddenHarboursTreeWind, which keeps
// drawing pass 4 until the replant step moves the scenes over. A pass-6 tree (docs/art/tree-rig-kit-v6/README.md)
// carries no lit colour: its sprite is the colour sheet (local colour, binary alpha, the shadow's caster) and the
// light is worked out here, per pixel, from the NORMAL, FORM and SNOW sheets and the species' RAMP table, all bound
// per renderer by TreeStateRenderer. Include/TreeSteppedLight.hlsl holds the rule; its C# twin is
// HiddenHarbours.Art.TreeSteppedLightMath.
//
//   band   exposure from the sky and the sun (the live _SunDir / _SunElevation / _ShadowStrength the other lit
//          sprites read), cut into four flat bands; the key band only where the sun itself reaches
//   tone   ramp[row][material][band]: the row is the state the tree is in, or, clump by clump in the order the
//          form sheet's alpha gives, the state it is turning to (_TreeRamp z is how far the turn has gone)
//   snow   the global _FoliageSnow against the snow byte: a snowed pixel faces up and wears the snow ramp
//   lamp   the boat lamp lifts a leaf MASS one or two steps up its own ramp by distance, never its own colour
//
// The colour is a palette tone and nothing else, so the whole-frame day and night grade (ADR 0013) does the
// rest, as for every sprite; only the lamp's lift is compensated so it survives the night. No ground-contact pool:
// the sun-caster rules' tree class turns SpriteShadow's pool off and keeps the trunk-foot shade (README, The
// shadow). A tree whose renderer has not bound the sheets (_TreeStepped 0) draws its sprite as it is.
//
// WIND: in the fragment, in whole texels (the Wind header below): each row of the cell is read a whole number of
// texels to the side, more toward the crown, and each leaf mass (its form R and G, the mass centre) flutters one
// texel on its own phase, on a slow tick. A screen pixel always copies exactly one sheet texel, so the tree can
// sway without a mixel. The colour sheet imports as a FULL RECT so a moved texel has room inside its cell, and
// the reads never leave the cell (_TreeCell). The legacy vertex sway stays behind _TreeInterimSway, off.
//
// SHADER CAUTIONS honoured: NO operator characters in any [Header(...)] label or Property string; helpers declared
// BEFORE use; globals OUTSIDE the per-material CBUFFER, tunables INSIDE it, one CBUFFER shared by both passes from
// the HLSLINCLUDE block (the SRP Batcher needs one layout); pixel-snapped, point-sampled, PPU 32; no dynamic loops.
// Visual only: drives no sim, saves nothing (rule 5). Compiled headless by TreeSteppedShaderCompileGuardTests.
Shader "HiddenHarbours/TreeStepped"
{
    Properties
    {
        [Header(Sprite)]
        [NoScaleOffset] _MainTex ("Tree colour sheet", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _AlphaClip ("Alpha clip threshold", Range(0, 1)) = 0.01

        [Header(Pixelization)]
        _PixelsPerUnit ("Pixels per unit", Float) = 32

        [Header(Pass 6 sheets (published per renderer by TreeStateRenderer))]
        [HideInInspector] _TreeStepped ("Pass 6 sheets bound", Range(0, 1)) = 0
        [HideInInspector] [NoScaleOffset] _TreeFormTex ("Form sheet", 2D) = "black" {}
        [HideInInspector] [NoScaleOffset] _TreeNormalTex ("Normal sheet, snow byte in alpha", 2D) = "black" {}
        [HideInInspector] [NoScaleOffset] _TreeRampTex ("Ramp table", 2D) = "black" {}
        [HideInInspector] _TreeRamp ("From row, to row, turn, rows", Vector) = (0, 0, 1, 1)
        [HideInInspector] _TreeSheet ("Pale bark, wind share, snow wind share, lowest mass", Vector) = (0, 1, 0.5, 0)
        [HideInInspector] _TreeSize ("Sheet size in texels, broadleaf flag", Vector) = (1, 1, 0, 0)
        [HideInInspector] _TreeCell ("Drawn cell in texels", Vector) = (0, 0, 1, 1)
        [HideInInspector] _SpriteRootWS ("Sprite root world xy (published per renderer)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _HHReflectOrigin ("Reflection mirror axis (published per renderer)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _HHReflectLit ("Reflection is night light content", Range(0, 1)) = 0

        [Header(Sky light (the sun comes from the day and night cycle))]
        // The sky's own light by day and by night (the rig's skyI: 0.6 is its reference afternoon), and how high
        // the sun must stand (its sine) before the day value is reached.
        _TreeSkyDay ("Sky light by day", Range(0, 1.5)) = 0.6
        _TreeSkyNight ("Sky light by night", Range(0, 1.5)) = 0.2
        _TreeSkyRise ("Sun height for full day sky", Range(0.01, 1)) = 0.3

        [Header(Boat lamp)]
        // Used when the lamp publishes no height of its own (the rig's proof lamp hangs its head 2.4 m up).
        _TreeLampHeadM ("Lamp head height fallback (m)", Float) = 2.4
        // Share of the night grade a lamp lift is compensated for: 1 shows a lit mass at its own steps up.
        _TreeLampSurvive ("Lamp lift survives the night", Range(0, 1)) = 1

        [Header(Wind in whole texels on a slow tick)]
        // Pass 6's own wind, in the fragment: every texel of a row moves by the same WHOLE texel count (the lean
        // grows from the trunk anchor to the crown top), then each leaf mass flutters by one whole texel on its own
        // phase. A screen pixel always copies one sheet texel, so no motion can make a mixel. The beat is a slow
        // tick, the phase the tree's own number (world seed and placement), so it is deterministic from seed and time.
        _TreeWindTickHz ("Wind tick (per second)", Range(1, 30)) = 6
        _TreeWindFreq ("Gust cycles per second", Range(0.01, 2)) = 0.3
        _TreeWindLeanPx ("Crown top steady lean in full wind (px)", Range(0, 6)) = 2
        _TreeWindIdlePx ("Crown top sway in calm air (px)", Range(0, 4)) = 0.6
        _TreeWindGustPx ("Crown top sway in full wind (px)", Range(0, 8)) = 2
        _TreeWindFlutterPx ("Leaf mass flutter (px)", Range(0, 1.5)) = 1

        [Header(Interim sway)]
        // The legacy per-vertex sway warps a TIGHT mesh by whole art pixels at some vertices and not others, so a
        // swaying pass-6 tree shears into half-pixel mixels (the grove plate measured it). Off until pass 6 has its
        // own wind; 1 brings the interim sway back.
        _TreeInterimSway ("Interim legacy sway on pass-6 trees", Range(0, 1)) = 0

        [Header(Trunk anchor (below this the tree stays planted))]
        _TrunkAnchor ("Trunk anchor (uv.y, planted below)", Range(0, 0.8)) = 0.1

        [Header(Canopy wind sway until pass 6 has its own wind)]
        _SwayAmount ("Sway amount at full wind (m)", Float) = 0.12
        _IdleSway ("Idle baseline sway (m)", Float) = 0.02
        _WindLean ("Steady lean from wind (0..1)", Range(0, 1)) = 0.35
        _SwaySpeed ("Gust temporal speed (slow for trees)", Float) = 1.1
        _GustScale ("Gust travel scale (per m)", Float) = 0.2
        _GustStrength ("Gust ripple strength (0..1)", Range(0, 1)) = 0.6
        _PhaseScale ("Phase noise scale (per m)", Float) = 0.12
        _BendY ("Bend foreshorten (0..1)", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        // The sun, the day and night tint, the boat lamp globals and the silhouette, as the other lit sprites read
        // them (and SpriteLightViewDirection, which carries a light into the sheets' view space).
        #include "Assets/_Project/Art/Shaders/Include/SpriteLitDecor.hlsl"
        #include "Assets/_Project/Art/Shaders/Include/ReflectMirror.hlsl"
        #include "Assets/_Project/Art/Shaders/Include/TreeSteppedLight.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        TEXTURE2D(_TreeFormTex);
        TEXTURE2D(_TreeNormalTex);
        TEXTURE2D(_TreeRampTex);

        float4 _SnowEdgeGrade;
        // GLOBAL shared wind (GrassWindBridge), outside the CBUFFER.
        float4 _WindWorld;
        #include "Assets/_Project/Art/Shaders/Include/GaleBend.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float  _AlphaClip;
            float  _PixelsPerUnit;
            float  _TreeStepped;
            float4 _TreeRamp;
            float4 _TreeSheet;
            float4 _TreeSize;
            float4 _TreeCell;
            float4 _SpriteRootWS;
            float4 _HHReflectOrigin;
            float  _HHReflectLit;
            float  _TreeSkyDay;
            float  _TreeSkyNight;
            float  _TreeSkyRise;
            float  _TreeLampHeadM;
            float  _TreeLampSurvive;
            float  _TreeInterimSway;
            float  _TreeWindTickHz;
            float  _TreeWindFreq;
            float  _TreeWindLeanPx;
            float  _TreeWindIdlePx;
            float  _TreeWindGustPx;
            float  _TreeWindFlutterPx;
            float  _TrunkAnchor;
            float  _SwayAmount;
            float  _IdleSway;
            float  _WindLean;
            float  _SwaySpeed;
            float  _GustScale;
            float  _GustStrength;
            float  _PhaseScale;
            float  _BendY;
        CBUFFER_END

        // The stepped tone of sheet texel t of a tree rooted at rootWS, for both passes: false where the texel is
        // neither leaf nor wood (nothing else is opaque on a pass-6 sheet). Every read is a Load.
        bool TreeSteppedTone(int2 t, float2 rootWS, out half3 tone)
        {
            tone = half3(0, 0, 0);
            float4 form = LOAD_TEXTURE2D(_TreeFormTex, t);
            uint fb = TreeStepByte(form.b);
            uint material = fb >> 4;
            uint toneStep = (fb >> 2) & 3u;
            uint selfShadow = fb & 3u;
            uint order = TreeStepByte(form.a);
            bool foliage = TreeStepIsFoliage(material);
            bool wood = material == TREE_STEP_MAT_BARK || material == TREE_STEP_MAT_TWIG;
            if (foliage || wood)
            {
                // the normal sheet's alpha is the snow byte (never 0 on a leaf or wood texel, so still the coverage
                // gate the decode reads)
                float4 normalTexel = LOAD_TEXTURE2D(_TreeNormalTex, t);
                float3 n = SpriteLightDecodeNormal(normalTexel);
                bool snowed = TreeStepSnowed(TreeStepByte(normalTexel.a), _FoliageSnow);

                // the sun and the sky, as the other lit sprites read them
                float sunUp;
                float3 l = SpriteLightSunDirection(_SunDir.xy, _SunElevation, sunUp);
                float sunI = SpriteLightSunAmount(_SunDir.xy, sunUp, _ShadowStrength);
                bool unset = dot(_SunDir.xy, _SunDir.xy) < 1e-6;
                float skyI = unset ? _TreeSkyDay
                                   : lerp(_TreeSkyNight, _TreeSkyDay, saturate(_SunElevation / max(_TreeSkyRise, 1e-3)));

                bool paleOnSnow = _TreeSheet.x > 0.5 && TreeStepSnowLies(_FoliageSnow);
                int band = TreeStepBaseBand(n, selfShadow, foliage, wood, snowed, l, sunI, skyI, paleOnSnow);
                if (!snowed) band = TreeStepStepBand(band, toneStep, foliage, false);

                // the boat lamp: steps up the tree's own ramp, by distance from the mass
                float eastTrueM = ((float)TreeStepByte(form.r) - TREE_STEP_FORM_EAST_ZERO) * TREE_STEP_FORM_STEP_TRUE_M;
                float heightTrueM = (float)TreeStepByte(form.g) * TREE_STEP_FORM_STEP_TRUE_M;
                float lampShape = SpriteLightLampShape(_BoatLightPos.xy, _BoatLightDir.xy, rootWS,
                    _BoatLightParams.y, _BoatLightParams.z, _BoatLightParams.w, _BoatLightParams2.x);
                float lampGate = SpriteLightNightGate(_DayNightTint.rgb, _BoatLightParams2.y,
                    _BoatLightParams2.z, _BoatLightParams2.w);
                float power = lampShape > 1e-3 ? max(0.0, _BoatLightParams.x) * lampGate : 0.0;
                float lampUp = _BoatLightPos.z > 1e-3 ? _BoatLightPos.z : _TreeLampHeadM;
                int lift = TreeStepLampSteps(material, eastTrueM, heightTrueM, snowed, n,
                    _BoatLightPos.x - rootWS.x, rootWS.y - _BoatLightPos.y, lampUp,
                    _BoatLightParams.y, power, _TreeSheet.w, _TreeSize.z > 0.5);

                // the tone: the state's ramp row, or the row it is turning to, clump by clump
                int row = TreeStepWearsTo(order, _TreeRamp.z) ? (int)_TreeRamp.y : (int)_TreeRamp.x;
                int rowTexel = max(0, (int)_TreeRamp.w - 1 - row);   // row 0 is the TOP of the table
                uint m = snowed ? (uint)TREE_STEP_MAT_SNOW
                                : ((lift > 0 && material == TREE_STEP_MAT_TWIG) ? (uint)TREE_STEP_MAT_BARK : material);
                int b = min(TREE_STEP_KEY_BAND, band + lift);
                tone = LOAD_TEXTURE2D(_TreeRampTex, int2((int)m * TREE_STEP_BANDS + b, rowTexel)).rgb;
                if (snowed && lift == 0) tone *= 1.0 + _SnowEdgeGrade.rgb;
                if (lift > 0)
                {
                    // warmed a little toward the lamp at the tone's own brightness, never its colour
                    tone = (half3)TreeStepLampWarm(tone, _BoatLightColor.rgb, lift);
                    tone = lerp(tone, (half3)SpriteLightCompensateForDayNight(tone, _DayNightTint.rgb), _TreeLampSurvive);
                }
                return true;
            }
            return false;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            // The sheets are records read with Load and unpacked with integer ops.
            #pragma target 3.5

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                // Where the tree STANDS (a SpriteRenderer's unity_ObjectToWorld is identity, so it is published).
                float2 rootWS     : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float2 PixelSnap(float2 p)
            {
                float ppu = max(_PixelsPerUnit, 1.0);
                return floor(p * ppu) / ppu;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i + float2(0, 0));
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 wp = GetVertexPositionInputs(IN.positionOS).positionWS;
                OUT.rootWS = _SpriteRootWS.w > 0.5 ? _SpriteRootWS.xy : wp.xy;

                // ---- the interim canopy sway (HiddenHarboursTreeWind's legacy path), scaled by the state ----
                float share = _TreeStepped > 0.5 ? _TreeSheet.y * lerp(1.0, _TreeSheet.z, saturate(_FoliageSnow)) * _TreeInterimSway : 1.0;
                float bendW = smoothstep(_TrunkAnchor, 1.0, saturate(IN.uv.y));
                bendW = bendW * bendW;
                float2 windVec = _WindWorld.xy;
                float  windStr = length(windVec);
                float2 wdir = windStr > 1e-4 ? windVec / windStr : float2(1.0, 0.0);
                float phase = ValueNoise(wp.xy * max(_PhaseScale, 1e-3)) * 6.2831853;
                float travel = dot(wp.xy, wdir) * _GustScale;
                float gust = sin(_SwaySeconds * _SwaySpeed - travel + phase) * 0.6
                           + sin(_SwaySeconds * _SwaySpeed * 1.7 - travel * 1.3 + phase) * 0.4;
                float  swayMag = (_IdleSway + windStr * _SwayAmount) * share;
                float  lean    = windStr * _WindLean;
                float2 offset = wdir * ((lean + gust * _GustStrength) * swayMag) * bendW;
                float  yDip   = -length(offset) * _BendY;
                wp.xy += PixelSnap(offset + GaleTreeBend(wp.xy, _SpriteRootWS, IN.uv.y, _WindWorld, _GaleBend.zw));
                wp.y  += PixelSnap(float2(0.0, yDip)).y;

                OUT.positionCS = TransformWorldToHClip(wp);
                OUT.color = IN.color * _Color;
                OUT.uv = IN.uv;
                return OUT;
            }

            float TreeWindHash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            // Whether a texel is inside the drawn cell: a lean past the edge shows nothing, never the next variant
            // and never the edge texel repeated.
            bool TreeWindInCell(int2 t)
            {
                return all(t >= int2(_TreeCell.xy)) && all(t < int2(_TreeCell.zw));
            }

            // The sheet texel this screen texel shows under the wind (see the Wind header): a whole-texel row lean,
            // then a whole-texel flutter per leaf mass, the texel taking the mass that lands on it.
            int2 TreeWindTexel(int2 t, float uvY)
            {
                float hz = max(_TreeWindTickHz, 0.01);
                float tq = floor(_SwaySeconds * hz) / hz;
                float u = _TreeSize.w;
                // the shared wind (GrassWindBridge): direction times strength 0..1
                float windX = _WindWorld.x;
                float full = saturate(length(_WindWorld.xy));
                float bend = smoothstep(_TrunkAnchor, 1.0, saturate(uvY));
                bend *= bend;
                float share = _TreeSheet.y * lerp(1.0, _TreeSheet.z, saturate(_FoliageSnow));
                float w = 6.2831853 * (tq * _TreeWindFreq + u);
                float gust = sin(w) * 0.65 + sin(w * 1.7 + u * 11.0) * 0.35;
                float lean = windX * _TreeWindLeanPx + gust * lerp(_TreeWindIdlePx, _TreeWindGustPx, full);
                int2 s = t - int2((int)round(lean * bend * share), 0);
                float amp = _TreeWindFlutterPx * bend * share * lerp(0.5, 1.0, full);
                if (amp < 0.5 || !TreeWindInCell(s)) return s;
                [unroll] for (int i = 0; i < 2; i++)
                {
                    int k = i == 0 ? 1 : -1;
                    int2 c = s - int2(k, 0);
                    if (!TreeWindInCell(c)) continue;
                    float4 f = LOAD_TEXTURE2D(_TreeFormTex, c);
                    uint m = TreeStepByte(f.b) >> 4;
                    if (!TreeStepIsFoliage(m)) continue;   // a leaf mass, and the apples in it, flutter together
                    float ph = TreeWindHash(float2(TreeStepByte(f.r), TreeStepByte(f.g)) + u * 97.0);
                    int fk = (int)clamp(round(amp * sin(6.2831853 * (tq * _TreeWindFreq * 2.3 + ph))), -1.0, 1.0);
                    if (fk == k) return c;
                }
                return s;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                int2 t = int2(0, 0);
                half4 tex;
                UNITY_BRANCH
                if (_TreeStepped > 0.5)
                {
                    t = TreeWindTexel(int2(floor(IN.uv * _TreeSize.xy)), IN.uv.y);
                    tex = TreeWindInCell(t) ? LOAD_TEXTURE2D(_MainTex, t) : half4(0, 0, 0, 0);
                }
                else
                {
                    tex = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, IN.uv, 0);
                }
                half4 col = tex * IN.color;
                clip(col.a - _AlphaClip);

                // ---- pass 6: the stepped light (only where a renderer bound the sheets) -------------------
                // Every read in here is a Load, so the dynamic branch is safe.
                UNITY_BRANCH
                if (_TreeStepped > 0.5)
                {
                    half3 tone;
                    if (TreeSteppedTone(t, IN.rootWS, tone)) col.rgb = tone * IN.color.rgb;
                }

                col.rgb = SilhouetteThrough(col.rgb, IN.positionCS.xy);
                return col;
            }
            ENDHLSL
        }

        // HHReflect: the tree's reflection in the water (ADR 0027), its rest pose and its colour sheet, as the
        // pass-4 tree draws its own. Membership is the rendering-layer bit, not this tag.
        Pass
        {
            Name "HHTreeReflect"
            Tags { "LightMode" = "HHReflect" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex reflectVert
            #pragma fragment reflectFrag
            #pragma multi_compile_instancing
            #pragma target 3.5

            struct ReflectAttributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ReflectVaryings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ReflectVaryings reflectVert(ReflectAttributes IN)
            {
                ReflectVaryings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 wp = GetVertexPositionInputs(IN.positionOS).positionWS;
                OUT.positionCS = HHReflectPositionCS(wp, _HHReflectOrigin);
                OUT.color = IN.color * _Color;
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 reflectFrag(ReflectVaryings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 col;
                UNITY_BRANCH
                if (_TreeStepped > 0.5)
                {
                    // the colour sheet is coverage only: the tone comes from the ramp table, at rest (no wind)
                    int2 t = int2(floor(IN.uv * _TreeSize.xy));
                    col = LOAD_TEXTURE2D(_MainTex, t) * IN.color;
                    half3 tone;
                    if (TreeSteppedTone(t, _SpriteRootWS.w > 0.5 ? _SpriteRootWS.xy : float2(0, 0), tone))
                        col.rgb = tone * IN.color.rgb;
                }
                else
                {
                    col = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, IN.uv, 0) * IN.color;
                }
                clip(col.a - _AlphaClip);
                return HHReflectPremultiply(col.rgb, col.a, _HHReflectLit, _DayNightTint.rgb);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
