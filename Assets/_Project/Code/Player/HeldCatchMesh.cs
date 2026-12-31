using HiddenHarbours.Art;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A fish in the mesh figure's hand, as its baked facet mesh</b> (ADR 0053, PR 4 for the catch):
    /// the one place that decides, frame by frame, whether a held fish can be drawn as a mesh, and hangs
    /// it from his hand when it can. <see cref="CarryHands"/> asks it for a carried catch, and the fight
    /// presenter for the fish he holds up at the landing; each draws its sprite only when this says no.
    ///
    /// <para><b>When it draws.</b> All of: the switch is on (<see cref="GameConfig.MeshCatchInHand"/>);
    /// the catch's species has a held mesh at its size rung
    /// (<see cref="CatchItemLibrary.HeldMeshFor(string, string, out float)"/>; a species that borrows its
    /// kind's art, or has none, keeps its sprite); a mesh figure is drawing him this frame; and the figure
    /// has the hand's socket. Anything else is a refusal with a reason (<see cref="Refusal"/>).</para>
    ///
    /// <para><b>The pose is the rig's.</b> The fish was baked hanging by its tail from the grip at the
    /// rig's tail rest, so it is mounted on the hand's socket at the identity (D1: the rig's held pose,
    /// relative to the body). It follows the hand because the socket is read off the frame the figure
    /// draws: carry, walk and the landing alike. A flatfish turns its broad side to the camera by the
    /// held sheet's own face-on map (<see cref="CatchItemLibrary.KindEntry.HeldFacingMap"/>), the
    /// measured answer the sprite already uses.</para>
    ///
    /// <para>Allocation-free per frame once built (rule 7). The build runs when the fish or its size
    /// changes (a catch put in his hand), never per frame.</para>
    /// </summary>
    public sealed class HeldCatchMesh
    {
        /// <summary>Why the fish mesh did not draw this frame.</summary>
        public enum Refusal
        {
            None,
            SwitchOff,
            NoCatch,
            NoMesh,
            NoMeshFigure,
            NoMountBone,
            BuildFailed,
        }

        /// <summary>The fish ramp whose open edges get the thin fin line.</summary>
        public const string FinRampName = "fin";

        private readonly Transform _home;
        private readonly string _name;
        private readonly int _reachClaimant;
        private IsoFacetHeldPropRenderer _renderer;
        private IsoFacetHeldPropMesh.Options _builtOptions;
        private bool _builtHung;

        private CharacterSkinDef _skin;
        private string _mountBoneId;
        private int _mountBone = CharacterSkinDef.NoBone;
        private IsoCharacterFigureRenderer _reachFigure;
        private float _builtFinPx = -1f, _builtEyePx = -1f;
        private Vector3 _builtTone = new Vector3(-1f, -1f, -1f);
        private float _builtFront = -1f;

        /// <param name="home">Where the renderer's object is made and given back to when hidden.</param>
        /// <param name="name">The renderer object's name (for a plate or a hierarchy read).</param>
        public HeldCatchMesh(Transform home, string name = "HeldCatchMesh")
            : this(home, name, IsoCharacterFigureRenderer.HeldReachCatch) { }

        /// <summary>
        /// The same hanger for anything else that hangs from a hand socket at the rig's own pose (the pail
        /// by its bail, <see cref="TryDrawHung"/>). <paramref name="reachClaimant"/> is the figure's overlay
        /// claim it pads (<see cref="IsoCharacterFigureRenderer.HeldReachCarry"/> for a pail).
        /// </summary>
        public HeldCatchMesh(Transform home, string name, int reachClaimant)
        {
            _home = home;
            _name = name;
            _reachClaimant = reachClaimant;
        }

        /// <summary>The reason of the last <see cref="TryDraw"/>.</summary>
        public Refusal LastRefusal { get; private set; } = Refusal.NoCatch;

        /// <summary>True on a frame the mesh fish is drawn.</summary>
        public bool Drawing { get; private set; }

        /// <summary>The held mesh drawn (or last built), or null.</summary>
        public HeldPropMeshDef Def => _renderer != null ? _renderer.Def : null;

        /// <summary>The scale the drawn mesh was built at.</summary>
        public float Scale => _renderer != null ? _renderer.BuiltScale : 0f;

        /// <summary>The socket it hangs from this frame.</summary>
        public string MountBoneId => _mountBoneId;

        /// <summary>The renderer, once built. For tests and plates.</summary>
        public IsoFacetHeldPropRenderer Renderer => _renderer;

        /// <summary>The grip in world space this frame.</summary>
        public Vector2 GripWorld => _renderer != null ? (Vector2)_renderer.GripWorld : Vector2.zero;

        /// <summary>
        /// Draw <paramref name="def"/> at <paramref name="scale"/> from <paramref name="socket"/> on
        /// <paramref name="figure"/> this frame if everything it needs is there; otherwise hide it and say
        /// why. <paramref name="turnDegrees"/> turns it about its own length, in the figure's frame
        /// (<see cref="TurnToFacingDegrees"/>); 0 holds the rig's own pose on the socket.
        /// </summary>
        public bool TryDraw(GameConfig config, HeldPropMeshDef def, float scale, string socket, float turnDegrees,
                            IsoCharacterFigureRenderer figure)
            => TryDraw(config, def, scale, socket, turnDegrees, figure, 0f);

        /// <summary>As above, and tilted <paramref name="tiltDegrees"/> in the picture about the grip (counter-clockwise):
        /// a fish that comes up off the ground still lying, and hangs as the hand rises.</summary>
        public bool TryDraw(GameConfig config, HeldPropMeshDef def, float scale, string socket, float turnDegrees,
                            IsoCharacterFigureRenderer figure, float tiltDegrees)
        {
            Refusal r = Resolve(config, def, socket, figure, out Vector3 grip);
            if (r == Refusal.None && !EnsureRenderer(config, def, scale, figure)) r = Refusal.BuildFailed;
            if (r == Refusal.None)
            {
                Quaternion turn = Mathf.Abs(turnDegrees) < 1e-3f
                    ? Quaternion.identity
                    : Quaternion.AngleAxis(turnDegrees, Vector3.forward);
                turn = InPicture(figure.FacetTransform, tiltDegrees) * turn;
                if (!_renderer.Mount(figure, grip, turn)) r = Refusal.NoMeshFigure;
            }
            LastRefusal = r;
            Drawing = r == Refusal.None;
            HeldUp = false;
            if (Drawing) KeepReach(figure);
            else Hide();
            return Drawing;
        }

        /// <summary>True when the last draw was held up by the jaw (<see cref="TryDrawHeldUp"/>), false for the
        /// rig's own tail-hung pose.</summary>
        public bool HeldUp { get; private set; }

        /// <summary>The fish's mouth in the world this frame (the end it is held up by, and the line's end while
        /// it is on the line); the grip when nothing is drawn.</summary>
        public Vector2 MouthWorld => _renderer != null && Drawing ? (Vector2)_renderer.TipWorld : GripWorld;

        /// <summary>The figure-frame rotation of the last draw (the head-up flip with its swing). For tests.</summary>
        public Quaternion MountRotationLocal { get; private set; } = Quaternion.identity;

        private HeldPropMeshDef _flipDef;
        private Quaternion _flip = Quaternion.identity;

        /// <summary>
        /// <b>The fish held up the way a fisherman holds one up</b>: by the jaw, head up, the body hanging below
        /// the hand (the baked pose turned end over end in its own plane, so the same side faces the camera).
        /// <paramref name="onLine"/> false: the mouth at <paramref name="socket"/>, in the hand. True: the mouth at
        /// <paramref name="mouthWorld"/> (the line's end, world x, y; at the hand's depth), swung
        /// <paramref name="swingDegrees"/> in the picture about the mouth. The same size and turn either way, so
        /// the moment the hand takes her off the line is the same picture. Otherwise as <see cref="TryDraw"/>.
        /// </summary>
        public bool TryDrawHeldUp(GameConfig config, HeldPropMeshDef def, float scale, string socket,
                                  IsoCharacterFigureRenderer figure, bool onLine, Vector2 mouthWorld, float swingDegrees)
            => TryDrawHeldUp(config, def, scale, socket, figure, onLine, mouthWorld, swingDegrees, 0f);

        /// <summary>
        /// As <see cref="TryDrawHeldUp(GameConfig, HeldPropMeshDef, float, string, IsoCharacterFigureRenderer, bool, Vector2, float)"/>,
        /// and turned <paramref name="faceCamera01"/> of the way (0..1) to <b>show its flat side to the camera</b>:
        /// rolled about its hang until its flank faces the view, then turned in that plane so the mouth is
        /// straight above the tail on screen (<see cref="FaceCameraTurn"/>). The mouth stays where it is held;
        /// the turn is the shortest one from the hang, so easing it in and out never flips the fish.
        /// </summary>
        public bool TryDrawHeldUp(GameConfig config, HeldPropMeshDef def, float scale, string socket,
                                  IsoCharacterFigureRenderer figure, bool onLine, Vector2 mouthWorld, float swingDegrees,
                                  float faceCamera01)
            => TryDrawHeldUp(config, def, scale, socket, figure, onLine, mouthWorld, swingDegrees, faceCamera01, 0f);

        /// <summary>
        /// As the overload above, and in the hand (<paramref name="onLine"/> false) gripped
        /// <paramref name="gripFromMouthM"/> down the fish from her mouth (m, in her own length), eased in by
        /// <paramref name="faceCamera01"/>: his fist under her jaw, her head and eye clear above it. At no turn the
        /// mouth stays at the hand, so the take is unchanged.
        /// </summary>
        public bool TryDrawHeldUp(GameConfig config, HeldPropMeshDef def, float scale, string socket,
                                  IsoCharacterFigureRenderer figure, bool onLine, Vector2 mouthWorld, float swingDegrees,
                                  float faceCamera01, float gripFromMouthM)
        {
            Refusal r = Resolve(config, def, socket, figure, out Vector3 hand);
            if (r == Refusal.None && !EnsureRenderer(config, def, scale, figure)) r = Refusal.BuildFailed;
            Vector3 mouthLocal = hand;
            Quaternion rot = Quaternion.identity;
            if (r == Refusal.None)
            {
                Transform facet = figure.FacetTransform;
                if (onLine && facet != null)
                    mouthLocal = hand + LocalOffsetFor(facet.localToWorldMatrix,
                                                       mouthWorld - (Vector2)facet.TransformPoint(hand));
                rot = HeadUpFlip(def, _renderer.TipLocal);
                if (onLine && facet != null && Mathf.Abs(swingDegrees) > 1e-4f)
                    rot = InPicture(facet, swingDegrees) * rot;
                FlankToViewDegrees = float.NaN;
                if (facet != null)
                {
                    Matrix4x4 m = facet.localToWorldMatrix;
                    // The renderer's origin is the grip (the tail), so its tip is the tail-to-mouth length.
                    Vector3 thin = ThinAxis(def), length = _renderer.TipLocal;
                    float w = Mathf.Clamp01(faceCamera01);
                    if (w > 0f)
                        rot = Quaternion.Slerp(Quaternion.identity, FaceCameraTurn(m, rot * thin, rot * length), w) * rot;
                    FlankToViewDegrees = FlankToView(m, rot * thin);
                }
                GripFromMouthWorldM = 0f;
                Vector3 along = rot * _renderer.TipLocal;
                float grip = onLine ? 0f : Mathf.Min(Mathf.Max(0f, gripFromMouthM) * Mathf.Clamp01(faceCamera01), along.magnitude);
                if (grip > 0f && along.sqrMagnitude > 1e-12f)
                {
                    // The fist closes under her jaw: the mouth rides up her own length past the hand.
                    Vector3 past = along.normalized * grip;
                    mouthLocal = hand + past;
                    if (facet != null) GripFromMouthWorldM = ((Vector2)facet.localToWorldMatrix.MultiplyVector(past)).magnitude;
                }
                // The mouth (the mesh's far end from its tail grip) is put at the point it is held by.
                if (!_renderer.Mount(figure, mouthLocal - rot * _renderer.TipLocal, rot)) r = Refusal.NoMeshFigure;
            }
            LastRefusal = r;
            Drawing = r == Refusal.None;
            HeldUp = Drawing;
            MountRotationLocal = rot;
            if (Drawing) KeepReach(figure, (mouthLocal - hand).magnitude);
            else Hide();
            return Drawing;
        }

        // A turn in the plane of the picture, as the figure's own frame has it.
        private static Quaternion InPicture(Transform facet, float degrees)
        {
            if (facet == null || Mathf.Abs(degrees) <= 1e-4f) return Quaternion.identity;
            Vector3 axis = facet.worldToLocalMatrix.MultiplyVector(Vector3.forward);
            if (axis.sqrMagnitude <= 1e-12f) return Quaternion.identity;
            return Quaternion.AngleAxis((facet.localToWorldMatrix.determinant < 0f ? -1f : 1f) * degrees, axis.normalized);
        }

        /// <summary>
        /// The figure-frame offset whose picture is <paramref name="worldDelta"/> (world x, y) under
        /// <paramref name="localToWorld"/>: solved in the two figure axes that span the picture best, the third
        /// left alone. Zero when the frame is degenerate. Pure.
        /// </summary>
        public static Vector3 LocalOffsetFor(Matrix4x4 localToWorld, Vector2 worldDelta)
        {
            Vector3 ax = localToWorld.MultiplyVector(Vector3.right);
            Vector3 ay = localToWorld.MultiplyVector(Vector3.up);
            Vector3 az = localToWorld.MultiplyVector(Vector3.forward);
            float dxy = ax.x * ay.y - ax.y * ay.x, dxz = ax.x * az.y - ax.y * az.x, dyz = ay.x * az.y - ay.y * az.x;
            float axy = Mathf.Abs(dxy), axz = Mathf.Abs(dxz), ayz = Mathf.Abs(dyz);
            if (axy >= axz && axy >= ayz && axy > 1e-9f)
                return new Vector3((worldDelta.x * ay.y - worldDelta.y * ay.x) / dxy,
                                   (ax.x * worldDelta.y - ax.y * worldDelta.x) / dxy, 0f);
            if (axz >= ayz && axz > 1e-9f)
                return new Vector3((worldDelta.x * az.y - worldDelta.y * az.x) / dxz, 0f,
                                   (ax.x * worldDelta.y - ax.y * worldDelta.x) / dxz);
            if (ayz > 1e-9f)
                return new Vector3(0f, (worldDelta.x * az.y - worldDelta.y * az.x) / dyz,
                                   (ay.x * worldDelta.y - ay.y * worldDelta.x) / dyz);
            return Vector3.zero;
        }

        /// <summary>
        /// The half turn that stands a tail-hung fish on its head: about the mesh's thinnest side (squared off
        /// its length, grip to <paramref name="tipLocal"/>), so its length reverses and the same flank still
        /// faces out. Kept per def. Identity for a mesh with no length.
        /// </summary>
        private Quaternion HeadUpFlip(HeldPropMeshDef def, Vector3 tipLocal)
        {
            if (ReferenceEquals(def, _flipDef)) return _flip;
            _flipDef = def;
            _flip = HeadUpFlip(def != null && def.Mesh != null ? def.Mesh.bounds.size : Vector3.one,
                               tipLocal - (def != null ? def.GripLocalMeters : Vector3.zero));
            return _flip;
        }

        /// <summary>The angle (deg, 0..90) between the held fish's flat-side normal and the camera's view on the
        /// last held-up draw: 0 is broadside. NaN when nothing was drawn held up. For tests and plates.</summary>
        public float FlankToViewDegrees { get; private set; } = float.NaN;

        /// <summary>How far her mouth is past his hand on screen this frame (world m): his grip under her jaw at
        /// the show, 0 when she is held by the mouth or is on the line.</summary>
        public float GripFromMouthWorldM { get; private set; }

        /// <summary>The mesh's thinnest bounds axis (its flat side's normal, in the mesh's own frame).</summary>
        private static Vector3 ThinAxis(HeldPropMeshDef def)
        {
            Vector3 b = def != null && def.Mesh != null ? def.Mesh.bounds.size : Vector3.one;
            return b.x <= b.y && b.x <= b.z ? Vector3.right : b.y <= b.z ? Vector3.up : Vector3.forward;
        }

        /// <summary>
        /// The figure-frame direction the camera sees a flat thing broadest along, under
        /// <paramref name="localToWorld"/> (the picture is world x, y): the cross of the picture's two rows, so a
        /// flat side normal to it has the largest picture. Zero when the frame is degenerate. Pure.
        /// </summary>
        public static Vector3 ViewNormalLocal(Matrix4x4 localToWorld)
        {
            var r0 = new Vector3(localToWorld.m00, localToWorld.m01, localToWorld.m02);
            var r1 = new Vector3(localToWorld.m10, localToWorld.m11, localToWorld.m12);
            Vector3 c = Vector3.Cross(r0, r1);
            return c.sqrMagnitude > 1e-12f ? c.normalized : Vector3.zero;
        }

        /// <summary>The angle (deg, 0..90) between <paramref name="normalLocal"/> and the view
        /// (<see cref="ViewNormalLocal"/>), either side. NaN for a degenerate frame or normal. Pure.</summary>
        public static float FlankToView(Matrix4x4 localToWorld, Vector3 normalLocal)
        {
            Vector3 c = ViewNormalLocal(localToWorld);
            if (c == Vector3.zero || normalLocal.sqrMagnitude < 1e-12f) return float.NaN;
            return Mathf.Acos(Mathf.Clamp01(Mathf.Abs(Vector3.Dot(c, normalLocal.normalized)))) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// <b>The turn that shows a held fish broadside</b>, in the figure's frame: the shortest turn of its flat
        /// side's normal <paramref name="normalLocal"/> onto the view (whichever side of it is nearer, so the same
        /// flank stays out), then a turn about the view so its tail-to-mouth <paramref name="lengthLocal"/> is
        /// straight up in the picture (world +y). Identity for a degenerate frame. Pure; no allocation.
        /// </summary>
        public static Quaternion FaceCameraTurn(Matrix4x4 localToWorld, Vector3 normalLocal, Vector3 lengthLocal)
        {
            Vector3 c = ViewNormalLocal(localToWorld);
            if (c == Vector3.zero || normalLocal.sqrMagnitude < 1e-12f || lengthLocal.sqrMagnitude < 1e-12f)
                return Quaternion.identity;
            Vector3 target = Vector3.Dot(normalLocal, c) < 0f ? -c : c;
            Quaternion r1 = Quaternion.FromToRotation(normalLocal, target);
            Vector3 l1 = r1 * lengthLocal;
            var r0 = new Vector3(localToWorld.m00, localToWorld.m01, localToWorld.m02);
            var r1Row = new Vector3(localToWorld.m10, localToWorld.m11, localToWorld.m12);
            // r0 and r1 are both square to c, so the picture's x of the length turned by t about c is
            // a cos t + b sin t: zero at t0 and t0 + 180; the one that points the mouth up is kept.
            float a = Vector3.Dot(r0, l1), b = Vector3.Dot(r0, Vector3.Cross(c, l1));
            float t0 = Mathf.Atan2(-a, b) * Mathf.Rad2Deg;
            Quaternion best = Quaternion.identity;
            float bestScore = float.NegativeInfinity;
            for (int k = 0; k < 4; k++)
            {
                // Both senses of the turn and both roots: the handedness of the frame is not assumed.
                float t = (k < 2 ? t0 : -t0) + (k % 2) * 180f;
                Quaternion q = Quaternion.AngleAxis(t, c);
                Vector3 l = q * l1;
                float score = Vector3.Dot(r1Row, l) - 4f * Mathf.Abs(Vector3.Dot(r0, l));
                if (score > bestScore) { bestScore = score; best = q; }
            }
            return best * r1;
        }

        /// <summary>The half turn about the thinnest of <paramref name="boundsSize"/>'s axes, squared off
        /// <paramref name="length"/>: it sends the length to its reverse. Pure.</summary>
        public static Quaternion HeadUpFlip(Vector3 boundsSize, Vector3 length)
        {
            if (length.sqrMagnitude < 1e-12f) return Quaternion.identity;
            Vector3 thin = boundsSize.x <= boundsSize.y && boundsSize.x <= boundsSize.z ? Vector3.right
                         : boundsSize.y <= boundsSize.z ? Vector3.up : Vector3.forward;
            Vector3 l = length.normalized;
            Vector3 axis = thin - Vector3.Dot(thin, l) * l;
            if (axis.sqrMagnitude < 1e-8f) axis = Vector3.Cross(l, Mathf.Abs(l.y) < 0.9f ? Vector3.up : Vector3.right);
            return Quaternion.AngleAxis(180f, axis.normalized);
        }

        /// <summary>
        /// <b>Hang any held mesh from a hand socket</b>, built as <paramref name="options"/> say (no fish
        /// tone, no fin line: the caller's own build), turned by <paramref name="turn"/> in the figure's
        /// frame about the grip. <paramref name="switchOn"/> is the caller's switch. The same decision,
        /// socket read and overlay pad as a fish; only the build and the switch are the caller's.
        /// </summary>
        public bool TryDrawHung(bool switchOn, HeldPropMeshDef def, in IsoFacetHeldPropMesh.Options options,
                                string socket, Quaternion turn, IsoCharacterFigureRenderer figure)
        {
            Refusal r = ResolveHung(switchOn, def, socket, figure, out Vector3 grip);
            if (r == Refusal.None && !EnsureHungRenderer(def, options, figure)) r = Refusal.BuildFailed;
            if (r == Refusal.None && !_renderer.Mount(figure, grip, turn)) r = Refusal.NoMeshFigure;
            LastRefusal = r;
            Drawing = r == Refusal.None;
            if (Drawing) KeepReach(figure);
            else Hide();
            return Drawing;
        }

        /// <summary>The decision and the grip for <see cref="TryDrawHung"/>, without touching a renderer.</summary>
        public Refusal ResolveHung(bool switchOn, HeldPropMeshDef def, string socket,
                                   IsoCharacterFigureRenderer figure, out Vector3 gripLocal)
        {
            gripLocal = Vector3.zero;
            if (!switchOn) return Refusal.SwitchOff;
            if (def == null || !def.IsUsable()) return Refusal.NoMesh;
            if (figure == null || !figure.IsConfigured || !figure.Visible || figure.SkinDef == null
                || string.IsNullOrEmpty(figure.DrawnStateKey))
                return Refusal.NoMeshFigure;
            ResolveSkin(figure.SkinDef, socket);
            if (_mountBone == CharacterSkinDef.NoBone) return Refusal.NoMountBone;
            return figure.TryBonePoint(_mountBone, out gripLocal) ? Refusal.None : Refusal.NoMeshFigure;
        }

        private bool EnsureHungRenderer(HeldPropMeshDef def, in IsoFacetHeldPropMesh.Options options,
                                        IsoCharacterFigureRenderer figure)
        {
            if (_renderer != null && _renderer.IsConfigured && _builtHung && ReferenceEquals(_renderer.Def, def)
                && SameBuild(options, _builtOptions))
                return true;
            MakeRenderer();
            CharacterSkinDef skin = figure.SkinDef;
            _builtHung = true;
            _builtOptions = options;
            _builtFinPx = -1f;   // a fish build after this one must rebuild
            if (_renderer.Configure(def, options, skin.PivotPx, skin.PxPerMetre, out string why)) return true;
            Debug.LogWarning($"[{_name}] {why}: it stays a sprite.");
            return false;
        }

        private static bool SameBuild(in IsoFacetHeldPropMesh.Options a, in IsoFacetHeldPropMesh.Options b) =>
            Mathf.Approximately(a.Scale, b.Scale) && Mathf.Approximately(a.LineWidthMeters, b.LineWidthMeters)
            && Mathf.Approximately(a.DotSizeMeters, b.DotSizeMeters)
            && Mathf.Approximately(a.EdgeLineWidthMeters, b.EdgeLineWidthMeters)
            && string.Equals(a.EdgeRampName, b.EdgeRampName, System.StringComparison.Ordinal)
            && a.Tone == b.Tone && Mathf.Approximately(a.ToneGain, b.ToneGain)
            && Mathf.Approximately(a.ToneLift, b.ToneLift) && Mathf.Approximately(a.DitherScale, b.DitherScale)
            && Mathf.Approximately(a.DepthBiasMeters, b.DepthBiasMeters);

        private void MakeRenderer()
        {
            if (_renderer != null) return;
            var go = new GameObject(_name) { hideFlags = HideFlags.DontSave };
            if (_home != null)
            {
                go.transform.SetParent(_home, false);
                go.layer = _home.gameObject.layer;
            }
            _renderer = go.AddComponent<IsoFacetHeldPropRenderer>();
        }

        /// <summary>One facing's turn, degrees (the eight baked facings).</summary>
        public const float StepDegrees = 45f;

        /// <summary>
        /// <b>The turn that shows the fish the way its held sprite shows it.</b> The carrier picks the held
        /// sheet's facing from the rig's own anchor row (<c>CarryAnchorRow.ItemFacing</c>), a facing in the
        /// CAMERA's terms, while the mesh hangs in the FIGURE's frame, which turns with his heading. So the
        /// mesh is turned about its length by the facing's compass bearing less the heading the figure is
        /// drawn at (through the same dial the figure is), in the held mesh's own azimuth sense
        /// (<see cref="HeldPropMeshDef.AzimuthCounterClockwise"/>). A flatfish's face-on map is applied
        /// to the facing first, so it shows its broad side as the sprite does. Pure; no allocation.
        /// </summary>
        public static float TurnToFacingDegrees(HeldPropMeshDef def, int[] faceOnMap, int facing, float figureHeadingDeg)
        {
            if (def == null) return 0f;
            int f = facing;
            if (faceOnMap != null && faceOnMap.Length > 0)
            {
                int n = faceOnMap.Length, d = ((facing % n) + n) % n;
                if (faceOnMap[d] >= 0 && faceOnMap[d] < n) f = faceOnMap[d];
            }
            float drawn = FigureHeadingDial.Heading(figureHeadingDeg, FigureHeadingDial.LiveSteps);
            float compass = Mathf.DeltaAngle(drawn, f * StepDegrees);
            return def.AzimuthCounterClockwise ? -compass : compass;
        }

        /// <summary>
        /// <b>The scale a fish mesh is drawn at so it reads</b>: <paramref name="scale"/> (its size rung), raised
        /// so the mesh's longest side is at least <paramref name="minLengthPx"/> art pixels
        /// (<see cref="GameConfig.HeldFishMinLengthPx"/>). The mesh is linear in its scale about the grip, so
        /// this is the same fish, only bigger. Pure; 0 or a def with no mesh leaves the scale alone. Only the
        /// fish family is raised: a crustacean or a handful of shellfish (<see cref="HeldPropMeshDef.ShellfishFamily"/>)
        /// is baked at the size the game's own hand sheet draws it, and the fish floor would blow a crab up
        /// past his chest.
        /// </summary>
        public static float ReadableScale(HeldPropMeshDef def, float scale, float minLengthPx)
        {
            scale = scale > 0f ? scale : 1f;
            if (def == null || def.Mesh == null || minLengthPx <= 0f || def.PxPerMetre <= 0) return scale;
            if (def.Family != HeldPropMeshDef.FishFamily) return scale;
            Vector3 size = def.Mesh.bounds.size;
            float lengthPx = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * def.PxPerMetre * scale;
            return lengthPx > 0f && lengthPx < minLengthPx ? scale * (minLengthPx / lengthPx) : scale;
        }

        /// <summary>
        /// <b>Which hand a held fish hangs from so he does not hide it</b>: the one nearer the camera (the
        /// smaller depth), changing from <paramref name="current"/> only when the other is nearer by more
        /// than <paramref name="swapDepth"/>, so it never flickers between two near-equal hands. The rig's own
        /// fish prop swaps hands by facing the same way. Pure.
        /// </summary>
        public static string NearerSocket(string current, string other, float currentDepth, float otherDepth,
                                          float swapDepth)
            => otherDepth < currentDepth - Mathf.Max(0f, swapDepth) ? other : current;

        /// <summary>
        /// The depth (world z; smaller is nearer the camera) of <paramref name="socket"/> on the frame the
        /// figure last drew. False when the figure or the socket is not there.
        /// </summary>
        public static bool TrySocketDepth(IsoCharacterFigureRenderer figure, string socket, out float depth)
        {
            depth = 0f;
            if (!TrySocketPoint(figure, socket, out Vector3 world)) return false;
            depth = world.z;
            return true;
        }

        /// <summary>
        /// Where <paramref name="socket"/> is drawn in the world (x, y) on the frame the figure last drew: the
        /// point a held prop's grip is mounted at. False when the figure or the socket is not there.
        /// </summary>
        public static bool TrySocketWorld(IsoCharacterFigureRenderer figure, string socket, out Vector2 world)
        {
            world = default;
            if (!TrySocketPoint(figure, socket, out Vector3 p)) return false;
            world = new Vector2(p.x, p.y);
            return true;
        }

        private static bool TrySocketPoint(IsoCharacterFigureRenderer figure, string socket, out Vector3 world)
        {
            world = default;
            if (figure == null || figure.SkinDef == null || figure.FacetTransform == null) return false;
            int bone = figure.SkinDef.IndexOfBone(socket);
            if (bone == CharacterSkinDef.NoBone || !figure.TryBonePoint(bone, out Vector3 p)) return false;
            world = figure.FacetTransform.TransformPoint(p);
            return true;
        }

        /// <summary>Stop drawing it.</summary>
        public void Hide()
        {
            Drawing = false;
            if (_renderer != null) _renderer.Hide();
            KeepReach(null);
        }

        /// <summary>Destroy what this made.</summary>
        public void Dispose()
        {
            Hide();
            if (_renderer != null)
            {
                if (Application.isPlaying) Object.Destroy(_renderer.gameObject);
                else Object.DestroyImmediate(_renderer.gameObject);
            }
            _renderer = null;
        }

        /// <summary>The decision and the grip, without touching a renderer. Public so the rule is
        /// testable on its own.</summary>
        public Refusal Resolve(GameConfig config, HeldPropMeshDef def, string socket,
                               IsoCharacterFigureRenderer figure, out Vector3 gripLocal)
            => ResolveHung(config != null && config.MeshCatchInHand, def, socket, figure, out gripLocal);

        private void ResolveSkin(CharacterSkinDef skin, string boneId)
        {
            if (ReferenceEquals(skin, _skin) && string.Equals(boneId, _mountBoneId, System.StringComparison.Ordinal))
                return;
            _skin = skin;
            _mountBoneId = boneId;
            _mountBone = string.IsNullOrEmpty(boneId) ? CharacterSkinDef.NoBone : skin.IndexOfBone(boneId);
        }

        private bool EnsureRenderer(GameConfig config, HeldPropMeshDef def, float scale, IsoCharacterFigureRenderer figure)
        {
            scale = scale > 0f ? scale : 1f;
            float finPx = Mathf.Max(0f, config.HeldFishFinLineWidthPx);
            float eyePx = Mathf.Max(0f, config.HeldFishEyeSizePx);
            var tone = new Vector3(config.HeldFishToneGain, config.HeldFishToneLift, config.HeldFishDitherScale);
            float front = Mathf.Max(0f, config.HeldFishFrontBiasMeters);
            if (_renderer != null && _renderer.IsConfigured && !_builtHung && ReferenceEquals(_renderer.Def, def)
                && Mathf.Approximately(_renderer.BuiltScale, scale)
                && Mathf.Approximately(finPx, _builtFinPx) && Mathf.Approximately(eyePx, _builtEyePx)
                && tone == _builtTone && Mathf.Approximately(front, _builtFront))
                return true;
            MakeRenderer();
            _builtHung = false;
            // Widths are art pixels in the def's own frame, so they stay a pixel at every size rung.
            float m = def.PxPerMetre > 0 ? 1f / def.PxPerMetre : 0f;
            var options = new IsoFacetHeldPropMesh.Options
            {
                Scale = scale,
                LineWidthMeters = config.HeldPropLineWidthPx * m,
                DotSizeMeters = eyePx * m,
                EdgeLineWidthMeters = finPx * m,
                EdgeRampName = FinRampName,
                // The held sheet's tone: its contrast, brightness and dither, as data (GameConfig).
                Tone = true,
                ToneGain = tone.x,
                ToneLift = tone.y,
                DitherScale = tone.z,
                // In front of the body that would hide it, as the sheet always is (GameConfig).
                DepthBiasMeters = front,
            };
            CharacterSkinDef skin = figure.SkinDef;
            _builtFinPx = finPx;
            _builtEyePx = eyePx;
            _builtTone = tone;
            _builtFront = front;
            if (_renderer.Configure(def, options, skin.PivotPx, skin.PxPerMetre, out string why)) return true;
            Debug.LogWarning($"[HeldCatchMesh] {why}: the fish stays a sprite.");
            return false;
        }

        /// <summary>The figure's overlay is padded by the fish's reach while it is drawn (its own claim,
        /// beside a rod's), and given back when it is not.</summary>
        private void KeepReach(IsoCharacterFigureRenderer figure) => KeepReach(figure, 0f);

        /// <summary>The pad, plus <paramref name="offHandMetres"/> when the fish is drawn off the hand (on the
        /// line), rounded up to <see cref="ReachStepMetres"/> so a fish swinging in does not re-write the
        /// overlay every frame.</summary>
        private void KeepReach(IsoCharacterFigureRenderer figure, float offHandMetres)
        {
            if (!ReferenceEquals(figure, _reachFigure) && _reachFigure != null)
                _reachFigure.SetHeldReachMetres(_reachClaimant, 0f);
            _reachFigure = figure;
            if (figure == null || _renderer == null) return;
            float reach = _renderer.TipLocal.magnitude;
            if (HeldUp) reach = Mathf.Ceil((reach + Mathf.Max(0f, offHandMetres)) / ReachStepMetres) * ReachStepMetres;
            figure.SetHeldReachMetres(_reachClaimant, reach);
        }

        /// <summary>The step a fish's pad off the hand is rounded up to (m): overlay bookkeeping, not a tunable.</summary>
        private const float ReachStepMetres = 0.25f;
    }
}
