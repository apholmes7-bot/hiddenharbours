#ifndef HIDDEN_HARBOURS_TREE_STEPPED_LIGHT_INCLUDED
#define HIDDEN_HARBOURS_TREE_STEPPED_LIGHT_INCLUDED

// TreeSteppedLight.hlsl — the pass-6 tree light, per pixel (docs/art/tree-rig-kit-v6/README.md, "The light").
//
// The rig's reference lighter, TreeRig6.light(), cut down to what ONE pixel knows from its own sheets: the
// view-space normal (_normal), the form texel (_form: material, tone step, self-shadow, turn order, mass centre)
// and the snow byte (_snow). Exposure from the sky and the sun, cut into four flat bands (shade, half, lit, key),
// the key only where the sun itself reaches, the tone step, and the colour read from the species' ramp table.
// No gradient anywhere: the band is the only quantisation, and the colour is a palette tone.
//
// Every function has a line-for-line C# twin in HiddenHarbours.Art.TreeSteppedLightMath, and every define below
// is that class's constant of the same name (TreePass6DrawTests reads this file and holds them equal, and holds
// the C# to a golden the rig itself wrote). Frames: normals and lights are VIEW space, x right, y UP, z toward
// the camera, as the normal sheet stores them and as SpriteLightViewDirection returns a light.
//
// NOT here: the rig's neighbourhood passes (leaf edge and tip lines, bark one band at a time, the bark's sun
// side, a snow cap's lower edge, the no-dot clean-ups). See TreeSteppedLightMath's remarks.
//
// SHADER CAUTIONS: helpers declared BEFORE use; no loops; integer unpacking of bytes read with Load.

// ---- the camera: 3/4 from the south at 40 degrees -----------------------------------------------------------
#define TREE_STEP_COS_ELEV 0.76604444
#define TREE_STEP_SIN_ELEV 0.64278761

// ---- exposure -> band ---------------------------------------------------------------------------------------
#define TREE_STEP_BAND_CUT0 0.28
#define TREE_STEP_BAND_CUT1 0.64
#define TREE_STEP_BAND_CUT2 0.80
#define TREE_STEP_KEY_BAND 3
#define TREE_STEP_SKY_BASE 0.56
#define TREE_STEP_SKY_UP 0.30
#define TREE_STEP_SUN_SHARE 0.80
#define TREE_STEP_TRANS 0.40
#define TREE_STEP_TRANS_POWER 0.7
#define TREE_STEP_KEY_SUN 0.30
#define TREE_STEP_SNOW_EXPOSURE 1.25

// ---- the exposure normaliser and the dim skies --------------------------------------------------------------
#define TREE_STEP_DIM_SUN 0.25
#define TREE_STEP_DIM_SPAN 0.25
#define TREE_STEP_DAYNESS_SUN 1.2
#define TREE_STEP_DAYNESS_SKY 0.5
#define TREE_STEP_NORM_DAY_BASE 0.4
#define TREE_STEP_NORM_DAY_GAIN 0.6
#define TREE_STEP_NORM_DIM_SKY 0.86
#define TREE_STEP_NORM_DIM_SUN 0.8
#define TREE_STEP_NORM_DIM_GAIN 1.05

// ---- the form sheet -----------------------------------------------------------------------------------------
#define TREE_STEP_FORM_EAST_ZERO 128
#define TREE_STEP_FORM_STEP_TRUE_M 0.125
#define TREE_STEP_BAKE_SCALE 0.6
#define TREE_STEP_TURN_BYTES 255
#define TREE_STEP_SNOW_COVER_BYTES 254

// ---- materials ----------------------------------------------------------------------------------------------
#define TREE_STEP_MAT_FOL_A 1
#define TREE_STEP_MAT_FOL_B 2
#define TREE_STEP_MAT_BARK 3
#define TREE_STEP_MAT_TWIG 4
#define TREE_STEP_MAT_SNOW 5
// the apple's fruit (TreeRig6.MAT.FRUIT): a seventh ramp column on a species that bears; lit as the leaf mass it hangs
// in (the rig's light treats every pixel of a clump as foliage). No other species has a texel of it.
#define TREE_STEP_MAT_FRUIT 6

bool TreeStepIsFoliage(uint material)
{
    return material == TREE_STEP_MAT_FOL_A || material == TREE_STEP_MAT_FOL_B || material == TREE_STEP_MAT_FRUIT;
}
#define TREE_STEP_BANDS 4

// ---- the lamp -----------------------------------------------------------------------------------------------
#define TREE_STEP_LAMP_REACH_NEAR 0.14
#define TREE_STEP_LAMP_REACH_FAR 0.30
#define TREE_STEP_LAMP_MASS_RADIUS_TRUE_M 1.0
#define TREE_STEP_LAMP_ABOVE_M 1.0
#define TREE_STEP_LAMP_LOW_M 2.0
#define TREE_STEP_LAMP_UNDER 0.2
#define TREE_STEP_LAMP_FACE 0.45
#define TREE_STEP_LAMP_WOOD_MIN 0.12
// owner ruling 12-08: a broadleaf crown the rig leaves dark takes one step within this share of the range, along the ground
#define TREE_STEP_LAMP_CROWN_REACH 0.45
#define TREE_STEP_LAMP_CROWN_FACE 0.0
#define TREE_STEP_LAMP_WARM1 0.16
#define TREE_STEP_LAMP_WARM2 0.24
// the rig's brightness weights (lumOf): a warmed tone keeps its own brightness
#define TREE_STEP_LUM_R 0.3
#define TREE_STEP_LUM_G 0.59
#define TREE_STEP_LUM_B 0.11

// The snow cover, 0 bare .. 1 full (FoliageSnowBridge). Guarded: Include/TreeWindMaps.hlsl declares it too.
#ifndef HH_FOLIAGE_SNOW_DECLARED
#define HH_FOLIAGE_SNOW_DECLARED
float _FoliageSnow;
#endif

// ---- helpers (declared BEFORE use) --------------------------------------------------------------------------

uint TreeStepByte(float v)
{
    return (uint)round(saturate(v) * 255.0);
}

float TreeStepSkyOcc(uint selfShadow)
{
    return selfShadow == 0u ? 1.0 : (selfShadow == 1u ? 0.80 : 0.60);
}

float TreeStepSunOcc(uint selfShadow)
{
    return selfShadow == 0u ? 1.0 : (selfShadow == 1u ? 0.70 : 0.40);
}

int TreeStepStepOf(uint toneStep)
{
    return toneStep == 1u ? -1 : (toneStep == 2u ? -2 : (toneStep == 3u ? 1 : 0));
}

float TreeStepSkyFacing(float3 n)
{
    return n.y * TREE_STEP_COS_ELEV + n.z * TREE_STEP_SIN_ELEV;
}

float TreeStepExposure(float3 n, uint selfShadow, float3 l, float sunI, float skyI, bool foliage)
{
    float nl = dot(n, l);
    float e = skyI * (TREE_STEP_SKY_BASE + TREE_STEP_SKY_UP * TreeStepSkyFacing(n)) * TreeStepSkyOcc(selfShadow)
            + sunI * max(0.0, nl) * TreeStepSunOcc(selfShadow) * TREE_STEP_SUN_SHARE;
    if (foliage && nl < 0.0)
        e += sunI * TREE_STEP_TRANS * pow(-nl, TREE_STEP_TRANS_POWER) * TreeStepSunOcc(selfShadow);
    return e;
}

int TreeStepBandOf(float e)
{
    return e < TREE_STEP_BAND_CUT0 ? 0 : (e < TREE_STEP_BAND_CUT1 ? 1 : (e < TREE_STEP_BAND_CUT2 ? 2 : 3));
}

float TreeStepDimWeight(float sunI)
{
    return saturate((TREE_STEP_DIM_SUN + TREE_STEP_DIM_SPAN - sunI) / TREE_STEP_DIM_SPAN);
}

float TreeStepNormE(float sunI, float skyI)
{
    float dayness = saturate(sunI * TREE_STEP_DAYNESS_SUN + skyI * TREE_STEP_DAYNESS_SKY);
    float day = TREE_STEP_NORM_DAY_BASE + TREE_STEP_NORM_DAY_GAIN * dayness;
    float dim = (skyI * TREE_STEP_NORM_DIM_SKY + sunI * TREE_STEP_NORM_DIM_SUN) * TREE_STEP_NORM_DIM_GAIN;
    return lerp(day, dim, TreeStepDimWeight(sunI));
}

int TreeStepStepBand(int band, uint toneStep, bool foliage, bool snowed)
{
    int s = TreeStepStepOf(toneStep);
    if (s > 0 && (snowed || (foliage && band + s >= TREE_STEP_KEY_BAND))) return band;
    return clamp(band + s, 0, TREE_STEP_KEY_BAND);
}

bool TreeStepSnowed(uint snowByte, float cover01)
{
    uint coverByte = (uint)round(saturate(cover01) * TREE_STEP_SNOW_COVER_BYTES);
    return coverByte > 0u && snowByte <= coverByte;
}

bool TreeStepSnowLies(float cover01)
{
    return (uint)round(saturate(cover01) * TREE_STEP_SNOW_COVER_BYTES) > 0u;
}

bool TreeStepWearsTo(uint order, float turn01)
{
    uint turnByte = (uint)round(saturate(turn01) * TREE_STEP_TURN_BYTES);
    return order == 0u || order <= turnByte;
}

// The band before the tone step. A snowed pixel faces up (snow lies level) and reads brighter; pale bark under
// snow goes one band darker, never below the half band: paleBark is the species' flag AND snow lying.
int TreeStepBaseBand(float3 n, uint selfShadow, bool foliage, bool wood, bool snowed,
                     float3 l, float sunI, float skyI, bool paleBark)
{
    float3 nn = snowed ? float3(0.0, TREE_STEP_COS_ELEV, TREE_STEP_SIN_ELEV) : n;
    float sunPart = sunI * max(0.0, dot(nn, l)) * TreeStepSunOcc(selfShadow);
    float e = TreeStepExposure(nn, selfShadow, l, sunI, skyI, foliage) / max(TreeStepNormE(sunI, skyI), 1e-4)
            * (snowed ? TREE_STEP_SNOW_EXPOSURE : 1.0);
    int band = min(sunPart >= TREE_STEP_KEY_SUN ? TREE_STEP_KEY_BAND : TREE_STEP_KEY_BAND - 1, TreeStepBandOf(e));
    if (!snowed && paleBark && wood) band = max(min(band, 1), band - 1);
    return band;
}

// The lamp's steps (0, 1, 2) for this pixel, in game metres from the tree's foot. lampSouthM is how far SOUTH
// of the foot the lamp stands (world y is north, the rig's is south). See TreeSteppedLightMath.LampSteps.
int TreeStepRigLampSteps(uint material, float eastTrueM, float heightTrueM, bool snowed, float3 n,
                      float lampEastM, float lampSouthM, float lampUpM, float rangeM, float power,
                      float lowestMassTrueM)
{
    bool foliage = TreeStepIsFoliage(material);
    bool wood = material == TREE_STEP_MAT_BARK || material == TREE_STEP_MAT_TWIG;
    if (power <= 0.0 || rangeM <= 0.0 || !(foliage || wood)) return 0;
    float east = eastTrueM * TREE_STEP_BAKE_SCALE;
    float up = heightTrueM * TREE_STEP_BAKE_SCALE;
    float mr = foliage ? TREE_STEP_LAMP_MASS_RADIUS_TRUE_M * TREE_STEP_BAKE_SCALE : 0.0;
    float above = up - mr - lampUpM;
    bool high = foliage
             && (lowestMassTrueM - TREE_STEP_LAMP_MASS_RADIUS_TRUE_M) * TREE_STEP_BAKE_SCALE - lampUpM > TREE_STEP_LAMP_ABOVE_M;
    if (above > (high ? TREE_STEP_LAMP_LOW_M : TREE_STEP_LAMP_ABOVE_M)) return 0;
    float3 v = float3(lampEastM - east, lampSouthM, lampUpM - up);
    float len = length(v);
    float d = max(0.0, len - mr) / sqrt(power);
    int s = d < TREE_STEP_LAMP_REACH_NEAR * rangeM ? 2 : (d < TREE_STEP_LAMP_REACH_FAR * rangeM ? 1 : 0);
    if (s == 0) return 0;
    if (above > 0.0) s = 1;
    bool woodFace = !foliage && material != TREE_STEP_MAT_TWIG;
    if (high || woodFace)
    {
        float inv = len > 1e-6 ? 1.0 / len : 0.0;
        float wx = v.x * inv, wn = -v.y * inv, wu = v.z * inv;
        float3 lv = float3(wx, wn * TREE_STEP_SIN_ELEV + wu * TREE_STEP_COS_ELEV, -wn * TREE_STEP_COS_ELEV + wu * TREE_STEP_SIN_ELEV);
        float3 nn = snowed ? float3(0.0, TREE_STEP_COS_ELEV, TREE_STEP_SIN_ELEV) : n;
        float face = dot(nn, lv);
        if (high && face < TREE_STEP_LAMP_UNDER) return 0;
        if (woodFace)
        {
            if (face < TREE_STEP_LAMP_WOOD_MIN) return 0;
            s = face < TREE_STEP_LAMP_FACE ? 1 : 2;
        }
    }
    return s;
}

// The rig's rule, then owner ruling 12-08: the night lamp may reach a mature BROADLEAF crown one step, measured along
// the ground to the mass's near side, on a mass that does not face away. See TreeSteppedLightMath.LampSteps.
int TreeStepLampSteps(uint material, float eastTrueM, float heightTrueM, bool snowed, float3 n,
                      float lampEastM, float lampSouthM, float lampUpM, float rangeM, float power,
                      float lowestMassTrueM, bool broadleaf)
{
    int s = TreeStepRigLampSteps(material, eastTrueM, heightTrueM, snowed, n, lampEastM, lampSouthM, lampUpM,
                                 rangeM, power, lowestMassTrueM);
    bool foliage = TreeStepIsFoliage(material);
    if (s > 0 || !broadleaf || !foliage || power <= 0.0 || rangeM <= 0.0) return s;
    float east = eastTrueM * TREE_STEP_BAKE_SCALE, up = heightTrueM * TREE_STEP_BAKE_SCALE;
    float mr = TREE_STEP_LAMP_MASS_RADIUS_TRUE_M * TREE_STEP_BAKE_SCALE;
    float3 v = float3(lampEastM - east, lampSouthM, lampUpM - up);
    float ground = max(0.0, length(v.xy) - mr) / sqrt(power);
    if (ground >= TREE_STEP_LAMP_CROWN_REACH * rangeM) return 0;
    float len = length(v);
    float inv = len > 1e-6 ? 1.0 / len : 0.0;
    float wx = v.x * inv, wn = -v.y * inv, wu = v.z * inv;
    float3 lv = float3(wx, wn * TREE_STEP_SIN_ELEV + wu * TREE_STEP_COS_ELEV, -wn * TREE_STEP_COS_ELEV + wu * TREE_STEP_SIN_ELEV);
    float3 nn = snowed ? float3(0.0, TREE_STEP_COS_ELEV, TREE_STEP_SIN_ELEV) : n;
    return dot(nn, lv) >= TREE_STEP_LAMP_CROWN_FACE ? 1 : 0;
}

// The lamp's warmth on a lifted tone: toward the lamp's colour, brought to the tone's own brightness.
float3 TreeStepLampWarm(float3 tone, float3 lampColour, int lift)
{
    float3 w = float3(TREE_STEP_LUM_R, TREE_STEP_LUM_G, TREE_STEP_LUM_B);
    float3 lc = max(lampColour, 1e-3);
    float share = lift >= 2 ? TREE_STEP_LAMP_WARM2 : (lift == 1 ? TREE_STEP_LAMP_WARM1 : 0.0);
    return lerp(tone, lc * (dot(tone, w) / max(dot(lc, w), 1e-3)), share);
}

#endif
