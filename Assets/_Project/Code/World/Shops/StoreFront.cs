using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>One store's front</b>: its name board and lamps on the face above the awning, shown except while the
    /// player is inside (the wall is taken away then), and its displays, out only while the store is open.
    /// A lamp's light is asked of the village's lamp look through Core (<see cref="GroundPropPresentation"/>),
    /// so it comes on with the dark exactly as every other village lamp does.
    /// Built once under the building (so it moves and unloads with it) by <see cref="StoreFrontsDirector"/>.
    /// It looks at the clock every <see cref="StoreFrontDef.CheckRealSeconds"/> and only touches the displays
    /// when the open state changes, so it costs nothing between the two changes a day. No state is saved:
    /// open or closed is worked out from the hour each time (rule 5).
    /// </summary>
    public sealed class StoreFront : MonoBehaviour
    {
        private StoreFrontDef _def;
        private readonly List<GameObject> _displays = new List<GameObject>();
        private readonly List<GameObject> _closedOnly = new List<GameObject>();
        private readonly List<GameObject> _onWall = new List<GameObject>();
        private readonly List<GameObject> _lamps = new List<GameObject>();
        private readonly List<GameObject> _openLamps = new List<GameObject>();
        private readonly List<GameObject> _nightPictures = new List<GameObject>();
        private readonly List<GameObject> _nightWhileOpen = new List<GameObject>();
        // Per night picture: its renderer, its shut picture and its open picture (null when it has none).
        private readonly List<(SpriteRenderer renderer, Sprite shut, Sprite open)> _nightSwaps =
            new List<(SpriteRenderer, Sprite, Sprite)>();
        private int _night = -1;   // -1 not yet decided, 0 day, 1 night
        private readonly List<GameObject> _nightUntil = new List<GameObject>();
        private readonly List<float> _nightUntilHour = new List<float>();
        private float _hour = -1f;   // the hour last looked at, for the pictures put out early; -1 not yet
        private BuildingInterior _building;
        private float _sinceCheck;
        private int _shown = -1;   // -1 not yet decided, 0 put away, 1 out
        private int _wallShown = -1;   // -1 not yet decided, 0 hidden (he is inside), 1 shown
        // The pieces the keeper turns or takes in by hand, and whether they read open (-1 not yet decided).
        private readonly List<GameObject> _byHand = new List<GameObject>();
        private int _handShown = -1;
        // Today's hours she turns the board to OPEN and to CLOSED (NaN: no turn by hand, the clock's hour).
        private float _turnedOpenAt = float.NaN, _turnedClosedAt = float.NaN;
        private VillagerRoutine _keeper;
        private SpriteRenderer _keeperSprite;
        // Per piece turned by hand: its place and draw order as built, its carried offset, and whether her acted work
        // (carrying it in or out) has it now, so it goes back to the board's say the frame the work lets it go.
        private readonly List<Vector3> _byHandHome = new List<Vector3>();
        private readonly List<int> _byHandOrder = new List<int>();
        private readonly List<Vector3> _byHandCarry = new List<Vector3>();
        private readonly List<bool> _byHandActed = new List<bool>();
        private readonly List<float> _byHandGrip = new List<float>();
        private CarriedByHand _hands;   // the keeper's own, from the first piece she takes hold of

        /// <summary>The keeper's hands, once she has taken hold of a piece (for tests and plates).</summary>
        public CarriedByHand KeepersHands => _hands;

        /// <summary>The front's definition.</summary>
        public StoreFrontDef Def => _def;

        /// <summary>True while the displays are out.</summary>
        public bool DisplaysOut => _shown == 1;

        /// <summary>True once the hour has been looked at and the store is shut: the pieces out only while
        /// closed are up (unless the wall is away), the displays in.</summary>
        public bool ShowsClosed => _shown == 0;

        /// <summary>True while the pieces on the wall (the board, its lamps) show: whenever the player is not inside.</summary>
        public bool WallPiecesShown => _wallShown != 0;

        /// <summary>The lamps' light points, one per lamp, each a child of its lamp.</summary>
        public IReadOnlyList<GameObject> LampLights => _lamps;

        /// <summary>Builds the front's pieces under <paramref name="building"/>. Public so a test can build one.</summary>
        public static StoreFront Build(StoreFrontDef def, Transform building)
        {
            var go = new GameObject("StoreFront");
            go.transform.SetParent(building, false);
            var front = go.AddComponent<StoreFront>();
            front.Configure(def);
            return front;
        }

        private void Configure(StoreFrontDef def)
        {
            _def = def;
            _building = GetComponentInParent<BuildingInterior>();
            if (def == null || def.Pieces == null) return;
            foreach (StoreFrontPiece piece in def.Pieces)
            {
                if (piece == null) continue;
                var go = new GameObject(string.IsNullOrEmpty(piece.Id) ? "piece" : piece.Id);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = piece.Offset;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = piece.Sprite;
                sr.color = new Color(1f, 1f, 1f, piece.Opacity);
                sr.sortingOrder = piece.SortingOrder;
                if (def.Material != null) sr.sharedMaterial = def.Material;
                if (piece.OnlyWhileOpen) _displays.Add(go);
                // Until the hour is first looked at the front reads as open (the displays stand), so a piece
                // out only while shut starts put away rather than showing beside its open twin.
                if (piece.OnlyWhileClosed) { _closedOnly.Add(go); go.SetActive(false); }
                if (piece.ByKeepersHand)
                {
                    _byHand.Add(go);
                    _byHandHome.Add(go.transform.localPosition);
                    _byHandOrder.Add(piece.SortingOrder);
                    _byHandCarry.Add(piece.CarriedOffset);
                    _byHandActed.Add(false);
                    _byHandGrip.Add(piece.GripAboveFootMetres);
                }
                if (piece.HideWhileInside) _onWall.Add(go);
                if (piece.Glows)
                {
                    GameObject light = Light(go, piece);
                    _lamps.Add(light);
                    if (piece.GlowsOnlyWhileOpen) _openLamps.Add(light);
                }
                if (piece.NightSprite != null)
                {
                    var lit = new GameObject(go.name + ".night");
                    lit.transform.SetParent(go.transform, false);
                    var litRenderer = lit.AddComponent<SpriteRenderer>();
                    litRenderer.sprite = piece.NightSprite;
                    litRenderer.sortingOrder = def.NightSortingOrder;
                    lit.SetActive(false);
                    _nightPictures.Add(lit);
                    if (piece.NightOnlyWhileOpen) _nightWhileOpen.Add(lit);
                    if (piece.NightUntilHour > 0f) { _nightUntil.Add(lit); _nightUntilHour.Add(piece.NightUntilHour); }
                    if (piece.NightSpriteWhileOpen != null)
                        _nightSwaps.Add((litRenderer, piece.NightSprite, piece.NightSpriteWhileOpen));
                }
            }
        }

        /// <summary>True while the lit night pictures show.</summary>
        public bool NightPicturesShown => _night == 1;

        /// <summary>Shows the lit night pictures when <paramref name="night"/> and hides them otherwise. Returns
        /// true when that changed anything. Public so a test drives it without a clock.</summary>
        public bool ApplyNight(bool night)
        {
            int want = night ? 1 : 0;
            if (want == _night) return false;
            _night = want;
            ShowNightPictures();
            return true;
        }

        /// <summary>Each night picture shows at night; one put out with the lamps (<see
        /// cref="StoreFrontPiece.NightOnlyWhileOpen"/>) also needs the place open.</summary>
        private void ShowNightPictures()
        {
            for (int i = 0; i < _nightPictures.Count; i++)
            {
                GameObject picture = _nightPictures[i];
                if (picture == null) continue;
                bool want = _night == 1 && (_shown != 0 || !_nightWhileOpen.Contains(picture));
                int early = _nightUntil.IndexOf(picture);
                if (early >= 0 && _hour >= 0f && StoreFrontPiece.PutOutAt(_hour, _nightUntilHour[early])) want = false;
                if (picture.activeSelf != want) picture.SetActive(want);
            }
        }

        /// <summary>Tells the front the hour, for the night pictures put out early in the morning (<see
        /// cref="StoreFrontPiece.NightUntilHour"/>). Public so a test drives it without a clock.</summary>
        public void ApplyLateHour(float hourOfDay)
        {
            _hour = hourOfDay;
            if (_nightUntil.Count > 0 && _night != -1) ShowNightPictures();
        }

        private static GameObject Light(GameObject lamp, StoreFrontPiece piece)
        {
            var at = new GameObject(lamp.name + ".light");
            at.transform.SetParent(lamp.transform, false);
            at.transform.localPosition = piece.GlowOffset;
            // The light hangs at the bulb (no lift), so its glow falls on the board under it. Visual only, never saved.
            GroundPropPresentation.Service?.Dress(at, null, new GroundGlow
            {
                Lit = true,
                Color = piece.GlowColor,
                RangeMetres = piece.GlowRangeMetres,
                Intensity = piece.GlowIntensity,
                Flicker01 = 0f,
                HeightMetres = 0f,
            });
            return at;
        }

        /// <summary>True once the pieces turned by the keeper's hand read CLOSED (the board on its CLOSED side).</summary>
        public bool BoardShowsClosed => _handShown == 0;

        /// <summary>The hours today the keeper turns the board to OPEN and to CLOSED, NaN where it is the clock's
        /// hour instead (no keeper, a day off, a day away). For tests and the evidence plates; allocates.</summary>
        public float[] FlipHoursToday()
        {
            RefreshTurnHours();
            return new[] { _turnedOpenAt, _turnedClosedAt };
        }

        /// <summary>Puts the displays out or away for <paramref name="hourOfDay"/>, the pieces turned by hand at
        /// today's turn hours. Returns true when that changed anything.</summary>
        public bool ApplyHour(float hourOfDay) => ApplyHour(hourOfDay, _turnedOpenAt, _turnedClosedAt);

        /// <summary>Puts the displays out or away for <paramref name="hourOfDay"/>, and the pieces turned by hand as
        /// if she turned the board to OPEN at <paramref name="turnedOpenAt"/> and to CLOSED at
        /// <paramref name="turnedClosedAt"/> (NaN: at the clock's hour). Returns true when that changed anything.
        /// Public so a test drives it without a clock or a keeper.</summary>
        public bool ApplyHour(float hourOfDay, float turnedOpenAt, float turnedClosedAt)
        {
            if (_def == null) return false;
            int byHand = StoreFrontDef.IsOpenByHandAt(hourOfDay, _def.OpensHour, _def.ClosesHour,
                                                      turnedOpenAt, turnedClosedAt) ? 1 : 0;
            bool handChanged = byHand != _handShown;
            _handShown = byHand;
            int open = _def.IsOpenAt(hourOfDay) ? 1 : 0;
            if (open == _shown)
            {
                if (handChanged)
                    for (int i = 0; i < _byHand.Count; i++)
                        if (_byHand[i] != null) ShowAsDecided(_byHand[i]);
                return handChanged;
            }
            _shown = open;
            for (int i = 0; i < _displays.Count; i++)
                if (_displays[i] != null) ShowAsDecided(_displays[i]);
            for (int i = 0; i < _closedOnly.Count; i++)
                if (_closedOnly[i] != null) ShowAsDecided(_closedOnly[i]);
            for (int i = 0; i < _openLamps.Count; i++)
                if (_openLamps[i] != null) _openLamps[i].SetActive(open == 1);
            // A night picture with an open version wears it while the store is open (windows lit after dark).
            for (int i = 0; i < _nightSwaps.Count; i++)
                if (_nightSwaps[i].renderer != null)
                    _nightSwaps[i].renderer.sprite = open == 1 ? _nightSwaps[i].open : _nightSwaps[i].shut;
            if (_nightWhileOpen.Count > 0 && _night != -1) ShowNightPictures();
            return true;
        }

        /// <summary>The picture each night picture wears now, in piece order (for a test).</summary>
        public IEnumerable<Sprite> NightPictureSprites
        {
            get
            {
                for (int i = 0; i < _nightPictures.Count; i++)
                    if (_nightPictures[i] != null) yield return _nightPictures[i].GetComponent<SpriteRenderer>().sprite;
            }
        }

        /// <summary>A piece is shown when every rule allows it: a display only while open, a closed-only piece
        /// only once the hour says shut, a wall piece only while the player is outside. A piece that is both (the
        /// tavern's lit windows) answers to both, so the hour turning never brings back a
        /// piece the wall took away, nor stepping out one the hour put away.</summary>
        private void ShowAsDecided(GameObject piece)
        {
            // A piece turned by hand reads the keeper's moment; every other the clock's. One she is carrying in or out
            // right now is her acted work's (ApplyActed), not the board's.
            int hand = _byHand.IndexOf(piece);
            if (hand >= 0 && _byHandActed[hand]) return;
            int shown = hand >= 0 ? _handShown : _shown;
            bool open = shown != 0 || !_displays.Contains(piece);
            bool shut = shown == 0 || !_closedOnly.Contains(piece);
            bool outside = _wallShown != 0 || !_onWall.Contains(piece);
            bool want = open && shut && outside;
            if (piece.activeSelf != want) piece.SetActive(want);
        }

        /// <summary>Hides the wall pieces while <paramref name="inside"/> and shows them otherwise. Returns true
        /// when that changed anything. Public so a test drives it without an occupant.</summary>
        public bool ApplyInside(bool inside)
        {
            int shown = inside ? 0 : 1;
            if (shown == _wallShown) return false;
            _wallShown = shown;
            for (int i = 0; i < _onWall.Count; i++)
                if (_onWall[i] != null) ShowAsDecided(_onWall[i]);
            return true;
        }

        private void OnEnable()
        {
            _sinceCheck = 0f;
            Check();
        }

        private void Update()
        {
            if (_def == null) return;
            // One bool a frame: the wall comes away the moment he steps in, so the sign must too.
            if (_onWall.Count > 0) ApplyInside(_building != null && _building.IsInside);
            // The board turns on the frame her hand reaches it, not at the next slow check: two compares a frame.
            if (_byHand.Count > 0 && GameServices.Clock != null)
            {
                ApplyHour(GameServices.Clock.HourOfDay);
                ApplyActed(GameServices.Clock.HourOfDay);
            }
            _sinceCheck += Time.unscaledDeltaTime;
            if (_sinceCheck < _def.CheckRealSeconds) return;
            _sinceCheck = 0f;
            Check();
        }

        /// <summary>
        /// Today's turn hours from the keeper's own plan: the hour she reaches the board in each block that turns this
        /// front's board, plus her reach to the frame her hand is on it. NaN where today has no such block, she is
        /// away, or nobody keeps the store, so the clock's hour stands. The keeper is found on the walker roster; the plan is read every slow check, which costs a walk over her
        /// day's handful of blocks and allocates nothing.
        /// </summary>
        private void RefreshTurnHours()
        {
            _turnedOpenAt = float.NaN;
            _turnedClosedAt = float.NaN;
            if (_def == null || _def.Keeper == null || _byHand.Count == 0) return;
            if (_keeper == null)
            {
                // From the villagers already on the walker roster (no scene search): a handful of compares, once a
                // slow check, only until she is found.
                for (int i = 0, n = WalkerRoster.Count; i < n; i++)
                {
                    VillagerRoutine routine = WalkerRoster.Get(i);
                    if (routine != null && routine.Routine != null && routine.Routine.Npc == _def.Keeper) { _keeper = routine; break; }
                }
            }
            if (_keeper == null || !_keeper.IsLiving || _keeper.IsAway) return;
            RoutinePlan plan = _keeper.Today;
            if (plan == null) return;
            float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            for (int block = 0; block < plan.BlockCount; block++)
            {
                NpcActivityDef doing = plan.DoingAt(block);
                if (doing is NpcChoreographyActivityDef acted && acted.StoreFrontId == _def.Id)
                {
                    // Her closing-up (or opening-up) turns the board at one of its steps, timed in her window.
                    NpcChoreographyActivityDef.Window(plan, block, 0f, secondsPerGameHour, out _, out double window);
                    double after = acted.TurnSecondsAfterArrival(window, plan.WalkSpeedMetresPerSecond);
                    if (double.IsNaN(after)) continue;
                    float turned = Mathf.Repeat(plan.ArrivalHour(block, secondsPerGameHour) + (float)(after / secondsPerGameHour),
                                                RoutineSchedule.HoursPerDay);
                    if (acted.TurnsToOpen) _turnedOpenAt = turned;
                    else _turnedClosedAt = turned;
                    continue;
                }
                if (!(doing is NpcStoreBoardActivityDef board) || board.StoreFrontId != _def.Id) continue;
                float turn = board.TurnHour(plan.ArrivalHour(block, secondsPerGameHour), secondsPerGameHour);
                if (board.TurnsToOpen) _turnedOpenAt = turn;
                else _turnedClosedAt = turn;
            }
        }

        /// <summary>
        /// The goods she carries in at closing (and out in the morning): while her acted work has a piece, it is where
        /// the work says, on its place, in her hands, or gone in through the door; the frame the work lets it go, the
        /// board's say decides it again. Every frame while she keeps the store: a few compares per piece.
        /// </summary>
        private void ApplyActed(float hourOfDay)
        {
            NpcChoreographyActivityDef acted = null;
            double since = double.NaN, window = 0d;
            float walkSpeed = 0f;
            if (_keeper != null && _keeper.IsLiving && !_keeper.IsAway && _keeper.Today != null)
            {
                RoutinePlan plan = _keeper.Today;
                RoutinePose pose = _keeper.Pose;
                if (plan.DoingAt(pose.BlockIndex) is NpcChoreographyActivityDef work && work.StoreFrontId == _def.Id)
                {
                    float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
                    NpcChoreographyActivityDef.Window(plan, pose.BlockIndex, hourOfDay, secondsPerGameHour,
                                                      out since, out window);
                    acted = work;
                    walkSpeed = plan.WalkSpeedMetresPerSecond;
                    if (_keeperSprite == null) _keeper.TryGetComponent(out _keeperSprite);
                    _hands ??= CarriedByHand.For(_keeper, _keeperSprite, work.HandOverSeconds, work.HandOverReachMetres);
                }
            }
            for (int i = 0; i < _byHand.Count; i++)
            {
                GameObject piece = _byHand[i];
                if (piece == null) continue;
                ChoreoPieceWhere where = acted != null
                    ? acted.PieceAt(piece.name, since, window, walkSpeed, out _)
                    : ChoreoPieceWhere.Untold;
                if (where == ChoreoPieceWhere.Untold)
                {
                    if (!_byHandActed[i]) continue;
                    _byHandActed[i] = false;
                    _hands?.Away(i);
                    Home(i);
                    ShowAsDecided(piece);
                    continue;
                }
                _byHandActed[i] = true;
                bool show = where == ChoreoPieceWhere.AtHome
                            || (where == ChoreoPieceWhere.InHands && _keeperSprite != null && _keeperSprite.enabled);
                if (piece.activeSelf != show) piece.SetActive(show);
                if (!show) { _hands?.Away(i); continue; }
                if (!piece.TryGetComponent(out SpriteRenderer sr)) continue;
                if (where == ChoreoPieceWhere.AtHome)
                {
                    Home(i);
                    _hands?.Stand(i, sr);
                    continue;
                }
                CarriedDressing.Place(sr, _keeper.transform, _keeperSprite, _keeper.Pose.HeadingDegrees, _byHandCarry[i]);
                _hands?.Carry(i, sr, true, false, _byHandGrip[i], _keeper.Pose.HeadingDegrees);
            }
        }

        private void Home(int i)
        {
            GameObject piece = _byHand[i];
            if (piece.transform.localPosition != _byHandHome[i]) piece.transform.localPosition = _byHandHome[i];
            if (piece.TryGetComponent(out SpriteRenderer sr) && sr.sortingOrder != _byHandOrder[i]) sr.sortingOrder = _byHandOrder[i];
        }

        /// <summary>True while her acted work (carrying it in or out) has the piece with this id. For tests and plates.</summary>
        public bool IsActed(string pieceId)
        {
            for (int i = 0; i < _byHand.Count; i++)
                if (_byHand[i] != null && _byHand[i].name == pieceId) return _byHandActed[i];
            return false;
        }

        private void Check()
        {
            IGameClock clock = GameServices.Clock;
            RefreshTurnHours();
            if (clock != null)
            {
                ApplyHour(clock.HourOfDay);
                if (_nightUntil.Count > 0) ApplyLateHour(clock.HourOfDay);
                // The board is lit over the same hours as the village's windows (the shared sky's sunset to
                // sunrise), or from the front's own dusk hour when it names one (the tavern's windows).
                if (_nightPictures.Count > 0)
                    ApplyNight(_def.IsLitAt(clock.HourOfDay, WatchFaceState.NightAt(clock.HourOfDay)));
            }
            if (_onWall.Count > 0) ApplyInside(_building != null && _building.IsInside);
        }
    }
}
