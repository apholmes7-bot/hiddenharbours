using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The island week owns its note from the first meeting through Ginny's word. Other
    /// openings retain the original onboarding sequence. QuestPanelPresenter draws both.
    /// </summary>
    public sealed class OnboardingDirector : MonoBehaviour
    {
        [Tooltip("How long the closing 'sail her home / fair winds' line lingers after the dory is repaired (real seconds).")]
        [SerializeField] private float _doneSeconds = 6f;

        // The stable content ids each beat waits on live in OnboardingProgress (the one place the
        // derivation and the signal handlers below both read them from).

        private OnboardingFlags _flags;

        // VS-08: persisted via the save file, not PlayerPrefs. Lazy, because an EditMode AddComponent
        // does not run Awake and the step must still be askable there.
        private OnboardingFlags Flags => _flags ??= new OnboardingFlags(FlagStore);
        private IFlagStore FlagStore => _flagStore ??= new SaveFlagStore();
        private IFlagStore _flagStore;

        // The note the nudge is written on. Made here rather than found, so the opening works in any
        // scene that has a director — the same reasoning that had this file build its own canvas before.
        private QuestPanelPresenter _panel;

        // What THIS SESSION has heard on the bus. Never the answer by itself: each is OR-ed with the
        // fact read from the save (see Facts), so they only matter where the save cannot answer yet —
        // a rig with no save service, or the frame between a signal and the write behind it. Cleared
        // when a game is loaded, so one save's session cannot colour the next one's note.
        private bool _landedCatch;
        private bool _hasCodLicence;
        private bool _hasRod;
        private bool _boughtDory;
        private float _doneTimer;
        private bool _subscribed;

        // The story gate's note, once the opening has gone quiet. Reading the facts allocates, so the
        // note is kept and read again only when something that could change it has happened: a catch,
        // a sale, a licence, a repair, a load, or a new day.
        private string _template;
        private ControlDevice _templateDevice;
        private string _expanded;
        private int _openingRoom;
        private string _gateNote;
        private bool _potsGiven, _onlyCurrent;
        private int _errandRows;
        private readonly IslandErrands.TaskList _errands = new IslandErrands.TaskList();
        private bool _gateNoteStale = true;
        private int _gateNoteDay = int.MinValue;

        private void Awake()
        {
            _panel = GetComponent<QuestPanelPresenter>();
            if (_panel == null) _panel = gameObject.AddComponent<QuestPanelPresenter>();
        }

        private void OnEnable()  => Subscribe();
        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            if (_subscribed) return;
            EventBus.Subscribe<FishCaught>(OnCaught);
            EventBus.Subscribe<LicensePurchased>(OnLicence);
            EventBus.Subscribe<GearPurchased>(OnGear);
            EventBus.Subscribe<BoatPurchased>(OnBoatBought);
            EventBus.Subscribe<BoatRepaired>(OnBoatRepaired);
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            EventBus.Subscribe<CatchLanded>(OnCatchLanded);
            EventBus.Subscribe<CatchSold>(OnCatchSold);
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            EventBus.Unsubscribe<FishCaught>(OnCaught);
            EventBus.Unsubscribe<LicensePurchased>(OnLicence);
            EventBus.Unsubscribe<GearPurchased>(OnGear);
            EventBus.Unsubscribe<BoatPurchased>(OnBoatBought);
            EventBus.Unsubscribe<BoatRepaired>(OnBoatRepaired);
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            EventBus.Unsubscribe<CatchLanded>(OnCatchLanded);
            EventBus.Unsubscribe<CatchSold>(OnCatchSold);
            _subscribed = false;
        }

        private void Update()
        {
            if (_panel == null) return;

            // The island route takes precedence even on the frame the launch signal arrives.
            // After the word there is no more checklist, including on a demo Continue. A demo that goes on
            // keeps the everyday part of it (EverydayNote).
            if (Flags.Get(OnboardingFlags.FirstWeekKey) || DemoBuild.Enabled)
            {
                SetHint(IslandWeekNote());
                return;
            }

            OnboardingStep step = CurrentStep;
            if (step == OnboardingStep.Done)
            {
                if (_doneTimer > 0f)
                {
                    _doneTimer -= Time.unscaledDeltaTime;
                    // First the warm close, then the practical "sail home" nudge as it lingers.
                    SetHint(_doneTimer > _doneSeconds * 0.5f ? WorldStrings.OnboardDone : WorldStrings.OnboardSailHome);
                }
                else SetHint(GateNote());
                return;
            }

            string beat = OnboardingProgress.LineFor(step);
            if (beat != _beat || _beatDevice != ActiveControlDevice.Current)
            {
                _beat = beat;
                _beatDevice = ActiveControlDevice.Current;
                _beatSaid = WorldStrings.ForDevice(beat);
            }
            SetHint(_beatSaid);
        }

        private string _beat, _beatSaid;
        private ControlDevice _beatDevice;

        /// <summary>
        /// The beat the player is on, decided from state: what the save holds
        /// (<see cref="OnboardingProgress.Read"/>) OR what this session has heard. Public and
        /// input-free, so a test can build a director over a save and ask — which is also the proof
        /// that a Continue and a reload land on the same beat as the session that made the save.
        /// Alloc-free (a few short list scans), so asking every frame is within rule 7.
        /// </summary>
        public OnboardingStep CurrentStep
        {
            get
            {
                OnboardingFacts facts = Facts();
                return OnboardingProgress.StepFor(in facts);
            }
        }

        private OnboardingFacts Facts()
        {
            OnboardingFacts saved = OnboardingProgress.Read(GameServices.Save?.Current, Flags);
            bool boughtDory = saved.BoughtDory || _boughtDory;
            bool hasRod = saved.HasRod || _hasRod;
            bool hasCodLicence = saved.HasCodLicence || _hasCodLicence;
            return new OnboardingFacts(
                metGinny: saved.MetGinny,
                landedCatch: saved.LandedCatch || _landedCatch || hasCodLicence || hasRod || boughtDory,
                hasCodLicence: hasCodLicence,
                hasRod: hasRod,
                boughtDory: boughtDory,
                doryRepaired: saved.DoryRepaired,
                onboarded: saved.Onboarded);
        }

        /// <summary>The note of the island week right now: the checklist up to the word, the everyday note after
        /// it, and the ferry's row the day she is mended. Null when there is nothing to say.</summary>
        public string IslandWeekNote()
        {
            StoryGateDef gate = StoryGates.FirstLive(FlagStore);
            return WithFerry(gate != null ? IslandNote(gate) : EverydayNote(StoryGates.FirstGiven(FlagStore)));
        }

        // ---- after the word --------------------------------------------------------------------

        private double _lowAt = double.NaN, _lowReadAt;
        private string _lowLine;

        /// <summary>After the word, on every later day: the pots, what neighbours still ask, and the next low
        /// water. Null while no demo goes on after its word.</summary>
        private string EverydayNote(StoryGateDef gate)
        {
            IGameClock clock = GameServices.Clock;
            if (gate == null || clock == null) return null;
            string last = LowWater(gate.Opening, clock.TotalSeconds) ?? DemoFerry.Def.WaitsLine;
            int room = QuestPanelLayout.MaxLines - 1;
            if (FerryDay && last != DemoFerry.Def.WaitsLine) room--;
            return _errands.Read(GameServices.Save, clock.DayIndex + 1, last, room);
        }

        // Finding the turn walks the tide, so it is looked for again only when that low has passed, or the
        // clock stands earlier than when it was looked for.
        private string LowWater(IslandOpening opening, double now)
        {
            if (string.IsNullOrEmpty(opening?.LowWater)) return null;
            if (now < _lowAt && now >= _lowReadAt) return _lowLine;
            double? low = TideTurningPoints.NextLow(GameServices.Environment, GameServices.Config, now);
            _lowReadAt = now;
            _lowAt = low ?? double.NaN;
            return _lowLine = low.HasValue
                ? string.Format(opening.LowWater, PotNote.Stamp(low.Value, GameServices.SecondsPerDay, nearest: true))
                : null;
        }

        private static bool FerryDay => DemoFerry.Stands && GameServices.Clock != null &&
                                        GameServices.Clock.DayIndex + 1 == DemoFerry.Def.FromDay;

        private string _ferryFor, _ferryNote;

        /// <summary>The day the ferry is mended the note says so, whatever else is on it, where there is a line
        /// left. After that day the bedtime book carries it.</summary>
        private string WithFerry(string note)
        {
            if (!FerryDay) return note;
            string line = DemoFerry.Def.WaitsLine;
            if (string.IsNullOrEmpty(note)) return line;
            if (note != _ferryFor)
            {
                _ferryFor = note;
                _ferryNote = note.Contains(line) || QuestPanelLayout.Rows(note).Count >= QuestPanelLayout.MaxLines
                    ? note : note + "\n" + line;
            }
            return _ferryNote;
        }

        private string IslandNote(StoryGateDef gate)
        {
            if (gate == null) return null;
            IslandOpening opening = gate.Opening;
            if (opening?.Run == null) return GateNote();
            OnboardingFacts facts = Facts();
            string line = opening.Next(in facts, GameServices.Save?.Current, FlagStore,
                InteractActorProbe.Current.HasShellfish);
            bool openingNote = line != null;
            line ??= GateNote();
            if (line != _template || _templateDevice != ActiveControlDevice.Current)
            {
                _template = line;
                _templateDevice = ActiveControlDevice.Current;
                _expanded = WorldStrings.ForDevice(line);
                _openingRoom = QuestPanelLayout.MaxLines - QuestPanelLayout.Rows(_expanded).Count;
            }
            return openingNote && _openingRoom > 0
                ? _errands.Read(GameServices.Save, (GameServices.Clock?.DayIndex ?? 0) + 1,
                    _expanded, _openingRoom, opening: true)
                : _expanded;
        }

        // ---- signals ------------------------------------------------------------------------
        // Public so a test can drive each through the same path the bus uses (an EditMode AddComponent
        // does not run OnEnable, so nothing is subscribed there).

        /// <summary>Remember the first catch for the legacy opening.</summary>
        public void OnCaught(FishCaught e)
        {
            _landedCatch = true;
            _gateNoteStale = true;
            if (!Flags.LandedCatch) Flags.LandedCatch = true;
        }

        public void OnCatchLanded(CatchLanded e) => _gateNoteStale = true;
        public void OnCatchSold(CatchSold e) => _gateNoteStale = true;

        /// <summary>Only the COD licence moves the note on. A licence is the one named by its Def id:
        /// the clam licence Ginny fronts is a different licence and must not count as this one.</summary>
        public void OnLicence(LicensePurchased e)
        {
            _gateNoteStale = true;
            if (e.LicenseId == OnboardingProgress.CodLicenceId) _hasCodLicence = true;
        }

        public void OnGear(GearPurchased e)
        {
            if (e.GearId == OnboardingProgress.RodGearId) _hasRod = true;
        }

        /// <summary>The damaged dory, paid for. Written down because <c>SaveData.OwnedBoats</c> cannot
        /// say it: that list also takes every hull she has had the helm of.</summary>
        public void OnBoatBought(BoatPurchased e)
        {
            if (e.BoatId != OnboardingProgress.DoryBoatId) return;
            _boughtDory = true;
            if (!Flags.BoughtDory) Flags.BoughtDory = true;
        }

        public void OnBoatRepaired(BoatRepaired e)
        {
            _gateNoteStale = true;
            if (Flags.Onboarded) return;
            if (e.BoatId != OnboardingProgress.DoryBoatId) return;
            Flags.Onboarded = true;      // the dory is earned + seaworthy — persist so the opening never re-triggers
            _doneTimer = _doneSeconds;
        }

        /// <summary>A game was loaded over this session: what the session heard belonged to the game
        /// before it. The save just restored is the whole truth from here.</summary>
        public void OnGameLoaded(GameLoaded e)
        {
            _doneTimer = 0f;
            _landedCatch = false;
            _hasCodLicence = false;
            _hasRod = false;
            _boughtDory = false;
            _gateNoteStale = true;
            _lowAt = double.NaN;    // another game, another tide
        }

        // ---- the story gate's note ----------------------------------------------------------

        /// <summary>
        /// What the Tasks note says once the opening is done: the first thing still to do before a live
        /// story gate's islander will give the word, in the gate's own words (<see cref="StoryGateDef"/>),
        /// or null. With no live gate this is two flag reads and nothing else; with one, the facts are
        /// read only when the note has gone stale.
        /// </summary>
        public string GateNote()
        {
            StoryGateDef gate = StoryGates.FirstLive(FlagStore);
            if (gate == null) return null;

            bool potsGiven = Flags.Get(gate.Opening?.PotsGivenFlag);
            IGameClock clock = GameServices.Clock;
            int day = clock != null ? clock.DayIndex : 0;
            if (_gateNoteStale || day != _gateNoteDay || potsGiven != _potsGiven)
            {
                _potsGiven = potsGiven;
                _gateNote = StoryGates.TaskNote(FlagStore, out bool beforeWordDay);
                _onlyCurrent = !beforeWordDay;
                // Leave room for the required task, even if the first landing comes late.
                _errandRows = (beforeWordDay || potsGiven) && _gateNote != null
                    ? QuestPanelLayout.MaxLines - QuestPanelLayout.Rows(_gateNote).Count : 0;
                _gateNoteStale = false;
                _gateNoteDay = day;
            }
            return _errandRows > 0 ? _errands.Read(GameServices.Save, day + 1, _gateNote, _errandRows, opening: _onlyCurrent) : _gateNote;
        }

        // ---- the nudge ----------------------------------------------------------------------

        /// <summary>
        /// Hand this beat's line to the note; null or empty takes the note down. Called every frame and
        /// deliberately unguarded here — <see cref="QuestPanelPresenter.Show"/> change-detects, so an
        /// unchanged nudge costs one string compare and draws nothing (rule 7).
        /// </summary>
        private void SetHint(string text) => _panel.Show(text);
    }
}
