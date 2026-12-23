using System;
using System.IO;
using System.IO.Compression;
using UnityEngine.Serialization;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Which tone rule shades a <see cref="CharacterSkinDef"/>.</b> Absence is data: a def that
    /// never set <see cref="CharacterSkinDef.ToneRule"/> — every asset baked before the field existed —
    /// reads <see cref="Rig7"/> and is drawn exactly as before.
    /// </summary>
    public enum ToneRule
    {
        /// <summary>Rig 7's pipeline: at most <see cref="CharacterSkinDef.RampSlots"/> materials, the
        /// facet shader's one global gain and bias, the Bayer step.</summary>
        Rig7 = 0,

        /// <summary>The v9.1 character kit's rule (its <c>data/shading.v9.json</c>, rules 3, 5, 6, 7
        /// and 11): up to <see cref="CharacterSkinDef.V9RampSlots"/> materials, each with its own gain,
        /// bias and four-tone window, plus a form term. Drawn by the facet shader's <c>HH_FIGURE</c>
        /// variant.</summary>
        V9 = 1,
    }

    /// <summary>
    /// <b>A rig-extracted character as ONE SKINNED MESH — a bind mesh, a skeleton, and bone clips
    /// (ADR 0044 §3.6, owner ruling 2026-09-09 option (d)).</b> Everything
    /// <see cref="CharacterMeshDef"/> carries about how a character is SHADED, carried verbatim,
    /// plus the three things a flipbook does not have: a bind pose, a bone hierarchy, and one clip
    /// of bone transforms per <c>ANIMS</c> row.
    ///
    /// <para><b>Why this exists next to <see cref="CharacterMeshDef"/> rather than replacing it.</b>
    /// The flipbook is the FALLBACK until a presenter proves parity state for state (ADR 0041's
    /// rule, restated in ADR 0044 §2). Two defs, two paths, one vocabulary: both spell a clip's
    /// identity with the same <c>StateKey</c>, both carry the same <c>Materials</c> table in the
    /// same rig-MATS order, and both record the same measured
    /// <see cref="AzimuthCounterClockwise"/>. Nothing here reads the other; a presenter picks.</para>
    ///
    /// <para><b>The measurement that made one mesh possible.</b> <c>characterIsoRig6.js</c> re-lathes
    /// its geometry per pose, which is why ADR 0044 shipped a flipbook: there is no static face
    /// list to widen into. What the rigidity pass found is that the RESULT is nonetheless a rigid
    /// skin — welded per vertex, never per face, 2,992 corners fold to 920 reference positions and
    /// every one of them tracks a bone to well under a 0.5 mm floor on a ~1.75 m figure. The art
    /// director shipped that as <c>characterIsoRig7.js</c> rev 7.1, and this repo re-ran it rather
    /// than citing it: 10 builds × 56 golden rows × 462 frames, worst vertex error 4.02e-13 m
    /// against the rig's own 1e-4 m tolerance, 0 failing rows.</para>
    ///
    /// <para><b>The budget, which is the whole argument.</b> For the player preset, measured on the
    /// rigs as they sit in this repo: 711 faces → 2,992 vertices, 1,570 triangles, 45 bones,
    /// 35 clips of 308 frames. <b>232 KB of bind mesh + 379 KB of clips = 611 KB</b>, against the
    /// flipbook's <b>44.1 MB</b> for the same player recipe — <b>74× smaller</b>, and ~6 MB for a
    /// ten-preset cast instead of ~318 MB.</para>
    ///
    /// <para>⚠️ <b><see cref="MaxBoneInfluences"/> is TWO, and that is a measurement, not a
    /// default.</b> Most of the skin is rigid — 2,920 of the fisher's 2,992 corners ride one bone
    /// — but 72 corners on the BLENDED rings (the apron and skirt hems lerping to the torso, the
    /// short-sleeve hem lerping to the shoulder tip) carry two weights, and collapsing each onto
    /// its heavier bone costs <b>4.52e-2 m on the fisher: 452× tolerance, every one of the 56
    /// golden rows failing</b> (2.53e-1 m on nan). A renderer that quietly resolves
    /// <c>SkinQuality.Auto</c> down to one bone reproduces that catastrophe exactly, silently, and
    /// only in the hems. A presenter MUST set the blend-weight quality explicitly to at least two
    /// bones; <see cref="IsUsable"/> refuses a def that claims fewer.</para>
    ///
    /// <para>⚠️ <b>The bind mesh is the UNION of two topologies.</b> The rig draws 711 faces for the
    /// 308 on-deck poses and 705 for <c>swim</c>, <c>tread</c>, <c>sleep</c> and <c>drive</c>: the
    /// six-face <c>overD</c> inseam panel is not built for those. One mesh cannot have two face
    /// counts, so the bind mesh carries all 711 and rig 7 parks both inseam bones at the pelvis
    /// centre — inside the pelvis lathe — on exactly those four clips, where the panel collapses
    /// behind the z-buffer instead of being culled. <see cref="SkinClip.ParkedParts"/> records
    /// which parts a clip parks so QA can see it; it is information, not a runtime switch, and a
    /// presenter must not grow one.</para>
    ///
    /// <para>⚠️ <b>The face.</b> Rig 7's face is a raster STAMP, painted after the polygons on
    /// materials marked <see cref="Material.FixedIndex"/> ≥ 0 that no face of this mesh references,
    /// so a rig 7 def has no face — the same debt <see cref="CharacterMeshDef"/> carries. Rig 9's face
    /// is polygons: thirteen groups (<see cref="FaceGroups"/>, the rig's GROUP_ORDER) in three slots,
    /// and a v9 def binds ALL of them. Each bind-mesh face carries its group, its cull role and its
    /// head flag in UV1; the facet shader draws the one group per slot the frame names
    /// (<see cref="SkinClip.Face"/>, then the blink and the gaze) and collapses the rest, so a face
    /// change is a uniform, never a mesh edit or a second draw call. A def with no
    /// <see cref="FaceGroups"/> draws the face it was baked with and culls nothing.</para>
    ///
    /// <para>⚠️ <b>Vertices are in RIG SPACE, verbatim: +x right (curb), +y forward (nose), +z up,
    /// origin at the cell pivot on the ground.</b> No axis swap is applied anywhere in this repo's
    /// mesh path (<c>RigMeshExtractor.Vector3d.ToVector3</c> is the identity and the facet renderer
    /// parents its mesh child at local identity), so the OBJECT TRANSFORM carries heading and the
    /// mesh keeps the rig's own frame. The rig 7 header documents a "Unity map: pos (x, z, y),
    /// quaternion (−x, −z, −y, w)" for a y-up importer — <b>this repo does not apply it</b>, and
    /// applying it here would put the skinned figure in a different space from every pose mesh
    /// <see cref="CharacterMeshDef"/> already bakes and silently break the swap this def exists
    /// to enable.</para>
    ///
    /// <para><b>Why it lives in Core.</b> Art draws it, the player/NPC controllers drive it, and
    /// neither may reference the other (CLAUDE.md rule 4) — the same reasoning as
    /// <see cref="CharacterMeshDef"/> and <c>HullMeshDef</c>. It contains no URP type.</para>
    /// </summary>
    public class CharacterSkinDef : ScriptableObject, ISerializationCallbackReceiver
    {
        void ISerializationCallbackReceiver.OnBeforeSerialize() { }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            // Expand once on load. Readers copy SkinClip structs and must never inflate per pose.
            if (Clips == null) return;
            for (int i = 0; i < Clips.Length; i++) Clips[i].ExpandKeys(BoneCount);
        }

        /// <summary>The facet resolve pass's <c>_RampMeta</c> is a <c>float4[16]</c>. Same cap, same
        /// reason, same number as <see cref="CharacterMeshDef.RampSlots"/> — deliberately not an
        /// alias, so a widening of one path is a deliberate decision about the other.</summary>
        public const int RampSlots = 16;

        /// <summary>The <see cref="ToneRule.V9"/> cap: the facet shader's <c>HH_FIGURE</c> tables
        /// (<c>_RampMetaFigure</c>, <c>_RampToneFigure</c>) are <c>float4[32]</c>, behind their own keyword
        /// so the fleet's <c>float4[16]</c> never widens. The v9.1 kit's cast paints 32 materials. A test
        /// holds the shader's literal to this number.</summary>
        public const int V9RampSlots = 32;

        /// <summary>The most materials a def of this tone rule may carry: <see cref="RampSlots"/> for rig
        /// 7, <see cref="V9RampSlots"/> for v9, and 0 for a value this build does not know, so
        /// <see cref="IsUsable"/> refuses it rather than guessing a table width.</summary>
        public static int MaxMaterials(ToneRule rule)
        {
            if (rule == ToneRule.Rig7) return RampSlots;
            if (rule == ToneRule.V9) return V9RampSlots;
            return 0;
        }

        /// <summary>The rig's measured maximum influences per vertex, across all ten builds. See the
        /// class remarks: this is the number a renderer's blend-weight quality must MEET, and
        /// dropping to one costs 452× the rig's own tolerance in the hems.</summary>
        public const int MaxBoneInfluences = 2;

        /// <summary>A bone index that owns nothing / has no parent.</summary>
        public const int NoBone = -1;

        /// <summary>The face slots a v9 def draws one group each of, per frame: the rig's FACE_SLOTS
        /// order. A face track is <c>FrameCount × FaceSlots</c> group ids.</summary>
        public const int FaceSlots = 3;

        /// <summary>The eyes slot: where the blink and the gaze land.</summary>
        public const int EyesSlot = 0;

        /// <summary>The brows slot.</summary>
        public const int BrowsSlot = 1;

        /// <summary>The mouth slot.</summary>
        public const int MouthSlot = 2;

        /// <summary>The rig's FACE_SLOTS keys, in slot order — the prefix of every group name
        /// (<c>eyes.open</c>). A guard holds this to the rig.</summary>
        public static readonly string[] FaceSlotNames = { "eyes", "brows", "mouth" };

        /// <summary>A group id that names no face group: a body face in UV1, an empty slot in a
        /// track.</summary>
        public const int NoFaceGroup = 0;

        /// <summary>
        /// Which cull threshold a bind-mesh face answers to — UV1.y, as a number. The rig culls a face
        /// when its <c>toward</c> is at or below <c>max(1e-4, minT)</c>; a body face has no minT, a
        /// face mark takes its role's (<c>ROLE.near/far/side.minT</c>) and the mouth its own literal.
        /// </summary>
        public enum FaceRole
        {
            Body = 0,
            Near = 1,
            Far = 2,
            Side = 3,
            Mouth = 4,
        }

        // -----------------------------------------------------------------------------------
        // Shading — the same shape CharacterMeshDef carries, for the same measured reasons.
        // -----------------------------------------------------------------------------------

        /// <summary>
        /// One rig material as the facet path uses it: a palette ramp, its constant index offset,
        /// and — unlike a hull — its OWN shade gain and bias.
        ///
        /// <para>Per-material gain/bias are not decoration: 27 of the fisher's 36 materials declare
        /// their own off a <c>SPAN</c> table, and flattening them to one global gain measured
        /// 35.5–53.6% differing inked pixels against a hull-path reference band of 2.5–4.8%.</para>
        /// </summary>
        [Serializable]
        public struct Material
        {
            [Tooltip("The rig's MATS key, for the bake log and for reading a def by eye.")]
            public string Name;

            [Tooltip("The palette ramp, dark to light, exactly as the rig's MATS entry holds it.")]
            public Color32[] Colors;

            [Tooltip("The material's constant ramp-index offset ('off'; dark aliases are negative).")]
            public int Offset;

            [Tooltip("The rig's per-material shade gain (MATS[k].gain). 1 where the rig declares " +
                     "none. Multiplies the GLOBAL Gain: fidx = sh*Gain*this + Bias + faceBias.")]
            public float Gain;

            [Tooltip("The rig's per-material shade bias (MATS[k].bias). NaN where the rig declares " +
                     "none, in which case the def's global Bias applies.")]
            public float Bias;

            [Tooltip("True when this material ordered-dithers between ramp steps (MATS[k].dith). " +
                     "FALSE on every material the shipped pass-6 cast uses.")]
            public bool OrderedDither;

            [Tooltip("≥ 0 when the rig pins this material to a constant ramp index — the head rig's " +
                     "STAMP materials. No polygon references them; recorded so a presenter that " +
                     "re-adds the face has the rig's own numbers. −1 = shaded normally.")]
            public int FixedIndex;

            [Tooltip("V9 only: the lowest tone this material may take BEFORE its Offset (kit rule 6's " +
                     "lo). A v9 FIXED material (ink, brow, lid) is a one-colour ramp with ToneLo = " +
                     "ToneHi = 0 and Offset 0 — never FixedIndex, which means no polygon draws it. " +
                     "Rig 7 ignores it.")]
            public int ToneLo;

            [Tooltip("V9 only: the highest tone this material may take BEFORE its Offset (kit rule 6's " +
                     "hi). 0 on a fixed, one-colour material. Rig 7 ignores it.")]
            public int ToneHi;

            /// <summary>The material's effective shade bias — its own, or the def's global one.</summary>
            public float BiasOr(float globalBias) => float.IsNaN(Bias) ? globalBias : Bias;

            /// <summary>True when no polygon can reference this material (a face-stamp material).</summary>
            public bool IsStampOnly => FixedIndex >= 0;
        }

        /// <summary>
        /// How the rig resolves the fractional part of a shade index into a ramp step. The
        /// character rig hard-steps at 0.55 and ordered-dithers nothing; forcing the facet pass's
        /// Bayer dither onto it measured 19.7–30.2% differing inked pixels.
        /// </summary>
        public enum ShadeStep
        {
            /// <summary>Hard threshold at <see cref="HardStepThreshold"/> — what the character rig does.</summary>
            HardThreshold = 0,
            /// <summary>4×4 ordered dither against <see cref="Bayer16"/> — what the hull rigs do.</summary>
            OrderedDither = 1,
        }

        // -----------------------------------------------------------------------------------
        // The skeleton
        // -----------------------------------------------------------------------------------

        /// <summary>
        /// One bone of the rig's skeleton, in the rig's own declaration order. That order IS the
        /// index space: <see cref="Parent"/> is an index into this array, the mesh's
        /// <c>boneWeights</c> index it, and <see cref="Bindposes"/> is parallel to it.
        ///
        /// <para><b>Twelve of the 45 own no vertex</b> — <c>root</c>, both wrists, six <c>tool_*</c>
        /// and three <c>carry_*</c>. They are MOUNTS: places for a presenter to read a held prop's
        /// transform off, not deformers. They are kept in the table (and in every clip) precisely
        /// because reading them is the point; <see cref="OwnsVertex"/> says which is which so a
        /// guard can tell a deformer that stopped deforming from a mount that never did.</para>
        ///
        /// <para>Every <c>limb(A,B)</c> in the rig is a bone at A plus a TIP child at B, because the
        /// drawn lengths are not constant and the tip lerps between frames. A tip is a pure
        /// translation along its parent's local axis, so its world rotation equals its parent's —
        /// which is why a tube quad spanning a bone and its tip stays rigid under linear blend
        /// skinning and its flat normal survives.</para>
        /// </summary>
        [Serializable]
        public struct Bone
        {
            [Tooltip("The rig's own bone id ('pelvis', 'upper_L', 'tool_rod_tip', …).")]
            public string Id;

            [Tooltip("Index into Bones of this bone's parent, or −1 at the root.")]
            public int Parent;

            [Tooltip("Rest position, in METRES, LOCAL to the parent bone. The bind pose is the rig's " +
                     "own pose('idle', 0, build).")]
            public Vector3 RestPosition;

            [Tooltip("Rest rotation, LOCAL to the parent. A unit quaternion, because the rig says so: " +
                     "the tube frames pass through vertical on every walk cycle, where any Euler " +
                     "order has a pole.")]
            public Quaternion RestRotation;

            [Tooltip("True when at least one vertex of the bind mesh is weighted to this bone. " +
                     "33 of the fisher's 45; the other 12 are MOUNTS to be read, not deformers.")]
            public bool OwnsVertex;
        }

        /// <summary>One bone's transform on one clip frame, LOCAL to its parent — the same frame
        /// the rest pose is expressed in, so a player writes it straight onto the transform.</summary>
        [Serializable]
        public struct BoneKey
        {
            public Vector3 Position;
            public Quaternion Rotation;
        }

        /// <summary>
        /// One frame of a clip's TOOL track, verbatim from the rig's <c>tracks[k].tool</c>: whether a
        /// tool is in hand, which kind, and how the rig aims and bends it.
        ///
        /// <para>⚠️ <b>Data, not drawing.</b> Nothing draws a v9 tool (the rig's README §12: the tools
        /// are the game's props), and nothing reads this track yet. It is carried so the prop lane has
        /// the rig's own numbers rather than a re-derivation.</para>
        /// </summary>
        [Serializable]
        public struct ToolKey
        {
            [Tooltip("True when the rig holds a tool on this frame.")]
            public bool Held;

            [Tooltip("The rig's tool kind: 'rod', 'shovel', 'knife' or 'rest'.")]
            public string Kind;

            [Tooltip("The rig's tool pitch, degrees.")]
            public float Pitch;

            [Tooltip("The rig's tool yaw, degrees.")]
            public float Yaw;

            [Tooltip("The rig's rod bend (0 = straight).")]
            public float Bend;

            [Tooltip("The rig's tool length, metres.")]
            public float Length;

            [Tooltip("True when the rig marks this frame's tool advisory: a pose hint, not a grip.")]
            public bool Advisory;
        }

        /// <summary>One step of the rig's <c>BLINK.steps</c>: the eyes group it shows and for how
        /// long.</summary>
        [Serializable]
        public struct BlinkStep
        {
            [Tooltip("The eyes group this step shows, 1-based into FaceGroups.")]
            public int Group;

            [Tooltip("How long this step shows, seconds (the rig's ms / 1000).")]
            public float Seconds;
        }

        /// <summary>
        /// One <c>ANIMS</c> row as bone animation: <see cref="FrameCount"/> frames × the def's bone
        /// count of local transforms.
        ///
        /// <para><b><see cref="Keys"/> is FLAT and frame-major</b> — <c>Keys[frame * boneCount +
        /// bone]</c>, which <see cref="KeyOf"/> spells so nobody has to. Flat because Unity does not
        /// serialize a jagged array, and frame-major because a player walks one frame's bones
        /// together.</para>
        ///
        /// <para>⚠️ <b>Rig 7 bakes the rock and the head look INTO the pose; rig 9 bakes
        /// neither.</b> Rig 6's <c>pose()</c> reads its counter-lean and the head's look direction as
        /// arguments and bakes them into the skeleton it returns, so on a rig 7 def they arrive as bone
        /// keys like everything else, and a presenter must not re-apply them. Rig 9's clips are
        /// unrocked and look straight ahead: the deck rock is the hull's live transform, the
        /// counter-lean is the rig's separate rock table (which this def does not carry), and the look
        /// is added at run time — <see cref="CharacterFigureLook"/>, post-multiplied onto the neck and
        /// head locals of the frame shown.</para>
        ///
        /// <para>⚠️ <b>These are DISCRETE SAMPLES, not keyframes on a curve — STEP them, never
        /// blend them.</b> The rig's <c>solveAt(anim, u)</c> is a closed-form pose function
        /// evaluated at <c>u = k/den</c>; consecutive samples are under no obligation to be near
        /// each other in quaternion space, and measured over all 35 clips <b>adjacent frames step up
        /// to 178.3° on a single bone</b> (20 of 315 adjacent bone-steps in <c>walk</c> alone exceed
        /// 90°). A slerp across a 178° step passes through an arbitrary orientation on the wrong side
        /// of the sphere — a pose the rig never authored. So a presenter samples and holds at
        /// <see cref="SkinClip.FramesPerSecond"/>: no interpolation between frames, no cross-fade
        /// between clips, no <c>Animator</c> humanoid retarget that assumes a continuous curve.
        /// Smoothing has to come from the rig authoring more frames. (The flipbook has always
        /// stepped; this is the same character, not a downgrade.)</para>
        /// </summary>
        [Serializable]
        public struct SkinClip
        {
            [Tooltip("LF hash of an optional calibrated pose contract; empty on ordinary rig clips.")]
            public string PoseContractSha256;
            public Vector3[] SeatPins;
            public Vector3[] HandLeftPins;
            public Vector3[] HandRightPins;
            public Vector3[] FootLeftPins;
            public Vector3[] FootRightPins;

            [Tooltip("The rig ANIMS key this clip carries ('idle', 'walk', 'haul', …).")]
            public string Anim;

            [Tooltip("The STATE key, in the sheet baker's own spelling ('walk', 'cast_long', " +
                     "'walk_buckets'). Same vocabulary as CharacterMeshDef.PoseClip.State, so a " +
                     "skin clip, a flipbook clip and a baked sheet all name the same thing.")]
            public string State;

            [Tooltip("Playback rate, from the rig's own ANIMS.ms (fps = 1000/ms).")]
            public float FramesPerSecond;

            [Tooltip("True when the rig marks this clip 'settle' — it spans its frames INCLUSIVELY " +
                     "(u = f/(frames−1)) rather than cyclically. A player that loops a settle clip " +
                     "plays a different pose on the last frame than the bake did.")]
            public bool Settle;

            [Tooltip("The rig's own loop flag for this clip.")]
            public bool Loop;

            [Tooltip("Frames in this clip.")]
            public int FrameCount;

            [Tooltip("FrameCount × BoneCount local bone transforms, frame-major. Use KeyOf().")]
            [FormerlySerializedAs("Keys"), SerializeField] BoneKey[] _plainKeys;
            [SerializeField, HideInInspector] byte[] _deflatedKeys;
            [NonSerialized] BoneKey[] _expandedKeys;

            public BoneKey[] Keys
            {
                get => _expandedKeys ?? _plainKeys;
                set { _plainKeys = value; _expandedKeys = null; _deflatedKeys = null; }
            }

            // The keyed add-on repeats long tracks on every cast member. Store the same
            // seven little-endian floats per transform, without quantising the poses.
#if UNITY_EDITOR
            public void PackKeys()
            {
                using var buffer = new MemoryStream();
                using (var stream = new DeflateStream(buffer, System.IO.Compression.CompressionLevel.Optimal, true))
                using (var writer = new BinaryWriter(stream))
                {
                    foreach (var key in Keys)
                    {
                        var p = key.Position;
                        var q = key.Rotation;
                        writer.Write(p.x); writer.Write(p.y); writer.Write(p.z);
                        writer.Write(q.x); writer.Write(q.y); writer.Write(q.z); writer.Write(q.w);
                    }
                }
                _deflatedKeys = buffer.ToArray();
                _expandedKeys = Keys;
                _plainKeys = null;
            }
#endif

            internal void ExpandKeys(int bones)
            {
                _expandedKeys = null;
                if (_deflatedKeys == null || _deflatedKeys.Length == 0) return;
                using var buffer = new MemoryStream(_deflatedKeys, false);
                using var stream = new DeflateStream(buffer, CompressionMode.Decompress);
                using var reader = new BinaryReader(stream);
                var keys = new BoneKey[checked(FrameCount * bones)];
                for (int i = 0; i < keys.Length; i++)
                {
                    keys[i].Position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    keys[i].Rotation = new Quaternion(reader.ReadSingle(), reader.ReadSingle(),
                                                       reader.ReadSingle(), reader.ReadSingle());
                }
                if (stream.ReadByte() != -1) throw new InvalidDataException($"Extra keys in {StateKey}");
                _expandedKeys = keys;
            }

            [Tooltip("Named parts the rig PARKS for this clip — their bones sit inside the body so " +
                     "the geometry collapses. 'inseam' on swim/tread/sleep/drive, which is the " +
                     "705-vs-711-face topology difference the union bind mesh absorbs. " +
                     "INFORMATION for QA, not a runtime visibility switch.")]
            public string[] ParkedParts;

            [Tooltip("The rig's mount context for this clip ('free', 'astride', 'cab', …).")]
            public string Mount;

            [Tooltip("The carry stance the rig resolved this clip against, or empty.")]
            public string Carry;

            [Tooltip("The power axis the rig resolved this clip against ('short' / 'long').")]
            public string Power;

            [Tooltip("V9 only: the FACE track — FrameCount × FaceSlots group ids, frame-major " +
                     "(Face[frame * FaceSlots + slot]), each 1-based into the def's FaceGroups: the " +
                     "rig's tracks[k].face, verbatim. Empty on a def with no face mechanism.")]
            public byte[] Face;

            [Tooltip("V9 only: the TOOL track, one key per frame, verbatim from the rig's " +
                     "tracks[k].tool. Empty when the clip holds no tool on any frame. Data only: " +
                     "nothing draws a v9 tool.")]
            public ToolKey[] Tool;

            /// <summary>The key a caller looks this clip up by — <see cref="State"/> when the bake
            /// set one, else the bare anim. Deliberately identical to
            /// <see cref="CharacterMeshDef.PoseClip.StateKey"/>.</summary>
            public string StateKey => string.IsNullOrEmpty(State) ? Anim : State;

            /// <summary>One bone's local transform on one frame.</summary>
            public BoneKey KeyOf(int frame, int bone, int boneCount) =>
                Keys[frame * boneCount + bone];

            /// <summary>True when <see cref="Keys"/> is exactly the length the frame and bone counts
            /// demand — the one invariant a flat array cannot express in its type.</summary>
            public bool KeysWellFormed(int boneCount) =>
                Keys != null && boneCount > 0 && FrameCount > 0 &&
                Keys.Length == FrameCount * boneCount;

            /// <summary>True when this clip carries a face track.</summary>
            public bool HasFaceTrack => Face != null && Face.Length > 0;

            /// <summary>The group a slot shows on a frame, 1-based into the def's
            /// <see cref="FaceGroups"/>, or <see cref="NoFaceGroup"/> when this clip carries no
            /// well-formed face track or the arguments are out of range.</summary>
            public int FaceGroupOf(int frame, int slot) =>
                Face != null && Face.Length == FrameCount * FaceSlots &&
                frame >= 0 && frame < FrameCount && slot >= 0 && slot < FaceSlots
                    ? Face[frame * FaceSlots + slot]
                    : NoFaceGroup;
        }

        // -----------------------------------------------------------------------------------
        // Identity and provenance
        // -----------------------------------------------------------------------------------

        [Tooltip("Stable id (append-only), 'charskin.<preset>'.")]
        public string Id = "";

        [Header("Provenance (the stale-bake guard — TWO rigs, not one)")]
        [Tooltip("The skinned-export rig this was baked from, repo-relative (characterIsoRig7.js).")]
        public string SourceRigPath = "";

        [Tooltip("The export rig's own revision string (CharacterIso7.revision), e.g. '7.1'.")]
        public string SourceRigRevision = "";

        [Tooltip("SHA-256 of the export rig source, newline-normalised to LF. A bake whose hash no " +
                 "longer matches the working tree is STALE.")]
        public string SourceRigSha256 = "";

        [Tooltip("The BODY rig the export re-expresses, repo-relative (characterIsoRig6.js). " +
                 "⚠️ CharacterIso7 is Object.create(CharacterIso6): every vertex here is rig 6's " +
                 "geometry wearing rig 7's bones. A body bump that forgets the export costs nothing " +
                 "at load and everything at draw, so BOTH rigs are pinned — pinning only the export " +
                 "would let the thing it re-expresses move underneath it.")]
        public string BaseRigPath = "";

        [Tooltip("The body rig's revision (CharacterIso6.revision). The rig itself names it: " +
                 "CharacterIso7.base must equal this.")]
        public string BaseRigRevision = "";

        [Tooltip("SHA-256 of the body rig source, LF-normalised.")]
        public string BaseRigSha256 = "";

        [Tooltip("The BUILDS preset this skin is (fisher, ginny, skipper, …).")]
        public string Preset = "";

        [Header("Cell geometry (extracted from the rig)")]
        public int CellW = 64;
        public int CellH = 92;
        [Tooltip("The rig's own pivot, in cell pixels.")]
        public Vector2 PivotPx;
        public int PxPerMetre = 32;
        public float ElevationDeg = 40f;
        [Tooltip("How far the figure reaches past the cell, in px, as (left, top, right, bottom): the most " +
                 "any honest frame of any clip passes each edge by, at whichever facing carries it furthest " +
                 "(negative: room to spare). MEASURED by the bake (CharacterSkinPose.MeasureReach), never " +
                 "authored. The ashore overlay pads by it, so a figure that lies past the cell is not cut. " +
                 "Zero on a def baked before it: the overlay keeps the one pixel it always had.")]
        public Vector4 ReachPx;

        [Header("Shading (the rig's own pipeline, verbatim)")]
        [Tooltip("The rig's LN, already normalised by the rig itself.")]
        public Vector3 LightN;
        [Tooltip("The rig's global GAIN. Every material multiplies it by its own Material.Gain.")]
        public float Gain;
        [Tooltip("The rig's global BIAS, used only by materials that declare none of their own.")]
        public float Bias;
        [Tooltip("How the fractional shade index resolves. HardThreshold on the character rig.")]
        public ShadeStep StepMode = ShadeStep.HardThreshold;
        [Tooltip("The rig's hard step threshold (pass 6: 0.55).")]
        public float HardStepThreshold = 0.55f;
        [Tooltip("4×4 ordered-dither thresholds, row-major [x*4+y]: rig 10.3's DITHER.bayer4 under its " +
                 "own threshold rule, the canonical matrix's (v+0.5)/16 on rig 9 and rig 7. The V9 tone " +
                 "rule rounds and never reads it (DITHER.used is false).")]
        public float[] Bayer16 = Array.Empty<float>();
        [Tooltip("The rig's keyline colour.")]
        public Color32 Keyline;
        [Tooltip("The materials this bind mesh's faces reference, in the rig's own MATS order — the " +
                 "index a face's UV0.x carries.")]
        public Material[] Materials = Array.Empty<Material>();

        [Header("Tone rule (absence is data: a def that never set it is rig 7)")]
        [Tooltip("Which tone rule draws this def. Rig7, the default and what every def baked before " +
                 "this field reads as: at most RampSlots materials, one global Gain/Bias in the shader, " +
                 "the Bayer step. V9: up to V9RampSlots materials, each with its own effective gain " +
                 "(Gain × Material.Gain), bias (Material.BiasOr(Bias)) and ToneLo..ToneHi window, plus " +
                 "the Form term — the facet shader's HH_FIGURE variant.")]
        public ToneRule ToneRule = ToneRule.Rig7;
        [Tooltip("V9 only: how strongly a face turned toward the camera brightens (kit rule 5's form). " +
                 "Rig 7 ignores it.")]
        public float Form;
        [Tooltip("V9 only: the 'toward' at which the form term is zero (kit rule 5's formMid). Rig 7 " +
                 "ignores it.")]
        public float FormMid;
        [Tooltip("V9 only: the kit's key light in the SCREEN basis (right, up, toward the eye) — the " +
                 "basis LightN is in. It turns with the camera, not with the world. Rig 7 ignores it " +
                 "and reads LightN.")]
        public Vector3 KeyScreen;

        [Header("Figure ink (v9: the rig's own paint rules, baked from its SHADING)")]
        [Tooltip("V9 only: SHADING.edge — the depth step, in rig metres, past which the FARTHER pixel " +
                 "of a neighbouring pair drops one tone. 0 on a def baked before the field, which then " +
                 "takes the fleet's depth edge as before.")]
        public float Edge;
        [Tooltip("V9 only: SHADING.keylineMix — how far the keyline moves from Keyline toward the " +
                 "colour of the nearest pixel it outlines (the rig's mixHex(keyline, src, mix)).")]
        public float KeylineMix;
        [Tooltip("V9 only: true when the rig snaps the head to the pixel grid — paintSolved's " +
                 "snapHead, on unless a caller turns it off: every face whose first bone is the head " +
                 "moves, in screen space, by the offset that puts the head's mid point on a pixel " +
                 "centre (at most half a pixel each way).")]
        public bool HeadSnap;
        [Tooltip("V9 only: the head's mid point in the head bone's frame (the build's D.headMid), " +
                 "metres — the point the head snap rounds, and the eye the look aims from.")]
        public Vector3 HeadMid;
        [Tooltip("V9 only: whether the rig draws its keyline round the figure unless asked not to. True " +
                 "on rig 9 (its paint inks unless told keyline:false) and on every def baked before the " +
                 "field; false on rig 10, which inks only when asked (owner, 10-01: the game follows the " +
                 "rig and draws no character keyline). The figure keeps its silhouette edge either way.")]
        public bool KeylineDefault = true;

        [Header("The face (v9: every group bound, one per slot drawn)")]
        [Tooltip("V9 only: the rig's face groups in its GROUP_ORDER ('eyes.open' … 'mouth.smile'). A " +
                 "bind-mesh face's UV1.x is 1 + its index here; 0 is the body. EMPTY on every def with " +
                 "no face mechanism — rig 7, and v9 baked before it — which draws the face it was baked " +
                 "with and culls nothing.")]
        public string[] FaceGroups = Array.Empty<string>();
        [Tooltip("V9 only: the rig's rest face, one group id per slot (eyes, brows, mouth), 1-based " +
                 "into FaceGroups — what a clip with no face track shows.")]
        public int[] RestFace = Array.Empty<int>();
        [Tooltip("V9 only: the face cull by role — the 'toward' a face must BEAT to draw: x near, " +
                 "y far, z side (the rig's ROLE[..].minT), w the mouth (the rig's literal).")]
        public Vector4 FaceMinToward;
        [Tooltip("V9 only: the floor every face culls at, body faces included — rig 10.3's TOL.cull in " +
                 "its max(TOL.cull, minT), which its marks cull at too; rig 9's literal there.")]
        public float FaceCullFloor;
        [Tooltip("Rig 10 only: its face is drawn as point marks, and a mark draws only while its normal " +
                 "has at least this horizontal length — the floor of the rig's hh < floor, a literal in " +
                 "its paint. Each mark's own turn band (its az) rides the bind mesh's UV1.w. 0 on a def " +
                 "with no marks.")]
        public float FaceMarkAzFloor;
        [Tooltip("Rig 10 only: a mark whose centre lies within this of a pixel edge draws nothing — rig " +
                 "10.3's TOL.markEdge in its |cx − round(cx)| < TOL.markEdge. 0 on a def with no marks.")]
        public float FaceMarkEdge;

        [Header("Blink (v9: the rig's BLINK, played on the figure's own clock)")]
        [Tooltip("V9 only: the blink's steps, in order (the rig's BLINK.steps).")]
        public BlinkStep[] BlinkSteps = Array.Empty<BlinkStep>();
        [Tooltip("V9 only: the wait between blinks, drawn uniformly from x..y seconds (the rig's " +
                 "BLINK.interval_ms).")]
        public Vector2 BlinkIntervalSeconds;
        [Tooltip("V9 only: the chance a blink is followed by a second (the rig's BLINK.doubleChance).")]
        public float BlinkDoubleChance;
        [Tooltip("V9 only: the gap before that second blink, seconds (the rig's BLINK.doubleGap_ms).")]
        public float BlinkDoubleGapSeconds;
        [Tooltip("V9 only: the eyes groups a blink leaves alone (the rig's BLINK.skipIf.eyes): sleep " +
                 "keeps its closed eyes.")]
        public int[] BlinkSkipGroups = Array.Empty<int>();

        [Header("Look (v9: the rig's LOOK and lookAt)")]
        [Tooltip("V9 only: the neck bone the turn splits onto (LOOK.bones[0]), or −1: no look.")]
        public int LookNeckBone = NoBone;
        [Tooltip("V9 only: the head bone the turn splits onto (LOOK.bones[1]), or −1: no look.")]
        public int LookHeadBone = NoBone;
        [Tooltip("V9 only: the bone lookAt measures the target in (the rig's chest), or −1: no look.")]
        public int LookChestBone = NoBone;
        [Tooltip("V9 only: the share of the turn the neck takes (LOOK.split.neck).")]
        public float LookSplitNeck;
        [Tooltip("V9 only: the share of the turn the head takes (LOOK.split.head).")]
        public float LookSplitHead;
        [Tooltip("V9 only: the turn's yaw limits, degrees (LOOK.yaw). + turns the face toward the " +
                 "figure's right.")]
        public Vector2 LookYawLimits;
        [Tooltip("V9 only: the turn's pitch limits, degrees (LOOK.pitch). + tips the face down.")]
        public Vector2 LookPitchLimits;
        [Tooltip("V9 only: the share of the needed turn the head takes; the eyes lead with the rest " +
                 "(LOOK.headShare).")]
        public float LookHeadShare;
        [Tooltip("V9 only: how far, in degrees, the eyes must lead the head before they turn " +
                 "(LOOK.eyesBeyond_deg).")]
        public float LookEyesBeyondDeg;
        [Tooltip("V9 only: the gaze groups, 1-based into FaceGroups: x open, y left, z right. A gaze " +
                 "replaces the open eyes only; half, shut and wide stay as the clip has them.")]
        public Vector3Int LookEyes;

        [Header("Pose facts (MEASURED, never declared)")]
        [Tooltip("True when the mapping from heading to rig dir-units must NEGATE. Adjudicated in " +
                 "pixels at bake time against the rig's own East view, on the SILHOUETTE, with a " +
                 "≥4× sabotage margin. Declaring it would ship a mirrored character; this lane has " +
                 "been CCW-mislabelled twice.")]
        public bool AzimuthCounterClockwise;

        [Header("The skin")]
        [Tooltip("The BIND MESH: the rig's pose('idle', 0, build) geometry, one vertex per face " +
                 "corner (flat normals, per-face UV0 facet attributes), carrying boneWeights and " +
                 "bindposes. In RIG SPACE — the object transform carries heading.")]
        public Mesh BindMesh;

        [Tooltip("The skeleton, in the rig's own declaration order. Parent is an index into this " +
                 "array; the mesh's boneWeights index it too.")]
        public Bone[] Bones = Array.Empty<Bone>();

        [Tooltip("The MEASURED maximum influences any vertex of BindMesh carries. Must be ≥ 1 and " +
                 "≤ MaxBoneInfluences; a presenter sets its renderer's blend-weight quality to at " +
                 "LEAST this and never leaves it on Auto.")]
        public int MaxInfluences = MaxBoneInfluences;

        [Tooltip("One clip per rig ANIMS row.")]
        public SkinClip[] Clips = Array.Empty<SkinClip>();

        [Header("Adoption (ADR 0041: sheets retire per state, at parity)")]
        [Tooltip("The state keys this character is DRAWN AS A SKINNED MESH for. Every other state " +
                 "still plays its baked sheet or its flipbook. EMPTY means the skin is baked and " +
                 "inspectable but nothing draws from it yet — which is this PR's shipped state.")]
        public string[] MeshStates = Array.Empty<string>();

        [Header("Clip props (the hand props a clip draws, per frame)")]
        [Tooltip("One track per clip that puts a prop in view (rig 12's tavern clips: mugs, cloth, jug, glass, " +
                 "instruments, cards), baked from the rig's own per-frame pins for this build. Written by the " +
                 "tavern prop step (CharacterSkinAssetBaker.WriteRig12TavernPropTracks), not the skin bake. Empty = " +
                 "no clip of this skin draws a prop of its own.")]
        public ClipPropTrack[] ClipProps = Array.Empty<ClipPropTrack>();

        [Header("Small-boat seats (written by the bake from CharacterOutfits)")]
        [Tooltip("True when this figure is never sat at a tiller: a dressed figure whose coat or life vest the " +
                 "tiller arm passes through even after the seat's girth slide (TillerStationConfig." +
                 "GirthSlideMaxMeters). At a tiller hull's helm it stands at the standing helm instead.")]
        public bool KeptOffTheTiller;

        [Tooltip("True when this figure is never sat at the oars: a dressed figure whose resting arms the oars' " +
                 "seat cannot keep clear of its own clothes. Aboard a rowed hull it stands braced instead.")]
        public bool KeptOffTheOars;

        // -----------------------------------------------------------------------------------

        /// <summary>Bones in the skeleton — the stride of every clip's <see cref="SkinClip.Keys"/>.</summary>
        public int BoneCount => Bones?.Length ?? 0;

        /// <summary>Bones that actually deform geometry (33 of the fisher's 45).</summary>
        public int DeformingBoneCount
        {
            get
            {
                int n = 0;
                if (Bones != null)
                    foreach (Bone b in Bones)
                        if (b.OwnsVertex) n++;
                return n;
            }
        }

        /// <summary>True when this def carries the face mechanism: its bind mesh holds every face group
        /// and its clips carry face tracks.</summary>
        public bool HasFace => FaceGroups != null && FaceGroups.Length > 0;

        /// <summary>True when this def carries the rig's blink.</summary>
        public bool HasBlink => HasFace && BlinkSteps != null && BlinkSteps.Length > 0;

        /// <summary>True when this def carries the rig's look.</summary>
        public bool HasLook =>
            LookNeckBone >= 0 && LookHeadBone >= 0 && LookChestBone >= 0 &&
            Bones != null && LookNeckBone < Bones.Length && LookHeadBone < Bones.Length &&
            LookChestBone < Bones.Length;

        /// <summary>True when this def carries the rig's own ink: a <see cref="ToneRule.V9"/> def with
        /// its <see cref="Edge"/> baked. A v9 def baked before the field reads 0 there and is inked
        /// by the hull's rules, as it was.</summary>
        public bool HasInk => ToneRule == ToneRule.V9 && Edge > 0f;

        /// <summary>True when this def snaps its head to the pixel grid: <see cref="HeadSnap"/> baked
        /// on and a head bone to snap (<see cref="LookHeadBone"/>).</summary>
        public bool HasHeadSnap =>
            HeadSnap && Bones != null && LookHeadBone >= 0 && LookHeadBone < Bones.Length;

        /// <summary>The group id (1-based) of a face group by its rig name, or
        /// <see cref="NoFaceGroup"/>.</summary>
        public int FaceGroupId(string group)
        {
            if (FaceGroups == null || string.IsNullOrEmpty(group)) return NoFaceGroup;
            for (int i = 0; i < FaceGroups.Length; i++)
                if (string.Equals(FaceGroups[i], group, StringComparison.Ordinal)) return i + 1;
            return NoFaceGroup;
        }

        /// <summary>The slot a group id belongs to, read off its name's prefix, or −1. Configure-time
        /// only: it compares strings.</summary>
        public int FaceSlotOf(int groupId)
        {
            if (FaceGroups == null || groupId < 1 || groupId > FaceGroups.Length) return -1;
            string g = FaceGroups[groupId - 1];
            if (string.IsNullOrEmpty(g)) return -1;
            int dot = g.IndexOf('.');
            if (dot <= 0) return -1;
            for (int s = 0; s < FaceSlotNames.Length; s++)
                if (dot == FaceSlotNames[s].Length &&
                    string.CompareOrdinal(g, 0, FaceSlotNames[s], 0, dot) == 0) return s;
            return -1;
        }

        /// <summary>Total animation frames across every clip — the budget number, in one place.</summary>
        public int TotalFrames
        {
            get
            {
                int n = 0;
                if (Clips != null)
                    foreach (SkinClip c in Clips) n += c.FrameCount;
                return n;
            }
        }

        /// <summary>Index of a bone by its rig id, or <see cref="NoBone"/>. Linear over 45 entries;
        /// a presenter resolves its mounts once at install, not per frame.</summary>
        public int IndexOfBone(string boneId)
        {
            if (Bones == null || string.IsNullOrEmpty(boneId)) return NoBone;
            for (int i = 0; i < Bones.Length; i++)
                if (string.Equals(Bones[i].Id, boneId, StringComparison.Ordinal)) return i;
            return NoBone;
        }

        public bool TryGetClip(string stateKey, out SkinClip clip)
        {
            if (Clips != null)
                foreach (SkinClip c in Clips)
                    if (string.Equals(c.StateKey, stateKey, StringComparison.Ordinal))
                    {
                        clip = c;
                        return true;
                    }
            clip = default;
            return false;
        }

        /// <summary>The prop track of <paramref name="stateKey"/>'s clip (<see cref="ClipProps"/>), when it has a
        /// well-formed one. Linear over a few dozen entries; a presenter resolves it once per clip change.</summary>
        public bool TryGetClipProps(string stateKey, out ClipPropTrack track)
        {
            if (ClipProps != null && !string.IsNullOrEmpty(stateKey))
                foreach (ClipPropTrack t in ClipProps)
                    if (string.Equals(t.StateKey, stateKey, StringComparison.Ordinal) && t.WellFormed)
                    {
                        track = t;
                        return true;
                    }
            track = default;
            return false;
        }

        /// <summary>
        /// Whether this state is drawn from the skin rather than from its baked sheet. The
        /// per-state switch ADR 0041 requires.
        /// </summary>
        public bool DrawsAsMesh(string stateKey)
        {
            if (MeshStates == null || string.IsNullOrEmpty(stateKey)) return false;
            foreach (string s in MeshStates)
                if (string.Equals(s, stateKey, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>
        /// Everything that must be true for a presenter to draw this def. Deliberately strict about
        /// the two things that fail SILENTLY: a clip whose key array does not match its own frame
        /// and bone counts (which reads as another frame's pose, not as an error), and an influence
        /// count below two (which is the 452×-tolerance hem collapse).
        ///
        /// <para>The material cap follows the tone rule (<see cref="MaxMaterials"/>). A v9 material must
        /// also carry a window with <c>0 ≤ ToneLo ≤ ToneHi</c>; rig 7 carries none and is checked
        /// exactly as before.</para>
        /// </summary>
        public bool IsUsable()
        {
            if (string.IsNullOrEmpty(Id)) return false;
            if (BindMesh == null) return false;
            if (Bones == null || Bones.Length == 0) return false;
            if (MaxInfluences < 1 || MaxInfluences > MaxBoneInfluences) return false;
            if (Materials == null || Materials.Length == 0) return false;
            if (Materials.Length > MaxMaterials(ToneRule)) return false;
            foreach (Material m in Materials)
            {
                if (m.Colors == null || m.Colors.Length == 0) return false;
                if (ToneRule == ToneRule.V9 && (m.ToneLo < 0 || m.ToneLo > m.ToneHi)) return false;
            }
            if (Bayer16 == null || Bayer16.Length != 16) return false;
            if (CellW <= 0 || CellH <= 0 || PxPerMetre <= 0) return false;

            for (int i = 0; i < Bones.Length; i++)
            {
                if (string.IsNullOrEmpty(Bones[i].Id)) return false;
                int p = Bones[i].Parent;
                // A parent must be EARLIER in the array: the rig declares parents first, and a
                // forward reference would make a single ordered pass compose the wrong matrix.
                if (p < NoBone || p >= i) return false;
            }
            if (Bones[0].Parent != NoBone) return false;

            if (Clips == null || Clips.Length == 0) return false;
            foreach (SkinClip clip in Clips)
            {
                if (string.IsNullOrEmpty(clip.Anim)) return false;
                if (string.IsNullOrEmpty(clip.StateKey)) return false;
                if (clip.FramesPerSecond <= 0f) return false;
                if (!clip.KeysWellFormed(Bones.Length)) return false;
            }
            return !HasFace || FaceWellFormed();
        }

        /// <summary>
        /// The face mechanism's invariants, which fail as a WRONG FACE rather than as an error: every
        /// group names a slot, the rest face and every face track name one group of the right slot per
        /// slot, and the blink and gaze groups are eyes groups. Only asked of a def that
        /// <see cref="HasFace"/>.
        /// </summary>
        bool FaceWellFormed()
        {
            int n = FaceGroups.Length;
            if (n > byte.MaxValue) return false;
            for (int g = 1; g <= n; g++)
                if (FaceSlotOf(g) < 0) return false;
            if (RestFace == null || RestFace.Length != FaceSlots) return false;
            for (int s = 0; s < FaceSlots; s++)
                if (FaceSlotOf(RestFace[s]) != s) return false;
            foreach (SkinClip clip in Clips)
            {
                if (!clip.HasFaceTrack) continue;
                if (clip.Face.Length != clip.FrameCount * FaceSlots) return false;
                for (int i = 0; i < clip.Face.Length; i++)
                    if (FaceSlotOf(clip.Face[i]) != i % FaceSlots) return false;
            }
            if (BlinkSteps != null)
                foreach (BlinkStep step in BlinkSteps)
                    if (FaceSlotOf(step.Group) != EyesSlot || step.Seconds <= 0f) return false;
            if (BlinkSkipGroups != null)
                foreach (int g in BlinkSkipGroups)
                    if (FaceSlotOf(g) != EyesSlot) return false;
            if (HasLook)
                for (int i = 0; i < 3; i++)
                    if (FaceSlotOf(LookEyes[i]) != EyesSlot) return false;
            return true;
        }
    }
}
