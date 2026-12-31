using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>How the sail stands this frame. The boom is signed: + to starboard, - to port.</summary>
    public struct SailPose
    {
        /// <summary>0 lowered and rolled on the boom, 1 full up the mast.</summary>
        public float Hoist;
        public float BoomDegrees;
        /// <summary>-1 the sail is to port, +1 to starboard.</summary>
        public float Side;
        public float Fill;
        public float Luff;
        /// <summary>Signed, + leans to starboard.</summary>
        public float HeelDegrees;
        public bool InIrons;
    }

    /// <summary>
    /// The dinghy rig's own pose law and cloth (docs/art/rigs/dinghyIsoRig.js: sailPose, sailPoint and the
    /// sail half of dynamic), in the same face order as her baked sail fitting, so a face's paint and
    /// shading come from the bake and only its corners move. Pure and allocation-free.
    /// </summary>
    public static class SailRigMath
    {
        public const float SailUpAt = 0.02f, RolledUnder = 0.98f, CalmKnots = 0.5f, FlutterFrames = 8f;
        const int LuffCells = 8, ChordCells = 4, StripCells = ChordCells * 2;
        const float Deg = Mathf.Deg2Rad, Tau = 2f * Mathf.PI;

        /// <summary>
        /// The rig's sailPose. <paramref name="apparentDeg"/> is signed, + over the starboard bow (the sail
        /// sets to port); <paramref name="frame"/> is the flutter phase in the rig's eighths. Whether she
        /// is in irons is the CALLER's: the game asks <see cref="BoatController.DrawnInIrons"/>, the one
        /// place that rules it.
        /// </summary>
        public static SailPose Pose(SailRigDef rig, float apparentDeg, float apparentKn, float mainSheet,
                                    float hoist, bool inIrons, bool manned, float frame)
        {
            float awa = Mathf.Repeat(apparentDeg + 180f, 360f) - 180f, a = Mathf.Abs(awa);
            hoist = Mathf.Clamp01(hoist);
            bool up = hoist > SailUpAt, calm = apparentKn <= CalmKnots;
            bool irons = up && inIrons && !calm;
            float side = awa >= 0f ? -1f : 1f;
            float boom = up ? Mathf.Max(0f, Mathf.Min(4f + 82f * (1f - Mathf.Clamp01(mainSheet)), a - 6f)) : 0f;
            if (irons)
            {
                float swing = Mathf.Sin(Tau * (frame + 0.5f) / FlutterFrames);
                boom = rig.IronsBoomDegrees * Mathf.Abs(swing);
                side = swing >= 0f ? 1f : -1f;
            }
            float aoa = irons ? 0f : a - boom;
            float fill = up && !irons ? Mathf.Clamp01((aoa - 5f) / 13f) * Mathf.Clamp01(apparentKn / 6f) : 0f;
            float luff = !up || calm ? 0f : irons ? 1f : Mathf.Clamp01((8f - aoa) / 8f);
            float k = a <= 100f ? 1f : 1f - 0.65f * (a - 100f) / 80f;
            float cap = manned ? rig.HeelMaxDegrees : rig.HeelUnmannedMaxDegrees;
            float heel = up
                ? Mathf.Min(cap, rig.HeelPerKnotSquared * apparentKn * apparentKn * k * hoist * (0.25f + 0.75f * fill))
                  * (irons ? 0.15f : 1f)
                : 0f;
            return new SailPose { Hoist = hoist, BoomDegrees = side * boom, Side = side, Fill = fill, Luff = luff,
                                  HeelDegrees = side * heel, InIrons = irons };
        }

        /// <summary>A point of the cloth: s up the luff, t from the luff to the leech.</summary>
        public static Vector3 ClothPoint(SailRigDef rig, in SailPose p, float frame, float s, float t) =>
            ClothPoint(rig, p, frame, s, t, ChordAt(rig, s), BellyAlong(t) * BellyUp(s), Mathf.Sin(Mathf.PI * t));

        /// <summary>The cloth's breadth at height <paramref name="s"/>, full up.</summary>
        internal static float ChordAt(SailRigDef rig, float s) =>
            rig.HeadWidth + (rig.FootLength - rig.HeadWidth) * Mathf.Pow(Mathf.Max(0f, 1f - s), 0.9f)
            + rig.RoachDepth * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Max(0f, s), 0.8f));

        internal static float BellyAlong(float t) => Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Max(0f, t), 0.8f));
        internal static float BellyUp(float s) => Mathf.Min(1f, s * 5f + 0.15f);

        /// <summary>The same point with what only <paramref name="s"/> and <paramref name="t"/> decide
        /// already worked out, for a sheet that lays the same places every frame.</summary>
        internal static Vector3 ClothPoint(SailRigDef rig, in SailPose p, float frame, float s, float t,
                                           float chordAt, float bellyAt, float flogAt)
        {
            float chord = chordAt * (0.35f + 0.65f * p.Hoist);
            float angle = p.BoomDegrees * (1f + 0.22f * s * t) * Deg;
            float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
            float belly = p.Fill * 0.11f * chord * bellyAt;
            float flog = p.Luff * 0.045f * chord * Mathf.Sin(Tau * frame / FlutterFrames + 5f * t + 3f * s) * flogAt;
            float c = chord * t, o = (belly + flog) * p.Side;
            return new Vector3(sin * c + cos * o, rig.MastY - rig.GooseneckAft - cos * c + sin * o,
                               rig.GooseneckZ + rig.TackAboveBoom + s * rig.LuffLength * p.Hoist - 0.03f * t * (1f - s));
        }

        /// <summary>A point along the boom, 0 the mast, 1 the end.</summary>
        public static Vector3 BoomPoint(SailRigDef rig, float boomDegrees, float share) =>
            new Vector3(Mathf.Sin(boomDegrees * Deg) * share * rig.BoomLength,
                        rig.MastY - Mathf.Cos(boomDegrees * Deg) * share * rig.BoomLength, rig.GooseneckZ);

        /// <summary>The tiller's fore end with the rudder at <paramref name="rudderDegrees"/> (+ = the
        /// blade's trailing edge to starboard, which turns her to starboard).</summary>
        public static Vector3 TillerEnd(SailRigDef rig, float rudderDegrees) =>
            rig.TillerRoot + new Vector3(-Mathf.Sin(rudderDegrees * Deg) * rig.TillerLength,
                                         Mathf.Cos(rudderDegrees * Deg) * rig.TillerLength, rig.TillerRise);

        /// <summary>The extension's free end: out to the helm's side with the sail up, folded back along the
        /// tiller with it down. <paramref name="helmSide"/> runs -1 port to +1 starboard.</summary>
        public static Vector3 ExtensionEnd(SailRigDef rig, float rudderDegrees, float helmSide, bool sailUp)
        {
            Vector3 end = TillerEnd(rig, rudderDegrees);
            if (!sailUp)
                return end + new Vector3(Mathf.Sin(rudderDegrees * Deg) * rig.ExtensionLength,
                                         -Mathf.Cos(rudderDegrees * Deg) * rig.ExtensionLength, 0.035f);
            var reach = new Vector3(rig.ExtensionReach.x * Mathf.Clamp(helmSide, -1f, 1f), rig.ExtensionReach.y, rig.ExtensionReach.z);
            return end + reach.normalized * rig.ExtensionLength;
        }

        /// <summary>How many four-cornered faces the whole rig is: the baked fitting must hold exactly these.</summary>
        public static int QuadCount(SailRigDef rig) => FittingQuads + ClothQuads(rig);

        const int BoomQuads = 6;

        /// <summary>Every face but the cloth's and its strips': the boom, then the roll, its ties, the
        /// sheet, the kicker and the tiller extension.</summary>
        internal const int FittingQuads = BoomQuads + 6 + 3 * 6 + 4 + 4 + 6;

        static int ClothQuads(SailRigDef rig) =>
            2 * LuffCells * ChordCells + 2 * StripCells * (rig.SeamHeights.Length + 1 + rig.BattenHeights.Length);

        // Where the baked fitting keeps each face, in the order Lay lays them.
        internal static int BakedFittingQuad(SailRigDef rig, int fitting) =>
            fitting < BoomQuads ? fitting : fitting + ClothQuads(rig);

        internal static int BakedClothQuad(float s, float t) =>
            BoomQuads + 2 * (Mathf.Min((int)(s * LuffCells), LuffCells - 1) * ChordCells
                             + Mathf.Min((int)(t * ChordCells), ChordCells - 1));

        /// <summary>Strips in Lay's order: the seams, the reef band, the battens. A strip is one paint throughout.</summary>
        internal static int BakedStripQuad(int strip) =>
            BoomQuads + 2 * LuffCells * ChordCells + 2 * StripCells * strip;

        /// <summary>
        /// Lay every face, four corners each, in the baked fitting's order: the boom; the cloth and its
        /// seams, reef band and battens, each seen from both sides; the rolled sail and its three ties; the
        /// sheet; the kicker; the tiller extension. A part that is not there this frame (the cloth when
        /// lowered, the roll when hoisted) closes to a point, so the counts never change.
        /// </summary>
        public static void Lay(SailRigDef rig, in SailPose p, float frame, float rudderDegrees, float helmSide,
                               Vector3[] vertices, Vector3[] normals)
        {
            var w = new Writer(vertices, normals);
            LayBoom(ref w, rig, p);
            LayCloth(ref w, rig, p, frame);
            LayRest(ref w, rig, p, rudderDegrees, helmSide);
        }

        /// <summary>
        /// The same sail as the game draws it: the boom and the rest exactly as <see cref="Lay"/>, then the
        /// cloth as <paramref name="sheet"/>, whose seams are cut into it (see <see cref="SailSheet"/>).
        /// </summary>
        public static void LayDrawn(SailRigDef rig, in SailPose p, float frame, float rudderDegrees, float helmSide,
                                    SailSheet sheet, Vector3[] vertices, Vector3[] normals)
        {
            var w = new Writer(vertices, normals);
            LayBoom(ref w, rig, p);
            LayRest(ref w, rig, p, rudderDegrees, helmSide);
            sheet.Lay(p, frame, vertices, normals, FittingQuads * 4);
        }

        static void LayBoom(ref Writer w, SailRigDef rig, in SailPose p) =>
            w.Bar(new Vector3(0f, rig.MastY - rig.GooseneckAft, rig.GooseneckZ), BoomPoint(rig, p.BoomDegrees, 1f),
                  rig.BoomRadius, rig.BoomRadius * 0.85f, true);

        static void LayCloth(ref Writer w, SailRigDef rig, in SailPose p, float frame)
        {
            float a = p.BoomDegrees * Deg;
            bool up = p.Hoist > SailUpAt;
            var facing = new Vector3(p.Side * Mathf.Cos(a), p.Side * Mathf.Sin(a), 0.05f);
            for (int i = 0; i < LuffCells; i++)
                for (int j = 0; j < ChordCells; j++)
                    Cloth(ref w, rig, p, frame, up, (float)i / LuffCells, (i + 1f) / LuffCells,
                          (float)j / ChordCells, (j + 1f) / ChordCells, facing);
            for (int i = 0; i < rig.SeamHeights.Length; i++)
                Strip(ref w, rig, p, frame, up, rig.SeamHeights[i], rig.SeamHalfHeight, 0f, facing);
            Strip(ref w, rig, p, frame, up, rig.ReefHeight, rig.ReefHalfHeight, 0f, facing);
            for (int i = 0; i < rig.BattenHeights.Length; i++)
                Strip(ref w, rig, p, frame, up, rig.BattenHeights[i], rig.BattenHalfHeight, rig.BattenInner, facing);
        }

        static void LayRest(ref Writer w, SailRigDef rig, in SailPose p, float rudderDegrees, float helmSide)
        {
            float a = p.BoomDegrees * Deg;
            if (p.Hoist < RolledUnder)
            {
                float r = 0.035f + 0.05f * (1f - p.Hoist);
                Vector3 r0 = BoomPoint(rig, p.BoomDegrees, 0.06f), r1 = BoomPoint(rig, p.BoomDegrees, 0.94f);
                r0.z += rig.BoomRadius + r;
                r1.z += rig.BoomRadius + r * 0.8f;
                w.Bar(r0, r1, r, r * 0.8f, true);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 c = BoomPoint(rig, p.BoomDegrees, 0.22f + 0.28f * i);
                    c.z += rig.BoomRadius + r * 0.9f;
                    w.Box(c, new Vector3(r + 0.012f, 0.03f, r + 0.012f),
                          new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f));
                }
            }
            else w.Nothing(6 + 18, new Vector3(0f, rig.MastY - rig.GooseneckAft, rig.GooseneckZ));

            w.Bar(BoomPoint(rig, p.BoomDegrees, 0.52f), rig.SheetBlock, 0.016f, 0.016f, false);
            Vector3 kicker = BoomPoint(rig, p.BoomDegrees, 0.24f);
            kicker.z -= rig.BoomRadius;
            w.Bar(new Vector3(0f, rig.MastY - 0.05f, rig.MastDeckZ + 0.10f), kicker, 0.016f, 0.016f, false);
            w.Bar(TillerEnd(rig, rudderDegrees), ExtensionEnd(rig, rudderDegrees, helmSide, p.Hoist > SailUpAt), 0.017f, 0.017f, true);
        }

        static void Strip(ref Writer w, SailRigDef rig, in SailPose p, float frame, bool up, float s, float half,
                          float from, Vector3 facing)
        {
            for (int j = 0; j < StripCells; j++)
                Cloth(ref w, rig, p, frame, up, s - half, s + half, Mathf.Lerp(from, 1f, (float)j / StripCells),
                      Mathf.Lerp(from, 1f, (j + 1f) / StripCells), facing);
        }

        static void Cloth(ref Writer w, SailRigDef rig, in SailPose p, float frame, bool up, float s0, float s1,
                          float t0, float t1, Vector3 facing)
        {
            if (!up) { w.Nothing(2, new Vector3(0f, rig.MastY - rig.GooseneckAft, rig.GooseneckZ)); return; }
            Vector3 a = ClothPoint(rig, p, frame, s0, t0), b = ClothPoint(rig, p, frame, s0, t1),
                    c = ClothPoint(rig, p, frame, s1, t1), d = ClothPoint(rig, p, frame, s1, t0);
            w.Face(a, b, c, d, facing);
            w.Face(a, b, c, d, -facing);
        }

        struct Writer
        {
            readonly Vector3[] _v, _n;
            int _at;
            public Writer(Vector3[] v, Vector3[] n) { _v = v; _n = n; _at = 0; }

            public void Nothing(int quads, Vector3 at)
            {
                for (int i = 0; i < quads * 4; i++, _at++) { _v[_at] = at; _n[_at] = Vector3.forward; }
            }

            // The rig's facing(): the first three corners' normal decides, and a face looking away is reversed.
            public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 seenFrom)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), seenFrom) < 0f)
                { (a, d) = (d, a); (b, c) = (c, b); }
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                _v[_at] = a; _v[_at + 1] = b; _v[_at + 2] = c; _v[_at + 3] = d;
                _n[_at] = _n[_at + 1] = _n[_at + 2] = _n[_at + 3] = n;
                _at += 4;
            }

            public void Bar(Vector3 p0, Vector3 p1, float r0, float r1, bool caps)
            {
                Vector3 along = (p1 - p0).normalized;
                Vector3 up = Mathf.Abs(along.z) > 0.9f ? Vector3.up : Vector3.forward;
                Vector3 e1 = Vector3.Cross(along, up).normalized, e2 = Vector3.Cross(e1, along);
                Vector3 q = e1 + e2, r = e2 - e1;
                Vector3 a0 = p0 + q * r0, b0 = p0 + r * r0, c0 = p0 - q * r0, d0 = p0 - r * r0;
                Vector3 a1 = p1 + q * r1, b1 = p1 + r * r1, c1 = p1 - q * r1, d1 = p1 - r * r1;
                Face(a0, b0, b1, a1, e2);
                Face(b0, c0, c1, b1, -e1);
                Face(c0, d0, d1, c1, -e2);
                Face(d0, a0, a1, d1, e1);
                if (!caps) return;
                Face(a0, b0, c0, d0, -along);
                Face(a1, b1, c1, d1, along);
            }

            public void Box(Vector3 c, Vector3 h, Vector3 ax, Vector3 ay)
            {
                Vector3 x = ax * h.x, y = ay * h.y, z = Vector3.forward * h.z;
                Face(c - x - y + z, c + x - y + z, c + x + y + z, c - x + y + z, Vector3.forward);
                Face(c - x + y - z, c + x + y - z, c + x - y - z, c - x - y - z, Vector3.back);
                Face(c - x + y + z, c + x + y + z, c + x + y - z, c - x + y - z, ay);
                Face(c + x - y + z, c - x - y + z, c - x - y - z, c + x - y - z, -ay);
                Face(c + x + y + z, c + x - y + z, c + x - y - z, c + x + y - z, ax);
                Face(c - x - y + z, c - x + y + z, c - x + y - z, c - x - y - z, -ax);
            }
        }
    }
}
