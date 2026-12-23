using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Turning a <see cref="CharacterSkinDef"/> into one posed mesh</b> — the engine-light half of
    /// the mesh-character presenter (ADR 0044 d). Frame choice, the poisoned-frame fence and the CPU
    /// skin all live here, as static functions over arrays, so they are proven headlessly in EditMode
    /// and the MonoBehaviour above them only has to own buffers.
    ///
    /// <para><b>⚠ A CLIP IS DISCRETE SAMPLES, NOT A CURVE.</b> Rig 7 exports one pose per frame, and
    /// adjacent frames step by up to 178.3° on a single bone. Nothing here slerps, lerps or eases
    /// between two frames, and nothing may be added that does: interpolating a 178° step takes the
    /// figure through the inside of her own body. <b>Sample and hold.</b> The clip's frame rate is
    /// the animation, exactly as the flipbook's would have been.</para>
    ///
    /// <para><b>Why the frame comes from the clock and not from a timer.</b> Rule 5 — the same
    /// <c>(worldSeed, gameTime)</c> must give the same picture, on a reload, on a second machine, and
    /// in a determinism test. A per-instance accumulator would drift with frame rate and would not
    /// survive a save; <see cref="FrameFor"/> is a pure function of the clock.</para>
    /// </summary>
    public static class CharacterSkinPose
    {
        /// <summary>
        /// <b>The fence bound, in metres from the rig origin.</b> A frame in which any bone lands
        /// further than this from the figure's own origin is not a pose, it is a solver blow-up, and
        /// it is held out of the animation by <see cref="BuildHonestFrameMap"/>.
        ///
        /// <para><b>This is deliberately NOT a <c>GameConfig</c> knob</b> — rule 6 governs balance and
        /// feel, not data integrity. <b>The bound is measured, not guessed.</b> Across the fisher
        /// preset's 35 clips, the 31 that are not mounts hold every one of the 45 bones within
        /// <b>1.19 m</b> of the figure's origin (worst: <c>astrideStand</c>'s pelvis, 1.1866 m). The
        /// four <c>mount*</c> clips throw <c>ankle_R</c> and <c>ankle_R_tip</c> — the boot shaft, in
        /// the rig 7 header's own words — out to <b>23.7–356.7 m</b> for four or five consecutive
        /// mid-clip frames, while no other bone on those frames leaves 1.71 m: 2 of the 45 carry the
        /// blow-up, and <c>ankle_R_cuff</c> keys a zero local and is simply carried out with them.</para>
        ///
        /// <para>Eight metres sits in the empty gap between those two populations — 1.37× past the
        /// worst pose a mount clip ramps through (5.85 m, <c>mountCab</c> f11) and 2.96× below the
        /// mildest spike (23.71 m, <c>mountDown</c> f5). No value in that gap is one anybody would
        /// want to tune, and exposing one would invite somebody to widen it until the spike came
        /// back.</para>
        ///
        /// <para><b>In shipped play this fence never fires, and that is the point.</b>
        /// <see cref="CharacterSkinStateMap"/> names the free-body clips (<c>idle</c>, <c>walk</c>,
        /// <c>run</c>, <c>balance</c>), the helm and oars clips and the carry clips — none of them a
        /// mount clip, so no mount clip is reachable from a presenter at all. The fence is defence in
        /// depth for the PR that adds a mount transition, which reaches the poisoned frames on its
        /// first frame of work.</para>
        /// </summary>
        public const float FenceMetres = 8f;

        /// <summary>The frame rate used when a clip declares none — never 0, or the clip freezes.</summary>
        public const float FallbackFramesPerSecond = 12f;

        // ---------------------------------------------------------------- frame choice

        /// <summary>
        /// The frame of <paramref name="clip"/> to draw at <paramref name="gameTimeSeconds"/>. Pure:
        /// no state, no allocation, no <c>UnityEngine.Random</c>, and no <c>string.GetHashCode</c>
        /// (which is salted per process on .NET Core and would make two runs of the same save draw
        /// two different pictures).
        ///
        /// <para>A LOOPING clip is phased by <paramref name="worldSeed"/> and the clip's own key, so
        /// two figures idling side by side in one world are not in lockstep, while the same world
        /// replays identically. A ONE-SHOT clip (<c>Settle</c>: the mounts, <c>reach</c>) runs from
        /// <paramref name="clipStartSeconds"/> and HOLDS its last frame — it is a transition, and a
        /// transition that wrapped would twitch.</para>
        /// </summary>
        public static int FrameFor(in CharacterSkinDef.SkinClip clip, int worldSeed,
                                   double gameTimeSeconds, double clipStartSeconds)
        {
            int n = clip.FrameCount;
            if (n <= 1) return 0;

            float fps = clip.FramesPerSecond > 0f ? clip.FramesPerSecond : FallbackFramesPerSecond;
            double elapsed = gameTimeSeconds - clipStartSeconds;
            if (elapsed < 0d) elapsed = 0d;

            // floor, not round: frame k is shown for the whole of its own interval, which is what
            // "sample and hold" means and what puts the step on the clip's own beat.
            double ticks = Math.Floor(elapsed * fps);
            if (!clip.Loop)
                return ticks >= n - 1 ? n - 1 : (int)ticks;

            // A long session must not lose the phase to double precision, so the wrap is done in
            // integers the moment the tick count is known.
            long t = ticks > long.MaxValue / 2 ? long.MaxValue / 2 : (long)ticks;
            long f = (t + PhaseFrame(worldSeed, clip.StateKey, n)) % n;
            return (int)f;
        }

        /// <summary>A stable 0..<paramref name="frameCount"/>-1 offset for this seed and clip — FNV-1a
        /// over the key's chars, mixed with the seed. Deterministic across processes and platforms,
        /// which is the whole point.</summary>
        public static int PhaseFrame(int worldSeed, string stateKey, int frameCount)
        {
            if (frameCount <= 1) return 0;
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)worldSeed) * 16777619u;
                if (stateKey != null)
                    for (int i = 0; i < stateKey.Length; i++)
                        h = (h ^ stateKey[i]) * 16777619u;
                return (int)(h % (uint)frameCount);
            }
        }

        // ---------------------------------------------------------------- the fence

        /// <summary>
        /// <b>The poisoned-frame fence.</b> Returns a map from clip frame to the frame that should
        /// actually be drawn: <c>map[f] == f</c> for an honest frame, and the nearest EARLIER honest
        /// frame for a poisoned one — hold the last true pose rather than skip to a later one,
        /// because holding reads as a beat and skipping reads as a jump cut.
        ///
        /// <para>When a clip opens on a poisoned run there is no earlier frame to hold, so those lead
        /// in from the first honest frame instead.</para>
        ///
        /// <para><paramref name="fencedCount"/> comes back so the caller can say out loud how much of
        /// a clip was fenced. A clip that is entirely poisoned returns an identity map and
        /// <c>fencedCount == FrameCount</c>: there is nothing honest to hold, and quietly drawing
        /// frame 0 for a whole clip would hide a broken bake.</para>
        /// </summary>
        public static int[] BuildHonestFrameMap(in CharacterSkinDef.SkinClip clip, int boneCount,
                                                float fenceMetres, out int fencedCount)
        {
            int n = Mathf.Max(0, clip.FrameCount);
            var map = new int[n];
            fencedCount = 0;
            if (n == 0 || boneCount <= 0) return map;

            var honest = new bool[n];
            int honestTotal = 0;
            for (int f = 0; f < n; f++)
            {
                honest[f] = FrameIsHonest(clip, f, boneCount, fenceMetres);
                if (honest[f]) honestTotal++;
            }

            if (honestTotal == 0)
            {
                for (int f = 0; f < n; f++) map[f] = f;
                fencedCount = n;
                return map;
            }

            int firstHonest = 0;
            while (!honest[firstHonest]) firstHonest++;

            int held = firstHonest;
            for (int f = 0; f < n; f++)
            {
                if (honest[f]) { held = f; map[f] = f; }
                else { map[f] = held; fencedCount++; }
            }
            return map;
        }

        /// <summary>
        /// Does every bone of this frame land inside the fence? A local key past the fence is already
        /// past it in the figure — the chain composition can only carry it further out — so the test
        /// is done on the keys themselves and costs no matrix work.
        /// </summary>
        public static bool FrameIsHonest(in CharacterSkinDef.SkinClip clip, int frame, int boneCount,
                                         float fenceMetres)
        {
            if (boneCount <= 0) return true;
            float sq = fenceMetres * fenceMetres;

            for (int b = 0; b < boneCount; b++)
            {
                CharacterSkinDef.BoneKey k = clip.KeyOf(frame, b, boneCount);
                if (!IsFinite(k.Position)) return false;
                if (k.Position.sqrMagnitude > sq) return false;
            }
            return true;
        }

        private static bool IsFinite(Vector3 v) =>
            !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
              float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

        // ---------------------------------------------------------------- the skin

        /// <summary>
        /// Compose one frame's bone locals into figure-space matrices and then into skinning matrices.
        /// <c>world[b] = parent &lt; 0 ? local : world[parent] * local</c>, then
        /// <c>skin[b] = world[b] * bindpose[b]</c> — the standard two-step, done on the CPU.
        ///
        /// <para><b>Why the CPU and not a SkinnedMeshRenderer.</b> #830 measured it: the facet
        /// renderer list DOES admit a <c>SkinnedMeshRenderer</c> and draws the right silhouette, but
        /// writes DIFFERENT facet values through it, so the ink comes out wrong. That is ADR 0044
        /// §3.7's option (b). If it ever changes, #830's
        /// <c>TheFacetListDrawsASkinnedRenderer_ButNotWithTheSameFacetValues</c> is the test that will
        /// say so, in its own assertion message.</para>
        /// </summary>
        public static void ComposeSkinMatrices(in CharacterSkinDef.SkinClip clip, int frame,
                                               CharacterSkinDef.Bone[] bones, Matrix4x4[] bindposes,
                                               Matrix4x4[] world, Matrix4x4[] skin)
        {
            ComposeWorld(clip, frame, bones, world);
            FinishSkin(world, bindposes, skin);
        }

        // Interpolate bone locals so a tool and the hand that holds it travel together.
        static CharacterSkinDef.BoneKey Sample(in CharacterSkinDef.SkinClip clip, int frame, int b, int n, float fraction)
        {
            var key = clip.KeyOf(frame, b, n);
            if (fraction > 0f && frame + 1 < clip.FrameCount)
            {
                var next = clip.KeyOf(frame + 1, b, n);
                key.Position = Vector3.Lerp(key.Position, next.Position, fraction);
                key.Rotation = Quaternion.Slerp(key.Rotation, next.Rotation, fraction);
            }
            return key;
        }

        /// <summary>
        /// The first half of <see cref="ComposeSkinMatrices"/>: one frame's bone locals composed into
        /// figure-space matrices, <c>world[b] = parent &lt; 0 ? local : world[parent] * local</c>. What
        /// the look measures from (<see cref="LookAtFrame"/>) before it turns anything.
        /// </summary>
        public static void ComposeWorld(in CharacterSkinDef.SkinClip clip, int frame,
                                        CharacterSkinDef.Bone[] bones, Matrix4x4[] world, float deckWeight = 1f, float fraction = 0f)
        {
            int n = bones.Length;
            for (int b = 0; b < n; b++)
            {
                CharacterSkinDef.BoneKey k = Sample(clip, frame, b, n, fraction);
                if (deckWeight < 1f)
                {
                    // Frame zero is level in every deck clip. Blend bone locals
                    // to preserve limb lengths and the brace's planted stance.
                    var level = clip.KeyOf(0, b, n);
                    k.Position = Vector3.Lerp(level.Position, k.Position, deckWeight);
                    k.Rotation = Quaternion.Slerp(level.Rotation, k.Rotation, deckWeight);
                }
                var local = Matrix4x4.TRS(k.Position, k.Rotation, Vector3.one);
                int p = bones[b].Parent;
                // A parent always precedes its child in the rig's bone order. The >= b guard is not
                // defensive tidiness: a def that broke that order would otherwise read a matrix this
                // pass has not written yet, and the figure would fold up in a way no test names.
                world[b] = p < 0 || p >= b ? local : world[p] * local;
            }
        }

        /// <summary>The second half of <see cref="ComposeSkinMatrices"/>:
        /// <c>skin[b] = world[b] * bindpose[b]</c>.</summary>
        public static void FinishSkin(Matrix4x4[] world, Matrix4x4[] bindposes, Matrix4x4[] skin)
        {
            for (int b = 0; b < world.Length; b++) skin[b] = world[b] * bindposes[b];
        }

        /// <summary>
        /// <b>The look, applied (rig 9 README §5).</b> Re-composes <paramref name="world"/> from
        /// <paramref name="neck"/> on with the neck's and the head's clip locals post-multiplied by
        /// their share of the turn — <c>neck.local = clip.neck.local × E(0.4·turn)</c>,
        /// <c>head.local = clip.head.local × E(0.6·turn)</c> (<see cref="CharacterFigureLook.TurnOf"/>)
        /// — after the clip and before any rock. A parent precedes its child, so every bone the turn
        /// moves comes after the neck; bones after it that the neck does not carry re-compose to the
        /// values they had.
        /// </summary>
        public static void ApplyTurn(in CharacterSkinDef.SkinClip clip, int frame,
                                     CharacterSkinDef.Bone[] bones, Matrix4x4[] world,
                                     int neck, Quaternion neckTurn, int head, Quaternion headTurn, float fraction = 0f)
        {
            int n = bones.Length;
            if (neck < 0 || neck >= n) return;
            for (int b = neck; b < n; b++)
            {
                CharacterSkinDef.BoneKey k = Sample(clip, frame, b, n, fraction);
                Quaternion r = b == neck ? k.Rotation * neckTurn : b == head ? k.Rotation * headTurn : k.Rotation;
                var local = Matrix4x4.TRS(k.Position, r, Vector3.one);
                int p = bones[b].Parent;
                world[b] = p < 0 || p >= b ? local : world[p] * local;
            }
        }

        /// <summary>
        /// The rig's <c>lookAt</c> on a composed frame (<see cref="ComposeWorld"/>, not yet turned): the
        /// chest and head world matrices of <paramref name="world"/>, the def's head mid point, and a
        /// target in the figure's own frame. <paramref name="share"/> is the head's share (the def's
        /// <see cref="CharacterSkinDef.LookHeadShare"/> in play).
        /// </summary>
        public static CharacterFigureLook.Result LookAtFrame(CharacterSkinDef def, Matrix4x4[] world,
                                                             Vector3 target, double share)
        {
            Matrix4x4 chest = world[def.LookChestBone], head = world[def.LookHeadBone];
            return CharacterFigureLook.LookAt(
                CharacterFigureLook.Rot.Of(chest), CharacterFigureLook.Rot.Of(head),
                new CharacterFigureLook.Vec(head.m03, head.m13, head.m23),
                CharacterFigureLook.Vec.Of(def.HeadMid), CharacterFigureLook.Vec.Of(target),
                share, CharacterFigureLook.Limits.Of(def));
        }

        /// <summary>The head's mid point in the figure's frame on a composed frame — the point the head
        /// snap rounds: <c>fkp(W[head], headMid)</c>.</summary>
        public static Vector3 HeadPoint(CharacterSkinDef def, Matrix4x4[] world) =>
            world[def.LookHeadBone].MultiplyPoint3x4(def.HeadMid);

        // ---------------------------------------------------------------- faces

        /// <summary>
        /// Recover the bind mesh's FACES from its triangles. The bake emits one vertex per face corner,
        /// faces in order, each fanned from its first corner — <c>(s, s+t, s+t+1)</c> — so a face is a
        /// run of consecutive vertices. False, with nothing written, when the triangles are not exactly
        /// that shape; the caller then keeps the skinned per-vertex normals.
        /// </summary>
        public static bool TryFaceRuns(int[] triangles, int vertexCount, out int[] starts, out int[] counts)
        {
            starts = counts = null;
            if (triangles == null || triangles.Length == 0 || triangles.Length % 3 != 0 || vertexCount <= 0)
                return false;

            int faces = 0, prev = -1;
            for (int t = 0; t < triangles.Length; t += 3)
                if (triangles[t] != prev) { faces++; prev = triangles[t]; }

            var s = new int[faces];
            var c = new int[faces];
            int f = -1;
            prev = -1;
            int expectNext = 0;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], d = triangles[t + 2];
                if (a != prev)
                {
                    // A new face starts exactly where the previous one ended.
                    if (a != expectNext) return false;
                    f++;
                    s[f] = a;
                    c[f] = 2;
                    prev = a;
                }
                if (b != a + c[f] - 1 || d != b + 1) return false;
                c[f]++;
                expectNext = a + c[f];
            }
            if (expectNext != vertexCount) return false;
            starts = s;
            counts = c;
            return true;
        }

        /// <summary>
        /// <b>The rig's own normal:</b> per face, the Newell normal of its posed corners, normalised,
        /// written to every corner (paint, l.945: <c>nx += (a.y − c.y)(a.z + c.z)</c> and its turns).
        /// For a face on one bone it equals the skinned bind normal to float precision; for a face whose
        /// corners ride two bones (the hems) it is the normal the rig actually shades, which the skinned
        /// bind normal is not. Rotation-equivariant, so object space is as good as the rig's view frame.
        /// </summary>
        public static void NewellNormals(int[] starts, int[] counts, Vector3[] verts, Vector3[] norms)
        {
            for (int f = 0; f < starts.Length; f++)
            {
                int s = starts[f], n = counts[f];
                double nx = 0, ny = 0, nz = 0;
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = verts[s + i], c = verts[s + (i + 1) % n];
                    nx += ((double)a.y - c.y) * ((double)a.z + c.z);
                    ny += ((double)a.z - c.z) * ((double)a.x + c.x);
                    nz += ((double)a.x - c.x) * ((double)a.y + c.y);
                }
                double m = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (!(m > 0)) m = 1;
                var nn = new Vector3((float)(nx / m), (float)(ny / m), (float)(nz / m));
                for (int i = 0; i < n; i++) norms[s + i] = nn;
            }
        }

        /// <summary>
        /// Skin the bind mesh through <paramref name="skin"/> into the output arrays — up to three influences
        /// per vertex (<see cref="CharacterSkinDef.MaxBoneInfluences"/>), position and normal.
        ///
        /// <para>The normal is transformed by the same matrix and re-normalised rather than by the
        /// inverse-transpose, which is correct here and cheaper: every bone matrix is a rigid TRS with
        /// unit scale, so it cannot shear the normal. If a scaled bone ever appears in the rig this is
        /// the line that has to change — and because the facet pass inks from the normal, it will go
        /// wrong in an obvious way rather than a subtle one.</para>
        /// </summary>
        public static void Skin(Matrix4x4[] skin, BoneWeight[] weights,
                                Vector3[] srcVerts, Vector3[] srcNorms,
                                Vector3[] outVerts, Vector3[] outNorms)
        {
            for (int v = 0; v < srcVerts.Length; v++)
            {
                BoneWeight w = weights[v];
                Matrix4x4 m0 = skin[w.boneIndex0];
                Vector3 pos = m0.MultiplyPoint3x4(srcVerts[v]) * w.weight0;
                Vector3 nrm = m0.MultiplyVector(srcNorms[v]) * w.weight0;
                if (w.weight1 != 0f)
                {
                    Matrix4x4 m1 = skin[w.boneIndex1];
                    pos += m1.MultiplyPoint3x4(srcVerts[v]) * w.weight1;
                    nrm += m1.MultiplyVector(srcNorms[v]) * w.weight1;
                }
                if (w.weight2 != 0f)
                {
                    Matrix4x4 m2 = skin[w.boneIndex2];
                    pos += m2.MultiplyPoint3x4(srcVerts[v]) * w.weight2;
                    nrm += m2.MultiplyVector(srcNorms[v]) * w.weight2;
                }
                outVerts[v] = pos;
                outNorms[v] = nrm.sqrMagnitude > 1e-12f ? nrm.normalized : Vector3.up;
            }
        }

        // ---------------------------------------------------------------- rig 10's smooth normal

        /// <summary>
        /// <b>Rig 10's smooth normal, posed</b> (the rig 10 intake, Phase B). Rig 10's paint culls a
        /// face on its own normal and LIGHTS it on its smooth one, which the rig's <c>posed()</c> turns
        /// with the bone of the face's first corner, or with that corner's two bones weighted and then
        /// normalised where the corner is blended (characterIsoRig10.js: "the smooth normal rides the
        /// face's first bone (weighted where the face is blended)"). Face <c>faces[i]</c>, a run of
        /// <paramref name="starts"/> / <paramref name="counts"/>, has <c>bindNormals[i]</c> in the bind
        /// frame; it is posed so through <paramref name="skin"/> and written to the xyz of every corner
        /// of the face in <paramref name="marks"/>, whose w (the face's mark flags) is kept. The bake's
        /// port of the rig's paint poses it the same way (<c>CharacterSkinInk9.PosedNormal</c>).
        /// </summary>
        public static void PoseSmoothNormals(int[] faces, Vector3[] bindNormals, int[] starts, int[] counts,
                                             Matrix4x4[] skin, BoneWeight[] weights, Vector4[] marks)
        {
            for (int i = 0; i < faces.Length; i++)
            {
                int s = starts[faces[i]], n = counts[faces[i]];
                BoneWeight w = weights[s];
                Vector3 a = skin[w.boneIndex0].MultiplyVector(bindNormals[i]);
                double x = a.x, y = a.y, z = a.z;
                if (w.weight1 != 0f)
                {
                    Vector3 b = skin[w.boneIndex1].MultiplyVector(bindNormals[i]);
                    x = (double)a.x * w.weight0 + (double)b.x * w.weight1;
                    y = (double)a.y * w.weight0 + (double)b.y * w.weight1;
                    z = (double)a.z * w.weight0 + (double)b.z * w.weight1;
                    if (w.weight2 != 0f)
                    {
                        Vector3 third = skin[w.boneIndex2].MultiplyVector(bindNormals[i]);
                        x += (double)third.x * w.weight2;
                        y += (double)third.y * w.weight2;
                        z += (double)third.z * w.weight2;
                    }
                    double l = Math.Sqrt(x * x + y * y + z * z);
                    if (!(l > 0)) l = 1;
                    x /= l;
                    y /= l;
                    z /= l;
                }
                for (int k = 0; k < n; k++)
                    marks[s + k] = new Vector4((float)x, (float)y, (float)z, marks[s + k].w);
            }
        }

        // ---------------------------------------------------------------- the reach past the cell

        /// <summary>
        /// <b>How far a figure reaches past its cell</b>, in pixels, as (left, top, right, bottom): on
        /// each side, the most any corner of any honest frame of any clip passes the cell's edge by, at
        /// whichever facing carries it furthest that way; negative while every corner stays inside. The
        /// bake records it on the def (<see cref="CharacterSkinDef.ReachPx"/>) and the ashore overlay
        /// covers it (the rig 10 intake, Phase B; the owner's ruling of 10-02: measure each figure's
        /// real reach and let the drawing area cover it, and the cell stays as it is).
        ///
        /// <para><b>Every facing, exactly, without sampling one.</b> Ashore the facing is any angle, and
        /// the rig projects <c>sx = cx + xr·S</c>, <c>sy = cy − (yr·sin e + z·cos e)·S</c>, with
        /// <c>(xr, yr)</c> the point's <c>(x, y)</c> turned by the facing. A turn keeps
        /// <c>r = hypot(x, y)</c>, and over a whole turn <c>xr</c> and <c>yr</c> each sweep
        /// <c>[−r, r]</c>: so a point reaches <c>r·S</c> to either side, <c>(z·cos e + r·sin e)·S</c> up
        /// and <c>(r·sin e − z·cos e)·S</c> down (<see cref="WidenExtent"/>), and a triangle reaches no
        /// further along a screen axis than its furthest corner.</para>
        ///
        /// <para>A frame the fence holds out (<see cref="FrameIsHonest"/>) is never drawn, and is not
        /// measured. The look's turn of the head and the head snap's half pixel are not measured either:
        /// they ride inside the one pixel the overlay has always kept past the cell.</para>
        /// </summary>
        public static Vector4 MeasureReach(CharacterSkinDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            Mesh bind = def.BindMesh;
            if (bind == null || def.Bones == null || def.Clips == null) return Vector4.zero;

            Vector3[] verts = bind.vertices;
            BoneWeight[] weights = bind.boneWeights;
            Matrix4x4[] bindposes = bind.bindposes;
            int bones = def.Bones.Length;
            if (weights.Length != verts.Length || bindposes.Length < bones) return Vector4.zero;

            var world = new Matrix4x4[bones];
            var skin = new Matrix4x4[bones];
            float e = def.ElevationDeg * Mathf.Deg2Rad, sinE = Mathf.Sin(e), cosE = Mathf.Cos(e);
            var extent = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            foreach (CharacterSkinDef.SkinClip clip in def.Clips)
            {
                if (!clip.KeysWellFormed(bones)) continue;
                for (int f = 0; f < clip.FrameCount; f++)
                {
                    if (!FrameIsHonest(clip, f, bones, FenceMetres)) continue;
                    ComposeSkinMatrices(clip, f, def.Bones, bindposes, world, skin);
                    for (int v = 0; v < verts.Length; v++)
                    {
                        BoneWeight w = weights[v];
                        Vector3 p = skin[w.boneIndex0].MultiplyPoint3x4(verts[v]) * w.weight0;
                        if (w.weight1 != 0f) p += skin[w.boneIndex1].MultiplyPoint3x4(verts[v]) * w.weight1;
                        if (w.weight2 != 0f) p += skin[w.boneIndex2].MultiplyPoint3x4(verts[v]) * w.weight2;
                        extent = WidenExtent(extent, p, sinE, cosE);
                    }
                }
            }
            return float.IsNegativeInfinity(extent.x) ? Vector4.zero : ReachPastCell(extent, def);
        }

        /// <summary>One point, in the figure's metres, widened into its extent over every facing: x the
        /// furthest <c>r = hypot(x, y)</c>, y the furthest up (<c>z·cos e + r·sin e</c>), z the furthest
        /// down (<c>r·sin e − z·cos e</c>). Start from negative infinity (<see cref="MeasureReach"/>).</summary>
        public static Vector3 WidenExtent(Vector3 extent, Vector3 p, float sinE, float cosE)
        {
            float r = Mathf.Sqrt(p.x * p.x + p.y * p.y);
            float up = p.z * cosE + r * sinE, down = r * sinE - p.z * cosE;
            return new Vector3(Mathf.Max(extent.x, r), Mathf.Max(extent.y, up), Mathf.Max(extent.z, down));
        }

        /// <summary>An extent (<see cref="WidenExtent"/>) as pixels past the def's cell, (left, top, right,
        /// bottom): the cell runs 0 to <c>CellW</c> across and 0 to <c>CellH</c> down, the figure's origin
        /// at <c>PivotPx</c>, <c>PxPerMetre</c> pixels a metre.</summary>
        public static Vector4 ReachPastCell(Vector3 extent, CharacterSkinDef def)
        {
            float s = def.PxPerMetre, side = extent.x * s;
            return new Vector4(side - def.PivotPx.x,
                               extent.y * s - def.PivotPx.y,
                               def.PivotPx.x + side - def.CellW,
                               def.PivotPx.y + extent.z * s - def.CellH);
        }
    }
}
