using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>One flat-shaded facet, exactly as the rig's own face list holds it.</summary>
    public sealed class RigFace
    {
        /// <summary>Rig-space object coordinates, metres, z-up. Doubles because the rig is
        /// JavaScript and every number in it is a double; quantising to float is a decision the
        /// MESH makes (see <see cref="RigMeshBuilder"/>), not one extraction should make for it.</summary>
        public Vector3d[] V;
        /// <summary>Index into <see cref="RigMeshData.Materials"/>.</summary>
        public int Mat;
        /// <summary>Per-face shade bias — the rig's <c>f.b</c>. Also the flag for the rig's
        /// interior/backface rescue: <c>b &lt;= -1</c> opts a face into it.</summary>
        public double B;
        /// <summary>
        /// Per-face depth bias toward the camera — the rig's <c>f.db</c>. Reaches the mesh as
        /// <b>UV0.z</b>, which the facet vertex program subtracts from clip depth while leaving the
        /// true depth (<c>o.wpos.z</c>) alone.
        ///
        /// <para>⚠️ <b>This is the cutaway's fore lever, and it was already here.</b> The
        /// interior-mesh spike measured that the level swap ALONE leaves a revealed room 20.3%
        /// visible — the hull's own near topsides stand between the camera and a cabin sole in a ¾
        /// view, and a sheet never met that because a sheet composites OVER the hull. <c>db</c> in
        /// UV0.z is what reproduces the sprite's compositing inside the depth test, and it took the
        /// same room from 20.3% to 97.6%. Nothing about the level tag may quietly drop it; the
        /// pass-3 hulls' bake pins it (<c>HullLevelTagBakeTests</c>) precisely so a future re-bake
        /// cannot. See <c>docs/design/spikes/interior-mesh-verdict.md</c> §B.</para>
        /// </summary>
        public double Db;

        /// <summary>
        /// <b>Which level this face DECLARES itself to belong to</b> — the pass-3 rigs' per-face
        /// <c>lv</c>, resolved through that rig's own <c>geometry().ids</c>.
        /// <see cref="RigLevelTags.Untagged"/> on every rig that publishes no level table (every hull
        /// baked before the cutaway kit, and every fitting).
        ///
        /// <para>Read, never derived — see <see cref="RigLevelTags"/> for what derivation was measured
        /// to cost. A rig that publishes a table and hands over a face with no <c>lv</c>, or an
        /// <c>lv</c> the table does not name, is REFUSED at extraction rather than defaulted: the
        /// silent default would be <c>hull</c>, i.e. "never cull this", which is a room that quietly
        /// stops opening.</para>
        /// </summary>
        public int Level = RigLevelTags.Untagged;

        /// <summary>The rig's own name for <see cref="Level"/> (<c>house</c>, <c>cuddy</c>,
        /// <c>rigging</c>…), or null on an untagged rig. Carried for the bake log and for tests that
        /// want to say which room went wrong rather than which integer.</summary>
        public string LevelName;

        /// <summary>
        /// <b>True when this face does NOT move with the fitting's pose</b> — measured, by building the
        /// face list twice at two different poses and seeing which vertices changed
        /// (<see cref="RigPropExtraction.PoseProbeFaceBuilderCall"/>). Always false for a hull.
        ///
        /// <para>⚠️ <b>An outboard is not one rigid body, and nothing before phase 7 had met one.</b>
        /// Both motor rigs build the clamp bracket (and the skiff's tilt-tube cap) through the
        /// IDENTITY placement <c>I</c> rather than through the posed <c>X</c>, because the bracket is
        /// bolted to the transom and the engine swivels ON it. Rotating those faces with the rest
        /// puts the bracket a couple of pixels out and reshades it — measured as a 39–53 px connected
        /// patch, worst at hard-over and full tilt, which is precisely where nobody would notice by
        /// eye.</para>
        /// </summary>
        public bool FixedInPose;

        /// <summary>
        /// <b>True on a face that belongs to the ROOM rather than to the hull</b> — the full-mesh
        /// interior (ADR 0038). Reaches the mesh as <c>TexCoord1.y</c>, which the facet shader reads
        /// twice: once in <c>HHLevelDiscards</c> to decide whether this face is drawn at all, and
        /// once to select the interior's own palette (<c>_RampMetaInterior</c>) instead of the hull's.
        ///
        /// <para><see cref="Mat"/> on an interior face indexes
        /// <see cref="RigMeshData.InteriorMaterials"/>, NOT <see cref="RigMeshData.Materials"/>. The
        /// two are deliberately separate index spaces: that is what lets the room have 24 slots
        /// without widening the fleet's guarded 16.</para>
        /// </summary>
        public bool Interior;
        public int Role = -1;

        /// <summary>The rig's optional hull-part tag. Kept as metadata; never a mesh attribute.</summary>
        public int? PartTag;

        /// <summary>The rig's procedural surface generator for this face, as
        /// <see cref="BoatInteriorGeometryExtractor.TexKind"/>. 0 on every hull face and on any
        /// interior face the rig left untextured.</summary>
        public int TexKind;

        /// <summary>The generator's period in rig metres, probed off the rig's own closure. 0 when
        /// <see cref="TexKind"/> is 0.</summary>
        public double TexPeriod;

        /// <summary>Per-VERTEX texture coordinates, parallel to <see cref="V"/> — the rig's own
        /// <c>f.uv</c>, which <c>paint()</c> interpolates barycentrically before calling the
        /// generator. Null when the face carries no texture, which is every hull face.</summary>
        public Vector2[] Uv;

        /// <summary>
        /// <b>Rig 9's face group:</b> 1 + the face's index in the rig's <c>GROUP_ORDER</c>
        /// (<c>eyes.open</c> … <c>mouth.smile</c>), or 0 on a face no group owns (the body, the head,
        /// the hair). Reaches the mesh as UV1.x on a mesh that
        /// <see cref="RigMeshData.CarriesFaceAttributes"/>; 0 on every other rig.
        /// </summary>
        public int FaceGroup;

        /// <summary>Rig 9's per-face cull threshold, <c>f.minT</c> (0 on a face that declares none):
        /// the toward-camera component the face's normal must BEAT to be painted
        /// (<c>toward &lt;= max(1e-4, minT)</c> skips it).</summary>
        public double MinToward;

        /// <summary>The role <see cref="MinToward"/> resolves to, as
        /// <see cref="HiddenHarbours.Core.CharacterSkinDef.FaceRole"/>: the mesh carries the role (UV1.y)
        /// and the def carries each role's threshold, so a threshold stays data.</summary>
        public int FaceRole;

        /// <summary>True when the face's first corner rides the head bone first — rig 9's
        /// <c>posed()</c> flag <c>head: f.bone[0][0][0] === ix.head</c>: the faces its head snap moves.
        /// UV1.z on a mesh that <see cref="RigMeshData.CarriesFaceAttributes"/>.</summary>
        public bool Head;

        /// <summary>
        /// <b>Rig 10's point mark</b> (<c>f.pt</c>): the face draws as the ONE pixel under its centre,
        /// after every other face, over a pixel a <see cref="UnderMark"/> face already covers (or the
        /// hair, for an <see cref="OverHair"/> mark), and only while the camera is inside its turn band
        /// (<see cref="MarkAz"/>). Its group, head flag and cull floor are a face's like any other.
        /// False on every rig before 10.
        /// </summary>
        public bool Mark;

        /// <summary>Rig 10's turn band of a mark (<c>f.az</c>): the cosine of the widest horizontal
        /// angle between the mark's normal and the camera at which it still draws. NaN on a face with
        /// none: every face but a mark, and every rig before 10. UV1.w (0 for none) on a mesh that
        /// <see cref="RigMeshData.CarriesMarkAttributes"/>.</summary>
        public double MarkAz = double.NaN;

        /// <summary>Rig 10's <c>f.oh</c>: a mark that may also draw over the hair (the brows).</summary>
        public bool OverHair;

        /// <summary>Rig 10: a mark may draw over this face's pixels (<c>PT_UNDER[f.part]</c>: the head,
        /// nose, beard and the face marks themselves).</summary>
        public bool UnderMark;

        /// <summary>Rig 10: this face's part is the hair, which an <see cref="OverHair"/> mark may
        /// draw over.</summary>
        public bool Hair;

        /// <summary>Rig 10's smooth normal (<c>f.sn</c>): the face is culled on its own flat normal and
        /// LIT on this one, which rides the face's first corner's bones. In the frame the face's corners
        /// are in (the bind frame on a bind face, posed on a posed one). Null on a face with none.</summary>
        public Vector3d? SmoothNormal;
    }

    /// <summary>A MATS entry: a palette ramp plus a constant index offset.</summary>
    public sealed class RigMaterial
    {
        public string Name;
        public Color32[] Ramp;
        /// <summary>The raw hex strings, in ramp order. Kept because the rig's keyline pass
        /// resolves colours by IDENTITY against its ramp table, so the reference rasteriser needs
        /// to dedupe ramps by content — see <see cref="RigMeshReferenceRasterizer"/>.</summary>
        public string[] RampHex;
        public int Off;

        /// <summary>Numeric hull dither weight; distinct from the figure's boolean rule.</summary>
        public double DitherWeight = 1.0;

        public HiddenHarbours.Core.HullMeshDef.Ramp ToRamp() => new HiddenHarbours.Core.HullMeshDef.Ramp
        {
            Colors = Ramp,
            Offset = Off,
            DitherWeight = (float)DitherWeight,
        };

        public static double ReadDitherWeight(Dictionary<string, object> material)
            => material.TryGetValue("dith", out object value) && value != null
                ? HullLayoutJson.Number(material, "dith", "MATS") : 1.0;

        /// <summary>
        /// The material's OWN shade gain (<c>MATS[k].gain</c>), 1.0 when the rig declares none.
        ///
        /// <para>WARNING: every hull rig leaves this at 1; the pass-6 CHARACTER rig does not. It
        /// gives 27 of its 36 materials a per-material gain and bias off a <c>SPAN</c> table (skin
        /// 0.40, leather 0.60) and multiplies the global GAIN by it:
        /// <c>fidx = sh*GAIN*M.gain + M.bias + f.b</c>. Flattening that to the global pair was
        /// measured at 35.5-53.6% differing inked pixels against the rig's own render, against a
        /// hull reference band of 2.5-4.8%. It cannot be folded into the per-face bias because
        /// <c>sh</c> depends on the live camera basis, so it has to reach the shader. Default 1.0
        /// keeps every hull bake byte-identical.</para>
        /// </summary>
        public double Gain = 1.0;

        /// <summary>The material's own shade bias (<c>MATS[k].bias</c>), or NaN when the rig
        /// declares none and the global BIAS applies. NaN rather than 0 so "absent" is not
        /// confusable with "zero", which is a legal bias.</summary>
        public double Bias = double.NaN;

        /// <summary>True when the material ordered-dithers between ramp steps
        /// (<c>MATS[k].dith</c>). False on every hull material and on every material the shipped
        /// pass-6 character cast resolves - the character rig snaps at a hard 0.55 threshold
        /// instead, deliberately.</summary>
        public bool OrderedDither;

        /// <summary>Zero or above when the rig pins this material to a constant ramp index
        /// (<c>MATS[k].idx</c>) - the character head rig's STAMP materials. No polygon references
        /// them, so they colour no vertex; recorded so a def can carry the rig's own numbers.
        /// -1 on every shaded material.</summary>
        public int FixedIndex = -1;
    }

    /// <summary>
    /// Everything the rig's renderer is: static geometry, palettes, one fixed light, and two
    /// scalars. This is the whole input to the facet shader — if something the rig draws is not in
    /// here, the golden master will say so in pixels.
    /// </summary>
    public sealed class RigMeshData
    {
        public string RigKey;
        public string GlobalName;
        public HullWalkRead Walk;
        public Dictionary<string, object> WalkGeometry;
        public HiddenHarbours.Core.HullMeshDef.LiftSet[] LiftSets;
        public List<RigFace> WalkInteriorFaces;
        public bool CarriesRoles => Faces.Any(f => f.Role >= 0);
        public List<RigFace> Faces = new List<RigFace>();
        public List<RigMaterial> Materials = new List<RigMaterial>();

        /// <summary>
        /// The JS these faces actually came from, when it was anything other than the rig's static
        /// <c>F</c> — a fitting's builder call, or a generator hull's variant expression. Empty for
        /// the static case, so a def written from it stays empty on every hull baked before
        /// generators existed.
        ///
        /// <para>It exists because eighteen lobster boats out of one file are otherwise
        /// indistinguishable in their own asset: same rig path, same global, different boat. This is
        /// the field that says WHICH one.</para>
        /// </summary>
        public string SourceFaceExpression = "";

        /// <summary>The rig's LN, already normalised by the rig itself.</summary>
        public Vector3d LightN;
        public double Gain, Bias;

        /// <summary>The rig's 4×4 ordered-dither matrix, already in the rig's <c>(v+0.5)/16</c>
        /// form, indexed <c>[x &amp; 3][y &amp; 3]</c>.</summary>
        public double[,] Bayer = new double[4, 4];
        /// <summary>True when <see cref="Bayer"/> came from the rig, false when it fell back to the
        /// canonical matrix. Reported, never assumed — see <see cref="RigMeshSymbols"/>.</summary>
        public bool BayerWasExported;

        /// <summary>
        /// <b>Does the rig's interior/backface rescue need a face to OPT IN?</b> The hull rigs gate it
        /// (<c>if(sh&lt;0 &amp;&amp; ((f.b||0)&lt;=-1))</c>, puntIsoRig.js:152) — the facet shader
        /// reproduces exactly that. <c>skiffMotorRig.js</c>:169 does NOT: it rescues EVERY back-facing
        /// face, and not one of its faces carries a bias at or below −1, so the two rules are
        /// genuinely different functions on that rig rather than the same one written twice.
        ///
        /// <para>Extraction cannot detect this — it is a property of the rig's <c>_paint</c>, not of
        /// its data — so it is declared per fitting on <see cref="RigPropExtraction"/> and adjudicated
        /// in pixels like every other transcription. Default true = the hull rule, so no existing bake
        /// changes.</para>
        /// </summary>
        public bool BackfaceRescueNeedsOptIn = true;

        /// <summary>
        /// <b>Does this render path run the rig's 1 px depth-discontinuity darkening?</b> A hull's
        /// <c>render()</c> passes <c>doEdge = true</c>; every FITTING entry point in the repo passes
        /// false (<c>renderOars</c>, both <c>renderMotor</c>s), and <c>skiffMotorRig</c> has no such
        /// pass at all. Comparing a fitting against an oracle that darkens where the rig does not is
        /// a difference the fixture would blame on the geometry.
        /// </summary>
        public bool DepthEdgeDarkening = true;

        /// <summary>
        /// The rig's own level vocabulary — <c>geometry().ids</c>, name → the int that goes in
        /// TexCoord1.x. EMPTY on every rig that publishes no <c>geometry()</c>, which is every hull
        /// baked before the cutaway kit and every fitting; that emptiness is what keeps their meshes
        /// byte-identical through this change (<see cref="RigMeshBuilder"/> writes no TexCoord1
        /// channel at all without it).
        /// </summary>
        public IReadOnlyDictionary<string, int> LevelIds = RigLevelTables.NoIds;

        /// <summary>
        /// The rig's <c>geometry().levels</c> — one record per WALKABLE level, with the sole, the
        /// ceiling (or a declared open sky) and the <c>BoatInteriorDef</c> level id it is the same
        /// room as. Empty alongside <see cref="LevelIds"/>.
        /// </summary>
        public IReadOnlyList<RigLevelRecord> Levels = RigLevelTables.NoLevels;

        /// <summary>
        /// The INTERIOR's own material table — a separate index space addressed by
        /// <see cref="RigFace.Mat"/> on faces where <see cref="RigFace.Interior"/> is true.
        ///
        /// <para>Empty on every hull with no room extracted, which keeps every mesh baked before
        /// full-mesh interiors byte-identical: <see cref="RigMeshBuilder"/> writes no TexCoord2
        /// channel without it, exactly as it writes no TexCoord1 without a level vocabulary.</para>
        /// </summary>
        public List<RigMaterial> InteriorMaterials = new List<RigMaterial>();

        /// <summary>True when a room was extracted into this hull's face list.</summary>
        public bool CarriesInteriorGeometry => InteriorMaterials != null && InteriorMaterials.Count > 0;

        /// <summary>True when this rig declared a level vocabulary, so its faces carry real tags and
        /// the mesh gains a TexCoord1 channel.</summary>
        public bool CarriesLevelTags => LevelIds != null && LevelIds.Count > 0;

        /// <summary>
        /// True when the mesh builder writes rig 9's FACE ATTRIBUTES into TexCoord1 as a Vector4 —
        /// <c>x = face group (0 = none), y = role, z = 1 on a head face, w = 0</c>
        /// (<see cref="RigMeshBuilder.FaceUvChannel"/>). Set by the v9 skin bake on a bind mesh that
        /// carries every face group; false on every other mesh, which gains no channel. A mesh cannot
        /// carry both this and <see cref="CarriesLevelTags"/>: the two share the channel, and the
        /// shader's keywords that read them are exclusive.
        /// </summary>
        public bool CarriesFaceAttributes;

        /// <summary>
        /// True when the mesh builder also writes rig 10's MARK ATTRIBUTES: each mark's turn band in
        /// UV1.w (0 on every other face), and in TexCoord2 (<see cref="RigMeshBuilder.MarkUvChannel"/>)
        /// <c>xyz = the smooth normal (0 where none), w = the mark flags</c>
        /// (<see cref="RigMeshBuilder.MarkFlags"/>). Set by the v9 skin bake on a rig 10 bind mesh;
        /// needs <see cref="CarriesFaceAttributes"/>, and cannot ride with interior geometry, which
        /// owns TexCoord2 on a hull.
        /// </summary>
        public bool CarriesMarkAttributes;

        public Color32 Keyline;
        public int W, H;
        /// <summary>Pivot in cell pixels from the TOP-LEFT — the rigs' screen origin, and the
        /// origin the dither grid is phased against (<c>_DitherPhase</c>, ADR 0022).</summary>
        public double PivotX, PivotY;
        public int PxPerMetre;
        public double DefaultElev;

        /// <summary>Which symbols had to be shimmed in. Empty means the art director exported
        /// everything and <see cref="RigMeshExtractor"/>'s widening never ran.</summary>
        public IReadOnlyList<string> ShimmedSymbols = Array.Empty<string>();

        /// <summary>
        /// The subset of <see cref="ShimmedSymbols"/> that did not merely have to be made READABLE
        /// but had to be REBUILT, because the rig has no such symbol at all
        /// (<see cref="RigMeshSymbols.Reconstructions"/> — today: the dory's material table).
        ///
        /// <para>Kept apart from <see cref="ShimmedSymbols"/> because the two are very different
        /// claims: widening asserts nothing about the art, whereas a reconstruction is OUR reading of
        /// what the rig's <c>_paint</c> means and has to be adjudicated in pixels.</para>
        /// </summary>
        public IReadOnlyList<string> ReconstructedSymbols = Array.Empty<string>();

        public int VertexCount
        {
            get { int n = 0; foreach (var f in Faces) n += f.V.Length; return n; }
        }

        /// <summary>How many faces do not move with the pose — see <see cref="RigFace.FixedInPose"/>.</summary>
        public int FixedFaceCount
        {
            get { int n = 0; foreach (var f in Faces) if (f.FixedInPose) n++; return n; }
        }

        /// <summary>
        /// The same rig, described by a SUBSET of its faces — everything else (materials, light,
        /// dither, cell) shared by reference, because it is the same rig either way. Used to build a
        /// fitting's swivelling and fixed halves as two meshes off ONE extraction, so they cannot
        /// disagree about palette or cell.
        /// </summary>
        public RigMeshData WithFaces(List<RigFace> faces) => new RigMeshData
        {
            RigKey = RigKey,
            GlobalName = GlobalName,
            Walk = Walk, WalkGeometry = WalkGeometry, LiftSets = LiftSets,
            WalkInteriorFaces = WalkInteriorFaces,
            Faces = faces,
            Materials = Materials,
            LightN = LightN,
            Gain = Gain,
            Bias = Bias,
            Bayer = Bayer,
            BayerWasExported = BayerWasExported,
            BackfaceRescueNeedsOptIn = BackfaceRescueNeedsOptIn,
            DepthEdgeDarkening = DepthEdgeDarkening,
            Keyline = Keyline,
            W = W,
            H = H,
            PivotX = PivotX,
            PivotY = PivotY,
            PxPerMetre = PxPerMetre,
            DefaultElev = DefaultElev,
            ShimmedSymbols = ShimmedSymbols,
            ReconstructedSymbols = ReconstructedSymbols,
            // The level table is a property of the RIG, not of any one slice of its faces — a
            // fitting split into swivelling and fixed halves must not have one half forget the
            // vocabulary the other half's tags are written in.
            LevelIds = LevelIds,
            Levels = Levels,
        };

        /// <summary>Fan triangulation, which is what the rig itself does in <c>_paint</c>.</summary>
        public int TriangleCount
        {
            get { int n = 0; foreach (var f in Faces) n += Mathf.Max(0, f.V.Length - 2); return n; }
        }

        public override string ToString() =>
            $"{RigKey}: {Faces.Count} faces / {TriangleCount} tris / {Materials.Count} materials, " +
            $"cell {W}×{H}, pivot ({PivotX},{PivotY}), {PxPerMetre} px/m, elev {DefaultElev}°, " +
            (ShimmedSymbols.Count == 0
                ? "all symbols EXPORTED by the rig"
                : $"SHIMMED: {string.Join(",", ShimmedSymbols)}") +
            (ReconstructedSymbols.Count == 0
                ? ""
                : $" ⚠️ RECONSTRUCTED (rebuilt from the rig's own values, not merely widened): " +
                  $"{string.Join(",", ReconstructedSymbols)}");
    }

    /// <summary>
    /// A double-precision 3-vector. The rig is JavaScript; every coordinate in it is a double, and
    /// the golden master is only meaningful if extraction is lossless. <see cref="Vector3"/> is
    /// float and is introduced deliberately, once, when the Mesh is built.
    /// </summary>
    public readonly struct Vector3d
    {
        public readonly double X, Y, Z;
        public Vector3d(double x, double y, double z) { X = x; Y = y; Z = z; }
        public Vector3 ToVector3() => new Vector3((float)X, (float)Y, (float)Z);
        public override string ToString() =>
            $"({X.ToString("R", CultureInfo.InvariantCulture)}, " +
            $"{Y.ToString("R", CultureInfo.InvariantCulture)}, " +
            $"{Z.ToString("R", CultureInfo.InvariantCulture)})";
    }

    /// <summary>
    /// The closure-private symbols a mesh needs but the rigs' public API does not (yet) expose.
    ///
    /// ⚠️ ADR 0022 open question #4 says the delta is "one property (<c>F,</c>)". MEASURED
    /// 2026-07-20 against lobsterBoatIsoRig.js, sideDraggerIsoRig.js, puntIsoRig.js and
    /// capeIslanderIsoRig.js: it is FIVE. <c>F</c> is private, and so are <c>MATS</c>, <c>GAIN</c>,
    /// <c>BIAS</c> and <c>LN</c>. The individual ramps (HULL, BOOT, …) ARE exported, but the MATS
    /// mapping is not — and the <c>blk</c>/<c>dark</c> aliases exist ONLY as MATS entries with a
    /// negative <c>off</c>, so the exported ramps alone cannot reconstruct the material table.
    /// </summary>
    public static class RigMeshSymbols
    {
        /// <summary>What the art director must export, per rig, for the shim to become dead code.</summary>
        public static readonly string[] Required = { "F", "MATS", "GAIN", "BIAS", "LN" };

        /// <summary>Preferred from the rig when exported, otherwise the canonical matrix below.
        /// Optional because it is identical in every rig inspected — and because the golden master
        /// adjudicates it: a wrong dither matrix is not subtle, it is a visibly different image.</summary>
        public const string OptionalBayer = "BAYER";

        /// <summary>The rig's matrix, already in <c>(v+0.5)/16</c> form.</summary>
        public static readonly int[,] CanonicalBayer =
        {
            { 0, 8, 2, 10 },
            { 12, 4, 14, 6 },
            { 3, 11, 1, 9 },
            { 15, 7, 13, 5 },
        };

        /// <summary>
        /// ⚠️ <b>Rigs that predate a convention, and the JS that RECONSTRUCTS the missing symbol from
        /// the rig's own values.</b>
        ///
        /// <para>The ordinary shim widens the exported literal with <c>MATS:MATS</c> — it makes a
        /// closure-private symbol readable. That only works if the symbol EXISTS. The dory does not
        /// have one: she is the oldest hull rig in the repo and she predates the <c>MATS</c> table
        /// entirely, selecting her two ramps inline instead:</para>
        /// <code>
        ///   if (f.mat==='iron') col = IRON[clamp(idx-2, 0, 2)];
        ///   else                col = RAMP[clamp(idx,   0, 6)];
        /// </code>
        /// <para>which is the canonical <c>M.ramp[clamp(idx + M.off, 0, M.ramp.length-1)]</c> with
        /// <c>{wood:{ramp:RAMP,off:0}, iron:{ramp:IRON,off:-2}}</c> — the clamp bounds ARE the ramp
        /// lengths (RAMP has 7 entries, IRON has 3), so the two forms are the same function, not
        /// approximations of each other. Every face in her list is <c>mat:'wood'</c>; the iron branch
        /// is unreachable in her and is reconstructed anyway because <c>_paint</c> has it.</para>
        ///
        /// <para><b>Order is load-bearing:</b> the face packer resolves an unknown material name to
        /// index 0, so the DEFAULT ramp must be the first key — the same fallback the punt writes
        /// explicitly as <c>MATS[f.mat] || MATS.paint</c>.</para>
        ///
        /// <para><b>This is a transcription, and it is not trusted.</b> Reading a rig and declaring
        /// what it means is exactly how this project has shipped mirrored boats five times. So the
        /// dory's bake is adjudicated in PIXELS against her own renderer, like every other hull —
        /// and a wrong ramp is not a subtle failure, it recolours the entire boat. The proper fix is
        /// still the art director exporting a <c>MATS</c>; on the day she does, deleting the entry
        /// below changes nothing.</para>
        /// </summary>
        public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>
            Reconstructions = new Dictionary<string, IReadOnlyDictionary<string, string>>(
                StringComparer.OrdinalIgnoreCase)
            {
                // Since the dory's redraw (#1166) her HULL reads its materials through her published scope and
                // no longer uses this entry. Her two oar fittings still read `DoryIso.MATS`, which the rig does
                // not export, so the entry stays for them.
                ["doryIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] = "{wood:{ramp:RAMP,off:0},iron:{ramp:IRON,off:-2}}",
                },

                // ---- the outboards (ADR 0022 phase 7) --------------------------------------------
                // Both motor rigs describe their swivel as a PAIR of private consts rather than as a
                // point: `const YA = -L/2 - 0.06, ZT = MOUNT.z;` (punt) and `const L = 7.0,
                // YA = -L/2 - 0.07, ZT = 0.72;` (skiff). Their `mxform(opts)` then tilts about the
                // line {y = 0, z = ZT} and steers about the vertical through {x = 0, y = 0}, before
                // translating the whole thing to (mx, YA, ·) — so the ONE point every real pose is a
                // pure rotation about is (0, YA, ZT). That reading is what this expression asserts,
                // and it is adjudicated in pixels by OutboardPropMeshAcceptanceTests: get it wrong
                // and the engine still swings, but about the wrong point, and the silhouette moves.
                // ---- paint became DATA (small-craft rig kit v2, 2026-07-25) ----------------------
                // ⚠️ The punt and the console skiff no longer HAVE a `MATS` constant. Their pass-2
                // rigs carry named `SCHEMES` and derive every ramp per render:
                //
                //     const pal = palette(opts), MATS = pal.mats, RINDEX = pal.rindex;
                //
                // so the material table is now a function of the colourway, not a property of the
                // rig. Widening `MATS:MATS` therefore fails outright ("MATS is not defined") and
                // BOTH hulls stopped baking. `palette({})` is the rig's own resolver called with no
                // colourway, which its own code resolves to `DEFAULT_SCHEME` — i.e. this pins the
                // bake to each rig's DEFAULT SCHEME (measured: 'harbour-white' on both) and reads
                // the table the rig itself would use, rather than transcribing one here.
                //
                // ⚠️ WHAT THIS DELIBERATELY DOES NOT DO. Choosing a colourway at runtime, and the
                // new per-material `dith` weight the pass-2 console carries (0 = crisp banded
                // paint, 1 = full 4×4 Bayer), are NOT modelled: `RigMeshData.Materials` is
                // {ramp, off} and the reference rasteriser thresholds against a single uniform
                // Bayer value (see its `data.Bayer[x & 3, y & 3]`). Mesh and oracle therefore agree
                // with each other and both dither the console's painted panels where her renderer
                // now wants them crisp. That is a real, visible gap and it is a separate piece of
                // work — one mesh per scheme, or ramps derived at runtime, is an architecture
                // decision, not a bake flag.
                ["puntIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["swivelPt"] = "function(){return [0,YA,ZT];}",
                    ["MATS"] = "palette({}).mats",
                },

                ["consoleIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] = "palette({}).mats",
                    // Her wheel is her rig's own: wheelFaces(deg) on the console's helm face, which
                    // the sprite era drew as a separate spinning layer (renderWheel). Bare `F` left
                    // the mesh with a console and no wheel, so the skipper stood at nothing. Baked at
                    // 0 deg (king spoke up), the pose her renderWheel draws with the helm centred.
                    ["F"] = "F.concat(wheelFaces(0))",
                },

                // ---- the lobster boat's paint kit (drop of 2026-08-12) ---------------------------
                // The third hull to lose its `MATS` const to a paint axis, and the first where the
                // swap was adjudicated in pixels BEFORE it landed. Her rig now carries 12 named
                // schemes and derives the table per render (`matsFor(id)` → {MATS, RINDEX}), so the
                // ordinary `MATS:MATS` widening fails exactly as it did on the punt and the console
                // ("MATS is not defined") and the first mesh hull in the game stops baking.
                //
                // `matsFor('gelcoat')` is the rig's own resolver at its own `defaultPaint`, so this
                // pins the bake to the WHITE GELCOAT scheme and reads the table the rig itself would
                // use — the same move as the two above, not a transcription.
                //
                // MEASURED, not argued (V8 harness, 2026-08-12, against the pre-paint rig):
                //   · `matsFor('gelcoat').MATS` ≡ the old `MATS` const — all 11 entries, same KEY
                //     ORDER (hull,boot,cream,deck,grip,glas,blue,steel,iron,blk,dark), same ramps,
                //     same offsets (blk −1, dark −2). Order is load-bearing here: the face packer
                //     resolves an unknown material to index 0.
                //   · Her 676-face list is byte-identical with and without paint — vertices to 1e-9.
                //     Paint moves no vertex, so one mesh serves every scheme.
                //   · All 8 facings render byte-identical to the pre-paint rig at 456×420×4.
                //   · The committed LobsterBoatIsoHullMesh.asset already holds exactly these 11
                //     ramps, so re-baking her is a no-op on every baker-written field.
                // That chain is what makes "unset scheme = today's boat" a fact rather than a hope;
                // HullPaintSchemeBakeTests pins it, and the scheme assets are baked THROUGH this
                // same resolver so no ramp is ever transcribed into C#.
                ["lobsterBoatIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] = "matsFor('gelcoat').MATS",
                    // Pass 3 (cutaway kit, 2026-08-26): her aft door is a POSED LEAF, not a fitting.
                    // Her own render() draws `F.concat(doorFaces(opts))`, so taking `F` alone bakes a
                    // boat whose mesh is missing geometry her picture draws — the sport fisher's
                    // outrigger lesson, verbatim (see faceList('stowed') below). doorOpen 0 is the
                    // fleet default and the pose every committed sheet was baked at; the leaf's faces
                    // carry lv:'house', so the cutaway takes the door with the room, as it should.
                    // Measured by the #660 lane in node before this entry existed: extracting bare F
                    // leaves 490 px of leaf undrawn on her renders (1.29%, one cluster, 0 silhouette).
                    ["F"] = "F.concat(doorFaces({doorOpen:0}))",
                },

                // ---- the cutaway kit's pass-3 packet (2026-08-26) ---------------------------------
                // Same posed-leaf rule as the lobster above: pass 3 gave her a hinged door whose leaf
                // lives in doorFaces(opts), composed by her own render() as
                // `F.concat(doorFaces(opts))`. Bare `F` was correct for her pass-1 rig and stops
                // being the drawn boat at pass 3. doorOpen 0 = closed = the fleet default. (The stern
                // trawler shared this rule until she moved to the hull layout, whose extraction reads
                // her published scope and never reaches this table.)
                ["coastalPacketIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["F"] = "F.concat(doorFaces({doorOpen:0}))",
                },

                // ---- the cutaway kit's BATCH 2 (2026-08-27) --------------------------------------
                // The same posed-leaf rule, a third time — and it was NOT obvious. Batch 2's drop is
                // "rig sources, same mechanism, no new semantics", which reads like a change needing
                // nothing on this side. It needs exactly this. All three ships gained a hinged leaf
                // at pass 3 and their own render() draws `F.concat(doorFaces(opts))`, so bare `F`
                // bakes a boat whose mesh is missing geometry her picture draws — the sport fisher's
                // outrigger lesson, for the seventh hull running.
                //
                // ⚠️ CAUGHT BY RUNNING, NOT BY READING. TheDoorLeaf_IsTaggedWithTheRoomItCloses went
                // red on the dragger the moment batch 2's hulls joined Pass3Keys — which is the whole
                // reason that fixture asserts `leaf > 0` first, instead of only checking the tags of
                // a leaf it happened to find. A compile could not have found this, and neither did
                // reading the drop's README.
                //
                // Measured in the repo's own V8 before these entries existed, at doorOpen 0 — the
                // fleet default and the pose every committed sheet was baked at:
                //     dragger              833 static faces + 16 leaf
                //     stern trawler Mk II  1,259 + 16
                //     tanker               1,932 + 16
                // Every leaf face carries lv:'house' on all three, so a cutaway takes the door with
                // the room it closes rather than leaving it hanging over an opened wheelhouse.
                // (The stern trawler Mk II was the middle one of the three until she followed the Mk1
                // to the hull layout, whose extraction reads her published scope and never reaches
                // this table; her measured line above is kept as the record. The dragger, the first
                // of the three, followed them and left the table the same way; her line is kept too.)
                ["tankerIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["F"] = "F.concat(doorFaces({doorOpen:0}))",
                },

                // ---- the Cape Islander's paint axis (drop of 2026-08-12) -------------------------
                // The FOURTH hull to lose its `MATS` const to a paint axis, and the last one at Nine
                // Mile Creek that could gain one — after her, only a boat with no hull mesh at all is
                // unpaintable. She takes the small craft's API rather than the lobster's, because she
                // is their sibling on this pipeline (her own header says so) and because that API is
                // already exported: `palette({})` needs NO shim, which is why her line in
                // HullPaintSchemeBaker.Fleet is one line.
                //
                // MEASURED, not argued (V8 harness, 2026-08-12, pre-paint rig at bcbadf75 against
                // post-paint, 92/92 checks):
                //   · `palette({}).mats` ≡ the old `MATS` const — all 10 entries, same KEY ORDER
                //     (hull,boot,cream,wood,glas,gold,iron,moto,blk,dark), same ramps, same offsets
                //     (gold −1, blk −2, dark −3). Order is load-bearing: the face packer resolves an
                //     unknown material to index 0, and her `_paint` still falls back to `MATS.hull`.
                //   · `palette({})` ≡ `palette({scheme:'sage-green'})`, so the mesh bake and the
                //     default scheme asset are pinned to one table, not two that happen to agree.
                //   · Her 509-face list is byte-identical with and without paint — every vertex, bias
                //     and depth bias — and does not move after rendering two other colourways. One
                //     mesh serves all eight schemes.
                //   · All 8 facings render byte-identical to the pre-paint rig at 456×420×4: 0 bytes
                //     differ, through the unset default, the named default, AND an unknown scheme id.
                //   · The keyline's reverse ramp index (46 distinct colours, LAST-write-wins over the
                //     same 8 ramps in the same order) is unchanged — that table is what darkens the
                //     far side of a depth step, so a first-wins rewrite would have moved pixels.
                //   · The committed CapeIslanderIsoHullMesh.asset already holds exactly these 10
                //     ramps, so re-baking her is a no-op on every baker-written field.
                // Sabotage-proved: nudging ONE ramp step by 1/255 reddens 128–3,497 bytes per facing,
                // and swapping two keys in the table reddens the order oracle while leaving the
                // pixels alone — which is exactly why the order is asserted separately from them.
                // ---- and her pass-3 door (rig merge, 2026-08-27) ---------------------------------
                // Her aft doorway became a REAL opening closed by a POSED LEAF, exactly as the
                // lobster's did above, and her own render() now draws `F.concat(doorFaces(opts))`.
                // Taking bare `F` would bake a boat whose mesh is missing geometry her own picture
                // draws — the sport fisher's outrigger lesson again. doorOpen 0 is the fleet default
                // and the pose the merge ships.
                //   ⚠ Her RESTING LOOK is still an OPEN OWNER ITEM (s0-verdicts.json
                //   `_open_owner_item`): the jambs, header, sill, track and rail are drawn at every
                //   doorOpen, so the aft face changes whichever pose ships and he is choosing HOW,
                //   not whether. If he rules for a different resting pose, this literal is the one
                //   place it changes.
                //   Measured by the merge lane in the V8 harness before this entry existed: across
                //   the 72 shipped poses, `doorFaces()` alone draws 24,186 px that bare `F` does not
                //   — at doorOpen 0 the leaf also OVERDRAWS the vestibule behind it, so this is
                //   larger than the leaf's own share of the merge's 28,700 px and had to be measured
                //   directly rather than subtracted.
                ["capeIslanderIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] = "palette({}).mats",
                    ["F"] = "F.concat(doorFaces({doorOpen:0}))",
                },

                // ---- the lobster-boat GENERATOR (fleet rig pack, 2026-08-13) ----------------------
                // The first rig in the repo that is not one boat. 3 sizes × 2 styles × 3 regions, and
                // no `F` anywhere: her faces come from a private facesFor(V) keyed on the exported
                // resolve(v), so the face list is a FUNCTION OF THE VARIANT.
                //
                // `variantFaces` is the per-FILE half of that — how to reach the builder at all. WHICH
                // variant is the per-HULL half and lives on FleetHull.Extraction (RigHullExtraction).
                // One reconstruction, eighteen boats.
                //
                // ⚠️ NAMED `variantFaces`, NOT `facesFor`/`facesOf`. The widening adds a PROPERTY to
                // the exported literal while the expression is evaluated in the rig's own closure, so
                // a shim named after a rig private happens to work — the zodiac generator already has
                // a private `facesOf` and it resolves fine. It is still a trap for the next reader,
                // and `RigMeshExtractionTests` pins the shim names as absent from the unmodified rigs.
                //
                // MEASURED, not argued (repo's own V8 host, 2026-08-13, shim applied exactly as
                // WidenExportedLiteral applies it):
                //   · She exports NONE of F/MATS/GAIN/BIAS/LN; PX, defaultElev and resolve ARE public.
                //   · All 18 variants build, and all 18 are DISTINCT by a hash over
                //     {mat, b, db, vertices@1e-6} in face order — 591…834 faces. ⚠️ Face COUNT alone
                //     is not an oracle: inshore_hardtop_northumberland and inshore_hardtop_fundy are
                //     both 637 faces and different boats.
                //   · `matsFor('gelcoat').MATS` gives 11 entries in the order
                //     hull,boot,cream,deck,grip,glas,blue,steel,iron,blk,dark — byte-for-byte the key
                //     order recorded for lobsterBoatIsoRig.js above, independently re-confirming that
                //     her paint table IS the hero hull's and that the committed paint.lobster_* defs
                //     cover her. Order is load-bearing: the face packer resolves an unknown material
                //     to index 0.
                //
                // ---- and her pass-5 SLIDING doors, ×18 (cutaway kit batch 2, 2026-08-27) ---------
                // She gained the same posed leaf the ships did, and hers is the only one in the fleet
                // that SLIDES rather than swings. The composition is the generator's, not the ships':
                // her render() draws `facesFor(V).F.concat(doorFaces(V, t))` — the private doorFaces
                // takes (V, t), not an opts bag, so `doorFaces({doorOpen:0})` would resolve V to
                // undefined and throw rather than quietly draw the wrong boat. `resolve(v)` is bound
                // ONCE and passed to both halves, so the leaf can never be posed onto a different
                // variant than the hull it is closing.
                //
                // Measured in the repo's own V8 before this changed, at doorOpen 0 (standard/hardtop/
                // fundy): 670 static faces + 9 leaf, every leaf face lv:'house'. Same catch as the
                // three ships above, same fixture, and it would have shipped eighteen hulls whose
                // meshes have no door.
                ["lobsterBoatVariantsIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["variantFaces"] =
                        "function(v){var V=resolve(v);return facesFor(V).F.concat(doorFaces(V,0));}",
                    ["MATS"] = "matsFor('gelcoat').MATS",
                },

                // ---- the zodiac GENERATOR (fleet rig pack, 2026-08-12; baked 2026-08-16) ----------
                // The second generator, and the simplest of the three: ONE cell (272×248) serving TWO
                // builds, with `BUILDS` and `buildIds` already public and only the assembler private.
                // So her reconstruction is one line and she needs no scope and no inner widening.
                //
                // ⚠️ `facesOf(BUILDS[b])` rather than the rig's own `facesOf(buildOf({build:b}))`, and
                // the difference is the failure mode. `buildOf` is written to fall back
                // (`BUILDS[o.build] || BUILDS[DEFAULT_BUILD]`), so a mistyped build id would hand back
                // the hurricane silently — the same trap the lobster generator's `resolve` carries and
                // the sport fisher's `byId` carries. Indexing BUILDS directly means an unknown id is
                // `undefined` and `facesOf` throws on `B.id` — measured 2026-08-15:
                // `variantFaces('NONSENSE')` → "TypeError: Cannot read properties of undefined".
                // A loud failure at the one point a typo can enter is worth more than a fallback.
                //
                // MEASURED (repo's own V8 host, 2026-08-15, shim applied as WidenExportedLiteral
                // applies it): she exports none of F/MATS/GAIN/BIAS/LN; PX, defaultElev, KEY, BUILDS
                // and buildIds ARE public. hurricane builds 1780 faces, frc 1704 — distinct, and the
                // per-hull geometry hash is what proves it rather than those counts.
                //
                // ⚠️ HER MATS IS THE ONLY ONE IN THE FLEET THAT DOES NOT FIT THE SHADER, and the fix
                // is a MEASUREMENT rather than a shader change. She declares EIGHTEEN materials and
                // `_RampMeta` is a `float4[16]` — a real uniform array, guarded in three places
                // (HullMeshDef.IsUsable, IsoFacetHullRenderer.Configure, HullPaintSchemeBaker) — so
                // her first bake failed with "not usable" and no hull-side change could have fixed
                // it.
                //
                // Measured in the repo's own V8, 2026-08-16: her hull FACES reference exactly
                // FOURTEEN of those eighteen, and the same fourteen on BOTH builds —
                // alu,blk,blu,boot,glas,hull,liner,moto,rub,seat,silv,sole,tube,white. The four that
                // no face names are `tubed`, `blulit`, `amb` and `amblit`, and they are not an
                // oversight: `blulit`/`amblit` are the +2-offset LIT variants of her nav lights and
                // belong to `renderBeacon`/`renderLight`, which draw a beacon this mesh does not
                // carry. A ramp no face references cannot colour a pixel.
                //
                // So this hands the extractor the materials her hull ACTUALLY USES, in the rig's own
                // MATS order, derived from the rig's own face lists — not a hand-written list of
                // fourteen names, which is the transcription this project has been burned by. Order
                // is preserved and therefore still load-bearing: `hull` is first in MATS and is used,
                // so it stays index 0, which is what the face packer resolves an unknown material to.
                //
                // ⚠️ Per-FILE, so no other hull's ramp table moves — the eleven and the eighteen keep
                // their committed bytes. And it is adjudicated in PIXELS by her acceptance fixture
                // against her own renderer, like every other hull: if dropping those four changed
                // anything visible, that is where it shows.
                ["zodiacIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["variantFaces"] = "function(b){return facesOf(BUILDS[b]).F;}",
                    ["MATS"] =
                        "(function(){var used={},out={};" +
                        "for(var b in BUILDS){var F=facesOf(BUILDS[b]).F;" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;}" +
                        "for(var k in MATS)if(used[k])out[k]=MATS[k];" +
                        "return out;})()",
                },

                // ---- the sport fisher REGISTRY (fleet rig pack, 2026-08-12; baked 2026-08-16) -----
                // The third generator shape, and the only one whose face list is out of the global
                // widening's reach entirely. The other two build their hulls from a MODULE-level
                // function, so widening the exported literal — which is evaluated in the module
                // closure — can call it. This rig builds each hull inside `makeRig(spec)`, and `F`,
                // `RIGF` and `faceList` are locals of that CALL. There is no expression in the module
                // closure that names them, so no Reconstructions entry alone can reach them; see
                // RigMeshSymbols.InnerWidenings, which widens `makeRig`'s own return literal.
                //
                // ⚠️ `faceList('stowed')`, NOT `F`. Her outriggers are a state, not a fitting:
                // `faceList(r) = F.concat(RIGF[r])` and her own `render` calls
                // `faceList(opts.riggers||'stowed')`. Taking `F` alone would bake a boat whose mesh
                // is missing the geometry her own picture draws, and the acceptance compares the two.
                // Reading the rig's OWN composer rather than transcribing the concat is the same
                // move `palette({}).mats` makes for the small craft.
                //
                // ⚠️ Throws on an unknown id ON PURPOSE. `byId` falls back to the convertible
                // silently, so `byId(typo).faceList('stowed')` would bake the 16.2 m boat under the
                // 27.4 m boat's id and every count would look plausible.
                //
                // MEASURED (repo's own V8 host, 2026-08-15, both widenings applied): the widened
                // `faceList('stowed').length` equals the rig's OWN published `faceCount` on both
                // hulls — 3200 and 3770 — which is an independent check that this expression reaches
                // the list the rig means, not merely a list. Re-measured 2026-09-02 against cutaway
                // batch 5's pass-2+3 rig: 3239 and 3824, still equal to her own `faceCount`.
                //
                // ---- and her pass-2 SLIDING salon door, ×2 (cutaway kit batch 5, 2026-09-02) ------
                // ⚠️ THE POSED DOOR LEAF, third family running. Batch 2 caught the three ships and
                // the eighteen lobster variants; batch 5 brings pass 2 AND pass 3 to the sport
                // fishers in one landing, and it is pass 2 — not the cutaway pass — that gives them
                // a door. Her salon aft glass is a two-panel slider built PER RENDER so `doorOpen`
                // can pose it, which is exactly why it is in neither `F` nor `RIGF`: her render()
                // draws `faceList(riggers).concat(doorFacesFn(opts.doorOpen))`.
                //
                // Measured in the repo's own V8 at doorOpen 0, before this changed: convertible
                // 3239 static + 13 leaf, skybridge 3824 static + 24 leaf. Without the concat both
                // meshes bake with a hole where the salon door is, and nothing else notices — the
                // mesh is still the right SIZE, still the right hull, still passes every count.
                //
                // Composition is the SHIPS' shape, not the generator's: `doorFaces(opts)` here takes
                // an opts bag off the hull object (`(opts)=>doorFacesFn(opts && opts.doorOpen)`),
                // and the hull is already bound by the loop above, so there is no second resolve to
                // get wrong.
                //
                // ⚠️ The leaf is taken WHEN OFFERED, not demanded — and that is not laxness, it is
                // which FILE is being read. This table is keyed by file name, and two vintages of
                // sportFisherIsoRig2.js live in this repo on purpose: root is batch 5's pass 3 and
                // publishes doorFaces on each hull; docs/art/rigs/boat-interiors-kit/hull-rigs/
                // still holds the PASS-2 loft the 27 interior sidecars pin, where the leaf builder
                // is private (`doorFacesFn`) and there is nothing to concat. Demanding it threw on
                // the kit copy and took BoatInteriorDefShapeTests
                // .TheCoamingsOutlineIsBuiltFromVerticesTheRigActuallyEmits down with it — a rig
                // being refused for not having a door it never had.
                //
                // The guard against a SILENT loss lives where it can see the right boat:
                // TheDoorLeaf_IsTaggedWithTheRoomItCloses asserts `leaf > 0` against the ROOT rig,
                // which is the one the mesh bakes from. A root rig that stopped publishing
                // doorFaces goes red there, loudly, on the hull it matters for.
                // ---- the RESHAPED sport skiff (fleet rig pack, 2026-08-12; baked 2026-08-16) -----
                // The FIFTH hull to lose her `MATS` const to a paint axis, and she takes the small
                // craft's API for the same reason the Cape Islander does: she IS one of them, and
                // `palette` is already exported so the entry is one line. Her `defaultScheme` is
                // 'gelcoat-white', and `palette({})` is her own resolver called with no colourway,
                // which her own code resolves to that default — the table she would use, not one
                // transcribed here.
                //
                // ⚠️ Without this the bake fails outright with "ReferenceError: MATS is not defined",
                // exactly as the punt and the console did. That is what it did on 2026-08-16's first
                // run, and it is a loud failure rather than a wrong boat — which is the one good
                // thing about this class of gap.
                ["sportSkiffMk2IsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] = "palette({}).mats",
                },

                // ---- the SAIL RIG KIT's two sloops (owner drop 2026-09-06) -----------------------
                // Same shape as the five hulls above — no `MATS` const, `palette(opts).mats` inside
                // `_paint` — but they are the FIRST rigs for which `palette({}).mats` on its own
                // would be WRONG, and it fails in the quiet direction rather than the loud one.
                //
                // MEASURED in the repo's own V8 (2026-09-06): the full table is EIGHTEEN entries on
                // the 30 and NINETEEN on the 88. HullMeshDef.HullRampSlots is 16, and
                // HullMeshDef.IsUsable() returns false above it — so the bare form does not blow up
                // at extraction, it writes a def the game refuses to present.
                //
                // Filtering to the materials the static face list actually names gives FOURTEEN on
                // both, two slots clear of the cap. The zodiac's idiom, for the zodiac's reason: the
                // used set comes off the rig's OWN faces, in the rig's OWN MATS key order, so `paint`
                // stays index 0 — which is what the face packer resolves an unknown material to.
                //
                // What the filter drops is exactly the sail's palette: canvas, sail, batten (+ moto
                // on both, and mast on the 88, which paints her spars from `spar` instead). Those
                // are unreferenced by `F` because the sails are not IN `F` — they are built by
                // `dynamicFaces(o, pose, view)` per pose. Dropping them therefore removes no
                // geometry from this bake; it removes ramps nothing in this bake points at.
                //
                // ⚠️ And it is the arithmetic that sizes the seam: 14 used + 3 sail ramps = 17 > 16.
                // A future articulated SAIL part cannot share the body's ramp table.
                ["sloopIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=palette({}).mats,used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                ["sloop88IsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=palette({}).mats,used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // ---- the DUALLY 3500 — the first ROAD VEHICLE (ADR 0035) -------------------------
                // Same gap as the five hulls above and for the same reason: she has no `MATS` const
                // at all, because her table depends on a paint axis (`makeMats(s)` reads s.paint and
                // s.weather). Widening `MATS:MATS` fails outright with "ReferenceError: MATS is not
                // defined", which is what her first bake did on 2026-08-17.
                //
                // `resolve({})` is her own resolver called with no options, so this is the table she
                // would use for her default build (`paint:'white'`, `weather:0.32`) — not one
                // transcribed here. It is the SAME pose her face list is extracted at
                // (`build(resolve({}))`), which is what keeps the geometry and the palette describing
                // one truck.
                //
                // ⚠️ Both names are unqualified ON PURPOSE. This expression is inserted INSIDE the
                // rig's own closure, so `makeMats` and `resolve` are in scope. Qualifying them as
                // `VehicleIso.makeMats(...)` is the shape a PROBE needs (the widening puts symbols on
                // the global, it does not put them in scope) and it is wrong here.
                //
                // ⚠️ Her MATS is an OBJECT KEYED BY NAME, so the fleet's "MATS order IS the baked
                // material index" law does not transfer. What DOES carry over is the part that
                // matters: the packer resolves an unknown material name to index 0, so the default
                // ramp must be FIRST — and `paint` is her first key, which her own fallback
                // (`MATS[f.mat] || MATS.paint`) agrees with. Pinned by DuallyIsoKitProbeTests.
                // ⚠️ AND SHE DOES NOT FIT THE SHADER EITHER, exactly as the zodiac does not: she
                // declares SEVENTEEN materials and `_RampMeta` is a `float4[16]`, so the plain
                // `makeMats(resolve({}))` bakes a def that is "not usable" and no vehicle-side change
                // could fix it. Same fix, and it is a MEASUREMENT rather than a hand-written list.
                //
                // Measured in the repo's own V8, 2026-08-17: her faces reference exactly SIXTEEN of
                // the seventeen. The one nothing names is `glow`, and it is not an oversight — it is
                // the LIT variant of her lamps, belonging to the rig's night pass, which this mesh
                // does not carry. A ramp no face references cannot colour a pixel.
                //
                // Order is preserved and therefore still load-bearing: `paint` is first in her MATS
                // and IS used (172 faces), so it stays index 0 — which is what the face packer
                // resolves an unknown material name to, and what her own `MATS[f.mat] || MATS.paint`
                // fallback agrees with.
                ["vehicleIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // ---- the MODERN 3500 — the second crew-cab dually, Codex drop 2026-09-13 --------
                // The same gap as her older namesake's above, for the same reason: no module-level
                // `MATS`, because her table is built per-pose by `makeMats(s)` off her paint, trim and
                // lamp axes. Without this entry the shim widens the exported literal to publish a
                // binding that was never declared and V8 throws `ReferenceError: MATS is not defined`
                // — which is exactly what a bake of her did on 2026-09-14, and it is a SYMPTOM.
                //
                // ⚠️ THIS ALONE DID NOT MAKE HER BAKEABLE. As delivered she declared 27 ramps and USED
                // all 27 against the shader's 16, so the filter below dropped NOTHING, and a
                // `VehicleRigFleet.NotBaked` entry kept the baker away from this expression. The rig
                // re-issued on 2026-09-16 folds her palette to 16 upstream; that entry is gone, and
                // every bake of her now runs this expression.
                //
                // It was registered while she was still blocked, for two reasons. The defect was real
                // and was traced rather than guessed. And a fold changes WHICH keys `makeMats` returns
                // without changing that it is a function, so the entry outlived the blocker and her
                // first bake needed no rediscovery. Modern3500KitProbeTests also evaluates THIS
                // registered string through the same widening the baker uses and counts what comes
                // back, so CI exercises it on every run.
                //
                // Character-for-character the Dually's, deliberately — a different shape here would be
                // a second mechanism to reason about for no gain.
                ["modern3500.rig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                ["modern350.rig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                ["modern2500.rig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // The sedan: the same per-pose `makeMats(s)` and the same used-set filter. On Node her
                // rest build names 15 of 16 materials; `glow` is the night lamp and drops out.
                ["sedanIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // The family van: the sedan's per-pose `makeMats(s)` and the same used-set filter. On
                // Node her rest build names 15 of 16 materials; `glow` is the night lamp and drops out.
                ["familyVanIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // The SUV: the same per-pose `makeMats(s)` and used-set filter. On Node her rest build
                // also names 15 of 16 materials; `glow` is the night lamp and drops out.
                ["suvIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // The compact tractor: the same per-pose `makeMats(s)` and used-set filter. On Node her
                // rest build names 11 of 13 materials; `glow` (night) and `lensA` drop out.
                ["tractorIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // The forklift: the same per-pose `makeMats(s)` and used-set filter. On Node her rest
                // build names 12 of 13 materials; `glow` (night) drops out.
                ["forkliftIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // ---- the OTTER 8x8 — the second road vehicle, and the first amphibian ----------
                // Same gap and the same fix as the Dually's above: no `MATS` const, because her table
                // is built per-pose by `makeMats(s)` off her paint and weather axes. The expression is
                // character-for-character the Dually's — build the table, build the face list at the
                // SAME pose, and keep only the ramps some face actually names.
                //
                // ⚠️ FOR HER THE FILTER IS NOT WHAT MAKES HER FIT, and that distinction is the whole
                // history of this vehicle. She declared 22 and USED 17 — one over the shader's 16 — so
                // filtering could not save her the way it saved the Dually (17/16) and the zodiac
                // (18/14), and she sat unbakeable from #558. The fix was an ART merge, landed
                // 2026-08-19: the cockpit `mat` folded into `mesh`. She now declares 21 and uses 16,
                // and the filter drops only the five no face names — `trim`, `canvas`, `track`,
                // `glass` and `glow`. Each is genuinely absent from THIS build: `track` belongs to the
                // tracked variant (a different face list entirely, 1224 vs 1296), `canvas` to the
                // canopy fittings, and `glow`/`glass` to her night pass.
                //
                // ⚠️ So the used count is 16 EXACTLY, with no headroom. A 17th ramp reaching a face
                // makes her unplaceable again, which is why OtterIsoKitProbeTests pins the count in
                // both directions rather than only asserting she fits.
                //
                // Order is load-bearing here as everywhere: `paint` is her first key and IS used
                // (116 faces), so it stays index 0 — which is what the face packer resolves an unknown
                // material name to, and what her own `MATS[f.mat] || MATS.paint` fallback agrees with.
                ["amphibIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // ---- THE ROAD FLEET (kit drop 2026-08-27) — five wheeled rigs, one shape --------
                // Every one of them is the Dually's generator shape exactly: no `MATS` const,
                // because the table is built per-pose by a private `makeMats(s)` off the paint and
                // weather axes; `MATS[f.mat] || MATS.paint` is the rig's own fallback; `paint` is
                // the first key and IS used, so it stays index 0 — which is what the face packer
                // resolves an unknown material name to. Keyed by NAME, not index-ordered, so the
                // fleet's "MATS order IS the baked material index" law does not transfer.
                //
                // ⚠️ Both names are unqualified ON PURPOSE — this expression is inserted INSIDE the
                // rig's own closure, where `makeMats` and `resolve` are in scope. Qualifying them
                // is the shape a PROBE needs and is wrong here.
                //
                // MEASURED in the repo's own V8 through this exact injection, 2026-09-16, on the
                // re-cut fleet (declared → filtered):
                //     vanIsoRig        25 → 16      aeroSemiIsoRig     25 → 16
                //     boxIsoRig        25 → 16      classicSemiIsoRig  25 → 16
                //     convBoxIsoRig    25 → 16
                // (Before the re-cut, 2026-08-27: 17 → 15 on the van and the aero, 17 → 16 on the
                // other three.) All five fit the facet shader's float4[16] `_RampMeta` at the DEFAULT
                // pose — every one AT the cap, with no slot to spare — which is the pose the face
                // list is extracted at, so the palette and the geometry go on describing one truck.
                //
                // ⚠️ WHAT THE FILTER DROPS IS THE NIGHT LAMP, and that is a real limit rather than
                // an oversight. `head` (unlit) and `glow` (lit) are the two forms of one lamp and
                // MEASURED NEVER APPEAR IN THE SAME BUILD — so the day pose keeps `head` and drops
                // `glow`, exactly as the Otter's night pass is dropped. A mesh that had to carry
                // both would be SEVENTEEN on all five (before the re-cut, only on the two box trucks
                // and the classic semi). RoadFleetKitProbeTests pins both halves.
                ["vanIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },
                ["boxIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },
                ["convBoxIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },
                ["aeroSemiIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },
                ["classicSemiIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),F=build(resolve({}))," +
                        "used={},out={};" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",
                },

                // ---- THE TRAILER SET — ONE rig, FOUR towed bodies -------------------------------
                // ⚠️ NOT the five-line pattern above, and the difference is the whole (file, pick)
                // trap. A `Reconstructions` entry is keyed by FILE and can produce only ONE table,
                // but this rig builds four different bodies — so a filter run at ONE body drops the
                // OTHERS' ramps, and the face packer resolves an unknown material name to index 0.
                //
                // MEASURED, 2026-08-27: `resolve({})` defaults to `reefer53`, and filtering there
                // drops `wood` — which the flatbed deck is the only thing that names. The planked
                // lumber deck would have rendered as body paint, silently, on both flatbeds.
                //
                // So this unions the used set over EVERY body, in the rig's own MATS key order —
                // the zodiac's pattern, for the same reason she needed it (two builds, one table).
                // Measured: the four bodies' `makeMats` tables are byte-identical (14 keys, same
                // order), the union of what their faces name is TWELVE, `paint` is first and used,
                // and the two dropped are `glass` and `glow` — the night pass, which this mesh does
                // not carry. Twelve is comfortably inside the float4[16] `_RampMeta`.
                //
                // ⚠️ RE-MEASURED 2026-09-18 on the re-cut rig (2822a7fa…): the tables are still byte-
                // identical but carry 22 keys, and the union is SIXTEEN — the cap itself, zero headroom
                // (`paint` still first). Six are dropped: `glass`, `glow`, `p2Pressed`, `p2Hood`, `p2Lens`,
                // `p2Liner`. `glow` is the one a trailer can still paint — the reefers' night pass — so
                // a union over every build of every body would be SEVENTEEN, one over the cap. This is
                // the DEFAULT builds' union, which is what the mesh carries; take a ramp out before
                // anything widens it to the night builds.
                ["trailerIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(){var M=makeMats(resolve({})),used={},out={};" +
                        "for(var b in BODIES){var F=build(resolve({body:b}));" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;}" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})()",

                    // ⭐ THE PER-BODY CELL, in the one shape the extractor reads.
                    //
                    // This rig publishes each body's cell as TWO calls returning TWO records —
                    // `cellFor(b)` gives {W,H,cx,gy} and `pivotFor(b)` gives {x,y} — while
                    // ExtractFrom reads ONE object with `W`, `H`, `pivot.x/.y` and `defaultElev` on
                    // it (RigHullExtraction.HullScope). So this is a RENAME, not an invention: every
                    // value below is the rig's own, fetched through the rig's own accessors.
                    //
                    // ⚠️ IT MATTERS BECAUSE THE FOUR BODIES DO NOT SHARE A CELL. The global carries
                    // the LONG one (640×480 @ 320,300) because a 16.15 m trailer needs it; the two
                    // pups take the 384×320 road cell. Reading the global's for all four would put
                    // the pups' pivot 86 px low and hand them a cell two and a half times the area
                    // their art occupies — a silent, entirely plausible wrong bake, and the fourth
                    // place in this drop where a missing pick does not throw.
                    //
                    // `defaultElev` rides along because HullScope redirects the elevation with the
                    // cell (a rig that gives each body its own camera gives each its own bake
                    // elevation). These four share one — DEFAULT_ELEV, 40 — and saying so explicitly
                    // is what stops it reading `undefined` and posing the whole bake at NaN.
                    ["cellOf"] =
                        "function(b){var c=cellFor(b),p=pivotFor(b);" +
                        "return {W:c.W,H:c.H,pivot:{x:p.x,y:p.y},defaultElev:DEFAULT_ELEV};}",
                },

                // ---- THE ATV PACK — ONE rig, THREE bodies you sit astride (drop 2026-09-06) ------
                // The trailer set's UNION shape, for the trailer set's reason: a `Reconstructions`
                // entry is keyed by FILE and can produce only ONE table, and this rig builds three
                // different bodies. Filtering at one of them would drop the others' ramps, and the
                // face packer resolves an unknown material name to index 0 — a silent re-paint.
                //
                // ⚠️ `resolve({})` on this rig defaults to the QUAD, and an unknown body id does too:
                // measured 2026-09-06, `render(d,{body:'NONSENSE'})` is the quad to ZERO pixels. So
                // the loop is over `SPECS`, never over a single default.
                //
                // MEASURED in the repo's own V8 on the delivered bytes, 2026-09-06:
                //   · `makeMats` declares THIRTEEN, in order
                //     paint,trim,cloth,shade,iron,galv,chrome,alloy,rubber,lensR,head,glass,glow;
                //   · all three bodies' faces name the SAME NINE, so the union is nine and the
                //     filtered table is paint,cloth,iron,galv,chrome,alloy,rubber,lensR,head;
                //   · the four dropped are genuinely absent from these builds — `glass` and `glow`
                //     belong to the night pass, `shade` to nothing the mesh carries, and `trim` to
                //     the bike's MX number plate, which is the `lamp:false` BUILD and not this one.
                //
                // Nine against the facet shader's float4[16] `_RampMeta` is the widest headroom any
                // vehicle in the fleet has had (the Dually filters to 16, the Otter to 16 exactly).
                //
                // Order is load-bearing as everywhere: `paint` is first in the rig's own table and IS
                // used, so it stays index 0 — which is what the packer resolves an unknown material
                // to, and what the rig's own `MATS[f.mat] || MATS.paint` fallback agrees with.
                //
                // ⭐ THE VALUES ARE THE MACHINE'S OWN PAINT (owner's ruling, 2026-10-14: the enduro
                // teal, the trike gold, the quad sage — the pack's own presets). The rig's render
                // builds its table per call, `makeMats(resolve(opts))`, and `makeMats` reads only
                // `paint`, `weather` and `night` off that bag — so the reconstruction takes the SAME
                // bag, the hull's `ViewOptions`, through `ViewOptionsToken`. Read off `resolve({})`
                // the table is the rig's default RED whatever the vehicle says, which is what every
                // ATV baked before the ruling. Only the colours follow the bag: the union is over
                // SPECS, so which ramps survive the filter, and their order, do not.
                //
                // ⚠️ Every name unqualified ON PURPOSE: this is inserted INSIDE the rig's closure, so
                // `makeMats`, `resolve`, `build` and `SPECS` are in scope. Qualifying them is the
                // shape a PROBE needs (the widening puts symbols on the global, not in scope) and it
                // is wrong here.
                ["atvIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["MATS"] =
                        "(function(o){var M=makeMats(resolve(o)),used={},out={};" +
                        "for(var b in SPECS){var F=build(resolve({body:b}));" +
                        "for(var i=0;i<F.length;i++)used[F[i].mat]=1;}" +
                        "for(var k in M)if(used[k])out[k]=M[k];" +
                        "return out;})(" + ViewOptionsToken + ")",
                },

                // The skiff motor is a LAYER, not a hull, so its export omits two things every hull
                // rig publishes and the extractor reads unconditionally: the pixel scale and the bake
                // elevation. Both exist under the rig's own names (`S`, `DEFAULT_ELEV`) — this is a
                // rename, not an invention, and a wrong one would misplace every vertex on screen.
                ["skiffMotorRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["swivelPt"] = "function(){return [0,YA,ZT];}",
                    ["PX"] = "S",
                    ["defaultElev"] = "DEFAULT_ELEV",
                },

                // ---- THE HELD PROPS (ADR 0053) — four rigs a FIGURE holds, one `held` each --------
                // None of the four exports F, MATS, GAIN, BIAS, LN or PX, and two of them have no ONE
                // material table to widen: the rod builds one per TIER (`makeMats(t)`), the fish one
                // per SPECIES (`matsFor(key)`). So each rig gets ONE reconstructed symbol, `held`, and
                // the held-prop bake (HeldPropFleet) reads everything else through it — the table via
                // RigPropExtraction.MaterialsCall. Its members:
                //   · variants — the states the rig enumerates, in the rig's own order;
                //   · faces(v) — the rig's OWN builder at the rig's OWN held pose (D1): resolveR, atFn
                //                and facesOf for the rod; resolveR, frameOf and facesOf for the spade;
                //                resolve at the tail rest and facesOf for a fish; facesFor plus the
                //                carry offset for a bucket (a transcription: bucketRig.js:318-319);
                //   · mats(v)  — the rig's own table for that state;
                //   · grip(v)  — where the hand is, in the faces' metres, MEASURED off the rig's pose so
                //                the bake can assert it is the origin rather than assume it: gripLocal()
                //                for the rod, the shaft at s = 0 for the spade, the bail apex or the tray's
                //                near rim after the carry offset, and for a fish the body's centreline at
                //                gripU, read off the loft's own rings (a ring's centroid IS the spine at
                //                its u; three rings' quadratic reproduces the rig's quadratic `lat` and
                //                linear `yOf` exactly at a rest, where sweep and wave are 0);
                //   · pose(v)  — the pose as text, for the def's provenance;
                //   · lines(v) — the parts the rig PLOTS instead of building (D2: the shader's line pass
                //                is PR 3), sampled by a transcription of the rig's own loop: the blank
                //                (rodIsoRig.js:172-187), the shaft (shovelIsoRig.js:138-151), the bail
                //                (bucketRig.js:257-271) and a fish's two eyes (fishIsoRig2.js:244-248);
                //   · edge     — the rig's EDGE (the bucket's is 0.13, the others' 0.12);
                //   · keyline(v) — whether the rig draws its 1 px outer keyline for that state: always
                //                for the rod, spade and bucket (rodIsoRig.js:209, shovelIsoRig.js:173,
                //                bucketRig.js:294), and for a fish whatever its own resolve() says
                //                (KEYLINE_DEFAULT, off since ADR 0031) — read, not restated in C#.
                // The bucket adds `cell` — it exports two pivots and no `pivot`, and carry is PXC — and
                // meta(v), its tier, fill and catch.
                //
                // ⚠️ Every accessor THROWS on an unknown state. Each of these rigs silently falls back
                // to a default for a name it does not know (the coast rod, the mackerel, the pail), and
                // a bake that asked for one thing and got another must not look like success.
                //
                // ⚠️ Names unqualified ON PURPOSE, as for the ATV pack: this runs inside the closure.
                ["rodIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["PX"] = "S",
                    ["held"] =
                        "(function(){" +
                        "function R(v){if(!Object.prototype.hasOwnProperty.call(TIERS,v))" +
                        "throw new Error('RodIso.held: unknown tier '+v);return resolveR(0,{tier:v});}" +
                        "function AT(r){return atFn(r.t,r.pitch,r.yaw,r.bend,r.zOff);}" +
                        "return {edge:EDGE,variants:ORDER.slice()," +
                        "faces:function(v){var r=R(v);return facesOf(r.t,AT(r));}," +
                        "mats:function(v){return makeMats(R(v).t).MATS;}," +
                        "grip:function(v){R(v);return gripLocal();}," +
                        "keyline:function(v){R(v);return true;}," +
                        "pose:function(v){var r=R(v);return 'held: pitch '+(r.pitch/DEG).toFixed(4)+" +
                        "' deg, yaw '+(r.yaw/DEG).toFixed(4)+' deg, bend '+r.bend+', zOff '+r.zOff;}," +
                        "lines:function(v){var r=R(v),t=r.t,at=AT(r),ramps=[],pts=[];" +
                        "function slot(a){var i=ramps.indexOf(a);if(i<0){ramps.push(a);i=ramps.length-1;}return i;}" +
                        "var g0=0.16,steps=Math.ceil((t.len-g0)*S*2.2);" +
                        "for(var i=0;i<=steps;i++){var s=g0+(t.len-g0)*i/steps,frac=(s-g0)/(t.len-g0),p=at(s);" +
                        "var ramp=t.blank,bi=t.blankIdx;if(t.wrap&&frac>0.06&&frac<0.16){ramp=t.wrap;bi=3;}" +
                        "var idx=Math.max(0,Math.min(ramp.length-1,frac<0.30?bi-1:(frac>0.86?bi+1:bi)));" +
                        "pts.push([p[0],p[1],p[2],slot(ramp),idx,(t.thick===2&&frac<0.60)?Math.max(0,idx-2):-1]);}" +
                        "return {ramps:ramps,lines:[{name:'blank',bias:0.03,dots:false,pts:pts}]};}" +
                        "};})()",
                },
                ["shovelIsoRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["PX"] = "S",
                    ["held"] =
                        "(function(){" +
                        "function R(v){if(v!=='')throw new Error('ShovelIso.held: the spade has one state, not '+v);" +
                        "return resolveR(0,{});}" +
                        "function FR(r){return frameOf(r.pitch,r.yaw,r.zOff);}" +
                        "return {edge:EDGE,variants:['']," +
                        "faces:function(v){return facesOf(FR(R(v)));}," +
                        "mats:function(v){R(v);return MATS;}," +
                        "grip:function(v){return FR(R(v)).at(0);}," +
                        "keyline:function(v){R(v);return true;}," +
                        "pose:function(v){var r=R(v);return 'held: pitch '+(r.pitch/DEG).toFixed(4)+" +
                        "' deg, yaw '+(r.yaw/DEG).toFixed(4)+' deg, zOff '+r.zOff;}," +
                        "lines:function(v){var fr=FR(R(v)),pts=[],sA=-0.295,sB=0.325,steps=Math.ceil((sB-sA)*S*2.4);" +
                        "for(var i=0;i<=steps;i++){var s=sA+(sB-sA)*i/steps,frac=(s-sA)/(sB-sA),p=fr.at(s);" +
                        "var idx=Math.max(0,Math.min(WOOD.length-1,frac<0.18?2:(frac>0.82?4:3)));" +
                        "pts.push([p[0],p[1],p[2],0,idx,Math.max(0,idx-2)]);}" +
                        "return {ramps:[WOOD],lines:[{name:'shaft',bias:0.03,dots:false,pts:pts}]};}" +
                        "};})()",
                },
                ["bucketRig.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["PX"] = "S",
                    ["held"] =
                        "(function(){var V={};" +
                        "Object.keys(TIERS).forEach(function(k){var T=TIERS[k];FILLS.forEach(function(f){" +
                        "if(f==='empty')V[T.id+'_empty']={tier:+k,fill:f,kind:''};" +
                        "else CATCHES.forEach(function(c){V[T.id+'_'+f+'_'+c]={tier:+k,fill:f,kind:c};});});});" +
                        "function R(v){if(!Object.prototype.hasOwnProperty.call(V,v))" +
                        "throw new Error('BucketIso.held: unknown state '+v);return V[v];}" +
                        "function OFF(s){var T=TIERS[s.tier];return s.tier===3?[0,T.LY,-T.h]:[0,0,-(T.h+T.bail)];}" +
                        "function MOVE(p,o){return [p[0]+o[0],p[1]+o[1],p[2]+o[2]];}" +
                        "return {edge:EDGE,cell:{W:W,H:H,pivot:PXC},variants:Object.keys(V)," +
                        "meta:function(v){var s=R(v);return TIERS[s.tier].id+'|'+s.fill+'|'+s.kind;}," +
                        "faces:function(v){var s=R(v),o=OFF(s);" +
                        "return facesFor(s.tier,s.fill,s.kind||'fish').map(function(f){" +
                        "var c={};for(var k in f)c[k]=f[k];c.v=f.v.map(function(p){return MOVE(p,o);});return c;});}," +
                        "mats:function(v){R(v);return MATS;}," +
                        "grip:function(v){var s=R(v),T=TIERS[s.tier];" +
                        "return MOVE(s.tier===3?[0,-T.LY,T.h]:[0,0,T.h+T.bail],OFF(s));}," +
                        "keyline:function(v){R(v);return true;}," +
                        "pose:function(v){var s=R(v);return 'carry: tier '+s.tier+', offset '+" +
                        "OFF(s).map(function(x){return x.toFixed(4);}).join(',')+' m, swing 0, tilt 0';}," +
                        "lines:function(v){var s=R(v);if(s.tier===3)return {ramps:[],lines:[]};" +
                        "var T=TIERS[s.tier],o=OFF(s),arc=bailArc(T),pts=[];" +
                        "for(var i=0;i<arc.length;i++){var u=i/(arc.length-1),top=Math.sin(Math.PI*u)," +
                        "idx=top>0.72?3:(top>0.3?2:1),p=MOVE(arc[i],o);" +
                        "pts.push([p[0],p[1],p[2],0,idx,Math.max(0,idx-1)]);}" +
                        "return {ramps:[s.tier===2?PLAST:STEEL],lines:[{name:'bail',bias:0.03,dots:false,pts:pts}]};}" +
                        "};})()",
                },
                ["fishIsoRig2.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["PX"] = "S",
                    ["held"] =
                        "(function(){var NSEG=9,NR=8;" +
                        "function R(v){if(!Object.prototype.hasOwnProperty.call(SPECIES,v))" +
                        "throw new Error('FishIso2.held: unknown species '+v);" +
                        "var r=resolve({species:v,rest:'tail',frame:0});" +
                        "if(r.gripU==null)throw new Error('FishIso2.held: the tail rest has no grip for '+v);return r;}" +
                        "function RINGS(F){var c=[],i,k;" +
                        "if(F.length<NSEG*NR)throw new Error('FishIso2.held: the body loft changed shape');" +
                        "for(i=0;i<NSEG-1;i++)for(k=0;k<NR;k++)if(F[i*NR+k].v[3]!==F[(i+1)*NR+k].v[0])" +
                        "throw new Error('FishIso2.held: the body loft changed shape');" +
                        "for(i=0;i<=NSEG;i++){var p=[0,0,0];for(k=0;k<NR;k++){" +
                        "var q=i<NSEG?F[i*NR+k].v[0]:F[(NSEG-1)*NR+k].v[3];p[0]+=q[0]/NR;p[1]+=q[1]/NR;p[2]+=q[2]/NR;}" +
                        "c.push(p);}return c;}" +
                        // The rig's ORDER, then any species a kit registered into SPECIES after load
                        // (the coast species kit's smelt, tomcod, cunner), read when asked, not at load.
                        "return {edge:EDGE,get variants(){return ORDER.concat(Object.keys(SPECIES)" +
                        ".filter(function(k){return ORDER.indexOf(k)<0;}));}," +
                        "faces:function(v){return facesOf(R(v)).F;}," +
                        "mats:function(v){R(v);return matsFor(v).MATS;}," +
                        "keyline:function(v){return R(v).outline;}," +
                        "grip:function(v){var r=R(v),C=RINGS(facesOf(r).F),x=r.gripU*NSEG," +
                        "j=Math.max(0,Math.min(NSEG-2,Math.round(x)-1)),t=x-j," +
                        "w=[(t-1)*(t-2)/2,-t*(t-2),t*(t-1)/2],g=[0,0,0];" +
                        "for(var m=0;m<3;m++)for(var a=0;a<3;a++)g[a]+=w[m]*C[j+m][a];return g;}," +
                        "pose:function(v){var r=R(v);return 'rest: tail, frame 0, pitch '+r.pitch+', curve '+r.curve+', gripU '+r.gripU;}," +
                        "lines:function(v){var e=facesOf(R(v)).eyes;" +
                        "return {ramps:[matsFor(v).MATS.fin.ramp],lines:[{name:'eyes',bias:0.05,dots:true," +
                        "pts:e.map(function(p){return [p[0],p[1],p[2],0,0,-1];})}]};}" +
                        "};})()",
                },
                // The shellfish family: everything that comes out of a pot, a rake or a flat, in a hand.
                // Hosted by the crustacean rig because it is the one catch rig with a 3D light; the
                // shellfish rig is a flat 2D stamper with no camera, gain or light of its own.
                //   · lobster, crab — the rig's OWN builder at its OWN held pose, exactly the call its
                //     render() makes for a held cell (crustaceanRig2.js:427: frame 0, scale 1, sway
                //     -0.10, plus HELD_ROLL for the crab), the faces and plots moved so the grip the
                //     builder returns is the origin (the bucket's pattern);
                //   · green_crab — the crab, its ramps passed through the coast kit's OWN crabMap
                //     (coastSpeciesRig.js:278-280, widened in by RigMeshSymbols.AddOnWidenings), the same
                //     exact-then-nearest rule its recolour() applies to the crab's pixels (:282-288). The
                //     kit's yellow mottle and five teeth are pixel passes a mesh cannot carry;
                //   · mussel, clam, scallop, oyster, periwinkle (Shellfish2.KINDS) and the coast kit's
                //     SHELLS (quahog, surfclam) — THE HANDFUL the game hands over: one catch item is a
                //     clutch in one hand, as renderHandful draws it (shellfishRig2.js:96-100): five shells
                //     for a TINY kind, three otherwise, at its spots around hpivot (the grip), each turned
                //     by the stamp's angle (:83), each an ellipsoid of the kind's own SIZES len x wid. The
                //     spots are screen pixels; their depth is unsquashed by the rig's own elevation
                //     (sin DEFAULT_ELEV, the 0.64 the stamper squashes by). ⚠️ A shell's THICKNESS is the
                //     one number no rig gives (THICK, a fraction of its width): a reconstruction constant.
                ["crustaceanRig2.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["PX"] = "S",
                    ["held"] =
                        "(function(){" +
                        "var SPOTS_TINY=[[2,3],[4,3],[3,5],[5,5],[3,2]],SPOTS=[[2,3],[5,3],[3,5]],ANG=[0,0.7,-0.5,1.2]," +
                        "THICK={periwinkle:0.9,scallop:0.3},THICK_DEFAULT=0.5;" +
                        "function CS(){return typeof CoastSpecies==='object'&&CoastSpecies?CoastSpecies:null;}" +
                        "function SF(){return typeof Shellfish2==='object'&&Shellfish2?Shellfish2:null;}" +
                        "function V(){var v=KINDS.slice(),c=CS(),s=SF();" +
                        "if(c&&c.crabMap)v.push('green_crab');" +
                        "if(s)v=v.concat(s.KINDS);" +
                        "if(s&&c&&c.SHELLS)v=v.concat(Object.keys(c.SHELLS));return v;}" +
                        "function R(v){if(V().indexOf(v)<0)throw new Error('Crustacean2.held: unknown state '+v);" +
                        "if(v==='green_crab')return {crust:'crab',green:true};" +
                        "if(KINDS.indexOf(v)>=0)return {crust:v,green:false};" +
                        "var s=SF(),c=CS();" +
                        "if(s.KINDS.indexOf(v)>=0)return {shell:v,len:s.SIZES[v].len,wid:s.SIZES[v].wid,ramp:s.PAL[v],tiny:!!s.TINY[v]};" +
                        "var q=c.SHELLS[v];return {shell:v,len:q.len,wid:q.wid,ramp:q.ramp,tiny:false};}" +
                        "function GEO(r){var cr=r.crust==='crab';" +
                        "var g=(cr?crab:lobster)('held',0,1,{sway:-0.10+(cr?HELD_ROLL:0)});" +
                        "var o=[-g.grip[0],-g.grip[1],-g.grip[2]],M=function(p){return [p[0]+o[0],p[1]+o[1],p[2]+o[2]];};" +
                        "return {F:g.F.map(function(f){var c={};for(var k in f)c[k]=f[k];c.v=f.v.map(M);return c;})," +
                        "Pl:g.Pl.map(function(L){return {a:M(L.a),b:M(L.b),mat:L.mat,k:L.k};}),grip:M(g.grip)};}" +
                        "function SHELLF(r){var s=SF(),hp=s.hpivot,sq=Math.sin(DEFAULT_ELEV*DEG),sp=r.tiny?SPOTS_TINY:SPOTS,F=[]," +
                        "t=(THICK[r.shell]||THICK_DEFAULT)*r.wid;" +
                        "sp.forEach(function(q,i){var x=(q[0]+0.5-hp.x)/S,y=-(q[1]+0.5-hp.y)/(S*sq);" +
                        "ellipsoid(F,[0,0,0],[r.wid/2,r.len/2,t/2],8,'SHELL',0,chain(rotZ(Math.PI/2-ANG[i%4]),mv(x,y,0)),5);});" +
                        "return F;}" +
                        "function MAP(ramp){var m=CS().crabMap,keys=Object.keys(m);return ramp.map(function(h){" +
                        "if(m[h])return m[h];var c=hex2rgb(h),best=1e9,to=h;keys.forEach(function(k){var d=hex2rgb(k)," +
                        "e=(d[0]-c[0])*(d[0]-c[0])+(d[1]-c[1])*(d[1]-c[1])+(d[2]-c[2])*(d[2]-c[2]);if(e<best){best=e;to=m[k];}});return to;});}" +
                        "function MT(r){if(r.shell)return {SHELL:{ramp:r.ramp.slice(),off:0}};var T=MATS[r.crust];" +
                        "if(!r.green)return T;var o={};for(var k in T)o[k]={ramp:MAP(T[k].ramp),off:T[k].off};return o;}" +
                        "return {edge:EDGE,get variants(){return V();}," +
                        "faces:function(v){var r=R(v);return r.shell?SHELLF(r):GEO(r).F;}," +
                        "mats:function(v){return MT(R(v));}," +
                        "grip:function(v){var r=R(v);return r.shell?[0,0,0]:GEO(r).grip;}," +
                        "keyline:function(v){var r=R(v);return r.shell?false:KEYLINE_DEFAULT;}," +
                        "pose:function(v){var r=R(v);return r.shell" +
                        "?'handful: '+(r.tiny?SPOTS_TINY:SPOTS).length+' shells at the handful spots, variant 0, thickness '+(THICK[r.shell]||THICK_DEFAULT)+' x width'" +
                        ":'held: frame 0, scale 1, sway '+(-0.10+(r.crust==='crab'?HELD_ROLL:0)).toFixed(4)+(r.green?', crabMap ramps':'');}," +
                        "lines:function(v){var r=R(v);if(r.shell)return {ramps:[],lines:[]};" +
                        "var g=GEO(r),M=MT(r),ramps=[],lines=[],dots=[];" +
                        "function slot(a){var i=ramps.indexOf(a);if(i<0){ramps.push(a);i=ramps.length-1;}return i;}" +
                        "g.Pl.forEach(function(L,n){var s=slot((M[L.mat]||M.LEG).ramp),k=Math.max(0,Math.min(4,L.k));" +
                        "if(L.a[0]===L.b[0]&&L.a[1]===L.b[1]&&L.a[2]===L.b[2])dots.push([L.a[0],L.a[1],L.a[2],s,k,-1]);" +
                        "else lines.push({name:'plot'+n,bias:0.03,dots:false,pts:[[L.a[0],L.a[1],L.a[2],s,k,-1],[L.b[0],L.b[1],L.b[2],s,k,-1]]});});" +
                        "if(dots.length)lines.push({name:'dots',bias:0.05,dots:true,pts:dots});" +
                        "return {ramps:ramps,lines:lines};}" +
                        "};})()",
                },
                // ---- the tavern's hand props (rig 12's tavern clips, tavernProps.js) ----------------------------
                // The file is props only: it exports its pieces through the held contract (held, MATS) and nothing
                // of a camera. Its pieces are painted by rig 12's own painter ("every material is a ramp the rig's
                // own painter steps ... at the rig's camera and scale"), so the cell, the scale, the elevation, the
                // keyline colour and the key light are read off CharacterIso13 (the entry's prerequisite), never
                // retyped: W/H/pivot, PX, ELEV, SHADING.keyline and SHADING.fleetKey (the fleet's light, the one the
                // other held props shade by).
                // ⚠️ THE TONE WINDOW. Rig 12 steps a material by clamp(round(s*gain + bias + b), lo, hi) + off; the
                // held path clamps to the whole ramp. Every tavern material carries one gain and lo..hi = 1..4 of a
                // five-tone ramp, so toneMats hands the held path each ramp's lo..hi slice and BIAS is bias - lo:
                // clamp(round(x - lo), 0, hi - lo) picks ramp[lo + i], the same tone as the rig's clamp. Both throw
                // when the materials stop sharing a gain or a bias - lo, rather than baking one material wrong.
                // dith 0: flat stepped tones (owner ruling 2026-12-05, no dots), as the kit draws them.
                ["tavernProps.js"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["PX"] = "root.CharacterIso13.PX",
                    ["cell"] = "{W:root.CharacterIso13.W,H:root.CharacterIso13.H,pivot:root.CharacterIso13.pivot}",
                    ["defaultElev"] = "root.CharacterIso13.ELEV",
                    ["KEY"] = "root.CharacterIso13.SHADING.keyline",
                    ["LN"] = "root.CharacterIso13.SHADING.fleetKey",
                    ["GAIN"] =
                        "(function(){var v=null;for(var k in MATS){var x=MATS[k].gain;" +
                        "if(v!==null&&x!==v)throw new Error('TavernProps: the materials differ in gain');v=x;}return v;})()",
                    ["BIAS"] =
                        "(function(){var v=null;for(var k in MATS){var x=MATS[k].bias-MATS[k].lo;" +
                        "if(v!==null&&x!==v)throw new Error('TavernProps: the materials differ in bias - lo');v=x;}return v;})()",
                    ["toneMats"] =
                        "function(v){var M=held.mats(v),o={};for(var k in M){var m=M[k];" +
                        "o[k]={ramp:m.ramp.slice(m.lo,m.hi+1),off:m.off||0,dith:0};}return o;}",
                },
            };

        /// <summary>One extra object literal a rig has to have widened before the exported one can
        /// reach its contents. See <see cref="InnerWidenings"/>.</summary>
        public sealed class InnerWidening
        {
            /// <summary>Must match EXACTLY ONCE, and the insertion goes immediately after it. Written
            /// tightly enough to name one literal rather than "a return statement".</summary>
            public string AnchorPattern;

            /// <summary>Verbatim JS inserted after the anchor — property names the closure already
            /// binds, so the widening EXPOSES what is there rather than computing anything.</summary>
            public string Insert;

            /// <summary>What the widening buys, for the log line and the failure message.</summary>
            public string Why;
        }

        /// <summary>
        /// ⚠️ <b>Rigs whose geometry is out of the exported literal's REACH — not merely unexported.
        /// </b>
        ///
        /// <para><see cref="Reconstructions"/> handles a symbol that is private to the rig's MODULE:
        /// the shim adds a property to the exported literal, that literal is evaluated in the module
        /// closure, so any module-level name is reachable. Every generator so far has been of that
        /// kind — the lobster's <c>facesFor</c>/<c>resolve</c> and the zodiac's <c>facesOf</c> are
        /// module-level functions, and one line each is enough.</para>
        ///
        /// <para><b><c>sportFisherIsoRig2.js</c> is not.</b> She builds each of her two hulls inside
        /// <c>makeRig(spec)</c> and returns an object that deliberately omits the geometry:
        /// <c>F</c>, <c>RIGF</c> and <c>faceList</c> are locals of that CALL, and the two calls have
        /// two different sets of them. No expression evaluated in the module closure can name
        /// either, so there is no <see cref="Reconstructions"/> entry that could work — the reach
        /// problem has to be solved where the values live, by widening <c>makeRig</c>'s OWN return
        /// literal. Both hulls get the property because both come out of the same function, which is
        /// the point: one anchor, two hulls, and no per-hull transcription.</para>
        ///
        /// <para><b>Same discipline as the outer shim, for the same reasons:</b> anchored on a regex
        /// that must match exactly once, operating on a string in memory, never a file on disk, and
        /// it retires the day the rig exports <c>faceList</c> itself. It is louder about failing than
        /// the outer one because a mis-aimed insert here produces a rig that still RUNS and still
        /// draws — it would simply have no faces to extract.</para>
        /// </summary>
        public static readonly IReadOnlyDictionary<string, IReadOnlyList<InnerWidening>>
            InnerWidenings = new Dictionary<string, IReadOnlyList<InnerWidening>>(
                StringComparer.OrdinalIgnoreCase)
            {
                // ---- the pass-6 CHARACTER body (ADR 0044, mesh characters, 2026-09-09) -----------
                // The character rig exports its geometry surface ALREADY: facesOf, pose, makeMats,
                // GAIN, BIAS, LN, BAYER, ANIMS, BUILDS, CAST and propsOf are all on the API. So it
                // needs no Reconstructions entry and no outer widening - measured in the repo's own
                // V8, 2026-09-09, every one of those is `typeof ... !== 'undefined'` on the
                // unmodified file. What it does NOT export is the one thing that decides WHICH pose
                // is asked for.
                //
                // `resolveOpts(dir, opts)` is the rig's own argument resolver, and render() is
                // literally `const {o,b,anim,u,power,carry} = resolveOpts(dir, opts)` before it
                // poses anything. It does four things a caller cannot reproduce without
                // transcribing them:
                //   * resolveBuild - DEFAULT_BUILD merged under BUILDS[preset] merged under the
                //     caller's overrides. Transcribing this is how a bake silently renders the
                //     DEFAULT man instead of the fisher (measured, this lane, before this entry
                //     existed: `build:'fisher'` as a bare string spreads character-by-character
                //     through Object.assign and resolves to nobody).
                //   * the `settle` denominator - a settle clip spans its frames INCLUSIVELY
                //     (u = f/(frames-1)); every other clip is cyclic f/frames. Getting this wrong
                //     poses the last frame of every set-down clip in the cast off by one step.
                //   * power ('short'/'long') and the carry whitelist.
                //   * the opts bag that reaches pose() as arguments[5] and carries the deck's rock
                //     into counterLean - so the POSE, not only the transform, depends on it.
                //
                // Widening it in means the mesh bake asks the rig the same question its own
                // renderer asks, rather than a C# re-derivation of it that can drift. Everything
                // else the bake needs is already public.
                //
                // NOT the outer shim's job: WidenExportedLiteral anchors on `root.<Global> = {`,
                // and this rig assigns a NAMED literal (`const API = {...}; root.CharacterIso6 =
                // API;`) so that anchor matches zero times. Same mechanism, same discipline, one
                // anchor - and `const API = {` occurs exactly once in the file.
                ["characterIsoRig6.js"] = new[]
                {
                    new InnerWidening
                    {
                        AnchorPattern = @"const API = \{",
                        Insert = " resolveOpts,",
                        Why = "the pose bake has to resolve (build, u, power, carry, opts) exactly " +
                              "as the rig's own render() does; resolveOpts is module-private and " +
                              "re-deriving it in C# is how a bake ships the wrong character.",
                    },
                },
                // The tavern props guard their load (`if (root.TavernProps) return;`), so the extractor's pass 2,
                // which runs the widened file over pass 1's global, would return before installing it and read
                // pass 1's unwidened literal. This turns the guard into "replace it": the widened file installs.
                // Nothing else in the file moves.
                ["tavernStageProps.js"] = new[]
                {
                    new InnerWidening
                    {
                        AnchorPattern = @"if \(root\.TavernStageProps\)",
                        Insert = " delete root.TavernStageProps; else if (false)",
                        Why = "Reload with the rig 13 camera and material exports on pass two.",
                    },
                },
                ["tavernProps.js"] = new[]
                {
                    new InnerWidening
                    {
                        AnchorPattern = @"if \(root\.TavernProps\)",
                        Insert = " delete root.TavernProps; else if (false)",
                        Why = "the props guard their load, so the widened file pass 2 runs would return early and " +
                              "leave pass 1's literal, which carries none of rig 12's cell, scale or light.",
                    },
                },
            };

        /// <summary>The extra literals to widen for this rig, or an empty list.</summary>
        public static IReadOnlyList<InnerWidening> InnerWideningsFor(string scriptPath) =>
            InnerWidenings.TryGetValue(Path.GetFileName(scriptPath ?? string.Empty), out var list)
                ? list
                : Array.Empty<InnerWidening>();

        /// <summary>
        /// Where a reconstruction needs THIS hull's own descriptor —
        /// <see cref="RigHullExtraction.ViewOptions"/>, the bag the rig's <c>render(dir, opts)</c>
        /// takes — it writes this token, and <see cref="ExpressionFor"/> puts the bag in its place.
        ///
        /// <para>The FILE still knows HOW (the ATV pack: <c>makeMats(resolve(opts))</c>) and the
        /// HULL says WHICH, the split <see cref="RigHullExtraction"/> keeps. No hull, or one with no
        /// options, gets <c>{}</c> — the rig's own default — so a caller that names no hull reads
        /// exactly the table it read before the token existed. Left unsubstituted it is an undeclared
        /// name, and V8 refuses it with a ReferenceError that names it rather than defaulting.</para>
        /// </summary>
        public const string ViewOptionsToken = "__hullViewOptions__";

        /// <summary>
        /// The JS expression the shim should bind <paramref name="symbol"/> to for this rig. Normally
        /// the symbol's own name (a widening); a <see cref="Reconstructions"/> entry overrides it,
        /// with <paramref name="viewOptions"/> written in for any <see cref="ViewOptionsToken"/>.
        /// </summary>
        public static string ExpressionFor(string scriptPath, string symbol, string viewOptions = null)
        {
            string file = Path.GetFileName(scriptPath ?? string.Empty);
            // Both hand prop sheets use the rig 13 camera and identical material windows.
            if (file == "tavernStageProps.js")
            {
                // The cook takes only the spoon. The unused drum has a different tonal range.
                if (symbol == "BIAS") return "MATS.ts_spoon.bias-MATS.ts_spoon.lo";
                file = "tavernProps.js";
            }
            return Reconstructions.TryGetValue(file, out var bySymbol)
                   && bySymbol.TryGetValue(symbol, out string expr)
                ? expr.Replace(ViewOptionsToken,
                               string.IsNullOrWhiteSpace(viewOptions) ? "{}" : viewOptions)
                : symbol;
        }

        /// <summary>True when this rig/symbol pair is reconstructed rather than merely widened —
        /// reported separately because the two are very different claims.</summary>
        public static bool IsReconstructed(string scriptPath, string symbol) =>
            ExpressionFor(scriptPath, symbol) != symbol;

        /// <summary>
        /// <b>Closure-private symbols an ADD-ON kit has widened into its exported literal</b> when
        /// <see cref="RigMeshExtractor.InstallAddOns"/> installs it, keyed by file name, for a held
        /// reconstruction in ANOTHER rig that reads them off the kit's global at bake time.
        ///
        /// <para>Today: the coast species kit's <c>crabMap</c>, the hex-for-hex map it repaints the
        /// rock crab's pixels green with (coastSpeciesRig.js:278-280). The crustacean rig's held
        /// reconstruction applies the SAME map to the rock crab's material ramps, so the green crab
        /// mesh is the kit's own recolour, read rather than retyped. Plain widenings (the kit's own
        /// names), so they retire the day the kit exports them.</para>
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string[]> AddOnWidenings =
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["coastSpeciesRig.js"] = new[] { "crabMap" },
            };

        /// <summary>This kit's <see cref="AddOnWidenings"/>; empty for every other file.</summary>
        public static string[] AddOnWideningsFor(string scriptPath) =>
            AddOnWidenings.TryGetValue(Path.GetFileName(scriptPath ?? string.Empty), out string[] syms)
                ? syms
                : Array.Empty<string>();
    }

    /// <summary>
    /// Pulls the STATIC face list, material table and lighting constants out of an art-director rig
    /// so they can become a real mesh (ADR 0022 phase 2).
    ///
    /// <para><b>How it gets at them.</b> Two paths, probed in order, and the first one that works
    /// wins:</para>
    /// <list type="number">
    /// <item><b>The exported path.</b> Run the rig UNMODIFIED (ADR 0021 §5) and read
    /// <c>Global.F</c>, <c>Global.MATS</c>, … straight off the public object. This is the only path
    /// that should exist long-term.</item>
    /// <item><b>The shim.</b> If — and only if — a symbol is missing, re-run a MODIFIED IN-MEMORY
    /// COPY of the source whose exported object literal is widened with exactly the missing
    /// properties. ⚠️ The file on disk is NEVER written. <c>docs/art/rigs/**</c> is the art
    /// director's source and ours to read only. <c>RigMeshExtractionTests</c> asserts the rig files
    /// are byte-identical after a run.</item>
    /// </list>
    ///
    /// <para>The shim is scoped per SYMBOL, not all-or-nothing, so partial adoption works: the day
    /// <c>F,</c> lands in a rig, F stops being shimmed with no edit here, and the day the last of
    /// the five lands, <see cref="RigMeshData.ShimmedSymbols"/> comes back empty and the widening
    /// never executes. That is the intended end state — the code below is designed to become
    /// unreachable rather than to be deleted.</para>
    /// </summary>
    /// <summary>
    /// How to extract an articulated FITTING (ADR 0022 phase 7) rather than a hull.
    ///
    /// <para><b>The one structural difference, and everything else follows from it.</b> A hull's
    /// geometry is the rig's static <c>F</c> array, built once at load and posed afterwards by
    /// transforms. A fitting has no such array: its faces come from a BUILDER that takes a pose
    /// (<c>buildOar(side, {sweep,dip})</c>, <c>motorFaces({steer,tilt,variant})</c>) and returns a
    /// freshly-generated list. So extraction must CALL something, at a pose chosen on purpose, and
    /// the choice is part of what the baked asset means — which is why it is recorded on the def.</para>
    ///
    /// <para><b>Pick the canonical pose so the runtime transform is exactly rigid.</b> The runtime
    /// poses a fitting by rotating the baked mesh about its pivot, so the baked pose must be one the
    /// real poses are a pure rotation away from. Dead ahead and untilted for an outboard; sweep 0,
    /// dip 0 for an oar. ⚠️ That is NOT always reachable through the rig's public pose API — the
    /// dory's <c>oarPose('row', t)</c> traces an ellipse that never passes through (0,0), which is
    /// precisely why the builder is called directly instead of through <c>oarFaces</c>.</para>
    /// </summary>
    public sealed class RigPropExtraction
    {
        /// <summary>JS returning the face list, evaluated against the rig's global — e.g.
        /// <c>buildOar(1,{sweep:0,dip:0})</c>. Prefixed with <c>&lt;Global&gt;.</c> by the extractor.</summary>
        public string FaceBuilderCall;

        /// <summary>
        /// <b>The same builder at a DIFFERENT pose</b> — how the extractor finds out which faces are
        /// bolted down. Optional; null means "every face moves", which is right for an oar.
        ///
        /// <para>⚠️ <b>A fitting is not necessarily one rigid body.</b> Both outboard rigs build the
        /// clamp bracket through the identity placement <c>I</c> instead of the posed <c>X</c>,
        /// because the bracket is fixed to the transom and the engine swivels ON it — so a mesh that
        /// rotated the whole face list would carry the bracket round with the cowl. That is a real
        /// defect and a subtle one (it only appears off dead ahead), and it is exactly what this probe
        /// exists to catch.</para>
        ///
        /// <para><b>Identified by MEASUREMENT, never by transcription.</b> Building the list twice and
        /// comparing vertices asks the rig which faces move; reading the rig and declaring "the
        /// bracket is the first six faces" is the class of claim this project has been burned by. Pick
        /// a probe pose with BOTH articulation axes non-zero, so a face that happens to be invariant
        /// under one of them is not mistaken for a fixed one.</para>
        /// </summary>
        public string PoseProbeFaceBuilderCall;

        /// <summary>JS returning <c>[x,y,z]</c> in hull-rig metres: the point the fitting turns
        /// about. Same prefixing.</summary>
        public string PivotCall;

        /// <summary>The object to read cell geometry (<c>W</c>/<c>H</c>/<c>pivot</c>) from, relative
        /// to the global. Empty = the global itself, which is right for a fitting that shares its
        /// hull's cell (the dory's oars are drawn through the same camera and pivot as her hull);
        /// <c>"MOTOR"</c> for one that ships its own wider cell.</summary>
        public string CellPath = "";

        /// <summary>Closure-private symbols this extraction needs on top of the usual five. The
        /// builders and the pivot function are private in every rig inspected, so they are shimmed
        /// exactly as <c>F</c>/<c>MATS</c> are — and retire the same way, on the day they are
        /// exported.</summary>
        public string[] ExtraSymbols = Array.Empty<string>();

        /// <summary>
        /// <see cref="RigCatalog"/> keys of kits installed into the host AFTER the rig (and after its
        /// widening), for a kit that adds to the rig's own tables at load: the coast species kit
        /// registers smelt, tomcod and cunner into <c>FishIso2.SPECIES</c>, so the fish rig's own
        /// builders draw them. They must run after pass 2, because pass 2 re-runs the rig and replaces
        /// its tables. Empty for every rig that stands alone.
        /// </summary>
        public string[] AddOnRigKeys = Array.Empty<string>();

        /// <summary>
        /// <see cref="RigCatalog"/> keys installed into the host BEFORE the rig's first run: the rig's
        /// own declared prerequisites (<see cref="RigEntry.Prerequisites"/>), which a rig that captures
        /// a library global when its IIFE runs needs present by then — the crustacean rig binds
        /// <c>root.IsoSolid</c> at load and calls its <c>box</c> and <c>bar</c> from its builders.
        /// Already-present globals are skipped. Empty for a rig that stands alone.
        /// </summary>
        public string[] PrerequisiteRigKeys = Array.Empty<string>();

        /// <summary>
        /// JS returning this fitting's material table, relative to the global — e.g.
        /// <c>held.mats('cane')</c>. <b>Null = the rig's own <c>MATS</c></b>, which is every hull and
        /// every boat fitting: they set nothing and take the identical road they always have.
        ///
        /// <para>For a rig whose palette is per VARIANT, so that there is no one <c>MATS</c> to widen:
        /// the rod builds a table per tier in <c>makeMats(t)</c>, the fish one per species in
        /// <c>matsFor(key)</c>. When set, <c>MATS</c> drops out of the symbols the shim must supply
        /// and the table is read from this expression instead, in its own key order — which is the
        /// order the face packer resolves names against, exactly as for <c>MATS</c>.</para>
        /// </summary>
        public string MaterialsCall;

        /// <summary>Optional JS for the fitting's articulation limits and mounts; null when it does
        /// not steer, tilt, or carry more than one instance.</summary>
        public string MaxSteerCall, MaxTiltCall, LateralMountsCall;

        /// <summary>Optional JS for the axis a steered fitting turns about, as [x,y,z] in rig space;
        /// null for a fitting that swivels straight up (every outboard).</summary>
        public string SteerAxisCall;

        /// <summary>The rig's backface rule for THIS fitting — see
        /// <see cref="RigMeshData.BackfaceRescueNeedsOptIn"/>.</summary>
        public bool BackfaceRescueNeedsOptIn = true;

        /// <summary>Whether this fitting's render path darkens depth discontinuities. <b>Defaults to
        /// FALSE</b>, unlike a hull's, because every fitting entry point in the repo passes
        /// <c>doEdge = false</c> — see <see cref="RigMeshData.DepthEdgeDarkening"/>.</summary>
        public bool DepthEdgeDarkening = false;

        /// <summary>
        /// Drop faces that are an EXACT REVERSE of an earlier one — the rigs' way of making a
        /// zero-thickness surface visible from both sides (the dory's oar blade pushes every segment
        /// twice, <c>q</c> then <c>[q3,q2,q1,q0]</c>, at <c>doryIsoRig.js:241</c>).
        ///
        /// <para><b>Why a mesh must not keep both, measured rather than assumed.</b> The pair is
        /// exactly coplanar with identical <c>db</c>, so the two carry identical depth and OPPOSITE
        /// normals, and which one you see is decided purely by how the depth test breaks a tie:</para>
        /// <list type="bullet">
        ///   <item>the rig's rasteriser (and phase 2's transcription of it) uses a strict
        ///   <c>deff &lt; zbuf</c>, so the FIRST face wins;</item>
        ///   <item>the facet shader is <c>Cull Off</c> with <c>ZTest LEqual</c>, so the LAST one
        ///   wins.</item>
        /// </list>
        /// <para>They therefore disagree by construction — and worse, neither is stable: the two
        /// faces fan-triangulate differently, so the interpolated depth at a given pixel differs in
        /// the last bits and the winner changes across a patch. Measured on the dory's oar as a
        /// 49-pixel connected patch shading from the opposite normal. On a GPU that same ambiguity
        /// is z-fighting, which on a moving oar reads as a shimmering blade.</para>
        ///
        /// <para>⚠️ <b>OFF by default, because MEASURING it refuted the obvious conclusion.</b> The
        /// reasoning above predicts that dropping the reverse should make the mesh agree with the
        /// rig. It does not: on the dory's oar the worst connected cluster got WORSE, 49 → 60
        /// (24 → 16 triangles, 4 faces dropped per oar).</para>
        ///
        /// <para><b>Why — settled by instrumenting the rasteriser rather than by reasoning
        /// (<see cref="RigPaintTrace"/>).</b> At every pixel where the mesh and the rig disagreed,
        /// the rig had painted a colour one of OUR OWN two twins computed there — 1,519 such pixels
        /// over 8 headings × 8 stroke phases, zero exceptions. So neither face is "the right one":
        /// the rig picks between them by the last bit of a barycentric sum, and its pick matches
        /// first-wins 50.6% of the time, last-wins 50.4%, its own <c>Float32Array</c> z-buffer 44.6%,
        /// front-facing 51.2%, lit 51.2%. Six rules, all chance. Dropping the twin makes us
        /// deterministic and therefore agree LESS often than a coin. The residual is not a defect and
        /// there is nothing left open: <see cref="RigAmbiguousPixels"/> is how the acceptance handles
        /// it, and the fixture that uses it resolves a half-degree feather error.</para>
        ///
        /// <para>Kept as a switch rather than deleted: the CPU-versus-GPU tie-break disagreement is
        /// real and independently worth knowing (it applies to any rig surface built this way,
        /// including the outboards), and this is the measured way to test its effect on a new
        /// fitting rather than reasoning about it.</para>
        /// </summary>
        public bool DropReverseDuplicateFaces = false;
    }

    /// <summary>
    /// How to extract ONE HULL out of a rig that builds SEVERAL (ADR 0022 phase 8).
    ///
    /// <para><b>The problem, and it is not the fitting's problem wearing a hat.</b> Every hull baked
    /// so far is one boat per rig file, and its geometry is the static <c>F</c> array the rig builds
    /// once at load. Two rigs in the 2026-08-13 fleet pack are GENERATORS — one file, many hulls,
    /// each built on demand by a private function of a variant descriptor:</para>
    /// <list type="bullet">
    ///   <item><c>lobsterBoatVariantsIsoRig.js</c> — <c>facesFor(resolve(v)).F</c>, 18 hulls
    ///   (3 sizes × 2 styles × 3 regions).</item>
    ///   <item><c>zodiacIsoRig.js</c> — <c>facesOf(buildOf(o)).F</c>, 2 builds off one loft.</item>
    /// </list>
    /// <para>Neither has an <c>F</c> at all. Twenty hulls, and the only thing standing in the way was
    /// that <see cref="RigMeshExtractor.ExtractFrom"/> hard-coded <c>{global}.F</c> for anything that
    /// was not a fitting.</para>
    ///
    /// <para><b>Why not just reuse <see cref="RigPropExtraction"/>.</b> It carries five knobs that
    /// mean something only to an articulated fitting — a pose probe, a swivel point, its own cell,
    /// and two rasteriser flags whose defaults are deliberately the OPPOSITE of a hull's
    /// (<see cref="RigPropExtraction.DepthEdgeDarkening"/> is false for a fitting and true for a
    /// hull). Routing hulls through it would change the defaults all eleven baked hulls take today,
    /// to buy nothing. A hull variant is still a hull: it wants the hull's rasteriser rules and the
    /// hull's cell, and the ONLY thing it does differently is where its face list comes from. So this
    /// type carries exactly that, and nothing else.</para>
    ///
    /// <para><b>Per-FILE knowledge stays in <see cref="RigMeshSymbols.Reconstructions"/>; per-HULL
    /// knowledge lives here.</b> How to reach a generator's private builder is a fact about the rig
    /// file and is shimmed like any other missing symbol. WHICH variant to build is a fact about the
    /// hull, and is this field. That split is why one <c>variantFaces</c> reconstruction serves all
    /// eighteen lobster boats.</para>
    /// </summary>
    public sealed class RigHullExtraction
    {
        /// <summary>
        /// JS returning this variant's face list, evaluated against the rig's global and prefixed
        /// with <c>&lt;Global&gt;.</c> — e.g.
        /// <c>variantFaces({size:'offshore',style:'hardtop',region:'fundy'})</c>.
        ///
        /// <para>Null means the static <c>F</c> array, which is the path every previously-baked hull
        /// takes and is left bit-for-bit alone.</para>
        /// </summary>
        public string FaceExpression;

        /// <summary>Closure-private symbols <see cref="FaceExpression"/> needs on top of the usual
        /// five — the generator's builder, normally. Shimmed exactly as <c>F</c>/<c>MATS</c> are, and
        /// retires the same way, on the day the rig exports it.</summary>
        public string[] ExtraSymbols = Array.Empty<string>();

        /// <summary>
        /// The same variant, written as a JS object literal for the rig's own PUBLIC entry points —
        /// e.g. <c>{size:'offshore',style:'hardtop',region:'fundy'}</c> for
        /// <c>render(dir, opts)</c>, <c>navMounts(dir, opts)</c>, <c>anchors(v)</c>.
        ///
        /// <para><b>Not a duplicate of <see cref="FaceExpression"/>, and the difference matters.</b>
        /// That one is a call into a SHIMMED private builder and is only valid inside the widened
        /// host; this one is a plain descriptor the rig accepts anywhere, and is what a probe needs
        /// in order to photograph THIS hull rather than the generator's default. Measured
        /// 2026-08-15: without it, all eighteen lobster cells rendered an identical 45,211 opaque
        /// pixels at the azimuth probe — one hull's picture deciding seventeen hulls' convention.</para>
        ///
        /// <para>Null for a static-F hull, whose rig takes no descriptor at all.</para>
        /// </summary>
        public string ViewOptions;

        /// <summary>
        /// The object THIS HULL's own cell and camera live on, relative to the global — e.g.
        /// <c>byId('convertible')</c>. Empty (the case for every hull baked before 2026-08-16) means
        /// the global itself, and that path is left bit-for-bit alone.
        ///
        /// <para><b>Why a scope and not a cell path.</b> <see cref="RigPropExtraction.CellPath"/>
        /// redirects exactly one thing — <c>W</c>/<c>H</c>/<c>pivot</c> — because a fitting shares
        /// its hull's camera and differs only in how much room its cowl needs. That is not the shape
        /// of <c>sportFisherIsoRig2.js</c>. She is a REGISTRY: her global carries no
        /// <c>defaultElev</c>, no <c>render</c>, no <c>ROCK</c> and no <c>navMounts</c> at all
        /// (measured in the repo's own V8, 2026-08-15 — the global holds only <c>PX</c>,
        /// <c>KEY</c>, <c>HULLS</c>, <c>byId</c> and the paint tables), because those are per-hull
        /// facts and her two hulls genuinely differ in every one of them: 820×770 against
        /// 1200×1170, pivots (410,475) against (600,730).</para>
        ///
        /// <para>So this redirects the whole per-hull GROUP — cell, elevation, render, rock, nav
        /// mounts — and the shading half (<c>GAIN</c>/<c>BIAS</c>/<c>LN</c>/<c>MATS</c>/<c>KEY</c>)
        /// stays on the global, which is where that rig puts it. Splitting them is not a
        /// convenience: reading <c>defaultElev</c> off her global yields <c>undefined</c>, and an
        /// undefined elevation does not fail — it poses the whole bake at NaN.</para>
        ///
        /// <para>⚠️ <b>An unknown id here is silent.</b> <c>byId</c> resolves anything it does not
        /// recognise to the FIRST hull, so a typo in this path bakes the convertible under the
        /// skybridge's id and nothing complains. That is why the per-hull geometry hash exists and
        /// why face COUNT is not the oracle.</para>
        /// </summary>
        public string HullScope = "";

        /// <summary>True when this extraction names a variant rather than taking the static array.
        /// </summary>
        public bool IsVariant => !string.IsNullOrEmpty(FaceExpression);

        /// <summary><paramref name="globalName"/>, or the per-hull object when this extraction names
        /// one. The single place the "global unless scoped" rule is written.</summary>
        public string ScopeOr(string globalName) =>
            string.IsNullOrEmpty(HullScope) ? globalName : $"{globalName}.{HullScope}";
    }

    public static class RigMeshExtractor
    {
        /// <summary>Extracts from a catalogued rig, in its own throwaway host.</summary>
        public static RigMeshData Extract(string rigKey)
        {
            var entry = RigCatalog.Get(rigKey);
            using IRigScriptHost host = RigScriptHostFactory.Create();
            var data = ExtractFrom(host, entry.ScriptPath, entry.GlobalName);
            data.RigKey = rigKey;
            return data;
        }

        /// <summary>Extracts from a catalogued rig into a host the caller owns.</summary>
        public static RigMeshData Extract(IRigScriptHost host, string rigKey)
        {
            var entry = RigCatalog.Get(rigKey);
            var data = ExtractFrom(host, entry.ScriptPath, entry.GlobalName);
            data.RigKey = rigKey;
            return data;
        }

        /// <summary>
        /// Install each kit in <paramref name="keys"/> (<see cref="RigCatalog"/> keys) into a host that
        /// already carries the rig they extend. A kit already installed is skipped, so a host read twice
        /// does not register its additions twice. The kit files are only ever READ.
        /// </summary>
        public static void InstallAddOns(IRigScriptHost host, string[] keys)
        {
            if (host == null || keys == null) return;
            foreach (string key in keys)
            {
                var entry = RigCatalog.Get(key);
                string g = entry.GlobalName;
                if (!host.EvaluateBool($"typeof {g} === 'object' && {g} !== null"))
                    RigCatalog.InstallModule(host, entry);

                // A kit with closure-private symbols another rig's held reconstruction reads
                // (RigMeshSymbols.AddOnWidenings) is re-run once with them widened in. The kit's load
                // is idempotent by assignment (it sets keys, it does not push), so the second run
                // registers the same additions over the first.
                string[] widen = RigMeshSymbols.AddOnWideningsFor(entry.ScriptPath);
                if (widen.Length == 0 || widen.All(s => HasSymbol(host, g, s))) continue;
                string source = File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, entry.ScriptPath));
                host.Execute(WidenExportedLiteral(source, g, widen, entry.ScriptPath));
                string[] still = widen.Where(s => !HasSymbol(host, g, s)).ToArray();
                if (still.Length > 0)
                    throw new InvalidOperationException(
                        $"Add-on widening of '{entry.ScriptPath}' did not take: {g}." +
                        $"{{{string.Join(",", still)}}} is still missing. The kit changed shape; re-aim " +
                        "RigMeshSymbols.AddOnWidenings. ⚠️ Do NOT edit docs/art/rigs/**.");
            }
        }

        /// <summary>
        /// Extracts from a rig that is not in <see cref="RigCatalog"/>. The catalog deliberately
        /// lists only the rigs the sprite baker actually bakes (CLAUDE.md rule 8 — importing source
        /// is not a licence to wire content), and adding the side dragger there would offer the
        /// owner a 433 MiB sprite bake that ADR 0022 exists to avoid. So mesh extraction takes an
        /// explicit path instead.
        /// </summary>
        /// <param name="scriptPath">Repo-relative, e.g. "docs/art/rigs/sideDraggerIsoRig.js".</param>
        /// <param name="globalName">The global the IIFE installs, e.g. "SideDraggerIso".</param>
        /// <param name="prop">Non-null to extract an articulated FITTING instead of the hull — its
        /// faces come from a builder called at a canonical pose rather than from the static
        /// <c>F</c> array. See <see cref="RigPropExtraction"/>.</param>
        /// <param name="hull">Non-null to extract ONE HULL from a rig that generates several — its
        /// faces come from a per-variant expression rather than from the static <c>F</c> array. See
        /// <see cref="RigHullExtraction"/>. Mutually exclusive with <paramref name="prop"/>.</param>
        public static RigMeshData ExtractFrom(IRigScriptHost host, string scriptPath, string globalName,
                                              RigPropExtraction prop = null,
                                              RigHullExtraction hull = null)
        {
            // Nonsense rather than a silent precedence rule: a fitting is not a hull variant, and
            // picking one arm quietly is how a bake ends up meaning something nobody chose.
            if (prop != null && hull != null && hull.IsVariant)
                throw new ArgumentException(
                    $"Both a fitting and a hull-variant extraction were given for '{scriptPath}'. " +
                    "They are alternative face sources — pass exactly one.", nameof(hull));

            if (host == null) throw new ArgumentNullException(nameof(host));
            string full = Path.Combine(RigCatalog.RepoRoot, scriptPath);
            if (!File.Exists(full))
                throw new FileNotFoundException(
                    $"Rig source missing at {full}. The rigs are committed under docs/art/rigs/ — " +
                    "if this fired, the branch predates that import.", full);

            // READ ONLY. Nothing below ever writes this path. See the class doc.
            string source = File.ReadAllText(full);
            string g = globalName;

            // A rig that binds a library global when its IIFE runs needs that library in first, for
            // both passes. See RigPropExtraction.PrerequisiteRigKeys.
            if (prop != null) InstallAddOns(host, prop.PrerequisiteRigKeys);

            // ---- pass 1: run the rig UNMODIFIED and see what it already gives us -------------
            // The derelict supplies new faces and ramps in the parent trawler's frame.
            // Its own render() is a fixed beach view. Probe azimuth on the parent compass.
            if (g == "RptWreck")
                host.Execute(File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, "docs/art/rigs/sternTrawlerIsoRig.js")));
            host.Execute(source);
            if (g == "RptWreck")
                host.Execute(@"(function(t) {
                    for (var k of ['W','H','PX','pivot','defaultElev','KEY','render']) RptWreck[k] = t[k];
                    // The shipped facet table has sixteen rows. Drop unused parent
                    // materials, merge identical paint and reuse the nearest ramps
                    // for one glass, five dark and four plywood faces.
                    var alias = { hull:'wPaint', glas:'wPaint', dark:'wHole', wPly:'wood' };
                    var faces = RptWreck.faceList(), used = {};
                    faces.forEach(function(f) {
                        f.mat = alias[f.mat] || f.mat;
                        used[f.mat] = RptWreck.MATS[f.mat];
                    });
                    RptWreck.MATS = used;
                    RptWreck.faceList = function() { return faces; };
                })(SternTrawlerIso.byId('stern_trawler'));");
            if (!host.EvaluateBool($"typeof {g} === 'object' && {g} !== null"))
                throw new InvalidOperationException(
                    $"Rig '{scriptPath}' ran but did not install globalThis.{g}. Either the global " +
                    "name is wrong or the rig changed shape.");

            if (prop == null)
            {
                string scope = hull != null ? hull.ScopeOr(g) : g;
                string walkPath = HullWalkRigExtractor.FindWalk(scriptPath, host, scope);
                if (walkPath != null) return HullWalkRigExtractor.Extract(host, scriptPath, g, scope, walkPath);
            }

            // A fitting needs the shading half of the usual five but NOT `F` — its geometry comes
            // from a builder, and demanding a static face array of a rig that has none would shim in
            // a symbol nothing reads. It needs that builder (and its pivot) instead.
            //
            // A GENERATOR hull is in exactly the same position and for exactly the same reason: it
            // has no `F` either, only a private builder keyed on a variant. Measured 2026-08-13 in
            // the repo's own V8 host — both pack generators export none of F/MATS/GAIN/BIAS/LN.
            bool variantHull = hull != null && hull.IsVariant;
            // A fitting that names its own material table needs no `MATS` shimmed — see
            // RigPropExtraction.MaterialsCall. False for every hull and every boat fitting.
            bool ownMaterials = prop != null && !string.IsNullOrEmpty(prop.MaterialsCall);
            var required = new List<string>();
            foreach (string sym in RigMeshSymbols.Required)
                if (((prop == null && !variantHull) || sym != "F") && !(ownMaterials && sym == "MATS"))
                    required.Add(sym);
            if (prop != null) required.AddRange(prop.ExtraSymbols);
            if (variantHull) required.AddRange(hull.ExtraSymbols);

            var missing = new List<string>();
            foreach (string sym in required)
                if (!HasSymbol(host, g, sym)) missing.Add(sym);

            bool bayerExported = HasSymbol(host, g, RigMeshSymbols.OptionalBayer);

            // ---- pass 2: the shim, only for what is actually missing -------------------------
            if (missing.Count > 0)
            {
                // The INNER literals first, where a rig keeps geometry out of the exported literal's
                // reach entirely, then the exported literal itself. Order matters only in that both
                // must be present in the one string pass 2 executes — executing them separately would
                // re-run the IIFE twice and the second run would win.
                string widened = ApplyInnerWidenings(source, scriptPath);
                widened = WidenExportedLiteral(widened, g, missing, scriptPath, hull?.ViewOptions);
                host.Execute(widened);

                var stillMissing = new List<string>();
                foreach (string sym in missing)
                    if (!HasSymbol(host, g, sym)) stillMissing.Add(sym);

                if (stillMissing.Count > 0)
                    throw new InvalidOperationException(
                        $"In-memory widening of '{scriptPath}' did not take: {g}." +
                        $"{{{string.Join(",", stillMissing)}}} is still missing after inserting it " +
                        $"into the exported literal. The rig's shape has changed and this shim must " +
                        "be re-aimed — or, far better, retired by exporting " +
                        $"{string.Join(", ", required)} from {scriptPath} directly. " +
                        "⚠️ Do NOT fix this by editing docs/art/rigs/**; that is the art director's source.");

                var widened_ = missing.Where(s => !RigMeshSymbols.IsReconstructed(scriptPath, s)).ToList();
                var rebuilt = missing.Where(s => RigMeshSymbols.IsReconstructed(scriptPath, s)).ToList();

                Debug.LogWarning(
                    $"[rig-mesh] {scriptPath}: shimmed {string.Join(", ", missing)} via an IN-MEMORY " +
                    "widening because the rig does not export them (ADR 0022 open question #4). The " +
                    "file on disk was not touched. Ask the art director to add " +
                    $"`{string.Join(", ", widened_)},` to the exported literal and this warning — and the " +
                    "shim — disappear on their own." +
                    (rebuilt.Count == 0
                        ? ""
                        : $"\n⚠️ {string.Join(", ", rebuilt)} was RECONSTRUCTED, not widened: this rig " +
                          "has no such symbol at all, so the shim rebuilt it from the rig's own values " +
                          "(RigMeshSymbols.Reconstructions). That is a transcription of what the rig's " +
                          "_paint does — it is adjudicated in pixels by the acceptance fixture, never " +
                          "trusted on its face."));
            }

            // Kits that add to the rig's own tables go in last, onto the rig as it now stands (pass 2
            // replaced it). See RigPropExtraction.AddOnRigKeys.
            if (prop != null) InstallAddOns(host, prop.AddOnRigKeys);

            // A fitting may ship its OWN cell — the skiff outboard's 272×216 against a 244×216 hull,
            // because the engine swings outboard of the transom. Reading the hull's cell for it would
            // crop the cowl on hard-over headings, so the cell source is part of the extraction.
            //
            // A HULL may ship its own too, and for a different reason: a registry rig
            // (sportFisherIsoRig2.js) publishes no cell on its global at all, because a 16.2 m boat
            // and a 27.4 m boat share nothing but their paint. Reading the global's would read
            // `undefined`, which does not fail — it poses the bake at NaN. See
            // RigHullExtraction.HullScope. Null scope = the global, which is the path every hull
            // baked before 2026-08-16 takes, unchanged.
            string hullScope = hull != null ? hull.ScopeOr(g) : g;
            string cell = prop != null && !string.IsNullOrEmpty(prop.CellPath)
                ? $"{g}.{prop.CellPath}"
                : hullScope;

            var data = new RigMeshData
            {
                RigKey = g,
                GlobalName = g,
                W = (int)host.EvaluateNumber($"{cell}.W"),
                H = (int)host.EvaluateNumber($"{cell}.H"),
                PivotX = host.EvaluateNumber($"{cell}.pivot.x"),
                PivotY = host.EvaluateNumber($"{cell}.pivot.y"),
                PxPerMetre = (int)host.EvaluateNumber($"{g}.PX"),
                // The elevation follows the CELL, not the global: a rig that gives each hull its own
                // camera gives each hull its own bake elevation with it. A fitting keeps the global's,
                // because it is drawn through its hull's camera by construction.
                DefaultElev = host.EvaluateNumber($"{(prop != null ? g : hullScope)}.defaultElev"),
                Gain = host.EvaluateNumber($"{g}.GAIN"),
                Bias = host.EvaluateNumber($"{g}.BIAS"),
                LightN = new Vector3d(host.EvaluateNumber($"{g}.LN[0]"),
                                      host.EvaluateNumber($"{g}.LN[1]"),
                                      host.EvaluateNumber($"{g}.LN[2]")),
                Keyline = ParseHex(host.EvaluateString($"{g}.KEY")),
                BayerWasExported = bayerExported,
                // The two facts about the rig's RASTERISER that its data cannot carry. A hull keeps
                // the defaults; a fitting declares them (see RigPropExtraction).
                BackfaceRescueNeedsOptIn = prop == null || prop.BackfaceRescueNeedsOptIn,
                DepthEdgeDarkening = prop == null || prop.DepthEdgeDarkening,
                ShimmedSymbols = missing,
                ReconstructedSymbols =
                    missing.Where(s => RigMeshSymbols.IsReconstructed(scriptPath, s)).ToList(),
            };

            ReadBayer(host, g, bayerExported, data);
            ReadMaterials(host, g, data, prop?.MaterialsCall);
            // BEFORE the faces, and it has to be: the packer resolves each face's `lv` string against
            // this table inside JavaScript, so the vocabulary must exist by the time the blob is
            // built. A rig without geometry() leaves it empty and every face comes back Untagged.
            //
            // ⚠️ THE HULL SCOPE, not the global — same reason the CELL is read from it, and the same
            // failure shape. A REGISTRY rig publishes geometry() per hull, because a 16.2 m boat and
            // a 27.4 m boat have different decks at different heights; SportFisherIso2 itself has no
            // geometry() at all. Reading the global's found nothing, HasSymbol returned false, and
            // the vocabulary came back EMPTY — which is not an error on this path, it is exactly what
            // a pre-cutaway rig looks like. So the sport fishers would have baked untagged and
            // uncuttable while every count still looked right. Every non-registry rig has
            // hullScope == g, so nothing else moves. (Generators keep reading geometry() with no
            // argument: their vocabulary is the family's, not the variant's.)
            ReadLevels(host, hullScope, data);

            // Three arms, and the LAST is the one every hull baked before 2026-08-13 takes — passing
            // neither extraction leaves this method on the identical code path it has always had.
            string faceSource =
                prop != null ? $"{g}.{prop.FaceBuilderCall}"
                : variantHull ? $"{g}.{hull.FaceExpression}"
                : $"{g}.F";
            data.SourceFaceExpression = prop != null || variantHull ? faceSource : "";
            ReadFaces(host, g, faceSource, data);

            if (prop != null && !string.IsNullOrEmpty(prop.PoseProbeFaceBuilderCall))
                MarkFacesFixedInPose(host, g, prop, data, faceSource);

            if (prop != null && prop.DropReverseDuplicateFaces)
            {
                int dropped = DropReverseDuplicateFaces(data);
                if (dropped > 0)
                    Debug.Log($"[rig-mesh] {faceSource}: dropped {dropped} exact-reverse duplicate " +
                              $"face(s) of {dropped * 2} in double-sided pairs. See " +
                              $"{nameof(RigPropExtraction)}.{nameof(RigPropExtraction.DropReverseDuplicateFaces)} " +
                              "— keeping both makes the visible normal depend on how the depth test " +
                              "breaks an exact tie, which the CPU oracle and the GPU resolve opposite ways.");
            }

            if (data.Faces.Count == 0)
                throw new InvalidOperationException(
                    prop != null
                        ? $"{faceSource} returned no faces. The builder ran but produced nothing — " +
                          "check the canonical pose's arguments against the rig's own signature " +
                          "(a mistyped option name silently yields a default-posed empty list)."
                    : variantHull
                        ? $"{faceSource} returned no faces. The generator ran but produced nothing " +
                          "for this variant — check the descriptor's keys and values against the " +
                          "rig's own axis tables. ⚠️ A rig that resolves an UNKNOWN id to its " +
                          "default (both pack generators do) will not fail here; it will hand back " +
                          "the default hull instead, which is why the per-variant distinctness test " +
                          "hashes geometry rather than trusting this check."
                        : $"{g}.F is present but empty. The rig builds its face list once at load " +
                          "(`(function build(){…})`); an empty list means build() did not run.");

            return data;
        }

        /// <summary>
        /// <b>The cabin door's LEAF on its own, at one pose</b>: the rig's own <c>doorFaces</c>, called
        /// on the hull's scope with the hull's view options and <c>doorOpen</c> set, and read through
        /// the same packer as the hull. Null when the rig publishes no <c>doorFaces</c> there (no
        /// door, or a kit copy that keeps the builder private).
        ///
        /// <para><b>Why this exists.</b> The 2026-09-17 playtest: "i dont see the doors open". Every
        /// door rig's <c>render()</c> composes <c>F.concat(doorFaces(opts))</c>, and the bake took that
        /// composition at <c>doorOpen 0</c> straight into <c>HullMeshDef.Mesh</c> (the
        /// <see cref="RigMeshSymbols.Reconstructions"/> shims), so a press flipped
        /// <c>BoatCabinDoor.IsOpen</c> and the picture could not move. The baker reads the leaf at both
        /// end poses, checks the shut one against the tail of the hull's face list, and lifts it out
        /// into <c>HullMeshDef.DoorLeafClosed</c> / <c>DoorLeafOpen</c>
        /// (<see cref="RigMeshAssetBaker.FindDoorLeaf"/>).</para>
        ///
        /// <para><b>Only the two END poses.</b> The rig's in-between poses (its 8-frame cue) are not
        /// baked: nothing at runtime animates the door.</para>
        ///
        /// <para>The returned data shares <paramref name="hull"/>'s materials, light, cell and level
        /// vocabulary (<see cref="RigMeshData.WithFaces"/>), so a leaf face's material index and level
        /// code mean what they mean in the hull.</para>
        /// </summary>
        /// <param name="extraction">The hull's extraction, or null for a static-F hull. Its
        /// <see cref="RigHullExtraction.ViewOptions"/> go into the call: a generator resolves the
        /// variant from the same bag <c>render()</c> takes, and an empty bag poses the DEFAULT hull's
        /// leaf.</param>
        /// <param name="doorOpen">0 = shut, 1 = fully open. The rig clamps it.</param>
        public static RigMeshData ExtractDoorLeaf(IRigScriptHost host, string globalName,
                                                  RigHullExtraction extraction, RigMeshData hull,
                                                  double doorOpen)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (hull == null) throw new ArgumentNullException(nameof(hull));

            string scope = extraction != null ? extraction.ScopeOr(globalName) : globalName;
            if (!host.EvaluateBool($"typeof {scope}.doorFaces === 'function'")) return null;

            if (hull.Walk != null)
                return HullWalkRigExtractor.Door(host, scope, hull, doorOpen);

            string view = extraction != null && !string.IsNullOrEmpty(extraction.ViewOptions)
                ? extraction.ViewOptions
                : "{}";
            string pose = doorOpen.ToString("R", CultureInfo.InvariantCulture);
            string faceSource =
                $"(function(){{var o=Object.assign({{}},{view});o.doorOpen={pose};return {scope}.doorFaces(o);}})()";

            RigMeshData leaf = hull.WithFaces(new List<RigFace>());
            leaf.SourceFaceExpression = faceSource;
            ReadFaces(host, globalName, faceSource, leaf);
            return leaf;
        }

        // ⚠️ ONE interpolated string, deliberately. Splitting it across a `$"…" + "…"` concat is how
        // the brace escaping goes wrong: `}}` only collapses to `}` inside an INTERPOLATED string,
        // so a plain second fragment emits a stray brace and V8 answers "SyntaxError: Unexpected
        // token '}'" with no hint that C# built the script wrong. Cost a full test cycle.
        static bool HasSymbol(IRigScriptHost host, string g, string symbol) =>
            host.EvaluateBool(
                $"(function(){{var v={g}.{symbol};return v!==undefined&&v!==null&&" +
                $"!(Array.isArray(v)&&v.length===0);}})()");

        /// <summary>
        /// ⚠️⚠️ THE ONE UGLY THING, AND IT IS DELIBERATELY SMALL AND LOUD. ⚠️⚠️
        ///
        /// Inserts <c>F:F, MATS:MATS, …</c> — only the missing names, under their CANONICAL names,
        /// so the read path above is identical whether the rig exported them or we widened them —
        /// immediately after the opening brace of <c>root.&lt;Global&gt; = {</c>.
        ///
        /// Single site, anchored on a regex that must match EXACTLY ONCE, operating on a string in
        /// memory. It never returns a path and nothing here opens a file for writing.
        /// </summary>
        /// <remarks>Public only so the tests can hit it without an engine — it is not an entry
        /// point, and the day the rigs export their symbols it should be deleted outright.</remarks>
        public static string WidenExportedLiteral(
            string source, string globalName, IReadOnlyList<string> missingSymbols, string scriptPathForMessages,
            string viewOptions = null)
        {
            if (missingSymbols == null || missingSymbols.Count == 0) return source;

            var anchor = new Regex(@"root\." + Regex.Escape(globalName) + @"\s*=\s*\{",
                                   RegexOptions.CultureInvariant);
            var matches = anchor.Matches(source);
            if (matches.Count != 1)
                throw new InvalidOperationException(
                    $"Expected exactly one `root.{globalName} = {{` in {scriptPathForMessages}, found " +
                    $"{matches.Count}. The shim widens a SINGLE exported object literal; it will not " +
                    "guess which of several to aim at. Export " +
                    $"{string.Join(", ", RigMeshSymbols.Required)} from the rig instead.");

            // `sym:sym` for a plain widening; `sym:<expression>` for a rig that predates the
            // convention and has to have the symbol RECONSTRUCTED from its own values. The
            // expression is evaluated inside the rig's own closure, which is why it may name the
            // rig's private consts (the dory's RAMP/IRON) — see RigMeshSymbols.Reconstructions.
            // `viewOptions` is the hull's own bag, for a reconstruction that is a function of it
            // (RigMeshSymbols.ViewOptionsToken); null leaves every such one at the rig's default.
            var insert = new StringBuilder();
            foreach (string sym in missingSymbols)
                insert.Append(' ').Append(sym).Append(':')
                      .Append(RigMeshSymbols.ExpressionFor(scriptPathForMessages, sym, viewOptions)).Append(',');

            var m = matches[0];
            return source.Insert(m.Index + m.Length, insert.ToString());
        }

        /// <summary>
        /// Applies this rig's <see cref="RigMeshSymbols.InnerWidenings"/> — the extra object literals
        /// whose contents the exported literal cannot reach. A no-op for every rig but the sport
        /// fisher, so the string every other bake executes is byte-identical to what it always was.
        /// </summary>
        /// <remarks>Public for the same reason <see cref="WidenExportedLiteral"/> is: the tests hit
        /// it without an engine. Not an entry point.</remarks>
        public static string ApplyInnerWidenings(string source, string scriptPath)
        {
            foreach (var w in RigMeshSymbols.InnerWideningsFor(scriptPath))
            {
                var anchor = new Regex(w.AnchorPattern, RegexOptions.CultureInvariant);
                var matches = anchor.Matches(source);
                if (matches.Count != 1)
                    throw new InvalidOperationException(
                        $"Inner widening for {scriptPath} matched its anchor {matches.Count} times, " +
                        "expected exactly 1.\n" +
                        $"  anchor : {w.AnchorPattern}\n" +
                        $"  buys   : {w.Why}\n" +
                        "⚠️ This one fails QUIETLY if it is ever loosened: a mis-aimed insert still " +
                        "leaves a rig that runs and draws, it simply has no faces to extract, and " +
                        "the error surfaces later as an empty face list from an unrelated-looking " +
                        "expression. Re-aim the anchor against the rig's current text — or, far " +
                        "better, retire this entry by asking the art director to export the " +
                        "symbols it exposes. ⚠️ Do NOT fix this by editing docs/art/rigs/**.");

                var m = matches[0];
                source = source.Insert(m.Index + m.Length, w.Insert);
                Debug.LogWarning(
                    $"[rig-mesh] {scriptPath}: widened an INNER literal in memory ({w.Insert.Trim()}) " +
                    $"because {w.Why} The file on disk was not touched. This retires the day the rig " +
                    "returns those names from that literal itself.");
            }
            return source;
        }

        static void ReadBayer(IRigScriptHost host, string g, bool exported, RigMeshData data)
        {
            if (!exported)
            {
                for (int x = 0; x < 4; x++)
                    for (int y = 0; y < 4; y++)
                        data.Bayer[x, y] = (RigMeshSymbols.CanonicalBayer[x, y] + 0.5) / 16.0;
                return;
            }

            string blob = host.EvaluateString(
                $"(function(){{var o=[];for(var x=0;x<4;x++)for(var y=0;y<4;y++)" +
                $"o.push({g}.BAYER[x][y]);return o.join(',');}})()");
            string[] parts = blob.Split(',');
            if (parts.Length != 16)
                throw new InvalidOperationException(
                    $"{g}.BAYER is exported but is not 4×4 ({parts.Length} values).");
            for (int i = 0; i < 16; i++)
                data.Bayer[i / 4, i % 4] = double.Parse(parts[i], CultureInfo.InvariantCulture);
        }

        public static void ReadMaterials(IRigScriptHost host, string g, RigMeshData data,
                                  string materialsCall = null)
        {
            // name|off|#rrggbb,#rrggbb,…|dith ; … — key order is the JS object's own enumeration order,
            // which is also the order the face packer resolves names against, below.
            //
            // A fitting may name its own table (RigPropExtraction.MaterialsCall). Everything else —
            // every hull, every boat fitting — reads `{g}.MATS` through this identical expression.
            string mats = string.IsNullOrEmpty(materialsCall) ? $"{g}.MATS" : $"{g}.{materialsCall}";
            string blob = host.EvaluateString(
                $"(function(){{var M={mats},o=[];for(var k in M)" +
                "o.push(k+'|'+(M[k].off||0)+'|'+M[k].ramp.join(',')+'|'+" +
                "(M[k].dith==null?1:M[k].dith));return o.join(';');})()");

            foreach (string part in blob.Split(';'))
            {
                string[] f = part.Split('|');
                if (f.Length != 4)
                    throw new InvalidOperationException(
                        $"{mats} entry '{part}' is not name|off|ramp|dith. MATS must be " +
                        "{name:{ramp:[…],off:n}}.");
                string[] hex = f[2].Split(',');
                data.Materials.Add(new RigMaterial
                {
                    Name = f[0],
                    Off = int.Parse(f[1], CultureInfo.InvariantCulture),
                    DitherWeight = double.Parse(f[3], CultureInfo.InvariantCulture),
                    RampHex = hex,
                    Ramp = Array.ConvertAll(hex, ParseHex),
                });
            }

            if (data.Materials.Count == 0)
                throw new InvalidOperationException($"{mats} is empty.");
        }

        /// <summary>
        /// For every face, the index of the face that is its EXACT REVERSE, or -1 when it has none.
        ///
        /// <para>Exact vertex equality is the right test and not a fragile one: the pair comes from
        /// the SAME array in the rig (<c>[q[3],q[2],q[1],q[0]]</c>), so the doubles are bit-identical,
        /// and anything merely close is a different face that must survive.</para>
        ///
        /// <para><b>Why this is worth naming rather than leaving inside the dedupe.</b> A reverse pair
        /// is EXACTLY coplanar with an identical <c>db</c> and OPPOSITE normals, which makes it the
        /// one place in a rig where the picture is not a function of the geometry — see
        /// <see cref="RigAmbiguousPixels"/>, which needs to identify the pairs without removing them.
        /// Structural identification beats a depth tolerance: once the mesh is float32 the quad is no
        /// longer exactly planar, and the two triangulations' interpolated depths drift apart by up to
        /// ~2e-8, which no honest fixed tolerance sits cleanly above.</para>
        /// </summary>
        public static int[] FindReverseDuplicatePartners(RigMeshData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            var partner = new int[data.Faces.Count];
            for (int i = 0; i < partner.Length; i++) partner[i] = -1;

            for (int i = 0; i < data.Faces.Count; i++)
            {
                if (partner[i] >= 0) continue;
                for (int j = i + 1; j < data.Faces.Count; j++)
                {
                    if (partner[j] >= 0) continue;
                    if (!IsExactReverse(data.Faces[i], data.Faces[j])) continue;
                    partner[i] = j;
                    partner[j] = i;
                    break;
                }
            }
            return partner;
        }

        static bool IsExactReverse(RigFace f, RigFace k)
        {
            if (k.V.Length != f.V.Length || k.Mat != f.Mat) return false;
            for (int i = 0; i < f.V.Length; i++)
            {
                Vector3d a = f.V[i], b = k.V[f.V.Length - 1 - i];
                if (a.X != b.X || a.Y != b.Y || a.Z != b.Z) return false;
            }
            return true;
        }

        /// <summary>
        /// Builds the fitting's face list a SECOND time at a different pose and flags every face whose
        /// vertices did not move — see <see cref="RigPropExtraction.PoseProbeFaceBuilderCall"/>.
        ///
        /// <para>Exact equality is the right test: a fixed face comes out of the rig's identity
        /// placement both times, so its doubles are bit-identical, while a face that moved by any
        /// amount at all moved by far more than a last-bit difference.</para>
        /// </summary>
        static void MarkFacesFixedInPose(IRigScriptHost host, string g, RigPropExtraction prop,
                                         RigMeshData data, string faceSource)
        {
            var probe = new RigMeshData { Materials = data.Materials };
            ReadFaces(host, g, $"{g}.{prop.PoseProbeFaceBuilderCall}", probe);

            if (probe.Faces.Count != data.Faces.Count)
                throw new InvalidOperationException(
                    $"{faceSource} yields {data.Faces.Count} faces but the pose probe " +
                    $"{prop.PoseProbeFaceBuilderCall} yields {probe.Faces.Count}. The probe must differ " +
                    "from the canonical pose ONLY in the articulation — a different variant or part " +
                    "changes which faces exist, and then 'this face did not move' is meaningless.");

            int fixedCount = 0, lastFixed = -1, firstMoving = int.MaxValue;
            for (int i = 0; i < data.Faces.Count; i++)
            {
                RigFace a = data.Faces[i], b = probe.Faces[i];
                bool same = a.V.Length == b.V.Length;
                for (int k = 0; same && k < a.V.Length; k++)
                    same = a.V[k].X == b.V[k].X && a.V[k].Y == b.V[k].Y && a.V[k].Z == b.V[k].Z;

                data.Faces[i].FixedInPose = same;
                if (same) { fixedCount++; lastFixed = i; }
                else firstMoving = Math.Min(firstMoving, i);
            }

            if (fixedCount == 0 || fixedCount == data.Faces.Count) return;

            // ⚠️ The two halves are drawn as two meshes, so they are rasterised in the order
            // (fixed, then moving) rather than in the rig's interleaved order. That is only
            // equivalent when the rig itself emits every fixed face first — which both outboard rigs
            // do, and which is asserted rather than assumed, because an interleaved rig would need
            // the depth ties to fall the same way and they would not.
            if (lastFixed > firstMoving)
                throw new InvalidOperationException(
                    $"{faceSource}: the pose-fixed faces are INTERLEAVED with the moving ones (last " +
                    $"fixed at {lastFixed}, first moving at {firstMoving}). Splitting the fitting into " +
                    "a fixed mesh and a swivelling one reorders them, which is safe only while every " +
                    "fixed face precedes every moving one. This rig needs a different split.");

            Debug.Log($"[rig-mesh] {faceSource}: {fixedCount} of {data.Faces.Count} faces do NOT move " +
                      $"with the pose (measured against {prop.PoseProbeFaceBuilderCall}) — the fitting " +
                      "is bolted-down geometry plus geometry that articulates, and they are baked as " +
                      "two meshes.");
        }

        /// <summary>Remove the later member of every reverse-duplicate pair.</summary>
        static int DropReverseDuplicateFaces(RigMeshData data)
        {
            int[] partner = FindReverseDuplicatePartners(data);
            var kept = new List<RigFace>(data.Faces.Count);
            int dropped = 0;

            for (int i = 0; i < data.Faces.Count; i++)
            {
                if (partner[i] >= 0 && partner[i] < i) { dropped++; continue; }
                kept.Add(data.Faces[i]);
            }

            data.Faces.Clear();
            data.Faces.AddRange(kept);
            return dropped;
        }

        /// <summary>
        /// Read the rig's <c>geometry()</c> — its level vocabulary and its per-level sole/ceiling
        /// records — if it publishes one. A rig without <c>geometry()</c> leaves
        /// <see cref="RigMeshData.LevelIds"/> empty and is on exactly the code path it has always
        /// had.
        ///
        /// <para><b>Delimited strings, not JSON.</b> The rig side has no serialiser this host can
        /// rely on and the C# side has no JSON dependency in this assembly; the ids are snake_case
        /// identifiers and the kinds are three literal words, so a tab/newline split is total. Numbers
        /// cross as <c>String(n)</c>, which is JavaScript's shortest ROUND-TRIP form — the double that
        /// comes back is the double the rig computed, not a 3-decimal print of it.</para>
        ///
        /// <para><b>The guards are structural, and they refuse rather than repair.</b> A vocabulary
        /// with no <c>hull</c>, two levels sharing one int, or a level record naming an id the table
        /// does not hold are all upstream mistakes that would otherwise ship as a room that half
        /// opens. Batch 2 of the kit is "the same mechanism, no new semantics", so these hold for it
        /// too — and if they ever do not, the bake stops with the reason in the message.</para>
        /// </summary>
        static void ReadLevels(IRigScriptHost host, string g, RigMeshData data)
        {
            if (!HasSymbol(host, g, "geometry")) return;

            string idsRaw = host.EvaluateString(
                $"(function(){{var G={g}.geometry();var ids=(G&&G.ids)?G.ids:{{}};var a=[];" +
                "for(var k in ids){if(Object.prototype.hasOwnProperty.call(ids,k))" +
                "a.push(k+'\\t'+ids[k]);}return a.join('\\n');})()");

            var ids = new Dictionary<string, int>(StringComparer.Ordinal);
            var byTag = new Dictionary<int, string>();
            foreach (string line in SplitLines(idsRaw))
            {
                string[] parts = line.Split('\t');
                if (parts.Length != 2 ||
                    !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int tag))
                    throw new InvalidOperationException(
                        $"{g}.geometry().ids has an entry this reader cannot parse: '{line}'. The table " +
                        "is name → int and nothing else.");
                if (byTag.TryGetValue(tag, out string already))
                    throw new InvalidOperationException(
                        $"{g}.geometry().ids gives BOTH '{already}' and '{parts[0]}' the id {tag}. " +
                        "TexCoord1.x carries this int and one compare in the fragment shader decides " +
                        "the cut, so two levels sharing an id are one level as far as the gate is " +
                        "concerned — the second room would open the first one's walls.");
                ids[parts[0]] = tag;
                byTag[tag] = parts[0];
            }

            if (ids.Count == 0) return;

            if (!ids.ContainsKey(RigLevelTags.HullLevelId))
                throw new InvalidOperationException(
                    $"{g}.geometry().ids names no '{RigLevelTags.HullLevelId}' level. The exterior " +
                    "silhouette is the one class a cut may never take — the room shows INSIDE the " +
                    "hull's own outline — so a vocabulary without it cannot express a cutaway.");

            // The sixth field is the LID, and its three states are distinct on purpose (the ruling's
            // per-level veto rests on it, and it is the kit's own "an absent field and an open sky
            // must never look the same" law applied a second time):
            //   "?"  the rig has no `lid` property at all  -> REFUSED, below
            //   "-"  the rig published `lid: null`         -> VETO: this level takes nothing
            //   id   the rig published a level id          -> the one hop this level's cut takes
            string lidProp = RigLevelTags.LidProperty;
            string levelsRaw = host.EvaluateString(
                $"(function(){{var G={g}.geometry();var L=(G&&G.levels)?G.levels:[];var b=[];" +
                "for(var i=0;i<L.length;i++){var l=L[i];var c=l.ceiling||{};" +
                $"var lid=('{lidProp}' in c)?(c.{lidProp}==null?'-':String(c.{lidProp})):'?';" +
                "b.push([l.id,(l.deck==null?'':l.deck),String(l.soleZ)," +
                "(l.ceilingZ==null?'':String(l.ceilingZ)),(c.kind==null?'':c.kind),lid].join('\\t'));}" +
                "return b.join('\\n');})()");

            var levels = new List<RigLevelRecord>();
            foreach (string line in SplitLines(levelsRaw))
            {
                string[] p = line.Split('\t');
                if (p.Length != 6)
                    throw new InvalidOperationException(
                        $"{g}.geometry().levels has a record this reader cannot parse: '{line}'.");
                if (!ids.TryGetValue(p[0], out int tag))
                    throw new InvalidOperationException(
                        $"{g}.geometry().levels publishes a level '{p[0]}' that geometry().ids does " +
                        "not name. The ids table is the bake table — a level outside it has no int " +
                        "to be tagged with and no way to be shown.");

                bool enclosed = !string.IsNullOrEmpty(p[3]);
                string lid;
                string lidSource;
                if (p[5] == "-")
                {
                    // The rig opted this level out: it takes nothing with it. The ordinary answer,
                    // and the right one for every level that folds its own lid into its own tag.
                    lid = "";
                    lidSource = RigLevelRecord.LidFromVeto;
                }
                else if (p[5] == "?")
                {
                    // THE DAY A RIG NEEDS A LID THE RIG ITSELF MUST SAY SO. This repo stood in for
                    // `ceiling.lid` once, in a table keyed by rig file, because the cutaway rigs
                    // predated the field. They publish it now and the table is retired -- so an
                    // absent lid has no second answer to fall back on, and the only defensible
                    // reading of silence is that nobody decided. Defaulting to "takes nothing"
                    // would ship a room that engages the gate and removes the ceiling over it:
                    // the occupant goes below and looks at a whole boat. Refuse instead.
                    throw new InvalidOperationException(
                        $"{g}.geometry().levels['{p[0]}'].ceiling publishes no '{lidProp}'. A level " +
                        $"names the level its ceiling is the underside of, or it publishes " +
                        $"'{lidProp}: null' to say it takes nothing -- absent and null must never " +
                        "look the same, which is the same law this kit applies to an open sky. " +
                        "There is no stand-in table any more; add the field to the rig.");
                }
                else
                {
                    lid = p[5];
                    lidSource = RigLevelRecord.LidFromRig;
                }

                levels.Add(new RigLevelRecord
                {
                    Id = p[0],
                    DeckId = p[1],
                    Tag = tag,
                    LidLevelId = lid,
                    LidSource = lidSource,
                    SoleZ = ParseJsNumber(p[2], $"{g}.geometry().levels['{p[0]}'].soleZ"),
                    Enclosed = enclosed,
                    CeilingZ = enclosed
                        ? ParseJsNumber(p[3], $"{g}.geometry().levels['{p[0]}'].ceilingZ")
                        : 0.0,
                    CeilingKind = p[4],
                });
            }

            ResolveLids(g, ids, levels);
            data.LevelIds = ids;
            data.Levels = levels;
        }

        /// <summary>
        /// Turn each level's declared lid ID into its TAG, and refuse every shape of lid that would
        /// cut something a cut may not cut — the coordinator's ruling of 2026-08-27 made structural.
        ///
        /// <para><b>ONE HOP, enforced in three places rather than trusted once.</b> Here (a lid that
        /// itself has a lid is refused at the bake); in the DATA (one lid field per level, so a chain
        /// cannot be written down); and in the SHADER (one lid uniform, so a chain cannot be expressed
        /// at all). Depth here is cheap and a runaway cut is not.</para>
        /// </summary>
        static void ResolveLids(string g, IReadOnlyDictionary<string, int> ids,
                                List<RigLevelRecord> levels)
        {
            var byId = new Dictionary<string, RigLevelRecord>(StringComparer.Ordinal);
            foreach (RigLevelRecord l in levels) byId[l.Id] = l;

            foreach (RigLevelRecord l in levels)
            {
                if (string.IsNullOrEmpty(l.LidLevelId)) { l.LidTag = 0; continue; }

                if (string.Equals(l.LidLevelId, l.Id, StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        $"{g}: level '{l.Id}' names ITSELF as its lid. A level always takes its own " +
                        "faces; saying so twice is a declaration that has gone wrong somewhere.");

                if (string.Equals(l.LidLevelId, RigLevelTags.HullLevelId, StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        $"{g}: level '{l.Id}' names '{RigLevelTags.HullLevelId}' as its lid. The " +
                        "exterior silhouette is the one class a cut may never take — the room shows " +
                        "INSIDE the hull's own outline, which is the whole of what cutaway means. " +
                        "Taking it would eat the boat.");

                if (string.Equals(l.LidLevelId, RigLevelTags.RiggingLevelId, StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        $"{g}: level '{l.Id}' names '{RigLevelTags.RiggingLevelId}' as its lid. " +
                        "Rigging is a DEDICATED class precisely so a cut can never take a spar with " +
                        "the space it happens to stand over.");

                if (!ids.TryGetValue(l.LidLevelId, out int lidTag))
                    throw new InvalidOperationException(
                        $"{g}: level '{l.Id}' names lid '{l.LidLevelId}', which geometry().ids does " +
                        "not name. A lid outside the vocabulary has no tag, so the cut would silently " +
                        "take nothing extra — which looks exactly like the feature working.");

                // A lid need not be a WALKABLE level — the lobster's foredeck and both ships'
                // main_deck are open decks and all three are lids — but if it is one it must be a
                // LEAF: a lid with a lid of its own is the two-hop cut the ruling excludes.
                if (byId.TryGetValue(l.LidLevelId, out RigLevelRecord lidRecord)
                    && !string.IsNullOrEmpty(lidRecord.LidLevelId))
                    throw new InvalidOperationException(
                        $"{g}: level '{l.Id}' takes lid '{l.LidLevelId}', which itself takes " +
                        $"'{lidRecord.LidLevelId}'. ONE HOP ONLY — a chain would peel a ship open one " +
                        "deck at a time from wherever the occupant happened to be standing.");

                l.LidTag = lidTag;
            }
        }

        static IEnumerable<string> SplitLines(string raw) =>
            string.IsNullOrEmpty(raw)
                ? Array.Empty<string>()
                : raw.Split('\n').Where(s => !string.IsNullOrEmpty(s));

        static double ParseJsNumber(string s, string what) =>
            double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v)
                ? v
                : throw new InvalidOperationException($"{what} came across as '{s}', which is not a number.");

        /// <param name="faceSource">JS evaluating to the face list — <c>&lt;Global&gt;.F</c> for a
        /// hull, a builder call at a canonical pose for a fitting.</param>
        static void ReadFaces(IRigScriptHost host, string g, string faceSource, RigMeshData data)
        {
            // The face list comes across as ONE packed binary blob through the bulk ReadBytes path.
            // Per-property marshalling of ~1,400 faces × 4 verts would erase the engine advantage
            // ADR 0021 was decided on (see IRigScriptHost.EvaluateBytes).
            //
            // Layout, little-endian:
            //   [i32 faceCount]  then per face
            //   [i32 nv][i32 matId][i32 levelCode][f64 b][f64 db][nv × 3 × f64]
            //
            // f64, not f32: extraction must be lossless. Quantisation to float belongs to the Mesh.
            //
            // levelCode rides the SAME blob rather than a second pass because the tag is a property
            // of the face and the two must not be able to fall out of order — a level list zipped
            // back on by index is one filtered face away from tagging the wrong room, and it would
            // look plausible doing it. −1 = this rig publishes no vocabulary; −2 = it does and this
            // face carries no `lv`; −3 = it does and the `lv` is not in the table. The last two are
            // refused below, never defaulted.
            var matOrder = new StringBuilder();
            foreach (var m in data.Materials)
                matOrder.Append(JsStringLiteral(m.Name)).Append(',');

            var lvTable = new StringBuilder();
            foreach (var kv in data.LevelIds)
                lvTable.Append(JsStringLiteral(kv.Key)).Append(':')
                       .Append(kv.Value.ToString(CultureInfo.InvariantCulture)).Append(',');
            string hasLv = data.CarriesLevelTags ? "1" : "0";

            string packer =
                $"globalThis.__hhRigMeshPack=(function(){{var F={faceSource};" +
                $"var order=[{matOrder.ToString().TrimEnd(',')}];" +
                $"var lvix={{{lvTable.ToString().TrimEnd(',')}}};var hasLv={hasLv};" +
                "var ix={};order.forEach(function(n,i){ix[n]=i;});" +
                "var n=0;for(var i=0;i<F.length;i++)n+=F[i].v.length*3;" +
                "var buf=new ArrayBuffer(4+F.length*(12+16)+n*8);var dv=new DataView(buf);var p=0;" +
                "dv.setInt32(p,F.length,true);p+=4;" +
                "for(var i=0;i<F.length;i++){var f=F[i];" +
                "var mi=ix[f.mat];if(mi==null)mi=ix['hull'];if(mi==null)mi=0;" +
                "var li=-1;if(hasLv){li=(f.lv==null)?-2:" +
                "(Object.prototype.hasOwnProperty.call(lvix,f.lv)?lvix[f.lv]:-3);}" +
                "dv.setInt32(p,f.v.length,true);p+=4;" +
                "dv.setInt32(p,mi,true);p+=4;" +
                "dv.setInt32(p,li,true);p+=4;" +
                "dv.setFloat64(p,f.b||0,true);p+=8;dv.setFloat64(p,f.db||0,true);p+=8;" +
                "for(var k=0;k<f.v.length;k++){var v=f.v[k];" +
                "dv.setFloat64(p,v[0],true);p+=8;dv.setFloat64(p,v[1],true);p+=8;" +
                "dv.setFloat64(p,v[2],true);p+=8;}}" +
                "return new Uint8ClampedArray(buf);})();";
            host.Execute(packer);
            byte[] blob = host.EvaluateBytes("globalThis.__hhRigMeshPack");

            var levelNames = new Dictionary<int, string>();
            foreach (var kv in data.LevelIds) levelNames[kv.Value] = kv.Key;

            int off = 0;
            int faceCount = BitConverter.ToInt32(blob, off); off += 4;
            for (int i = 0; i < faceCount; i++)
            {
                int nv = BitConverter.ToInt32(blob, off); off += 4;
                int mat = BitConverter.ToInt32(blob, off); off += 4;
                int lvl = BitConverter.ToInt32(blob, off); off += 4;
                double b = BitConverter.ToDouble(blob, off); off += 8;
                double db = BitConverter.ToDouble(blob, off); off += 8;
                if (lvl < 0 && data.CarriesLevelTags)
                    throw new InvalidOperationException(
                        $"{faceSource}: this rig publishes geometry().ids, so every face it hands over " +
                        "must DECLARE its level — and these do not: " +
                        UntaggedFaceReport(host, faceSource, data) +
                        "\n\nNot defaulted on purpose. The only defensible default is 'hull', which " +
                        "means NEVER CULL — so a missed stamp would ship as a room that quietly stops " +
                        "opening, in one wall, on one heading. The cursor stamps every emission path " +
                        "in the rig (face / boxF / tubeF / direct push); a face that escaped it came " +
                        "in through a path the cursor does not ride, or through a widening that built " +
                        "faces outside it.");
                if (nv < 3)
                    throw new InvalidOperationException(
                        $"{faceSource}[{i}] has {nv} vertices. A face the rig can fan-triangulate has at least 3.");
                var vs = new Vector3d[nv];
                for (int k = 0; k < nv; k++)
                {
                    vs[k] = new Vector3d(BitConverter.ToDouble(blob, off),
                                         BitConverter.ToDouble(blob, off + 8),
                                         BitConverter.ToDouble(blob, off + 16));
                    off += 24;
                }
                data.Faces.Add(new RigFace
                {
                    V = vs, Mat = mat, B = b, Db = db,
                    Level = lvl,
                    LevelName = levelNames.TryGetValue(lvl, out string ln) ? ln : null,
                });
            }

            if (off != blob.Length)
                throw new InvalidOperationException(
                    $"Face blob for {g} was {blob.Length} bytes but {off} were consumed. The packer " +
                    "and the reader disagree about layout.");
        }

        /// <summary>
        /// Name the faces whose <c>lv</c> is missing or unknown, for the refusal message above. A
        /// SECOND pass over the face list, run only on the failure path: an integer code is what the
        /// blob can carry cheaply, and "face 412 is untagged" sends the reader hunting through a
        /// thousand-line rig, where "face 412: lv 'wheelhouse' is not in the table" names the typo.
        /// </summary>
        static string UntaggedFaceReport(IRigScriptHost host, string faceSource, RigMeshData data)
        {
            var lvTable = new StringBuilder();
            foreach (var kv in data.LevelIds)
                lvTable.Append(JsStringLiteral(kv.Key)).Append(':')
                       .Append(kv.Value.ToString(CultureInfo.InvariantCulture)).Append(',');

            string report = host.EvaluateString(
                $"(function(){{var F={faceSource};var lvix={{{lvTable.ToString().TrimEnd(',')}}};" +
                "var bad=[],n=0;for(var i=0;i<F.length;i++){var f=F[i];" +
                "if(f.lv==null){n++;if(bad.length<8)bad.push(i+': no lv at all');}" +
                "else if(!Object.prototype.hasOwnProperty.call(lvix,f.lv)){n++;" +
                "if(bad.length<8)bad.push(i+\": lv '\"+f.lv+\"' is not in geometry().ids\");}}" +
                "return n+' of '+F.length+' — '+bad.join('; ');})()");

            return report + "\n  the vocabulary this rig published: " +
                   string.Join(", ", data.LevelIds.OrderBy(kv => kv.Value)
                                                  .Select(kv => $"{kv.Key} {kv.Value}"));
        }

        static string JsStringLiteral(string s) =>
            "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        static Color32 ParseHex(string hex)
        {
            hex = hex.Trim().TrimStart('#');
            if (hex.Length < 6)
                throw new FormatException($"'{hex}' is not a #rrggbb colour.");
            return new Color32(
                Convert.ToByte(hex.Substring(0, 2), 16),
                Convert.ToByte(hex.Substring(2, 2), 16),
                Convert.ToByte(hex.Substring(4, 2), 16), 255);
        }
    }
}
