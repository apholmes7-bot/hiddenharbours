using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Boats;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>The skipper ashore with her crates</b>: the figure on the ladder and the wharf while she lands the
    /// day's catch, the crate in her hands, and the crates put down at the buyer's counter. Every frame is a
    /// lookup on the clock (<see cref="NpcPotLanding"/>); nothing is saved. While she is ashore the figure on
    /// the boat is hidden, so there is only ever one of her.
    ///
    /// <para><b>The ladder.</b> The load waits at the top while she uses both hands. A fitted
    /// washboard uses the same crossing as the player. Otherwise she steps from the drawn rail to
    /// the ladder and climbs the timed rung leg. Both paths are sampled by <see cref="Place"/>
    /// after the hull has posed itself and before the figure presenter reads her.</para>
    ///
    /// <para>Renderers are made at binding and reused; a frame allocates nothing. The figure is sorted by its
    /// feet on the shared decor band (<see cref="SortingBands"/>), like everything else that stands on the
    /// wharf; the crate in her hands is in front of her or behind her by the way she faces.</para>
    /// </summary>
    public sealed class NpcPotLandingWalk : ICharacterFigureAshoreClipStand
    {
        private readonly NpcPotDayDef _def;
        private readonly CharacterVisualDef _visual;
        private readonly SpriteRenderer _aboard;
        private readonly Transform _hull;
        private readonly NpcPotDeck _deck;
        private readonly GameObject _root;
        private readonly Transform _figure;
        private readonly SpriteRenderer _body;
        private readonly IsoCharacterSprite _iso;
        private readonly SpriteRenderer _inHands;
        private readonly SkipperCrate _load;
        private readonly SpriteRenderer[] _atCounter;
        private bool _aboardHidden;
        private bool _onLadder;
        private bool _climbing;
        private CharacterClip _ladderClip = CharacterClip.LadderDown;
        private float _ladderProgress;
        private double _now;
        private readonly MooredBoat _boat;
        private readonly IHullTideRide _ride;
        private IHullMeshRenderer _mesh;
        private Renderer _rail;
        public Renderer ForegroundAgainst { get; private set; }
        public WashboardCrossing.Stage? CrossingStage { get; private set; }
        public float RungLoops { get; private set; }
        private NpcLandingMoment _moment;
        private bool _ashore;

        public IsoCharacterSprite FigureCharacter => _iso;
        public Transform FigureHull => null;
        public Vector3 FigureStandRigMetres => Vector3.zero;
        public float FigureDeckBearingDegrees => 0f;
        public string FigureKey => _def.OwnerId;

        /// <summary>The fitted crossing drives every stage. The ordinary ladder drives just the rungs.</summary>
        public bool TryGetFigureClip(out CharacterClip clip, out float progress)
        {
            clip = _ladderClip;
            progress = _ladderProgress;
            return _onLadder && (_climbing || CrossingStage.HasValue) && clip != CharacterClip.None;
        }

        /// <summary>True while the figure on the wharf is the one drawn.</summary>
        public bool IsAshore => _body.enabled;
        /// <summary>Where the ashore figure stands, world metres.</summary>
        public Vector2 Position => _figure.position;
        /// <summary>The crate in her hands ashore; disabled when her hands are empty.</summary>
        public SpriteRenderer InHands => _inHands;
        /// <summary>Between her hands as last drawn with a crate.</summary>
        public Vector2 HandsAt => _load.Hands;
        public SpriteRenderer AtLadderTop { get; }
        /// <summary>The ashore figure's renderer (its order is the one the crate keys off).</summary>
        public SpriteRenderer Body => _body;
        /// <summary>The step last drawn.</summary>
        public NpcLandingStep Step { get; private set; }
        /// <summary>True on the frames she is on the rungs themselves (not stepping to or off the ladder).</summary>
        public bool Climbing => _onLadder && _climbing;
        public int GradeCount => _atCounter.Length;
        /// <summary>True when the crate for <paramref name="grade"/> is drawn at the buyer's counter.</summary>
        public bool ShownAtCounter(int grade) => grade >= 0 && grade < _atCounter.Length && _atCounter[grade].enabled;

        /// <param name="aboard">The figure's renderer on the boat, hidden while she is ashore. May be null.</param>
        /// <param name="hull">Her hull. May be null.</param>
        /// <param name="deck">Her drawn deck: where the foot of the ladder is this frame. May be null (the hull's
        /// transform is used then).</param>
        public NpcPotLandingWalk(NpcPotDayDef def, CharacterVisualDef skipper, SpriteRenderer aboard, Transform hull,
                                 Transform parent, float z, NpcPotDeck deck = null)
        {
            _def = def;
            _visual = skipper;
            _aboard = aboard;
            _hull = hull;
            if (hull != null)
            {
                _boat = hull.GetComponent<MooredBoat>();
                _ride = hull.GetComponent<IHullTideRide>();
            }
            _deck = deck;
            _root = new GameObject("NpcPotLanding_" + def.Id);
            _root.transform.SetParent(parent, worldPositionStays: true);

            var figure = new GameObject("SkipperAshore");
            _figure = figure.transform;
            _figure.SetParent(_root.transform, worldPositionStays: true);
            _figure.position = new Vector3(def.BerthPosition.x, def.BerthPosition.y, z);
            _body = figure.AddComponent<SpriteRenderer>();
            _iso = figure.AddComponent<IsoCharacterSprite>();
            if (skipper != null) _iso.Configure(skipper);
            _iso.HoldSpeed(0f);
            _iso.RequireExactFigureState = true;
            _body.enabled = false;
            CharacterFigurePresentation.Service?.Attach(figure, this);

            var hands = new GameObject("CrateInHands");
            hands.transform.SetParent(_figure, worldPositionStays: false);
            hands.transform.localPosition = new Vector3(def.CrateCarryOffsetMeters.x, def.CrateCarryOffsetMeters.y, 0f);
            _inHands = hands.AddComponent<SpriteRenderer>();
            _inHands.sprite = def.LandingCrateSprite;
            _inHands.enabled = false;
            _load = new SkipperCrate(def, _iso, _inHands);

            // A sibling of the walker. Its foot is the first grounded frame of the lift, in
            // wharf space, independent of the tide, the moving hull and the climbing figure.
            var waiting = new GameObject("CrateAtLadderTop");
            waiting.transform.SetParent(_root.transform, false);
            AtLadderTop = waiting.AddComponent<SpriteRenderer>();
            AtLadderTop.enabled = false;
            AtLadderTop.sprite = NpcPotDeck.CrateFacing(def, NpcPotLanding.WharfLiftHeading);
            var lift = def.LandingAnchors != null ? def.LandingAnchors.LoadFor("crateLift") : null;
            float reach = lift?.Frames != null && lift.Frames.Length > 0 ? lift.Frames[0].Centre.y : def.HeldCrateSize.x;
            Vector2 top = def.LandingRoute != null && def.LandingRoute.Length > 0 ? def.LandingRoute[0] : def.BerthPosition;
            Vector2 foot = top + Vector2.right * reach;
            waiting.transform.position = new Vector3(foot.x, foot.y, z);
            if (def.DeckCrateFootprintMeters.x > 0f)
                waiting.transform.localScale = Vector3.one * (def.HeldCrateSize.x / def.DeckCrateFootprintMeters.x);
            AtLadderTop.sortingOrder = OrderAt(foot.y);

            int grades = (def.GradeBreaksMm != null ? def.GradeBreaksMm.Length : 0) + 1;
            _atCounter = new SpriteRenderer[grades];
            for (int g = 0; g < grades; g++)
            {
                var crate = new GameObject("CrateAtCounter" + g);
                crate.transform.SetParent(_root.transform, worldPositionStays: true);
                // The crate she held, as she left it: its size, its side to the camera and its place.
                Vector2 at = def.LandingRoute != null && def.LandingRoute.Length > 0 ? NpcPotLanding.CounterCrate(def, g) : def.BerthPosition;
                crate.transform.position = new Vector3(at.x, at.y, z);
                var r = crate.AddComponent<SpriteRenderer>();
                r.sprite = NpcPotDeck.CrateFacing(def, NpcPotLanding.CounterHeading(def));
                crate.transform.localScale = waiting.transform.localScale;
                r.sortingOrder = OrderAt(at.y);
                r.enabled = false;
                _atCounter[g] = r;
            }
        }

        public void Dispose()
        {
            ShowAboard(true);
            if (_root != null) Object.Destroy(_root);
        }

        /// <summary>Draws the landing at <paramref name="now"/>; on the ladder <see cref="Place"/> finishes the
        /// pose once her hull is drawn.</summary>
        public void Tick(NpcPotLanding landing, double now, bool ashoreForTheWind = false)
        {
            bool landingNow = landing != null && landing.HasLanding && landing.IsLandingAt(now);
            _moment = landingNow ? landing.MomentAt(now) : default;
            Step = _moment.Step;
            _ashore = landingNow && _moment.Ashore;
            _onLadder = _ashore && _moment.OnLadder;
            _now = now;
            // Between Update and LateUpdate the last drawn pose is still visible.
            // Keep its crossing stage and clip together until Place samples the next one.
            if (!_onLadder) ClearCrossing();
            AtLadderTop.enabled = _onLadder && _moment.WharfCrate >= 0 && AtLadderTop.sprite != null;
            _load.Tick(_moment, now, _ashore && _moment.Crate >= 0);

            // On the ladder Place stands her, after her hull is drawn: posing her here too would draw her, for a
            // frame, at the plan's straight line between the rail and the top.
            if (_ashore && !_onLadder) Pose(_moment.Position, _moment.HeadingDegrees, _moment.Velocity.magnitude);
            else if (!_ashore && _inHands.enabled) _inHands.enabled = false;

            if (_body.enabled != _ashore) _body.enabled = _ashore;
            ShowAboard(!_ashore && !ashoreForTheWind);   // in for a blow she is at home, not standing on her deck

            for (int g = 0; g < _atCounter.Length; g++)
            {
                bool down = landing != null && landing.AtCounterAt(now, g) > 0 && _atCounter[g].sprite != null;
                if (_atCounter[g].enabled != down) _atCounter[g].enabled = down;
            }
        }

        private void ClearCrossing()
        {
            _climbing = false;
            ForegroundAgainst = null;
            CrossingStage = null;
            RungLoops = 0f;
        }

        private bool TryCrossing(Vector2 top, double now, out WashboardCrossing path)
        {
            path = default;
            if (_boat == null || !BoardingLadders.TryFindNearestNow(top,
                GameServices.LadderBoarding.LadderReachMetres, out var ladder)) return false;
            if (_mesh == null || _rail == null)
            {
                _mesh = _hull.GetComponentInChildren<IHullMeshRenderer>();
                if (_mesh?.PosedMesh == null) return false;
                _rail = _mesh.PosedMesh.GetComponent<MeshRenderer>();
            }
            float waterline = _ride?.WaterlineNow() ?? GameServices.Environment?.WaterLevelAt(now) ?? 0f;
            float shoreSeconds = Vector2.Distance(ladder.WorldPosition, top) / _def.LandingWalkSpeed;
            return WashboardCrossing.TryCreate(_boat.Visual, _def.StepAshoreLocalMeters, waterline, ladder,
                out path, shoreSeconds, _mesh.PosedMesh);
        }

        /// <summary>
        /// On the ladder: where she is this frame, from the rail as her hull is drawn now to the ladder's top.
        /// Called after the hulls have posed themselves (the presenter's <c>LateUpdate</c>) and before the figure
        /// presenter reads her. Does nothing off the ladder.
        /// </summary>
        public void Place()
        {
            if (!_onLadder || _def.LandingRoute == null || _def.LandingRoute.Length == 0) return;
            bool up = _moment.Step == NpcLandingStep.Climbing;
            Vector2 top = _def.LandingRoute[0];
            if (TryCrossing(top, _now, out var path))
            {
                // Fit all crossing stages inside the landing plan's reserved ladder time.
                CrossingStage = path.Sample(_moment.Step01 * path.Duration, _mesh.PosedMesh, top, !up,
                    out Vector2 feet, out _ladderClip, out _ladderProgress);
                _climbing = CrossingStage == WashboardCrossing.Stage.Rungs;
                RungLoops = path.Loops;
                ForegroundAgainst = _rail;
                Pose(feet, path.Heading, 0f);
                return;
            }

            ClearCrossing();
            NpcLadderLeg leg = LadderLeg();
            NpcLadderLeg.Pose p = leg.At(_moment.Step01, up);
            _climbing = p.Climbing;
            if (p.Climbing)
            {
                CharacterClip clip = up ? _def.LadderUpClip : CharacterClip.LadderDown;
                bool backward = up && _def.LadderUpClipPlaysBackward;
                double phase = p.Phase;
                double pose = backward ? leg.EndPhase - phase : phase;
                int frames = ClipFrames(clip);
                // Snap to the frame drawn and move the body with it, so her soles sit on the rungs (the player's rule).
                pose = System.Math.Floor(pose * frames + 1e-5) / frames;
                phase = backward ? leg.EndPhase - pose : pose;
                Vector2 at = leg.ClimbAt(phase, up);
                _ladderClip = clip;
                _ladderProgress = (float)(pose - System.Math.Floor(pose));
                Pose(at, leg.ClimberHeading, 0f);
            }
            else Pose(p.Position, p.Heading, p.Speed);
        }

        /// <summary>Her ladder this frame: the foot at her rail where her hull is drawn, the top of the ladder
        /// at the wharf, and the time on each part of the leg.</summary>
        public NpcLadderLeg LadderLeg()
        {
            Vector2 top = _def.LandingRoute[0];
            Vector2 foot = _deck != null
                ? _deck.DrawnStandFeet(_def.StepAshoreLocalMeters)
                : _hull != null
                    ? (Vector2)_hull.TransformPoint(new Vector3(_def.StepAshoreLocalMeters.x, _def.StepAshoreLocalMeters.y, 0f))
                    : NpcPotLanding.ToWorld(_def, _def.StepAshoreLocalMeters);
            LadderBoardingSettings cfg = GameServices.LadderBoarding;
            IBoardingLadder ladder = null;
            if (cfg.LadderReachMetres > 0f) BoardingLadders.TryFindNearestNow(top, cfg.LadderReachMetres, out ladder);
            return NpcLadderLeg.Make(foot, top, ladder, _def.LadderSeconds, _def.LandingWalkSpeed, _def.LadderClimbLoopSeconds,
                                     _def.LadderClimbSlowestLoopSeconds);
        }

        // The frames on the clip's sheet, as the player's own climb counts them (ArrivalOpening).
        private int ClipFrames(CharacterClip clip) => _visual != null ? Mathf.Max(1, _visual.ClipFrameCount(clip)) : 1;

        /// <summary>Stands her at <paramref name="at"/> facing <paramref name="heading"/>, the crate held in front of
        /// her: drawn over her when she faces the camera or side on, behind her when she faces away.</summary>
        private void Pose(Vector2 at, float heading, float speed)
        {
            Vector3 p = _figure.position;
            _figure.position = new Vector3(at.x, at.y, p.z);
            heading = Mathf.Repeat(heading, 360f);
            _iso.HoldHeading(heading);
            _iso.HoldSpeed(speed);
            _body.sortingOrder = OrderAt(at.y);
            bool holding = _moment.Crate >= 0 && _inHands.sprite != null;
            if (holding)
            {
                Vector2 held = CrateHeldOffset(_def, heading);
                _inHands.transform.localPosition = new Vector3(held.x, held.y, 0f);
                _inHands.sortingOrder = _body.sortingOrder + (CrateBehind(_def, heading) ? -1 : 1);
            }
            if (_inHands.enabled != holding) _inHands.enabled = holding;
        }

        /// <summary>Where a crate she holds is drawn, world metres from her feet: lifted to her hands and held in
        /// front of her along the way she faces.</summary>
        public static Vector2 CrateHeldOffset(NpcPotDayDef def, float headingDegrees)
            => def.CrateCarryOffsetMeters + NpcPotDay.Along(headingDegrees) * def.CrateCarryAheadMeters;

        /// <summary>True when she faces away from the camera (north, within the Def's band), so her back hides the
        /// crate she holds and it is drawn behind her.</summary>
        public static bool CrateBehind(NpcPotDayDef def, float headingDegrees)
            => Mathf.Abs(Mathf.DeltaAngle(headingDegrees, 0f)) < def.CrateBehindWithinDegrees;

        private void ShowAboard(bool show)
        {
            if (_aboard == null || _aboardHidden == !show) return;
            _aboardHidden = !show;
            _aboard.enabled = show;
        }

        private static int OrderAt(float worldY)
            => Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - worldY * SortingBands.OrdersPerMetre),
                           SortingBands.DecorFloor, SortingBands.DecorCeiling);
    }

    /// <summary>
    /// <b>One trip on a wharf ladder</b>, worked out for the frame: from the foot (her rail as drawn) across to the
    /// ladder's line, a wait there facing it, the climb rung by rung, and the step off to the top of her route.
    /// Pure: what it is made from fixes everything, so a test can make one with no scene.
    /// </summary>
    public readonly struct NpcLadderLeg
    {
        public readonly Vector2 Foot, RungsStart, Seat, Top;
        public readonly float ClimberHeading, GapMetres, RungMetres;
        public readonly double EndPhase;
        /// <summary>Clock seconds of each part: across to the ladder, waiting at its foot, on the rungs, stepping off.</summary>
        public readonly float AcrossSeconds, WaitSeconds, ClimbSeconds, OffSeconds;
        public float TotalSeconds => AcrossSeconds + WaitSeconds + ClimbSeconds + OffSeconds;

        private NpcLadderLeg(Vector2 foot, Vector2 rungsStart, Vector2 seat, Vector2 top, float heading, float gap,
                             float rung, double endPhase, float across, float wait, float climb, float off)
        {
            Foot = foot; RungsStart = rungsStart; Seat = seat; Top = top; ClimberHeading = heading; GapMetres = gap;
            RungMetres = rung; EndPhase = endPhase; AcrossSeconds = across; WaitSeconds = wait; ClimbSeconds = climb;
            OffSeconds = off;
        }

        /// <summary>The leg for a foot and a top, on <paramref name="ladder"/> (null: straight up from the foot to the
        /// top, at the rig's rung), fitted into <paramref name="seconds"/>: the climb at
        /// <paramref name="loopSeconds"/> a loop and the spare time waited at the foot; a climb that cannot fit is
        /// hurried to fit rather than run over the plan.</summary>
        public static NpcLadderLeg Make(Vector2 foot, Vector2 top, IBoardingLadder ladder, float seconds, float walkSpeed,
                                        float loopSeconds, float slowestLoopSeconds = 0f)
        {
            Vector2 seat;
            float heading, rung;
            if (ladder != null)
            {
                seat = ladder.WorldPosition + Vector2.up * ladder.ClimbTopScreenOffset
                       + LadderBoardingMath.ProjectedSeatOffset(ladder.FaceHeadingDegrees, ladder.StandoffMetres,
                                                                IsoGround.CameraElevationDegrees);
                heading = LadderBoardingMath.ClimberHeadingFor(ladder.FaceHeadingDegrees);
                rung = ladder.RungMetres;
            }
            else
            {
                seat = new Vector2(foot.x, top.y);
                heading = NpcPotDay.Bearing(foot, top, 0f);
                rung = LadderBoardingMath.RigRungMetres;
            }
            var rungsStart = new Vector2(seat.x, Mathf.Min(foot.y, seat.y));
            float screen = seat.y - rungsStart.y;
            float gap = screen / Mathf.Max(1e-3f, LadderBoardingMath.ProjectHeight(1f, IsoGround.CameraElevationDegrees));
            double endPhase = LadderBoardingMath.PhaseForTravel(gap, rung, mesh: true);
            float speed = Mathf.Max(0.1f, walkSpeed);
            float across = (rungsStart - foot).magnitude / speed;
            float off = (top - seat).magnitude / speed;
            float climb = (float)endPhase * Mathf.Max(0.01f, loopSeconds);
            float total = Mathf.Max(0.01f, seconds);
            float wait = total - across - off - climb;
            // Spare time first slows the climb, down to her slowest pace, so she is not left standing at the foot.
            if (wait > 0f && climb > 0f && slowestLoopSeconds > loopSeconds)
            {
                float slower = Mathf.Min(wait, (float)endPhase * (slowestLoopSeconds - Mathf.Max(0.01f, loopSeconds)));
                climb += slower;
                wait -= slower;
            }
            if (wait < 0f)
            {
                // Too little time for the climb at her pace: every part is shortened in proportion.
                float k = total / Mathf.Max(1e-4f, across + off + climb);
                across *= k; off *= k; climb *= k;
                wait = 0f;
            }
            return new NpcLadderLeg(foot, rungsStart, seat, top, heading, gap, rung, endPhase, across, wait, climb, off);
        }

        /// <summary>Where she is drawn on the rungs at climb phase <paramref name="phase"/> (loops of the clip from
        /// the start of the climb; going down, from the top): the player's stair, her soles on the rungs.</summary>
        public Vector2 ClimbAt(double phase, bool up)
        {
            float travel = LadderBoardingMath.TravelForFigure(phase, EndPhase, GapMetres, RungMetres, up, mesh: true);
            Vector2 from = up ? RungsStart : Seat;
            return from + Vector2.up * LadderBoardingMath.ProjectHeight(travel, IsoGround.CameraElevationDegrees);
        }

        /// <summary>Where she is in the leg.</summary>
        public readonly struct Pose
        {
            public readonly Vector2 Position;
            public readonly float Heading, Speed;
            public readonly bool Climbing;
            /// <summary>The climb's phase (loops of the clip, 0 at the start of the climb), while climbing.</summary>
            public readonly double Phase;

            public Pose(Vector2 position, float heading, float speed, bool climbing, double phase)
            {
                Position = position; Heading = heading; Speed = speed; Climbing = climbing; Phase = phase;
            }
        }

        /// <summary>The leg at <paramref name="u01"/> of its time. Up: across, wait, climb, off. Down: the same
        /// backward (on at the top, down the rungs, wait at the foot, across to the rail).</summary>
        public Pose At(float u01, bool up)
        {
            float total = Mathf.Max(1e-4f, TotalSeconds);
            float e = Mathf.Clamp01(u01) * total;
            if (!up) e = total - e;      // down runs the same timeline backward
            float speed = (RungsStart - Foot).magnitude > 1e-4f && AcrossSeconds > 0f
                ? (RungsStart - Foot).magnitude / AcrossSeconds : 0f;
            if (e < AcrossSeconds)
            {
                Vector2 a = up ? Foot : RungsStart, b = up ? RungsStart : Foot;
                return new Pose(Vector2.Lerp(Foot, RungsStart, e / AcrossSeconds), NpcPotDay.Bearing(a, b, ClimberHeading),
                                speed, false, 0d);
            }
            e -= AcrossSeconds;
            if (e < WaitSeconds) return new Pose(RungsStart, ClimberHeading, 0f, false, 0d);
            e -= WaitSeconds;
            if (e < ClimbSeconds || OffSeconds <= 0f)
            {
                double phase = EndPhase * Mathf.Clamp01(ClimbSeconds > 0f ? e / ClimbSeconds : 1f);
                if (!up) phase = EndPhase - phase;   // down: phase counts from the top
                return new Pose(default, ClimberHeading, 0f, true, phase);
            }
            e -= ClimbSeconds;
            float offSpeed = OffSeconds > 0f ? (Top - Seat).magnitude / OffSeconds : 0f;
            Vector2 from = up ? Seat : Top, to = up ? Top : Seat;
            return new Pose(Vector2.Lerp(Seat, Top, Mathf.Clamp01(e / OffSeconds)), NpcPotDay.Bearing(from, to, ClimberHeading),
                            offSpeed, false, 0d);
        }
    }
}
