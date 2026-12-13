using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The landed fish held up in the fisher's hand, as its mesh</b> (ADR 0053): which held mesh the
    /// catch is at its size rung, which hand it hangs from (the free left, unless that hand is behind the
    /// body at this facing, then the nearer one), and the <see cref="HeldCatchMesh"/> that draws it.
    /// Shared by every presenter that draws a landing; the figure is handed in by the caller each frame
    /// (the player's live mesh figure, a villager's own), so nothing here knows whose hand it is.
    /// </summary>
    public sealed class LandedCatchHold
    {
        private readonly Transform _home;
        private HeldCatchMesh _mesh;
        private HeldPropMeshDef _def;
        private float _scale = 1f;
        private string _socket = HeldPropSockets.LeftHandTool;

        /// <param name="home">The transform the mesh's driver is made under.</param>
        public LandedCatchHold(Transform home) { _home = home; }

        /// <summary>The landed-fish mesh driver, once made. For tests and plates.</summary>
        public HeldCatchMesh Mesh => _mesh;

        /// <summary>The hand socket the fish hangs from (sticky: it changes only when the other hand is
        /// clearly nearer the camera).</summary>
        public string Socket => _socket;

        /// <summary>Pick the held mesh for this catch at the sized kind the hands will carry it as, and
        /// start again from the free (left) hand.</summary>
        public void Resolve(CatchItemLibrary catchArt, string fishId, float weightKg)
        {
            _def = catchArt != null
                ? catchArt.HeldMeshFor(fishId, catchArt.SizedKindFor(fishId, weightKg), out _scale)
                : null;
            _socket = HeldPropSockets.LeftHandTool;
            HandLocked = false;
        }

        /// <summary>
        /// How long (m) the resolved catch is drawn when she is held up: her held mesh's longest side at the
        /// scale the hands draw her (<see cref="HeldCatchMesh.ReadableScale"/>). What the deep fight's shade is
        /// sized from, so the shape under the water is the fish that comes out of it. 0 with no held mesh.
        /// </summary>
        public float HeldLengthM(GameConfig config)
        {
            if (_def == null || _def.Mesh == null) return 0f;
            Vector3 size = _def.Mesh.bounds.size;
            float minPx = config != null ? config.HeldFishMinLengthPx : 0f;
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * HeldCatchMesh.ReadableScale(_def, _scale, minPx);
        }

        /// <summary>While true the hand is kept as it is (no swap to the nearer one): the caller locks it for a
        /// landing once the hand has been chosen, so the fish never jumps hands while he turns to show it.
        /// <see cref="Resolve"/> unlocks it.</summary>
        public bool HandLocked { get; set; }

        /// <summary>Start the hand's pick again from the free (left) hand, so a pick made fresh (a landing seen
        /// from its first frame, or sought into) is a function of the pose alone, not of the last landing.</summary>
        public void StartFromFreeHand()
        {
            if (!HandLocked) _socket = HeldPropSockets.LeftHandTool;
        }

        /// <summary>Hold her in the free (left) hand and keep it, with no swap by depth: for a landing first seen
        /// after the take (sought into, or walked into view), when the hand the show raises is the free one and a
        /// pick made from that later pose could put her in the rod hand.</summary>
        public void LockFreeHand()
        {
            _socket = HeldPropSockets.LeftHandTool;
            HandLocked = true;
        }

        /// <summary>
        /// Draw the fish held up by the jaw (<see cref="HeldCatchMesh.TryDrawHeldUp"/>): in the hand, or with
        /// <paramref name="onLine"/> on the line, its mouth at <paramref name="mouthWorld"/>, swung
        /// <paramref name="swingDegrees"/>, and turned <paramref name="faceCamera01"/> of the way to show its flat
        /// side to the camera, gripped <paramref name="gripFromMouthM"/> under her jaw as she turns (0 = by the
        /// mouth). False draws nothing.
        /// </summary>
        public bool TryDrawHeldUp(GameConfig config, IsoCharacterFigureRenderer figure, bool onLine,
                                  Vector2 mouthWorld, float swingDegrees, float faceCamera01 = 0f,
                                  float gripFromMouthM = 0f)
        {
            if (config == null || !config.MeshCatchInHand || _def == null)
            {
                Hide();
                return false;
            }
            _mesh ??= new HeldCatchMesh(_home, "LandedCatchMesh");
            PickHand(config, figure);
            float scale = HeldCatchMesh.ReadableScale(_def, _scale, config.HeldFishMinLengthPx);
            return _mesh.TryDrawHeldUp(config, _def, scale, _socket, figure, onLine, mouthWorld, swingDegrees,
                                       faceCamera01, gripFromMouthM);
        }

        /// <summary>
        /// LANDED, AS THE HELD MESH THROUGHOUT (shared by the wharf angler and the player): she leaves the water
        /// hanging head-up by her mouth from the line's end (<paramref name="landFrom"/>, where the line was last
        /// drawn to her, when <paramref name="landFromSet"/>), rises to hang under the rod tip and is swung in to
        /// the free hand, which takes her at <see cref="LandingHang.TakeSeconds"/>; from that frame she is held by
        /// the jaw in that hand, the same mesh at the same size and turn, so the take does not pop. The hand is
        /// chosen on the first landed frame and kept to the end of the landing (the caller unlocks it on a fresh
        /// landing). <paramref name="faceCamera01"/> turns her flat side to the camera once in hand. False (the
        /// caller's sprite path then) when she cannot be a mesh. <paramref name="mouth"/> is where the line ends.
        /// </summary>
        public bool TryDrawLanding(GameConfig config, IsoCharacterFigureRenderer figure, float seconds, Vector2 tip,
                                   Vector2 landFrom, bool landFromSet, in LandingHang hang, float faceCamera01,
                                   out Vector2 mouth, out bool onLine)
        {
            mouth = tip;
            onLine = false;
            StartFromFreeHand();   // a fresh pick (not yet locked) starts from the free hand
            // First seen after the take: the free hand, as a landing watched from the water exit holds her, not a
            // pick from wherever his hands are now (turned to show her, the rod hand can read nearer).
            if (!HandLocked && seconds >= hang.TakeSeconds) LockFreeHand();
            if (figure == null || !TryHandWorld(config, figure, out Vector2 hand)) return false;
            HandLocked = true;   // chosen now, kept through the turn
            onLine = hang.TakeSeconds > 0f && seconds < hang.TakeSeconds;
            Vector2 at = hand;
            float swing = 0f;
            if (onLine)
            {
                Vector2 underTip = tip - new Vector2(0f, hang.HookDropM);
                at = RodPresenterMath.LandOnLinePoint(landFromSet ? landFrom : underTip, underTip, hand, seconds,
                                                      hang.TakeSeconds, hang.UnderTipAt01);
                swing = RodPresenterMath.LandSwingDegrees(seconds, hang.TakeSeconds, hang.SwingDegrees, hang.SwingHz);
            }
            // Showing her, her flat side is turned to the camera (eased in and out by the beat, never a flip), and
            // the fist slides under her jaw as she turns, so her head stands clear above the hand.
            float face = onLine ? 0f : faceCamera01;
            if (!TryDrawHeldUp(config, figure, onLine, at, swing, face, hang.GripFromMouthM)) return false;
            mouth = _mesh.MouthWorld;
            return true;
        }

        /// <summary>Would <see cref="TryDraw"/> do anything: the switch is on and there is a mesh for
        /// this catch, or a mesh was made and must be told this frame's answer.</summary>
        public bool Wants(GameConfig config)
            => (config != null && config.MeshCatchInHand && _def != null) || _mesh != null;

        /// <summary>
        /// Draw the fish from its hand on <paramref name="figure"/> this frame (the figure posed for this
        /// frame, or null while the fisher is a sprite). False draws nothing; the caller shows its sprite.
        /// </summary>
        public bool TryDraw(GameConfig config, IsoCharacterFigureRenderer figure)
        {
            bool on = config != null && config.MeshCatchInHand && _def != null;
            if (!on && _mesh == null) return false;
            _mesh ??= new HeldCatchMesh(_home, "LandedCatchMesh");
            PickHand(config, figure);
            float scale = config != null
                ? HeldCatchMesh.ReadableScale(_def, _scale, config.HeldFishMinLengthPx)
                : _scale;
            return _mesh.TryDraw(config, _def, scale, _socket, 0, figure);
        }

        /// <summary>
        /// Where the hand that will hold the fish is drawn this frame (world x, y), by the same pick of hand as
        /// <see cref="TryDraw"/>: the point a lift out of the water should end at, so she arrives in the hand
        /// that then holds her. False when the fish will not be drawn in a hand (the switch off, no mesh for
        /// this catch, no mesh figure or no socket): the caller keeps its own hang point.
        /// </summary>
        public bool TryHandWorld(GameConfig config, IsoCharacterFigureRenderer figure, out Vector2 world)
        {
            world = default;
            if (config == null || !config.MeshCatchInHand || _def == null) return false;
            PickHand(config, figure);
            return HeldCatchMesh.TrySocketWorld(figure, _socket, out world);
        }

        /// <summary>From the free (left) hand, unless that hand is behind him at this facing: then the nearer
        /// one, so the fish he shows off is never hidden by his own body.</summary>
        private void PickHand(GameConfig config, IsoCharacterFigureRenderer figure)
        {
            if (HandLocked) return;
            string other = _socket == HeldPropSockets.LeftHandTool
                ? HeldPropSockets.RightHandTool : HeldPropSockets.LeftHandTool;
            if (config != null && HeldCatchMesh.TrySocketDepth(figure, _socket, out float here)
                && HeldCatchMesh.TrySocketDepth(figure, other, out float there))
                _socket = HeldCatchMesh.NearerSocket(_socket, other, here, there,
                                                     config.HeldFishHandSwapDepthMeters);
        }

        /// <summary>Stop drawing it (kept for the next landing).</summary>
        public void Hide()
        {
            if (_mesh != null && _mesh.Drawing) _mesh.Hide();
        }

        /// <summary>Destroy what was made.</summary>
        public void Dispose()
        {
            _mesh?.Dispose();
            _mesh = null;
        }
    }
}
