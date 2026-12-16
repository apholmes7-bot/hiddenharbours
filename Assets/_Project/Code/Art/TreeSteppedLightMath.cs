using System;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The pass-6 tree light, per pixel: the C# twin of <c>Include/TreeSteppedLight.hlsl</c>.</b> It is the
    /// rig's own rule (<c>TreeRig6.light()</c> in <c>docs/art/rigs/treeIsoRig6.js</c>, README "The light, in plain
    /// words") cut down to what one pixel can know from its own sheets: the view-space normal, the form texel
    /// (material, tone step, self-shadow, turn order, mass centre) and the snow byte. Four flat bands, no gradient
    /// anywhere, the key band only where the sun itself reaches, a tone step that never lifts a leaf into the key.
    ///
    /// <para><b>Frames.</b> Normals arrive as the normal sheet stores them: view space, x right, y UP, z toward the
    /// camera (the rig writes minus its own y into green). Lights arrive in the same frame, which is what
    /// <c>SpriteLightViewDirection</c> returns. The rig works with y DOWN; a dot product is the same either way,
    /// and the one place the frame shows, how much a face looks at the sky, is written here in the y-up frame.</para>
    ///
    /// <para><b>What is not here.</b> The rig's neighbourhood passes (the leaf edge and tip lines, the bark kept
    /// one band at a time, the bark's sun side, the lower edge of a snow cap and the no-dot clean-ups) read other
    /// pixels and, for the bark's sun side, the limb axis, which no sheet carries. The intake doc lists them as the
    /// editor plate's question. Every constant below is the rig's; <c>TreePass6DrawTests</c> pins them to the HLSL
    /// defines and the pixel rule to a golden file the rig itself wrote.</para>
    ///
    /// <para>Engine-light: no UnityEngine, no allocation, deterministic. Visual only (rule 5).</para>
    /// </summary>
    public static class TreeSteppedLightMath
    {
        // ---- the camera (ADR 0006/0022): 3/4 from the south at 40 degrees -------------------------------------
        public const double CosElev = 0.766044443118978;   // TreeRig6.CE
        public const double SinElev = 0.6427876096865393;  // TreeRig6.SE

        // ---- exposure -> band (TreeRig6 BAND_CUT, SKY_OCC, SUN_OCC, TRANS, exposure()) ------------------------
        public const double BandCut0 = 0.28, BandCut1 = 0.64, BandCut2 = 0.80;
        public const int Bands = 4;
        public const int KeyBand = 3;
        public static double SkyOcc(int selfShadow) => selfShadow <= 0 ? 1.0 : selfShadow == 1 ? 0.80 : 0.60;
        public static double SunOcc(int selfShadow) => selfShadow <= 0 ? 1.0 : selfShadow == 1 ? 0.70 : 0.40;
        public const double SkyBase = 0.56, SkyUp = 0.30, SunShare = 0.80, Trans = 0.40, TransPower = 0.7;
        /// <summary>The direct sun a face needs for the key band (KEY_SUN).</summary>
        public const double KeySun = 0.30;
        /// <summary>Snow lies level and reads brighter (the rig's 1.25 on a snowed pixel's exposure).</summary>
        public const double SnowExposure = 1.25;

        // ---- the exposure normaliser and the dim skies (light(): dayness, dimW, normE) -------------------------
        public const double DimSun = 0.25, DimSpan = 0.25;
        public const double DaynessSun = 1.2, DaynessSky = 0.5, NormDayBase = 0.4, NormDayGain = 0.6;
        public const double NormDimSky = 0.86, NormDimSun = 0.8, NormDimGain = 1.05;

        // ---- the form sheet (Trees6.json channels.form) ---------------------------------------------------------
        public const int FormEastZero = 128;
        /// <summary>One form step in TRUE metres (TreeRig6.HEIGHT_STEP_M, EAST_STEP_M).</summary>
        public const double FormStepTrueM = 0.125;
        /// <summary>Bake scale: a true metre draws this many game metres (TreeRig6.SCALE).</summary>
        public const double BakeScale = 0.6;
        public const int TurnBytes = 255;
        public const int SnowCoverBytes = 254;

        // ---- materials (TreeRig6.MAT) and tone steps (STEP_OF) ---------------------------------------------------
        public const int MatNone = 0, MatFolA = 1, MatFolB = 2, MatBark = 3, MatTwig = 4, MatSnow = 5;
        /// <summary>The six ramp columns every species has.</summary>
        public const int Materials = 6;
        /// <summary>The apple's fruit (TreeRig6.MAT.FRUIT), a seventh ramp column on a species that bears: lit as the leaf
        /// mass it hangs in, as the rig lights every pixel of a clump. No other species has a texel of it.</summary>
        public const int MatFruit = 6;
        public static int StepOf(int toneStep) => toneStep == 1 ? -1 : toneStep == 2 ? -2 : toneStep == 3 ? 1 : 0;

        // ---- the lamp (LAMP_REACH, LAMP_MASS_R, LAMP_ABOVE, LAMP_LOW, LAMP_UNDER, LAMP_FACE) --------------------
        public const double LampReachNear = 0.14, LampReachFar = 0.30;
        public const double LampMassRadiusTrueM = 1.0;
        public const double LampAboveM = 1.0, LampLowM = 2.0, LampUnder = 0.2, LampFace = 0.45, LampWoodMin = 0.12;
        /// <summary>Owner ruling 12-08: a broadleaf crown the rig's height rules leave dark takes ONE step when the lamp
        /// stands within this share of its range, measured along the ground, and the mass does not face away.</summary>
        public const double LampCrownReach = 0.45, LampCrownFace = 0.0;
        /// <summary>LAMP_WARM: how far a lifted tone moves toward the lamp's colour, one step and two.</summary>
        public const double LampWarm1 = 0.16, LampWarm2 = 0.24;
        /// <summary>The rig's brightness weights (lumOf).</summary>
        public const double LumR = 0.3, LumG = 0.59, LumB = 0.11;

        /// <summary>A lifted tone warmed toward the lamp's colour, brought to the tone's own brightness.</summary>
        public static void LampWarm(ref double r, ref double g, ref double b, double lr, double lg, double lb, int lift)
        {
            lr = Math.Max(lr, 1e-3); lg = Math.Max(lg, 1e-3); lb = Math.Max(lb, 1e-3);
            double share = lift >= 2 ? LampWarm2 : lift == 1 ? LampWarm1 : 0.0;
            double k = (r * LumR + g * LumG + b * LumB) / Math.Max(lr * LumR + lg * LumG + lb * LumB, 1e-3);
            r += (lr * k - r) * share; g += (lg * k - g) * share; b += (lb * k - b) * share;
        }

        /// <summary>One form texel, decoded.</summary>
        public readonly struct FormTexel
        {
            public readonly int Material;
            public readonly int ToneStep;
            public readonly int SelfShadow;
            public readonly int Order;
            public readonly double EastTrueM;
            public readonly double HeightTrueM;

            public FormTexel(int material, int toneStep, int selfShadow, int order, double eastTrueM, double heightTrueM)
            {
                Material = material; ToneStep = toneStep; SelfShadow = selfShadow; Order = order;
                EastTrueM = eastTrueM; HeightTrueM = heightTrueM;
            }

            public bool IsFoliage => Material == MatFolA || Material == MatFolB || Material == MatFruit;
            public bool IsWood => Material == MatBark || Material == MatTwig;
        }

        public static FormTexel DecodeForm(byte r, byte g, byte b, byte a) =>
            new FormTexel(b >> 4, (b >> 2) & 3, b & 3, a,
                          (r - FormEastZero) * FormStepTrueM, g * FormStepTrueM);

        /// <summary>A normal-sheet texel to a unit y-up view normal; zero where the texel has no coverage.</summary>
        public static void DecodeNormal(byte r, byte g, byte b, byte a, out double x, out double y, out double z)
        {
            x = r / 255.0 * 2.0 - 1.0; y = g / 255.0 * 2.0 - 1.0; z = b / 255.0 * 2.0 - 1.0;
            double len = Math.Sqrt(x * x + y * y + z * z);
            if (a == 0 || len < 1e-9) { x = y = z = 0; return; }
            x /= len; y /= len; z /= len;
        }

        /// <summary>How much a y-up view face looks at the sky (the rig's <c>-nv.y CE + nv.z SE</c>).</summary>
        public static double SkyFacing(double nx, double ny, double nz) => ny * CosElev + nz * SinElev;

        /// <summary>The level face snow lies on, y up: the rig's <c>toView([0, 0, 1])</c>.</summary>
        public const double UpX = 0.0, UpY = CosElev, UpZ = SinElev;

        /// <summary>TreeRig6 exposure(): sky light by facing and self-shadow, the sun by Lambert, and on foliage a
        /// little sun through a leaf turned away from it.</summary>
        public static double Exposure(double nx, double ny, double nz, int selfShadow,
                                      double lx, double ly, double lz, double sunI, double skyI, bool foliage)
        {
            double nl = nx * lx + ny * ly + nz * lz;
            double e = skyI * (SkyBase + SkyUp * SkyFacing(nx, ny, nz)) * SkyOcc(selfShadow)
                     + sunI * Math.Max(0.0, nl) * SunOcc(selfShadow) * SunShare;
            if (foliage && nl < 0) e += sunI * Trans * Math.Pow(-nl, TransPower) * SunOcc(selfShadow);
            return e;
        }

        public static int BandOf(double e) => e < BandCut0 ? 0 : e < BandCut1 ? 1 : e < BandCut2 ? 2 : 3;

        public static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>How far the sky is into the dim rule: 0 a sunlit sky, 1 night, overcast or storm.</summary>
        public static double DimWeight(double sunI) => Clamp01((DimSun + DimSpan - sunI) / DimSpan);

        /// <summary>The exposure the sky's own brightness divides by, so a band means the same under any sky.</summary>
        public static double NormE(double sunI, double skyI)
        {
            double dayness = Clamp01(sunI * DaynessSun + skyI * DaynessSky);
            double day = NormDayBase + NormDayGain * dayness;
            double dim = (skyI * NormDimSky + sunI * NormDimSun) * NormDimGain;
            double w = DimWeight(sunI);
            return day + (dim - day) * w;
        }

        /// <summary>The rig's stepBand: a step down always; a step up never on snow and never into the key band on
        /// a leaf.</summary>
        public static int StepBand(int band, int toneStep, bool foliage, bool snowed)
        {
            int s = StepOf(toneStep);
            if (s > 0 && (snowed || (foliage && band + s >= KeyBand))) return band;
            int b = band + s;
            return b < 0 ? 0 : b > KeyBand ? KeyBand : b;
        }

        /// <summary>Is this pixel under snow at this cover (0..1)? The snow byte against cover x 254.</summary>
        public static bool Snowed(int snowByte, double cover01)
        {
            int coverByte = (int)Math.Round(Clamp01(cover01) * SnowCoverBytes, MidpointRounding.AwayFromZero);
            return coverByte > 0 && snowByte <= coverByte;
        }

        /// <summary>Is any snow lying at this cover (its byte over 0)? Pale bark darkens a band while it is.</summary>
        public static bool SnowLies(double cover01) =>
            (int)Math.Round(Clamp01(cover01) * SnowCoverBytes, MidpointRounding.AwayFromZero) > 0;

        /// <summary>Does this pixel wear the <c>to</c> ramp at this turn? Wood (order 0) always does; a leaf mass
        /// once its order is at or under turn x 255.</summary>
        public static bool WearsTo(int order, double turn01)
        {
            int turnByte = (int)Math.Round(Clamp01(turn01) * TurnBytes, MidpointRounding.AwayFromZero);
            return order == 0 || order <= turnByte;
        }

        /// <summary>The band before the tone step (the rig's BASE for a pixel no neighbourhood pass touched).
        /// <paramref name="paleBarkOnSnow"/> is the species' pale bark AND snow lying (<see cref="SnowLies"/>).</summary>
        public static int BaseBand(double nx, double ny, double nz, in FormTexel f, bool snowed,
                                   double lx, double ly, double lz, double sunI, double skyI, bool paleBarkOnSnow)
        {
            if (snowed) { nx = UpX; ny = UpY; nz = UpZ; }
            bool fol = f.IsFoliage;
            double sunPart = sunI * Math.Max(0.0, nx * lx + ny * ly + nz * lz) * SunOcc(f.SelfShadow);
            double e = Exposure(nx, ny, nz, f.SelfShadow, lx, ly, lz, sunI, skyI, fol) / NormE(sunI, skyI)
                     * (snowed ? SnowExposure : 1.0);
            int band = Math.Min(sunPart >= KeySun ? KeyBand : KeyBand - 1, BandOf(e));
            if (!snowed && paleBarkOnSnow && f.IsWood) band = Math.Max(Math.Min(band, 1), band - 1);
            return band;
        }

        /// <summary>The final band of a pixel: the base band, then its tone step (snow takes none).</summary>
        public static int PixelBand(double nx, double ny, double nz, in FormTexel f, bool snowed,
                                    double lx, double ly, double lz, double sunI, double skyI, bool paleBarkOnSnow)
        {
            int b = BaseBand(nx, ny, nz, f, snowed, lx, ly, lz, sunI, skyI, paleBarkOnSnow);
            return snowed ? b : StepBand(b, f.ToneStep, f.IsFoliage, false);
        }

        /// <summary>The ramp table column of a material's band: four tones a material, in TreeRig6.MAT order.</summary>
        public static int RampColumn(int material, int band) => material * Bands + band;

        /// <summary>
        /// How many steps a lamp lifts this pixel (0, 1, 2): TreeRig6's LAMP rule, in game metres. Positions are
        /// relative to the tree's foot. A leaf is reached at its MASS's near side; nothing whose bottom is more than
        /// <see cref="LampAboveM"/> over the lamp head is lit, and above the head one step at most. A high crown
        /// (<paramref name="lowestMassTrueM"/> more than that over the head) lights only the lower faces of masses
        /// within <see cref="LampLowM"/>. Wood is lit on the face toward the lamp. The mass is taken on the trunk's
        /// own plane (no sheet carries a mass's depth in metres); <paramref name="power"/> is the lamp's intensity.
        /// A <paramref name="broadleaf"/> crown the rule leaves dark may still take one step (owner ruling 12-08).
        /// </summary>
        public static int LampSteps(in FormTexel f, bool snowed, double nx, double ny, double nz,
                                    double lampEastM, double lampSouthM, double lampUpM, double rangeM, double power,
                                    double lowestMassTrueM, bool broadleaf = false)
        {
            int s = RigLampSteps(f, snowed, nx, ny, nz, lampEastM, lampSouthM, lampUpM, rangeM, power, lowestMassTrueM);
            if (s > 0 || !broadleaf || !f.IsFoliage || power <= 0 || rangeM <= 0) return s;
            // Owner ruling 12-08: the night lamp may reach a mature broadleaf crown one step. Along the ground from
            // the lamp to the mass's near side, and only a mass that does not face away from it.
            double east = f.EastTrueM * BakeScale, up = f.HeightTrueM * BakeScale, mr = LampMassRadiusTrueM * BakeScale;
            double vx = lampEastM - east, vs = lampSouthM, vu = lampUpM - up;
            double ground = Math.Max(0.0, Math.Sqrt(vx * vx + vs * vs) - mr) / Math.Sqrt(power);
            if (ground >= LampCrownReach * rangeM) return 0;
            double len = Math.Sqrt(vx * vx + vs * vs + vu * vu), inv = len > 1e-9 ? 1.0 / len : 0.0;
            double wx = vx * inv, wn = -vs * inv, wu = vu * inv;
            double lx = wx, ly = wn * SinElev + wu * CosElev, lz = -wn * CosElev + wu * SinElev;
            double face = snowed ? UpX * lx + UpY * ly + UpZ * lz : nx * lx + ny * ly + nz * lz;
            return face >= LampCrownFace ? 1 : 0;
        }

        /// <summary>TreeRig6's own LAMP rule, unchanged (see <see cref="LampSteps"/>).</summary>
        private static int RigLampSteps(in FormTexel f, bool snowed, double nx, double ny, double nz,
                                        double lampEastM, double lampSouthM, double lampUpM, double rangeM, double power,
                                        double lowestMassTrueM)
        {
            if (power <= 0 || rangeM <= 0 || !(f.IsFoliage || f.IsWood)) return 0;
            bool fol = f.IsFoliage;
            double east = f.EastTrueM * BakeScale;   // wood writes its own pixel's east and height, a leaf its mass's
            double up = f.HeightTrueM * BakeScale;
            double mr = fol ? LampMassRadiusTrueM * BakeScale : 0.0;
            double above = up - mr - lampUpM;
            bool high = fol && (lowestMassTrueM - LampMassRadiusTrueM) * BakeScale - lampUpM > LampAboveM;
            if (above > (high ? LampLowM : LampAboveM)) return 0;
            double vx = lampEastM - east, vs = lampSouthM, vu = lampUpM - up;
            double len = Math.Sqrt(vx * vx + vs * vs + vu * vu);
            double d = Math.Max(0.0, len - mr) / Math.Sqrt(power);
            int s = d < LampReachNear * rangeM ? 2 : d < LampReachFar * rangeM ? 1 : 0;
            if (s == 0) return 0;
            if (above > 0) s = 1;
            if (high || (!fol && f.Material != MatTwig))
            {
                // the lamp's direction in the y-up view frame: world (east, south, up) -> view
                double inv = len > 1e-9 ? 1.0 / len : 0.0;
                double wx = vx * inv, wn = -vs * inv, wu = vu * inv;
                double lx = wx, ly = wn * SinElev + wu * CosElev, lz = -wn * CosElev + wu * SinElev;
                double face = snowed ? UpX * lx + UpY * ly + UpZ * lz : nx * lx + ny * ly + nz * lz;
                if (high && face < LampUnder) return 0;
                if (!fol && f.Material != MatTwig)
                {
                    if (face < LampWoodMin) return 0;
                    s = face < LampFace ? 1 : 2;
                }
            }
            return s;
        }
    }
}
