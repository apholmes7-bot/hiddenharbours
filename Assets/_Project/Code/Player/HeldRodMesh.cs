using HiddenHarbours.Art;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The rod as its baked facet mesh in the mesh figure's hand</b> (ADR 0053): the one place that
    /// decides, frame by frame, whether the rod can be drawn as a mesh, and poses it when it can. The
    /// fight presenter asks it first and draws its sprite rod only when this says no.
    ///
    /// <para><b>When it draws.</b> All of: the tool's Def asks for it
    /// (<see cref="ToolDef.DrawHeldMeshOnFigure"/>) and names a held mesh that is usable and plots a tip;
    /// a mesh figure is drawing him this frame; the clip it draws aims a tool of the mesh's family on
    /// some frame (the fisher's fishing clips aim the rod on every frame), or the Def asks for the
    /// carried placement (<see cref="ToolDef.DrawCarriedMeshOnFigure"/>: the rig's own held pose on the
    /// socket, D1, for idle, walk and a moving angler's gait); and the figure has the mount bone the
    /// Def names. Anything else is a refusal with a reason (<see cref="Refusal"/>), and the
    /// sprite rod draws exactly as before. Nothing here invents a pose or bakes a mesh.</para>
    ///
    /// <para><b>The pose is the rig's.</b> The grip is the mount bone's point on the frame drawn, and the
    /// aim is the clip's own tool key for that frame — the pitch and yaw the rig aimed the rod with —
    /// turned from the pitch and yaw the mesh was baked at (<see cref="HeldPropPose.FromBakedPose"/>). On
    /// a frame whose clip holds no tool, the nearest frame's aim is used. The bend the rig plots on the
    /// blank under load is not drawn (the mesh is baked straight); the fight's lean still is.</para>
    ///
    /// <para>Allocation-free per frame once the renderer is built (rule 7); the build runs once per held
    /// mesh, and again only if the figure it hung under was torn down with it.</para>
    /// </summary>
    public sealed class HeldRodMesh
    {
        /// <summary>Why the rod mesh did not draw this frame.</summary>
        public enum Refusal
        {
            None,
            SwitchOff,
            NoTool,
            ToolKeepsSprite,
            NoUsableMesh,
            NoBakedAim,
            NoMeshFigure,
            ClipAimsNoTool,
            NoMountBone,
            BuildFailed,
        }

        private readonly Transform _home;
        private readonly string _name;
        private readonly int _reachClaimant;
        private IsoFacetHeldPropRenderer _renderer;

        // Resolved once per Def / skin / clip, never per frame.
        private ToolDef _tool;
        private HeldPropMeshDef _def;
        private bool _defAimKnown, _defDrawable;
        private float _bakedPitch, _bakedYaw;
        private Vector3 _tipLocal = Vector3.up;
        private CharacterSkinDef _skin;
        private string _mountBoneId;
        private int _mountBone = CharacterSkinDef.NoBone;
        private string _clipKey;
        private CharacterSkinDef.ToolKey[] _clipTrack;
        private IsoCharacterFigureRenderer _reachFigure;

        /// <param name="home">Where the renderer's object is made and given back to when hidden.</param>
        public HeldRodMesh(Transform home) : this(home, "HeldRodMesh", IsoCharacterFigureRenderer.HeldReachTool) { }

        /// <summary>
        /// The same driver for any hand tool with a held mesh (the clam shovel): every rule here is read
        /// off the tool's Def, none is the rod's own. <paramref name="name"/> names the renderer object;
        /// <paramref name="reachClaimant"/> is the figure's overlay claim it pads
        /// (<see cref="IsoCharacterFigureRenderer.HeldReachHandTool"/> for a tool held beside the rod).
        /// </summary>
        public HeldRodMesh(Transform home, string name, int reachClaimant)
        {
            _home = home;
            _name = string.IsNullOrEmpty(name) ? "HeldRodMesh" : name;
            _reachClaimant = reachClaimant;
        }

        /// <summary>The reason of the last <see cref="TryDraw"/>.</summary>
        public Refusal LastRefusal { get; private set; } = Refusal.NoTool;

        /// <summary>True on a frame the mesh rod is drawn.</summary>
        public bool Drawing { get; private set; }

        /// <summary>True when the last resolve placed the prop in his hand at the Def's carried aim
        /// (<see cref="ToolDef.CarriedPitchDeg"/>, D1) because the clip drawn aims no tool, rather than at
        /// the clip's own tool key.</summary>
        public bool Carried { get; private set; }

        /// <summary>True when the last resolve slung the prop on his back (<see cref="ToolDef.StowOnBack"/>):
        /// he carries it but is not using it.</summary>
        public bool Stowed { get; private set; }

        /// <summary>True on a frame the prop is moving between his hand and his back.</summary>
        public bool Blending { get; private set; }

        /// <summary>What his hands are doing, as the presenter reads it off the hands each frame (never
        /// saved).</summary>
        public enum Use
        {
            /// <summary>Nothing else in his hands: the rod he carries stays in his hand on a free gait.</summary>
            Free,
            /// <summary>The other hand is busy, the rod is tucked away for a catch, or he is swimming: a rod
            /// whose Def asks for it (<see cref="ToolDef.StowOnBack"/>) rides his back.</summary>
            HandsBusy,
            /// <summary>He is fishing: the rod is in his hand, whatever the clip.</summary>
            Fishing,
            /// <summary>He reaches for something with one hand: what he carries stays in the hand it is in.</summary>
            Reaching,
        }

        /// <summary>The renderer, once built. For tests and plates.</summary>
        public IsoFacetHeldPropRenderer Renderer => _renderer;

        /// <summary>The held mesh drawn (or last resolved), or null.</summary>
        public HeldPropMeshDef Def => _def;

        /// <summary>The grip in world space this frame.</summary>
        public Vector2 GripWorld => _renderer != null ? (Vector2)_renderer.GripWorld : Vector2.zero;

        /// <summary>The tip in world space this frame, lean included.</summary>
        public Vector2 TipWorld => _renderer != null ? (Vector2)_renderer.TipWorld : Vector2.zero;

        /// <summary>
        /// Where the tool's tip is over the ground on the frame last drawn, while the clip AIMS it (the dig's
        /// stab, lever and lift; not carried, not slung): <paramref name="ground"/> is the world point of the
        /// figure's ground plane straight under the tip (its facet frame is +z up, the feet at z = 0), and
        /// <paramref name="lift"/> how far above that point the tip draws. False when nothing is drawn, the
        /// tool is carried or stowed, or the renderer is not under a figure. Allocation-free.
        /// </summary>
        public bool TryTipOverGround(out Vector2 ground, out float lift)
        {
            ground = Vector2.zero;
            lift = 0f;
            if (!Drawing || Carried || Stowed || _renderer == null) return false;
            Transform t = _renderer.transform;
            Transform facet = t.parent;
            if (facet == null || facet == _home) return false;
            _renderer.TipOverGround(out ground, out lift);
            return true;
        }

        /// <summary>
        /// Draw the rod on <paramref name="figure"/> this frame if everything it needs is there; otherwise
        /// hide it and say why. <paramref name="switchOn"/> is <see cref="GameConfig.MeshRodInHand"/>.
        /// </summary>
        public bool TryDraw(bool switchOn, ToolDef tool, IsoCharacterFigureRenderer figure, float lineWidthPx)
            => TryDraw(switchOn, tool, figure, lineWidthPx, Use.Free, 0f);

        /// <summary>
        /// As <see cref="TryDraw(bool, ToolDef, IsoCharacterFigureRenderer, float)"/>, told what his hands are
        /// doing (<paramref name="use"/>) so a rod he is not using rides his back, and how long the frame was
        /// (<paramref name="deltaSeconds"/>) for the short move between his hand and his back.
        /// </summary>
        public bool TryDraw(bool switchOn, ToolDef tool, IsoCharacterFigureRenderer figure, float lineWidthPx,
                            Use use, float deltaSeconds)
            => TryDraw(switchOn, tool, figure, lineWidthPx, use, deltaSeconds, null);

        /// <summary>
        /// As above, with the carried placement gripped at <paramref name="carriedMountBone"/> instead of the
        /// Def's mount (a tool carried in his LEFT hand rides <see cref="HeldPropSockets.LeftHandTool"/>). A
        /// clip that aims the tool always grips at the Def's mount: the rig aims a tool from that hand.
        /// Null keeps the Def's.
        /// </summary>
        public bool TryDraw(bool switchOn, ToolDef tool, IsoCharacterFigureRenderer figure, float lineWidthPx,
                            Use use, float deltaSeconds, string carriedMountBone)
        {
            _drawSeconds = deltaSeconds;
            Refusal r = Resolve(switchOn, tool, figure, use, carriedMountBone, out Vector3 grip, out Quaternion aim);
            if (r == Refusal.None && !EnsureRenderer(figure, lineWidthPx)) r = Refusal.BuildFailed;
            if (r == Refusal.None)
            {
                bool turned = Turned(tool, figure, ref aim);
                Blend(tool, figure, deltaSeconds, turned, ref grip, ref aim);
                aim = Laid(figure, aim);
                if (!_renderer.Mount(figure, grip, aim)) r = Refusal.NoMeshFigure;
            }
            LastRefusal = r;
            Drawing = r == Refusal.None;
            if (Drawing) KeepReach(figure);
            else Hide();
            return Drawing;
        }

        private float _lay01, _layAside;

        /// <summary>
        /// For the next draw: how far it is over from the way he carries it to flat on the ground, its tip away from
        /// him <paramref name="asideDegrees"/> clockwise of straight ahead. 0 is the carried pose.
        /// </summary>
        public void Lay(float amount01, float asideDegrees)
        {
            _lay01 = Mathf.Clamp01(amount01);
            _layAside = asideDegrees;
        }

        private Quaternion Laid(IsoCharacterFigureRenderer figure, Quaternion aim)
        {
            Vector3 tip = aim * _tipLocal;
            if (_lay01 <= 0f || figure.FacetTransform == null || tip.sqrMagnitude < 1e-8f) return aim;
            // The figure's frame: ahead is y, up is z; which x is his right depends on the picture's mirror.
            float r = _layAside * Mathf.Deg2Rad;
            float right = figure.FacetTransform.localToWorldMatrix.determinant < 0f ? -1f : 1f;
            Quaternion over = Quaternion.FromToRotation(tip, new Vector3(right * Mathf.Sin(r), Mathf.Cos(r), 0f));
            return Quaternion.Slerp(Quaternion.identity, over, _lay01) * aim;
        }

        private float? _onBack01;
        private bool _wasTurned;

        /// <summary>
        /// For the next draw: his hand is taking it to his back or from it, and it has turned this far over from the way
        /// he carries it (0) to the way it hangs there (1). Null = no hand is doing that.
        /// </summary>
        public void Turn(float? onBack01) => _onBack01 = onBack01;

        // By way of straight out behind him, so that a blade that points at the ground does not go through his body.
        private bool Turned(ToolDef tool, IsoCharacterFigureRenderer figure, ref Quaternion aim)
        {
            if (Stowed) { _way = default; _carryKept = false; }
            if (_onBack01 is not { } k || Stowed || !tool.StowOnBack) return _onBack01 != null;
            if (!TryStowedPose(tool, figure, out _, out Quaternion there, out Vector3 behind)) return false;
            // The way round is settled as he starts: how he carries it changes under the turn, and with its tip straight
            // out in front of him one way round is as near as the other, so asked again it could change sides: a leap.
            if (!_wasTurned) _way = default;
            aim = Between(aim, there, _tipLocal, behind, k, ref _way);
            return true;
        }

        private struct Way { public bool Set, Round; public Vector3 Tip; public Quaternion One; public float Roll; }

        private Way _way;

        /// <summary>From one aim to the other at an even pace: the tip goes by way of <paramref name="by"/> when that is
        /// nearer than going across, and the tool rolls about itself as it goes. Pure and allocation-free.</summary>
        public static Quaternion Between(Quaternion from, Quaternion to, Vector3 tip, Vector3 by, float k)
        {
            Way way = default;
            return Between(from, to, tip, by, k, ref way);
        }

        private static Quaternion Between(Quaternion from, Quaternion to, Vector3 tip, Vector3 by, float k, ref Way way)
        {
            Vector3 a = from * tip, b = to * tip;
            if (a.sqrMagnitude < 1e-8f) return Quaternion.Slerp(from, to, k);
            float whole = Vector3.Angle(a, b), first = 0f, second = whole;
            if (!way.Set)
            {
                way.Round = whole > StraightAcrossDeg && by.sqrMagnitude > 1e-8f;
                way.Tip = a;
                way.One = Quaternion.FromToRotation(a, by);
            }
            bool round = way.Round;
            Quaternion one = Quaternion.identity, start = Quaternion.identity;
            Vector3 middle = a;
            if (round)
            {
                first = Vector3.Angle(way.Tip, by);
                second = Vector3.Angle(by, b);
                start = Quaternion.FromToRotation(a, way.Tip);
                one = way.One * start;
                middle = one * a;
            }
            Quaternion two = Quaternion.FromToRotation(middle, b);
            float at = k * (first + second);
            Quaternion swing = at < first ? Quaternion.Slerp(Quaternion.identity, way.One, at / first) * Quaternion.Slerp(Quaternion.identity, start, at / first)
                                          : Quaternion.Slerp(Quaternion.identity, two, second > 0f ? (at - first) / second : 1f) * one;
            (to * Quaternion.Inverse(two * one * from)).ToAngleAxis(out float roll, out Vector3 axis);
            if (roll > 180f) roll -= 360f;
            if (Vector3.Dot(axis, b) < 0f) roll = -roll;
            if (way.Set) roll = way.Roll + Mathf.DeltaAngle(way.Roll, roll);
            way.Roll = roll;
            way.Set = true;
            return Quaternion.AngleAxis(roll * k, swing * a) * swing * from;
        }

        private const float StraightAcrossDeg = 110f;   // more than this and the short way is through him

        // The move between hand and back: the pose last drawn, and the blend under way. Presentation only:
        // it starts from what was drawn, so it never feeds the simulation.
        private bool _hasLast, _lastStowed, _lastOffHand, _lastFlipped, _blending;
        private Vector3 _lastGrip, _fromGrip;
        private Quaternion _lastAim = Quaternion.identity, _fromAim = Quaternion.identity;
        private float _blendClock;
        private int _gripBone = CharacterSkinDef.NoBone, _lastBone = CharacterSkinDef.NoBone, _fromBone = CharacterSkinDef.NoBone;
        private bool _gripMoves, _handOver;

        /// <summary>It is on its way from one of his hands to the other.</summary>
        public bool PassingHands => _blending && _gripMoves && _fromBone != CharacterSkinDef.NoBone && !Stowed;

        /// <summary>For the next draw: true or false = it is carried in the Def's other hand or not, whichever is
        /// nearer the camera; null = the nearer-hand rule. Used while he reaches, so it cannot change hands then.</summary>
        public void KeepInHand(bool? offHand) => _keptOffHand = offHand;

        private bool? _keptOffHand;

        private void Blend(ToolDef tool, IsoCharacterFigureRenderer figure, float dt, bool turned, ref Vector3 grip, ref Quaternion aim)
        {
            float seconds = tool != null ? tool.StowBlendSeconds : 0f;
            // A move between his back and his hand, or from one hand to the other, is blended the same short
            // way, so the tool never jumps.
            bool brokenOff = _wasTurned && !turned;
            _wasTurned = turned;
            if (_hasLast && turned && Stowed != _lastStowed)
            {
                // The hand turned it, so only the little between his palm and its place on his back is left.
                _fromGrip = _lastGrip - grip;
                _handOver = true;
                _blendClock = 0f;
                _blending = true;
            }
            else if (_handOver && _blending && _blendClock < seconds) { }
            else if (_hasLast && (brokenOff || Stowed != _lastStowed || CarriedInOffHand != _lastOffHand || PairYawFlipped != _lastFlipped)
                && seconds > 0f)
            {
                // Only its lean changes: the grip stays in the palm.
                bool moves = Stowed != _lastStowed || CarriedInOffHand != _lastOffHand;
                if (moves) { _fromGrip = _lastGrip; _fromBone = _blending && _gripMoves ? CharacterSkinDef.NoBone : _lastBone; }
                _gripMoves = moves || (_blending && _gripMoves);
                _fromAim = _lastAim;
                _blendClock = 0f;
                _blending = true;
                _handOver = false;
            }
            if (_blending)
            {
                _blendClock += Mathf.Max(0f, dt);
                float k = seconds > 0f ? Mathf.SmoothStep(0f, 1f, _blendClock / seconds) : 1f;
                if (_handOver)
                {
                    grip += _fromGrip * (1f - k);
                    if (k >= 1f) _handOver = _blending = false;
                }
                // From the hand it was in, where that hand is now.
                else if (_gripMoves && _fromBone != CharacterSkinDef.NoBone && figure.TryBonePoint(_fromBone, out Vector3 other)) _fromGrip = other;
                if (!_handOver && _blending)
                {
                    if (_gripMoves) grip = Vector3.Lerp(_fromGrip, grip, k);
                    aim = Quaternion.Slerp(_fromAim, aim, k);
                }
                if (k >= 1f) _blending = false;
            }
            Blending = _blending;
            _hasLast = true;
            _lastStowed = Stowed;
            _lastOffHand = CarriedInOffHand;
            _lastBone = _gripBone;
            _lastFlipped = PairYawFlipped;
            _lastGrip = grip;
            _lastAim = aim;
        }

        /// <summary>Lean the drawn rod in the picture about its grip (the fight's load lean).</summary>
        public void Lean(float degrees)
        {
            if (Drawing && _renderer != null) _renderer.LeanInPicture(degrees);
        }

        /// <summary>Stop drawing it.</summary>
        public void Hide()
        {
            Drawing = false;
            _hasLast = _blending = _handOver = _wasTurned = _carryKept = false;
            _carriedInOffHand = false;
            Blending = false;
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

        /// <summary>
        /// The decision and the pose, without touching a renderer: what <see cref="TryDraw"/> would do
        /// this frame. Public so the rule is testable on its own.
        /// </summary>
        public Refusal Resolve(bool switchOn, ToolDef tool, IsoCharacterFigureRenderer figure,
                               out Vector3 gripLocal, out Quaternion aimLocal)
            => Resolve(switchOn, tool, figure, Use.Free, out gripLocal, out aimLocal);

        /// <summary>The decision and the pose, told what his hands are doing (see <see cref="Use"/>).</summary>
        public Refusal Resolve(bool switchOn, ToolDef tool, IsoCharacterFigureRenderer figure, Use use,
                               out Vector3 gripLocal, out Quaternion aimLocal)
            => Resolve(switchOn, tool, figure, use, null, out gripLocal, out aimLocal);

        /// <summary>The decision and the pose, with the carried placement's grip bone named by the caller
        /// (see <see cref="TryDraw(bool, ToolDef, IsoCharacterFigureRenderer, float, Use, float, string)"/>).</summary>
        public Refusal Resolve(bool switchOn, ToolDef tool, IsoCharacterFigureRenderer figure, Use use,
                               string carriedMountBone, out Vector3 gripLocal, out Quaternion aimLocal)
        {
            gripLocal = Vector3.zero;
            aimLocal = Quaternion.identity;
            Carried = false;
            Stowed = false;
            CarriedInOffHand = false;
            PairYawFlipped = false;
            if (!switchOn) return Refusal.SwitchOff;
            if (tool == null) return Refusal.NoTool;
            if (!tool.DrawHeldMeshOnFigure) return Refusal.ToolKeepsSprite;

            ResolveDef(tool);
            if (_def == null || !_defDrawable) return Refusal.NoUsableMesh;
            if (!_defAimKnown) return Refusal.NoBakedAim;

            if (figure == null || !figure.IsConfigured || !figure.Visible || figure.SkinDef == null
                || string.IsNullOrEmpty(figure.DrawnStateKey))
                return Refusal.NoMeshFigure;

            ResolveSkin(figure.SkinDef, tool.HeldMeshMountBone);
            if (_mountBone == CharacterSkinDef.NoBone) return Refusal.NoMountBone;

            ResolveClip(figure.DrawnStateKey);
            bool aimed = HeldPropPose.TryNearestHeldKey(_clipTrack, figure.DrawnFrame, _def.Family,
                                                        out CharacterSkinDef.ToolKey key);
            // D1: a clip that aims no tool (idle, walk, a moving angler's gait) holds the prop at its
            // rig's own held pose on the socket, when the Def asks for it; otherwise the sprite keeps it.
            if (!aimed && !tool.DrawCarriedMeshOnFigure) return Refusal.ClipAimsNoTool;

            // Stowed on his back: a rod he carries but is not using. Never while he fishes, never on a clip
            // that aims it; otherwise when his hands are busy or the clip is not a free-handed gait (the
            // oars, the helm, a carry, the swim).
            // ⚠️ Sharing the pair (the caller names the hand it is IN), the body is drawn on the OTHER thing's
            // carry clip (walk_bucket): that is still a free gait on the rod's side, so the rod stays in its
            // hand. Owner playtest 2026-12-05: slung there, his rod hand was empty at every facing.
            bool freeSide = use == Use.Reaching || tool.CarriesInHandOn(figure.DrawnStateKey)
                            || (!string.IsNullOrEmpty(carriedMountBone) && tool.CarriesInHandOnCarryOf(figure.DrawnStateKey));
            bool stow = !aimed && tool.StowOnBack && use != Use.Fishing
                        && (use == Use.HandsBusy || !freeSide);
            _gripBone = CharacterSkinDef.NoBone;
            if (stow) return ResolveStowed(tool, figure, out gripLocal, out aimLocal);

            // In his hand: the grip is the palm socket on the frame drawn, every frame, so it follows the
            // hand bone; the aim is the clip's own tool key, or the Def's carried aim on a free gait.
            int gripBone = _mountBone;
            bool offHand = false;
            if (!aimed && !string.IsNullOrEmpty(carriedMountBone))
            {
                ResolveCarriedBone(figure.SkinDef, carriedMountBone);
                if (_carriedBone != CharacterSkinDef.NoBone) gripBone = _carriedBone;
                // A tool that already swaps hands by the nearer-hand rule angles out from the side it is on
                // (CarriedYawFor): named into that same other hand, it takes the same mirrored aim, or a rod in
                // the left hand leans across his chest.
                offHand = tool.CarryInNearerHand && _carriedBone != CharacterSkinDef.NoBone
                          && string.Equals(carriedMountBone, tool.CarriedOffHandMountBone, System.StringComparison.Ordinal);
            }
            else if (!aimed && tool.CarryInNearerHand)
            {
                // Carried in the hand you can see: the other hand takes it once its side of him is nearer the
                // camera by the Def's margin, and gives it back the same way, so a hand behind his body never
                // holds it. The side is read off bones that do not swing (the shoulders), never the hands.
                ResolveOffHandBone(figure.SkinDef, tool);
                if (_offHandBone != CharacterSkinDef.NoBone && _sideBone != CharacterSkinDef.NoBone
                    && _offSideBone != CharacterSkinDef.NoBone && figure.FacetTransform != null
                    && figure.TryBonePoint(_sideBone, out Vector3 mainPoint)
                    && figure.TryBonePoint(_offSideBone, out Vector3 offPoint))
                {
                    _carriedInOffHand = _keptOffHand ?? CarryInOffHand(_carriedInOffHand,
                                                       figure.FacetTransform.TransformPoint(mainPoint).z,
                                                       figure.FacetTransform.TransformPoint(offPoint).z,
                                                       tool.CarriedHandSwapDepthMetres,
                                                       FacingAway(figure), tool.CarriedOffHandFacingAwayMin);
                    offHand = _carriedInOffHand;
                    if (offHand) gripBone = _offHandBone;
                }
            }
            if (!figure.TryBonePoint(gripBone, out gripLocal)) return Refusal.NoMeshFigure;
            _gripBone = gripBone;
            Carried = !aimed;
            CarriedInOffHand = offHand;
            float carriedYaw = CarriedYawFor(tool, offHand);
            float carriedPitch = tool.CarriedPitchDeg;
            // Held in a NAMED hand (sharing the pair) the hand cannot swap to keep the rod readable. Two things
            // keep it reading in the hand that holds it at every heading: it leans OUT on screen from the side
            // of him its hand is on (never back across his body, where the body hides it: south-east with it in
            // the right hand, south-west in the left), and it is stood up where the carried aim would point it
            // down the camera's line of sight. Only a tool that normally keeps itself readable by swapping
            // hands (CarryInNearerHand) needs either.
            PairYawFlipped = false;
            if (!aimed && tool.CarryInNearerHand && !string.IsNullOrEmpty(carriedMountBone) && figure.FacetTransform != null)
            {
                ResolvePairChest(figure.SkinDef);
                if (_pairChestBone != CharacterSkinDef.NoBone && figure.TryBonePoint(_pairChestBone, out Vector3 chest))
                {
                    Transform facet = figure.FacetTransform;
                    float handOut = facet.TransformPoint(gripLocal).x - facet.TransformPoint(chest).x;
                    LastHandOutX = handOut;
                    carriedYaw = OutwardYaw(facet, _bakedPitch, _bakedYaw, _tipLocal, carriedPitch, carriedYaw, handOut,
                                           tool.CarriedSideMinMetres, tool.CarriedMinOutShare,
                                           tool.CarriedPitchStepDeg, out bool flipped);
                    PairYawFlipped = flipped;
                }
                carriedPitch = ReadablePitch(tool, figure.FacetTransform, _bakedPitch, _bakedYaw, _tipLocal, carriedYaw);
            }
            if (!aimed) KeepCarry(ref carriedYaw, ref carriedPitch);
            LastCarriedPitch = aimed ? float.NaN : carriedPitch;
            aimLocal = aimed ? HeldPropPose.FromBakedPose(_bakedPitch, _bakedYaw, key.Pitch, key.Yaw)
                             : HeldPropPose.FromBakedPose(_bakedPitch, _bakedYaw, carriedPitch, carriedYaw);
            return Refusal.None;
        }

        // Which way a tool leans out in a named hand is chosen afresh from where that hand is, in steps. While the hand
        // takes it to his back or from it, the hand crosses in front of him: it then goes to a new choice, not to it at once.
        private const float CarryTurnDegreesPerSecond = 240f;
        private bool _carryKept;
        private float _keptYaw, _keptPitch, _drawSeconds;

        private void KeepCarry(ref float yaw, ref float pitch)
        {
            if (_onBack01 != null && _carryKept)
            {
                yaw = Mathf.MoveTowards(_keptYaw, yaw, CarryTurnDegreesPerSecond * _drawSeconds);
                pitch = Mathf.MoveTowards(_keptPitch, pitch, CarryTurnDegreesPerSecond * _drawSeconds);
            }
            _keptYaw = yaw;
            _keptPitch = pitch;
            _carryKept = true;
        }

        /// <summary>True when the last resolve turned a named-hand carry's yaw over so it leans out on screen
        /// (<see cref="OutwardYaw"/>). For tests and plates.</summary>
        public bool PairYawFlipped { get; private set; }

        /// <summary>The named hand's screen x less the chest's on the last resolve. For plates.</summary>
        public float LastHandOutX { get; private set; }

        /// <summary>
        /// The carried yaw for a tool held in a named hand, turned so the tool leans OUT on screen on the side
        /// its hand is on (<paramref name="handOutX"/>: the hand's screen x less the chest's): of the yaw and its
        /// mirror, the one that leans further out, then opened toward his side in <paramref name="stepDeg"/>
        /// steps (up to 90 degrees, straight out from his side) until the tip is at least
        /// <paramref name="minOutShare"/> of the tool's length out from the hand on screen. The given yaw when
        /// the hand is not beside him on screen (side-on, |handOutX| under <paramref name="minSideMetres"/>).
        /// Pure and allocation-free.
        /// </summary>
        public static float OutwardYaw(Transform facet, float bakedPitchDeg, float bakedYawDeg, Vector3 tipLocal,
                                       float pitchDeg, float yawDeg, float handOutX, float minSideMetres,
                                       float minOutShare, float stepDeg, out bool flipped)
        {
            flipped = false;
            if (facet == null || Mathf.Abs(handOutX) < Mathf.Max(1e-4f, minSideMetres)) return yawDeg;
            float side = Mathf.Sign(handOutX);
            float sign = yawDeg >= 0f ? 1f : -1f;
            float magnitude = Mathf.Abs(yawDeg);
            float own = ScreenTip(facet, bakedPitchDeg, bakedYawDeg, tipLocal, pitchDeg, sign * magnitude).x * side;
            float mirror = ScreenTip(facet, bakedPitchDeg, bakedYawDeg, tipLocal, pitchDeg, -sign * magnitude).x * side;
            if (mirror > own) { sign = -sign; flipped = true; }
            float need = Mathf.Max(0f, minOutShare) * tipLocal.magnitude;
            float step = Mathf.Max(1f, stepDeg);
            for (float m = magnitude; ; m = Mathf.Min(90f, m + step))
            {
                if (ScreenTip(facet, bakedPitchDeg, bakedYawDeg, tipLocal, pitchDeg, sign * m).x * side >= need || m >= 90f)
                    return sign * m;
            }
        }
        /// <summary>The mesh's tip from its grip, in world, at a carried aim: the exact turn the renderer is
        /// given (<see cref="HeldPropPose.FromBakedPose"/>) applied to the mesh's own tip.</summary>
        public static Vector3 ScreenTip(Transform facet, float bakedPitchDeg, float bakedYawDeg, Vector3 tipLocal,
                                        float pitchDeg, float yawDeg)
            => facet.TransformVector(HeldPropPose.FromBakedPose(bakedPitchDeg, bakedYawDeg, pitchDeg, yawDeg) * tipLocal);

        private void ResolvePairChest(CharacterSkinDef skin)
        {
            if (ReferenceEquals(skin, _pairChestSkin)) return;
            _pairChestSkin = skin;
            _pairChestBone = skin.IndexOfBone(ChestBoneId);
        }

        private CharacterSkinDef _pairChestSkin;
        private int _pairChestBone = CharacterSkinDef.NoBone;

        /// <summary>The carried pitch the last resolve drew at (NaN on a clip that aims the tool). For plates.</summary>
        public float LastCarriedPitch { get; private set; } = float.NaN;

        /// <summary>
        /// The carried pitch, raised in the Def's steps toward upright until the tool's length on screen is at
        /// least <see cref="ToolDef.CarriedMinScreenShare"/> of an upright one's: the Def's own pitch whenever
        /// that already reads. Pure and allocation-free; the Def's pitch when there is no facet frame.
        /// </summary>
        public static float ReadablePitch(ToolDef tool, Transform facet, float bakedPitchDeg, float bakedYawDeg,
                                          Vector3 tipLocal, float yawDeg)
        {
            float pitch = tool.CarriedPitchDeg;
            if (facet == null || tool.CarriedMinScreenShare <= 0f) return pitch;
            Vector3 up = facet.TransformVector(Vector3.forward) * tipLocal.magnitude;
            float upLength = new Vector2(up.x, up.y).magnitude;
            if (upLength < 1e-6f) return pitch;
            float step = Mathf.Max(1f, tool.CarriedPitchStepDeg);
            while (pitch < 90f)
            {
                Vector3 d = ScreenTip(facet, bakedPitchDeg, bakedYawDeg, tipLocal, pitch, yawDeg);
                if (new Vector2(d.x, d.y).magnitude >= tool.CarriedMinScreenShare * upLength) break;
                pitch = Mathf.Min(90f, pitch + step);
            }
            return pitch;
        }

        /// <summary>
        /// Which hand carries the tool next (<see cref="ToolDef.CarryInNearerHand"/>): true for the other
        /// hand. It changes hands only when the other hand is nearer the camera (smaller world z) than the
        /// one holding it by more than <paramref name="swapDepth"/>; otherwise it stays where it is. The same
        /// rule the landed catch uses (<see cref="HeldCatchMesh.NearerSocket"/>).
        /// </summary>
        public static bool CarryInOffHand(bool inOffHandNow, float mainDepth, float offDepth, float swapDepth)
        {
            float holding = inOffHandNow ? offDepth : mainDepth;
            float other = inOffHandNow ? mainDepth : offDepth;
            return other < holding - Mathf.Max(0f, swapDepth) ? !inOffHandNow : inOffHandNow;
        }

        /// <summary>
        /// The hand a rod taken up while he faces <paramref name="headingDegrees"/> will be carried in: the nearer one,
        /// as the rule below has it once he stands with it.
        /// </summary>
        public static CarryHandSide HandForHeading(ToolDef tool, float headingDegrees)
        {
            float r = headingDegrees * Mathf.Deg2Rad;
            return tool != null && tool.CarryInNearerHand && Mathf.Sin(r) < -LeftIsNearerFrom
                   && Mathf.Cos(r) >= tool.CarriedOffHandFacingAwayMin ? CarryHandSide.Left : CarryHandSide.Right;
        }

        private const float LeftIsNearerFrom = 0.35f;   // between straight away from the camera and the next heading round

        /// <summary>
        /// As <see cref="CarryInOffHand(bool, float, float, float)"/>, gated by his facing: while he faces the
        /// camera more than <paramref name="facingAwayMin"/> allows (<paramref name="facingAway"/> under it,
        /// -1 straight at the camera, 1 straight away) the mount hand carries it, whatever the depths.
        /// </summary>
        public static bool CarryInOffHand(bool inOffHandNow, float mainDepth, float offDepth, float swapDepth,
                                          float facingAway, float facingAwayMin)
            => facingAway >= facingAwayMin && CarryInOffHand(inOffHandNow, mainDepth, offDepth, swapDepth);

        /// <summary>His facing's share along the camera's depth on the frame drawn: the chest's forward (the
        /// rig's +y) taken through the facet child, mirror included; -1 straight at the camera, 1 straight
        /// away, 0 side-on. 0 when the figure has no chest.</summary>
        public float FacingAway(IsoCharacterFigureRenderer figure)
        {
            if (_facingBone == CharacterSkinDef.NoBone || figure.FacetTransform == null
                || !figure.TryBoneFrame(_facingBone, out Vector3 at, out Quaternion frame))
                return 0f;
            Transform t = figure.FacetTransform;
            Vector3 forward = t.TransformPoint(at + frame * Vector3.up) - t.TransformPoint(at);
            float length = forward.magnitude;
            return length > 1e-6f ? forward.z / length : 0f;
        }

        /// <summary>The carried aim's yaw for the hand holding it: the Def's in the mount hand, mirrored in
        /// the other, so the tool angles out from the side it is held on.</summary>
        public static float CarriedYawFor(ToolDef tool, bool offHand)
            => tool == null ? 0f : offHand ? -tool.CarriedYawDeg : tool.CarriedYawDeg;

        /// <summary>
        /// Whether a tool's old SPRITE may draw this frame. Never while a mesh figure draws him and the tool's
        /// Def draws its held mesh on the figure (the switch on): the mesh is the tool's only look on a mesh
        /// figure, so a frame the mesh cannot draw shows no tool rather than the old sprite. While his body is
        /// a sprite the sprite tool still draws.
        /// </summary>
        public static bool SpriteMayDraw(bool switchOn, ToolDef tool, bool meshFigureDraws)
            => !(switchOn && meshFigureDraws && tool != null && tool.DrawHeldMeshOnFigure);

        /// <summary>True when the last resolve carried the prop in the Def's other hand
        /// (<see cref="ToolDef.CarriedOffHandMountBone"/>) because that hand was nearer the camera.</summary>
        public bool CarriedInOffHand { get; private set; }

        private bool _carriedInOffHand;

        private void ResolveOffHandBone(CharacterSkinDef skin, ToolDef tool)
        {
            // Once per skin and Def: the Def's strings are read here and nowhere per frame.
            if (ReferenceEquals(skin, _offHandSkin) && ReferenceEquals(tool, _offHandTool)) return;
            _offHandSkin = skin;
            _offHandTool = tool;
            _offHandBone = BoneOrNone(skin, tool.CarriedOffHandMountBone);
            _sideBone = string.IsNullOrEmpty(tool.CarriedSideBone) ? skin.IndexOfBone(tool.HeldMeshMountBone)
                                                                  : BoneOrNone(skin, tool.CarriedSideBone);
            _offSideBone = string.IsNullOrEmpty(tool.CarriedOffSideBone) ? _offHandBone
                                                                         : BoneOrNone(skin, tool.CarriedOffSideBone);
            _facingBone = skin.IndexOfBone(ChestBoneId);
        }

        private static int BoneOrNone(CharacterSkinDef skin, string boneId)
            => string.IsNullOrEmpty(boneId) ? CharacterSkinDef.NoBone : skin.IndexOfBone(boneId);

        private CharacterSkinDef _offHandSkin;
        private ToolDef _offHandTool;
        private int _offHandBone = CharacterSkinDef.NoBone;
        private int _sideBone = CharacterSkinDef.NoBone, _offSideBone = CharacterSkinDef.NoBone;
        private int _facingBone = CharacterSkinDef.NoBone;

        /// <summary>
        /// The slung pose: the rig's back mount (its +y is the slung axis, set by the rig on the chest), the
        /// grip moved along that axis and off his back by the Def's numbers, and the mesh turned so its own
        /// axis and roll are the mount's.
        /// </summary>
        private Refusal ResolveStowed(ToolDef tool, IsoCharacterFigureRenderer figure,
                                      out Vector3 gripLocal, out Quaternion aimLocal)
        {
            bool there = TryStowedPose(tool, figure, out gripLocal, out aimLocal, out _);
            if (_stowBone == CharacterSkinDef.NoBone) return Refusal.NoMountBone;
            if (!there) return Refusal.NoMeshFigure;
            Stowed = true;
            return Refusal.None;
        }

        private bool TryStowedPose(ToolDef tool, IsoCharacterFigureRenderer figure,
                                   out Vector3 gripLocal, out Quaternion aimLocal, out Vector3 behind)
        {
            gripLocal = behind = Vector3.zero;
            aimLocal = Quaternion.identity;
            ResolveStowBone(figure.SkinDef, tool.StowMountBone);
            if (_stowBone == CharacterSkinDef.NoBone
                || !figure.TryBoneFrame(_stowBone, out Vector3 mount, out Quaternion frame)) return false;
            Vector3 axis = frame * Vector3.up;
            // Off his back: the chest's own backward (the rig's +y is forward); without a chest, the mount's.
            Vector3 outward = _chestBone != CharacterSkinDef.NoBone
                              && figure.TryBoneFrame(_chestBone, out _, out Quaternion chest)
                ? chest * Vector3.down
                : frame * Vector3.back;
            behind = outward.normalized;
            gripLocal = mount + axis * tool.StowGripAlongMetres + behind * tool.StowStandOffMetres;
            aimLocal = frame * Quaternion.Inverse(HeldPropPose.ToolRotation(_bakedPitch, _bakedYaw));
            return true;
        }

        private void ResolveCarriedBone(CharacterSkinDef skin, string boneId)
        {
            if (ReferenceEquals(skin, _carriedSkin) && string.Equals(boneId, _carriedBoneId, System.StringComparison.Ordinal))
                return;
            _carriedSkin = skin;
            _carriedBoneId = boneId;
            _carriedBone = skin.IndexOfBone(boneId);
        }

        private CharacterSkinDef _carriedSkin;
        private string _carriedBoneId;
        private int _carriedBone = CharacterSkinDef.NoBone;

        private void ResolveStowBone(CharacterSkinDef skin, string boneId)
        {
            if (ReferenceEquals(skin, _stowSkin) && string.Equals(boneId, _stowBoneId, System.StringComparison.Ordinal))
                return;
            _stowSkin = skin;
            _stowBoneId = boneId;
            _stowBone = string.IsNullOrEmpty(boneId) ? CharacterSkinDef.NoBone : skin.IndexOfBone(boneId);
            _chestBone = skin.IndexOfBone(ChestBoneId);
        }

        /// <summary>The rig's chest bone: the back mount's parent, whose backward is "off his back".</summary>
        public const string ChestBoneId = "chest";

        private CharacterSkinDef _stowSkin;
        private string _stowBoneId;
        private int _stowBone = CharacterSkinDef.NoBone, _chestBone = CharacterSkinDef.NoBone;

        private void ResolveDef(ToolDef tool)
        {
            if (ReferenceEquals(tool, _tool) && _def != null) return;
            _tool = tool;
            _def = tool.HeldMeshFor(tool.HeldMeshVariant);
            _defDrawable = _def != null && _def.IsUsable() && HeldPropPose.TryTipLocal(_def, out _tipLocal);
            _defAimKnown = _def != null && HeldPropPose.TryParseSourcePose(_def.SourcePose, out _bakedPitch, out _bakedYaw);
        }

        private void ResolveSkin(CharacterSkinDef skin, string boneId)
        {
            if (ReferenceEquals(skin, _skin) && string.Equals(boneId, _mountBoneId, System.StringComparison.Ordinal))
                return;
            _skin = skin;
            _mountBoneId = boneId;
            _mountBone = skin.IndexOfBone(boneId);
            _clipKey = null;
            _clipTrack = null;
        }

        private void ResolveClip(string key)
        {
            // A clip key is the figure's own string reference while it holds a clip, so the lookup runs
            // once per clip change, not per frame.
            if (ReferenceEquals(key, _clipKey)) return;
            _clipKey = key;
            _clipTrack = _skin != null && _skin.TryGetClip(key, out CharacterSkinDef.SkinClip clip) ? clip.Tool : null;
        }

        private bool EnsureRenderer(IsoCharacterFigureRenderer figure, float lineWidthPx)
        {
            if (_renderer != null && ReferenceEquals(_renderer.Def, _def) && _renderer.IsConfigured) return true;
            if (_renderer == null)
            {
                var go = new GameObject(_name) { hideFlags = HideFlags.DontSave };
                if (_home != null)
                {
                    go.transform.SetParent(_home, false);
                    go.layer = _home.gameObject.layer;
                }
                _renderer = go.AddComponent<IsoFacetHeldPropRenderer>();
            }
            CharacterSkinDef skin = figure.SkinDef;
            if (_renderer.Configure(_def, lineWidthPx, skin.PivotPx, skin.PxPerMetre, out string why)) return true;
            Debug.LogWarning($"[{_name}] {why}: the {(_tool != null ? _tool.DisplayName : "tool")} stays a sprite.");
            return false;
        }

        /// <summary>Ashore the figure's overlay is the window the facet pass composites through, so it is
        /// padded by the rod's length while the rod is drawn, and given back when it is not.</summary>
        private void KeepReach(IsoCharacterFigureRenderer figure)
        {
            if (!ReferenceEquals(figure, _reachFigure) && _reachFigure != null)
                _reachFigure.SetHeldReachMetres(_reachClaimant, 0f);
            _reachFigure = figure;
            if (figure != null && _renderer != null)
                figure.SetHeldReachMetres(_reachClaimant, _renderer.TipLocal.magnitude);
        }
    }
}
