using System;
using System.Collections.Generic;
using System.Diagnostics;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// Bakes ONE skinned character — a bind mesh, a skeleton and one clip per <c>ANIMS</c> row —
    /// into a committed <see cref="CharacterSkinDef"/>. ADR 0044 option (d).
    ///
    /// <para><b>What this replaces, and by how much.</b> The flipbook baker beside this one writes
    /// one <see cref="Mesh"/> per POSE: 334 meshes for the player recipe, 45,153 KB. This writes one
    /// mesh and 308 frames of 45 bone transforms: <b>619 KB, 73× smaller</b> (ADR 0044 §3.6 measured
    /// 611 KB and 74× on rig 6's own head, before the accepted face). The saving is not a compression
    /// trick — it is the observation that every pose of a character is the same 3,108 vertices in a
    /// different arrangement, so the vertices need storing once.</para>
    ///
    /// <para><b>This does not switch the game over, and a re-bake never switches it either.</b>
    /// <see cref="CharacterMeshDef"/> stays exactly as it is and stays the fallback. A FRESH bake — one
    /// with no committed asset to refresh — leaves <see cref="CharacterSkinDef.MeshStates"/> EMPTY, so
    /// nothing draws from a def this baker invented on its own. The one exception is named by its
    /// caller: <see cref="BakeCastCli"/> creates nine defs that no presenter PR could have switched on
    /// beforehand, so it hands <see cref="Bake"/> the states the PLAYER proved
    /// (<see cref="CastMeshStates"/>) and they are written on creation only.</para>
    ///
    /// <para>The per-state switch is AUTHORED ON THE COMMITTED ASSET (ADR 0041), by the presenter PR
    /// that proved those states draw. <see cref="Compose"/> refreshes the existing def IN PLACE, and the
    /// <c>??=</c> that fills the list is load-bearing: it assigns only when there is nothing there, so a
    /// re-bake refreshes the ART and leaves the owner's switch exactly where he left it. Retiring a
    /// baked sheet is a capability change.</para>
    ///
    /// <para><b>The face is missing and will be until a presenter re-adds it.</b> Rig 6 draws eyes,
    /// brows and mouth as a raster STAMP over the head quad (<c>HeadIso.stamp</c>), not as geometry.
    /// A skinned character therefore has a blank head — ≤2.82 % of the pixels, and the first thing
    /// anyone looks at. Every clip carries its per-frame <c>face</c> track for exactly this, but
    /// consuming it is the presenter's PR.</para>
    /// </summary>
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>
        /// <c>Assets/_Project/Data/Characters/Skin</c> — deliberately NOT the flipbook's folder.
        ///
        /// <para>⚠️ <see cref="CharacterMeshAssetBaker.AssetPathFor"/>("fisher") is
        /// <c>Data/Characters/fisher.asset</c>. Two bakers writing one path is not a merge, it is a
        /// clobber: <c>AssetDatabase.CreateAsset</c> replaces the file, so whichever baker ran second
        /// would silently delete the other's def and every sub-asset in it. A subfolder costs one
        /// path segment and makes that impossible.</para>
        /// </summary>
        public const string AssetFolder = "Assets/_Project/Data/Characters/Skin";

        public static string AssetPathFor(string preset) => $"{AssetFolder}/{preset}.asset";

        /// <summary>Def id — <c>charskin.&lt;preset&gt;</c>, distinct from the flipbook's
        /// <c>charmesh.&lt;preset&gt;</c> because both defs can exist at once, by design.</summary>
        public static string IdFor(string preset) => "charskin." + preset;

        /// <summary>What the flipbook is measured against, from ADR 0044 §3.2: the player recipe's
        /// 334 pose meshes at 45,153 KB. Named so the ratio in the log is not a floating claim.</summary>
        public const long FlipbookKilobytes = 45153;

        // -------------------------------------------------------------------------------------
        // The budget — no AssetDatabase, no graphics device. The PR body's numbers come from here.
        // -------------------------------------------------------------------------------------

        public sealed class SkinBudget
        {
            public string Preset;
            public int Bones, DeformingBones, Faces, Vertices, Triangles, MaxInfluences;
            public int Clips, Frames;
            public long BindGeometryBytes, BoneWeightBytes, BindposeBytes, ClipBytes;
            public long BindBytes => BindGeometryBytes + BoneWeightBytes + BindposeBytes;
            public long TotalBytes => BindBytes + ClipBytes;
            public long BakeMilliseconds;
            public IReadOnlyList<string> MaterialsUsed = Array.Empty<string>();

            public override string ToString() =>
                $"{Preset}: {Faces} faces → {Triangles} tris / {Vertices} verts, {Bones} bones " +
                $"({DeformingBones} deforming), {Clips} clips / {Frames} frames, max {MaxInfluences} " +
                $"influences\n" +
                $"  bind {BindBytes / 1024.0:N1} KB (geometry {BindGeometryBytes / 1024.0:N1} + " +
                $"weights {BoneWeightBytes / 1024.0:N1} + bindposes {BindposeBytes / 1024.0:N1}), " +
                $"clips {ClipBytes / 1024.0:N1} KB\n" +
                $"  TOTAL {TotalBytes / 1024.0:N1} KB ({TotalBytes / 1048576.0:F2} MB) against the " +
                $"flipbook's {FlipbookKilobytes / 1024.0:F1} MB — " +
                $"{FlipbookKilobytes * 1024.0 / Math.Max(1, TotalBytes):F1}× smaller\n" +
                $"  {MaterialsUsed.Count} materials of {CharacterSkinDef.RampSlots} ramp slots, " +
                $"bake {BakeMilliseconds:N0} ms";
        }

        /// <summary>
        /// Extract everything and cost it, without writing an asset. This is the honest place for the
        /// PR body's numbers: it walks the same code the bake walks, so a figure quoted from here is
        /// a figure the bake will reproduce.
        /// </summary>
        public static SkinBudget Measure(IRigScriptHost host, string preset)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var sw = Stopwatch.StartNew();

            CharacterSkinExtractor.AssertKitLoaded(host, preset);
            double tol = CharacterSkinExtractor.Tolerance(host);

            RigBone[] bones = CharacterSkinExtractor.ReadSkeleton(host, preset);
            CharacterSkinExtractor.AssertRestComposes(bones, tol);

            RigSkinning skin = CharacterSkinExtractor.ReadSkinning(
                host, preset, CharacterSkinDef.MaxBoneInfluences);
            CharacterSkinExtractor.MarkOwnership(bones, skin);

            RigMeshData bind = CharacterPoseMeshExtractor.ExtractPose(host, preset, "idle", 0);
            CharacterSkinExtractor.AssertBindAgrees(bind, skin, tol);

            RigMeshBuild built = RigMeshBuilder.Build(bind, $"tmp_bind_{preset}");
            var budget = new SkinBudget
            {
                Preset = preset,
                Bones = bones.Length,
                Faces = built.Faces,
                Vertices = built.Vertices,
                Triangles = built.Triangles,
                MaxInfluences = skin.MaxInfluences,
                BindGeometryBytes = built.BufferBytes,
                BoneWeightBytes = (long)built.Vertices * BoneWeightBytesPerVertex,
                BindposeBytes = (long)bones.Length * BindposeBytesPerBone,
                MaterialsUsed = NamesOf(bind.Materials),
            };
            foreach (RigBone b in bones) if (b.OwnsVertex) budget.DeformingBones++;
            UnityEngine.Object.DestroyImmediate(built.Mesh);

            foreach (string anim in CharacterSkinExtractor.Anims(host))
            {
                RigSkinClip clip = CharacterSkinExtractor.ReadClip(host, preset, anim, bones.Length);
                budget.Clips++;
                budget.Frames += clip.Frames;
                budget.ClipBytes += (long)clip.Frames * bones.Length * BoneKeyBytes;
            }

            sw.Stop();
            budget.BakeMilliseconds = sw.ElapsedMilliseconds;
            return budget;
        }

        /// <summary>A <see cref="BoneWeight"/> is 2 indices + 2 weights ×… — Unity's legacy struct is
        /// 4 of each, 32 B, regardless of how many are used. Counted as it is stored, not as it is
        /// needed, because that is what the file and the GPU pay.</summary>
        const int BoneWeightBytesPerVertex = 32;

        /// <summary>A bindpose is a full <see cref="Matrix4x4"/>: 16 floats.</summary>
        const int BindposeBytesPerBone = 64;

        /// <summary>One <see cref="CharacterSkinDef.BoneKey"/>: 3 floats of position + 4 of
        /// rotation.</summary>
        const int BoneKeyBytes = 28;

        // -------------------------------------------------------------------------------------
        // Menu + CLI
        // -------------------------------------------------------------------------------------

        [MenuItem(RigMeshGate.MenuRoot + "/Bake character SKIN (the player, ADR 0044 d)", priority = 224)]
        public static void BakePlayer()
        {
            try { Bake(CharacterRigBakeMenu.PlayerPreset); }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem(RigMeshGate.MenuRoot + "/Bake character SKIN (the player, ADR 0044 d)", validate = true)]
        public static bool BakePlayerValidate() => RigMeshGate.Enabled;

        /// <summary>
        /// Headless entry (<c>-executeMethod</c>).
        ///
        /// <para>⚠️ A FRESH WORKTREE'S FIRST UNITY RUN SKIPS <c>-executeMethod</c> ENTIRELY — it
        /// imports the project and quits, exit code 0, having baked nothing. Grep the log for the
        /// <c>[char-skin]</c> marker below; never trust the exit code alone.</para>
        /// </summary>
        public static void BakePlayerCli()
        {
            try
            {
                Bake(CharacterRigBakeMenu.PlayerPreset);
                Debug.Log("[char-skin] CLI bake OK.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[char-skin] CLI bake FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        // ---- the cast (ADR 0044, amendment 2026-09-17) ------------------------------------------

        /// <summary>
        /// The states a FRESH cast def is created with: the ones the player's committed def switched
        /// on once its presenter had drawn them (<c>Skin/fisher.asset</c>). A guard holds this list to
        /// that asset, so the cast cannot switch on a state the player never drew.
        ///
        /// <para>Character PR 2a switched on the wheel and the oars (the state map's own spellings) and
        /// the one load the game carries a rig pose for: <c>container.bucket</c>, whose row in
        /// <see cref="CharacterCarryPoseDef"/> asks for <c>buckets</c>. The rig bakes no run at the wheel
        /// or the oars, so there is none to switch on.</para>
        /// </summary>
        public static readonly string[] CastMeshStates = WithDeckStates(WithStowStates(WithCarryAndPickStates(WithLaterIdleFidgetStates(WithShowCatchState(WithIdleFidgetStates(WithFishingAndDigStates(WithSeatedHelmStates(new[]
        {
            CharacterSkinStateMap.Idle, CharacterSkinStateMap.Walk,
            CharacterSkinStateMap.Run, CharacterSkinStateMap.Balance,
            CharacterSkinStateMap.CarryKey(CharacterSkinStateMap.Idle, CharacterSkinStateMap.HelmCarry),
            CharacterSkinStateMap.CarryKey(CharacterSkinStateMap.Walk, CharacterSkinStateMap.HelmCarry),
            CharacterSkinStateMap.CarryKey(CharacterSkinStateMap.Idle, CharacterSkinStateMap.OarsCarry),
            CharacterSkinStateMap.CarryKey(CharacterSkinStateMap.Walk, CharacterSkinStateMap.OarsCarry),
            "idle_buckets", "walk_buckets", "run_buckets",
            "board", "boardDown", "ladderDown", "haul",
            "hauler", "bench", "chop", "lift",
            "place", "toss", "board_buckets", "board_tray",
            "board_pot", "boardDown_buckets", "boardDown_tray", "boardDown_pot",
        }))))))));

        static string[] WithDeckStates(string[] prior) => new List<string>(prior)
        {
            "ladderUp", "deckSway", "deckCalm", "deckSwayStrong", "deckBrace"
        }.ToArray();

        private static string[] WithFishingAndDigStates(string[] existing)
        {
            var states = new List<string>(existing);
            states.AddRange(new[] { "hold", "cast", "bite", "strike", "reel", "land", "castBack", "castRelease", "dig" });
            // The one-stroke rowing clip (row-stroke.md), switched on by BakeRowStrokeCli.
            states.Add("row_oars");
            return states.ToArray();
        }

        /// <summary>Where the characters' art defs live, one <c>{stem}Iso.asset</c> each. The
        /// visual-library builder that writes them refreshes in place, so it keeps the
        /// <see cref="CharacterVisualDef.Skin"/> link <see cref="LinkSkin"/> writes.</summary>
        public const string VisualFolder = "Assets/_Project/Data/Characters";

        /// <summary>The player's stem. <see cref="CharacterRigBakeMenu.Cast"/> leaves the player
        /// out on purpose, so the cast entry names the player itself.</summary>
        public const string PlayerStem = "Fisher";

        public static string VisualPathFor(string stem) => $"{VisualFolder}/{stem}Iso.asset";

        /// <summary>Every preset <see cref="BakeCastCli"/> bakes, in order: the player first — a
        /// refresh of the player's committed def, which re-proves the path before nine new files are
        /// written — then <see cref="CharacterRigBakeMenu.Cast"/>.</summary>
        public static (string preset, string stem)[] CastBakeOrder()
        {
            var order = new (string preset, string stem)[CharacterRigBakeMenu.Cast.Length + 1];
            order[0] = (CharacterRigBakeMenu.PlayerPreset, PlayerStem);
            Array.Copy(CharacterRigBakeMenu.Cast, 0, order, 1, CharacterRigBakeMenu.Cast.Length);
            return order;
        }

        /// <summary>
        /// Headless entry for the whole cast (<c>-executeMethod</c>): the player and the nine NPC
        /// presets, each through <see cref="Bake"/> and each linked from its art def. It logs one
        /// <c>[char-skin] &lt;preset&gt; OK</c> line per preset and a closing <c>CLI cast bake OK</c>
        /// line. Grep for all eleven: a fresh worktree skips <c>-executeMethod</c> and still exits 0
        /// (see <see cref="BakePlayerCli"/>).
        ///
        /// <para><b>It fails loud on the first preset that fails</b>, names it, and exits 1. There is
        /// no skip. A preset whose composed face needs a 17th ramp throws inside <see cref="Compose"/>,
        /// and a cast that baked nine of ten would ship one character on sprites with nothing on the
        /// board saying why.</para>
        ///
        /// <para><b>It authors the switch once.</b> A fresh def gets <see cref="CastMeshStates"/>. A
        /// committed def keeps whatever its asset says. An EMPTY committed list is reported and never
        /// refilled, because emptying it is how a character goes back to sprites.</para>
        /// </summary>
        public static void BakeCastCli()
        {
            string current = null;
            try
            {
                (string preset, string stem)[] order = CastBakeOrder();
                foreach ((string preset, string stem) in order)
                {
                    current = preset;
                    Bake(preset, freshMeshStates: CastMeshStates);

                    // Read back from DISK, not the instance Bake handed over: the line reports what the
                    // commit will carry.
                    string path = AssetPathFor(preset);
                    var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
                    if (def == null)
                        throw new InvalidOperationException($"{path} did not survive its own save.");

                    string link = LinkSkin(stem, preset);
                    string[] states = def.MeshStates ?? Array.Empty<string>();
                    Debug.Log(
                        $"[char-skin] {preset} OK — {def.Id}, {def.Materials.Length}/{CharacterSkinDef.MaxMaterials(def.ToneRule)} " +
                        $"ramps, {def.Clips.Length} clips, MeshStates [{string.Join(", ", states)}]" +
                        (states.Length == 0 ? " EMPTY on the committed asset, draws nothing, left as found" : "") +
                        $", {link}");
                }

                current = null;
                Debug.Log($"[char-skin] CLI cast bake OK — {order.Length} presets.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[char-skin] CLI cast bake FAILED at '{current ?? "the closing line"}': {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Point <c>{stem}Iso</c> at <paramref name="preset"/>'s saved skin, and say what was done.
        ///
        /// <para><b>It never RE-points a link.</b> A def that already names a different skin is refused
        /// by name. A link says which character this is, and a table slip that swapped two presets
        /// would otherwise dress Nan as the skipper without a sound.</para>
        /// </summary>
        public static string LinkSkin(string stem, string preset)
        {
            string skinPath = AssetPathFor(preset);
            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(skinPath);
            if (skin == null)
                throw new InvalidOperationException($"{skinPath} does not exist; bake it before linking it.");

            string visualPath = VisualPathFor(stem);
            var visual = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(visualPath);
            if (visual == null)
                throw new InvalidOperationException(
                    $"{visualPath} does not exist, so '{skin.Id}' would bake and nothing would ever draw it.");

            if (visual.Skin != null)
            {
                string linked = AssetDatabase.GetAssetPath(visual.Skin);
                if (string.Equals(linked, skinPath, StringComparison.Ordinal))
                    return $"{stem}Iso already links it";
                throw new InvalidOperationException(
                    $"{visualPath} already links {linked}, not {skinPath}. The cast entry never re-points a " +
                    "link: if the table is right, clear it by hand and re-run.");
            }

            visual.Skin = skin;
            EditorUtility.SetDirty(visual);
            AssetDatabase.SaveAssets();
            return $"{stem}Iso linked";
        }

        // -------------------------------------------------------------------------------------
        // The bake
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// One composed preset: the def, and every intermediate the bake measured on the way to it.
        /// Handed back whole because a guard that had to re-derive the skinning to check the def
        /// would be checking its own arithmetic.
        /// </summary>
        public sealed class SkinBake
        {
            /// <summary>The def, filled but NOT saved. Its <see cref="CharacterSkinDef.BindMesh"/>
            /// is a live <see cref="Mesh"/> that no asset owns yet.</summary>
            public CharacterSkinDef Def;

            /// <summary>The skeleton as the rig declared it — carries the FIGURE-frame rest whose
            /// inverse the bindposes are, which the def deliberately does not store twice.</summary>
            public RigBone[] Bones;
            public RigSkinning Skin;
            /// <summary>The bind pose's face list: rig 6's <c>idle[0]</c>, in the mesh's vertex order.</summary>
            public RigMeshData Bind;
            public RigMeshBuild Built;

            /// <summary>The rig's OWN vertex tolerance, <c>CharacterIso7.TOL</c>. A guard asserts
            /// against this rather than a number of its own, so a drop that tightens the rig
            /// tightens the guard with it.</summary>
            public double Tolerance;

            public int TotalFrames, DeformingBones;
            public float WorstStepDegrees;
            public string WorstStepAt = "";
            public string SignReport = "";

            /// <summary>Rig 9 only: what the face mechanism baked — the groups, the roles, the rest face,
            /// the face and tool tracks, the ink numbers, the blink and the look. Empty on rig 7.</summary>
            public string FaceReport = "";

            /// <summary>Rig 9 only: the def, posed through the engine's path and painted by the rig's
            /// rules, against rig 9's own render, shot by shot (<see cref="CharacterSkinInk9"/>). Empty
            /// on rig 7.</summary>
            public string InkReport = "";

            /// <summary>Rig 9 only: the largest cluster of differing pixels over every ink shot — the
            /// number the ink guard holds to <see cref="CharacterSkinInk9.ClusterBar"/>. 0 on rig 7.</summary>
            public int InkWorstCluster;

            /// <summary>Rig 9 only: every ink shot, for a guard that wants to name the one that moved.</summary>
            public CharacterSkinInk9.Reading[] InkReadings = Array.Empty<CharacterSkinInk9.Reading>();

            public long BindGeometryBytes, BoneWeightBytes, BindposeBytes, ClipBytes;
            public long BindBytes => BindGeometryBytes + BoneWeightBytes + BindposeBytes;
            public long TotalBytes => BindBytes + ClipBytes;
            public long ComposeMilliseconds;
        }

        /// <summary>
        /// Everything the bake decides, with <b>no <see cref="AssetDatabase"/> anywhere in it</b> —
        /// the whole transcription from rig to def, against a caller's host.
        ///
        /// <para><b>This split exists for the guards.</b> The def is not committed to the repo in
        /// this PR (nothing can bake it until the editor slot is granted), so an EditMode guard has
        /// no <c>.asset</c> to read and must compose one. Giving it this entry point rather than a
        /// test-local copy of the same forty decisions means the guards measure THE SHIPPED
        /// TRANSCRIPTION — a second one could be wrong in exactly the way the first is and agree
        /// with it perfectly.</para>
        ///
        /// <para>The oracle stays independent, which is the half that matters: the guards replay
        /// this def through Unity's own linear-blend-skinning arithmetic and compare against rig
        /// <b>6</b>'s <c>facesOf</c> — code this baker does not touch.</para>
        /// </summary>
        /// <param name="target">An existing def to refresh in place (keeps its guid), or null to
        /// create a fresh in-memory instance.</param>
        /// <param name="composedFace">Bake the pass-05/06 face instead of rig 6's own head.
        /// <b>On by default, because the owner accepted this face on 2026-09-16.</b> The whole nose
        /// paints rig 6's own <c>skin</c>, and its away-side plane carries a half-step darkening so it
        /// parts from the cheek. The composed path still refuses, by name, in
        /// <see cref="CharacterSkinExtractor.AssertComposedFaceAgrees"/> the moment the study paints a
        /// material rig 6 does not declare.
        /// <para><c>false</c> is kept on purpose, and not as a fallback for the game: it bakes rig 6's
        /// own head, the only mesh rig 6's <c>facesOf</c> can answer for on every frame. The face layer
        /// is a BIND-pose list, so the guards that replay a def against rig 6 frame by frame measure
        /// that bake, and a separate guard proves the shipped def shares its skeleton and
        /// clips.</para></param>
        public static SkinBake Compose(IRigScriptHost host, string preset,
                                       CharacterSkinDef target = null,
                                       Action<string, float> progress = null,
                                       bool composedFace = true)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (string.IsNullOrEmpty(preset)) throw new ArgumentNullException(nameof(preset));
            var sw = Stopwatch.StartNew();

            // ⚠️ ORDER. The pose extractor installs eye → head → body WIDENED; the skin extractor
            // then puts rig 7 on top of that same body object. Reversed, rig 7 prototypes from an
            // unwidened body and every answer below is quietly from a rig nobody else can see.
            // Idempotent — the catalog skips a global the host already carries.
            CharacterSkinExtractor.Load(host);

            string g = CharacterPoseMeshExtractor.GlobalName;
            if (!host.EvaluateBool($"typeof {g}.BUILDS[\"{preset}\"] === 'object'"))
                throw new ArgumentException(
                    $"{g}.BUILDS has no preset '{preset}'. The rig is the authority on its own cast; " +
                    "a typo here would bake the DEFAULT man under a cast member's name.");

            // ⚠️ AssertKitLoaded keeps asking rig 7's OWN untouched export whether it still
            // re-expresses rig 6's build. That premise does not get weaker because a face went on
            // top of it, so it is asserted for both paths and the composed mesh gets its own
            // companion check rather than inheriting a loosened one.
            CharacterSkinExtractor.AssertKitLoaded(host, preset);

            string faceLayer = null;
            if (composedFace)
            {
                RigCatalog.InstallModule(host, RigCatalog.Get(CharacterSkinExtractor.FaceCatalogKey));
                CharacterSkinExtractor.AssertComposedFaceAgrees(host, preset);
                faceLayer = CharacterSkinExtractor.FaceLayerJs(preset);
                Debug.Log($"[char-skin] composing the pass-05/06 face for '{preset}'.");
            }

            Debug.Log($"[char-skin] census — {CharacterSkinExtractor.Census(host, preset)}");

            double tol = CharacterSkinExtractor.Tolerance(host);

            // ---- the skeleton --------------------------------------------------------------
            progress?.Invoke("skeleton", 0.02f);
            RigBone[] rigBones = CharacterSkinExtractor.ReadSkeleton(host, preset);
            CharacterSkinExtractor.AssertRestComposes(rigBones, tol);

            // ---- the skinning, then the geometry it belongs to ------------------------------
            progress?.Invoke("bind mesh", 0.08f);
            RigSkinning skin = CharacterSkinExtractor.ReadSkinning(
                host, preset, CharacterSkinDef.MaxBoneInfluences, faceLayer);
            CharacterSkinExtractor.MarkOwnership(rigBones, skin);

            // The GEOMETRY comes from the flipbook's own extractor, at idle frame 0 — which is
            // exactly rig 7's bind pose. So the skinned bind mesh is byte-identical to the sheet's
            // first frame rather than a second transcription of it, and AssertBindAgrees proves it.
            // Both sides take the SAME faceLayer, so AssertBindAgrees still compares one list
            // against itself read twice — the property that makes it worth running at all. Handing
            // the face to only one of them is the mistake this seam exists to make visible.
            RigMeshData bind = CharacterPoseMeshExtractor.ExtractPose(
                host, preset, "idle", 0, faceLayerJs: faceLayer);
            CharacterSkinExtractor.AssertBindAgrees(bind, skin, tol);

            // One mesh means one material table, and the bind pose's table is all of it: the rig's
            // own golden rule requires rig 6 to emit this exact face list — same count, same order,
            // same material per face — on every clip row, so no pose can introduce a 17th material.
            var shared = new List<RigMaterial>(bind.Materials);
            if (shared.Count > CharacterSkinDef.RampSlots)
                throw new InvalidOperationException(
                    $"'{preset}' references {shared.Count} materials and the facet resolve pass has " +
                    $"{CharacterSkinDef.RampSlots} ramp slots: " + string.Join(", ", NamesOf(shared)) +
                    ".\nThe bake refuses rather than dropping the tail — a silently truncated ramp " +
                    "table is a recoloured character, and this kit has shipped one before. Widen " +
                    "_RampMeta, or split the preset.");

            progress?.Invoke("mesh", 0.14f);
            RigMeshBuild built = RigMeshBuilder.Build(bind, $"CharSkin_{preset}_bind");
            if (built.Vertices != skin.CornerCount)
                throw new InvalidOperationException(
                    $"The built mesh has {built.Vertices} vertices and the rig reported " +
                    $"{skin.CornerCount} skinned corners. The weights would be attached to the " +
                    "wrong vertices — every one of them, by a different amount.");

            AttachSkin(built.Mesh, skin, rigBones);

            // ---- the clips -------------------------------------------------------------------
            // The ANIMS rows first, then the CARRY_CLIPS rows (the piloting stances) APPENDED after
            // them: rows are append-only, so every ANIMS clip keeps the index it had.
            string[] anims = CharacterSkinExtractor.Anims(host);
            string[] carries = CharacterSkinExtractor.CarryClipNames(host);
            int rows = anims.Length + carries.Length;
            var clips = new List<CharacterSkinDef.SkinClip>(rows);
            int totalFrames = 0;
            float worstStepDeg = 0f; string worstStepAt = "";

            for (int i = 0; i < rows; i++)
            {
                bool carryRow = i >= anims.Length;
                string row = carryRow ? carries[i - anims.Length] : anims[i];
                progress?.Invoke(row, 0.2f + 0.7f * i / rows);
                RigSkinClip rc = carryRow
                    ? CharacterSkinExtractor.ReadCarryClip(host, preset, row, rigBones.Length)
                    : CharacterSkinExtractor.ReadClip(host, preset, row, rigBones.Length);

                string[] order = carryRow
                    ? CharacterSkinExtractor.CarryClipBoneOrder(host, preset, row)
                    : CharacterSkinExtractor.ClipBoneOrder(host, preset, row);
                for (int b = 0; b < order.Length; b++)
                    if (!string.Equals(order[b], rigBones[b].Id, StringComparison.Ordinal))
                        throw new InvalidOperationException(
                            $"Clip '{row}' packs bone {b} as '{order[b]}' and the skeleton has " +
                            $"'{rigBones[b].Id}'. The def stores INDICES, so a permuted clip would " +
                            "animate the right skeleton with the wrong limbs and never throw.");

                // A carry row is keyed as the sheets key it — the animation it rides plus its carry,
                // no power (idle_helm, walk_oars) — so a state asks for it by the name it already has.
                string state = carryRow ? new CharacterState(rc.Anim, null, rc.Carry).Key : rc.Anim;
                clips.Add(ToClip(rc, state, rigBones.Length, ref worstStepDeg, ref worstStepAt));
                totalFrames += rc.Frames;
            }

            // ---- the sign oracle, shared with the flipbook so both defs cannot disagree --------
            progress?.Invoke("turntable sign", 0.92f);
            bool azimuthCcw = CharacterMeshAssetBaker.MeasureFacetSign(host, preset, out string signReport);

            // ---- fill the def ------------------------------------------------------------------
            progress?.Invoke("def", 0.96f);
            CharacterSkinDef def = target != null ? target : ScriptableObject.CreateInstance<CharacterSkinDef>();

            def.Id = IdFor(preset);
            def.Preset = preset;

            // BOTH rigs are pinned. CharacterIso7 is Object.create(CharacterIso6): a body edit
            // changes this def's output without touching rig 7's bytes at all.
            def.SourceRigPath = CharacterSkinExtractor.ScriptPath;
            def.SourceRigRevision = host.EvaluateString($"String({CharacterSkinExtractor.GlobalName}.revision)");
            def.SourceRigSha256 = CharacterSkinExtractor.SourceSha256();
            def.BaseRigPath = CharacterPoseMeshExtractor.ScriptPath;
            def.BaseRigRevision = CharacterPoseMeshExtractor.Revision(host);
            def.BaseRigSha256 = CharacterPoseMeshExtractor.SourceSha256();

            def.CellW = bind.W;
            def.CellH = bind.H;
            def.PivotPx = new Vector2((float)bind.PivotX, (float)bind.PivotY);
            def.PxPerMetre = bind.PxPerMetre;
            def.ElevationDeg = (float)bind.DefaultElev;
            def.LightN = bind.LightN.ToVector3();
            def.Gain = (float)bind.Gain;
            def.Bias = (float)bind.Bias;
            def.Keyline = bind.Keyline;
            // A def refreshed in place may hold a rig 9 bake's tone rule and shading. Rig 7 draws by
            // its own rule, so a re-bake from rig 7 must put all four back rather than inherit them.
            def.ToneRule = ToneRule.Rig7;
            def.Form = 0f;
            def.FormMid = 0f;
            def.KeyScreen = default;
            def.AzimuthCounterClockwise = azimuthCcw;

            bool anyDither = false;
            foreach (RigMaterial m in shared) anyDither |= m.OrderedDither;
            def.StepMode = anyDither ? CharacterSkinDef.ShadeStep.OrderedDither
                                     : CharacterSkinDef.ShadeStep.HardThreshold;
            def.HardStepThreshold = 0.55f;

            def.Bayer16 = new float[16];
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 4; y++)
                    def.Bayer16[x * 4 + y] = (float)bind.Bayer[x, y];

            def.Materials = new CharacterSkinDef.Material[shared.Count];
            for (int m = 0; m < shared.Count; m++)
                def.Materials[m] = new CharacterSkinDef.Material
                {
                    Name = shared[m].Name,
                    Colors = shared[m].Ramp,
                    Offset = shared[m].Off,
                    Gain = (float)shared[m].Gain,
                    Bias = double.IsNaN(shared[m].Bias) ? float.NaN : (float)shared[m].Bias,
                    OrderedDither = shared[m].OrderedDither,
                    FixedIndex = shared[m].FixedIndex,
                };

            def.Bones = new CharacterSkinDef.Bone[rigBones.Length];
            for (int b = 0; b < rigBones.Length; b++)
                def.Bones[b] = new CharacterSkinDef.Bone
                {
                    Id = rigBones[b].Id,
                    Parent = rigBones[b].Parent < 0 ? CharacterSkinDef.NoBone : rigBones[b].Parent,
                    RestPosition = rigBones[b].RestPos.ToVector3(),
                    RestRotation = new Quaternion((float)rigBones[b].RestRx, (float)rigBones[b].RestRy,
                                                  (float)rigBones[b].RestRz, (float)rigBones[b].RestRw),
                    OwnsVertex = rigBones[b].OwnsVertex,
                };

            def.MaxInfluences = skin.MaxInfluences;
            def.Clips = clips.ToArray();

            // ⚠ LOAD-BEARING `??=`. MeshStates is the ADR 0041 per-state switch, and it is authored on
            // the COMMITTED asset, not here — refreshing the art must never move the owner's switch.
            // `??=` assigns only when Compose built this def from nothing, so a re-bake of the committed
            // fisher preserves whatever states are turned on. A plain `=` would switch the mesh back off
            // on the next art drop, and the only symptom would be the sprite quietly reappearing.
            def.MeshStates ??= Array.Empty<string>();

            def.BindMesh = built.Mesh;
            sw.Stop();

            long weightBytes = (long)built.Vertices * BoneWeightBytesPerVertex;
            long bindposeBytes = (long)rigBones.Length * BindposeBytesPerBone;
            int deforming = 0; foreach (RigBone b in rigBones) if (b.OwnsVertex) deforming++;

            return new SkinBake
            {
                Def = def,
                Bones = rigBones,
                Skin = skin,
                Bind = bind,
                Built = built,
                Tolerance = tol,
                TotalFrames = totalFrames,
                DeformingBones = deforming,
                WorstStepDegrees = worstStepDeg,
                WorstStepAt = worstStepAt,
                SignReport = signReport,
                BindGeometryBytes = built.BufferBytes,
                BoneWeightBytes = weightBytes,
                BindposeBytes = bindposeBytes,
                ClipBytes = (long)totalFrames * rigBones.Length * BoneKeyBytes,
                ComposeMilliseconds = sw.ElapsedMilliseconds,
            };
        }

        /// <summary>
        /// Bake one preset's skin into its committed def. Refreshes in place when the asset already
        /// exists (same guid, bind mesh replaced), creates it otherwise.
        ///
        /// <para>All the thinking is in <see cref="Compose"/>; this is the half that touches disk.</para>
        /// </summary>
        /// <param name="freshMeshStates">The <see cref="CharacterSkinDef.MeshStates"/> to write IF THIS
        /// CALL CREATES THE ASSET, and only then; each must name a clip the def carries. A refresh
        /// ignores it, so the committed switch is never moved by a bake. Null (the default) keeps the
        /// old rule: a fresh def draws nothing.</param>
        public static CharacterSkinDef Bake(string preset, Action<string, float> progress = null,
                                            string[] freshMeshStates = null)
        {
            if (string.IsNullOrEmpty(preset)) throw new ArgumentNullException(nameof(preset));

            string path = AssetPathFor(preset);
            EnsureFolder(AssetFolder);
            var existing = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
            bool created = existing == null;

            SkinBake bake;
            using (IRigScriptHost host = RigScriptHostFactory.Create())
            {
                // The live kit goes into the host first: ComposeV9 reads whichever kit its host holds,
                // and a host nobody loaded reads as rig 9.
                if (LiveRigIsV9) CharacterSkinExtractor.Load9ForSkins(host, LiveKit);   // with its clip add-ons
                bake = LiveRigIsV9 ? ComposeV9(host, preset, existing, progress)
                                   : Compose(host, preset, existing, progress);
                if (LiveKit == CharacterRigKit.Rig10)
                {
                    AppendSeatedHelms(host, bake.Def, bake.Bones, enable: false);
                    AppendRowStroke(host, bake.Def, bake.Bones, enable: false);
                }
            }

            CharacterSkinDef def = bake.Def;
            // The figure's real reach past its cell, every honest frame at every facing (the rig 10
            // intake, Phase B): the ashore overlay pads by it. Measured on what was just composed, so a
            // refresh measures the mesh and the clips it writes.
            def.ReachPx = CharacterSkinPose.MeasureReach(def);
            Debug.Log($"[char-skin] {preset} reach past the cell (px): left {def.ReachPx.x:F2}, " +
                      $"top {def.ReachPx.y:F2}, right {def.ReachPx.z:F2}, bottom {def.ReachPx.w:F2}");
            Debug.Log($"[char-skin] {preset} turntable sign:\n{bake.SignReport}");
            if (bake.FaceReport.Length > 0) Debug.Log($"[char-skin] {preset} face: {bake.FaceReport}");
            if (bake.InkReport.Length > 0) Debug.Log($"[char-skin] {preset} ink against {LiveKit?.Name ?? "the rig"}:\n{bake.InkReport}");

            // ⚠ CREATION ONLY, and before CreateAsset, so no file ever exists with the list empty. A
            // refresh must not reach this line with the states in hand: that is the `??=` rule in
            // Compose, kept.
            if (created && freshMeshStates != null)
                def.MeshStates = StatesWithClips(def, freshMeshStates);

            progress?.Invoke("write", 0.98f);

            // Sub-assets are REPLACED, never accumulated — a re-bake that only adds leaves the
            // previous bind mesh orphaned inside the file and the asset grows without bound.
            // Safe after Compose: def.BindMesh already points at the NEW mesh, so what is destroyed
            // here is only what nothing references any more.
            if (!created)
                foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (sub is Mesh old)
                    {
                        AssetDatabase.RemoveObjectFromAsset(old);
                        UnityEngine.Object.DestroyImmediate(old, allowDestroyingAssets: true);
                    }

            if (created) AssetDatabase.CreateAsset(def, path);
            AssetDatabase.AddObjectToAsset(def.BindMesh, def);
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path);

            Debug.Log(
                $"[char-skin] {(created ? "Created" : "Refreshed")} {path}\n" +
                $"  bind mesh {bake.Built.Faces} faces → {bake.Built.Triangles:N0} tris / " +
                $"{bake.Built.Vertices:N0} verts, max {bake.Skin.MaxInfluences} influences\n" +
                $"  {def.BoneCount} bones ({bake.DeformingBones} deforming), {def.Clips.Length} clips, " +
                $"{bake.TotalFrames} frames\n" +
                $"  bind {bake.BindBytes / 1024.0:N1} KB (geometry {bake.BindGeometryBytes / 1024.0:N1} + " +
                $"weights {bake.BoneWeightBytes / 1024.0:N1} + bindposes {bake.BindposeBytes / 1024.0:N1}), " +
                $"clips {bake.ClipBytes / 1024.0:N1} KB\n" +
                $"  TOTAL {bake.TotalBytes / 1024.0:N1} KB ({bake.TotalBytes / 1048576.0:F2} MB) against " +
                $"the flipbook's {FlipbookKilobytes / 1024.0:F1} MB — " +
                $"{FlipbookKilobytes * 1024.0 / Math.Max(1, bake.TotalBytes):F1}× smaller\n" +
                $"  {def.Materials.Length} materials of {CharacterSkinDef.MaxMaterials(def.ToneRule)} ramp slots: " +
                string.Join(", ", NamesOfDef(def.Materials)) + "\n" +
                $"  rig {def.SourceRigPath} rev {def.SourceRigRevision} sha {def.SourceRigSha256[..12]}…, " +
                $"base {def.BaseRigPath} rev {def.BaseRigRevision} sha {def.BaseRigSha256[..12]}…\n" +
                $"  azimuth {(def.AzimuthCounterClockwise ? "CCW (mapping negates)" : "CW")}, " +
                $"step {def.StepMode}, compose {bake.ComposeMilliseconds:N0} ms\n" +
                $"  worst adjacent-frame bone step {bake.WorstStepDegrees:F1}° ({bake.WorstStepAt}) — " +
                "THESE KEYS ARE DISCRETE SAMPLES, see CharacterSkinDef\n" +
                $"  usable = {def.IsUsable()}");

            if (!def.IsUsable())
                throw new InvalidOperationException($"Baked {path} is not usable — see the fields above.");
            return def;
        }

        // -------------------------------------------------------------------------------------

        /// <summary>
        /// Attach the bone weights and bindposes to a mesh the ordinary builder produced.
        ///
        /// <para><b>The bindposes come from the rig's <c>skeletonWorld</c>, and the local rest chain
        /// is proven to reproduce it first</b> (<see cref="CharacterSkinExtractor.AssertRestComposes"/>,
        /// measured at 1.3e-16 m). That matters because Unity forms each bone matrix as
        /// <c>bone.localToWorldMatrix * bindposes[i]</c>: the left half is composed from the LOCAL
        /// transforms this def stores, the right half from the world table. Two halves that disagree
        /// deform the character in the rest pose, identically in every clip, so no clip guard would
        /// ever localise it.</para>
        /// </summary>
        static void AttachSkin(Mesh mesh, RigSkinning skin, RigBone[] bones)
        {
            var weights = new BoneWeight[skin.CornerCount];
            for (int v = 0; v < skin.CornerCount; v++)
            {
                var bw = new BoneWeight();
                for (int j = 0; j < skin.Width; j++)
                {
                    int b = skin.Bone[v * skin.Width + j];
                    float w = (float)skin.Weight[v * skin.Width + j];

                    // Padding is bone −1 at weight 0. Unity has no "no bone": an out-of-range index
                    // is undefined behaviour, so padding is written as bone 0 at weight 0, which
                    // contributes nothing.
                    if (b < 0) { b = 0; w = 0f; }

                    if (j == 0) { bw.boneIndex0 = b; bw.weight0 = w; }
                    else if (j == 1) { bw.boneIndex1 = b; bw.weight1 = w; }
                    else if (j == 2) { bw.boneIndex2 = b; bw.weight2 = w; }
                    else throw new InvalidOperationException(
                        $"Corner {v} carries influence {j}; this path stores " +
                        $"{CharacterSkinDef.MaxBoneInfluences}. Refusing to drop it.");
                }
                weights[v] = bw;
            }

            var bindposes = new Matrix4x4[bones.Length];
            for (int b = 0; b < bones.Length; b++)
            {
                var pos = new Vector3((float)bones[b].WorldPos.X, (float)bones[b].WorldPos.Y,
                                      (float)bones[b].WorldPos.Z);
                var rot = new Quaternion((float)bones[b].WorldRx, (float)bones[b].WorldRy,
                                         (float)bones[b].WorldRz, (float)bones[b].WorldRw);
                bindposes[b] = Matrix4x4.TRS(pos, rot, Vector3.one).inverse;
            }

            mesh.boneWeights = weights;
            mesh.bindposes = bindposes;
        }

        /// <summary>
        /// Flatten one rig clip into the def's frame-major key table.
        ///
        /// <para>Reports the worst adjacent-frame rotation while it goes. On <c>walk</c> that reaches
        /// <b>178°</b> — the tube limbs carry an arbitrary axial roll whose reference flips as the
        /// limb swings through vertical, and 20 of walk's 315 adjacent bone-steps exceed 90°. The
        /// POSED MESH is right at every stored frame (the rig's own golden rule measures 4.02e-13 m
        /// across 56 rows), so this is not a defect — but it is the reason these keys must be played
        /// as DISCRETE SAMPLES. Interpolating between two keys a half-turn apart sweeps a limb
        /// through an orientation that is in no frame of the animation.</para>
        /// </summary>
        static CharacterSkinDef.SkinClip ToClip(RigSkinClip rc, string state, int boneCount,
                                                ref float worstDeg, ref string worstAt)
        {
            var keys = new CharacterSkinDef.BoneKey[rc.Frames * boneCount];
            for (int f = 0; f < rc.Frames; f++)
                for (int b = 0; b < boneCount; b++)
                {
                    int i = f * boneCount + b;
                    keys[i] = new CharacterSkinDef.BoneKey
                    {
                        Position = rc.Pos[i].ToVector3(),
                        Rotation = new Quaternion((float)rc.Rx[i], (float)rc.Ry[i],
                                                  (float)rc.Rz[i], (float)rc.Rw[i]),
                    };
                    if (f == 0) continue;
                    int p = (f - 1) * boneCount + b;
                    double dot = Math.Abs(rc.Rx[p] * rc.Rx[i] + rc.Ry[p] * rc.Ry[i]
                                        + rc.Rz[p] * rc.Rz[i] + rc.Rw[p] * rc.Rw[i]);
                    var deg = (float)(2 * Math.Acos(Math.Min(1, dot)) * 180 / Math.PI);
                    if (deg > worstDeg) { worstDeg = deg; worstAt = $"{state} bone {b} f{f - 1}→{f}"; }
                }

            return new CharacterSkinDef.SkinClip
            {
                Anim = rc.Anim,
                State = state,
                FramesPerSecond = (float)(1000.0 / Math.Max(1.0, rc.Ms)),
                Settle = rc.Settle,
                Loop = rc.Loop,
                FrameCount = rc.Frames,
                Keys = keys,
                ParkedParts = rc.Parked ?? Array.Empty<string>(),
                Mount = rc.Mount,
                Carry = rc.Carry,
                Power = rc.Power,
            };
        }

        /// <summary>A copy of <paramref name="states"/>, or a throw naming every state the def has no
        /// clip for, names twice, or leaves blank. <see cref="CharacterSkinDef.DrawsAsMesh"/> would
        /// otherwise switch on a state that <see cref="CharacterSkinStateMap.Resolve"/> can never land
        /// on, and the list would promise a pose the def cannot draw.</summary>
        public static string[] StatesWithClips(CharacterSkinDef def, string[] states)
        {
            if (states.Length == 0)
                throw new InvalidOperationException(
                    $"'{def.Id}': an empty state list draws nothing. Pass null to leave a fresh def off.");

            var bad = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string state in states)
            {
                if (string.IsNullOrEmpty(state)) bad.Add("(blank)");
                else if (!seen.Add(state)) bad.Add($"{state} (twice)");
                else if (!def.TryGetClip(state, out _)) bad.Add($"{state} (no clip)");
            }
            if (bad.Count > 0)
                throw new InvalidOperationException(
                    $"'{def.Id}' cannot switch on [{string.Join(", ", bad)}]; its clips are " +
                    $"[{string.Join(", ", ClipKeysOf(def))}].");
            return (string[])states.Clone();
        }

        static string[] ClipKeysOf(CharacterSkinDef def)
        {
            var keys = new string[def.Clips?.Length ?? 0];
            for (int i = 0; i < keys.Length; i++) keys[i] = def.Clips[i].StateKey;
            return keys;
        }

        static string[] NamesOfDef(CharacterSkinDef.Material[] mats)
        {
            var names = new string[mats.Length];
            for (int i = 0; i < mats.Length; i++) names[i] = mats[i].Name;
            return names;
        }

        static string[] NamesOf(IReadOnlyList<RigMaterial> mats)
        {
            var names = new string[mats.Count];
            for (int i = 0; i < mats.Count; i++) names[i] = mats[i].Name;
            return names;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }
}
