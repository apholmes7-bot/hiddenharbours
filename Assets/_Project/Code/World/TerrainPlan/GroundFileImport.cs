using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using static HiddenHarbours.World.TerrainPlanMath;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>THE GROUND FILE, IMPORTED.</b> A region's heights from its <see cref="GroundFileDef"/>: the base decoded at its
    /// texel centres, each patch ask laid in order ("E(x, y) is the last ask whose patch covers (x, y), bilinear between
    /// its samples; elsewhere the base"), then the game's own asks, and the result encoded to the R16 height map's codes
    /// at the plan's range (<see cref="TerrainPlanMaps.Codes"/>, the paint tool's rule).
    ///
    /// <para>Pure, so a headless run imports exactly what the editor imports: no texture, no engine call. The base's
    /// samples are checked against the file's <c>pixelsSha256</c> (big-endian, rows top-down) and each patch's against
    /// its own hash; a mismatch STOPs the import. The base is decoded in the file's order of operations
    /// (lo + (hi − lo) × code / 65535), and a patch is read as the file's evaluator reads it (CD's <c>sampleP</c>): the
    /// fraction is clamped into the last cell, so a point on the box's north or east edge reads the edge sample.</para>
    ///
    /// <para>The game's asks: <see cref="GroundAskKind.ShoreBlend"/> raises a beach's toe to the flats' level along its
    /// shore, never lowering (fix 2); <see cref="GroundAskKind.ChannelHold"/> holds a channel's bed below the spring low
    /// along a wall's toe, never raising (fix 3); <see cref="GroundAskKind.HollowFill"/> fills a closed hollow to its spill,
    /// never cutting (fix 4). A <see cref="GroundAskKind.Rule"/> lays nothing: its guard holds it. Each ask's record keeps its
    /// reach, and a game ask's keeps the cells it changed with their heights before it, for the guards.</para>
    /// </summary>
    public static class GroundFileImport
    {
        /// <summary>A 16-bit map's largest code.</summary>
        public const int CodeCount = 65535;

        /// <summary>How far a patch's box may sit off its step's grid (units) before the import refuses it.</summary>
        const double BoxTolerance = 1e-9;

        /// <summary>The base: a 16-bit height texture over a rect, as the file holds it.</summary>
        public sealed class BaseMap
        {
            public int Width, Height;
            /// <summary>The range (m): height = Lo + (Hi − Lo) × code / 65535.</summary>
            public double Lo, Hi;
            /// <summary>The rect (world units): west, south, east, north.</summary>
            public double X0, Y0, X1, Y1;
            /// <summary>The samples, the file's order: row 0 at the rect's north edge.</summary>
            public ushort[] Codes;
            /// <summary>The file's <c>pixelsSha256</c>.</summary>
            public string PixelsSha256 = "";
        }

        /// <summary>One live ask in the import's numbers: a <see cref="GroundAskDef"/> read through <see cref="AsksOf"/>.</summary>
        public sealed class Ask
        {
            public string Id = "";
            public GroundAskSource Source;
            public GroundAskKind Kind;

            // a patch
            public double BoxX0, BoxY0, BoxX1, BoxY1, Step, Lo, Hi;
            public int Width, Height;
            /// <summary>The samples: row 0 at the box's south edge, column 0 at its west edge.</summary>
            public ushort[] Codes;
            public string PatchSha256 = "";

            // a line: the shore (a blend), a wall's toe (a hold)
            public PlanPoint[] Line = new PlanPoint[0];

            // a shore blend
            public double WinX0, WinY0, WinX1, WinY1, YScaleDeg, SampleStep, SampleRunOut, Softness, Sigma, KernelSigmas;
            public double AlongIn, AlongInOver, AlongOut, AlongOutOver, SeaFade, SeaFadeOver, LandFade, LandFadeOver, SeaZ, SeaTail;

            // a channel hold
            public double Margin, FootprintStep;

            // a rule's circle; a hollow fill's seed, its level, and the circle it keeps out of (reach −1: none)
            public double CentreX, CentreY, Reach;
            public double Level, LevelTolerance;
            public double KeepX, KeepY, KeepReach = -1;

            // a brook's bed: its dish's half-width at the start and the end, depth, bank, wander, fades and seed
            public double HalfWidthFrom, HalfWidthTo, BedDepth, BankWidth, Wander, WanderLambda, FadeIn, FadeOut, Floor, DryAbove = double.PositiveInfinity;
            public int Seed;
            // ... its shallowing down the run-out (from Line[RunOutFrom], the brook's last point) and its braid bar
            public double ShallowTo = 1, BraidMid, BraidLength, BraidHeight, BraidHalf, BraidOffset;
            public int RunOutFrom = -1;

            // an offshore deep (a shelf): its floor and settled depth, its run off the shore and its wander, its offshore limit,
            // its sector, its relief, holes and rises, its fairway hold and banks, its edge and its blend (reads the window, the
            // level, the centre and reach as its held circle, the line as its fairway, and the seed)
            public double DeepFloor, DeepShelf, DeepFrom, DeepEFold, DeepOnset, DeepWander, DeepWanderLambda;
            public double DeepOuterReach, DeepOuterWander, DeepOuterLambda, DeepOuterFade;
            public double DeepSectorBearing, DeepSectorNone, DeepSectorFull, DeepSectorWander, DeepSectorX, DeepSectorY, DeepSectorLambda;
            public double DeepReliefAmp, DeepReliefLambda, DeepHoleAmp, DeepHoleLambda, DeepHoleFrom, DeepHoleOver;
            public double DeepRiseAmp, DeepRiseLambda, DeepRiseFrom, DeepRiseOver;
            public double DeepHoldHalfWidth, DeepHoldWander, DeepHoldLambda, DeepBankMin, DeepBankMax, DeepBankLambda, DeepBankRamp;
            public double DeepEdgeIn, DeepEdgeBank, DeepEdgeLambda, DeepEdgeRamp, DeepBlend;
        }

        /// <summary>What one ask did: the cells it laid (a patch) or changed (the game's), and its largest raise and cut.</summary>
        public sealed class AskRecord
        {
            public string Id = "";
            public GroundAskKind Kind;
            public int Cells;
            public double MaxRaise, MaxCut;
            public int MaxRaiseAt = -1, MaxCutAt = -1;
            /// <summary>A hollow fill: its basin's cells inside the kept circle, left as they were, and the level it filled to.</summary>
            public int Held;
            public double Level = double.NaN;
            /// <summary>
            /// Its reach (world units): a patch's box, a blend's or a fill's window, a hold's line and the texel its read
            /// touches each side, a rule's circle's square. Every cell it lays or changes lies inside it.
            /// </summary>
            public double X0, Y0, X1, Y1;
            /// <summary>A game ask's changed cells (plan order, sorted) and each one's height just before it (m).</summary>
            public int[] Changed = new int[0];
            public double[] Before = new double[0];
        }

        /// <summary>An import: the heights at the texel centres (plan order, row 0 north), who laid each, and the codes.</summary>
        public sealed class Result
        {
            public TerrainPlanGrid Grid;
            /// <summary>The base's rect (world units): the frame of <see cref="BaseAt"/>.</summary>
            public double X0, Y0, X1, Y1;
            public double[] Base;
            public double[] E;
            /// <summary>The index (into the asks) of the ask that laid or last changed a cell; −1 the base.</summary>
            public int[] Owner;
            public readonly List<AskRecord> Asks = new List<AskRecord>();
            public string BasePixelsSha256 = "";
            /// <summary>The R16 codes, Unity order (row 0 south), and their SHA-256 as little-endian bytes.</summary>
            public ushort[] Codes;
            public string CodesSha256 = "";

            /// <summary>The base read bilinearly at a point, as the file reads it (clamped at the rect's edges).</summary>
            public double BaseAt(double x, double y) => Bilinear(Base, x, y);

            /// <summary>A plan-order raster on the base's grid read bilinearly at a point (PaintedHeightField's frame, clamped).</summary>
            public double Bilinear(double[] a, double x, double y)
            {
                int w = Grid.W, h = Grid.H;
                double fx = (x - X0) / (X1 - X0) * w - 0.5, fy = (Y1 - y) / (Y1 - Y0) * h - 0.5;
                int i = (int)Math.Floor(fx), j = (int)Math.Floor(fy);
                double tx = fx - i, ty = fy - j;
                int i0 = Math.Min(Math.Max(i, 0), w - 1), i1 = Math.Min(Math.Max(i + 1, 0), w - 1);
                int j0 = Math.Min(Math.Max(j, 0), h - 1), j1 = Math.Min(Math.Max(j + 1, 0), h - 1);
                double p = a[j0 * w + i0] + (a[j0 * w + i1] - a[j0 * w + i0]) * tx;
                double q = a[j1 * w + i0] + (a[j1 * w + i1] - a[j1 * w + i0]) * tx;
                return p + (q - p) * ty;
            }
        }

        // ---- the Defs, read -------------------------------------------------------------------------------------------

        /// <summary>The file's base, its samples read by the caller (file order, row 0 north).</summary>
        public static BaseMap BaseOf(GroundFileDef f, ushort[] codes, int width, int height)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            return new BaseMap
            {
                Width = width, Height = height, Codes = codes, PixelsSha256 = f.BasePixelsSha256 ?? "",
                Lo = Num(f.BaseRange.x), Hi = Num(f.BaseRange.y),
                X0 = Num(f.RectMin.x), Y0 = Num(f.RectMin.y), X1 = Num(f.RectMax.x), Y1 = Num(f.RectMax.y),
            };
        }

        /// <summary>
        /// The file's live asks in order, each patch's samples read by <paramref name="patchOf"/> (row 0 at the box's south
        /// edge). A retired ask is skipped; a line named by <see cref="GroundAskDef.LineOf"/> is read from that ask, and the
        /// circle named by <see cref="GroundAskDef.KeepOutOf"/> from that rule.
        /// </summary>
        public static List<Ask> AsksOf(GroundFileDef f, Func<GroundAskDef, ushort[]> patchOf)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            var byId = new Dictionary<string, GroundAskDef>(StringComparer.Ordinal);
            foreach (var d in f.Asks ?? new GroundAskDef[0])
            {
                if (d == null) throw new InvalidDataException("[GroundFileImport] " + f.Id + " lists an empty ask.");
                if (byId.ContainsKey(d.Id)) throw new InvalidDataException("[GroundFileImport] " + f.Id + " lists " + d.Id + " twice.");
                byId[d.Id] = d;
            }
            var o = new List<Ask>();
            foreach (var d in f.Asks ?? new GroundAskDef[0])
            {
                if (d.Retired) continue;
                var line = d.Line;
                if (d.Kind == GroundAskKind.BrookBed)
                {
                    if (d.Stream == null) throw new InvalidDataException("[GroundFileImport] " + d.Id + ": a brook's bed names no brook.");
                    line = d.Stream.LineWithRunOut(d.FromStation);
                }
                else if (!string.IsNullOrEmpty(d.LineOf))
                {
                    if (!byId.TryGetValue(d.LineOf, out var of)) throw new InvalidDataException("[GroundFileImport] " + d.Id + " reads the line of " + d.LineOf + ", which the file does not list.");
                    line = of.Line;
                }
                GroundAskDef keep = null;
                if (!string.IsNullOrEmpty(d.KeepOutOf))
                {
                    if (!byId.TryGetValue(d.KeepOutOf, out keep)) throw new InvalidDataException("[GroundFileImport] " + d.Id + " keeps out of " + d.KeepOutOf + ", which the file does not list.");
                    if (keep.Kind != GroundAskKind.Rule || !(keep.Reach > 0)) throw new InvalidDataException("[GroundFileImport] " + d.Id + " keeps out of " + d.KeepOutOf + ", which is not a rule with a circle.");
                }
                o.Add(AskOf(d, d.Kind == GroundAskKind.Patch ? patchOf(d) : null, line, keep));
            }
            return o;
        }

        /// <summary>One ask in the import's numbers: each float as the decimal it was authored as.</summary>
        public static Ask AskOf(GroundAskDef d, ushort[] patch, Vector2[] line, GroundAskDef keep = null)
        {
            var a = new Ask
            {
                Id = d.Id, Source = d.Source, Kind = d.Kind,
                BoxX0 = Num(d.BoxMin.x), BoxY0 = Num(d.BoxMin.y), BoxX1 = Num(d.BoxMax.x), BoxY1 = Num(d.BoxMax.y), Step = Num(d.Step),
                Lo = Num(d.PatchRange.x), Hi = Num(d.PatchRange.y), Width = d.Width, Height = d.Height, Codes = patch, PatchSha256 = d.PatchSha256 ?? "",
                WinX0 = Num(d.WindowMin.x), WinY0 = Num(d.WindowMin.y), WinX1 = Num(d.WindowMax.x), WinY1 = Num(d.WindowMax.y),
                YScaleDeg = Num(d.ShoreYScaleDeg), SampleStep = Num(d.SampleStep), SampleRunOut = Num(d.SampleRunOut), Softness = Num(d.Softness),
                Sigma = Num(d.Sigma), KernelSigmas = Num(d.KernelSigmas),
                AlongIn = Num(d.AlongIn.x), AlongInOver = Num(d.AlongIn.y), AlongOut = Num(d.AlongOut.x), AlongOutOver = Num(d.AlongOut.y),
                SeaFade = Num(d.SeaFade.x), SeaFadeOver = Num(d.SeaFade.y), LandFade = Num(d.LandFade.x), LandFadeOver = Num(d.LandFade.y),
                SeaZ = Num(d.SeaZ), SeaTail = Num(d.SeaTail), Margin = Num(d.Margin), FootprintStep = Num(d.FootprintStep),
                CentreX = Num(d.Centre.x), CentreY = Num(d.Centre.y), Reach = Num(d.Reach), Level = Num(d.Level), LevelTolerance = Num(d.LevelTolerance),
                HalfWidthFrom = Num(d.BedHalfWidth.x), HalfWidthTo = Num(d.BedHalfWidth.y), BedDepth = Num(d.BedDepth), BankWidth = Num(d.BankWidth),
                Wander = Num(d.BedWander.x), WanderLambda = Num(d.BedWander.y), FadeIn = Num(d.BedFade.x), FadeOut = Num(d.BedFade.y), Floor = Num(d.BedFloor), DryAbove = Num(d.BedDryAbove), Seed = d.Seed,
                ShallowTo = Num(d.BedShallowTo), BraidMid = Num(d.BedBraid.x), BraidLength = Num(d.BedBraid.y), BraidHeight = Num(d.BedBraid.z),
                BraidHalf = Num(d.BedBraid.w), BraidOffset = Num(d.BedBraidOffset),
                DeepFloor = Num(d.DeepFloor), DeepShelf = Num(d.DeepShelf), DeepFrom = Num(d.DeepRun.x), DeepEFold = Num(d.DeepRun.y), DeepOnset = Num(d.DeepRun.z),
                DeepWander = Num(d.DeepWander.x), DeepWanderLambda = Num(d.DeepWander.y),
                DeepOuterReach = Num(d.DeepOuter.x), DeepOuterWander = Num(d.DeepOuter.y), DeepOuterLambda = Num(d.DeepOuter.z), DeepOuterFade = Num(d.DeepOuter.w),
                DeepSectorBearing = Num(d.DeepSector.x), DeepSectorNone = Num(d.DeepSector.y), DeepSectorFull = Num(d.DeepSector.z), DeepSectorWander = Num(d.DeepSector.w),
                DeepSectorX = Num(d.DeepSectorCentre.x), DeepSectorY = Num(d.DeepSectorCentre.y), DeepSectorLambda = Num(d.DeepSectorCentre.z),
                DeepReliefAmp = Num(d.DeepRelief.x), DeepReliefLambda = Num(d.DeepRelief.y),
                DeepHoleAmp = Num(d.DeepHoles.x), DeepHoleLambda = Num(d.DeepHoles.y), DeepHoleFrom = Num(d.DeepHoles.z), DeepHoleOver = Num(d.DeepHoles.w),
                DeepRiseAmp = Num(d.DeepRises.x), DeepRiseLambda = Num(d.DeepRises.y), DeepRiseFrom = Num(d.DeepRises.z), DeepRiseOver = Num(d.DeepRises.w),
                DeepHoldHalfWidth = Num(d.DeepHoldHalfWidth), DeepHoldWander = Num(d.DeepHoldWander.x), DeepHoldLambda = Num(d.DeepHoldWander.y),
                DeepBankMin = Num(d.DeepHoldBank.x), DeepBankMax = Num(d.DeepHoldBank.y), DeepBankLambda = Num(d.DeepHoldBank.z), DeepBankRamp = Num(d.DeepHoldBank.w),
                DeepEdgeIn = Num(d.DeepEdge.x), DeepEdgeBank = Num(d.DeepEdge.y), DeepEdgeLambda = Num(d.DeepEdge.z), DeepEdgeRamp = Num(d.DeepEdge.w), DeepBlend = Num(d.DeepBlend),
            };
            if (d.Kind == GroundAskKind.BrookBed && d.Stream != null && d.Stream.Points != null && d.Stream.Points.Length > 0)
                a.RunOutFrom = Math.Max(0, d.Stream.Points.Length - 1 - Math.Max(0, d.FromStation));
            if (keep != null) { a.KeepX = Num(keep.Centre.x); a.KeepY = Num(keep.Centre.y); a.KeepReach = Num(keep.Reach); }
            line = line ?? new Vector2[0];
            a.Line = new PlanPoint[line.Length];
            for (int k = 0; k < line.Length; k++) a.Line[k] = Num(line[k]);
            return a;
        }

        // ---- the import ------------------------------------------------------------------------------------------------

        /// <summary>
        /// Import the file: the base, then each ask in order. <paramref name="springLow"/> is the level a channel hold keeps
        /// its bed below (−the plan's SpringM); <paramref name="min"/> and <paramref name="max"/> are the height map's range.
        /// </summary>
        public static Result Run(BaseMap b, IList<Ask> asks, double springLow, float min, float max)
        {
            if (b == null || b.Codes == null || b.Width < 2 || b.Height < 2 || b.Codes.Length != b.Width * b.Height)
                throw new InvalidDataException("[GroundFileImport] the base's samples do not fill its size.");
            string pix = Sha256BigEndian(b.Codes);
            if (!string.Equals(pix, b.PixelsSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("[GroundFileImport] STOP: the base's pixels hash " + pix + "; the file says " + b.PixelsSha256 + ".");
            var g = GridOf(b);
            var r = new Result { Grid = g, X0 = b.X0, Y0 = b.Y0, X1 = b.X1, Y1 = b.Y1, BasePixelsSha256 = pix };
            r.Base = DecodeBase(b);
            r.E = (double[])r.Base.Clone();
            r.Owner = new int[g.Count];
            for (int i = 0; i < g.Count; i++) r.Owner[i] = -1;
            bool game = false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int k = 0; k < asks.Count; k++)
            {
                var a = asks[k];
                if (!seen.Add(a.Id)) throw new InvalidDataException("[GroundFileImport] " + a.Id + " is laid twice.");
                if (a.Source == GroundAskSource.Game) game = true;
                else if (game) throw new InvalidDataException("[GroundFileImport] " + a.Id + ": a package's ask after the game's own (the game's come last).");
                var rec = new AskRecord { Id = a.Id, Kind = a.Kind };
                var before = a.Source == GroundAskSource.Game ? (double[])r.E.Clone() : null;
                switch (a.Kind)
                {
                    case GroundAskKind.Patch: LayPatch(r, a, k, rec); Reach(rec, a.BoxX0, a.BoxY0, a.BoxX1, a.BoxY1); break;
                    case GroundAskKind.ShoreBlend: ShoreBlend(r, a, k, rec); Reach(rec, a.WinX0, a.WinY0, a.WinX1, a.WinY1); break;
                    case GroundAskKind.ChannelHold: ChannelHold(r, a, k, springLow, rec); ReachOfLine(rec, a.Line, g.Mpp); break;
                    case GroundAskKind.HollowFill: HollowFill(r, a, k, rec); Reach(rec, a.WinX0, a.WinY0, a.WinX1, a.WinY1); break;
                    case GroundAskKind.BrookBed: BrookBed(r, a, k, rec); break;
                    case GroundAskKind.OffshoreDeep: OffshoreDeep(r, a, k, rec); Reach(rec, a.WinX0, a.WinY0, a.WinX1, a.WinY1); break;
                    case GroundAskKind.Rule: Reach(rec, a.CentreX - a.Reach, a.CentreY - a.Reach, a.CentreX + a.Reach, a.CentreY + a.Reach); break;
                    default: throw new InvalidDataException("[GroundFileImport] " + a.Id + ": no such kind " + a.Kind + ".");
                }
                if (before != null)
                {
                    var changed = new List<int>();
                    for (int i = 0; i < g.Count; i++) if (r.E[i] != before[i]) changed.Add(i);
                    rec.Changed = changed.ToArray();
                    rec.Before = new double[changed.Count];
                    for (int j = 0; j < changed.Count; j++) rec.Before[j] = before[changed[j]];
                }
                r.Asks.Add(rec);
            }
            r.Codes = TerrainPlanMaps.Codes(TerrainPlanMaps.HeightR01(g, r.E, min, max));
            r.CodesSha256 = TerrainPlanMaps.Sha256(r.Codes);
            return r;
        }

        /// <summary>The base's grid: its size and rect, texels square (the plan's grid when they agree).</summary>
        public static TerrainPlanGrid GridOf(BaseMap b)
        {
            double mx = (b.X1 - b.X0) / b.Width, my = (b.Y1 - b.Y0) / b.Height;
            if (!(mx > 0) || mx != my) throw new InvalidDataException("[GroundFileImport] the base's texels are not square (" + mx + " × " + my + " units).");
            return new TerrainPlanGrid(b.Width, b.Height, mx, b.X0, b.Y1);
        }

        /// <summary>The base's heights at its texel centres, plan order: lo + (hi − lo) × code / 65535, in that order.</summary>
        public static double[] DecodeBase(BaseMap b)
        {
            var e = new double[b.Codes.Length];
            for (int i = 0; i < e.Length; i++) e[i] = b.Lo + (b.Hi - b.Lo) * b.Codes[i] / 65535.0;
            return e;
        }

        /// <summary>A patch's heights, row 0 at the box's south edge: lo + (hi − lo) × code / 65535.</summary>
        public static double[] DecodePatch(Ask a)
        {
            var v = new double[a.Codes.Length];
            for (int i = 0; i < v.Length; i++) v[i] = a.Lo + (a.Hi - a.Lo) * a.Codes[i] / 65535.0;
            return v;
        }

        /// <summary>
        /// A patch at a point, as the file's evaluator reads it (CD's sampleP): false off the box; else the samples'
        /// bilinear, the cell clamped into the box so its north and east edges read their own samples.
        /// </summary>
        public static bool PatchAt(Ask a, double[] v, double x, double y, out double z)
        {
            double fx = (x - a.BoxX0) / a.Step, fy = (y - a.BoxY0) / a.Step;
            z = 0;
            if (!(fx >= 0 && fy >= 0 && fx <= a.Width - 1 && fy <= a.Height - 1)) return false;
            int ic = Math.Min(Math.Max((int)Math.Floor(fx), 0), a.Width - 2), jc = Math.Min(Math.Max((int)Math.Floor(fy), 0), a.Height - 2);
            double tx = fx - ic, ty = fy - jc;
            int i = jc * a.Width + ic;
            double v00 = v[i], v10 = v[i + 1], v01 = v[i + a.Width], v11 = v[i + a.Width + 1];
            double p = v00 + (v10 - v00) * tx, q = v01 + (v11 - v01) * tx;
            z = p + (q - p) * ty;
            return true;
        }

        static void LayPatch(Result r, Ask a, int k, AskRecord rec)
        {
            if (a.Codes == null || a.Width < 2 || a.Height < 2 || a.Codes.Length != a.Width * a.Height)
                throw new InvalidDataException("[GroundFileImport] " + a.Id + ": the patch's samples do not fill " + a.Width + " × " + a.Height + ".");
            if (!(a.Step > 0) || Math.Abs((a.BoxX1 - a.BoxX0) / a.Step + 1 - a.Width) > BoxTolerance || Math.Abs((a.BoxY1 - a.BoxY0) / a.Step + 1 - a.Height) > BoxTolerance)
                throw new InvalidDataException("[GroundFileImport] " + a.Id + ": its box and step do not make " + a.Width + " × " + a.Height + " samples.");
            if (!string.IsNullOrEmpty(a.PatchSha256))
            {
                string h = Sha256BigEndian(a.Codes);
                if (!string.Equals(h, a.PatchSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("[GroundFileImport] STOP: " + a.Id + "'s samples hash " + h + "; the ask says " + a.PatchSha256 + ".");
            }
            var v = DecodePatch(a);
            var g = r.Grid;
            if (!g.Win(a.BoxX0, a.BoxY0, a.BoxX1, a.BoxY1, out int r0, out int r1, out int c0, out int c1)) return;
            for (int row = r0; row < r1; row++)
            {
                double y = g.YG(row);
                for (int c = c0; c < c1; c++)
                {
                    if (!PatchAt(a, v, g.XG(c), y, out double z)) continue;
                    int i = row * g.W + c;
                    Track(rec, z - r.E[i], i);
                    r.E[i] = z;
                    r.Owner[i] = k;
                    rec.Cells++;
                }
            }
        }

        static void Reach(AskRecord rec, double x0, double y0, double x1, double y1)
        {
            rec.X0 = x0; rec.Y0 = y0; rec.X1 = x1; rec.Y1 = y1;
        }

        /// <summary>A line's reach: its box, and the texel its bilinear read touches each side.</summary>
        static void ReachOfLine(AskRecord rec, PlanPoint[] line, double mpp)
        {
            double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
            foreach (var p in line) { x0 = Math.Min(x0, p.X); y0 = Math.Min(y0, p.Y); x1 = Math.Max(x1, p.X); y1 = Math.Max(y1, p.Y); }
            Reach(rec, x0 - mpp, y0 - mpp, x1 + mpp, y1 + mpp);
        }

        static void Track(AskRecord rec, double d, int i)
        {
            if (d > rec.MaxRaise) { rec.MaxRaise = d; rec.MaxRaiseAt = i; }
            if (-d > rec.MaxCut) { rec.MaxCut = -d; rec.MaxCutAt = i; }
        }

        // ---- fix 2: the toe held at the flats' level ---------------------------------------------------------------------

        /// <summary>
        /// The beach's toe raised to the flats' level along its shore, in a band: the level is smax(0, the base, Softness)
        /// at each sample along the line, zero past its ends, smoothed along the line by a Gaussian; landward of the line the
        /// target is that level at the cell's nearest point, seaward it is the beach's own sea rule. The weight fades in and
        /// out along the line and across it; a cell past the line's ends is never touched. E ← E + w × max(0, target − E).
        /// </summary>
        static void ShoreBlend(Result r, Ask a, int k, AskRecord rec)
        {
            if (a.Line == null || a.Line.Length < 2) throw new InvalidDataException("[GroundFileImport] " + a.Id + ": a shore blend needs a line of two points or more.");
            if (!(a.SampleStep > 0) || !(a.Sigma > 0) || !(a.Softness > 0) || !(a.AlongInOver > 0) || !(a.AlongOutOver > 0) || !(a.SeaFadeOver > 0) || !(a.LandFadeOver > 0) || !(a.SeaTail > 0))
                throw new InvalidDataException("[GroundFileImport] " + a.Id + ": a shore blend's steps, sigma, softness, fades and tail must be positive.");
            var sh = new ShoreLine(a.Line, Math.Sin(a.YScaleDeg * Math.PI / 180.0));
            var level = new AlongLevel(r, sh, a);
            var g = r.Grid;
            int c0 = 0, c1 = 0, r0 = 0, r1 = 0;
            while (c0 < g.W && g.XG(c0) < a.WinX0) c0++;
            c1 = c0; while (c1 < g.W && g.XG(c1) < a.WinX1) c1++;
            while (r0 < g.H && g.YG(r0) > a.WinY1) r0++;
            r1 = r0; while (r1 < g.H && g.YG(r1) > a.WinY0) r1++;
            for (int row = r0; row < r1; row++)
            {
                double y = g.YG(row);
                for (int c = c0; c < c1; c++)
                {
                    int i = row * g.W + c;
                    sh.Near(g.XG(c), y, out double s, out double d, out double past);
                    double sm = s * sh.Length;
                    double w = Ss((sm - a.AlongIn) / a.AlongInOver) * (1 - Ss((sm - a.AlongOut) / a.AlongOutOver))
                               * Ss((d - a.SeaFade) / a.SeaFadeOver) * (1 - Ss((d - a.LandFade) / a.LandFadeOver));
                    if (past > 0) w = 0;
                    if (!(w > 0)) continue;
                    double tail = a.SeaZ * (1 - Math.Exp(Math.Min(d, 0) / a.SeaTail));
                    double t = d < 0 ? Smax(tail, r.Base[i], a.Softness) : level.At(sm);
                    double e = r.E[i], en = e + w * Math.Max(0, t - e);
                    if (en == e) continue;
                    Track(rec, en - e, i);
                    r.E[i] = en;
                    r.Owner[i] = k;
                    rec.Cells++;
                }
            }
        }

        /// <summary>The smooth maximum (CD's smax): max(a, b) rounded over a width of k.</summary>
        public static double Smax(double a, double b, double k)
        {
            double h = Clip(0.5 + 0.5 * (b - a) / k, 0, 1);
            return a + (b - a) * h + k * h * (1 - h);
        }

        /// <summary>
        /// A shore line in the beach's metric (CD's nearShore): y divided by sin 40°, so lengths along and across it are
        /// ground metres. The along fraction runs 0 to 1 by length; the distance is signed, inland positive.
        /// </summary>
        sealed class ShoreLine
        {
            readonly PlanPoint[] _p;
            readonly double[] _mx, _my, _l;
            readonly double _se;
            public readonly double[] SL;

            public ShoreLine(PlanPoint[] p, double se)
            {
                _p = p; _se = se;
                int n = p.Length;
                _mx = new double[n]; _my = new double[n]; _l = new double[n - 1]; SL = new double[n];
                for (int k = 0; k < n; k++) { _mx[k] = p[k].X; _my[k] = p[k].Y / se; }
                for (int k = 0; k + 1 < n; k++) { _l[k] = Hypot(_mx[k + 1] - _mx[k], _my[k + 1] - _my[k]); SL[k + 1] = SL[k] + _l[k]; }
            }

            public double Length => SL[SL.Length - 1];

            /// <summary>The line's point (world units) at an arc length, clamped to the line.</summary>
            public PlanPoint At(double s)
            {
                double sc = Clip(s, 0, Length);
                int k = 0;
                while (k + 1 < SL.Length - 1 && SL[k + 1] <= sc) k++;
                double u = (sc - SL[k]) / _l[k];
                return new PlanPoint(_p[k].X + (_p[k + 1].X - _p[k].X) * u, _p[k].Y + (_p[k + 1].Y - _p[k].Y) * u);
            }

            /// <summary>The nearest point's along fraction, the signed distance (m, inland +), and how far past an end (m).</summary>
            public void Near(double x, double y, out double s, out double d, out double past)
            {
                double px = x, py = y / _se, best = double.PositiveInfinity;
                int n = _mx.Length - 1;
                s = 0; d = 0; past = 0;
                for (int k = 0; k < n; k++)
                {
                    double ax = _mx[k], ay = _my[k], vx = _mx[k + 1] - ax, vy = _my[k + 1] - ay;
                    double l2 = vx * vx + vy * vy, l = Math.Sqrt(l2);
                    double t = ((px - ax) * vx + (py - ay) * vy) / l2, tc = Clip(t, 0, 1);
                    double qx = ax + vx * tc, qy = ay + vy * tc, dd = Hypot(px - qx, py - qy);
                    if (!(dd < best)) continue;
                    double cr = vx * (py - ay) - vy * (px - ax);
                    best = dd;
                    d = cr > 0 ? dd : -dd;
                    s = (SL[k] + tc * l) / Length;
                    past = k == 0 && t < 0 ? -t * l : (k == n - 1 && t > 1 ? (t - 1) * l : 0.0);
                }
            }
        }

        /// <summary>The flats' level along a shore: sampled (numpy's arange), smoothed (a centred Gaussian), read linearly.</summary>
        sealed class AlongLevel
        {
            readonly double _s0, _ds;
            readonly double[] _s, _v;

            public AlongLevel(Result r, ShoreLine sh, Ask a)
            {
                _s0 = -a.SampleRunOut;
                _ds = (_s0 + a.SampleStep) - _s0;                                  // numpy's arange: start + i × (start + step − start)
                int n = (int)Math.Floor((sh.Length + 2 * a.SampleRunOut) / a.SampleStep) + 1;
                _s = new double[n];
                var raw = new double[n];
                for (int j = 0; j < n; j++)
                {
                    double s = _s0 + j * _ds;
                    _s[j] = s;
                    if (s < 0 || s > sh.Length) continue;
                    var p = sh.At(s);
                    raw[j] = Smax(0, r.BaseAt(p.X, p.Y), a.Softness);
                }
                int half = (int)Math.Round(a.KernelSigmas * a.Sigma / a.SampleStep), m = 2 * half + 1;
                double k0 = -(a.KernelSigmas * a.Sigma), kd = (k0 + a.SampleStep) - k0;
                var g = new double[m];
                for (int j = 0; j < m; j++) { double u = (k0 + j * kd) / a.Sigma; g[j] = Math.Exp(-0.5 * (u * u)); }
                double sum = PairwiseSum(g, 0, m);
                for (int j = 0; j < m; j++) g[j] /= sum;
                _v = new double[n];
                for (int i = 0; i < n; i++)
                {
                    double acc = 0;
                    for (int j = 0; j < m; j++)
                    {
                        int q = i + j - half;
                        if (q >= 0 && q < n) acc += raw[q] * g[m - 1 - j];
                    }
                    _v[i] = acc;
                }
            }

            /// <summary>The level at an arc length (numpy's interp on the samples; the ends hold).</summary>
            public double At(double s)
            {
                int n = _s.Length;
                if (s <= _s[0]) return _v[0];
                if (s >= _s[n - 1]) return _v[n - 1];
                int j = Math.Min(Math.Max((int)Math.Floor((s - _s0) / _ds), 0), n - 2);
                while (j > 0 && _s[j] > s) j--;
                while (j < n - 2 && _s[j + 1] <= s) j++;
                double slope = (_v[j + 1] - _v[j]) / (_s[j + 1] - _s[j]);
                return slope * (s - _s[j]) + _v[j];
            }
        }

        /// <summary>numpy's pairwise summation (blocks of 128, unrolled by 8), so a normalising sum matches the prototype's.</summary>
        static double PairwiseSum(double[] a, int at, int n)
        {
            if (n < 8)
            {
                double res = 0;
                for (int i = 0; i < n; i++) res += a[at + i];
                return res;
            }
            if (n <= 128)
            {
                double r0 = a[at], r1 = a[at + 1], r2 = a[at + 2], r3 = a[at + 3], r4 = a[at + 4], r5 = a[at + 5], r6 = a[at + 6], r7 = a[at + 7];
                int i = 8;
                for (; i < n - n % 8; i += 8)
                {
                    r0 += a[at + i]; r1 += a[at + i + 1]; r2 += a[at + i + 2]; r3 += a[at + i + 3];
                    r4 += a[at + i + 4]; r5 += a[at + i + 5]; r6 += a[at + i + 6]; r7 += a[at + i + 7];
                }
                double res = ((r0 + r1) + (r2 + r3)) + ((r4 + r5) + (r6 + r7));
                for (; i < n; i++) res += a[at + i];
                return res;
            }
            int n2 = n / 2;
            n2 -= n2 % 8;
            return PairwiseSum(a, at, n2) + PairwiseSum(a, at + n2, n - n2);
        }

        // ---- fix 3: a channel's bed below the spring low ------------------------------------------------------------------

        /// <summary>
        /// A channel held along a line: at every texel the line's bilinear read touches, where the base holds water at a
        /// spring low, E ← min(E, max(the base, spring low − Margin)). It never raises, and never cuts below the base.
        /// </summary>
        static void ChannelHold(Result r, Ask a, int k, double springLow, AskRecord rec)
        {
            if (a.Line == null || a.Line.Length < 2) throw new InvalidDataException("[GroundFileImport] " + a.Id + ": a channel hold needs a line of two points or more.");
            if (!(a.FootprintStep > 0) || !(a.Margin >= 0)) throw new InvalidDataException("[GroundFileImport] " + a.Id + ": a channel hold's step must be positive and its margin not negative.");
            double held = springLow - a.Margin;
            foreach (int i in Footprint(r.Grid, a.Line, a.FootprintStep))
            {
                if (!(r.Base[i] < springLow)) continue;
                double e = r.E[i], en = Math.Min(e, Math.Max(r.Base[i], held));
                if (en == e) continue;
                Track(rec, en - e, i);
                r.E[i] = en;
                r.Owner[i] = k;
                rec.Cells++;
            }
        }

        // ---- fix 4: a closed hollow filled to its spill ------------------------------------------------------------------

        /// <summary>
        /// A closed hollow filled to its own spill: the window's cells are flooded from its border, the seed's basin is
        /// found, and each of its cells outside the kept circle is raised to the basin's spill; a cell inside the circle is
        /// held as it is. It stops when the seed is dry, when the basin reaches the window's border (it is not closed in the
        /// window), or when its spill is not the ask's level within its tolerance. It never cuts.
        /// </summary>
        static void HollowFill(Result r, Ask a, int k, AskRecord rec)
        {
            var g = r.Grid;
            if (!g.Win(a.WinX0, a.WinY0, a.WinX1, a.WinY1, out int r0, out int r1, out int c0, out int c1))
                throw new InvalidDataException("[GroundFileImport] " + a.Id + ": the window misses the map.");
            int w = c1 - c0, h = r1 - r0;
            var z = new double[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) z[y * w + x] = r.E[(r0 + y) * g.W + c0 + x];
            var lvl = TerrainPlanFlood.SpillLevels(z, w, h, double.NegativeInfinity);
            var basins = TerrainPlanFlood.Basins(z, lvl, w, h, double.NegativeInfinity, TerrainPlanFlood.WetEps);
            int sr = g.RowOf(a.CentreY) - r0, sc = g.ColOf(a.CentreX) - c0;
            if (sr < 0 || sr >= h || sc < 0 || sc >= w) throw new InvalidDataException("[GroundFileImport] " + a.Id + ": the seed lies outside the window.");
            var b = TerrainPlanFlood.BasinAt(basins, sr * w + sc);
            if (b == null) throw new InvalidDataException("[GroundFileImport] STOP: " + a.Id + ": the ground at the seed holds no water.");
            foreach (int j in b.Cells)
            {
                int y = j / w, x = j - y * w;
                if (y == 0 || y == h - 1 || x == 0 || x == w - 1) throw new InvalidDataException("[GroundFileImport] STOP: " + a.Id + ": the hollow reaches the window's edge.");
            }
            if (!(Math.Abs(b.Spill - a.Level) <= a.LevelTolerance))
                throw new InvalidDataException("[GroundFileImport] STOP: " + a.Id + ": the hollow spills at " + b.Spill.ToString("R", CultureInfo.InvariantCulture) + " m; the ask says " + a.Level.ToString("R", CultureInfo.InvariantCulture) + ".");
            rec.Level = b.Spill;
            foreach (int j in b.Cells)
            {
                int row = r0 + j / w, col = c0 + j % w, i = row * g.W + col;
                if (a.KeepReach >= 0)
                {
                    double dx = g.XG(col) - a.KeepX, dy = g.YG(row) - a.KeepY;
                    if (Math.Sqrt(dx * dx + dy * dy) <= a.KeepReach) { rec.Held++; continue; }
                }
                double e = r.E[i], en = Math.Max(e, b.Spill);
                if (en == e) continue;
                Track(rec, en - e, i);
                r.E[i] = en;
                r.Owner[i] = k;
                rec.Cells++;
            }
        }

        // ---- an offshore deep: a shelf falling away from the shore ------------------------------------------------------

        // The seeded fields an offshore deep reads, each its own: the ask's seed plus one of these.
        const int DeepSaltWander = 0, DeepSaltRelief = 11, DeepSaltHoles = 23, DeepSaltRises = 37, DeepSaltHold = 53,
                  DeepSaltCircle = 59, DeepSaltBank = 61, DeepSaltEdge = 67, DeepSaltOuter = 71, DeepSaltSector = 79;

        /// <summary>
        /// Open water deepened offshore into a shelf, never raised. A cell is open water when it stands at or under the ask's
        /// <see cref="Ask.Level"/>; every other cell is the shore. Each open cell inside the window is lowered to
        /// Level − D, never under <see cref="Ask.DeepFloor"/>, where D is built from its distance d to the nearest shore cell
        /// (the whole map's, read before the ask moves anything) wandered by a seeded field:
        /// <list type="number">
        /// <item>the shelf: (1 − exp(−s / e-fold)) × Ss(s / onset) × (DeepShelf + relief + holes − rises), s = d − from;</item>
        /// <item>its offshore limit: × Ss((reach + wander − d) / fade), a coast-following line that wanders;</item>
        /// <item>its sector: × Ss((cos(bearing off the sector's axis) + wander − none) / (full − none));</item>
        /// <item>its banks: no deeper than a seeded slope times the distance past the fairway hold and the held circle (each
        /// bulging outward by a seeded wander), nor than the edge slope times the distance inside the window's edges (held in
        /// by a seeded wander), each run ramped so its slope comes in from level (no hard foot for the water to draw), each
        /// joined by a smooth minimum.</item>
        /// </list>
        /// A shore cell is never touched, nor a cell already at or under the floor, so the ask cannot reach the harbour, a flat,
        /// a beach or a creek; no cell within the fairway hold or the held circle moves. The order cells are visited in cannot
        /// matter: the distances are read first and an open cell stays open.
        /// </summary>
        static void OffshoreDeep(Result r, Ask a, int k, AskRecord rec)
        {
            string id = "[GroundFileImport] " + a.Id + ": an offshore deep's ";
            if (!(a.DeepFloor < a.Level)) throw new InvalidDataException(id + "floor must lie under its level.");
            if (!(a.DeepShelf >= 0) || !(a.DeepFrom >= 0) || !(a.DeepEFold > 0) || !(a.DeepOnset >= 0))
                throw new InvalidDataException(id + "shelf depth and run must be 0 or more, and its e-folding run positive.");
            if (!Waves(a.DeepWander, a.DeepWanderLambda) || !Waves(a.DeepReliefAmp, a.DeepReliefLambda) || !Waves(a.DeepHoleAmp, a.DeepHoleLambda) ||
                !Waves(a.DeepRiseAmp, a.DeepRiseLambda) || !Waves(a.DeepHoldWander, a.DeepHoldLambda) || !Waves(a.DeepEdgeIn, a.DeepEdgeLambda))
                throw new InvalidDataException(id + "wanders must be 0 or more, each with a positive wavelength.");
            if ((a.DeepHoleAmp > 0 && !(a.DeepHoleOver > 0)) || (a.DeepRiseAmp > 0 && !(a.DeepRiseOver > 0)))
                throw new InvalidDataException(id + "holes and rises must come in over a positive span.");
            if (a.DeepOuterReach > 0 && (!(a.DeepOuterFade > 0) || !Waves(a.DeepOuterWander, a.DeepOuterLambda)))
                throw new InvalidDataException(id + "offshore limit must fade over a positive width, its wander with a positive wavelength.");
            bool sector = a.DeepSectorFull != a.DeepSectorNone;
            if (sector && (!(a.DeepSectorFull > a.DeepSectorNone) || !Waves(a.DeepSectorWander, a.DeepSectorLambda)))
                throw new InvalidDataException(id + "sector must be whole above where it is gone, its wander with a positive wavelength.");
            if (!(a.DeepHoldHalfWidth >= 0) || !(a.DeepBankMin > 0) || !(a.DeepBankMax >= a.DeepBankMin) || !(a.DeepBankLambda > 0) ||
                !(a.DeepEdgeBank > 0) || !(a.DeepBlend > 0) || !(a.DeepBankRamp >= 0) || !(a.DeepEdgeRamp >= 0))
                throw new InvalidDataException(id + "hold and ramps cannot be negative, and its banks, edge slope and blend must be positive.");
            if (!(a.WinX1 > a.WinX0) || !(a.WinY1 > a.WinY0)) throw new InvalidDataException(id + "window is empty.");
            var g = r.Grid;
            if (!g.Win(a.WinX0, a.WinY0, a.WinX1, a.WinY1, out int r0, out int r1, out int c0, out int c1))
                throw new InvalidDataException("[GroundFileImport] " + a.Id + ": the window misses the map.");
            double[] dist = DistanceToShore(r.E, g, a.Level);
            bool fairway = a.DeepHoldHalfWidth > 0 && a.Line != null && a.Line.Length >= 2;
            double bearing = Radians(a.DeepSectorBearing);
            for (int row = r0; row < r1; row++)
            {
                double y = g.YG(row);
                for (int c = c0; c < c1; c++)
                {
                    int i = row * g.W + c;
                    double e = r.E[i];
                    if (!(e <= a.Level) || !(e > a.DeepFloor)) continue;
                    double x = g.XG(c);
                    double inside = Math.Min(Math.Min(x - a.WinX0, a.WinX1 - x), Math.Min(y - a.WinY0, a.WinY1 - y));
                    if (!(inside > 0)) continue;

                    // the holds first: nothing within them moves
                    double bank = a.DeepBankMin + (a.DeepBankMax - a.DeepBankMin) * 0.5 * (1 + Clip(SNoise(x, y, a.Seed + DeepSaltBank, a.DeepBankLambda), -1, 1));
                    double held = double.PositiveInfinity;
                    if (fairway)
                        held = DistanceToPolyline(a.Line, x, y) - a.DeepHoldHalfWidth - Bulge(a.DeepHoldWander, x, y, a.Seed + DeepSaltHold, a.DeepHoldLambda);
                    if (a.Reach > 0)
                    {
                        double dx = x - a.CentreX, dy = y - a.CentreY;
                        held = Math.Min(held, Math.Sqrt(dx * dx + dy * dy) - a.Reach - Bulge(a.DeepHoldWander, x, y, a.Seed + DeepSaltCircle, a.DeepHoldLambda));
                    }
                    if (!(held > 0)) { rec.Held++; continue; }

                    // the shelf
                    double d = dist[i] + (a.DeepWander > 0 ? a.DeepWander * SNoise(x, y, a.Seed + DeepSaltWander, a.DeepWanderLambda) : 0);
                    double s = Math.Max(0, d - a.DeepFrom);
                    double prof = (1 - Math.Exp(-s / a.DeepEFold)) * (a.DeepOnset > 0 ? Ss(s / a.DeepOnset) : 1);
                    double depth = a.DeepShelf;
                    if (a.DeepReliefAmp > 0) depth += a.DeepReliefAmp * SNoise(x, y, a.Seed + DeepSaltRelief, a.DeepReliefLambda);
                    if (a.DeepHoleAmp > 0) depth += a.DeepHoleAmp * Ss((SNoise(x, y, a.Seed + DeepSaltHoles, a.DeepHoleLambda) - a.DeepHoleFrom) / a.DeepHoleOver);
                    if (a.DeepRiseAmp > 0) depth -= a.DeepRiseAmp * Ss((SNoise(x, y, a.Seed + DeepSaltRises, a.DeepRiseLambda) - a.DeepRiseFrom) / a.DeepRiseOver);
                    double D = prof * Math.Max(0, depth);
                    if (a.DeepOuterReach > 0)
                    {
                        double reach = a.DeepOuterReach + (a.DeepOuterWander > 0 ? a.DeepOuterWander * SNoise(x, y, a.Seed + DeepSaltOuter, a.DeepOuterLambda) : 0);
                        D *= Ss((reach - dist[i]) / a.DeepOuterFade);
                    }
                    if (sector)
                    {
                        double cosOff = Math.Cos(Math.Atan2(y - a.DeepSectorY, x - a.DeepSectorX) - bearing) +
                                        (a.DeepSectorWander > 0 ? a.DeepSectorWander * SNoise(x, y, a.Seed + DeepSaltSector, a.DeepSectorLambda) : 0);
                        D *= Ss((cosOff - a.DeepSectorNone) / (a.DeepSectorFull - a.DeepSectorNone));
                    }

                    // the banks: beyond the holds and inside the window's edges, no steeper than their slopes
                    if (!double.IsPositiveInfinity(held)) D = Smin(D, bank * Ramped(held, a.DeepBankRamp), a.DeepBlend);
                    double edge = inside - Inset(a.DeepEdgeIn, x, y, a.Seed + DeepSaltEdge, a.DeepEdgeLambda);
                    D = Math.Max(0, Smin(D, a.DeepEdgeBank * Ramped(Math.Max(0, edge), a.DeepEdgeRamp), a.DeepBlend));

                    double en = Math.Max(a.DeepFloor, Math.Min(e, a.Level - D));
                    if (!(en < e)) continue;
                    Track(rec, en - e, i);
                    r.E[i] = en;
                    r.Owner[i] = k;
                    rec.Cells++;
                }
            }
        }

        /// <summary>A wander of 0 or more with, when it wanders, a positive wavelength.</summary>
        static bool Waves(double amplitude, double lambda) => amplitude >= 0 && (amplitude == 0 || lambda > 0);

        /// <summary>A seeded bulge of 0 to <paramref name="amplitude"/> (m): the field's positive half, so it only ever pushes out.</summary>
        static double Bulge(double amplitude, double x, double y, long seed, double lambda) =>
            amplitude > 0 ? amplitude * Clip(SNoise(x, y, seed, lambda), 0, 1) : 0;

        /// <summary>
        /// The run h (m) past a bank's foot as the bank reads it: h²/2r over the first r m, so the slope comes in from level,
        /// then h − r/2, so it meets the full slope with no kink. An r of 0 reads h itself.
        /// </summary>
        static double Ramped(double h, double r) => r > 0 && h < r ? h * h / (2 * r) : h - Math.Max(0, r) / 2;

        /// <summary>A seeded inset of 0 to <paramref name="amplitude"/> (m) over the field's whole swing, so an edge wanders both ways about its middle.</summary>
        static double Inset(double amplitude, double x, double y, long seed, double lambda) =>
            amplitude > 0 ? amplitude * 0.5 * (1 + Clip(SNoise(x, y, seed, lambda), -1, 1)) : 0;

        /// <summary>The distance (world units) from (x, y) to the nearest point of the polyline <paramref name="p"/>.</summary>
        public static double DistanceToPolyline(PlanPoint[] p, double x, double y)
        {
            double best = double.PositiveInfinity;
            for (int s = 0; s + 1 < p.Length; s++)
            {
                double ex = p[s + 1].X - p[s].X, ey = p[s + 1].Y - p[s].Y, len2 = ex * ex + ey * ey;
                double t = len2 > 0 ? Math.Max(0, Math.Min(1, ((x - p[s].X) * ex + (y - p[s].Y) * ey) / len2)) : 0;
                double dx = x - (p[s].X + t * ex), dy = y - (p[s].Y + t * ey);
                best = Math.Min(best, Math.Sqrt(dx * dx + dy * dy));
            }
            return best;
        }

        /// <summary>
        /// Every cell's distance (world units, plan order) to the nearest cell standing above <paramref name="level"/>, centre
        /// to centre: the exact Euclidean distance transform (Felzenszwalb and Huttenlocher), a column pass then a row pass, in
        /// doubles, so it is a pure function of the ground. A map with no such cell answers +infinity everywhere.
        /// </summary>
        public static double[] DistanceToShore(double[] e, TerrainPlanGrid g, double level)
        {
            const double Far = 1e20;
            int w = g.W, h = g.H, n = Math.Max(w, h);
            var f = new double[g.Count];
            bool any = false;
            for (int i = 0; i < f.Length; i++) { bool shore = !(e[i] <= level); f[i] = shore ? 0 : Far; any |= shore; }
            var o = new double[f.Length];
            if (!any) { for (int i = 0; i < o.Length; i++) o[i] = double.PositiveInfinity; return o; }
            var line = new double[n]; var dt = new double[n]; var v = new int[n]; var z = new double[n + 1];
            for (int c = 0; c < w; c++)
            {
                for (int row = 0; row < h; row++) line[row] = f[row * w + c];
                Edt1(line, h, dt, v, z);
                for (int row = 0; row < h; row++) f[row * w + c] = dt[row];
            }
            for (int row = 0; row < h; row++)
            {
                Array.Copy(f, row * w, line, 0, w);
                Edt1(line, w, dt, v, z);
                for (int c = 0; c < w; c++) o[row * w + c] = Math.Sqrt(dt[c]) * g.Mpp;
            }
            return o;
        }

        /// <summary>One line of the squared distance transform: the lower envelope of the parabolas (q − p)² + f(p).</summary>
        static void Edt1(double[] f, int n, double[] d, int[] v, double[] z)
        {
            int k = 0;
            v[0] = 0; z[0] = double.NegativeInfinity; z[1] = double.PositiveInfinity;
            for (int q = 1; q < n; q++)
            {
                double s = ((f[q] + (double)q * q) - (f[v[k]] + (double)v[k] * v[k])) / (2.0 * q - 2.0 * v[k]);
                while (s <= z[k])
                {
                    k--;
                    s = ((f[q] + (double)q * q) - (f[v[k]] + (double)v[k] * v[k])) / (2.0 * q - 2.0 * v[k]);
                }
                k++;
                v[k] = q; z[k] = s; z[k + 1] = double.PositiveInfinity;
            }
            k = 0;
            for (int q = 0; q < n; q++)
            {
                while (z[k + 1] < q) k++;
                double dq = q - v[k];
                d[q] = dq * dq + f[v[k]];
            }
        }

        // ---- a brook's bed down the beach --------------------------------------------------------------------------------

        /// <summary>The bed's line: the brook's points and run-out as the derivation draws a brook (Catmull-Rom), at the ask's step.</summary>
        public static PlanLine BedLine(Ask a) => Catmull(a.Line, a.SampleStep);

        /// <summary>
        /// The bed's bank level along its line, at the line's samples: the ground on the line, smoothed along it by a
        /// Gaussian of <see cref="Ask.Sigma"/> (cut at three sigmas, renormalised at the ends), then never climbing downstream:
        /// a dip on the line is filled to the lip below it (the water spills over the lip and on), never cut to the dip's floor.
        /// </summary>
        public static double[] BankLevels(Result r, Ask a, PlanLine line)
        {
            int n = line.R.Length;
            var raw = new double[n];
            for (int j = 0; j < n; j++) raw[j] = r.Bilinear(r.E, line.R[j].X, line.R[j].Y);
            double sig = a.Sigma / a.SampleStep;
            int half = (int)Math.Ceiling(3 * sig);
            var bank = new double[n];
            for (int j = 0; j < n; j++)
            {
                double acc = 0, wsum = 0;
                for (int q = Math.Max(0, j - half); q <= Math.Min(n - 1, j + half); q++)
                {
                    double u = (q - j) / sig, w = Math.Exp(-0.5 * u * u);
                    acc += raw[q] * w; wsum += w;
                }
                bank[j] = acc / wsum;
            }
            for (int j = n - 2; j >= 0; j--) bank[j] = Math.Max(bank[j], bank[j + 1]);
            return bank;
        }

        /// <summary>
        /// The dish's half-width on one side at an arc length: the start's to the end's by length, each bank wandering in
        /// and out by up to <see cref="Ask.Wander"/> of it (snoise along the line at twice its spread, clipped; its own seed per side).
        /// </summary>
        public static double BedHalfWidth(Ask a, double along, double length, double side)
        {
            double hw = a.HalfWidthFrom + (a.HalfWidthTo - a.HalfWidthFrom) * Clip(along / length, 0, 1);
            if (!(a.Wander > 0)) return hw;
            return hw * (1 + a.Wander * Clip(2 * SNoise(along, 0, a.Seed + (side > 0 ? 1 : 0), a.WanderLambda), -1, 1));
        }

        /// <summary>
        /// The share of the bed's depth (and of the brook's water over it) at an arc length: 1 down to the brook's last point, then
        /// linear to <see cref="Ask.ShallowTo"/> at the line's end.
        /// </summary>
        public static double ShallowAt(Ask a, PlanLine line, double u)
        {
            if (!(a.ShallowTo < 1) || a.RunOutFrom < 0 || line.Knots == null || line.Knots.Length == 0) return 1;
            double uR = line.Knots[Math.Min(a.RunOutFrom, line.Knots.Length - 1)], L = line.Length;
            if (!(L > uR)) return 1;
            return 1 + (a.ShallowTo - 1) * Clip((u - uR) / (L - uR), 0, 1);
        }

        /// <summary>
        /// The braid bar's raise of the bed at an arc length and a signed offset across the line: a cosine ridge
        /// <see cref="Ask.BraidHalf"/> each side of its middle, which sits <see cref="Ask.BraidOffset"/> to the seed's side and wanders
        /// by half its half-width; it rises and falls as sin π over its length, so the two threads part and rejoin.
        /// </summary>
        public static double BraidRaise(Ask a, double L, double u, double across)
        {
            if (!(a.BraidHeight > 0)) return 0;
            double t = (u - (L - a.BraidMid - a.BraidLength / 2)) / a.BraidLength;
            if (!(t > 0 && t < 1)) return 0;
            double sideOf = (a.Seed & 1) == 0 ? 1 : -1;
            double mid = sideOf * a.BraidOffset + 0.5 * a.BraidHalf * Clip(SNoise(u, 0, a.Seed + 2, a.WanderLambda), -1, 1);
            double q = Math.Abs(across - mid) / a.BraidHalf;
            if (!(q < 1)) return 0;
            return a.BraidHeight * Math.Sin(Math.PI * t) * (0.5 + 0.5 * Math.Cos(Math.PI * q));
        }

        /// <summary>
        /// A brook's bed cut down the beach (cut and fill). Along the line the bank level is <see cref="BankLevels"/>;
        /// across it, a flat floor <see cref="Ask.BedDepth"/> under that level out to <see cref="Ask.Floor"/>, then the ground
        /// that level less BedDepth × (½ + ½ cos πt), t the distance past the floor over the rest of the half-width, so the bed is
        /// level from bank to bank and its middle (the brook's line) is its floor; past the
        /// dish it blends back to the ground over <see cref="Ask.BankWidth"/>. The whole fades in from the line's start and
        /// out before its end; a cell past either end is never touched. A brook's water laid on its line then meets this
        /// ground in a smooth, even edge on both sides, wherever the beach slopes across it.
        /// </summary>
        static void BrookBed(Result r, Ask a, int k, AskRecord rec)
        {
            if (a.Line == null || a.Line.Length < 2) throw new InvalidDataException("[GroundFileImport] " + a.Id + ": a brook's bed needs a line of two points or more.");
            if (!(a.SampleStep > 0) || !(a.Sigma > 0) || !(a.HalfWidthFrom > 0) || !(a.HalfWidthTo > 0) || !(a.BedDepth > 0) || !(a.BankWidth > 0) ||
                !(a.Wander >= 0 && a.Wander < 1) || !(a.WanderLambda > 0) || !(a.FadeIn >= 0) || !(a.FadeOut >= 0) ||
                !(a.Floor >= 0 && a.Floor < Math.Min(a.HalfWidthFrom, a.HalfWidthTo) * (1 - a.Wander)) ||
                !(a.ShallowTo > 0 && a.ShallowTo <= 1) || !(a.BraidMid >= 0) || !(a.BraidLength >= 0) || !(a.BraidHeight >= 0) ||
                !(a.BraidHalf >= 0) || !(a.BraidOffset >= 0) || (a.BraidHeight > 0 && !(a.BraidHalf > 0 && a.BraidLength > 0)))
                throw new InvalidDataException("[GroundFileImport] " + a.Id + ": a brook's bed needs a positive step, sigma, half-widths, depth, bank and wavelength, a wander under 1, fades not negative, a floor narrower than its narrowest half-width, a shallowing share in (0, 1], and a braid bar's dials not negative (a length and half-width when it has a height).");
            var g = r.Grid;
            var line = BedLine(a);
            var bank = BankLevels(r, a, line);
            double L = line.Length, reachM = Math.Max(a.HalfWidthFrom, a.HalfWidthTo) * (1 + a.Wander) + a.BankWidth;
            Reach(rec, line.MinX - reachM, line.MinY - reachM, line.MaxX + reachM, line.MaxY + reachM);
            if (!g.Win(rec.X0, rec.Y0, rec.X1, rec.Y1, out int r0, out int r1, out int c0, out int c1)) return;
            int hint = -1;
            for (int row = r0; row < r1; row++)
            {
                double y = g.YG(row);
                for (int c = c0; c < c1; c++)
                {
                    line.Query(g.XG(c), y, ref hint, out double d, out double side, out double u);
                    if (!(u > 0 && u < L) || !(d <= reachM)) continue;
                    double fade = (a.FadeIn > 0 ? Ss(u / a.FadeIn) : 1) * (a.FadeOut > 0 ? Ss((L - u) / a.FadeOut) : 1);
                    double hw = BedHalfWidth(a, u, L, side), zb = Interp(u, line.S, bank), target, w;
                    double dep = a.BedDepth * ShallowAt(a, line, u);
                    if (d <= a.Floor) { target = zb - dep; w = 1; }
                    else if (d <= hw) { target = zb - dep * (0.5 + 0.5 * Math.Cos(Math.PI * (d - a.Floor) / (hw - a.Floor))); w = 1; }
                    else { target = zb; w = 1 - Ss((d - hw) / a.BankWidth); }
                    if (d <= hw) target += BraidRaise(a, L, u, side > 0 ? d : -d);
                    w *= fade;
                    if (!(w > 0)) continue;
                    int i = row * g.W + c;
                    double e = r.E[i], en = e + w * (target - e);
                    if (e >= a.DryAbove) en = Math.Max(en, a.DryAbove);         // dry sand is never cut under its level
                    if (en == e) continue;
                    Track(rec, en - e, i);
                    r.E[i] = en;
                    r.Owner[i] = k;
                    rec.Cells++;
                }
            }
        }

        /// <summary>
        /// The texels a line's bilinear read touches: the line walked at <paramref name="step"/> (numpy's linspace per
        /// segment), and each point's 2 × 2 cells. Plan order, sorted.
        /// </summary>
        public static SortedSet<int> Footprint(TerrainPlanGrid g, PlanPoint[] line, double step)
        {
            var o = new SortedSet<int>();
            for (int s = 0; s + 1 < line.Length; s++)
            {
                double ax = line[s].X, ay = line[s].Y, bx = line[s + 1].X, by = line[s + 1].Y;
                int n = Math.Max(2, (int)Math.Ceiling(Hypot(bx - ax, by - ay) / step) + 1);
                double dt = 1.0 / (n - 1);
                for (int j = 0; j < n; j++)
                {
                    double t = j == n - 1 ? 1.0 : j * dt;
                    double x = ax + (bx - ax) * t, y = ay + (by - ay) * t;
                    int i0 = (int)Math.Floor((x - g.X0) / g.Mpp - 0.5), j0 = (int)Math.Floor((g.Y1 - y) / g.Mpp - 0.5);
                    for (int jj = j0; jj <= j0 + 1; jj++)
                    for (int ii = i0; ii <= i0 + 1; ii++)
                        if (ii >= 0 && ii < g.W && jj >= 0 && jj < g.H) o.Add(jj * g.W + ii);
                }
            }
            return o;
        }

        // ---- the losses and the hashes ----------------------------------------------------------------------------------

        /// <summary>One patch's loss: its own samples where it wins, against the R16 read back bilinearly at them.</summary>
        public sealed class Loss
        {
            public string Id = "";
            public int Samples, Wins;
            public double Max, Sample, Read;
            public PlanPoint At;
            public int[] Over;
        }

        /// <summary>
        /// Each patch's loss on an import's codes: at each of its samples that no later patch covers, the sample against the
        /// R16 decoded (PaintedHeightField.DecodeElevation) and read bilinearly there; counts past each of <paramref name="over"/> (m).
        /// </summary>
        public static List<Loss> Losses(Result r, IList<Ask> asks, float min, float max, double[] over)
        {
            var g = r.Grid;
            var dec = new double[g.Count];
            for (int i = 0; i < g.Count; i++) dec[i] = TerrainPlanMaps.Decode(r.Codes[TerrainPlanMaps.Pixel(g, i)], min, max);
            var o = new List<Loss>();
            var values = new Dictionary<int, double[]>();
            for (int k = 0; k < asks.Count; k++) if (asks[k].Kind == GroundAskKind.Patch) values[k] = DecodePatch(asks[k]);
            for (int k = 0; k < asks.Count; k++)
            {
                var a = asks[k];
                if (a.Kind != GroundAskKind.Patch) continue;
                var v = values[k];
                var L = new Loss { Id = a.Id, Samples = v.Length, Over = new int[over.Length] };
                for (int jy = 0; jy < a.Height; jy++)
                for (int ix = 0; ix < a.Width; ix++)
                {
                    double x = a.BoxX0 + ix * a.Step, y = a.BoxY0 + jy * a.Step;
                    bool later = false;
                    for (int k2 = k + 1; k2 < asks.Count && !later; k2++)
                        if (asks[k2].Kind == GroundAskKind.Patch && PatchAt(asks[k2], values[k2], x, y, out _)) later = true;
                    if (later) continue;
                    L.Wins++;
                    double s = v[jy * a.Width + ix], rb = r.Bilinear(dec, x, y), d = Math.Abs(rb - s);
                    for (int t = 0; t < over.Length; t++) if (d > over[t]) L.Over[t]++;
                    if (d > L.Max) { L.Max = d; L.At = new PlanPoint(x, y); L.Sample = s; L.Read = rb; }
                }
                o.Add(L);
            }
            return o;
        }

        /// <summary>SHA-256 of 16-bit samples as big-endian bytes, in the order given (the file's pixelsSha256 and a patch's hash).</summary>
        public static string Sha256BigEndian(ushort[] codes)
        {
            var b = new byte[codes.Length * 2];
            for (int i = 0; i < codes.Length; i++) { b[2 * i] = (byte)(codes[i] >> 8); b[2 * i + 1] = (byte)codes[i]; }
            using (var h = SHA256.Create()) return TerrainPlanResult.Hex(h.ComputeHash(b));
        }
    }
}
