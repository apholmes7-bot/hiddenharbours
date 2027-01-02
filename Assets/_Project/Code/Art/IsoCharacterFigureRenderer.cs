using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The player as ONE skinned mesh in the facet pass (ADR 0044 d).</b> A CPU-skinned
    /// <c>MeshRenderer</c> wearing the same <c>HHHullFacet</c> pass the hull does, parented under the
    /// hull's posed mesh child so it inherits heading, rock and heave for free — the same shape as
    /// <see cref="IsoFacetPropRenderer"/>, which is an oar or an outboard by the same argument.
    ///
    /// <para><b>Why that parenting IS the deck occlusion.</b> The facet pass builds a RendererList
    /// filtered by LightMode, so everything wearing the facet material is drawn into the same
    /// off-screen MRT against the same private depth buffer, <c>ZWrite On / ZTest LEqual</c>. A figure
    /// standing behind a wheelhouse is therefore hidden by it PER PIXEL, for nothing — no discard, no
    /// second occlusion path, no shader change. The hull's twelve-slot
    /// <c>DeckOccupants</c> publication goes on exactly as before, fed by <c>DeckRiderVisual</c> and
    /// by nobody else: it is what splits the hull's id for the SPRITE path and for the keyline
    /// resolve, and this renderer consumes it without ever claiming a slot of its own.</para>
    ///
    /// <para><b>⚠ IT NEVER REGISTERS AS A HULL.</b> <see cref="IsoFacetHullRenderer"/> registers
    /// itself in <see cref="IsoFacetHullRegistry"/> from <c>OnEnable</c>, unconditionally, and a hull
    /// spends an id plus a twelve-wide fore block out of the 255 the whole fleet shares. A figure
    /// spends neither: configuring her registers NOTHING, and <see cref="IsoFacetHullRegistry.Count"/>
    /// never moves for her. There is a test that says so.</para>
    ///
    /// <para><b>ASHORE — and only through <see cref="EnterAshore"/> — she takes ONE figure id</b>
    /// (<see cref="IsoFacetHullRegistry.RegisterPlayerFigure"/> for a player,
    /// <see cref="IsoFacetHullRegistry.RegisterFigure"/> for the cast: <see cref="IsCastFigure"/>,
    /// ADR 0056). A single, never from the fore-block stack, so it can never be a recycled fore block
    /// nor become one; never the shared overflow id 255. A player's comes from the player reserve no
    /// hull can take; a cast figure's is REFUSED at exhaustion, in which case
    /// <see cref="EnterAshore"/> returns false and the caller keeps her sprite. Holding it raises <see cref="IsoFacetHullRegistry.FigureCount"/>, which is
    /// what opens the facet gate with no hull in the frame. With her id she carries what a hull
    /// carries for herself: a frame that stands in for the posed mesh child (the iso rotation and the
    /// mirror scale), the depth bias and shear at her own root, and a cell-sized overlay quad at the
    /// sort of the sprite she replaces. Nothing in a shipped scene calls it yet (ADR 0044, ashore
    /// PR 1): the switch and the presenter are the next PR's.</para>
    ///
    /// <para><b>⚠ ABOARD SHE IS INKED AS HULL GEOMETRY, with no keyline between her and the deck.</b>
    /// She writes the hull's own <c>_HullId</c>, exactly as a prop does, so the resolve inks her
    /// against the sea and the sky but not against the boat she is standing on. The registry CAN now
    /// hand out a single id safely — the ashore path is exactly that — but an id of her own aboard
    /// would also need an overlay of her own inside the hull's sort, which is a picture decision, not
    /// a bookkeeping one. Aboard is unchanged by the ashore path; that debt is still owed.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class IsoCharacterFigureRenderer : MonoBehaviour
    {
        private CharacterSkinDef _def;
        private Material _facetMaterial;
        private Texture2D _rampTex, _darkRampTex;
        private MeshRenderer _meshRenderer;
        private MeshFilter _meshFilter;
        private Transform _meshChild;
        private Mesh _posedMesh;
        private IsoFacetHullRenderer _hull;
        private MaterialPropertyBlock _props;

        // Ashore only (EnterAshore → LeaveAshore). _figureId 0 ⇔ not ashore.
        private int _figureId;
        private Renderer _sortSource;
        private Transform _ashoreFrame;
        private Transform _overlayChild;
        private MeshRenderer _overlayRenderer;
        private SortingGroup _overlaySortingGroup;
        private Mesh _overlayQuad;
        private Material _overlayMaterial;
        private readonly Vector3[] _overlayCorners = new Vector3[4];
        private float _heldReachMetres;   // the held prop's pad on every side of the overlay (ADR 0053)
        // Each holder's own claim on that pad (a carried rod and a fish in the other hand), so one
        // giving its room back never takes the other's: the pad is the largest claim.
        private readonly float[] _heldReachClaims = new float[HeldReachClaimants];

        // Bind-mesh sources, read once. The posed mesh is written into every frame the pose changes.
        private Vector3[] _srcVerts, _srcNorms, _outVerts, _outNorms;
        private BoneWeight[] _weights;
        private Matrix4x4[] _bindposes, _world, _skin;

        // Rig 9's face, look and ink (character PR 2a). Null / zero on a def that carries none of them,
        // which then draws exactly as it did before them.
        private int[] _faceStarts, _faceCounts;   // the bind mesh's faces as vertex runs: the Newell normals
        private Texture2D _stepRampTex;           // every ramp one step down: the rig's edge drop
        private Vector4 _faceUniform;             // (eyes, brows, mouth, 0): the one group per slot drawn
        private double _lookYaw, _lookPitch;      // the turn sampled on the last beat, as the rig rounds it
        private double _drawnYaw, _drawnPitch;    // ... and the turn the posed mesh carries
        private int _gaze;
        private bool _inkApplied, _inkJoined;

        // Rig 10's smooth normal (the rig 10 intake, Phase B). Null on a def whose mesh carries none.
        private int[] _smoothFaces;               // the faces that carry one, as indices into _faceStarts
        private Vector3[] _smoothBind;            // ... each one's normal in the bind frame
        private Vector4[] _marks;                 // UV2 as posed: xyz the posed smooth normal, w the flags

        // stateKey -> the fenced frame map for that clip, built once at Configure.
        private readonly Dictionary<string, int[]> _honestFrames = new Dictionary<string, int[]>();
        private readonly List<string> _fenceReport = new List<string>();

        public bool IsConfigured => _def != null && _posedMesh != null;

        // Every submesh's triangle list, joined once at Configure (topology never moves under skinning),
        // and a counter bumped on every re-skin: what a cast silhouette reads (MeshFigureCastSilhouette).
        private int[] _triangles;
        private RowingPoseSolver.FootPlant _plant;
        private WalkCycle _walk;
        private bool _walkPosed;
        private SpriteRenderer _leftPool, _rightPool;
        private Sprite _sole;
        private Texture2D _contact;
        internal bool OnFloor => _plant.Active;
        internal Vector2 FloorOffset => new Vector2(_ashoreStep.x, _ashoreStep.y * IsoGround.GroundDepthScale);
        private int _poseVersion;

        /// <summary>Bumped every time the posed mesh is re-skinned (and at Configure). A reader that
        /// traced the pose at one version need not trace it again until this moves.</summary>
        public int PoseVersion => _poseVersion;

        /// <summary>
        /// The pose as it is drawn: the posed vertices in <see cref="FacetTransform"/>'s local space and
        /// the joined triangle list. ⚠ The arrays are this renderer's own buffers, handed out to avoid a
        /// copy per frame (rule 7): READ ONLY. False before Configure.
        /// </summary>
        public bool TryGetPosedGeometry(out Vector3[] vertices, out int[] triangles)
        {
            vertices = _outVerts;
            triangles = _triangles;
            return IsConfigured && _outVerts != null && _triangles != null && _meshChild != null;
        }

        /// <summary>The clip key drawn on the last <see cref="SetPose"/>, or null.</summary>
        public string DrawnStateKey { get; private set; }

        /// <summary>The clip frame ASKED for on the last <see cref="SetPose"/>.</summary>
        public int RequestedFrame { get; private set; } = -1;

        /// <summary>The clip frame actually DRAWN — the same as <see cref="RequestedFrame"/> unless the
        /// fence held an earlier one.</summary>
        public int DrawnFrame { get; private set; } = -1;

        /// <summary>True when the last <see cref="SetPose"/> asked for a poisoned frame and got an
        /// honest one instead.</summary>
        public bool LastFrameWasFenced => RequestedFrame >= 0 && DrawnFrame != RequestedFrame;

        /// <summary>One line per clip that lost frames to the fence, for the PR body and the tests.
        /// Empty when every frame of every clip is honest.</summary>
        public IReadOnlyList<string> FenceReport => _fenceReport;

        public bool Visible
        {
            get => _meshRenderer != null && _meshRenderer.enabled;
            set
            {
                if (!value) _walk?.Reset();
                if (_meshRenderer != null) _meshRenderer.enabled = value;
                if (_overlayRenderer != null) _overlayRenderer.enabled = value;
                if (_leftPool) _leftPool.enabled = _rightPool.enabled = value && OnFloor;
                SyncInk();
                // The pixel look's hand-in, on the call, as LateUpdate does it: a figure shown after her own
                // LateUpdate (a presenter at order 100) or before it (a capture on the call) would otherwise draw
                // one frame at full size. Play mode only, as LateUpdate is: edit mode hands nothing in.
                if (Application.isPlaying && isActiveAndEnabled) IsoFacetFigureTarget.Sync(_facetMaterial, Visible, SeaDepthExempt());
            }
        }

        /// <summary>The hull this figure is riding, or null ashore. Read from the parent chain, not
        /// bound, because a hull re-skinned under her feet is a NEW component.</summary>
        public IsoFacetHullRenderer Hull => _hull;

        /// <summary>True while she holds a figure id and draws with no hull (<see cref="EnterAshore"/>).</summary>
        public bool IsAshore => _figureId != 0;

        private static readonly List<IsoCharacterFigureRenderer> s_wornFigures = new List<IsoCharacterFigureRenderer>(4);
        [System.NonSerialized] private Transform _wearer;

        /// <summary>
        /// <b>Whose figure this is</b> when it is drawn outside his own hierarchy. Aboard, the hull draws him:
        /// his figure hangs under the hull's posed mesh, a sibling of his body, so a search of his own
        /// children (the headlamp's, which must follow his drawn head in an open boat) cannot find it.
        /// The presenter that builds the figure names the body it belongs to; null for a figure that lives
        /// under its owner (every NPC, his ashore figure).
        /// </summary>
        public Transform Wearer
        {
            get => _wearer;
            set
            {
                _wearer = value;
                if (value == null) s_wornFigures.Remove(this);
                else if (!s_wornFigures.Contains(this)) s_wornFigures.Add(this);
            }
        }

        /// <summary>Every live figure with a <see cref="Wearer"/>. Read-only; destroyed figures leave it.</summary>
        public static IReadOnlyList<IsoCharacterFigureRenderer> WornFigures => s_wornFigures;

        /// <summary>Her facet id ashore, in [1, 254]; 0 when not ashore.</summary>
        public int FigureId => _figureId;

        /// <summary>
        /// <b>Whose ashore id she asks for</b> (ADR 0056). A member of the CAST (set by
        /// <see cref="CharacterFigurePresenter"/>, the only presenter that builds cast figures) queues
        /// for a general single with the fleet, and can be refused when the harbour has spent the pool.
        /// Anything else — the player's own presenter, and a co-op friend's — asks the PLAYER RESERVE
        /// first, which no hull or cast figure can ever be handed, so a player ashore is never refused.
        ///
        /// <para>The default is the player's on purpose: the player's presenter lives in the Player
        /// module and calls only the public <see cref="EnterAshore"/>, whose signature and behaviour
        /// for it are unchanged; the cast's lives here and says so. Read only at the ask, never per
        /// frame. Changing it while ashore changes nothing until her next arrival.</para>
        /// </summary>
        internal bool IsCastFigure { get; set; }

        /// <summary>Her overlay quad ashore — the renderer that competes with sprites — or null.</summary>
        public MeshRenderer AshoreOverlay => _overlayRenderer;

        /// <summary>
        /// <b>What a figure does between its clip's keys</b> (rig 9 README §4 and §5): where it looks and
        /// whether it is mid-blink. Handed to <see cref="SetPose(string, int, in Life)"/> by the presenter,
        /// which owns the clock, the figure's identity and the switches; the default is no look and no
        /// blink, which draws exactly the clip.
        /// </summary>
        public struct Life
        {
            public ClipPropSurface PropSurface;
            /// <summary>True when <see cref="Target"/> names something to look at.</summary>
            public bool HasTarget;

            /// <summary>The point looked at, in the figure's OWN frame (rig metres, rig axes: +x right,
            /// +y forward, +z up, the feet at the origin), unrocked — <see cref="TryFigureGround"/> puts a
            /// world point there.</summary>
            public Vector3 Target;

            /// <summary>Turn the neck and head (<see cref="GameConfig.CharacterHeadLook"/>).</summary>
            public bool HeadLook;

            /// <summary>Let the open eyes finish the turn (<see cref="GameConfig.CharacterEyeLook"/>).</summary>
            public bool EyeLook;

            /// <summary>The blink's eyes group at this moment (<see cref="CharacterFigureBlink.EyesAt"/>),
            /// or <see cref="CharacterSkinDef.NoFaceGroup"/> between blinks.</summary>
            public int BlinkEyes;

            /// <summary>True when the figure is at the oars and <see cref="Row"/> holds where his hands,
            /// hips and feet must be: the frame is solved onto them after the clip and the look
            /// (<see cref="RowingPoseSolver"/>).</summary>
            public bool Rowing;

            /// <summary>The rowing targets, in the figure's own frame (see <see cref="Target"/>).</summary>
            public RowingPoseSolver.Targets Row;

            /// <summary>True while the pose is blended FROM the pose captured by
            /// <see cref="CaptureBlendSource"/> (a helm taken or left, <see cref="HelmTransition"/>): the
            /// finished frame, solve included, is drawn at <see cref="BlendWeight"/> of the way from it.</summary>
            public bool Blend;

            /// <summary>0 draws the captured pose, 1 the frame asked for (<see cref="FigurePoseBlend"/>).</summary>
            public float BlendWeight;

            /// <summary>Fraction towards the next honest pose for a continuously scrubbed hand motion.</summary>
            public float FrameFraction;
            public float? DeckWeight;
        }

        /// <summary>
        /// Keep the pose drawn RIGHT NOW as the source of a blend (<see cref="Life.Blend"/>). False before
        /// the figure has drawn anything, when there is nothing to blend from.
        /// </summary>
        public bool CaptureBlendSource()
        {
            if (!_hasDrawnPose || _drawnWorld == null || _blendFrom == null) return false;
            System.Array.Copy(_drawnWorld, _blendFrom, _drawnWorld.Length);
            return true;
        }

        /// <summary>True on a re-skin that was blended (the last <see cref="SetPose(string, int, in Life)"/>
        /// that re-posed the mesh drew a blend).</summary>
        public bool DrawnBlending => _drawnBlending;

        /// <summary>The weight the drawn blend was posed at (1 when not blending).</summary>
        public float DrawnBlendWeight => _drawnBlendWeight;

        /// <summary>A bone's figure-space matrix as last DRAWN (after the solve and any blend). False before
        /// the first pose or for a bone out of range. Tests read it for continuity.</summary>
        public bool TryDrawnBone(int bone, out Matrix4x4 world)
        {
            world = default;
            if (!_hasDrawnPose || _drawnWorld == null || bone < 0 || bone >= _drawnWorld.Length) return false;
            world = _drawnWorld[bone];
            return true;
        }

        // The pose last drawn, the captured blend source, and the blend's output (all bone-count long,
        // allocated with _world in Configure, so a blend costs no allocation).
        private Matrix4x4[] _drawnWorld, _blendFrom, _blendOut;
        private bool _hasDrawnPose;
        private float _deckWeight = 1f, _frameFraction;
        private bool _drawnBlending;
        private float _drawnBlendWeight = 1f;

        /// <summary>The last rowing solve's result (default when the figure is not rowing).</summary>
        public RowingPoseSolver.Result DrawnRowing => _drawnRowResult;

        /// <summary>The face drawn by the last <see cref="SetPose(string, int, in Life)"/>: the group id
        /// (1-based into <see cref="CharacterSkinDef.FaceGroups"/>) per slot — x eyes, y brows, z mouth.
        /// All zero on a def with no face.</summary>
        public Vector3Int DrawnFace => new Vector3Int((int)_faceUniform.x, (int)_faceUniform.y, (int)_faceUniform.z);

        /// <summary>The look's yaw the posed mesh carries, degrees (0 with no look).</summary>
        public double DrawnLookYaw => _drawnYaw;

        /// <summary>The look's pitch the posed mesh carries, degrees (0 with no look).</summary>
        public double DrawnLookPitch => _drawnPitch;

        /// <summary>The gaze the last beat sampled: <see cref="CharacterFigureLook.GazeOpen"/>,
        /// <see cref="CharacterFigureLook.GazeLeft"/> or <see cref="CharacterFigureLook.GazeRight"/>.</summary>
        public int DrawnGaze => _gaze;

        /// <summary>The head's mid point the snap rounds, in the figure's frame, and whether it snaps
        /// (w = 1): what the facet shader's head snap reads.</summary>
        public Vector4 HeadSnapPoint { get; private set; }

        /// <summary>The head bone's local frame for things worn on the head (+y forward out of the face,
        /// +z up through the crown, measured on the fisher rig): <see cref="HeadMidLocal"/> plus an offset
        /// gives a point on the head in that frame, and these place it in the figure's frame from the same
        /// pose <see cref="HeadSnapPoint"/> was taken from. Valid while <see cref="HeadSnapPoint"/>'s w is 1.</summary>
        public Vector3 HeadMidLocal => _def != null ? _def.HeadMid : Vector3.zero;

        /// <summary>A head-local point (see <see cref="HeadMidLocal"/>) in the figure's frame.</summary>
        public Vector3 HeadLocalToFigure(Vector3 headLocal) =>
            _def != null && _world != null ? _world[_def.LookHeadBone].MultiplyPoint3x4(headLocal) : Vector3.zero;

        /// <summary>A head-local direction in the figure's frame (look turns included).</summary>
        public Vector3 HeadDirectionToFigure(Vector3 headLocal) =>
            _def != null && _world != null ? _world[_def.LookHeadBone].MultiplyVector(headLocal) : Vector3.zero;

        // ---- held props (ADR 0053): what a prop mounted on her socket needs, read-only ----------------

        /// <summary>The skin this figure draws, or null before <see cref="Configure"/>.</summary>
        public CharacterSkinDef SkinDef => _def;

        /// <summary>Her posed facet child: the frame her posed vertices and every bone point are in
        /// (aboard under the hull's posed mesh, ashore under her own frame). A held prop is parented
        /// here. Null before <see cref="Configure"/>.</summary>
        public Transform FacetTransform => _meshChild;

        /// <summary>Her facet renderer, whose per-frame property block (the dither origin, the depth
        /// shear and the id) a held prop copies. Null before <see cref="Configure"/>.</summary>
        public MeshRenderer FacetRenderer => _meshRenderer;

        /// <summary>
        /// A bone's point in her facet frame on the frame drawn by the last <see cref="SetPose"/> (look
        /// turn included): for a mount bone, the socket. False before any pose or for a bone out of range.
        /// Allocation-free.
        /// </summary>
        public bool TryBonePoint(int bone, out Vector3 point)
        {
            point = Vector3.zero;
            if (_def == null || _world == null || DrawnFrame < 0 || bone < 0 || bone >= _world.Length) return false;
            point = _world[bone].MultiplyPoint3x4(Vector3.zero);
            return true;
        }

        /// <summary>
        /// A bone's point and attitude in her facet frame on the frame drawn (see <see cref="TryBonePoint"/>):
        /// for a mount that carries its own attitude, such as the rig's slung-rod <c>back</c> socket, whose
        /// +y is the rod's axis. False before any pose or for a bone out of range. Allocation-free.
        /// </summary>
        public bool TryBoneFrame(int bone, out Vector3 point, out Quaternion rotation)
        {
            rotation = Quaternion.identity;
            if (!TryBonePoint(bone, out point)) return false;
            Matrix4x4 m = _world[bone];
            Vector3 up = m.MultiplyVector(Vector3.up), forward = m.MultiplyVector(Vector3.forward);
            if (up.sqrMagnitude < 1e-12f || forward.sqrMagnitude < 1e-12f) return false;
            rotation = Quaternion.LookRotation(forward, up);
            return true;
        }

        /// <summary>True while this figure is inked by the rig's own rules
        /// (<see cref="GameConfig.MeshFigureKeyline"/> on and a def that <see cref="CharacterSkinDef.HasInk"/>).</summary>
        public bool InkLive => _inkApplied;

        public void Configure(CharacterSkinDef def)
        {
            _def = def ?? throw new ArgumentNullException(nameof(def));
            if (!def.IsUsable())
                throw new InvalidOperationException(
                    $"CharacterSkinDef '{def.Id}' is not usable — it carries no bind mesh, no bones or " +
                    "no clips. Re-bake it (Tools ▸ Hidden Harbours ▸ Bake character SKIN).");

            Teardown(keepDef: true);
            _hull = GetComponentInParent<IsoFacetHullRenderer>();

            ReadBindMesh(def, def.BindMesh);
            BuildFenceMaps(def);
            BuildRampTextures(def);
            BuildMaterial(def);
            BuildChild();

            DrawnStateKey = null;
            RequestedFrame = DrawnFrame = -1;
            _lookYaw = _lookPitch = _drawnYaw = _drawnPitch = 0d;
            _gaze = CharacterFigureLook.GazeOpen;
            SyncInk();
        }

        /// <summary>
        /// <b>Paint this figure from other ramps</b> (character PR 2b, ADR 0051): the builder's colours
        /// for the player's recipe, one ramp per material in the def's order, each exactly as long as
        /// the def's own. Only colour moves: the mesh, the bones, the clips, the tones and the ink stay
        /// the def's, so this rebuilds and rebinds the ramp textures, on a change and never per frame.
        /// Throws on ramps that are not the def's shape; the builder refuses those before they get here.
        /// </summary>
        public void Recolour(Color32[][] colours)
        {
            if (!IsConfigured)
                throw new InvalidOperationException("Recolour before Configure: there is no def to paint.");
            if (colours == null) throw new ArgumentNullException(nameof(colours));
            if (colours.Length != _def.Materials.Length)
                throw new ArgumentException(
                    $"{colours.Length} ramps for '{_def.Id}', which paints {_def.Materials.Length} materials.",
                    nameof(colours));

            var copy = new Color32[colours.Length][];
            for (int m = 0; m < colours.Length; m++)
            {
                int want = _def.Materials[m].Colors != null ? _def.Materials[m].Colors.Length : 0;
                if (colours[m] == null || colours[m].Length != want)
                    throw new ArgumentException(
                        $"Material {m} ('{_def.Materials[m].Name}') of '{_def.Id}' takes {want} colours, not " +
                        $"{(colours[m] == null ? "none" : colours[m].Length.ToString())}.", nameof(colours));
                copy[m] = (Color32[])colours[m].Clone();
            }
            RepaintWardrobe(copy);
            Recoloured = true;
        }

        /// <summary>Paint this figure from its def's own ramps again: the body as baked.</summary>
        public void ResetColours()
        {
            if (!IsConfigured || !Recoloured) return;
            RepaintWardrobe(null);
            Recoloured = false;
        }

        /// <summary>True while the figure draws ramps other than its def's (<see cref="Recolour"/>).</summary>
        public bool Recoloured { get; private set; }

        /// <summary>The ramps drawn, material by material. The textures cannot be read back once
        /// uploaded, so a test reads these.</summary>
        internal Color32[][] ShownRamps { get; private set; }

        private void Repaint(Color32[][] ramps, int paletteRow = -1)
        {
            DestroyRampTextures();
            if (paletteRow >= 0) UsePalette(ramps, paletteRow);
            else BuildRampTextures(_def, ramps);
            SetPaletteRows(_inkApplied);
            _facetMaterial.SetTexture(IsoFacetShaderIds.RampTex, _rampTex);
            _facetMaterial.SetTexture(IsoFacetShaderIds.DarkRampTex, _inkApplied ? _stepRampTex : _darkRampTex);
        }

        // ---------------------------------------------------------------- the bind mesh

        private void ReadBindMesh(CharacterSkinDef def, Mesh bind)
        {
            _srcVerts = bind.vertices;
            _srcNorms = bind.normals;
            if (_srcNorms == null || _srcNorms.Length != _srcVerts.Length)
            {
                bind.RecalculateNormals();
                _srcNorms = bind.normals;
            }
            _weights = bind.boneWeights;
            if (_attire == null) _bindposes = bind.bindposes;

            int bones = def.Bones.Length;
            if (_bindposes == null || _bindposes.Length < bones)
                throw new InvalidOperationException(
                    $"CharacterSkinDef '{def.Id}' has {bones} bones and " +
                    $"{(_bindposes == null ? 0 : _bindposes.Length)} bindposes on its bind mesh.");

            _outVerts = (Vector3[])_srcVerts.Clone();   // the bind pose until the first SetPose
            _outNorms = new Vector3[_srcVerts.Length];
            if (_attire == null) // All three binds share the same pose buffers and joints.
            {
                _world = new Matrix4x4[bones];
                _drawnWorld = new Matrix4x4[bones];
                _blendFrom = new Matrix4x4[bones];
                _blendOut = new Matrix4x4[bones];
                _hasDrawnPose = false;
                _drawnBlending = false;
                _drawnBlendWeight = 1f;
                _skin = new Matrix4x4[bones];
                // The skin's own torso, measured once from its bind mesh: the arms are kept out of it.
                _rowSolver = new RowingPoseSolver(def.Bones, RowingBodyVolume.Of(def));
                _walk = new WalkCycle(def, _rowSolver, _world);
                _walkPosed = false;
                _drawnRowing = false;
            }

            // ONE mesh, written into every frame — MarkDynamic so the driver keeps it in a buffer it
            // expects to be rewritten. The topology and every UV channel are copied once, here: only
            // positions and normals move under skinning, and re-uploading the material ids and the
            // triangle list 30 times a second would be the whole cost of the feature (rule 7).
            _posedMesh = new Mesh
            {
                name = "HHCharacterSkinPosed",
                hideFlags = HideFlags.HideAndDontSave,
                indexFormat = bind.indexFormat,
            };
            _posedMesh.MarkDynamic();
            _posedMesh.vertices = _srcVerts;
            _posedMesh.normals = _srcNorms;
            CopyUv(bind, 0); CopyUv(bind, 1); CopyUv(bind, 2); CopyUv(bind, 3);
            _posedMesh.subMeshCount = bind.subMeshCount;
            int triCount = 0;
            for (int s = 0; s < bind.subMeshCount; s++) triCount += (int)bind.GetIndexCount(s);
            _triangles = new int[triCount];
            triCount = 0;
            for (int s = 0; s < bind.subMeshCount; s++)
            {
                int[] tris = bind.GetTriangles(s);
                _posedMesh.SetTriangles(tris, s, false);
                System.Array.Copy(tris, 0, _triangles, triCount, tris.Length);
                triCount += tris.Length;
            }
            _poseVersion++;
            _posedMesh.bounds = bind.bounds;

            ReadFaceRuns(def, bind);
            ReadSmoothNormals(bind);
        }

        /// <summary>
        /// <b>Rig 9's faces as vertex runs, for the rig's own normal.</b> A def with the face mechanism
        /// culls each face as the rig does, by its <c>toward</c>, and the facet shader decides that per
        /// VERTEX: so every corner of a face must carry the face's one normal, or a face whose corners
        /// ride two bones (a hem) would be culled at some corners and drawn at others. The posed Newell
        /// normal (<see cref="CharacterSkinPose.NewellNormals"/>) is that normal, and it is the one the
        /// rig shades by. A def without the face keeps the skinned normals it always had.
        /// </summary>
        private void ReadFaceRuns(CharacterSkinDef def, Mesh bind)
        {
            _faceStarts = _faceCounts = null;
            if (!def.HasFace) return;
            if (!CharacterSkinPose.TryFaceRuns(bind.triangles, _srcVerts.Length, out _faceStarts, out _faceCounts))
                throw new InvalidOperationException(
                    $"CharacterSkinDef '{def.Id}' carries rig 9's face, but its bind mesh is not one fan of " +
                    "consecutive vertices per face, so its faces cannot be culled whole. Re-bake it.");
        }

        /// <summary>
        /// <b>Rig 10's smooth normals</b> (the rig 10 intake, Phase B). On a rig 10 figure UV2's xyz is
        /// each face's smooth normal in the bind frame, zero on a face with none. The rig's paint culls a
        /// face on its own normal and lights it on this one, so every re-skin poses it
        /// (<see cref="CharacterSkinPose.PoseSmoothNormals"/>) for the facet shader to light by, and the
        /// cull keeps the Newell normal. Read only on a def with the face, whose faces are known runs;
        /// any other def lights each face by its own normal, as before.
        /// </summary>
        private void ReadSmoothNormals(Mesh bind)
        {
            _smoothFaces = null;
            _smoothBind = null;
            _marks = null;
            if (_faceStarts == null) return;
            bind.GetUVs(IsoFacetFigureShaderIds.SmoothNormalUvChannel, s_Uv);
            if (s_Uv.Count != _srcVerts.Length) return;

            int smooth = 0;
            foreach (int s in _faceStarts)
                if (HasSmoothNormal(s_Uv[s])) smooth++;
            if (smooth == 0) return;

            _smoothFaces = new int[smooth];
            _smoothBind = new Vector3[smooth];
            for (int f = 0, i = 0; f < _faceStarts.Length; f++)
            {
                Vector4 m = s_Uv[_faceStarts[f]];
                if (!HasSmoothNormal(m)) continue;
                _smoothFaces[i] = f;
                _smoothBind[i++] = new Vector3(m.x, m.y, m.z);
            }
            _marks = s_Uv.ToArray();
        }

        private static bool HasSmoothNormal(Vector4 m) => m.x != 0f || m.y != 0f || m.z != 0f;

        private static readonly List<Vector4> s_Uv = new List<Vector4>();

        private void CopyUv(Mesh bind, int channel)
        {
            bind.GetUVs(channel, s_Uv);
            if (s_Uv.Count > 0) _posedMesh.SetUVs(channel, s_Uv);
        }

        // ---------------------------------------------------------------- the fence

        /// <summary>
        /// Build every clip's honest-frame map once, at Configure, and record which clips lost
        /// frames. Doing it here rather than per-frame is what lets the pose step be a single array
        /// lookup, and it is what makes the fenced span a FACT the PR body can quote rather than a
        /// behaviour somebody has to catch in the act.
        /// </summary>
        private void BuildFenceMaps(CharacterSkinDef def)
        {
            _honestFrames.Clear();
            _fenceReport.Clear();
            int bones = def.Bones.Length;

            foreach (CharacterSkinDef.SkinClip clip in def.Clips)
            {
                int[] map = CharacterSkinPose.BuildHonestFrameMap(
                    clip, bones, CharacterSkinPose.FenceMetres, out int fenced);
                _honestFrames[clip.StateKey] = map;
                if (fenced <= 0) continue;

                _fenceReport.Add($"{clip.StateKey}: {fenced}/{clip.FrameCount} frames fenced " +
                                 $"({FencedSpans(map)})");
            }
        }

        /// <summary>The fenced frames as readable spans ("14-19, 33") — the form the PR body wants.</summary>
        private static string FencedSpans(int[] map)
        {
            var sb = new System.Text.StringBuilder();
            int runStart = -1;
            for (int f = 0; f <= map.Length; f++)
            {
                bool fenced = f < map.Length && map[f] != f;
                if (fenced && runStart < 0) runStart = f;
                else if (!fenced && runStart >= 0)
                {
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(runStart);
                    if (f - 1 > runStart) sb.Append('-').Append(f - 1);
                    runStart = -1;
                }
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- material

        private void BuildRampTextures(CharacterSkinDef def) => BuildRampTextures(def, RampsOf(def, null));

        /// <summary>
        /// The ramps the figure draws, one per material it can show: <paramref name="colours"/>' when
        /// given (a recolour), else the def's own. A material with no colours is drawn in the keyline,
        /// as it always has been.
        /// </summary>
        private Color32[][] RampsOf(CharacterSkinDef def, Color32[][] colours)
        {
            int count = Mathf.Min(ActiveMaterials.Length, CharacterSkinDef.MaxMaterials(def.ToneRule));
            var ramps = new Color32[count][];
            for (int m = 0; m < count; m++)
            {
                Color32[] c = colours != null ? colours[m] : ActiveMaterials[m].Colors;
                ramps[m] = c != null && c.Length > 0 ? c : new[] { def.Keyline };
            }
            return ramps;
        }

        private void BuildRampTextures(CharacterSkinDef def, Color32[][] ramps)
        {
            int count = ramps.Length;
            int maxLen = 1;
            for (int m = 0; m < count; m++)
                maxLen = Mathf.Max(maxLen, ramps[m].Length);

            ShownRamps = ramps;
            _rampTex = MakeRampTexture("HHCharRampTex", maxLen, count);
            _darkRampTex = MakeRampTexture("HHCharDarkRampTex", maxLen, count);

            Color32[][] dark = IsoFacetMath.BuildDarkenedRamps(ramps);

            for (int m = 0; m < count; m++)
                for (int i = 0; i < maxLen; i++)
                {
                    int k = Mathf.Min(i, ramps[m].Length - 1);
                    _rampTex.SetPixel(i, m, ramps[m][k]);
                    _darkRampTex.SetPixel(i, m, dark[m][k]);
                }
            _rampTex.Apply(false, true);
            _darkRampTex.Apply(false, true);

            if (!def.HasInk) return;

            // THE RIG'S EDGE DROP, as a ramp: across a depth break the farther pixel shows its ramp ONE
            // step down, and step 0 stays (paint: `if (drop && !fixed && step > 0) step--`). A fixed
            // material is a one-colour ramp shown at step 0, so it needs no case of its own. Bound as
            // _DarkRampTex while the ink is live (SyncInk), in place of the hull's two-step RINDEX ramp.
            _stepRampTex = MakeRampTexture("HHCharStepRampTex", maxLen, count);
            for (int m = 0; m < count; m++)
                for (int i = 0; i < maxLen; i++)
                {
                    int k = Mathf.Min(i, ramps[m].Length - 1);
                    _stepRampTex.SetPixel(i, m, ramps[m][Mathf.Max(0, k - 1)]);
                }
            _stepRampTex.Apply(false, true);
        }

        private static Texture2D MakeRampTexture(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false, false)
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

        /// <summary>
        /// The figure's own facet material, written property for property the way
        /// <see cref="IsoFacetHullRenderer"/> and <see cref="IsoFacetPropRenderer"/> write theirs.
        ///
        /// <para><b>Why this is duplicated rather than shared.</b> Extracting the hull's builder would
        /// be the tidier code and the worse trade for THIS pull request, whose acceptance includes a
        /// byte-identical hull plate: a pure move that turns out not to be pure costs the editor slot
        /// and the fleet. It is held to one authority by a test instead —
        /// <c>TheFigureMaterialMatchesAHullConfiguredFromTheSameSetup</c> compares every property a
        /// facet material carries. Extract it when the hull is not also being plated.</para>
        ///
        /// <para><b>⚠ Rig 7's per-material gain and bias are still NOT written.</b> A rig 7 def
        /// carries a <c>Gain</c>/<c>Bias</c> per material; the facet shader's default variant has one
        /// global pair. That single mismatch is the largest term in rig 7's measured 43–57% fidelity
        /// gap (53.61% of it) and it is the shader look pass's to close, not this one's. A
        /// <see cref="ToneRule.V9"/> def gets its own, per material, through the <c>HH_FIGURE</c>
        /// variant (<see cref="ApplyToneRule"/>).</para>
        /// </summary>
        private void BuildMaterial(CharacterSkinDef def)
        {
            var facetShader = Shader.Find("HiddenHarbours/IsoFacet");
            if (facetShader == null)
                throw new InvalidOperationException(
                    "IsoFacet shader not found — see the shader compile-guard test.");

            _facetMaterial = new Material(facetShader) { hideFlags = HideFlags.HideAndDontSave };
            _facetMaterial.SetTexture(IsoFacetShaderIds.RampTex, _rampTex);
            _facetMaterial.SetTexture(IsoFacetShaderIds.DarkRampTex, _darkRampTex);
            _facetMaterial.SetVector(IsoFacetShaderIds.LightN, IsoFacetMath.ShaderLightVector(LightOf(def)));
            _facetMaterial.SetFloat(IsoFacetShaderIds.Gain, def.Gain);
            _facetMaterial.SetFloat(IsoFacetShaderIds.Bias, def.Bias);
            _facetMaterial.SetColor(IsoFacetShaderIds.KeyColor, ((Color)def.Keyline).linear);
            // ⚠️ The dither is indexed from world position in the HULL-CELL frame. A figure phased on
            // her own cell would carry a dither grid that slid across the deck she stands on, which is
            // the ADR 0022 crawl in the one place the eye is always looking. Hers is overwritten from
            // the hull every frame in WriteHullProperties; this is the ashore/no-hull value.
            _facetMaterial.SetVector(IsoFacetShaderIds.PivotPx, def.PivotPx);
            _facetMaterial.SetFloat(IsoFacetShaderIds.PixelsPerMetre, def.PxPerMetre);

            var meta = new Vector4[CharacterSkinDef.RampSlots];
            int count = Mathf.Min(ActiveMaterials.Length, CharacterSkinDef.RampSlots);
            for (int m = 0; m < count; m++)
            {
                Color32[] c = ActiveMaterials[m].Colors;
                meta[m] = new Vector4(c != null && c.Length > 0 ? c.Length : 1, ActiveMaterials[m].Offset, 1f, 0);
            }
            _facetMaterial.SetVectorArray(IsoFacetShaderIds.RampMeta, meta);

            // BAYER[x&3][y&3]: row index is X, exactly as the rig holds it.
            var rows = new Vector4[4];
            for (int x = 0; x < 4; x++)
                rows[x] = new Vector4(def.Bayer16[x * 4 + 0], def.Bayer16[x * 4 + 1],
                                      def.Bayer16[x * 4 + 2], def.Bayer16[x * 4 + 3]);
            _facetMaterial.SetVectorArray(IsoFacetShaderIds.Bayer, rows);

            ApplyToneRule(def);
        }

        /// <summary>What <c>_LN</c> carries before <see cref="IsoFacetMath.ShaderLightVector"/>: rig 7's
        /// <c>LightN</c>, or v9's folded key (<see cref="IsoFacetFigureTone.FoldLight"/>). Both are in
        /// the same screen basis and neither is turned by the elevation: the tilt is the transform's
        /// <c>HullRotation(0, e)</c>.</summary>
        private static Vector3 LightOf(CharacterSkinDef def) =>
            def.ToneRule == ToneRule.V9 ? IsoFacetFigureTone.FoldLight(def.KeyScreen, def.Form) : def.LightN;

        /// <summary>
        /// <b>The tone rule, on this figure's OWN material.</b> V9 turns the <c>HH_FIGURE</c> variant on
        /// and writes its two tables and rig 9's face constants (the cull by role, the floor, the rest
        /// face; the per-draw face and head follow every pose); rig 7 turns it off, which on a material
        /// built fresh by every
        /// <see cref="Configure"/> is the state it already has, said out loud as the hull's
        /// <c>ApplyCutawayKeyword</c> says its own. The keyword is <c>_local</c>, so it is set on the
        /// instance and never through <c>Shader.EnableKeyword</c>, which does not reach it.
        ///
        /// <para>Both tables are written at their full <see cref="CharacterSkinDef.V9RampSlots"/> every
        /// time, because Unity fixes an array's size at its first set. An unused slot is a one-colour
        /// ramp with a zero gain and bias. The rig 7 uniforms written above stay on a v9 material and
        /// its variant reads none of them but <c>_LN</c>, which <see cref="LightOf"/> already folded. So
        /// a v9 figure is no longer a hull's twin, on purpose:
        /// <c>TheFigureMaterialMatchesAHullConfiguredFromTheSameSetup</c> holds rig 7.</para>
        /// </summary>
        private void ApplyToneRule(CharacterSkinDef def)
        {
            if (def.ToneRule != ToneRule.V9)
            {
                _facetMaterial.DisableKeyword(IsoFacetFigureShaderIds.FigureKeyword);
                return;
            }
            _facetMaterial.EnableKeyword(IsoFacetFigureShaderIds.FigureKeyword);

            var meta = new Vector4[CharacterSkinDef.V9RampSlots];
            var tone = new Vector4[CharacterSkinDef.V9RampSlots];
            int count = Mathf.Min(ActiveMaterials.Length, CharacterSkinDef.V9RampSlots);
            for (int m = 0; m < meta.Length; m++)
            {
                if (m >= count)
                {
                    meta[m] = new Vector4(1f, 0f, 0f, 0f);
                    tone[m] = Vector4.zero;
                    continue;
                }
                CharacterSkinDef.Material mat = ActiveMaterials[m];
                Color32[] c = mat.Colors;
                float gain = def.Gain * mat.Gain;
                float bias = IsoFacetFigureTone.FoldBias(gain, mat.BiasOr(def.Bias), def.Form, def.FormMid);
                meta[m] = new Vector4(c != null && c.Length > 0 ? c.Length : 1, mat.Offset, mat.ToneLo, mat.ToneHi);
                tone[m] = new Vector4(gain, bias, 0f, 0f);
            }
            _facetMaterial.SetVectorArray(IsoFacetFigureShaderIds.RampMetaFigure, meta);
            _facetMaterial.SetVectorArray(IsoFacetFigureShaderIds.RampToneFigure, tone);

            // Rig 9's face: the cull by role and the floor every face culls at, and whether this def
            // carries the face at all (y). A v9 def baked before the face writes y = 0, and the shader
            // then gates, culls and snaps nothing: it draws exactly as it did. z is rig 10's mark
            // floor: its point marks also cull by their own turn band (UV1.w); 0 on every rig 9 def.
            // w is 1 while the mesh carries rig 10's smooth normals (UV2), which then light each face
            // they belong to; 0 on every rig 9 def, whose faces light by their own normals.
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureFaceMinT, def.FaceMinToward);
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureFaceParams,
                                     new Vector4(def.FaceCullFloor, def.HasFace ? 1f : 0f,
                                                 def.HasFace ? def.FaceMarkAzFloor : 0f,
                                                 _smoothFaces != null ? 1f : 0f));
            _faceUniform = Vector4.zero;
            if (def.HasFace && def.RestFace != null && def.RestFace.Length == CharacterSkinDef.FaceSlots)
                _faceUniform = new Vector4(def.RestFace[0], def.RestFace[1], def.RestFace[2], 0f);
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureFace, _faceUniform);
            HeadSnapPoint = Vector4.zero;
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureHead, HeadSnapPoint);
            _facetMaterial.SetFloat(IsoFacetFigureShaderIds.FigureInkOn, 0f);
            _inkApplied = false;
            _waterOn = false;
            _waterLine = 0f;
            _waterVector = _waterTint = _waterLook = Vector4.zero;
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureWater, Vector4.zero);
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureWaterTint, Vector4.zero);
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureWaterLook, Vector4.zero);
        }

        private bool _waterOn;
        private float _waterLine;
        private Vector4 _waterVector, _waterTint, _waterLook;

        /// <summary>True while the sea cuts this figure (<see cref="SetWaterline"/>).</summary>
        public bool WaterlineOn => _waterOn;

        /// <summary>The live waterline's height in the figure's frame (m), or 0 while there is none.</summary>
        public float WaterlineMetres => _waterLine;

        /// <summary>
        /// <b>The sea on him</b> (ADR 0061): hide every part of the figure below
        /// <paramref name="metres"/>, measured up from the figure's ground plane in its own frame.
        /// Off draws him whole. Written to the material only when it changes, so a figure standing in
        /// still water costs nothing per frame. Only a v9 figure (the <c>HH_FIGURE</c> variant) reads it.
        /// This overload is the hard cut: no foam, nothing drawn under the line.
        /// </summary>
        public void SetWaterline(bool on, float metres) => SetWaterline(on, metres, default);

        /// <summary>
        /// <see cref="SetWaterline(bool, float)"/> with its look: <paramref name="look"/> says whether
        /// the part under the line is drawn tinted and dimmed toward the sea or hidden, and how tall
        /// and pale the foam band over the line is. The default look is the hard cut.
        /// </summary>
        public void SetWaterline(bool on, float metres, in FigureWaterLook look)
        {
            if (_facetMaterial == null) return;
            if (!on || float.IsNaN(metres) || float.IsInfinity(metres)) { on = false; metres = 0f; }
            Vector4 water = on ? new Vector4(1f, metres, Mathf.Max(0f, look.FoamMetres), Mathf.Clamp01(look.Foam)) : Vector4.zero;
            Vector4 tint = on ? new Vector4(look.Tint.r, look.Tint.g, look.Tint.b, Mathf.Clamp01(look.TintAmount)) : Vector4.zero;
            Vector4 shown = on ? new Vector4(Mathf.Clamp01(look.Dim), look.ShowsUnderwater ? 1f : 0f, 0f, 0f) : Vector4.zero;
            if (on == _waterOn && metres == _waterLine && water == _waterVector && tint == _waterTint && shown == _waterLook) return;
            _waterOn = on;
            _waterLine = metres;
            _waterVector = water;
            _waterTint = tint;
            _waterLook = shown;
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureWater, water);
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureWaterTint, tint);
            _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureWaterLook, shown);
        }

        private void BuildChild()
        {
            var go = new GameObject("FacetFigure") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            _meshFilter = go.AddComponent<MeshFilter>();
            _meshFilter.sharedMesh = _posedMesh;
            _meshRenderer = go.AddComponent<MeshRenderer>();
            _meshRenderer.sharedMaterial = _facetMaterial;
            _meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
            _meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            _meshRenderer.allowOcclusionWhenDynamic = false;
            _meshChild = go.transform;
        }

        // ---------------------------------------------------------------- posing

        /// <summary>
        /// Draw one frame of one clip. <b>Steps — it never blends.</b> The frame asked for is passed
        /// through the clip's fence map first, so a poisoned frame draws the last honest pose and
        /// <see cref="LastFrameWasFenced"/> says so.
        ///
        /// <para>Re-posing to the same (clip, frame) is free: the skin and the upload are both
        /// skipped. That matters because the clock holds a frame for its whole interval, so most
        /// render frames are repeats.</para>
        /// </summary>
        public bool SetPose(string stateKey, int frame) => SetPose(stateKey, frame, default);

        /// <summary>
        /// <see cref="SetPose(string, int)"/> with the figure's <see cref="Life"/>: the look and the
        /// blink, rig 9 README §4 and §5. Steps exactly as the plain call does, and a default
        /// <paramref name="life"/> draws exactly what it draws.
        ///
        /// <list type="bullet">
        /// <item><b>The look is sampled on the clip's BEAT</b> — a new clip or a new frame asked for — and
        /// held between beats, so a figure re-skins at its clip's rate however its target moves (rule 7).
        /// It is the rig's <c>lookAt</c> on the frame shown, unturned and unrocked
        /// (<see cref="CharacterSkinPose.LookAtFrame"/>), and the turn goes onto the neck and head
        /// locals after the clip and before the rock (<see cref="CharacterSkinPose.ApplyTurn"/>). The
        /// mesh is re-skinned only when the frame or the rounded turn changed.</item>
        /// <item><b>The face is composed every call</b> — the frame's own groups, then the gaze, then
        /// the blink (<see cref="CharacterFigureFace.Compose"/>) — and reaches the shader as one
        /// uniform, so a blink never re-skins and never costs a second draw call.</item>
        /// <item><b>The head snap</b>'s point, the head's mid point after the turn, is taken on every
        /// re-skin.</item>
        /// <item><b>Rig 10's smooth normals</b> are posed on every re-skin and uploaded in UV2, which the
        /// facet shader lights each such face by (<see cref="CharacterSkinPose.PoseSmoothNormals"/>).</item>
        /// </list>
        /// </summary>
        public bool SetPose(string stateKey, int frame, in Life life) =>
            PoseFigure(stateKey, ref frame, life, false, 0d);

        /// <summary>Ordinary ashore movement only. Set yaw first. Returns the chosen
        /// distance frame to the presenter for footfalls and contacts.</summary>
        public bool SetLocomotionPose(string stateKey, ref int frame, in Life life, double now) =>
            PoseFigure(stateKey, ref frame, life, true, now);

        private bool PoseFigure(string stateKey, ref int frame, in Life life, bool locomotion, double now)
        {
            if (!IsConfigured || string.IsNullOrEmpty(stateKey)) return false;
            if (!_def.TryGetClip(stateKey, out CharacterSkinDef.SkinClip clip)) return false;
            if (clip.FrameCount <= 0) return false;

            bool walking = locomotion && IsAshore && _walk != null && _walk.Advance(stateKey, clip.FrameCount,
                IsoGround.ToGround(transform.position) + _ashoreStep, _meshChild.localRotation, now, ref frame);
            if (!locomotion || !IsAshore) _walk?.Reset();

            frame = Mathf.Clamp(frame, 0, clip.FrameCount - 1);
            int drawn = _honestFrames.TryGetValue(stateKey, out int[] map) && frame < map.Length
                        ? map[frame] : frame;

            float weight = life.DeckWeight ?? 1f;
            // Never interpolate through a fenced key or beyond the last frame.
            float fraction = drawn == frame && frame + 1 < clip.FrameCount &&
                             (map == null || map[frame + 1] == frame + 1) ? life.FrameFraction : 0f;
            bool sameClip = DrawnStateKey == stateKey && weight == _deckWeight && fraction == _frameFraction;
            _frameFraction = fraction;
            _deckWeight = weight;
            bool composed = false;
            if (!sameClip || RequestedFrame != frame) composed = SampleLook(clip, drawn, life);

            bool dance = stateKey == "danceLead" || stateKey == "danceFollow";
            dance &= IsAshore && _rowSolver != null && _rowSolver.IsUsable;
            // The station itself may walk, and the renderer snaps it to the
            // pixel grid. Plant in that drawn space, independent of both.
            Vector2 ground = _ashoreStep;
            if (dance || walking)
            {
                var root = FigurePixelGrid.SnapDrawnRoot(transform.position, GameServices.FigurePixelTarget,
                    GameServices.WorldUnitsPerRenderedPixel);
                ground += new Vector2(root.x, root.y / IsoGround.GroundDepthScale);
            }
            bool stepping = dance && (!_plant.Active || _lastStep != ground || _lastFacing != _meshChild.localRotation);
            if (!dance && _plant.Active)
            {
                _plant = default;
                if (_leftPool) _leftPool.enabled = _rightPool.enabled = false;
                stepping = true;
            }
            bool rowing = life.Rowing && _rowSolver != null && _rowSolver.IsUsable;
            var surface = life.PropSurface;
            bool tableMoved = surface.DrinkRestState != _drawnSurface.DrinkRestState ||
                              surface.SetDownAt != _drawnSurface.SetDownAt || surface.RiseMetres != _drawnSurface.RiseMetres;
            bool rowMoved = rowing != _drawnRowing || (rowing && RowTargetsMoved(in life.Row, in _drawnRow));
            // A helm blend re-poses every call it runs, and once more on the call it ends, so the last
            // blended frame is never left standing.
            bool blending = life.Blend && life.BlendWeight < 1f && _blendFrom != null;
            bool moveFeet = walking != _walkPosed || (walking &&
                (_walk.Settling || _lastStep != ground || _lastFacing != _meshChild.localRotation));
            if (moveFeet || stepping || !sameClip || DrawnFrame != drawn || _lookYaw != _drawnYaw || _lookPitch != _drawnPitch || rowMoved
                || tableMoved || blending || _drawnBlending)
            {
                if (!composed) CharacterSkinPose.ComposeWorld(clip, drawn, _def.Bones, _world, _deckWeight, _frameFraction);
                if (_lookYaw != 0d || _lookPitch != 0d)
                {
                    var limits = CharacterFigureLook.Limits.Of(_def);
                    CharacterSkinPose.ApplyTurn(
                        clip, drawn, _def.Bones, _world,
                        _def.LookNeckBone, CharacterFigureLook.TurnOf(_lookYaw, _lookPitch, _def.LookSplitNeck, limits),
                        _def.LookHeadBone, CharacterFigureLook.TurnOf(_lookYaw, _lookPitch, _def.LookSplitHead, limits), _frameFraction);
                }
                // At the oars: sat on the thwart, feet braced, hands on the handles. After the clip and
                // the look, before the skin; the composition the skin reads is the solved one.
                _drawnRowResult = rowing ? _rowSolver.Solve(_world, in life.Row) : default;
                _drawnRowing = rowing;
                _drawnRow = rowing ? life.Row : default;
                // Taking or leaving a helm: the finished frame, solve and all, drawn part of the way from
                // the pose captured when the hop came (HelmTransition). Last, so the blend sees exactly
                // what would otherwise be drawn.
                if (blending)
                {
                    FigurePoseBlend.BlendLocal(_blendFrom, _world, _def.Bones, life.BlendWeight, _blendOut);
                    System.Array.Copy(_blendOut, _world, _world.Length);
                }
                if (dance)
                {
                    _lastStep = ground;
                    _lastFacing = _meshChild.localRotation;
                    int beat = frame * 6 / clip.FrameCount;
                    _rowSolver.PlantStep(_world, _lastStep, _lastFacing, beat, ref _plant);
                }
                if (walking)
                {
                    _lastStep = ground;
                    _lastFacing = _meshChild.localRotation;
                    _walk.Solve(_rowSolver, _world, ground);
                }
                _walkPosed = walking;
                _drawnSurface = surface;
                if (surface.TryDrinkAt(_def, stateKey, drawn, out _, out var grip, out bool reach) && reach)
                    _rowSolver.ReachRightTool(_world, grip.Position);
                _drawnBlending = blending;
                _drawnBlendWeight = blending ? life.BlendWeight : 1f;
                System.Array.Copy(_world, _drawnWorld, _world.Length);
                _hasDrawnPose = true;
                CharacterSkinPose.FinishSkin(_world, _bindposes, _skin);
                CharacterSkinPose.Skin(_skin, _weights, _srcVerts, _srcNorms, _outVerts, _outNorms);
                if (_faceStarts != null)
                    CharacterSkinPose.NewellNormals(_faceStarts, _faceCounts, _outVerts, _outNorms);
                if (_smoothFaces != null)
                {
                    CharacterSkinPose.PoseSmoothNormals(_smoothFaces, _smoothBind, _faceStarts, _faceCounts,
                                                        _skin, _weights, _marks);
                    _posedMesh.SetUVs(IsoFacetFigureShaderIds.SmoothNormalUvChannel, _marks);
                }
                _posedMesh.vertices = _outVerts;
                _posedMesh.normals = _outNorms;
                _posedMesh.RecalculateBounds();
                if (stepping || dance) ApplyAshoreGroundOffset();
                _poseVersion++;

                if (_def.HasHeadSnap)
                {
                    Vector3 h = CharacterSkinPose.HeadPoint(_def, _world);
                    HeadSnapPoint = new Vector4(h.x, h.y, h.z, 1f);
                    _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureHead, HeadSnapPoint);
                }

                DrawnStateKey = stateKey;
                DrawnFrame = drawn;
                _drawnYaw = _lookYaw;
                _drawnPitch = _lookPitch;
            }
            RequestedFrame = frame;

            if (_def.HasFace)
            {
                CharacterFigureFace.Compose(_def, clip, drawn, _gaze, life.BlinkEyes,
                                            out int eyes, out int brows, out int mouth);
                if (eyes != (int)_faceUniform.x || brows != (int)_faceUniform.y || mouth != (int)_faceUniform.z)
                {
                    _faceUniform = new Vector4(eyes, brows, mouth, 0f);
                    _facetMaterial.SetVector(IsoFacetFigureShaderIds.FigureFace, _faceUniform);
                }
            }
            return true;
        }

        // The rowing solve (RowingPoseSolver), bound to the skin's bones in ReadBindMesh, and the
        // targets the drawn mesh was solved onto.
        private ClipPropSurface _drawnSurface;
        private RowingPoseSolver _rowSolver;
        private bool _drawnRowing;
        private RowingPoseSolver.Targets _drawnRow;
        private RowingPoseSolver.Result _drawnRowResult;

        /// <summary>
        /// True when the rowing targets moved far enough since the drawn solve to show: any point by more
        /// than half a pixel, or the layback by more than half a pixel's arc at a metre (the shoulders sit
        /// well inside that), or a hand taking hold or letting go. Below that the mesh is not re-skinned
        /// (rule 7): the oars move every frame, the picture only when a pixel would.
        /// </summary>
        private bool RowTargetsMoved(in RowingPoseSolver.Targets now, in RowingPoseSolver.Targets drawn)
        {
            float half = 0.5f / Mathf.Max(1f, _def.PxPerMetre);
            float halfSqr = half * half;
            if (now.HasGripLeft != drawn.HasGripLeft || now.HasGripRight != drawn.HasGripRight) return true;
            if ((now.GripLeft - drawn.GripLeft).sqrMagnitude > halfSqr) return true;
            if ((now.GripRight - drawn.GripRight).sqrMagnitude > halfSqr) return true;
            if ((now.Pelvis - drawn.Pelvis).sqrMagnitude > halfSqr) return true;
            if ((now.BraceLeft - drawn.BraceLeft).sqrMagnitude > halfSqr) return true;
            if ((now.BraceRight - drawn.BraceRight).sqrMagnitude > halfSqr) return true;
            if (Mathf.Abs(now.LaybackDegrees - drawn.LaybackDegrees) * Mathf.Deg2Rad > half) return true;
            if (Mathf.Abs(now.RestLeanDegrees - drawn.RestLeanDegrees) * Mathf.Deg2Rad > half) return true;
            if (now.ThighRest != drawn.ThighRest) return true;
            return now.ReachLeanMaxDegrees != drawn.ReachLeanMaxDegrees
                   || now.BodyClearanceMeters != drawn.BodyClearanceMeters
                   || now.BodyClearLeanMaxDegrees != drawn.BodyClearLeanMaxDegrees
                   || now.BodyClearTwistMaxDegrees != drawn.BodyClearTwistMaxDegrees;
        }

        /// <summary>
        /// One beat's look: the rig's <c>lookAt</c> on the frame about to be shown, or no turn and the
        /// clip's own eyes when there is nothing to look at, the def carries no look, or both switches
        /// are off. With the head's turn off the head takes no share, so the eyes alone lead (the rig's
        /// <c>lookAt</c> with share 0). True when it left <see cref="_world"/> holding the frame's
        /// unturned composition, which the re-skin then reuses.
        /// </summary>
        private bool SampleLook(in CharacterSkinDef.SkinClip clip, int drawn, in Life life)
        {
            _lookYaw = _lookPitch = 0d;
            _gaze = CharacterFigureLook.GazeOpen;
            if (!_def.HasLook || !life.HasTarget || !(life.HeadLook || life.EyeLook)) return false;

            CharacterSkinPose.ComposeWorld(clip, drawn, _def.Bones, _world, _deckWeight, _frameFraction);
            CharacterFigureLook.Result r = CharacterSkinPose.LookAtFrame(
                _def, _world, life.Target, life.HeadLook ? _def.LookHeadShare : 0d);
            if (life.HeadLook)
            {
                _lookYaw = r.Yaw;
                _lookPitch = r.Pitch;
            }
            if (life.EyeLook) _gaze = r.Gaze;
            return true;
        }

        /// <summary>
        /// <b>A world point on this figure's own ground</b>, in its frame (rig metres; z = 0): the point
        /// of the figure's ground plane that projects to <paramref name="world"/>'s screen position,
        /// solved through the facet child's placement (heading, facing, rock and heave included). A
        /// look target is a point on the screen plane with no depth of its own, so this TAKES IT TO
        /// STAND ON THE FIGURE'S GROUND: a player on a quay beside a moored skipper is read at the deck's
        /// height. False before <see cref="Configure"/>, or for a ground plane seen edge-on.
        /// </summary>
        public bool TryFigureGround(Vector3 world, out Vector3 ground)
        {
            ground = default;
            if (_meshChild == null) return false;
            Matrix4x4 m = _meshChild.localToWorldMatrix;
            double a = m.m00, b = m.m01, c = m.m10, d = m.m11;
            double det = a * d - b * c;
            if (!(Math.Abs(det) > 1e-9)) return false;
            double dx = world.x - m.m03, dy = world.y - m.m13;
            ground = new Vector3((float)((d * dx - b * dy) / det), (float)((a * dy - c * dx) / det), 0f);
            return true;
        }

        private void LateUpdate()
        {
            // OnDisable releases the id without touching a hierarchy Unity is still deactivating.
            // If the figure survives, finish the hand-over once callbacks have unwound.
            if (!IsAshore) LeaveAshore();
            if (IsAshore) WriteAshoreProperties();
            else WriteHullProperties();
            SyncInk();
            IsoFacetFigureTarget.Sync(_facetMaterial, Visible, SeaDepthExempt());   // the figure pixel look; OFF: nothing
        }

        /// <summary>
        /// <b>Is the sea's depth kept off this figure this frame?</b> Only an ashore figure with no waterline
        /// (<see cref="FigureWater.Dry"/>) standing <see cref="GameConfig.FigureDeckClearanceMetres"/> or more
        /// above the still water, behind <see cref="GameConfig.FigureDryIgnoresSeaDepth"/>
        /// (<see cref="CharacterFigureWaterline.IgnoresSeaDepth"/>). A rider aboard a hull is drawn and occluded
        /// by the hull and is never exempt; any figure the sea is on keeps its line exactly as before. Reads
        /// the on-foot depth only when it can matter (the look ON, ashore, dry).
        /// </summary>
        private bool SeaDepthExempt()
        {
            if (!IsAshore || _waterOn) return false;
            GameConfig config = GameServices.Config;
            bool gateOn = config != null && config.FigureDryIgnoresSeaDepth;
            if (!gateOn || !GameServices.FigurePixelTarget) return false;
            float depth = StandableSurfaces.OnFootDepthNow(transform.position);
            return CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, depth, true, config.FigureDeckClearanceMetres);
        }

        /// <summary>
        /// <b>How high this figure ashore stands above the still water in the hulls' depth</b>
        /// (<see cref="CharacterFigureWaterline.DeckStandingHeight"/>, behind
        /// <see cref="GameConfig.FigureDryStandsAtDeckHeight"/>): her real height over the water when she is
        /// dry and clear of it, capped at <see cref="GameConfig.FigureDeckStandingMaxMetres"/>; 0 aboard, with a
        /// waterline on her, or with the switch off, exactly as before.
        /// </summary>
        private float DeckStandingHeight()
        {
            if (!IsAshore || _waterOn) return 0f;
            GameConfig config = GameServices.Config;
            if (config == null || !config.FigureDryStandsAtDeckHeight) return 0f;
            float depth = StandableSurfaces.OnFootDepthNow(transform.position);
            return CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, depth, true,
                                                               config.FigureDeckClearanceMetres,
                                                               config.FigureDeckStandingMaxMetres);
        }

        // ---------------------------------------------------------------- the rig's ink

        /// <summary>
        /// <b>The rig's own ink, read live</b> (<see cref="GameConfig.MeshFigureKeyline"/>). On, for a def
        /// that <see cref="CharacterSkinDef.HasInk"/>: the facet pass draws this figure's dark target
        /// from the one-step ramp and flags its pixels (dark alpha 0), and the figure joins
        /// <see cref="IsoFacetFigureInk"/>, which tells the resolve to ink flagged pixels by the rig's
        /// rules. Off, or a def without the ink: the RINDEX ramp and alpha 1, the hull's rules, exactly
        /// the picture before PR 2a. Two property writes when the switch flips; nothing otherwise.
        /// A def whose rig draws no keyline unless asked (<see cref="CharacterSkinDef.KeylineDefault"/>
        /// off: rig 10, owner ruling K4) is inked without its ring
        /// (<see cref="IsoFacetFigureShaderIds.InkWithoutRing"/>): the rig's edge, and no keyline.
        /// </summary>
        private void SyncInk()
        {
            bool on = _def != null && _def.HasInk && _facetMaterial != null && _stepRampTex != null &&
                      GameServices.MeshFigureKeyline;
            if (on != _inkApplied && _facetMaterial != null)
            {
                _facetMaterial.SetTexture(IsoFacetShaderIds.DarkRampTex, on ? _stepRampTex : _darkRampTex);
                _facetMaterial.SetFloat(IsoFacetFigureShaderIds.FigureInkOn,
                                        !on ? 0f
                                        : _def.KeylineDefault ? IsoFacetFigureShaderIds.InkWithRing
                                        : IsoFacetFigureShaderIds.InkWithoutRing);
                SetPaletteRows(on);
                _inkApplied = on;
            }

            bool join = on && isActiveAndEnabled && Visible;
            if (join == _inkJoined) return;
            _inkJoined = join;
            if (join) IsoFacetFigureInk.Join(this, _def.Edge, _def.KeylineMix);
            else IsoFacetFigureInk.Leave(this);
        }

        // ---------------------------------------------------------------- ashore

        /// <summary>
        /// <b>Draw her with no hull under her.</b> Takes one figure id, stands a frame in for the
        /// hull's posed mesh child, and builds a cell-sized overlay quad that copies
        /// <paramref name="sortSource"/>'s sorting layer and order every frame. Returns false — and
        /// changes nothing — when she is not configured, when she is standing on a hull (aboard is the
        /// hull's frame, not this one), or when the registry refuses the id at exhaustion; the caller
        /// keeps her sprite in every one of those cases.
        ///
        /// <para>Calling it again while ashore only re-points the sort source. Re-configuring,
        /// disabling or destroying her leaves ashore and gives the id back.</para>
        ///
        /// <para>⚠️ The caller hides the sprite and owns the frame order: this copies the source's
        /// sort in <c>LateUpdate</c>, and a source re-sorted later in the same frame is one frame
        /// stale. Boarding must <see cref="LeaveAshore"/> BEFORE she is parented under a hull.</para>
        /// </summary>
        public bool EnterAshore(Renderer sortSource)
        {
            if (sortSource == null) throw new ArgumentNullException(nameof(sortSource));
            if (!IsConfigured || !gameObject.activeInHierarchy) return false;
            if (IsAshore)
            {
                _sortSource = sortSource;
                WriteAshoreProperties();
                return true;
            }
            if (GetComponentInParent<IsoFacetHullRenderer>() != null) return false;

            LeaveAshore(); // finish any deferred cleanup before building another frame

            // Find the shader BEFORE taking an id, so a missing import cannot leak one.
            var overlayShader = Shader.Find("HiddenHarbours/IsoFacetOverlay");
            if (overlayShader == null)
                throw new InvalidOperationException(
                    "IsoFacetOverlay shader not found — see the shader compile-guard test.");

            // ADR 0056: a player's figure takes a reserved id the fleet can never spend; the cast
            // queues with the fleet for a general one.
            int id = IsCastFigure ? IsoFacetHullRegistry.RegisterFigure()
                                  : IsoFacetHullRegistry.RegisterPlayerFigure();
            if (id == 0) return false;

            _figureId = id;
            _sortSource = sortSource;
            _hull = null;
            BuildAshoreFrame();
            BuildAshoreOverlay(overlayShader);
            WriteAshoreProperties();
            return true;
        }

        /// <summary>
        /// Give the figure id back, put the facet child back where <see cref="Configure"/> built it
        /// and destroy the frame and the overlay. An inactive hierarchy keeps its frame until the
        /// next pose or re-entry, so Unity can finish deactivation without a parenting change.
        /// A no-op when not ashore, so it never clears an aboard figure's hull properties.
        /// </summary>
        public void LeaveAshore()
        {
            if (!IsAshore && _ashoreFrame == null && _overlayChild == null) return;

            ReleaseAshoreId();
            if (!gameObject.activeInHierarchy) return;

            if (_meshChild != null && _meshChild.parent != transform)
            {
                _meshChild.SetParent(transform, false);
                _meshChild.localPosition = Vector3.zero;
                _meshChild.localRotation = Quaternion.identity;
                _meshChild.localScale = Vector3.one;
            }
            DestroyAshoreObjects();
        }

        private void ReleaseAshoreId()
        {
            if (!IsAshore && _ashoreFrame == null && _overlayChild == null) return;
            if (_figureId != 0) IsoFacetHullRegistry.UnregisterFigure(_figureId);
            _figureId = 0;
            _sortSource = null;
            if (_meshRenderer != null) _meshRenderer.SetPropertyBlock(null);
            _props?.Clear();
            if (_overlayRenderer != null) _overlayRenderer.enabled = false;
        }

        private void DestroyAshoreObjects()
        {
            _plant = default;
            _walk?.Reset();
            if (_leftPool) _leftPool.sprite = null;
            if (_rightPool) _rightPool.sprite = null;
            if (_sole) DestroySafely(_sole);
            if (_contact) DestroySafely(_contact);
            _leftPool = _rightPool = null;
            if (_overlayChild != null) DestroySafely(_overlayChild.gameObject);
            if (_ashoreFrame != null) DestroySafely(_ashoreFrame.gameObject);
            if (_overlayQuad != null) DestroySafely(_overlayQuad);
            if (_overlayMaterial != null) DestroySafely(_overlayMaterial);
            _overlayChild = null;
            _overlayRenderer = null;
            _overlaySortingGroup = null;
            _ashoreFrame = null;
            _overlayQuad = null;
            _overlayMaterial = null;
        }

        /// <summary>Ashore, her facing: the angle the deck presenter writes onto her own transform
        /// aboard (about the rig's up), written here inside the ashore frame instead. No-op aboard.</summary>
        public void SetAshoreYaw(float degrees)
        {
            if (!IsAshore || _meshChild == null) return;
            _meshChild.localRotation = Quaternion.AngleAxis(degrees, Vector3.forward);
        }

        /// <summary>Ashore, her lift: <paramref name="px"/> screen pixels up from her ground point, as a rise along
        /// the rig's up inside the ashore frame (one pixel up the screen is <c>1 / (PxPerMetre x cos elevation)</c>
        /// metres of rise). 0 puts her back on the ground. No-op aboard.</summary>
        public void SetAshoreLiftPx(float px)
        {
            if (!IsAshore || _meshChild == null || _def == null) return;
            float z = 0f;
            float perMetre = _def.PxPerMetre * Mathf.Cos(_def.ElevationDeg * Mathf.Deg2Rad);
            if (px > 0f && perMetre > 0f) z = px / perMetre;
            _ashoreLiftMetres = z;
            ApplyAshoreGroundOffset();
        }

        /// <summary>Ashore, her step: <paramref name="metres"/> along the way she faces (her yaw, so call it after
        /// <see cref="SetAshoreYaw"/>), on the ground of the ashore frame: drawn at a counter her walk cannot reach.
        /// Her sprite, her sort and her shadow's foot stay where she stands. 0 puts her back. No-op aboard.</summary>
        public void SetAshoreStepMetres(float metres)
        {
            if (!IsAshore || _meshChild == null || _def == null) return;
            SetAshoreGroundStep(_meshChild.localRotation * new Vector3(0f, metres, 0f));
        }

        /// <summary>Draw the figure at a station-relative ground offset, independent of her yaw.</summary>
        public void SetAshoreGroundStep(Vector2 step)
        {
            if (!IsAshore || _meshChild == null || _def == null) return;
            _ashoreStep = step;
            _ashoreStepMetres = step.magnitude;
            ApplyAshoreGroundOffset();
        }

        private Vector2 _ashoreStep;

        /// <summary>The step this figure is drawn ahead by (<see cref="SetAshoreStepMetres"/>), ground metres.</summary>
        public float AshoreStepMetres => _ashoreStepMetres;

        internal bool RaisedAshore => IsAshore && _ashoreLiftMetres > 0f;
        private float _ashoreLiftMetres, _ashoreStepMetres;

        private void ApplyAshoreGroundOffset()
        {
            float height = OnFloor ? -_posedMesh.bounds.min.z : _ashoreLiftMetres;
            var p = new Vector3(_ashoreStep.x, _ashoreStep.y, height);
            if (_meshChild.localPosition != p) _meshChild.localPosition = p;
            // The overlay is the window she is composited through: a step out of her cell is padded for.
            SetHeldReachMetres(HeldReachStep, Mathf.Abs(_ashoreStepMetres));
        }

        /// <summary>
        /// The frame a hull's posed mesh child would be: <c>HullRotation</c> at heading 0 and the
        /// def's bake elevation, and the <c>HullScale</c> mirror. Her facet child moves under it, so
        /// aboard and ashore she is the same mesh under the same projection.
        /// </summary>
        private void BuildAshoreFrame()
        {
            var go = new GameObject("AshoreFrame") { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            go.transform.localRotation = IsoFacetMath.HullRotation(0d, _def.ElevationDeg);
            go.transform.localScale = IsoFacetMath.HullScale;
            _ashoreFrame = go.transform;

            _meshChild.SetParent(_ashoreFrame, false);
            _meshChild.localPosition = Vector3.zero;
            _meshChild.localRotation = Quaternion.identity;
            _meshChild.localScale = Vector3.one;
        }

        /// <summary>
        /// Her overlay: the def's cell rectangle around the pivot, padded 1 px, and on each side as many
        /// whole pixels again as the figure's measured reach passes the cell by there
        /// (<see cref="CharacterSkinDef.ReachPx"/>: on rig 10.3 the mount clips reach furthest, 10.15 to
        /// 11.14 px below it).
        /// Built exactly as <see cref="IsoFacetHullRenderer"/> builds a hull's from its setup — and, like
        /// it, under a SortingGroup, because a mesh renderer does not sort against sprites without one.
        /// </summary>
        private void BuildAshoreOverlay(Shader overlayShader)
        {
            _overlayMaterial = new Material(overlayShader) { hideFlags = HideFlags.HideAndDontSave };

            _overlayQuad = new Mesh { name = "HHFigureOverlayQuad", hideFlags = HideFlags.HideAndDontSave };
            WriteOverlayCorners();
            _overlayQuad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);

            var go = new GameObject("FigureOverlay") { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _overlayQuad;
            _overlayRenderer = go.AddComponent<MeshRenderer>();
            _overlayRenderer.sharedMaterial = _overlayMaterial;
            _overlayRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _overlayRenderer.receiveShadows = false;
            _overlayRenderer.lightProbeUsage = LightProbeUsage.Off;
            _overlayRenderer.enabled = _meshRenderer.enabled;
            _overlaySortingGroup = go.AddComponent<SortingGroup>();
            _overlayChild = go.transform;
        }

        /// <summary>One side's overlay pad, in metres: the pixel the overlay always kept past the cell,
        /// and the whole pixels the figure's reach passes the cell by on that side (none while it stays
        /// inside).</summary>
        private static float OverlayPad(float reachPx, float ppu) =>
            (1f + (reachPx > 0f ? Mathf.Ceil(reachPx) : 0f)) / ppu;

        /// <summary>The overlay's four corners: the cell, its pads (<see cref="OverlayPad"/>) and the held
        /// prop's reach (<see cref="SetHeldReachMetres"/>) on every side. Into a kept array, so a reach
        /// change re-writes the quad without allocating.</summary>
        private void WriteOverlayCorners()
        {
            if (_overlayQuad == null || _def == null) return;
            float ppu = _def.PxPerMetre;
            Vector4 reach = _def.ReachPx;
            float held = _heldReachMetres;
            float left = -_def.PivotPx.x / ppu - OverlayPad(reach.x, ppu) - held;
            float right = (_def.CellW - _def.PivotPx.x) / ppu + OverlayPad(reach.z, ppu) + held;
            float top = _def.PivotPx.y / ppu + OverlayPad(reach.y, ppu) + held;
            float bottom = -(_def.CellH - _def.PivotPx.y) / ppu - OverlayPad(reach.w, ppu) - held;
            _overlayCorners[0] = new Vector3(left, bottom, 0f);
            _overlayCorners[1] = new Vector3(right, bottom, 0f);
            _overlayCorners[2] = new Vector3(right, top, 0f);
            _overlayCorners[3] = new Vector3(left, top, 0f);
            _overlayQuad.SetVertices(_overlayCorners);
            _overlayQuad.RecalculateBounds();
        }

        /// <summary>
        /// <b>Room in the ashore overlay for what she holds</b> (ADR 0053). The overlay is the cell the
        /// facet pass composites through, and a held prop drawn under her facet child (a rod) reaches past
        /// the body's cell; outside the overlay it would be clipped. Pads every side by
        /// <paramref name="metres"/> (the prop's grip-to-tip length; 0 gives the cell back). Re-writes
        /// the quad only when the value changes. Aboard the window is the hull's overlay, so the pad is
        /// asked of the hull (<see cref="IsoFacetHullRenderer.EnsureHeldReachMetres"/>) and recorded here
        /// for the next time she goes ashore.
        /// </summary>
        public void SetHeldReachMetres(float metres) => SetHeldReachMetres(HeldReachTool, metres);

        /// <summary>How many holders may claim room in the overlay at once.</summary>
        public const int HeldReachClaimants = 6;

        /// <summary>The claim of the tool in his hand (the rod).</summary>
        public const int HeldReachTool = 0;

        /// <summary>The claim of the catch in his hand.</summary>
        public const int HeldReachCatch = 1;

        /// <summary>The claim of a hand tool that is not the rod (the clam shovel).</summary>
        public const int HeldReachHandTool = 2;

        /// <summary>The claim of a container hung from his hand (the pail).</summary>
        public const int HeldReachCarry = 3;

        /// <summary>The claim of the props a clip draws of its own (a mug, the cloth, a jug: <see cref="ClipPropTrack"/>).</summary>
        public const int HeldReachClipProps = 4;

        /// <summary>The claim of her drawn step ahead of her ground point (<see cref="SetAshoreStepMetres"/>).</summary>
        public const int HeldReachStep = 5;

        /// <summary>
        /// <see cref="SetHeldReachMetres(float)"/> for one holder (<see cref="HeldReachTool"/>,
        /// <see cref="HeldReachCatch"/>): the overlay is padded by the largest claim, so a fish and a rod
        /// held together each keep their room, and either one giving it back leaves the other's.
        /// </summary>
        public void SetHeldReachMetres(int claimant, float metres)
        {
            if (claimant < 0 || claimant >= HeldReachClaimants) return;
            _heldReachClaims[claimant] = Mathf.Max(0f, metres);
            metres = 0f;
            for (int i = 0; i < HeldReachClaimants; i++) metres = Mathf.Max(metres, _heldReachClaims[i]);

            // Aboard she is composited through the hull's overlay: ask it for the room (it only grows).
            if (!IsAshore && _hull != null) _hull.EnsureHeldReachMetres(metres);
            if (Mathf.Approximately(metres, _heldReachMetres)) return;
            _heldReachMetres = metres;
            WriteOverlayCorners();
        }

        /// <summary>The held-prop pad the overlay carries (<see cref="SetHeldReachMetres"/>).</summary>
        public float HeldReachMetres => _heldReachMetres;

        /// <summary>
        /// <b>Ashore, what a hull writes for itself</b> — for her own root, with her own id: the
        /// dither origin, the depth shear, the id with NO fore block, the frame's calibrated depth
        /// (bias plus shear compensation, exactly as <c>IsoFacetHullRenderer.ApplyPose</c> places a hull, her
        /// deck height above the still water standing in for a hull's heave in the bias,
        /// <see cref="DeckStandingHeight"/>; no displaced sea ⇒ no frame ⇒ no bias and no shear), and the sort copied
        /// from the source onto the SortingGroup and the overlay, as <c>SetSorting</c> writes a hull's.
        /// </summary>
        internal void WriteAshoreProperties()
        {
            if (!IsAshore || _meshRenderer == null || _overlayRenderer == null) return;

            Vector3 p = transform.position;
            p = FigurePixelGrid.SnapDrawnRoot(p, GameServices.FigurePixelTarget, GameServices.WorldUnitsPerRenderedPixel);
            Vector4 shear = Vector4.zero;
            Vector3 framePosition = p;
            if (DisplacedWaterRegistry.TryGetIsoDepthFrame(out WaterIsoDepthFrame frame))
            {
                shear = new Vector4(DisplacedWaterMath.HullDepthShear(_def.ElevationDeg), frame.ReferenceY, 0f, 0f);
                // She stands at her deck height above the still water, as a hull stands at her heave
                // (GameConfig.FigureDryStandsAtDeckHeight); 0 for every figure the sea is on, as before. Her
                // drawn root is not lifted on screen, so the shear's compensation keeps heave 0.
                float stand = DeckStandingHeight();
                framePosition.z = DisplacedWaterMath.HullDepthBias(p.y, stand, in frame)
                                  + DisplacedWaterMath.HullShearCompensation(p.y, 0f, shear.x, in frame);
            }
            if (_ashoreFrame.position != framePosition)
                _ashoreFrame.position = framePosition;

            _props ??= new MaterialPropertyBlock();
            _props.SetVector(IsoFacetShaderIds.HullOrigin, new Vector4(p.x, p.y, 0f, 0f));
            _props.SetVector(IsoFacetShaderIds.HullShear, shear);
            _props.SetFloat(IsoFacetShaderIds.HullId, _figureId / 255f);
            _props.SetFloat(IsoFacetShaderIds.HullIdFore, 0f);
            _props.SetFloat(IsoFacetShaderIds.HullIdForeSpan, 0f);
            _props.SetFloat(IsoFacetFigureShaderIds.FigureAboard, 0f);
            _meshRenderer.SetPropertyBlock(_props);
            if (OnFloor)
            {
                p += (Vector3)FloorOffset;
                DrawContacts();
            }
            RoomAmbient.SetFigureLight(_props, p);
            _props.SetFloat(IsoFacetFigureShaderIds.FigureOverlay, 1f);
            _overlayRenderer.SetPropertyBlock(_props);

            if (_sortSource == null) return;
            int layerId = _sortSource.sortingLayerID;
            int order = _sortSource.sortingOrder;
            if (OnFloor)
            {
                order -= Mathf.RoundToInt(FloorOffset.y * SortingBands.OrdersPerMetre);
                _leftPool.sortingOrder = _rightPool.sortingOrder = order - 1;
                _leftPool.sortingLayerID = _rightPool.sortingLayerID = layerId;
            }
            if (_overlaySortingGroup.sortingLayerID != layerId) _overlaySortingGroup.sortingLayerID = layerId;
            if (_overlaySortingGroup.sortingOrder != order) _overlaySortingGroup.sortingOrder = order;
            if (_overlayRenderer.sortingLayerID != layerId) _overlayRenderer.sortingLayerID = layerId;
            if (_overlayRenderer.sortingOrder != order) _overlayRenderer.sortingOrder = order;
        }

        private Vector2 _lastStep;
        private Quaternion _lastFacing;

        // The cast shadow can stretch away from a lamp. Two small contact
        // pools stay under the boots in the same sorting group as the figure.
        // Allocate only when this actor first takes the floor.
        private void DrawContacts()
        {
            var look = SpriteShadow.SharedProfile;
            if (!_leftPool)
            {
                int n = Mathf.Max(2, Mathf.RoundToInt(look.GroundContactRadius * _def.PxPerMetre));
                _contact = new Texture2D(n, n, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < n; ++y)
                for (int x = 0; x < n; ++x)
                {
                    Vector2 uv = new Vector2(x + .5f, y + .5f) * (2f / n) - Vector2.one;
                    Color c = look.ShadowColor;
                    c.a = look.MaxAlpha * look.GroundContactAlpha * Mathf.Clamp01(
                        (1 - uv.sqrMagnitude) / Mathf.Max(.001f, look.GroundContactSoftness));
                    _contact.SetPixel(x,y,c);
                }
                _contact.Apply(false, false);
                _sole = Sprite.Create(_contact, new Rect(0,0,n,n), Vector2.one * .5f,
                    _def.PxPerMetre, 0, SpriteMeshType.FullRect);
                _leftPool = Contact();
                _rightPool = Contact();
            }
            Place(_leftPool, _rowSolver.FootLeft);
            Place(_rightPool, _rowSolver.FootRight);

            SpriteRenderer Contact()
            {
                var go = new GameObject("Sole contact") { layer = gameObject.layer, hideFlags = HideFlags.DontSave };
                go.transform.SetParent(_overlayChild, false);
                go.transform.localScale = new Vector3(1, IsoGround.GroundDepthScale, 1);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _sole;
                return sr;
            }

            void Place(SpriteRenderer sr, int foot)
            {
                Vector3 ankle = _drawnWorld[foot].MultiplyPoint3x4(Vector3.zero);
                ankle.z = 0;
                Vector3 point = _meshChild.TransformPoint(ankle);
                point.z = _overlayChild.position.z;
                sr.transform.position = point;
                sr.enabled = Visible;
            }
        }

        // ---------------------------------------------------------------- aboard

        /// <summary>
        /// <b>The uniforms that belong to the BOAT, not to the figure</b> — the dither origin, the
        /// depth shear and the hull id, written per frame into a property block exactly as
        /// <see cref="IsoFacetPropRenderer"/> writes them for a fitting, and for the same reasons:
        /// one dither grid for the whole boat, one depth gradient, and an id the keyline resolve does
        /// not read as empty.
        ///
        /// <para>The hull is re-read every frame rather than bound at Configure, because a boat
        /// re-skinned under her feet (the dev picker does exactly that) is a new component. With no
        /// hull nothing is written; and unless <see cref="EnterAshore"/> gave her a figure id, a frame
        /// with no hull and no figure does not record the facet block at all, so she is not drawn.</para>
        /// </summary>
        private void WriteHullProperties()
        {
            if (_meshRenderer == null) return;
            _hull = GetComponentInParent<IsoFacetHullRenderer>();
            if (_hull == null) return;

            _props ??= new MaterialPropertyBlock();
            Vector3 p = _hull.transform.position;
            _props.SetVector(IsoFacetShaderIds.HullOrigin, new Vector4(p.x, p.y, 0f, 0f));
            _props.SetVector(IsoFacetShaderIds.HullShear, _hull.DepthShear);
            _props.SetFloat(IsoFacetShaderIds.HullId, _hull.FigureId(_meshChild.position.z));
            _props.SetFloat(IsoFacetFigureShaderIds.FigureAboard, 1f);
            _meshRenderer.SetPropertyBlock(_props);
        }

        // Unity forbids SetParent during hierarchy deactivation. Return the id now, but keep the
        // frame (and its posed mesh) until a safe hand-over or teardown. The caller re-enters.
        private void OnEnable() => HullMeshReflection.Register(this);

        private void OnDisable()
        {
            HullMeshReflection.Unregister(this);
            ReleaseAshoreId();
            SyncInk();   // disabled: out of the ink registry until it is enabled and shown again
        }

        internal MeshRenderer ReflectionRenderer => _meshRenderer;
        internal Mesh ReflectionMesh => _posedMesh;
        /// <summary>The rig's camera elevation, for the calm mirror's plane under a figure ashore.</summary>
        internal float ReflectionElevationDeg => _def != null ? _def.ElevationDeg : 30f;
        internal void PrepareReflection()
        {
            if (_figureId != 0) return;
            WriteHullProperties();
            SyncInk();
        }

        private void OnDestroy()
        {
            s_wornFigures.Remove(this);
            Teardown(keepDef: false);
        }

        private void Teardown(bool keepDef)
        {
            ReleaseOutfits();
            ReleaseAshoreId();
            if (_inkJoined) IsoFacetFigureInk.Leave(this);
            _inkJoined = false;
            _inkApplied = false;
            if (_meshChild != null) DestroySafely(_meshChild.gameObject);
            DestroyAshoreObjects();
            if (_posedMesh != null) DestroySafely(_posedMesh);
            if (_facetMaterial != null) DestroySafely(_facetMaterial);
            DestroyRampTextures();
            _meshChild = null;
            _meshRenderer = null;
            _meshFilter = null;
            _posedMesh = null;
            _facetMaterial = null;
            ShownRamps = null;
            Recoloured = false;
            _faceStarts = _faceCounts = null;
            _smoothFaces = null;
            _smoothBind = null;
            _marks = null;
            _faceUniform = Vector4.zero;
            HeadSnapPoint = Vector4.zero;
            if (!keepDef) { _def = null; _hull = null; _honestFrames.Clear(); _fenceReport.Clear(); }
        }

        private void DestroyRampTextures()
        {
            if (_page != null)
            {
                _page.Release();
                _page = null;
                _rampTex = _darkRampTex = _stepRampTex = null;
                return;
            }
            if (_rampTex != null) DestroySafely(_rampTex);
            if (_darkRampTex != null) DestroySafely(_darkRampTex);
            if (_stepRampTex != null) DestroySafely(_stepRampTex);
            _rampTex = null;
            _darkRampTex = null;
            _stepRampTex = null;
        }

        private static void DestroySafely(UnityEngine.Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }

    /// <summary>
    /// <b>The figure's own facet-shader names</b>: the <c>HH_FIGURE</c> keyword, the two v9 tone
    /// tables, and rig 9's face, head snap and ink uniforms (character PR 2a). They live beside the
    /// figure renderer rather than in <see cref="IsoFacetShaderIds"/>, which every hull shares, so a v9
    /// character adds names to the shader and moves nothing a hull reads.
    /// </summary>
    public static class IsoFacetFigureShaderIds
    {
        /// <summary>The v9 variant of <c>HiddenHarbours/IsoFacet</c>. A <c>multi_compile_local</c>
        /// keyword, set on the figure's own material instance.</summary>
        public const string FigureKeyword = "HH_FIGURE";

        /// <summary>1 on the overlay of a figure on her own feet (<c>_HHFigureOverlay</c>): the lamps light her
        /// as they light the ground she stands on, not face by face as they light a hull.</summary>
        public static readonly int FigureOverlay = Shader.PropertyToID("_HHFigureOverlay");

        /// <summary><c>float4[32]</c>, per material <c>(len, off, lo, hi)</c>.</summary>
        public static readonly int RampMetaFigure = Shader.PropertyToID("_RampMetaFigure");

        /// <summary><c>float4[32]</c>, per material <c>(gain, bias', 0, 0)</c>: the effective gain and
        /// the folded bias (<see cref="IsoFacetFigureTone.FoldBias"/>).</summary>
        public static readonly int RampToneFigure = Shader.PropertyToID("_RampToneFigure");

        /// <summary><c>float4</c>, per draw: the face group drawn in each slot, <c>(eyes, brows, mouth, 0)</c>,
        /// 1-based into <see cref="CharacterSkinDef.FaceGroups"/>. A bind-mesh face whose group (UV1.x)
        /// is none of the three collapses.</summary>
        public static readonly int FigureFace = Shader.PropertyToID("_HHFigureFace");

        /// <summary><c>float4</c>, per draw: the head's mid point in the figure's frame (xyz) and 1 in w
        /// while the head snaps. Every face flagged as a head face (UV1.z) moves, in screen space, by the
        /// offset that puts this point on a pixel centre.</summary>
        public static readonly int FigureHead = Shader.PropertyToID("_HHFigureHead");

        /// <summary><c>float4</c>, per material: the face cull's thresholds by role (x near, y far,
        /// z side, w mouth — <see cref="CharacterSkinDef.FaceMinToward"/>).</summary>
        public static readonly int FigureFaceMinT = Shader.PropertyToID("_HHFigureFaceMinT");

        /// <summary><c>float4</c>, per material: x the floor every face culls at
        /// (<see cref="CharacterSkinDef.FaceCullFloor"/>), y 1 when the def carries the face, z rig 10's
        /// mark floor (<see cref="CharacterSkinDef.FaceMarkAzFloor"/>; 0 = no marks), below which a
        /// mark's flattened normal is too short to ask its turn band, w 1 while the mesh carries rig 10's
        /// smooth normals (<see cref="SmoothNormalUvChannel"/>), which then light their faces.</summary>
        public static readonly int FigureFaceParams = Shader.PropertyToID("_HHFigureFaceParams");

        /// <summary>The mesh channel of rig 10's smooth normal: UV2, <c>TEXCOORD2</c> in the
        /// <see cref="FigureKeyword"/> variant. xyz is the face's smooth normal, which the bake writes in
        /// the bind frame (zero on a face with none) and the renderer poses on every re-skin; w is the
        /// face's mark flags, which only the bake reads.</summary>
        public const int SmoothNormalUvChannel = 2;

        /// <summary><c>float</c>, per material: <see cref="InkWithRing"/> or <see cref="InkWithoutRing"/>
        /// while the rig's ink is live for this figure, 0 when it is not. The facet pass flags the
        /// figure's pixels with 1 minus it in the dark target's alpha: 0 the figure's rules with its
        /// keyline ring, 0.25 its rules without the ring, 1 the hull's.</summary>
        public static readonly int FigureInkOn = Shader.PropertyToID("_HHFigureInkOn");

        /// <summary><c>float4</c>, per material: <c>(on, lineZ, 0, 0)</c>. While <c>on</c> is 1 every
        /// fragment of the figure below <c>lineZ</c> (metres, the figure's own frame, z up) is
        /// discarded: the sea on a wading or swimming figure (ADR 0061). 0 draws the whole figure.</summary>
        public static readonly int FigureWater = Shader.PropertyToID("_HHFigureWater");

        /// <summary><c>float4</c>, per material: the sea colour the part under <see cref="FigureWater"/>'s
        /// line tints toward (rgb) and how far (a). Read only while that part is drawn.</summary>
        public static readonly int FigureWaterTint = Shader.PropertyToID("_HHFigureWaterTint");

        /// <summary><c>float4</c>, per material: <c>(dim, drawn, 0, 0)</c>. <c>drawn</c> 1 draws the part
        /// under the line tinted and dimmed by <c>dim</c>; 0 discards it (the hard cut).</summary>
        public static readonly int FigureWaterLook = Shader.PropertyToID("_HHFigureWaterLook");

        /// <summary>1 while a figure stands aboard a hull: the interior guard marks it, so the sea is kept off it
        /// as it is kept off the deck.</summary>
        public static readonly int FigureAboard = Shader.PropertyToID("_HHFigureAboard");

        /// <summary><see cref="FigureInkOn"/> for a figure inked by its rig's rules, keyline ring and all
        /// (rig 9).</summary>
        public const float InkWithRing = 1f;

        /// <summary><see cref="FigureInkOn"/> for a figure inked by its rig's edge rule with no keyline
        /// ring (rig 10: the game follows the rig and draws no keyline, owner ruling K4). The resolve
        /// tells the two apart at <c>HH_FIGURE_RING_MAX</c>.</summary>
        public const float InkWithoutRing = 0.75f;

        /// <summary><c>float4</c> on the RESOLVE material: <c>(edge, keylineMix, live, 0)</c> —
        /// <see cref="IsoFacetFigureInk"/>.</summary>
        public static readonly int FigureInk = Shader.PropertyToID("_HHFigureInk");
    }

    /// <summary>
    /// <b>The rig's own ink, for the one resolve pass</b> (character PR 2a). The resolve is one
    /// fullscreen pass per camera, so the figure's depth edge and keyline mix reach it as ONE uniform,
    /// <c>_HHFigureInk = (edge, mix, live, 0)</c>, written by the feature's render func from the value
    /// captured when the pass was recorded (<see cref="Value"/>, <see cref="Apply"/>).
    ///
    /// <para><b>Who is in.</b> A figure joins while its ink is live, it is enabled and it is shown, and
    /// leaves the moment any of those stops (<c>IsoCharacterFigureRenderer.SyncInk</c>). Edge and mix
    /// are the last live member's: every rig 9 def carries the rig's one <c>SHADING</c>, and a guard
    /// holds each def's to it. A member destroyed without leaving (EditMode runs no <c>OnDestroy</c>
    /// for a component that is not <c>ExecuteAlways</c>) is pruned when the value is read.</para>
    ///
    /// <para><b>Why live = 0 is the whole fleet unchanged.</b> With no member the resolve's figure
    /// branch never runs. With one, a HULL pixel still reads alpha 1 in the dark target and takes the
    /// 0.30 m rule it always took, and an empty pixel takes the figure's keyline only beside a FLAGGED
    /// pixel — so no hull pixel reads anything new either way.</para>
    /// </summary>
    public static class IsoFacetFigureInk
    {
        private struct Member
        {
            public IsoCharacterFigureRenderer Figure;
            public float Edge, Mix;
        }

        private static readonly List<Member> s_members = new List<Member>();

        /// <summary>How many figures are in (after pruning).</summary>
        public static int Count
        {
            get
            {
                Prune();
                return s_members.Count;
            }
        }

        /// <summary>This frame's <c>(edge, mix, live, 0)</c>: the last live member's, or zero with none.
        /// Allocation-free.</summary>
        public static Vector4 Value
        {
            get
            {
                Prune();
                if (s_members.Count == 0) return Vector4.zero;
                Member m = s_members[s_members.Count - 1];
                return new Vector4(m.Edge, m.Mix, 1f, 0f);
            }
        }

        /// <summary>Put a figure in (again: its numbers are refreshed and it becomes the last).</summary>
        public static void Join(IsoCharacterFigureRenderer figure, float edge, float mix)
        {
            if (figure == null) return;
            Remove(figure);
            s_members.Add(new Member { Figure = figure, Edge = edge, Mix = mix });
        }

        /// <summary>Take a figure out. A no-op for one that is not in.</summary>
        public static void Leave(IsoCharacterFigureRenderer figure) => Remove(figure);

        /// <summary>Write <paramref name="value"/> onto the resolve material as <c>_HHFigureInk</c>.</summary>
        public static void Apply(Material resolveMaterial, Vector4 value) =>
            resolveMaterial.SetVector(IsoFacetFigureShaderIds.FigureInk, value);

        /// <summary>Empty the registry — for tests.</summary>
        public static void Reset() => s_members.Clear();

        private static void Remove(IsoCharacterFigureRenderer figure)
        {
            for (int i = s_members.Count - 1; i >= 0; i--)
                if (ReferenceEquals(s_members[i].Figure, figure)) s_members.RemoveAt(i);
        }

        private static void Prune()
        {
            for (int i = s_members.Count - 1; i >= 0; i--)
                if (s_members[i].Figure == null) s_members.RemoveAt(i);
        }
    }
}
