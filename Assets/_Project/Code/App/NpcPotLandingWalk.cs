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
    /// <para>Renderers are made at binding and reused; a frame allocates nothing. The figure is sorted by its
    /// feet on the shared decor band (<see cref="SortingBands"/>), like everything else that stands on the
    /// wharf.</para>
    /// </summary>
    public sealed class NpcPotLandingWalk : ICharacterFigureAshoreClipStand
    {
        private readonly NpcPotDayDef _def;
        private readonly SpriteRenderer _aboard;
        private readonly Transform _hull;
        private readonly GameObject _root;
        private readonly Transform _figure;
        private readonly SpriteRenderer _body;
        private readonly IsoCharacterSprite _iso;
        private readonly SpriteRenderer _inHands;
        private readonly SkipperCrate _load;
        private readonly SpriteRenderer[] _atCounter;
        private bool _aboardHidden;
        private bool _onLadder;
        private float _ladderProgress;
        private CharacterClip _clip;
        private readonly MooredBoat _boat;
        private readonly IHullTideRide _ride;
        private IHullMeshRenderer _mesh;
        private Renderer _rail;
        public Renderer ForegroundAgainst { get; private set; }
        public WashboardCrossing.Stage? CrossingStage { get; private set; }
        public float RungLoops { get; private set; }

        public IsoCharacterSprite FigureCharacter => _iso;
        public Transform FigureHull => null;
        public Vector3 FigureStandRigMetres => Vector3.zero;
        public float FigureDeckBearingDegrees => 0f;
        public string FigureKey => _def.OwnerId;

        public bool TryGetFigureClip(out CharacterClip clip, out float progress)
        {
            clip = _clip;
            progress = _ladderProgress;
            return _onLadder;
        }

        /// <summary>True while the figure on the wharf is the one drawn.</summary>
        public bool IsAshore => _body.enabled;
        /// <summary>Where the ashore figure stands, world metres.</summary>
        public Vector2 Position => _figure.position;
        /// <summary>The crate in her hands ashore; disabled when her hands are empty.</summary>
        public SpriteRenderer InHands => _inHands;
        public SpriteRenderer AtLadderTop { get; }
        /// <summary>The step last drawn.</summary>
        public NpcLandingStep Step { get; private set; }
        public int GradeCount => _atCounter.Length;
        /// <summary>True when the crate for <paramref name="grade"/> is drawn at the buyer's counter.</summary>
        public bool ShownAtCounter(int grade) => grade >= 0 && grade < _atCounter.Length && _atCounter[grade].enabled;

        /// <param name="aboard">The figure's renderer on the boat, hidden while she is ashore. May be null.</param>
        /// <param name="hull">Her hull, as it is drawn: the foot of the ladder is pinned to its rail. May be null.</param>
        public NpcPotLandingWalk(NpcPotDayDef def, CharacterVisualDef skipper, SpriteRenderer aboard, Transform hull,
                                 Transform parent, float z)
        {
            _def = def;
            _aboard = aboard;
            _hull = hull;
            if (hull != null)
            {
                _boat = hull.GetComponent<MooredBoat>();
                _ride = hull.GetComponent<IHullTideRide>();
            }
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
            Vector2 counter = def.LandingRoute != null && def.LandingRoute.Length > 0
                ? def.LandingRoute[def.LandingRoute.Length - 1]
                : def.BerthPosition;
            for (int g = 0; g < grades; g++)
            {
                var crate = new GameObject("CrateAtCounter" + g);
                crate.transform.SetParent(_root.transform, worldPositionStays: true);
                Vector2 at = counter + def.CounterCrateOffsetMeters
                             + Vector2.right * ((g - (grades - 1) * 0.5f) * def.CounterCrateSpacingMeters);
                crate.transform.position = new Vector3(at.x, at.y, z);
                var r = crate.AddComponent<SpriteRenderer>();
                r.sprite = def.LandingCrateSprite;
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

        /// <summary>Draws the landing at <paramref name="now"/>.</summary>
        public void Tick(NpcPotLanding landing, double now)
        {
            bool landingNow = landing != null && landing.HasLanding && landing.IsLandingAt(now);
            NpcLandingMoment moment = landingNow ? landing.MomentAt(now) : default;
            Step = moment.Step;
            bool ashore = landingNow && moment.Ashore;
            _onLadder = ashore && moment.OnLadder;
            _ladderProgress = moment.Step01;
            _clip = Step == NpcLandingStep.Climbing ? CharacterClip.LadderUp : CharacterClip.LadderDown;
            ForegroundAgainst = null;
            CrossingStage = null;
            RungLoops = 0f;
            AtLadderTop.enabled = _onLadder && moment.WharfCrate >= 0 && AtLadderTop.sprite != null;
            _iso.HoldSpeed(ashore ? moment.Velocity.magnitude : 0f);

            _load.Tick(moment, now, ashore && moment.Crate >= 0);
            if (ashore)
            {
                Vector2 at = moment.Position;
                float heading = Mathf.Repeat(moment.HeadingDegrees, 360f);
                if (moment.OnLadder && _hull != null && _def.LandingRoute.Length > 0)
                {
                    Vector2 top = _def.LandingRoute[0];
                    bool up = Step == NpcLandingStep.Climbing;
                    if (up && TryCrossing(top, now, out var path))
                    {
                        // Preserve the landing timetable and crate handoff, scaling the internal beats
                        // together to fit this load's reserved LadderSeconds.
                        CrossingStage = path.Sample(moment.Step01 * path.Duration, _mesh.PosedMesh, top,
                            out at, out _clip, out _ladderProgress);
                        heading = path.Heading;
                        RungLoops = path.Loops;
                        ForegroundAgainst = _rail;
                    }
                    else
                    {
                        Vector2 foot = _hull.TransformPoint(_def.StepAshoreLocalMeters);
                        at = Vector2.Lerp(foot, top, up ? moment.Step01 : 1f - moment.Step01);
                    }
                }
                Vector3 p = _figure.position;
                _figure.position = new Vector3(at.x, at.y, p.z);
                _iso.HoldHeading(heading);
                _body.sortingOrder = OrderAt(at.y);
                bool holding = moment.Crate >= 0 && _inHands.sprite != null;
                // Walking away from the camera the crate is in front of her, so her back hides it.
                bool away = heading < 90f || heading > 270f;
                if (holding) _inHands.sortingOrder = _body.sortingOrder + (away ? -1 : 1);
                if (_inHands.enabled != holding) _inHands.enabled = holding;
            }
            else if (_inHands.enabled) _inHands.enabled = false;

            if (_body.enabled != ashore) _body.enabled = ashore;
            ShowAboard(!ashore);

            for (int g = 0; g < _atCounter.Length; g++)
            {
                bool down = landing != null && landing.AtCounterAt(now, g) > 0 && _atCounter[g].sprite != null;
                if (_atCounter[g].enabled != down) _atCounter[g].enabled = down;
            }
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
                out path, shoreSeconds);
        }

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
}
