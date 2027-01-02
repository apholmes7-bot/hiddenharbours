using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>A hand aboard a skipper's pot boat</b> (P3, P4: he learns the work on someone else's deck before he
    /// owns one). When the player is signed on to a boat owner (<see cref="GameServices.CrewAboard"/>) and that
    /// owner's pot boat lies at her berth, he is offered <i>Step aboard</i>. Once aboard he stays aboard: when
    /// her day casts off he goes with her, walks her deck under way and at the pots, and is offered
    /// <i>Step ashore</i> again only when she is back at her berth.
    ///
    /// <para><b>He rides, he never steers.</b> The hull is placed by <see cref="NpcPotBoats"/> from the clock
    /// alone (rule 5). This component only reads where the presenter put her and seats him on her deck by
    /// POSITION, in <c>LateUpdate</c>, after the hull has moved. Nothing here writes a hull, so her path is
    /// the same with him aboard or not. There is no helm offer and the player's own boat controls are told he
    /// is carried (<see cref="CarriedAboardChanged"/>), which shuts their boarding and step-ashore checks.</para>
    ///
    /// <para><b>The pieces are the arrival's own.</b> Her deck walk is <see cref="ArrivalDeckWalk"/> (clamped to
    /// the hull's measured walkable areas every step, so he cannot leave her deck or fall through it); his
    /// figure is told what it is standing on through <see cref="ICarriedFigure"/>; the camera frames her
    /// through <see cref="ActiveBoatChanged"/> plus <see cref="CarriedAboardChanged"/>, as it framed the
    /// arrival passage. A hull with no measured deck seats him at her crew stand point and does not walk.</para>
    ///
    /// <para><b>Not here:</b> the deck work, the pay and the sign-on talk. They call <see cref="IsAboard"/>,
    /// <see cref="RidingDefId"/> and the crew seam; see the class's public members.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NpcPotCrewRide : MonoBehaviour
    {
        /// <summary>Id of the step-aboard offer on one boat: this prefix plus her pot-day Def id.</summary>
        public const string StepAboardIdPrefix = "crew.step_aboard#";

        /// <summary>Id of the step-ashore offer while he is aboard.</summary>
        public const string StepAshoreId = "crew.step_ashore";

        private const float HeadlessReachMetres = 1.5f;   // only with no GameConfig loaded (a bare fixture)

        private enum Phase { Ashore, SteppingAboard, Aboard, SteppingAshore }

        /// <summary>The live rider, or null before the presenter installs it.</summary>
        public static NpcPotCrewRide Instance { get; private set; }

        private NpcPotBoats _boats;
        private readonly List<StepAboardOffer> _aboardOffers = new List<StepAboardOffer>(4);
        private CrewStepAshoreOffer _ashoreOffer;

        private string _actingPlayerId;
        private IControlIntentSource<DeckIntents> _input;

        private Phase _phase = Phase.Ashore;
        private string _defId;
        private NpcPotDayDef _def;
        private MooredBoat _hull;
        private Transform _hullRoot;
        private ArrivalDeckWalk _walk;
        private BoatCabinDoor _door;

        private Transform _player;
        private Behaviour _playerWalk;   // his on-foot walk, held off while he rides
        private Rigidbody2D _body;
        private bool _bodyWasSimulated;
        private ICarriedFigure _figure;

        private bool _hasBoardedFrom;
        private Vector2 _boardedFrom;
        private PlayerWashboardMove _crewCrossing;
        private float _approachSeconds;
        private Vector3 _stepFrom;
        private Vector2 _stepLanding;
        private float _stepElapsed, _stepSeconds;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _boats = GetComponent<NpcPotBoats>();
            _ashoreOffer = new CrewStepAshoreOffer(this);
        }

        private void OnDisable()
        {
            if (_phase != Phase.Ashore) Drop("the boats went down with him aboard");
            for (int i = 0; i < _aboardOffers.Count; i++) Interactables.Unregister(_aboardOffers[i]);
            _aboardOffers.Clear();
            Interactables.Unregister(_ashoreOffer);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---- what the deck work, the sign-on and a test may ask or call ---------------------------

        /// <summary>True from the moment he steps aboard until he is standing on the wharf again.</summary>
        public bool IsRiding => _phase != Phase.Ashore;

        /// <summary>True while he is standing on her deck (not mid-hop).</summary>
        public bool IsAboard => _phase == Phase.Aboard;

        /// <summary>The pot-day Def id of the boat he is on, or null ashore.</summary>
        public string RidingDefId => _phase != Phase.Ashore ? _defId : null;

        /// <summary>The boat owner id of the boat he is on, or null ashore.</summary>
        public string RidingOwnerId => _phase != Phase.Ashore && _def != null ? _def.OwnerId : null;

        /// <summary>True when the hull he is on has a measured deck he can walk.</summary>
        public bool CanWalkTheDeck => _walk != null && _walk.CanWalk;

        /// <summary>Where he stands on her deck, hull metres (x starboard, y bow).</summary>
        public Vector2 DeckLocalPosition => _walk != null ? _walk.LocalPosition : Vector2.zero;

        /// <summary>
        /// The acting player's crew id. Blank (the default) means any player on her roster counts, which is
        /// the single player today; co-op passes each player's own id.
        /// </summary>
        public void ConfigureActingPlayer(string playerId) => _actingPlayerId = playerId;

        /// <summary>Hand the deck walk a different input source (a test's held intents). Null restores the
        /// device bindings, the same Deck map the player walks his own boat with.</summary>
        public void ConfigureWalkInput(IControlIntentSource<DeckIntents> source) => _input = source;

        private IControlIntentSource<DeckIntents> WalkInput => _input ??= new DeviceDeckIntentSource();

        /// <summary>
        /// True when he may step aboard <paramref name="defId"/>'s boat now: he is ashore and <see cref="Boarding"/>
        /// says yes. Distance is the interact verb's business (the offer's reach).
        /// </summary>
        public bool CanBoard(string defId)
        {
            return AnswerFor(defId) == BoardingAnswer.Yes;
        }

        /// <summary>What he hears if he asks to come aboard <paramref name="defId"/>'s boat now.</summary>
        public BoardingAnswer AnswerFor(string defId)
        {
            if (_phase != Phase.Ashore || _boats == null || GameServices.PlayerTransform == null) return BoardingAnswer.NotAtBerth;
            if (!_boats.TryGetBoat(defId, out NpcPotDayDef def, out MooredBoat _, out NpcPotBoatPose pose)) return BoardingAnswer.NotAtBerth;
            double leaves = LeavesBerth(defId, out bool forWork);
            return Boarding.Ask(new BoardingAsk(def.OwnerId, def.PersonId, NpcPotCrewRules.MayBoard(pose.Stage),
                                                GameMinutes(leaves - Now), forWork), _actingPlayerId);
        }

        /// <summary>The press at her ladder: aboard, or her skipper's one line why not.</summary>
        private void AskAboard(string defId)
        {
            BoardingAnswer answer = AnswerFor(defId);
            if (answer == BoardingAnswer.Yes) { TryBoard(defId); return; }
            string line = Boarding.LineFor(answer);
            if (line == null || _refusalRest > 0f) return;
            _refusalRest = Boarding.Rules.RefusalRestSeconds;
            _boats.TryGetBoat(defId, out NpcPotDayDef def, out MooredBoat hull, out _);
            Say(def, hull, line);
        }

        /// <summary>
        /// Step aboard <paramref name="defId"/>'s boat: the same call the <i>Step aboard</i> offer makes when the
        /// player presses interact on it (public so a test or a debug command can drive it). Refused, with
        /// nothing changed, when <see cref="CanBoard"/> is false or he is holding his own boat's line.
        /// </summary>
        public bool TryBoard(string defId)
        {
            if (!CanBoard(defId)) return false;
            if (HoldingAnOwnLine())
            {
                Debug.Log("[NpcPotCrewRide] He is holding his own boat's line; he cannot step aboard another boat.");
                return false;
            }
            _boats.TryGetBoat(defId, out NpcPotDayDef def, out MooredBoat hull, out NpcPotBoatPose _);

            _player = GameServices.PlayerTransform;
            _defId = defId;
            _def = def;
            _hull = hull;
            _hullRoot = hull.transform;
            _door = hull.GetComponentInChildren<BoatCabinDoor>(true);   // keeps him out of her house on deck
            _walk = new ArrivalDeckWalk(hull.gameObject,
                                        CharacterFactors.ApplyPlayer(def.CrewDeckWalkMetersPerSecond, TraitStat.WalkSpeed));
            float heading = DrawnHeading();
            if (_walk.CanWalk) _walk.SeedFromDeckPoint(def.CrewStandLocalMeters, heading, heading);

            _hasBoardedFrom = true;
            _boardedFrom = _player.position;
            HoldThePlayer();
            BeginStep(Phase.SteppingAboard, Seat());
            return true;
        }

        /// <summary>True when he is standing on her deck, she lies at her berth, and there is a landing to step to.</summary>
        public bool CanStepAshore
        {
            get
            {
                if (_phase != Phase.Aboard || _boats == null) return false;
                if (!_boats.TryGetBoat(_defId, out NpcPotDayDef def, out MooredBoat _, out NpcPotBoatPose pose)) return false;
                return NpcPotCrewRules.MayStepAshore(pose.Stage)
                       && NpcPotCrewRules.TryLanding(def.LandingRoute, _hasBoardedFrom, _boardedFrom, out _);
            }
        }

        /// <summary>Where he will land if he steps ashore, or false while there is no landing.</summary>
        public bool TryGetLanding(out Vector2 landing)
        {
            landing = default;
            return _def != null && NpcPotCrewRules.TryLanding(_def.LandingRoute, _hasBoardedFrom, _boardedFrom, out landing);
        }

        /// <summary>Step off her onto the wharf: the call the <i>Step ashore</i> offer makes. Refused at sea.</summary>
        public bool TryStepAshore()
        {
            if (!CanStepAshore || !TryGetLanding(out Vector2 landing)) return false;
            if (_figure != null) _figure.Release();   // his own drawer plays the hop, as on the arrival
            _stepLanding = landing;
            BeginStep(Phase.SteppingAshore, new Vector3(landing.x, landing.y, _player.position.z));
            return true;
        }

        /// <summary>
        /// Walk him about her deck: states an intent and writes no transform (the seat in <c>LateUpdate</c>
        /// places him). Update hands it the real keys; public so a PlayMode test can walk him. False when he
        /// is not standing on her deck or her deck is not measured.
        /// </summary>
        public bool WalkTheDeck(Vector2 moveInput, float deltaSeconds)
        {
            if (_phase != Phase.Aboard || _walk == null || _hullRoot == null) return false;
            return _walk.Step(moveInput, deltaSeconds, DrawnHeading(), BakeElevation(), _door, 0f);
        }

        // ---- the frame ----------------------------------------------------------------------------

        private void Update()
        {
            if (_refusalRest > 0f) _refusalRest -= Time.unscaledDeltaTime;
            if (_phase == Phase.Ashore) return;
            if (_hull == null || _player == null) { Drop("her scene went down with him aboard"); return; }
            if (!_boats.TryGetBoat(_defId, out _, out _, out _)) { Drop("her day stopped with him aboard"); return; }

            KeepThePlayerHeld();
            MindHerDeparture();
            if (_phase == Phase.Ashore) return;

            if (_phase == Phase.Aboard)
            {
                Vector2 move = WalkInput.Read().Move;
                if (MoveActionClaim.IsClaimed || InteractionGate.IsBlocked || ShellFlow.WorldInputBlocked)
                    move = Vector2.zero;
                WalkTheDeck(move, Time.deltaTime);
                PoseTheHand();
                return;
            }
            _stepElapsed += Time.deltaTime;
        }

        private void LateUpdate()
        {
            if (_phase == Phase.Ashore || _hull == null || _player == null) return;

            switch (_phase)
            {
                case Phase.Aboard:
                    _player.position = Seat();
                    break;

                case Phase.SteppingAboard:
                {
                    float v = _stepElapsed / _stepSeconds;
                    if (_crewCrossing.Active)
                        _player.position = _crewCrossing.At(_stepElapsed, true, _stepFrom.z);
                    else _player.position = NpcPotCrewRules.HopAt(_stepFrom, Seat(), v, _def.CrewStepHopMeters);
                    if (v < 1f) break;
                    _crewCrossing.End(false);
                    _phase = Phase.Aboard;
                    PoseTheHand();
                    break;
                }

                case Phase.SteppingAshore:
                {
                    float v = _stepElapsed / _stepSeconds;
                    var landing = new Vector3(_stepLanding.x, _stepLanding.y, _player.position.z);
                    if (_crewCrossing.Active)
                    {
                        if (_stepElapsed < _approachSeconds)
                        {
                            Vector2 feet = Vector2.Lerp(_stepFrom, _crewCrossing.DeckFeet, _stepElapsed / _approachSeconds);
                            _player.position = new Vector3(feet.x, feet.y, _stepFrom.z);
                            break;
                        }
                        _player.position = _crewCrossing.At(_stepElapsed - _approachSeconds, false, _stepFrom.z);
                        if (v >= 1f) _crewCrossing.End(true);
                    }
                    else _player.position = NpcPotCrewRules.HopAt(_stepFrom, landing, v, _def.CrewStepHopMeters);
                    if (v < 1f) break;
                    ReleaseThePlayer();
                    break;
                }
            }
        }

        // ---- she leaves with her crew and nobody else -----------------------------------------------

        private double _leaves = double.PositiveInfinity;   // when she next leaves her berth, as read while he is aboard
        private bool _leavesForWork, _hisTrip, _told, _called;
        private float _refusalRest;

        private static double Now => GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;

        private static double GameMinutes(double seconds) => seconds / (GameServices.SecondsPerDay / 1440.0);

        private double LeavesBerth(string defId, out bool forWork)
        {
            forWork = false;
            NpcPotDay today = _boats.TodayOf(defId);
            return today != null ? today.NextLeavesBerth(Now, out forWork) : double.PositiveInfinity;
        }

        /// <summary>Whoever is aboard and not of her crew is told in time, walked ashore before she leaves, and
        /// stood on the quay at once if that did not finish: a blocked way, a slept night, a loaded clock. She
        /// leaves by the clock and never waits for it.</summary>
        private void MindHerDeparture()
        {
            _boats.TryGetBoat(_defId, out _, out _, out NpcPotBoatPose pose);
            bool sails = Boarding.SailsWithHer(_def.OwnerId, _actingPlayerId);
            double next = LeavesBerth(_defId, out bool forWork);
            if (pose.Stage != NpcPotBoatStage.AtBerth || Now >= _leaves)
            {
                bool atWork = pose.Stage != NpcPotBoatStage.AtMooring && pose.Stage != NpcPotBoatStage.Harbour;
                if (Now >= _leaves) _hisTrip = sails && _leavesForWork;
                if (!atWork || !(sails || _hisTrip)) { PutAshoreAtOnce(); return; }
            }
            if (next != _leaves) { _leaves = next; _leavesForWork = forWork; _told = _called = false; }
            if (pose.Stage != NpcPotBoatStage.AtBerth || (sails && forWork)) return;

            BoardingRulesDef rules = Boarding.Rules;
            double left = GameMinutes(next - Now);
            if (_phase != Phase.Aboard) return;
            if (!_told && left <= rules.ClosesGameMinutes) { _told = true; Say(_def, _hull, rules.HopOff); }
            if (_called || left > rules.AshoreGameMinutes) return;
            _called = true;
            EventBus.Publish(new CalledAshore());
            InteractChooser.Cancel();
            if (!TryGetLanding(out Vector2 landing) || !QuaySpot.IsGood(landing, landing, _player) || !TryStepAshore()) PutAshoreAtOnce();
        }

        private void PutAshoreAtOnce()
        {
            if (!_called) { EventBus.Publish(new CalledAshore()); InteractChooser.Cancel(); }
            if (!TryGetLanding(out Vector2 landing)) landing = _player.position;
            QuaySpot.TryFind(landing, Boarding.Rules.SearchMetres, at => QuaySpot.IsGood(at, landing, _player), out Vector2 spot);
            EventBus.Publish(new PlaceCut());
            Transform player = _player;
            player.position = new Vector3(spot.x, spot.y, player.position.z);
            if (_body != null) _body.position = spot;
            ReleaseThePlayer();
        }

        /// <summary>What he set down on her deck comes off with him, each to the next free spot: never lost to her trip.</summary>
        private static void BringHisThings(GameObject hull, Transform player)
        {
            var deck = hull.GetComponent<DeckSetDownHost>();
            var hands = player.GetComponentInParent<CarryHands>();
            if (deck == null || hands == null) return;
            Vector2 feet = player.position;
            while (deck.LastSetDown is { } thing && deck.TryTakeBack(thing, out Transform home))
            {
                QuaySpot.TryFind(feet, Boarding.Rules.SearchMetres, at => at != feet && QuaySpot.IsGood(at, feet, null), out Vector2 spot);
                hands.LayAshore(thing, home, spot);
            }
        }

        private void Say(NpcPotDayDef def, MooredBoat hull, string line)
        {
            Transform who = _boats.SkipperFigure(def.Id);
            EventBus.Publish(new AmbientSpeechRequested(AmbientSpeechId.Next(), who != null ? who : hull.transform,
                new Vector3(0f, Interactable.DefaultBubbleHeightMetres, 0f), def.PersonId,
                hull.Owner != null ? hull.Owner.DisplayName : null, line, null, AmbientSpeechKind.NpcToNpc));
        }

        // ---- holding him ----------------------------------------------------------------------------

        private void BeginStep(Phase phase, Vector3 to)
        {
            _phase = phase;
            _stepElapsed = 0f;
            _stepFrom = _player.position;
            float walk = _def.CrewDeckWalkMetersPerSecond;
            if (_def.LandingRoute != null && _def.LandingRoute.Length > 0 &&
                BoardingLadders.TryFindNearestNow(_def.LandingRoute[0], GameServices.LadderBoarding.LadderReachMetres, out var ladder) &&
                _crewCrossing.Begin(_player, _hullRoot, _hull.Visual, ladder,
                    phase == Phase.SteppingAboard ? (Vector2)_stepFrom : _stepLanding, walk, _def.StepAshoreLocalMeters))
            {
                _approachSeconds = 0f;
                if (phase == Phase.SteppingAboard)
                    _walk.SeedFromDeckPoint(_crewCrossing.Path.Sole, DrawnHeading(), DrawnHeading());
                else
                    _approachSeconds = Vector2.Distance(_stepFrom, _crewCrossing.DeckFeet) / Mathf.Max(.1f, walk);
                _stepSeconds = _approachSeconds + _crewCrossing.Path.Duration;
                return;
            }
            _stepSeconds = NpcPotCrewRules.StepSeconds(Vector2.Distance(_stepFrom, to), walk, _def.CrewStepHopMeters,
                                                       _def.CrewStepSeconds);
        }

        /// <summary>The arrival's hold: his walk and body off, the hull's framing on, and he reads as standing on
        /// planking (<see cref="ControlMode.OnDeck"/>) without the player's own boat mode being touched.</summary>
        private void HoldThePlayer()
        {
            _playerWalk = _player.GetComponentInParent<PlayerWalkController>();
            _body = _player.GetComponentInParent<Rigidbody2D>();
            if (_body != null)
            {
                _bodyWasSimulated = _body.simulated;
                _body.linearVelocity = Vector2.zero;
            }
            KeepThePlayerHeld();
            // His figure must be drawable on a hull: the travelled-in player is built with a deck rider, and a
            // region's editor-only stand-in rig gets the same one here (a no-op on the real rig).
            DeckRiderVisual.EnsureOn(_player.gameObject);
            _figure = CarriedFigure.Of(_player);

            BoatHullDef hullDef = _hull.Owner != null ? _hull.Owner.Boat : null;
            if (hullDef != null)
                EventBus.Publish(new ActiveBoatChanged(hullDef.Id, hullDef.CameraWorldHeightMeters, hullDef.LengthMeters,
                                                       passenger: true));
            EventBus.Publish(new CarriedAboardChanged(true));
            EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
            _hull.PlayerAboard = true;
            Interactables.Register(_ashoreOffer);
        }

        /// <summary>Asked every frame he is held: the player's own controls re-assert his walk by mode, and a
        /// walk left on would be a second writer of his position.</summary>
        private void KeepThePlayerHeld()
        {
            if (_playerWalk != null && _playerWalk.enabled) _playerWalk.enabled = false;
            if (_body != null && _body.simulated) _body.simulated = false;
        }

        private void ReleaseThePlayer()
        {
            _crewCrossing.End(false);
            if (_hull != null && _player != null) BringHisThings(_hull.gameObject, _player);
            _leaves = double.PositiveInfinity;
            _leavesForWork = _hisTrip = _told = _called = false;
            if (_playerWalk != null) _playerWalk.enabled = true;
            if (_body != null) _body.simulated = _bodyWasSimulated;
            if (_figure != null) _figure.Release();
            Interactables.Unregister(_ashoreOffer);

            _phase = Phase.Ashore;
            _defId = null;
            _def = null;
            if (_hull != null) _hull.PlayerAboard = false;
            _hull = null;
            _hullRoot = null;
            _walk = null;
            _door = null;
            _player = null;
            _playerWalk = null;
            _body = null;
            _figure = null;
            _hasBoardedFrom = false;

            EventBus.Publish(new CarriedAboardChanged(false));
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
        }

        /// <summary>Her hull is gone (region unloaded, boat unbound): set him down where he is and say so.</summary>
        private void Drop(string why)
        {
            // Onto the wharf if there is one to put him on, so a boat that stops being worked never leaves him
            // standing over the water; otherwise where he stands, and the warning says so.
            Vector2 landing = default;
            bool landed = _player != null && TryGetLanding(out landing);
            if (landed) _player.position = new Vector3(landing.x, landing.y, _player.position.z);
            Debug.LogWarning($"[NpcPotCrewRide] {why}; he is set down {(landed ? "on her landing" : "where he stands")}.");
            ReleaseThePlayer();
        }

        private void PoseTheHand()
        {
            if (_figure == null || _hullRoot == null) return;
            if (_walk != null && _walk.CanWalk && _walk.IsSeated)
            {
                Vector2 deck = _walk.LocalPosition;
                _figure.Carry(_hullRoot, new Vector3(deck.x, deck.y, _walk.HeightMetres), CharacterStance.Balance,
                              _walk.HeadingDegrees(DrawnHeading()), _walk.SpeedMetresPerSecond);
                return;
            }
            Vector2 at = _def.CrewStandLocalMeters;
            _figure.Carry(_hullRoot, new Vector3(at.x, at.y, 0f), CharacterStance.Balance, DrawnHeading(), 0f);
        }

        /// <summary>Where he stands on her this frame: the deck walk's point through her drawn projection, or her
        /// crew stand point turned by her heading on a hull with no measured deck.</summary>
        private Vector3 Seat()
        {
            float z = _player.position.z;
            float heading = DrawnHeading();
            if (_walk != null && _walk.CanWalk)
            {
                if (!_walk.IsSeated) _walk.SeedFromDeckPoint(_def.CrewStandLocalMeters, heading, heading);
                return _walk.WorldPosition(_hullRoot, heading, BakeElevation(), z);
            }
            Vector3 offset = _hullRoot.rotation * new Vector3(_def.CrewStandLocalMeters.x, _def.CrewStandLocalMeters.y, 0f);
            return new Vector3(_hullRoot.position.x + offset.x, _hullRoot.position.y + offset.y, z);
        }

        private float DrawnHeading() => DeckWalkController.DrawnHeadingDegreesOf(_hullRoot);

        private float BakeElevation() => DeckWalkController.BakeElevationDegreesOf(_hullRoot);

        /// <summary>Carrying him off while he holds his own boat's line would tow his boat behind hers.</summary>
        private static bool HoldingAnOwnLine()
        {
            BoatMooring[] lines = FindObjectsByType<BoatMooring>();   // once per press, never per frame
            for (int i = 0; i < lines.Length; i++)
                if (lines[i] != null && lines[i].IsHeld) return true;
            return false;
        }

        // ---- the offers -----------------------------------------------------------------------------

        /// <summary>One step-aboard offer per bound boat, made when she binds and dropped when she unbinds;
        /// the step-ashore offer is registered only while he rides. Re-registering is a no-op, so a test that
        /// clears the registry gets them back on the next sync. Called on the presenter's slow tick.</summary>
        internal void SyncOffers()
        {
            if (_boats == null) return;
            for (int i = _aboardOffers.Count - 1; i >= 0; i--)
            {
                StepAboardOffer offer = _aboardOffers[i];
                if (_boats.TryGetBoat(offer.DefId, out _, out _, out _)) { Interactables.Register(offer); continue; }
                Interactables.Unregister(offer);
                _aboardOffers.RemoveAt(i);
            }
            for (int b = 0; b < _boats.BoundCount; b++)
            {
                if (!_boats.TryGetBoatAt(b, out NpcPotDayDef def, out MooredBoat hull, out _)) continue;
                if (HasOffer(def.Id)) continue;
                BoatHullDef hullDef = hull.Owner != null ? hull.Owner.Boat : null;
                // Offered at the top of her ladder (where her skipper steps ashore too), within the game's own
                // boarding reach; a boat with no landing route is offered from her hull, half her length further.
                float boardReach = GameServices.Config != null ? GameServices.Config.BoardReachMetres : HeadlessReachMetres;
                bool atLadder = def.LandingRoute != null && def.LandingRoute.Length > 0;
                float reach = atLadder ? boardReach
                                       : NpcPotCrewRules.BoardReach(hullDef != null ? hullDef.LengthMeters : 0f, boardReach);
                var made = new StepAboardOffer(this, def.Id, reach, atLadder, atLadder ? def.LandingRoute[0] : Vector2.zero);
                _aboardOffers.Add(made);
                Interactables.Register(made);
            }
            if (_phase != Phase.Ashore) Interactables.Register(_ashoreOffer);
            else Interactables.Unregister(_ashoreOffer);
        }

        private bool HasOffer(string defId)
        {
            for (int i = 0; i < _aboardOffers.Count; i++)
                if (_aboardOffers[i].DefId == defId) return true;
            return false;
        }

        internal Vector2 HullPositionOf(string defId)
            => _boats != null && _boats.TryGetBoat(defId, out _, out MooredBoat hull, out _)
                ? (Vector2)hull.transform.position : Vector2.zero;

        internal Vector2 PlayerPosition => _player != null ? (Vector2)_player.position : Vector2.zero;

        /// <summary><i>Step aboard</i> on one skipper's boat; whoever may not is told so.</summary>
        private sealed class StepAboardOffer : IInteractable, IMultiActionInteractable
        {
            private readonly NpcPotCrewRide _ride;
            private readonly string _id;

            private readonly bool _atLadder;
            private readonly Vector2 _ladderTop;

            public StepAboardOffer(NpcPotCrewRide ride, string defId, float reachMetres, bool atLadder, Vector2 ladderTop)
            {
                _ride = ride;
                _atLadder = atLadder;
                _ladderTop = ladderTop;
                DefId = defId;
                _id = StepAboardIdPrefix + defId;
                ReachMeters = reachMetres;
            }

            public string DefId { get; }
            public string Id => _id;
            public string VerbLabel => "Step aboard";
            public Vector2 WorldPosition => _atLadder ? _ladderTop : _ride.HullPositionOf(DefId);
            public float ReachMeters { get; }
            // Not his to board: the press still gets an answer, but only when nothing else in reach wants it.
            public int Priority => _ride.CanBoard(DefId) ? BoardingRung : InteractPriority.LastResort;
            public InteractContext Contexts => InteractContext.OnFoot;
            public bool RequiresFacing => false;
            public bool IsAvailable => _ride != null && _ride.AnswerFor(DefId) != BoardingAnswer.NotAtBerth;
            public void Interact(in InteractActor actor) { if (_ride != null) _ride.AskAboard(DefId); }
            public int ActionCount => 1 + SetDownCount;
            public string ActionLabel(int index) => index == 0 ? VerbLabel : SetDown(index - 1)?.VerbLabel;
            public bool ActionAvailable(int index) => index == 0 || SetDown(index - 1) != null;
            public void Interact(in InteractActor actor, int index)
            {
                if (index == 0) Interact(actor);
                else SetDown(index - 1)?.Interact(actor);
            }
        }

        /// <summary>With something in his hands the press at her side still means the boat first: he signed on, and the
        /// rod or the pail comes with him (<see cref="InteractPriority.ToolTarget"/>). Setting it down here instead is
        /// the next row of the same list (<see cref="SetDown"/>).</summary>
        private static int BoardingRung =>
            GameServices.Hands != null && GameServices.Hands.IsCarrying ? InteractPriority.ToolTarget : InteractPriority.Fixture;

        /// <summary>How many of the things in his hands can be set down by their own press.</summary>
        private static int SetDownCount => SetDown(1) != null ? 2 : SetDown(0) != null ? 1 : 0;

        /// <summary>The <paramref name="index"/>-th thing in his hands whose own press sets it down, or null. A thing
        /// held in both hands counts once. Allocation-free (read every frame).</summary>
        private static IInteractable SetDown(int index)
        {
            if (GameServices.Hands is not IHandsCarrier hands || hands.Slots == null) return null;
            IInteractable right = SetsDown(hands.Slots.Right);
            IInteractable left = SetsDown(hands.Slots.Left);
            if (ReferenceEquals(left, right)) left = null;
            if (right == null) { right = left; left = null; }
            return index == 0 ? right : index == 1 ? left : null;
        }

        private static IInteractable SetsDown(ICarriable held)
            => held is IInteractable press && press.Priority == InteractPriority.Held ? press : null;

        /// <summary><i>Step ashore</i> from anywhere on her deck, only while she lies at her berth.</summary>
        private sealed class CrewStepAshoreOffer : IInteractable, IMultiActionInteractable
        {
            private readonly NpcPotCrewRide _ride;

            public CrewStepAshoreOffer(NpcPotCrewRide ride) => _ride = ride;

            public string Id => StepAshoreId;
            public string VerbLabel => "Step ashore";
            public Vector2 WorldPosition => _ride.PlayerPosition;   // he carries the way off with him
            public float ReachMeters => GameServices.Config != null ? GameServices.Config.StepAshoreReachMetres : HeadlessReachMetres;
            public int Priority => BoardingRung;
            public InteractContext Contexts => InteractContext.OnFoot | InteractContext.OnDeck;
            public bool RequiresFacing => false;
            public bool IsAvailable => _ride != null && _ride.CanStepAshore;
            public void Interact(in InteractActor actor) { if (_ride != null) _ride.TryStepAshore(); }
            public int ActionCount => 1 + SetDownCount;
            public string ActionLabel(int index) => index == 0 ? VerbLabel : SetDown(index - 1)?.VerbLabel;
            public bool ActionAvailable(int index) => index == 0 || SetDown(index - 1) != null;
            public void Interact(in InteractActor actor, int index)
            {
                if (index == 0) Interact(actor);
                else SetDown(index - 1)?.Interact(actor);
            }
        }
    }
}
