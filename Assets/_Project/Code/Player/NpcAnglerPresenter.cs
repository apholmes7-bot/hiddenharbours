using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A villager's rod fight</b> (ADR 0053 §11): the line from his rod tip, the splashes, the fish at
    /// the surface and the fish in his hand, drawn with the very pieces the player's
    /// <see cref="RodFightPresenter"/> draws with (<see cref="RodLineStrand"/>, <see cref="RodSplashFlourish"/>,
    /// <see cref="SurfacedFishDrawer"/>, <see cref="LandedCatchHold"/>), one copy of each. Fed by pull from
    /// an <see cref="IAnglerStand"/>; never by the player's <see cref="FishingStateChanged"/>.
    ///
    /// <para><b>A function of the clock.</b> Nothing here accumulates time: every second a piece takes is
    /// the stand's seconds in the phase or an edge time on the figure's clock
    /// (<see cref="IGameClock.FlowSeconds"/>), so two runs at the same clock draw the same picture.</para>
    ///
    /// <para><b>No flourish on a stale edge</b> (review change 9). A splash fires only on an edge between
    /// two consecutive drawn frames: never on the first sample after attaching or after he was hidden, and
    /// never across a clock jump (a sleep skip, a seek). A frame that does not follow the last drawn one
    /// primes the surfaced fish (<see cref="SurfacedFishDrawer.Prime"/>) and forgets her motion.</para>
    ///
    /// <para><b>Where his look comes from.</b> Every number and the splash frames are the stand's
    /// <see cref="AnglerLook"/> (his activity Def); none is copied from the player's presenter. The fish's
    /// rung ladder and the landed fish's mesh table are the shared fish art table's
    /// (<see cref="FishArtLibrary.Shared"/>). His rod is the work prop his figure presenter already draws;
    /// the line leaves its tip (<see cref="CharacterFigurePresenter.WorkPropTipWorld"/>). Not drawn for a
    /// villager: a bobber, a load lean on the rod, the boil. In their place the fish herself is drawn coming to
    /// his bait and under the water through the deep fight, with the schools' swim art
    /// (<see cref="DrawApproach"/>).</para>
    /// </summary>
    [DefaultExecutionOrder(101)]   // after the figure presenter (100) poses him and draws his rod
    public sealed class NpcAnglerPresenter : MonoBehaviour, IAnglerFigure
    {
        /// <summary>How far two clock reads may disagree, in seconds, and still be one frame's step: float
        /// rounding of a phase's seconds against the double clock, not a tunable.</summary>
        private const double EdgeToleranceSeconds = 1e-3;

        private IAnglerStand _stand;
        private CharacterFigurePresenter _figure;
        private SpriteRenderer _bodySr, _fishSr, _splashSr, _approachSr, _bedShadowSr;
        private float _approachHeading;
        private Vector2 _landFrom;      // the line end last drawn to her in the surface fight
        private bool _landFromSet;
        private bool _underDrawn;      // this frame's fish under the water is drawn, at _underWorld
        private Vector2 _underWorld;
        private RodLineStrand _strand;
        private RodSplashFlourish _splash;
        private SurfacedFishDrawer _fish;
        private LandedCatchHold _land;

        private bool _drawnLast;
        private int _lastFrame = int.MinValue;
        private double _lastNow;
        private float _lastSeconds;
        private FishingState _last;
        private double _splashEdgeSeconds;
        private Vector2 _lastFar;
        private AnglerLook _look;   // the last look drawn with, so a splash can finish after the session

        /// <summary>True on a frame his line is drawn.</summary>
        public bool DrawsLine { get; private set; }

        /// <summary>The line, once built. For tests and plates.</summary>
        public LineRenderer Line => _strand?.Line;

        /// <summary>The fish at the surface, the splash, and the fish in hand. For tests and plates.</summary>
        public SpriteRenderer FishRenderer => _fishSr;

        /// <summary>Where the line's far end was put on the last drawn frame (her mouth while she is up),
        /// whether or not a rod was there to draw the line from. For tests and plates.</summary>
        public Vector2 LineFarEnd { get; private set; }
        public SpriteRenderer SplashRenderer => _splashSr;
        /// <summary>The fish swimming in to his bait, and under the water through the deep fight. For tests and
        /// plates.</summary>
        public SpriteRenderer ApproachRenderer => _approachSr;
        /// <summary>Her shadow on the bed, in clear shallow water. For tests and plates.</summary>
        public SpriteRenderer BedShadowRenderer => _bedShadowSr;
        public SurfacedFishDrawer Fish => _fish;
        public LandedCatchHold Land => _land;

        /// <summary>Where the landed fish was on the last drawn frame: on the line (hanging by her mouth from
        /// the line's end) or in his hand, as the held mesh; both false when she was drawn neither way (not
        /// landed, or the sprite fallback). For tests and plates.</summary>
        public bool LandedOnLine { get; private set; }
        public bool LandedInHand { get; private set; }

        /// <summary>Feed him from <paramref name="stand"/>. A new stand starts with no history.</summary>
        public void Bind(IAnglerStand stand)
        {
            if (!ReferenceEquals(stand, _stand)) _drawnLast = false;
            _stand = stand;
        }

        private void Awake() => EnsurePieces();

        private void EnsurePieces()
        {
            if (_fish != null) return;
            _bodySr = GetComponent<SpriteRenderer>();
            _figure = GetComponent<CharacterFigurePresenter>();
            _fishSr = MakeChild("NpcFishOnTheLine");
            _splashSr = MakeChild("NpcSplash");
            _approachSr = MakeChild("NpcFishComingIn");
            _bedShadowSr = MakeChild("NpcFishBedShadow");
            _splash = new RodSplashFlourish(_splashSr);
            _fish = new SurfacedFishDrawer(_fishSr);
            _land = new LandedCatchHold(transform);
        }

        private void OnDisable()
        {
            HideAll();
            _splash?.Stop();
        }

        private void OnDestroy() => _land?.Dispose();

        private void LateUpdate() => Present(Time.frameCount);

        /// <summary>
        /// Draw this frame. Public so tests can step frames in edit mode; <paramref name="frame"/> is the
        /// frame number, which is what "consecutive" is judged by.
        /// </summary>
        public void Present(int frame)
        {
            EnsurePieces();
            double now = GameServices.Clock != null ? GameServices.Clock.FlowSeconds : 0d;
            if (_stand == null || !_stand.TryGetAnglerState(out FishingState s, out float seconds) || !s.IsActive)
            {
                HideInteraction();
                RenderSplash(now, in _look);   // a landing's splash outlives the session's last beat
                _drawnLast = false;
                return;
            }
            AnglerLook look = _stand.Look;
            _look = look;
            Vector2 angler = transform.position;

            // One frame on from the last drawn one, on a clock that ran forward by about that step.
            bool samePhase = s.Phase == _last.Phase;
            bool consecutive = _drawnLast && frame == _lastFrame + 1 && now >= _lastNow
                               && (samePhase ? seconds >= _lastSeconds
                                             : seconds <= now - _lastNow + EdgeToleranceSeconds);

            if (_fish.Resolve(in s, null, null, GameServices.FishBehaviour, look.FallbackJumpPeriodSeconds))
            {
                FishArtLibrary table = FishArtLibrary.Shared;
                _land.Resolve(table != null ? table.CatchArt : null, s.FishId, s.WeightKg);
            }

            Vector2 fishPos = angler + new Vector2(s.FishOffsetX, s.FishOffsetY);
            if (consecutive && !samePhase)
            {
                if (s.Phase == FishingPhase.FightSurface) { _fish.OnSurfaced(); _fish.ResetMotion(fishPos); }
                switch (RodPresenterMath.SplashFor(in _last, in s))
                {
                    case RodSplashEdge.Touchdown: SplashAt(angler + new Vector2(s.CastAimX, s.CastAimY), look, now - seconds); break;
                    case RodSplashEdge.PulledUnder: SplashAt(angler + new Vector2(_last.CastAimX, _last.CastAimY), look, now - seconds); break;
                    case RodSplashEdge.Breaks: SplashAt(fishPos, look, now - seconds); break;
                    case RodSplashEdge.Result:
                    {
                        // Out of the surface fight the rings go where she left the water, unless that point is
                        // drawn inside his figure, where they read as rings round his waist: then none.
                        Vector2 at = RodPresenterMath.ResultSplashAt(in _last, angler, _lastFar);
                        FishFeelSettings feel = GameServices.Config != null ? GameServices.Config.FishFeel : FishFeelSettings.Default;
                        if (_last.Phase != FishingPhase.FightSurface
                            || !RodPresenterMath.InFisherFigure(at, angler, feel.FisherFigureHalfWidthM, feel.FisherFigureHeightM))
                            SplashAt(at, look, now - seconds);
                        break;
                    }
                }
            }
            else if (!consecutive)
            {
                _fish.ResetMotion(fishPos);
                if (s.Phase == FishingPhase.FightSurface) _fish.Prime(seconds);
            }

            DrawApproach(in s, seconds, in look, angler, now);
            Draw(in s, seconds, look, angler, frame, now, consecutive);
            RenderSplash(now, look);

            _last = s;
            _lastSeconds = seconds;
            _lastNow = now;
            _lastFrame = frame;
            _drawnLast = true;
        }

        /// <summary>
        /// LANDED AS A SPRITE, the fallback when <see cref="TryLandMesh"/> cannot draw her as the held mesh.
        /// Over <see cref="FishFeelSettings.LandLiftTravelSeconds"/> she travels hanging
        /// head-up from the water point where she left it INTO THE HAND that will hold her
        /// (<see cref="LandedCatchHold.TryHandWorld"/>, read off his figure as it is drawn this frame), in front
        /// (the rod's over-fisher rung); there the held fish takes over, in his hand. False from then on.
        /// When she will not be held as a mesh (no mesh figure, no held mesh for the catch) she goes to the
        /// hang point beside him instead (<see cref="RodPresenterMath.HangPoint"/>) and hangs there for
        /// <see cref="FishFeelSettings.LandHangSeconds"/>, as before. A landing not seen from the surface (a seek)
        /// starts her where she ends.
        /// </summary>
        private bool TryHang(float seconds, in AnglerLook look, Vector2 angler, Vector2 tip, out Vector2 grip)
        {
            FishFeelSettings feel = GameServices.Config != null ? GameServices.Config.FishFeel : FishFeelSettings.Default;
            grip = tip;
            Vector2 hang;
            if (_land.TryHandWorld(GameServices.Config, _figure != null ? _figure.AshoreFigure : null, out Vector2 hand))
            {
                if (!(seconds < feel.LandLiftTravelSeconds)) return false;   // in his hand
                hang = hand;
            }
            else
            {
                if (!(seconds < feel.LandLiftTravelSeconds + feel.LandHangSeconds)) return false;
                hang = RodPresenterMath.HangPoint(angler, tip, feel.LandHangSideM, feel.LandHangHeightM);
            }
            grip = RodPresenterMath.LiftGrip(_landFromSet ? _landFrom : hang, hang, seconds, feel.LandLiftTravelSeconds);
            int order = _bodySr != null ? _bodySr.sortingOrder + EffectSorting.RodOverFisherRungs : look.WaterElementOrder;
            int scale = Mathf.Max(1, look.FishDrawScale);
            if (!_fish.RenderHanging(grip, seconds, look.FishSecondsPerFrame, order, scale)) return false;
            ScaleFish(scale);
            return true;
        }

        /// <summary>
        /// LANDED, AS THE HELD MESH THROUGHOUT: she leaves the water hanging head-up by her mouth from the line's
        /// end, rises to hang under the rod tip and is swung in to his free hand, which takes her at
        /// <see cref="AnglerLook.LandTakeSeconds"/> (<see cref="RodPresenterMath.LandOnLinePoint"/>); from that
        /// frame she is held by the jaw in that hand, the same mesh at the same size and turn, so the take does
        /// not pop. The hand is chosen on the first landed frame and kept to the end of the landing. False (the
        /// sprite path then) when she cannot be a mesh: no mesh figure, no held mesh for the catch, the switch
        /// off. <paramref name="mouth"/> is where the line ends.
        /// </summary>
        private bool TryLandMesh(float seconds, in AnglerLook look, Vector2 tip, out Vector2 mouth, out bool onLine)
        {
            mouth = tip;
            onLine = false;
            GameConfig config = GameServices.Config;
            IsoCharacterFigureRenderer figure = _figure != null ? _figure.AshoreFigure : null;
            _land.StartFromFreeHand();   // a fresh pick (not yet locked) starts from the free hand
            // First seen after the take: the free hand, as a landing watched from the water exit holds her, not a
            // pick from wherever his hands are now (turned to show her, the rod hand can read nearer).
            if (!_land.HandLocked && seconds >= look.LandTakeSeconds) _land.LockFreeHand();
            if (figure == null || !_land.TryHandWorld(config, figure, out Vector2 hand)) return false;
            _land.HandLocked = true;   // chosen now, kept through the turn
            onLine = look.LandTakeSeconds > 0f && seconds < look.LandTakeSeconds;
            Vector2 at = hand;
            float swing = 0f;
            if (onLine)
            {
                Vector2 underTip = tip - new Vector2(0f, look.LandHookDropM);
                at = RodPresenterMath.LandOnLinePoint(_landFromSet ? _landFrom : underTip, underTip, hand, seconds,
                                                      look.LandTakeSeconds, look.LandUnderTipAt01);
                swing = RodPresenterMath.LandSwingDegrees(seconds, look.LandTakeSeconds, look.LandSwingDegrees,
                                                          look.LandSwingHz);
            }
            // Showing her, her flat side is turned to the camera (eased in and out by the beat, never a flip), and his
            // fist slides under her jaw as she turns, so her head stands clear above his hand.
            float faceCamera = !onLine && _stand is IAnglerShowCatch shows ? shows.ShowCatchFaceCamera01 : 0f;
            if (!_land.TryDrawHeldUp(config, figure, onLine, at, swing, faceCamera, look.ShowGripFromMouthM)) return false;
            mouth = _land.Mesh.MouthWorld;
            return true;
        }

        /// <summary>Her renderer at the look's whole-number fish scale, whatever the parent's scale.</summary>
        private void ScaleFish(int scale)
        {
            Vector3 parent = transform.lossyScale;
            _fishSr.transform.localScale = new Vector3(scale / NonZero(parent.x), scale / NonZero(parent.y), 1f);
        }

        private void Draw(in FishingState s, float seconds, in AnglerLook look, Vector2 angler, int frame,
                          double now, bool consecutive)
        {
            bool castPath = s.CastAimX * s.CastAimX + s.CastAimY * s.CastAimY > 1e-4f;
            RodElements show = RodPresenterMath.ElementsFor(s.Phase, castPath);
            bool rod = _figure != null && _figure.WorkPropDrawn;
            Vector2 tip = rod ? _figure.WorkPropTipWorld : angler;

            Vector2 far = tip;
            bool hanging = false, landMesh = false, onLine = false;
            if (s.Phase == FishingPhase.FightSurface)
            {
                _landFrom = angler + new Vector2(s.FishOffsetX, s.FishOffsetY);   // where she will leave the water
                _landFromSet = true;
            }
            else if (s.Phase != FishingPhase.Landed) _landFromSet = false;
            // The hand is chosen afresh on the first landed frame, or on any frame that does not follow the last
            // (a seek), so the same instant always holds her in the same hand.
            if (s.Phase != FishingPhase.Landed || !consecutive) _land.HandLocked = false;
            if ((show & RodElements.FishSurface) != 0)
            {
                float dt = consecutive ? (float)(now - _lastNow) : 0f;
                // Behind him while she is in the water beyond his feet, in front only short of them (Core
                // EffectSorting.FishOnLineOrder); with no body to sort by, the look's water order.
                int fishOrder = _bodySr != null
                    ? EffectSorting.FishOnLineOrder(_bodySr.sortingOrder, s.FishOffsetY)
                    : look.WaterElementOrder;
                // At his whole-number fish scale, the line still leaves the mouth of the frame drawn.
                int scale = Mathf.Max(1, look.FishDrawScale);
                far = _fish.Render(angler, in s, dt, seconds, seconds, look.FishSecondsPerFrame,
                                   look.FishDartSpeedMps, look.FishSpeedSmoothing01, fishOrder, scale,
                                   out bool splashDue, out Vector2 splashAt);
                if (splashDue && consecutive) SplashAt(splashAt, look, now, _fish.SplashFirstFrame);
                // The break's column and crown carry no fish; the line ends at the water point under them.
                if (s.Phase == FishingPhase.FightSurface && _fish.InBreakColumn(seconds, look.SplashFps,
                                                                                  look.SplashFrames != null ? look.SplashFrames.Length : 0))
                {
                    _fish.Hide();
                    far = angler + new Vector2(s.FishOffsetX, s.FishOffsetY);
                }
                if (_fishSr.enabled) ScaleFish(scale);
                // She leaves the water from where the line was last drawn to her, not from her logical point:
                // the first landed frame starts at the same line end, so the exit does not jump.
                if (s.Phase == FishingPhase.FightSurface) _landFrom = far;
            }
            else if (s.Phase == FishingPhase.Landed && TryLandMesh(seconds, in look, tip, out Vector2 mouth, out onLine))
            {
                // On the line or in his hand, always the mesh: never a sprite, never on her own.
                _fish.Hide();
                landMesh = true;
                far = onLine ? mouth : RodPresenterMath.UnhookedLineEnd(mouth, tip, seconds - look.LandTakeSeconds,
                                                                        look.LandUnhookSeconds, look.LandUnhookTailM);
            }
            else if (s.Phase == FishingPhase.Landed && TryHang(seconds, in look, angler, tip, out Vector2 grip))
            {
                hanging = true;
                far = grip;
            }
            else
            {
                _fish.Hide();
                if ((show & RodElements.FishShadow) != 0)
                    far = _underDrawn ? _underWorld : angler + new Vector2(s.FishOffsetX, s.FishOffsetY);
                else if (castPath)
                {
                    // The cast flies: held at the tip while the rod sweeps forward, then out along a lob to
                    // the landing spot, reached as the release ends (the touchdown splash lands there).
                    Vector2 landing = angler + new Vector2(s.CastAimX, s.CastAimY);
                    far = s.Phase == FishingPhase.Cast
                        ? RodPresenterMath.CastFlightPoint(tip, landing,
                                                           RodPresenterMath.CastFlight01(s.CastCharge01, look.CastLeaveAt01),
                                                           look.CastArcHeightM)
                        : landing;
                }
            }

            LineFarEnd = far;
            LandedOnLine = landMesh && onLine;
            LandedInHand = landMesh && !onLine;

            if (landMesh) { }   // drawn above
            else if ((show & RodElements.HeldFish) != 0 && !hanging)
            {
                GameConfig config = GameServices.Config;
                if (!_land.Wants(config) || !_land.TryDraw(config, _figure != null ? _figure.AshoreFigure : null))
                    _land.Hide();
                else LandedInHand = s.Phase == FishingPhase.Landed;
            }
            else _land.Hide();

            // Landed as the mesh, the hook is still in her mouth: the line runs to it, on the line and in hand.
            DrawsLine = rod && ((show & RodElements.Line) != 0 || hanging || landMesh);
            if (DrawsLine)
            {
                RodLineLook line = look.Line;
                _strand ??= new RodLineStrand(transform, look.LineWidthM, look.LineSegments);
                bool sorted = _bodySr != null;
                int order = sorted ? EffectSorting.OrderOver(SortedEffect.RodLine, _bodySr.sortingOrder) : 0;
                FishFeelSettings feel = GameServices.Config != null ? GameServices.Config.FishFeel : FishFeelSettings.Default;
                // Just landed from the cast, the line falls from its flying tightness to its waiting sag.
                float settle = s.Phase == FishingPhase.Waiting && look.CastSettleSeconds > 0f
                    ? Mathf.Clamp01(seconds / look.CastSettleSeconds) : 1f;
                // Her weight on it, she hangs from a tight line; once she is in hand it falls back to its sag
                // (the same settle, from the take).
                if (landMesh)
                    settle = onLine ? 0f
                           : look.CastSettleSeconds > 0f
                               ? Mathf.Clamp01((seconds - look.LandTakeSeconds) / look.CastSettleSeconds) : 1f;
                _strand.Render(tip, far, in s, in line, in feel, RodPresenterMath.FightLoad01(s.RodBend01, s.Tension01),
                               0f, seconds, sorted, order, settle);
                _lastFar = far;
            }
            else _strand?.Hide();
        }

        /// <summary>
        /// The fish coming to his bait (<see cref="AnglerApproachMath"/>) over the last of his wait, held at the
        /// bait through the bite, and under the water along the line through the deep fight; the surfaced fish
        /// takes over at her break. Drawn with the schools' own swim art (<see cref="SwimFishArt"/>); nothing
        /// when the look sets no approach, the stand names no fish, or the species has no swim art.
        /// </summary>
        private void DrawApproach(in FishingState s, float seconds, in AnglerLook look, Vector2 angler, double now)
        {
            _underDrawn = false;
            ISwimFishArt art = SwimFishArt.Service;
            AnglerApproachLook a = look.Approach;
            var bobber = new Vector2(s.CastAimX, s.CastAimY);
            string id = null;
            var pose = new ApproachPose { Offset = bobber, HeadingRadians = _approachHeading, FadeIn01 = 1f };
            bool show = false;
            if (art != null && a.Seconds > 0f)
            {
                float roll = art.PoseSeconds(SwimFishPose.Roll);
                if (s.Phase == FishingPhase.Waiting)
                {
                    if (_stand is IAnglerApproach coming && coming.TryGetApproach(out id, out float kg, out float toBite))
                        show = AnglerApproachMath.At(in a, bobber, toBite, FishFightSeed.For(id, kg), roll, out pose);
                }
                else if (!string.IsNullOrEmpty(s.FishId) && s.Phase == FishingPhase.Bite)
                {
                    id = s.FishId;
                    pose = AnglerApproachMath.AtTheBait(in a, bobber, FishFightSeed.For(id, s.WeightKg), seconds);
                    show = true;
                }
                else if (!string.IsNullOrEmpty(s.FishId) && s.Phase == FishingPhase.FightDeep)
                {
                    // Hooked: she thrashes along the line, drawn out from the bait to where the fight has her so
                    // the strike never jumps (the line follows her: see Draw).
                    id = s.FishId;
                    float blend = a.HookBlendSeconds > 0f ? Mathf.SmoothStep(0f, 1f, seconds / a.HookBlendSeconds) : 1f;
                    pose.Offset = Vector2.Lerp(bobber, new Vector2(s.FishOffsetX, s.FishOffsetY), blend);
                    pose.HeadingRadians = AnglerApproachMath.HeadingOf(new Vector2(s.FishRunDirX, s.FishRunDirY),
                                                                        _approachHeading);
                    pose.Pose = SwimFishPose.Thrash;
                    pose.PoseSeconds = seconds;
                    show = true;
                }
            }
            if (!show || !art.TrySwimCell(id, pose.Pose, pose.HeadingRadians, pose.PoseSeconds, out Sprite cell))
            {
                _approachSr.enabled = false;
                _bedShadowSr.enabled = false;
                return;
            }

            Vector2 world = angler + pose.Offset;
            float depth = WaterDepthAt(world);
            float water = a.DepthFadeM > 0f ? Mathf.Clamp01(depth / a.DepthFadeM) : 0f;
            float alpha = a.Alpha01 * pose.FadeIn01 * Mathf.Lerp(1f, a.DeepAlpha01, water);
            int scale = Mathf.Max(1, look.FishDrawScale);

            _approachHeading = pose.HeadingRadians;
            _approachSr.sprite = cell;
            _approachSr.sortingOrder = a.SortingOrder;
            // The body is drawn darker so her shape reads against the water; the flank flash (the roll, and the
            // thrash, whose frames flash her pale side) is drawn as baked.
            Color tint = pose.Pose == SwimFishPose.Roll || pose.Pose == SwimFishPose.Thrash ? Color.white : a.BodyTint;
            _approachSr.color = new Color(tint.r, tint.g, tint.b, alpha);
            Place(_approachSr, world, cell, scale);
            _approachSr.enabled = true;
            _underDrawn = true;
            _underWorld = Snap(world, cell, scale);

            // Her shadow on the bed, in clear shallow water: thrown away from her by the water under her.
            if (a.BedShadowMaxDepthM > 0f && depth < a.BedShadowMaxDepthM
                && art.TrySwimCell(id, SwimFishPose.Shadow, pose.HeadingRadians, pose.PoseSeconds, out Sprite shade))
            {
                float strength = 1f - Mathf.Clamp01(Mathf.Max(0f, depth) / a.BedShadowMaxDepthM);
                Color c = a.BedShadowColor;
                _bedShadowSr.sprite = shade;
                _bedShadowSr.sortingOrder = a.SortingOrder - 1;
                _bedShadowSr.color = new Color(c.r, c.g, c.b, c.a * strength * pose.FadeIn01);
                Place(_bedShadowSr, world + a.BedShadowOffsetPerM * Mathf.Max(0f, depth), shade, scale);
                _bedShadowSr.enabled = true;
            }
            else _bedShadowSr.enabled = false;
        }

        /// <summary>The water over the bed at <paramref name="world"/> now (m), the game's one depth rule; 0 with no
        /// tide or ground service (thin water: drawn plainly).</summary>
        private static float WaterDepthAt(Vector2 world)
        {
            IEnvironmentService env = GameServices.Environment;
            ITidalTerrain ground = GameServices.TidalTerrain;
            IGameClock clock = GameServices.Clock;
            if (env == null || ground == null || clock == null) return 0f;
            return TidalExposure.WaterDepth(env.WaterLevelAt(clock.TotalSeconds), ground.ElevationAt(world));
        }

        /// <summary>Put <paramref name="sr"/> at <paramref name="world"/>, on its art's pixel grid, at a whole-number
        /// scale of its art (so every art pixel is a square block; no resampling).</summary>
        private void Place(SpriteRenderer sr, Vector2 world, Sprite cell, int scale)
        {
            Vector2 at = Snap(world, cell, scale);
            sr.transform.position = new Vector3(at.x, at.y, transform.position.z);
            Vector3 parent = transform.lossyScale;
            sr.transform.localScale = new Vector3(scale / NonZero(parent.x), scale / NonZero(parent.y), 1f);
        }

        private static Vector2 Snap(Vector2 world, Sprite cell, int scale)
        {
            float ppu = cell != null && cell.pixelsPerUnit > 0f ? cell.pixelsPerUnit / scale : 0f;
            return ppu > 0f ? new Vector2(Mathf.Round(world.x * ppu) / ppu, Mathf.Round(world.y * ppu) / ppu) : world;
        }

        private static float NonZero(float v) => Mathf.Abs(v) > 1e-6f ? v : 1f;

        private void SplashAt(Vector2 pos, in AnglerLook look, double edgeSeconds, int firstFrame = 0)
        {
            if (_splash.Begin(pos, look.SplashFrames, firstFrame)) _splashEdgeSeconds = edgeSeconds;
        }

        private void RenderSplash(double now, in AnglerLook look)
        {
            if (!_splash.Active || look.SplashFrames == null || look.SplashFrames.Length == 0)
            {
                _splash.Stop();
                _splashSr.enabled = false;
                return;
            }
            bool sorted = _bodySr != null;
            // On the water behind him when it lands beyond his feet, in front only short of them.
            int order = sorted
                ? EffectSorting.RodSplashOrder(_bodySr.sortingOrder, _splash.Position.y - transform.position.y)
                : 0;
            _splash.Render((float)(now - _splashEdgeSeconds), look.SplashFrames, look.SplashFps, sorted, order,
                           onArtGrid: true);
        }

        private void HideInteraction()
        {
            DrawsLine = false;
            _strand?.Hide();
            if (_fishSr != null) _fishSr.enabled = false;
            _fish?.HideUnderwater();
            if (_approachSr != null) _approachSr.enabled = false;
            if (_bedShadowSr != null) _bedShadowSr.enabled = false;
            _underDrawn = false;
            _landFromSet = false;
            LandedOnLine = LandedInHand = false;
            if (_land != null) { _land.Hide(); _land.HandLocked = false; }
        }

        private void HideAll()
        {
            HideInteraction();
            _splash?.Hide();
        }

        private SpriteRenderer MakeChild(string childName)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.enabled = false;
            return sr;
        }
    }

    /// <summary>
    /// The Player implementation of <see cref="IAnglerPresentationService"/>: adds (or re-binds) one
    /// <see cref="NpcAnglerPresenter"/> on the host. Self-registered before the first scene loads, as Art's
    /// figure service is; a service already set (a test's) is left alone.
    /// </summary>
    public sealed class AnglerPresentationService : IAnglerPresentationService
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            if (AnglerPresentation.Service == null) AnglerPresentation.Service = new AnglerPresentationService();
        }

        public IAnglerFigure Attach(GameObject host, IAnglerStand stand)
        {
            if (host == null || stand == null) return null;
            if (!host.TryGetComponent(out NpcAnglerPresenter presenter))
                presenter = host.AddComponent<NpcAnglerPresenter>();
            presenter.Bind(stand);
            return presenter;
        }
    }
}
