using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// The adaptive audio director (VS-27/28 scaffold). SELF-INSTALLING via
    /// <see cref="RuntimeInitializeOnLoadMethodAttribute"/> (no GreyboxBuilder wiring): it bootstraps a
    /// persistent GameObject before the first scene's gameplay, builds its mix buses, subscribes to the
    /// EXISTING Core signals, and adapts the soundscape:
    /// <list type="bullet">
    ///   <item>a calm-sea AMBIENT BED (always; it, the sea beds and the gulls duck under a roof, by the clip
    ///   set's <see cref="AudioClipSetDef.IndoorsAmbienceGain"/>, whenever <see cref="PlayerStorey.Indoors"/>),</item>
    ///   <item>GULL CALLS that follow the gulls: single calls from the birds near the view (read through
    ///   <see cref="IBirdPresence"/>), each panned to its bird, and silence when none is near,</item>
    ///   <item>moderate and rough water beds following continuous sea state,</item>
    ///   <item>a sparse, game-clock-scheduled foghorn when visibility falls,</item>
    ///   <item>the OARS ON THE STROKE: a catch sound on the frame a rowing blade goes in and a light drip
    ///   on the frame it comes out, for the player's boat and any rower within earshot, heard through
    ///   the Core <see cref="OarBladeWater"/> the oar splash publishes (<see cref="OarStrokePlayer"/>);
    ///   silent while nobody rows,</item>
    ///   <item>an engine boat's looping outboard BED while aboard, riding the boat's speed over
    ///   ground,</item>
    ///   <item>TALK as a speech bubble fills: a soft tick about every third letter, pitched per villager,
    ///   overheard lines quieter and the player's thoughts quieter still, heard through the Core
    ///   <see cref="DialogueTypewriterTick"/> (<see cref="TalkTickPlayer"/>),</item>
    ///   <item>a CATCH STING on <see cref="FishCaught"/>,</item>
    ///   <item>"made it home" WARMTH on <see cref="CatchSold"/>, and on coming ashore — but the ashore
    ///   exhale is EARNED: it fires only when the sea had become a worry that trip (the rising-wind tell
    ///   peaked past a small threshold), so a flat-calm hop ends quietly (P5 "warmth is earned"),</item>
    ///   <item>the SACRED rising-wind TELL — as the <see cref="IEnvironmentService"/> wind strengthens
    ///   the bed thins and a cue rises, audible BEFORE the sea turns dangerous (Pillar 1),</item>
    ///   <item>the MUSIC bus playing the clip set's songs one after another, a gap apart
    ///   (<see cref="MusicCycle"/>); a set without songs leaves it silent.</item>
    ///   <item>a VENUE'S OWN MUSIC (<see cref="VenueMusicPlayer"/>, one per <see cref="VenueMusicDef"/>): the St Peters
    ///   tavern's waltz while it is open and lit, full in the barroom and low-passed through its walls, its beat
    ///   published on <see cref="MusicClocks.Current"/>; the song bus yields to it while it is heard.</item>
    ///   <item>a REGION'S OUTDOOR THEME (<see cref="RegionThemePlayer"/>, one per <see cref="RegionThemeDef"/>):
    ///   St Peters village's theme in the mix that fits the hour (dawn, day, dusk, night), one playhead across
    ///   the four, the change landing on a bar line; quieter under a roof, giving way to a venue's music as the
    ///   song bus does, and fading out once under way on the water.</item>
    /// </list>
    /// Independent ambience/SFX/music volumes; cues duck the beds; nothing allocates per frame. Real
    /// owner SFX slot into the serialized clip refs later — placeholders are generated procedurally
    /// (see <c>Assets/_Project/Audio/AUDIO-MANIFEST.md</c>). All the decisions live in the pure,
    /// EditMode-tested <see cref="AudioDirectorLogic"/>; this class is just the player.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioDirector : MonoBehaviour, IAudioMix
    {
        private static AudioDirector _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[AudioDirector]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AudioDirector>();
        }

        // ---- player-set mix (independent buses) ---------------------------------------------
        [Header("Mix (independent bus volumes, 0..1)")]
        [SerializeField, Range(0f, 1f)] private float _masterVolume   = 1f;
        [SerializeField, Range(0f, 1f)] private float _ambienceVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float _sfxVolume      = 1f;
        [SerializeField, Range(0f, 1f)] private float _musicVolume    = 0.6f;

        // ---- IAudioMix: the player's faders (M1 §7.8's settings sheet) -----------------------
        // The settings sliders drive these through the Core seam, so UI never references Audio. They
        // are the SAME serialized fields the owner tunes in the Inspector — one set of volumes, not a
        // player copy shadowing an authored one — so a mid-play Inspector drag still works, and the mix
        // lands on the next pass either way (ApplyMix runs every frame). Clamped at the seam: nothing
        // outside can push a bus out of range.

        /// <inheritdoc/>
        public float MasterVolume   { get => _masterVolume;   set => _masterVolume   = Mathf.Clamp01(value); }
        /// <inheritdoc/>
        public float AmbienceVolume { get => _ambienceVolume; set => _ambienceVolume = Mathf.Clamp01(value); }
        /// <inheritdoc/>
        public float SfxVolume      { get => _sfxVolume;      set => _sfxVolume      = Mathf.Clamp01(value); }
        /// <inheritdoc/>
        public float MusicVolume    { get => _musicVolume;    set => _musicVolume    = Mathf.Clamp01(value); }

        /// <summary>The footsteps' player (tests and captures read what it has voiced).</summary>
        public FootstepPlayer Footsteps => _footsteps;

        /// <summary>The rain beds' player (tests and captures).</summary>
        public RainBedPlayer RainBeds => _rain;

        /// <summary>The hearth's player (tests and captures).</summary>
        public HearthPlayer Hearth => _hearth;

        /// <summary>The outdoor place loops' player: shore, wharf, brook, hens (tests and captures).</summary>
        public PlaceLoopPlayer Places => _placeLoops;

        /// <summary>The songbirds' player (tests and captures).</summary>
        public SongbirdPlayer Songbirds => _songbirdPlayer;

        /// <summary>The one-shot cues' player: doors, the tavern, the store, home, the notebook, the camera (tests and captures).</summary>
        public OneShotPlayer OneShots => _oneShots;

        [Header("Tuning")]
        [Tooltip("Wind/environment poll cadence (Hz). Matches the HUD's 4 Hz sampling — not per frame.")]
        [SerializeField] private float _envSampleHz = 4f;
        [Tooltip("Loudness of the aboard outboard-engine bed (engine boats) relative to the ambience bus.")]
        [SerializeField, Range(0f, 1f)] private float _engineLayerGain = 0.8f;

        [Header("Gull calls (they follow the birds near the view)")]
        [SerializeField] private GullCallTuning _gullCalls = new GullCallTuning();

        [Header("Clips (placeholders generated if empty; slot owner SFX here later)")]
        [SerializeField] private AudioClip _calmBed;
        [SerializeField] private AudioClip _gulls;
        private AudioClip[] _gullTakes = new AudioClip[0];   // the set's separate gull calls (played instead of _gulls)
        [SerializeField] private AudioClip _hullRow;          // oar stroke: the catch and release are cut from it
        [SerializeField] private AudioClip _outboardEngine;   // looping outboard-engine bed (engine boats)
        [SerializeField] private AudioClip _windTell;
        [SerializeField] private AudioClip _catchSting;
        [SerializeField] private AudioClip _homeWarmth;

        [Header("Moment cues (juice charter §4.5; NO placeholders — an empty slot is silent until the owner's file lands)")]
        [SerializeField] private AudioClip _landingHit;   // JuiceMomentCue(Landing)
        [SerializeField] private AudioClip _saleChime;    // CatchSold (plays _homeWarmth while empty)
        [SerializeField] private AudioClip _digStrike;    // JuiceMomentCue(DigImpact)
        [SerializeField] private AudioClip _castEntry;    // JuiceMomentCue(CastEntry)

        [Header("Sea state and visibility")]
        [SerializeField] private AudioClip _moderateSeaBed;
        [SerializeField] private AudioClip _roughSeaBed;
        [SerializeField] private AudioClip _foghorn;

        // ---- runtime sources ----------------------------------------------------------------
        private AudioSource _bed;     // calm-sea bed (ambience)
        private GullCallPlayer _gullPlayer;   // gull calls (ambience): one-shot voices, one call each
        private OarStrokePlayer _oarPlayer;   // the oars on the stroke (ambience): pooled one-shot voices
        private OarStrokeAudioTuning _oarTuning;
        private TalkTickPlayer _talkPlayer;   // talk as the bubble fills (sfx): pooled one-shot voices
        private TalkTickTuning _talkTuning;
        private AudioClip _talkTick;          // the TalkTick slot (null = silent, no placeholder)
        private FootstepPlayer _footsteps;    // a step on each drawn footfall (sfx): pooled one-shot voices
        private FootstepTuning _footTuning;
        private RainBedPlayer _rain;          // rain on the ground and on water (ambience), following the drawn rain
        private RainAudioTuning _rainTuning;
        private ThunderPlayer _thunder;       // follows the lightning Core reports, by its distance (silent with no takes)
        private ThunderAudioTuning _thunderTuning;
        private AudioClip _rainOnGround;      // the RainOnGround slot (null = silent, no placeholder)
        private AudioClip _rainOnWater;       // the RainOnWater slot (null = silent)
        private HearthPlayer _hearth;         // a venue's fire, inside only (ambience)
        private HearthAudioTuning _hearthTuning;
        private AudioClip _tavernHearth;        // the TavernHearth slot (null = silent)
        private AudioClip _shoreSand;         // the outdoor place slots (null = silent, no placeholder)
        private AudioClip _shoreRocks;
        private AudioClip _surfFar;
        private AudioClip _dockLapping;
        private AudioClip _creek;
        private AudioClip _hens;
        private AudioClip _meadowWind;        // the MeadowWind slot (null = silent)
        private AudioSource _meadowSource;
        private float _meadow01;              // the wind in the grass, eased (0..Gain)
        private float _meadowTarget;          // ...its target at the last 4 Hz sample
        private OutdoorAudioTuning _outdoorTuning;   // carries the songbird phrases (takes, not a slot)
        private PlaceLoopPlayer _placeLoops;      // at most two place loops at once (ambience)
        private AudioSource[] _placeVoices;
        private AudioSource _songbirdSource;
        private SongbirdPlayer _songbirdPlayer;
        private readonly DirectorShoreGround _shoreGround = new DirectorShoreGround();
        private float _windMs;                // the wind's strength at the last sample (the songbirds fall quiet in it)
        private float _seaNear01 = 1f;        // how near the sea is (eased): scales the three sea beds; 1 = today's level
        private float _seaNearTarget = 1f;    // ...its target at the last 4 Hz sample
        private float _seaRoof01;             // 0 outdoors .. 1 under a roof, for the sea beds (their own, slower step)
        private AudioLowPassFilter[] _seaWalls = new AudioLowPassFilter[0];   // the walls' muffle on the three sea beds

        /// <summary>How near the sea is now, 0..1 (eased; tests and captures).</summary>
        public float SeaNearness => _seaNear01;

        /// <summary>The wind in the grass now (eased, before the bus; tests and captures).</summary>
        public float MeadowLevel => _meadow01;

        /// <summary>The wind in the grass's voice (tests and captures).</summary>
        public AudioSource MeadowVoice => _meadowSource;

        /// <summary>The sea beds' roof blend now, 0 outdoors .. 1 under a roof (tests and captures).</summary>
        public float SeaRoof => _seaRoof01;
        private OneShotPlayer _oneShots;     // one-shot cues on the moments that already exist (sfx): pooled voices
        private OneShotTuning _oneShotTuning;
        private bool[] _inPlace = new bool[0];      // per cue: the player was in its place at the last look (PlaceEntered)
        private bool[] _placeRead = new bool[0];    // per cue: there has been a first look (a load inside rings nothing)
        private AudioListener _listener;     // where the stroke sounds are heard from (found on demand)
        private float _nextListenerSearch;    // unscaled time before which a missing listener is not searched for again
        private AudioSource _engine;  // outboard-engine bed (ambience, aboard an engine hull)
        private AudioSource _tell;    // rising-wind tell (ambience, wind-driven)
        private AudioSource _cue;     // one-shot stings/warmth (sfx)
        private AudioSource _music;   // music bus: the set's songs in turn (silent without songs; volume + duck are live)
        private AudioSource _moderateSea;
        private AudioSource _roughSea;
        private AudioSource _fogHorn;

        // ---- state --------------------------------------------------------------------------
        private ControlMode _mode = ControlMode.OnFoot;
        private string _boatId;       // last active hull id (from ActiveBoatChanged) — picks the boat bed
        private float _engineLevel;   // 0..1 crossfade level for the engine bed
        private float _engineThrottle01; // 0..1 from the active boat's speed over ground (4 Hz poll)
        private bool _tellActive;
        private float _tell01;
        private float _peakWindThisTrip; // the hardest wind (m/s) since boarding — gates the home-exhale
        private float _duck;          // 0..1, set by a cue, decays per frame
        private float _envTimer;
        private bool _subscribed;
        private float _seaState01;
        private double _lastFogGameSeconds;
        private bool _hasFogClockSample;
        private MusicCycle _songCycle;  // what the music bus plays next (null until the set is read)
        private MusicMixTuning _musicMix = new MusicMixTuning();          // where the music sits (the set's MusicMix)
        private float _musicTalkDip01;                                     // 0 .. 1, the music's ease back under a conversation
        private float _catchStingGain = 1f;     // the set's CatchStingGain (1 without a set: the old behaviour)
        private float _catchStingMinGap;        // the set's CatchStingMinGapSeconds (0 without a set)
        private double _lastCatchSting = double.NegativeInfinity;   // unscaled time the sting last played
        private VenueMusicPlayer[] _venueMusic = new VenueMusicPlayer[0];   // one per VenueMusicDef (the tavern's waltz)
        private float _songBusYield;    // 0..1, how far the song bus gives way to the most present venue's music
        private RegionThemePlayer[] _regionThemes = new RegionThemePlayer[0];   // one per RegionThemeDef (St Peters village)
        private Vector2 _boardedAt;     // where the listener was when the player last stepped aboard (the theme's under-way distance)

        // ---- the rest of the score (title, places, sea, stingers) --------------------------------
        private RegionThemePlayer _title;                                  // the title screen's loop
        private RegionThemePlayer[] _places = new RegionThemePlayer[0];   // one per place tune (home, light station, store)
        private ScoreThemeDef[] _placeDefs = new ScoreThemeDef[0];
        private SeaThemePlayer _sea;                                       // calm, breeze and rough on one clock
        private StingerSetDef _stingers;
        private AudioSource _stinger;                                      // the stingers' one-shot voice (music bus)
        private MusicLead _lead;                                           // the one tune that leads now
        private int _leadIndex;                                            // which place or region theme leads
        private ThemeHandOver _enter;                                      // how the incoming tune starts (one frame)
        private bool _handOverPending;                                     // the outgoing tune waits for the incoming one's bar line
        private double _holdUntilDsp;                                      // ...which is this audio-clock time
        private float _releaseSeconds;                                     // ...and then releases over this (0 = its own fade)
        private string _regionId;                                          // the region read this frame (the stingers reuse it)
        private double _lastStinger = double.NegativeInfinity;            // unscaled time the last stinger played
        private double _tripStartGameSeconds;                              // the game clock when the player last stepped aboard
        private bool _tripWentOut;                                         // this trip went the home stinger's distance out
        private int _weatherBand = -1;                                     // the sea's band at the last sample (-1: none yet)
        private double _lastWeatherSting = double.NegativeInfinity;       // unscaled time the weather stinger last played
        private SleepPhase _sleepPhase;                                    // the last sleep phase heard
        private int _conversationsUp;                                      // conversations opened and not yet closed (Core signals)
        private float _indoorsAmbienceGain = 1f;                           // the set's IndoorsAmbienceGain (1 without a set: no duck)
        private float _indoorsAmbienceBlendSeconds;                        // the set's IndoorsAmbienceBlendSeconds (0 without a set: instant)
        private float _indoors01;                                          // 0 outdoors .. 1 under a roof (PlayerStorey.Indoors), stepped

        // ---- lifecycle ----------------------------------------------------------------------

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;

            // The player's stored faders land over the authored defaults (a no-op on a first run), and the
            // mix is published as the Core seam the settings sheet drives (M1 §7.8).
            GameSettings.LoadInto(this);
            GameServices.AudioMix = this;

            ApplyClipSet();
            BuildSources();
            BuildVenueMusic();
            BuildRegionThemes();
            BuildScore();
            ApplyMix();
        }

        /// <summary>
        /// Takes the real recordings out of <see cref="AudioClipSetDef"/> — content is data (rule 2), so
        /// slotting a sound is an asset edit and never a change to this file.
        ///
        /// <para>It runs here rather than in <see cref="Bootstrap"/> because
        /// <c>AddComponent&lt;AudioDirector&gt;()</c> runs <c>Awake</c> synchronously: anything assigned
        /// after that call would land AFTER <see cref="BuildSources"/> had already handed the sources
        /// their clips. Awake is also the one path a scene-placed director would take. What the charter
        /// asked for is the ordering, and it holds — the clips are in the fields before the first
        /// <c>MakeSource</c>.</para>
        ///
        /// <para>A slot the set leaves null keeps its procedural placeholder, which is the honest state
        /// for a sound we have no correctly-licensed recording for yet.</para>
        /// </summary>
        private void ApplyClipSet()
        {
            var set = AudioClipSets.Effective();
            if (set == null) return;

            if (set.CalmBed        != null) _calmBed        = set.CalmBed;
            if (set.Gulls          != null) _gulls          = set.Gulls;
            if (set.GullCalls      != null) _gullTakes      = set.GullCalls;   // the separate calls, played instead of the slot
            if (set.HullRow        != null) _hullRow        = set.HullRow;
            _motoring = set.Motoring;
            if (set.OutboardEngine != null) _outboardEngine = set.OutboardEngine;
            if (set.WindTell       != null) _windTell       = set.WindTell;
            if (set.CatchSting     != null) _catchSting     = set.CatchSting;
            _catchStingGain = set.CatchStingGain;
            _catchStingMinGap = set.CatchStingMinGapSeconds;
            _indoorsAmbienceGain = set.IndoorsAmbienceGain;
            _indoorsAmbienceBlendSeconds = set.IndoorsAmbienceBlendSeconds;
            if (set.HomeWarmth    != null) _homeWarmth     = set.HomeWarmth;

            // The three moments (juice charter §4.5): a null slot stays null — silent, no placeholder;
            // the sale chime falls back to _homeWarmth in PlayCue while its slot is empty.
            if (set.LandingHit     != null) _landingHit     = set.LandingHit;
            if (set.SaleChime      != null) _saleChime      = set.SaleChime;
            if (set.DigStrike      != null) _digStrike      = set.DigStrike;
            if (set.CastEntry      != null) _castEntry      = set.CastEntry;
            if (set.ModerateSeaBed  != null) _moderateSeaBed = set.ModerateSeaBed;
            if (set.RoughSeaBed     != null) _roughSeaBed    = set.RoughSeaBed;
            if (set.Foghorn        != null) _foghorn        = set.Foghorn;

            // The music bus plays the set's songs in turn; the public set has none, so it stays silent.
            _songCycle = MusicCycle.For(set);
            if (set.MusicMix != null) _musicMix = set.MusicMix;

            // How the oars are heard (levels, variation, earshot, where the sounds are cut).
            if (set.OarStrokes != null) _oarTuning = set.OarStrokes;

            // Talk as the bubble fills: the soft tick and how it is heard.
            if (set.TalkTick   != null) _talkTick   = set.TalkTick;
            if (set.TalkTicks  != null) _talkTuning = set.TalkTicks;

            // Footsteps, rain and the hearth: their recordings and how they are heard (null slots are silent).
            if (set.Footsteps    != null) _footTuning   = set.Footsteps;
            if (set.Rain         != null) _rainTuning   = set.Rain;
            if (set.Thunder      != null) _thunderTuning = set.Thunder;
            if (set.Hearth       != null) _hearthTuning = set.Hearth;
            if (set.RainOnGround != null) _rainOnGround = set.RainOnGround;
            if (set.RainOnWater  != null) _rainOnWater  = set.RainOnWater;
            if (set.TavernHearth != null) _tavernHearth   = set.TavernHearth;

            // The outdoor places and the songbirds: their recordings and where and when they are heard.
            if (set.Outdoor      != null) _outdoorTuning = set.Outdoor;
            if (set.ShoreSand    != null) _shoreSand    = set.ShoreSand;
            if (set.ShoreRocks   != null) _shoreRocks   = set.ShoreRocks;
            if (set.SurfFar      != null) _surfFar      = set.SurfFar;
            if (set.DockLapping  != null) _dockLapping  = set.DockLapping;
            if (set.Creek        != null) _creek        = set.Creek;
            if (set.Hens         != null) _hens         = set.Hens;
            if (set.MeadowWind   != null) _meadowWind   = set.MeadowWind;

            // The one-shot cues: doors, the tavern, the store, home, the notebook and the camera.
            if (set.OneShots     != null) _oneShotTuning = set.OneShots;
        }

        private void OnEnable()  => Subscribe();
        private void OnDisable()
        {
            Unsubscribe();
            foreach (var voice in _motors) voice.Stop();
        }
        private void OnDestroy()
        {
            Unsubscribe();
            if (ReferenceEquals(GameServices.AudioMix, this)) GameServices.AudioMix = null;
            foreach (var player in _venueMusic)
                if (ReferenceEquals(MusicClocks.Current, player.Clock)) MusicClocks.Current = null;
            if (_instance == this) _instance = null;
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            EventBus.Subscribe<FishCaught>(OnFishCaught);
            EventBus.Subscribe<CatchShownInHand>(OnCatchShown);
            EventBus.Subscribe<CatchSold>(OnCatchSold);
            EventBus.Subscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Subscribe<ActiveBoatChanged>(OnActiveBoatChanged);
            EventBus.Subscribe<JuiceMomentCue>(OnMoment);
            EventBus.Subscribe<OarBladeWater>(OnOarBladeWater);
            EventBus.Subscribe<SleepFlowChanged>(OnSleepFlowChanged);
            EventBus.Subscribe<SleepReachedMorning>(OnSleepReachedMorning);
            EventBus.Subscribe<DialogueOpened>(OnDialogueOpened);
            EventBus.Subscribe<DialogueClosed>(OnDialogueClosed);
            EventBus.Subscribe<QuestStepCompleted>(OnQuestStepCompleted);
            EventBus.Subscribe<DialogueTypewriterTick>(OnTypewriterTick);
            EventBus.Subscribe<FootPlanted>(OnFootPlanted);
            EventBus.Subscribe<DoorLeafSwung>(OnDoorLeafSwung);
            EventBus.Subscribe<InteractPerformed>(OnInteractPerformed);
            EventBus.Subscribe<FigureClipContact>(OnFigureClipContact);
            EventBus.Subscribe<FoodCookStarted>(OnFoodCookStarted);
            EventBus.Subscribe<CabinLightSwitchThrown>(OnLightSwitch);
            EventBus.Subscribe<WardrobeRequested>(OnWardrobeRequested);
            EventBus.Subscribe<NotebookShown>(OnNotebookShown);
            EventBus.Subscribe<NotebookPageTurned>(OnNotebookPageTurned);
            EventBus.Subscribe<PhotoTaken>(OnPhotoTaken);
            EventBus.Subscribe<PhotoShutterClicked>(OnPhotoShutterClicked);
            EventBus.Subscribe<LightningSeen>(OnLightningSeen);
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            EventBus.Unsubscribe<FishCaught>(OnFishCaught);
            EventBus.Unsubscribe<CatchShownInHand>(OnCatchShown);
            EventBus.Unsubscribe<CatchSold>(OnCatchSold);
            EventBus.Unsubscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Unsubscribe<ActiveBoatChanged>(OnActiveBoatChanged);
            EventBus.Unsubscribe<JuiceMomentCue>(OnMoment);
            EventBus.Unsubscribe<OarBladeWater>(OnOarBladeWater);
            EventBus.Unsubscribe<SleepFlowChanged>(OnSleepFlowChanged);
            EventBus.Unsubscribe<SleepReachedMorning>(OnSleepReachedMorning);
            EventBus.Unsubscribe<DialogueOpened>(OnDialogueOpened);
            EventBus.Unsubscribe<DialogueClosed>(OnDialogueClosed);
            EventBus.Unsubscribe<QuestStepCompleted>(OnQuestStepCompleted);
            EventBus.Unsubscribe<DialogueTypewriterTick>(OnTypewriterTick);
            EventBus.Unsubscribe<FootPlanted>(OnFootPlanted);
            EventBus.Unsubscribe<DoorLeafSwung>(OnDoorLeafSwung);
            EventBus.Unsubscribe<InteractPerformed>(OnInteractPerformed);
            EventBus.Unsubscribe<FigureClipContact>(OnFigureClipContact);
            EventBus.Unsubscribe<FoodCookStarted>(OnFoodCookStarted);
            EventBus.Unsubscribe<CabinLightSwitchThrown>(OnLightSwitch);
            EventBus.Unsubscribe<WardrobeRequested>(OnWardrobeRequested);
            EventBus.Unsubscribe<NotebookShown>(OnNotebookShown);
            EventBus.Unsubscribe<NotebookPageTurned>(OnNotebookPageTurned);
            EventBus.Unsubscribe<PhotoTaken>(OnPhotoTaken);
            EventBus.Unsubscribe<PhotoShutterClicked>(OnPhotoShutterClicked);
            EventBus.Unsubscribe<LightningSeen>(OnLightningSeen);
            _subscribed = false;
        }

        // ---- per-frame (allocation-free) ----------------------------------------------------

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // The cue duck recovers smoothly (event-set, frame-decayed).
            if (_duck > 0f)
                _duck = Mathf.MoveTowards(_duck, 0f, AudioDirectorLogic.DuckRecoveryPerSec * dt);

            // The music bus: one song through, the set's gap, then the next.
            TickMusic(dt);

            // All the music eases back a little while a conversation is open on screen (an overheard line opens none).
            _musicTalkDip01 = MusicMixLogic.StepTalk(_musicTalkDip01, _conversationsUp > 0, WallFrame.DeltaSeconds, _musicMix);

            // A venue's own music (the tavern's waltz): on while the venue wants it, muffled through its walls.
            TickVenueMusic();

            // Under a roof (a building has reported the player inside it) the outdoor beds duck.
            bool underRoof = PlayerStorey.Indoors;
            _indoors01 = VenueMusicLogic.StepInside(_indoors01, underRoof, WallFrame.DeltaSeconds,
                                                    _indoorsAmbienceBlendSeconds);
            // The sea beds: under a roof on their own, slower, muffled step; and toward how near the sea is.
            SeaNearnessTuning sea = _outdoorTuning != null ? _outdoorTuning.Sea : null;
            if (sea != null)
            {
                _seaRoof01 = VenueMusicLogic.StepInside(_seaRoof01, underRoof, WallFrame.DeltaSeconds, sea.RoofSeconds);
                _seaNear01 = Mathf.MoveTowards(_seaNear01, _seaNearTarget, WallFrame.DeltaSeconds / sea.FollowSeconds);
            }

            // The region's outdoor theme (St Peters village): the hour's mix, giving way to the venue above.
            TickRegionThemes();

            // Fade the engine bed toward the active layer (smooth swap, no pop). A rowed hull has no bed:
            // its oars are heard on the stroke (OnOarBladeWater).
            BoatAudioLayer layer = AudioDirectorLogic.BoatLayerFor(_mode, _boatId);
            float rate = AudioDirectorLogic.BoatLayerCrossfadePerSec * dt;
            _engineLevel = Mathf.MoveTowards(_engineLevel, layer == BoatAudioLayer.Engine ? 1f : 0f, rate);

            // Poll the sea's wind AND the boat's speed at a low cadence (the HUD's 4 Hz) — not per frame.
            _envTimer -= dt;
            if (_envTimer <= 0f)
            {
                _envTimer = _envSampleHz > 0f ? 1f / _envSampleHz : 0.25f;
                SampleEnvironment();
                SampleBoat();
                SampleRainWater();
                // The gulls are heard where they are: the birds near the view, at the same 4 Hz.
                if (_gullPlayer != null) _gullPlayer.Listen(GameServices.BirdPresence);
                // The shore, the wharf, the brook and the hens nearest the listener, at the same 4 Hz.
                SampleOutdoorPlaces();
            }

            ApplyMix();
            if (_gullPlayer != null) _gullPlayer.Tick(dt);
            if (_talkPlayer != null) _talkPlayer.Tick(OneShotNow());
            TickRainAndHearth();
            TickOutdoor();
            TickPlaceEntries();
        }

        // ---- the outdoor places and the songbirds ----------------------------------------------

        /// <summary>
        /// What the world around a point is, answered from Core: the sea stands over the ground (the tide, read
        /// once per sample), a deck stands there, the ground is a rocky zone, fresh still water falls there. Made
        /// once; <see cref="Begin"/> refreshes it at each 4 Hz sample. No allocation.
        /// </summary>
        private sealed class DirectorShoreGround : IShoreGround, IMeadowGround
        {
            private string[] _meadowZones;

            /// <summary>The meadow zones to answer <see cref="Meadow"/> from (needs no terrain or tide).</summary>
            public void UseMeadow(MeadowWindTuning m) => _meadowZones = m != null ? m.Zones : null;

            public bool Meadow(Vector2 p)
            {
                if (_meadowZones == null || !GroundZoneSources.TryGetZoneNow(p, out string zone) || zone == null) return false;
                for (int i = 0; i < _meadowZones.Length; i++)
                    if (string.Equals(_meadowZones[i], zone, System.StringComparison.Ordinal)) return true;
                return false;
            }

            private ITidalTerrain _terrain;
            private IStillWater _still;
            private float _tide;
            private string[] _rockZones;
            private OutdoorAudioTuning _t;

            public bool Begin(OutdoorAudioTuning t)
            {
                _t = t;
                _terrain = GameServices.TidalTerrain;
                var env = GameServices.Environment;
                _still = GameServices.StillWater;
                _rockZones = t.RockZones;
                if (_terrain == null || env == null) return false;
                _tide = env.WaterLevelAt(GameClockSeconds());
                return true;
            }

            public bool Wet(Vector2 p) => _terrain.ElevationAt(p) < _tide;

            public bool Decked(Vector2 p) => StandableSurfaces.TryGetDeckElevationNow(p, out _);

            public bool Rocky(Vector2 p)
            {
                if (_rockZones == null || !GroundZoneSources.TryGetZoneNow(p, out string zone) || zone == null) return false;
                for (int i = 0; i < _rockZones.Length; i++)
                    if (string.Equals(_rockZones[i], zone, System.StringComparison.Ordinal)) return true;
                return false;
            }

            public bool Running(Vector2 p)
            {
                if (_still == null) return false;
                float level = _still.StillLevelAt(p);
                if (level == StillWaterLevels.None) return false;
                float step = _t.CreekSlopeStepMetres;
                return OutdoorAudioLogic.Running(level, _terrain.ElevationAt(p), _tide,
                    _still.StillLevelAt(p + new Vector2(step, 0f)), _still.StillLevelAt(p - new Vector2(step, 0f)),
                    _still.StillLevelAt(p + new Vector2(0f, step)), _still.StillLevelAt(p - new Vector2(0f, step)),
                    step, _t.CreekMinDepthMetres, _t.CreekMinSlope);
            }
        }

        /// <summary>At the 4 Hz sample: survey the shore, the wharf and the brook around the listener and find the
        /// nearest hens out, then set each place loop's wanted level. Aboard, the boat's own beds lead: no shore.</summary>
        private void SampleOutdoorPlaces()
        {
            if (_placeLoops == null) return;
            OutdoorAudioTuning t = _outdoorTuning;
            float[] targets = _placeLoops.Targets;
            bool aboard = AudioDirectorLogic.IsOnBoat(_mode);
            Vector2 at = ListenerPosition(Vector2.zero);
            ShoreReading r = ShoreReading.None;
            bool answered = false;
            if (!aboard && _shoreGround.Begin(t))
            {
                r = OutdoorAudioLogic.Survey(_shoreGround, at, t.RingMetres, t.Rays, t.CreekRingMetres, t.CreekRays);
                answered = true;
            }
            if (aboard) r.Water = 0f;
            // The wind in the grass: the meadow around the listener, the wind, under the tell; nothing aboard.
            if (_meadowSource != null)
            {
                float meadow = 0f;
                if (!aboard) { _shoreGround.UseMeadow(t.Meadow); meadow = OutdoorAudioLogic.MeadowShare(_shoreGround, at, t.Meadow); }
                _meadowTarget = OutdoorAudioLogic.MeadowTarget(t.Meadow, meadow, _windMs, _tell01, aboard);
            }
            // How near the sea is: aboard, full; with no terrain or tide to ask, today's level (never silence at sea).
            // The distance is the open water's: the nearer of the first wet ring and the waterline between rings.
            _seaNearTarget = OutdoorAudioLogic.SeaNearnessTarget(aboard, answered, Mathf.Min(r.Water, r.Shore), _seaState01, t.Sea);
            _placeLoops.Reading = r;
            float hens = float.PositiveInfinity, share = 0f;
            if (!aboard) HenYards.TryNearestWithHensOut(at, out hens, out share);
            for (int k = 0; k < targets.Length; k++)
            {
                var kind = (PlaceLoop)k;
                if (aboard) { targets[k] = 0f; continue; }
                targets[k] = OutdoorAudioLogic.PlaceTarget(t.For(kind), OutdoorAudioLogic.DistanceFor(kind, in r, hens),
                    _seaState01, _tell01, t, kind == PlaceLoop.Hens ? share : 1f);
            }
        }

        /// <summary>Every frame: the place loops ease toward their levels on the outdoor bus (under a roof they
        /// take the indoor gain, as the sea beds do); the songbirds follow the day, the weather and the place, in
        /// their seeded phrases.</summary>
        private void TickOutdoor()
        {
            if (_placeLoops == null && _songbirdPlayer == null) return;
            float wall = WallFrame.DeltaSeconds;
            float ambDucked = AudioDirectorLogic.DuckedGain(_ambienceVolume * _masterVolume, _duck);
            // Under a roof the place loops and the birds come through the walls as the sea beds do: the same
            // gain and the same muffle (the filters are set in ApplyMix with the beds').
            float outdoorBus = ambDucked * OutdoorAudioLogic.SeaRoofGain(_seaRoof01, _outdoorTuning.Sea);
            if (_placeLoops != null) _placeLoops.Tick(_outdoorTuning, wall, outdoorBus);
            if (_meadowSource != null)
            {
                MeadowWindTuning m = _outdoorTuning.Meadow;
                float rate = m != null ? Mathf.Max(0.01f, m.Gain) / Mathf.Max(0.01f, m.FollowSeconds) : 1f;
                _meadow01 = Mathf.MoveTowards(_meadow01, _meadowTarget, rate * wall);
                _meadowSource.volume = outdoorBus * _meadow01;
                if (_meadow01 > 0f && !_meadowSource.isPlaying) _meadowSource.Play();
                else if (_meadow01 <= 0f && _meadowSource.isPlaying) _meadowSource.Stop();
            }
            if (_songbirdPlayer == null) return;

            SongbirdTuning s = _outdoorTuning.Songbirds;
            var clock = GameServices.Clock;
            double seconds = clock != null ? clock.FlowSeconds : 0d;
            float conditions = 0f;
            if (clock != null)
            {
                DaylightHours hours = DaylightHours.Shared;
                float sunrise = hours != null ? hours.SunriseHour : DaylightHours.DefaultSunriseHour;
                float sunset = hours != null ? hours.SunsetHour : DaylightHours.DefaultSunsetHour;
                float water = _placeLoops != null ? _placeLoops.Reading.Water : float.PositiveInfinity;
                IBirdPresence birds = GameServices.BirdPresence;
                conditions = OutdoorAudioLogic.Day01(clock.HourOfDay, sunrise, sunset, s)
                           * OutdoorAudioLogic.Fair01(VisibleRain.Intensity01, _windMs, s)
                           * OutdoorAudioLogic.Land01(AudioDirectorLogic.IsOnBoat(_mode), water, s)
                           * OutdoorAudioLogic.UnderGulls(birds != null ? birds.NearCount : 0, s)
                           * AudioDirectorLogic.CalmBedGain(_tell01);
            }
            var env = GameServices.Environment;
            bool inPhrase = OutdoorAudioLogic.PhraseAt(seconds, env != null ? env.WorldSeed : 0, s, _songbirdPlayer.Lengths,
                                                      out long slot, out int take, out double start);
            _songbirdPlayer.Tick(s, conditions, inPhrase, slot, take, (float)(seconds - start), wall, outdoorBus);
        }

        /// <summary>The two place-loop voices and the songbirds' voice. Made stopped: a place starts its voice when it
        /// is first heard.</summary>
        private void BuildOutdoor()
        {
            if (_outdoorTuning == null) _outdoorTuning = new OutdoorAudioTuning();
            var voices = new AudioSource[PlaceLoopMixer.Slots];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = MakeSource(PlaceLoopPlayer.VoiceName(i), null, loop: true, play: false);
            var clips = new AudioClip[OutdoorAudioLogic.PlaceCount];
            clips[(int)PlaceLoop.SandWash] = _shoreSand;
            clips[(int)PlaceLoop.RockWash] = _shoreRocks;
            clips[(int)PlaceLoop.FarSurf] = _surfFar;
            clips[(int)PlaceLoop.DockLapping] = _dockLapping;
            clips[(int)PlaceLoop.Creek] = _creek;
            clips[(int)PlaceLoop.Hens] = _hens;
            _placeLoops = new PlaceLoopPlayer(voices, clips);
            _placeVoices = voices;
            _songbirdSource = MakeSource("Songbirds", null, loop: false, play: false);
            _songbirdPlayer = new SongbirdPlayer(_songbirdSource, _outdoorTuning.Songbirds.Phrases);
            // The wind in the grass: one looped voice, made stopped, started when the grass is first heard.
            if (_meadowWind != null) _meadowSource = MakeSource("MeadowWind", _meadowWind, loop: true, play: false);
        }

        /// <summary>The walls' muffle on the three sea beds, the place loops and the birds (off outdoors). After
        /// all of them are made.</summary>
        private void BuildSeaWalls()
        {
            int places = _placeVoices != null ? _placeVoices.Length : 0;
            var beds = new AudioSource[5 + places];
            beds[0] = _bed; beds[1] = _moderateSea; beds[2] = _roughSea; beds[3] = _songbirdSource;
            for (int i = 0; i < places; i++) beds[4 + i] = _placeVoices[i];
            beds[4 + places] = _meadowSource;   // null without the slot: skipped below
            _seaWalls = new AudioLowPassFilter[beds.Length];
            for (int i = 0; i < beds.Length; i++)
            {
                if (beds[i] == null) continue;
                _seaWalls[i] = beds[i].gameObject.AddComponent<AudioLowPassFilter>();
                _seaWalls[i].enabled = false;
            }
        }

        // ---- rain and the hearth --------------------------------------------------------------

        /// <summary>The rain beds follow the rain drawn on screen; the hearth burns while its venue's evening is on.</summary>
        private void TickRainAndHearth()
        {
            float wall = WallFrame.DeltaSeconds;
            float ambDucked = AudioDirectorLogic.DuckedGain(_ambienceVolume * _masterVolume, _duck);
            if (_rain != null)
            {
                // The rain keeps its own, slower and eased roof (the other beds keep the quick indoor blend).
                float roof = _rain.StepRoof(PlayerStorey.Indoors, wall);
                _rain.Tick(VisibleRain.Intensity01, wall, RainAudioLogic.Bus(ambDucked, roof, _tell01, _rainTuning), roof);
                if (SleepFlow.InProgress) _thunder?.Drop();   // what was on its way when he lay down is long gone by morning
                IGameClock clock = GameServices.Clock;
                _thunder?.Tick(wall, clock != null && clock.IsPaused, ambDucked, roof, _tell01);
            }
            if (_hearth != null)
            {
                IMusicVenue venue = MusicVenues.Find(_hearthTuning.VenueId);
                _hearth.Tick(venue, ListenerPosition(venue != null ? venue.Position : Vector2.zero), wall, ambDucked,
                             _conversationsUp > 0);
            }
        }

        private void OnLightningSeen(LightningSeen e) => _thunder?.Hear(in e);

        /// <summary>The thunder's player (captures and tests).</summary>
        public ThunderPlayer Thunder => _thunder;

        /// <summary>How much water lies around the listener (at the 4 Hz sample): all of it at sea; ashore, the share
        /// of a small ring of points the water stands over.</summary>
        private void SampleRainWater()
        {
            if (_rain == null) return;
            if (VisibleRain.Intensity01 <= 0f && _rain.Level <= 0f) return;   // a dry day reads no ground
            bool aboard = AudioDirectorLogic.IsOnBoat(_mode);
            int wet = 0, points = 0;
            var terrain = GameServices.TidalTerrain;
            var env = GameServices.Environment;
            if (!aboard && terrain != null && env != null)
            {
                Vector2 at = ListenerPosition(Vector2.zero);
                float water = env.WaterLevelAt(GameClockSeconds());
                int ring = Mathf.Max(1, _rainTuning.ShoreSamples);
                for (int k = 0; k <= ring; k++)
                {
                    Vector2 p = k == ring ? at : RainAudioLogic.RingPoint(at, _rainTuning.ShoreRingMetres, k, ring);
                    if (terrain.ElevationAt(p) < water) wet++;
                    points++;
                }
            }
            _rain.SampledWaterShare = RainAudioLogic.WaterShare(aboard, _rainTuning.AtSeaWaterShare, wet, points);
        }

        // A foot came down on the frame the drawn walk plants it: the step, on the ground under it.
        private void OnFootPlanted(FootPlanted e)
        {
            if (_footsteps == null) return;
            _footsteps.Hear(in e, Time.unscaledTimeAsDouble, ListenerPosition(e.Position), Camera.main);
        }

        private void SampleEnvironment()
        {
            var env = GameServices.Environment;
            if (env == null)
            {
                _tell01 = 0f;
                _tellActive = false;
                _seaState01 = 0f;
                _hasFogClockSample = false;
                _weatherBand = -1;
                return;
            }

            var sample = LocalWeather.Shade(env.Sample());   // the ear hears an authored local storm
            float wind = sample.WindVector.magnitude;
            _tellActive = AudioDirectorLogic.TellActive(wind, _tellActive);
            _tell01 = _tellActive ? AudioDirectorLogic.WindTell01(wind) : 0f;
            _seaState01 = sample.SeaState01;
            _windMs = wind;
            HearTheWeather();

            var clock = GameServices.Clock;
            if (clock != null)
            {
                double now = clock.TotalSeconds;
                if (_hasFogClockSample &&
                    AudioDirectorLogic.FoghornDue(sample.Visibility, _lastFogGameSeconds, now))
                    _fogHorn?.PlayOneShot(_foghorn);
                _lastFogGameSeconds = now;
                _hasFogClockSample = true;
            }
            else _hasFogClockSample = false;

            // The hardest wind while ON THE BOAT (deck or helm — Build 5) — it's how worrying
            // the sea got this trip, which decides whether coming ashore earns the home-exhale.
            if (AudioDirectorLogic.IsOnBoat(_mode) && wind > _peakWindThisTrip)
                _peakWindThisTrip = wind;
        }

        // The engine bed is speed-reactive: read the active boat's course-over-ground speed through the
        // Core seam (ADR 0007), so the outboard idles when moored/slow and revs underway. Null/ashore = idle.
        private void SampleBoat()
        {
            var boat = GameServices.ActiveBoat;
            float sog = (boat != null && boat.HasActiveBoat) ? boat.Sample().SpeedOverGround : 0f;
            _engineThrottle01 = AudioDirectorLogic.EngineThrottle01(sog);
        }

        // Whatever song the cycle hands back starts now; the bus's volume and duck stay ApplyMix's.
        private void TickMusic(float dt)
        {
            if (_music == null || _songCycle == null) return;
            var song = _songCycle.Tick(_music.isPlaying, dt);
            if (song == null) return;
            _music.clip = song;
            _music.Play();
        }

        sealed class Motor
        {
            public AudioSource Loop, Cue;
            public IRoadEngine Engine;
            public bool Moving, Heard, Ending;

            public void Stop()
            {
                if (Loop != null) Loop.Stop();
                if (Cue != null) Cue.Stop();
                Engine = null;
                Moving = Ending = false;
            }

            public void Play(AudioClip clip)
            {
                Cue.clip = clip;
                if (clip != null) Cue.Play();
            }
        }

        AudioClipSetDef.RoadSounds _motoring;
        readonly System.Collections.Generic.List<Motor> _motors = new();

        Motor VoiceFor(IRoadEngine engine)
        {
            Motor free = null;
            foreach (var voice in _motors)
            {
                if (voice.Engine == engine)
                {
                    if (!voice.Ending || !engine.Running) return voice;
                    voice.Stop();
                    free = voice;
                    break;
                }
                if (voice.Engine == null) free = voice;
            }
            if (!engine.Running) return null;
            if (free == null)
            {
                free = new Motor {
                    Loop = MakeSource("Road motor", null, true, false),
                    Cue = MakeSource("Road cue", null, false, false)
                };
                _motors.Add(free);
            }
            free.Engine = engine;
            free.Loop.clip = engine.Sound switch
            {
                RoadMotor.Van => _motoring.VanIdle,
                RoadMotor.Petrol => _motoring.Road,
                _ => _motoring.Idle
            };
            if (engine.Sound == RoadMotor.Truck) free.Loop.Play();
            if (engine.Sound == RoadMotor.Van) free.Play(_motoring.VanStart);
            return free;
        }

        void MixMotors(float bus)
        {
            if (_motoring == null) return;
            foreach (var voice in _motors) voice.Heard = false;
            var engines = RoadEngines.All;
            for (int i = 0; i < engines.Count; i++)
            {
                var engine = engines[i];
                var voice = VoiceFor(engine);
                if (voice == null) continue;
                voice.Heard = true;
                float distance = Vector2.Distance(engine.Position, ListenerPosition(engine.Position));
                float level = AudioDirectorLogic.EngineGain(bus * _engineLayerGain, 0f)
                    * OutdoorAudioLogic.Reach(distance, _motoring.FullMetres, _motoring.EarshotMetres);
                bool van = engine.Sound == RoadMotor.Van;
                bool petrol = engine.Sound == RoadMotor.Petrol;
                float cut = _motoring.CutGain;
                voice.Cue.volume = level * (van || petrol || !engine.Running ? cut : 1f);
                voice.Loop.volume = level * (van || petrol ? cut : 1f);
                if (!engine.Running)
                {
                    if (petrol) { voice.Stop(); continue; }
                    if (!voice.Ending)
                    {
                        voice.Ending = true;
                        voice.Play(van ? _motoring.VanStop : _motoring.TruckStop);
                    }
                    if (!voice.Cue.isPlaying) { voice.Stop(); continue; }
                    float fade = Mathf.Clamp01(voice.Cue.time / _motoring.BlendSeconds);
                    voice.Loop.volume *= 1 - fade;
                    if (fade >= 1 && voice.Loop.isPlaying) voice.Loop.Stop();
                    continue;
                }
                bool moving = engine.Moving;
                if (petrol && (!moving || !engine.Paved))
                {
                    voice.Loop.Stop();
                    voice.Cue.Stop();
                    voice.Moving = moving;
                    continue;
                }
                if (!van && moving && !voice.Moving)
                    voice.Play(petrol ? _motoring.PetrolStart : _motoring.PullAway);
                if (!moving && voice.Moving && !van) voice.Cue.Stop();
                if (van || petrol)
                {
                    float fade = voice.Cue.isPlaying
                        ? Mathf.Clamp01(1 - (voice.Cue.clip.length - voice.Cue.time) / _motoring.BlendSeconds)
                        : 1;
                    voice.Loop.volume *= fade;
                    if (fade > 0 && !voice.Loop.isPlaying) voice.Loop.Play();
                }
                voice.Moving = moving;
            }
            foreach (var voice in _motors)
                if (voice.Engine != null && !voice.Heard) voice.Stop();
        }

        private const float OpenAirHz = 22000f;   // the low-pass wide open

        private void ApplyMix()
        {
            float amb = _ambienceVolume * _masterVolume;
            float ambDucked = AudioDirectorLogic.DuckedGain(amb, _duck);
            MixMotors(ambDucked);
            float bedGain = AudioDirectorLogic.CalmBedGain(_tell01);
            // The outdoor beds (sea and gulls) duck under a roof; the tell, the horn, the oars and the engine do not.
            float outdoorBeds = ambDucked * AudioDirectorLogic.UnderRoofGain(_indoors01, _indoorsAmbienceGain);

            // The three sea beds follow how near the sea is, and come through walls muffled (their own roof);
            // the calm bed gives way a little to a shore loop at the water's edge, which carries the beach.
            float seaBeds = ambDucked;
            float bedUnderShore = 1f;
            SeaNearnessTuning sea = _outdoorTuning != null ? _outdoorTuning.Sea : null;
            if (sea != null)
            {
                float fog01 = LocalWeather.Fog.Close01;
                float fogGain = Mathf.Lerp(1f, sea.FogGain, fog01);
                outdoorBeds *= fogGain;
                seaBeds *= Mathf.Clamp01(sea.Gain) * _seaNear01 * OutdoorAudioLogic.SeaRoofGain(_seaRoof01, sea) * fogGain;
                if (_placeLoops != null)
                    bedUnderShore = OutdoorAudioLogic.BedUnderShore(OutdoorAudioLogic.ShoreShare(_placeLoops.Mixer, _outdoorTuning), sea);
                float cutoff = Mathf.Min(_seaRoof01 > 0f ? OutdoorAudioLogic.SeaRoofCutoff(_seaRoof01, sea) : OpenAirHz,
                                         OpenAirHz * Mathf.Pow(sea.FogCutoffHz / OpenAirHz, fog01));
                for (int i = 0; i < _seaWalls.Length; i++)
                {
                    AudioLowPassFilter lp = _seaWalls[i];
                    if (lp == null) continue;
                    bool on = _seaRoof01 > 0f || fog01 > 0f;
                    if (lp.enabled != on) lp.enabled = on;
                    if (on) lp.cutoffFrequency = cutoff;
                }
            }
            else seaBeds = outdoorBeds;
            if (_bed  != null) _bed.volume  = seaBeds * bedGain * bedUnderShore;
            // The gulls ride the ducked bus, but not the calm bed's thinning: in wind their own numbers fall.
            // They are already placed (each call panned to its bird near the view), so they keep their own reach.
            if (_gullPlayer != null) _gullPlayer.BusGain = outdoorBeds;
            if (_moderateSea != null) _moderateSea.volume = seaBeds * AudioDirectorLogic.ModerateSeaGain(_seaState01);
            if (_roughSea != null) _roughSea.volume = seaBeds * AudioDirectorLogic.RoughSeaGain(_seaState01);
            if (_fogHorn != null) _fogHorn.volume = amb * AudioDirectorLogic.FoghornAmbienceGain;

            // The oars and the engine ride the ambience bus and are NOT ducked (you're on the water); the
            // engine fades by level and swells + lifts pitch with speed over ground.
            if (_oarPlayer != null) _oarPlayer.BusGain = amb;
            if (_engine != null)
            {
                _engine.volume = AudioDirectorLogic.EngineGain(amb * _engineLayerGain, _engineThrottle01) * _engineLevel;
                _engine.pitch  = AudioDirectorLogic.EnginePitch(_engineThrottle01);
            }

            if (_tell  != null) _tell.volume  = amb * _tell01;                       // the warning itself rises
            if (_cue   != null) _cue.volume   = _sfxVolume * _masterVolume;          // one-shots at sfx volume
            // Talk ticks ride the sfx fader and give way under a cue, as the beds do.
            if (_talkPlayer != null) _talkPlayer.BusGain = AudioDirectorLogic.DuckedGain(_sfxVolume * _masterVolume, _duck);
            // Footsteps too: sfx fader, giving way under a cue.
            if (_footsteps != null) _footsteps.BusGain = AudioDirectorLogic.DuckedGain(_sfxVolume * _masterVolume, _duck);
            // The one-shot cues ride the sfx fader, not ducked: the till and the coins follow the sale chime and keep
            // their own level under it (their gains and delays are set for that).
            if (_oneShots != null) _oneShots.BusGain = _sfxVolume * _masterVolume;
            if (_stinger != null) _stinger.volume = _musicVolume * _masterVolume;   // the score's stingers ride the music fader
            // The song bus is live, ducks under cues, and yields to a venue's own music while that is heard.
            if (_music != null)
                _music.volume = AudioDirectorLogic.DuckedGain(_musicVolume * _masterVolume, _duck) * SongBusYieldGain()
                                * MusicMixLogic.SongGain(_musicMix, _indoors01) * MusicMixLogic.TalkGain(_musicTalkDip01, _musicMix);
        }

        // ---- venue music (the tavern's waltz) -----------------------------------------------

        /// <summary>One player per <see cref="VenueMusicDef"/> under Resources/VenueMusic: a streamed looping
        /// source with a low-pass filter for the walls. The first one's clock is published for presentation.</summary>
        private void BuildVenueMusic()
        {
            var defs = Resources.LoadAll<VenueMusicDef>(VenueMusicFolder);
            System.Array.Sort(defs, (a, b) => string.CompareOrdinal(a.Id, b.Id));   // a stable order
            _venueMusic = new VenueMusicPlayer[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var src = MakeSource("VenueMusic " + defs[i].Id, null, loop: true, play: false);
                var filter = src.gameObject.AddComponent<AudioLowPassFilter>();
                _venueMusic[i] = new VenueMusicPlayer(defs[i], src, filter);
            }
            if (_venueMusic.Length > 0) MusicClocks.Current = _venueMusic[0].Clock;
        }

        /// <summary>The Resources folder every <see cref="VenueMusicDef"/> lives in.</summary>
        public const string VenueMusicFolder = "VenueMusic";

        private void TickVenueMusic()
        {
            _songBusYield = 0f;
            if (_venueMusic.Length == 0) return;
            // A venue's band sits at its own share of the bus, and eases back under a conversation with the songs.
            float bus = AudioDirectorLogic.DuckedGain(_musicVolume * _masterVolume, _duck)
                        * MusicMixLogic.VenueGain(_musicMix) * MusicMixLogic.TalkGain(_musicTalkDip01, _musicMix);
            float wall = WallFrame.DeltaSeconds;
            float capture = Time.captureDeltaTime;
            var clock = GameServices.Clock;
            float hour = clock != null ? clock.HourOfDay : float.NaN;   // a venue with hours plays only inside them
            for (int i = 0; i < _venueMusic.Length; i++)
            {
                var player = _venueMusic[i];
                IMusicVenue venue = MusicVenues.Find(player.Def.VenueId);
                Vector2 listener = ListenerPosition(venue != null ? venue.Position : Vector2.zero);
                player.Tick(venue, listener, wall, capture, bus, hour, _conversationsUp > 0);
                float yieldBy = player.Presence * player.Def.SongBusYield;
                if (yieldBy > _songBusYield) _songBusYield = yieldBy;
                // The published clock follows the venue that is playing, when there are several.
                if (player.Started && !ReferenceEquals(MusicClocks.Current, player.Clock)
                    && (MusicClocks.Current == null || !MusicClocks.Current.Playing))
                    MusicClocks.Current = player.Clock;
            }
        }

        private float SongBusYieldGain() => 1f - Mathf.Clamp01(_songBusYield);

        // ---- region themes (St Peters village) ----------------------------------------------

        /// <summary>The Resources folder every <see cref="RegionThemeDef"/> lives in.</summary>
        public const string RegionMusicFolder = "RegionMusic";

        /// <summary>Two streamed looping voices per <see cref="RegionThemeDef"/> under Resources/RegionMusic:
        /// one carries the hour's mix, the other takes the next mix at a bar line.</summary>
        private void BuildRegionThemes()
        {
            var defs = Resources.LoadAll<RegionThemeDef>(RegionMusicFolder);
            System.Array.Sort(defs, (a, b) => string.CompareOrdinal(a.Id, b.Id));   // a stable order
            _regionThemes = new RegionThemePlayer[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var a = MakeSource("RegionTheme " + defs[i].Id + " A", null, loop: true, play: false);
                var b = MakeSource("RegionTheme " + defs[i].Id + " B", null, loop: true, play: false);
                _regionThemes[i] = new RegionThemePlayer(defs[i], new AudioSourceThemeVoice(a), new AudioSourceThemeVoice(b));
            }
        }

        /// <summary>The Resources folder every <see cref="ScoreThemeDef"/> and the <see cref="StingerSetDef"/> live in.</summary>
        public const string ScoreMusicFolder = "ScoreMusic";

        /// <summary>The rest of the score from Resources/ScoreMusic: the title loop and each place tune on two
        /// voices (one carries the mix, the other takes the next at a bar line), the sea on one voice per mix,
        /// and one voice for the stingers.</summary>
        private void BuildScore()
        {
            var defs = Resources.LoadAll<ScoreThemeDef>(ScoreMusicFolder);
            System.Array.Sort(defs, (a, b) => string.CompareOrdinal(a.Id, b.Id));   // a stable order (first place wins)
            int places = 0;
            foreach (var d in defs) if (d.Role == ScoreRole.Place) places++;
            _places = new RegionThemePlayer[places];
            _placeDefs = new ScoreThemeDef[places];
            int p = 0;
            foreach (var d in defs)
            {
                switch (d.Role)
                {
                    case ScoreRole.Title when _title == null:
                        _title = new RegionThemePlayer(d, Voice(d.Id + " A"), Voice(d.Id + " B"));
                        break;
                    case ScoreRole.Place:
                        _placeDefs[p] = d;
                        _places[p++] = new RegionThemePlayer(d, Voice(d.Id + " A"), Voice(d.Id + " B"));
                        break;
                    case ScoreRole.Sea when _sea == null:
                        int n = d.Mixes != null ? d.Mixes.Length : 0;
                        var voices = new IThemeVoice[n];
                        for (int i = 0; i < n; i++) voices[i] = Voice(d.Id + " " + i);
                        _sea = new SeaThemePlayer(d, voices);
                        break;
                }
            }
            var sets = Resources.LoadAll<StingerSetDef>(ScoreMusicFolder);
            System.Array.Sort(sets, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            _stingers = sets.Length > 0 ? sets[0] : null;
            if (_stingers != null) _stinger = MakeSource("Stinger", null, loop: false, play: false);
        }

        private IThemeVoice Voice(string name) => new AudioSourceThemeVoice(MakeSource("Score " + name, null, loop: true, play: false));

        /// <summary>
        /// Every theme, once a frame, ONE tune at a time: the title on the title screen; else the place the
        /// player is in (home, light station, store); else the sea on the water; else the region's outdoor theme
        /// (the village, under a roof at its indoor level, giving way to the tavern's band as before). When the
        /// lead moves between two playing tunes the incoming one starts on its own next bar line and the
        /// outgoing one holds to that bar line, then releases: over the place's short release at a doorway,
        /// over its own fade between the village and the sea.
        /// </summary>
        private void TickRegionThemes()
        {
            if (_regionThemes.Length == 0 && _title == null && _places.Length == 0 && _sea == null) return;
            var clock = GameServices.Clock;
            DaylightHours hours = DaylightHours.Shared;   // the same sunrise and sunset the lighting reads
            bool onBoat = AudioDirectorLogic.IsOnBoat(_mode);
            float fromBoarding = onBoat ? Vector2.Distance(ListenerPosition(_boardedAt), _boardedAt) : 0f;
            if (onBoat && _stingers != null && fromBoarding >= _stingers.HomeMinDistanceMetres) _tripWentOut = true;
            float venueYield = _songBusYield;   // the venues' take-over, before the themes add their own yield
            _regionId = GameServices.CurrentRegionId;
            bool indoors = PlayerStorey.Indoors;
            bool atTitle = ShellFlow.AtTitle;
            float hour = clock != null ? clock.HourOfDay : 0f;
            float sunrise = hours != null ? hours.SunriseHour : DaylightHours.DefaultSunriseHour;
            float sunset = hours != null ? hours.SunsetHour : DaylightHours.DefaultSunsetHour;
            double dsp = AudioSettings.dspTime;
            float dt = WallFrame.DeltaSeconds;
            float bus = AudioDirectorLogic.DuckedGain(_musicVolume * _masterVolume, _duck);
            // The tunes in play (not the title's): the songs' share outdoors or under a roof, eased under talk.
            float songBus = bus * MusicMixLogic.SongGain(_musicMix, _indoors01) * MusicMixLogic.TalkGain(_musicTalkDip01, _musicMix);

            // Who leads.
            int place = -1;
            if (!atTitle && clock != null && _places.Length > 0)
            {
                Vector2 feet = PlayerFeet();
                for (int i = 0; i < _placeDefs.Length && place < 0; i++)
                {
                    var d = _placeDefs[i];
                    if (ScoreThemeLogic.PlaceWanted(_regionId, d.RegionId, d.Areas, d.IndoorsOnly, onBoat, indoors, feet)) place = i;
                }
            }
            bool atSea = !atTitle && clock != null && _sea != null
                         && ScoreThemeLogic.AtSea(onBoat, fromBoarding, _sea.Def.UnderWayMetres, _regionId, _sea.Def.OpenWaterRegionIds);
            int village = -1;
            for (int i = 0; i < _regionThemes.Length && village < 0 && clock != null; i++)
            {
                var d = _regionThemes[i].Def;
                if (RegionThemeLogic.Wanted(_regionId, d.RegionId, onBoat, fromBoarding, d.UnderWayMetres)) village = i;
            }
            MusicLead lead = ScoreThemeLogic.PickLead(atTitle, _title != null, place >= 0, atSea, village >= 0);
            int leadIndex = lead == MusicLead.Place ? place : lead == MusicLead.Village ? village : 0;
            if (lead != _lead || leadIndex != _leadIndex)
            {
                bool onBar = ScoreThemeLogic.OnBar(_lead, lead);
                bool atFull = ScoreThemeLogic.AtFull(_lead, lead);
                _enter = new ThemeHandOver { EnterAtBar = onBar, EnterAtFull = atFull };
                _handOverPending = onBar;
                _holdUntilDsp = 0d;
                _releaseSeconds = atFull ? PlaceRelease(_lead, _leadIndex, lead, leadIndex) : 0f;
                _lead = lead;
                _leadIndex = leadIndex;
            }

            // The incoming tune first, so the ones giving way know its bar line.
            TickTheme(lead, leadIndex, true, dsp, dt, lead == MusicLead.Title ? bus : songBus, hour, sunrise, sunset, indoors, venueYield);
            _enter = default;
            _handOverPending = false;   // a lead that was still sounding (coming back) needs no hold
            if (_title != null && !(lead == MusicLead.Title))
                TickTheme(MusicLead.Title, 0, false, dsp, dt, bus, hour, sunrise, sunset, indoors, venueYield);
            for (int i = 0; i < _places.Length; i++)
                if (!(lead == MusicLead.Place && leadIndex == i))
                    TickTheme(MusicLead.Place, i, false, dsp, dt, songBus, hour, sunrise, sunset, indoors, venueYield);
            if (_sea != null && lead != MusicLead.Sea)
                TickTheme(MusicLead.Sea, 0, false, dsp, dt, songBus, hour, sunrise, sunset, indoors, venueYield);
            for (int i = 0; i < _regionThemes.Length; i++)
                if (!(lead == MusicLead.Village && leadIndex == i))
                    TickTheme(MusicLead.Village, i, false, dsp, dt, songBus, hour, sunrise, sunset, indoors, venueYield);
        }

        /// <summary>One theme's frame. <paramref name="leads"/> is whether it is the one tune wanted now.</summary>
        private void TickTheme(MusicLead which, int index, bool leads, double dsp, float dt, float bus, float hour,
                               float sunrise, float sunset, bool indoors, float venueYield)
        {
            ThemeHandOver handOver = leads
                ? _enter
                : new ThemeHandOver { HoldUntilDsp = _holdUntilDsp, ReleaseSeconds = _releaseSeconds };
            bool wasPlaying = false, nowPlaying = false;
            double entry = 0d;
            switch (which)
            {
                case MusicLead.Title:
                    if (_title == null) return;
                    wasPlaying = _title.Playing;
                    var title = (ScoreThemeDef)_title.Music;
                    _title.Tick(new ThemeFrame { Wanted = leads, State = 0, DspNow = dsp, DeltaSeconds = dt, MusicBus = bus,
                                                 Volume = title.Volume, HandOver = handOver });
                    nowPlaying = _title.Playing; entry = _title.EntryDsp;
                    YieldSongBus(_title.Audible);
                    break;
                case MusicLead.Place:
                    var place = _places[index];
                    var def = _placeDefs[index];
                    wasPlaying = place.Playing;
                    place.Tick(new ThemeFrame { Wanted = leads, State = ScoreThemeLogic.PlaceState(def, hour, sunrise, sunset,
                                                                                                    _conversationsUp > 0),
                                                DspNow = dsp, DeltaSeconds = dt, MusicBus = bus, Volume = def.Volume,
                                                HandOver = handOver });
                    nowPlaying = place.Playing; entry = place.EntryDsp;
                    YieldSongBus(place.Audible);
                    break;
                case MusicLead.Sea:
                    if (_sea == null) return;
                    wasPlaying = _sea.Playing;
                    _sea.Tick(new SeaThemeFrame { Wanted = leads, SeaState01 = _seaState01, DspNow = dsp, DeltaSeconds = dt,
                                                  MusicBus = bus, HandOver = handOver });
                    nowPlaying = _sea.Playing; entry = _sea.EntryDsp;
                    YieldSongBus(_sea.Audible);
                    break;
                case MusicLead.Village:
                    var theme = _regionThemes[index];
                    wasPlaying = theme.Playing;
                    theme.Tick(new RegionThemeFrame
                    {
                        Wanted = leads, Indoors = indoors, VenueYield = venueYield, Hour = hour, SunriseHour = sunrise,
                        SunsetHour = sunset, DspNow = dsp, DeltaSeconds = dt, MusicBus = bus, HandOver = handOver,
                    });
                    nowPlaying = theme.Playing; entry = theme.EntryDsp;
                    YieldSongBus(theme.Audible * theme.Def.SongBusYield);
                    break;
                default:
                    return;
            }
            // The incoming tune has just been scheduled on its bar line: the outgoing ones hold to it.
            if (leads && _handOverPending && !wasPlaying && nowPlaying)
            {
                _holdUntilDsp = entry;
                _handOverPending = false;
            }
        }

        /// <summary>The release at a doorway: the place tune's own (the incoming one's when both are places).</summary>
        private float PlaceRelease(MusicLead from, int fromIndex, MusicLead to, int toIndex)
        {
            if (to == MusicLead.Place && toIndex >= 0 && toIndex < _placeDefs.Length) return _placeDefs[toIndex].HandOverReleaseSeconds;
            if (from == MusicLead.Place && fromIndex >= 0 && fromIndex < _placeDefs.Length) return _placeDefs[fromIndex].HandOverReleaseSeconds;
            return 0f;
        }

        private void YieldSongBus(float yieldBy)
        {
            if (yieldBy > _songBusYield) _songBusYield = yieldBy;
        }

        /// <summary>Where the player stands (his feet), for the place areas; the listener without a player.</summary>
        private Vector2 PlayerFeet()
        {
            Transform player = GameServices.PlayerTransform;
            return player != null ? (Vector2)player.position : ListenerPosition(Vector2.zero);
        }

        /// <summary>The game clock's reading, or 0 with no clock.</summary>
        private static double GameClockSeconds()
        {
            var clock = GameServices.Clock;
            return clock != null ? clock.TotalSeconds : 0d;
        }

        // ---- stingers ----------------------------------------------------------------------------

        /// <summary>Plays a stinger once, from its first frame, over the music (never two at once, never at the title).</summary>
        private void PlayStinger(StingerMoment moment)
        {
            if (_stingers == null || _stinger == null || ShellFlow.AtTitle) return;
            AudioClip clip = _stingers.ClipFor(moment);
            if (clip == null) return;
            double now = Time.unscaledTimeAsDouble;
            if (!ScoreThemeLogic.StingerDue(now, _lastStinger, _stingers.MinGapSeconds)) return;
            _lastStinger = now;
            _stinger.PlayOneShot(clip, Mathf.Clamp01(_stingers.Volume));
        }

        /// <summary>The sea worsening a band (with the sea theme's thresholds) is the weather turning: once per
        /// turn, then a cool-down. Not while asleep (the night runs fast) and not on the first reading.</summary>
        private void HearTheWeather()
        {
            if (_sea == null) return;
            int band = ScoreThemeLogic.SeaBand(_seaState01, _weatherBand, _sea.Def);
            if (ScoreThemeLogic.WeatherTurned(_weatherBand, band) && _stingers != null && !SleepFlow.InProgress)
            {
                double now = Time.unscaledTimeAsDouble;
                if (ScoreThemeLogic.StingerDue(now, _lastWeatherSting, _stingers.WeatherCooldownSeconds))
                {
                    _lastWeatherSting = now;
                    PlayStinger(StingerMoment.WeatherTurns);
                }
            }
            _weatherBand = band;
        }

        private void OnSleepFlowChanged(SleepFlowChanged e)
        {
            if (e.Phase == SleepPhase.Asleep && _sleepPhase != SleepPhase.Asleep) PlayStinger(StingerMoment.Sleep);
            _sleepPhase = e.Phase;
        }

        private void OnSleepReachedMorning(SleepReachedMorning e) => PlayStinger(StingerMoment.NewDay);

        /// <summary>A task in the notebook done: the "done" stinger, under the stingers' own gap.</summary>
        private void OnQuestStepCompleted(QuestStepCompleted e)
        {
            PlayStinger(StingerMoment.Done);
            FireFlat(OneShotMoment.TaskWritten, e.QuestId);   // the pencil, after the stinger (its cue's delay)
        }

        // A conversation up on screen: a place tune whose rule says so turns to its quiet mix on its next bar.
        private void OnDialogueOpened(DialogueOpened e)
        {
            _conversationsUp = ScoreThemeLogic.ConversationCount(_conversationsUp, opened: true);
            FireFlat(OneShotMoment.DialogueOpened, e.SpeakerId);   // a letter read is opened as a conversation
        }
        private void OnDialogueClosed(DialogueClosed e)
        {
            _conversationsUp = ScoreThemeLogic.ConversationCount(_conversationsUp, opened: false);
            if (_talkPlayer != null) _talkPlayer.StopConversation();   // a closed conversation stops talking
        }

        // A letter of a speech bubble landed: the soft tick, thinned and pitched per speaker (TalkTickVoicing).
        // The frame clock (unscaled), as the oars use, so a capture locked to the frame clock hears it in step.
        private void OnTypewriterTick(DialogueTypewriterTick e)
        {
            if (_talkPlayer == null) return;
            float gain = 1f;
            if (e.WorldPosition is Vector2 at && _footTuning != null)
            {
                gain = OarStrokeVoicing.DistanceGain(Vector2.Distance(at, ListenerPosition(at)),
                    _footTuning.VillagerFullMetres, _footTuning.VillagerEarshotMetres);
            }
            if (gain > 0f) _talkPlayer.Hear(in e, OneShotNow(), gain);
        }

        // ---- events -------------------------------------------------------------------------

        private void OnFishCaught(FishCaught e) { if (AudioDirectorLogic.CueFor(in e) != AudioCue.None) SoundTheCatch(e.Item); }
        private void OnCatchShown(CatchShownInHand e) => SoundTheCatch(e.Item);

        private void SoundTheCatch(in CatchItem item)
        {
            // A big fish (near the top of its species' weight range) gets the score's stinger INSTEAD of the
            // ordinary catch sting, and that haul's other animals stay quiet for the sting's own gap.
            if (_stingers != null && _stingers.BigCatch != null && !ShellFlow.AtTitle)
            {
                IFishSizeFacts sizes = GameServices.FishSizes;
                if (sizes != null && sizes.TryWeightRangeKg(item.SpeciesId, out float minKg, out float maxKg)
                    && ScoreThemeLogic.BigCatch(item.WeightKg, minKg, maxKg, _stingers.BigCatchFromWeightFraction))
                {
                    PlayStinger(StingerMoment.BigCatch);
                    _lastCatchSting = Time.unscaledTimeAsDouble;
                    return;
                }
            }
            PlayCue(AudioDirectorLogic.CueFor(AudioMoment.FishLanded));
        }
        private void OnCatchSold(CatchSold e)
        {
            PlayCue(AudioDirectorLogic.CueFor(AudioMoment.CatchSold));   // the sale chime stays the sale's voice
            // Sold over a counter in a place (the store): the till and the coins, timed after the chime by their cues.
            FirePlaceCues(OneShotMoment.SaleInPlace, edgeOnly: false);
        }
        /// <summary>The three moments' slots (juice charter §4.5): landing, dig strike, cast entry. The sale's
        /// cue is NOT keyed here — <c>CatchSold</c> above already plays it.</summary>
        private void OnMoment(JuiceMomentCue e) => PlayCue(AudioDirectorLogic.CueFor(e.Kind));

        private void OnControlModeChanged(ControlModeChanged e)
        {
            // A "trip" is being ON THE BOAT (deck or helm — Build 5's split): the helm⇄deck hop mid-sea
            // is neither a fresh trip nor coming ashore. Only stepping ONTO the boat starts the worry
            // meter, and only stepping OFF it (to foot) can resolve to the made-it-home warmth.
            bool wasOnBoat = AudioDirectorLogic.IsOnBoat(_mode);
            _mode = e.Mode;
            bool onBoat = AudioDirectorLogic.IsOnBoat(_mode);

            if (onBoat)
            {
                // Boarding starts a fresh trip — the home-exhale is judged on THIS trip's worst sea.
                if (!wasOnBoat) _peakWindThisTrip = 0f;
                // ...and marks the wharf the region theme measures "under way" from.
                if (!wasOnBoat) _boardedAt = ListenerPosition(_boardedAt);
                // ...and starts the trip the home stinger is earned by.
                if (!wasOnBoat)
                {
                    _tripStartGameSeconds = GameClockSeconds();
                    _tripWentOut = false;
                }
            }
            else if (wasOnBoat)
            {
                // Back ashore at home after a real trip: the score's home stinger, once per trip, in place of
                // the warmth below. The region is the one the themes read this frame.
                bool home = _stingers != null && ScoreThemeLogic.HomeDue(_regionId, _stingers.HomeRegionId,
                    GameClockSeconds() - _tripStartGameSeconds, _stingers.HomeMinTripGameMinutes, _tripWentOut);
                _tripWentOut = false;
                if (home) PlayStinger(StingerMoment.Home);
                // Coming ashore = "made it home" — but only EARNED if the sea had become a worry this
                // trip (a flat-calm hop ends quietly; charter guardrail "warmth is earned, not constant").
                else if (AudioDirectorLogic.HomeWarmthOnAshore(_peakWindThisTrip))
                    PlayCue(AudioDirectorLogic.CueFor(AudioMoment.CameAshore));
                _peakWindThisTrip = 0f;
            }
        }

        // The active hull changed (boarded / upgrade swap): remember its id so the boat bed picks
        // oar vs engine. Carries no propulsion type (that lives in Boats); see AudioDirectorLogic.
        private void OnActiveBoatChanged(ActiveBoatChanged e) => _boatId = e.BoatId;

        // A rowing blade went in or came out (the oar splash's own frame): voice it, once a stroke per
        // boat, if it is within earshot. The clock is the frame clock (unscaled), so an offline capture
        // locked to the frame clock hears it on the frame the picture shows it.
        private void OnOarBladeWater(OarBladeWater e)
        {
            if (_oarPlayer == null) return;
            _oarPlayer.Hear(in e, Time.unscaledTimeAsDouble, ListenerPosition(e.Position));
        }

        private Vector2 ListenerPosition(Vector2 fallback)
        {
            // A region scene keeps its own review camera's listener, switched OFF; the one that hears is
            // the enabled one. Searched only when the cached one is gone or off, and at most once a
            // second, so a scene with no enabled listener does not search on every stroke. With none,
            // the stroke is heard where it happens (the rower is the player).
            if ((_listener == null || !_listener.isActiveAndEnabled) && Time.unscaledTime >= _nextListenerSearch)
            {
                _nextListenerSearch = Time.unscaledTime + 1f;
                _listener = null;
                foreach (var l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                    if (l.isActiveAndEnabled) { _listener = l; break; }
            }
            return _listener != null && _listener.isActiveAndEnabled ? (Vector2)_listener.transform.position : fallback;
        }

        private void PlayCue(AudioCue cue)
        {
            if (_cue == null) return;
            AudioClip clip = cue switch
            {
                AudioCue.CatchSting => _catchSting,
                AudioCue.HomeWarmth => _homeWarmth,
                AudioCue.LandingHit => _landingHit,
                AudioCue.SaleChime  => _saleChime != null ? _saleChime : _homeWarmth,   // the sale keeps its old voice until the chime lands
                AudioCue.DigStrike  => _digStrike,
                AudioCue.CastEntry  => _castEntry,
                _                   => null,
            };
            if (clip == null) return;
            if (cue == AudioCue.CatchSting)
            {
                // One sting per haul (a trap or pot raises one FishCaught per animal on the same frame),
                // at the set's level: it is a sustained strum over short foley, not another hit.
                double now = Time.unscaledTimeAsDouble;
                if (!AudioDirectorLogic.CatchStingDue(now, _lastCatchSting, _catchStingMinGap)) return;
                _lastCatchSting = now;
                _cue.PlayOneShot(clip, Mathf.Clamp01(_catchStingGain));
            }
            else _cue.PlayOneShot(clip);
            _duck = 1f; // duck the beds under the cue
        }

        // ---- one-shot cues on the moments that already exist ---------------------------------------

        // The tavern's door came to rest shut: a soft close near it, a distant door further off (two cues, by reach).
        private void OnDoorLeafSwung(DoorLeafSwung e)
        {
            if (!e.Opened) FireWorld(OneShotMoment.DoorShut, e.BuildingId, -1, e.Position);
        }

        // The player acted on a thing (a knock on a keeper's door): heard where the thing is.
        private void OnInteractPerformed(InteractPerformed e) => FireWorld(OneShotMoment.Interacted, e.Id, -1, Where(e.Id));

        // A drawn clip reached a contact frame (a mug set down, a toast, the keeper's pour).
        private void OnFigureClipContact(FigureClipContact e) => FireWorld(OneShotMoment.ClipContact, e.StateKey, e.Frame, e.Position, e.Repeat);

        // Cooking began at a station: the stove lights, the board takes the knife.
        private void OnFoodCookStarted(FoodCookStarted e) => FireWorld(OneShotMoment.CookStarted, e.StationId, -1, Where(e.StationKey));

        private void OnLightSwitch(CabinLightSwitchThrown e) => FireWorld(OneShotMoment.LightSwitch, e.SwitchId, -1, Where(e.SwitchId));

        private void OnWardrobeRequested(WardrobeRequested e) => FireWorld(OneShotMoment.WardrobeOpened, e.FixtureId, -1, Where(e.FixtureId));

        private void OnNotebookShown(NotebookShown e) => FireFlat(e.Open ? OneShotMoment.NotebookOpened : OneShotMoment.NotebookClosed, "");

        private void OnNotebookPageTurned(NotebookPageTurned e) => FireFlat(OneShotMoment.NotebookPage, "");

        private void OnPhotoTaken(PhotoTaken e)
        {
            if (!e.Clicked) FireFlat(OneShotMoment.PhotoTaken, "");
        }

        // Taken before it is named: the same shutter, at the press.
        private void OnPhotoShutterClicked(PhotoShutterClicked e) => FireFlat(OneShotMoment.PhotoTaken, "");

        /// <summary>The wall clock the one-shot cues are spaced on (presentation only: never saved or read by game state).</summary>
        private static double OneShotNow() => Time.unscaledTimeAsDouble;

        /// <summary>Where a thing the player acted on stands: its registered transform, else his feet.</summary>
        private Vector2 Where(string id)
            => Interactables.TryGetTransform(id, out Transform t) && t != null ? (Vector2)t.position : PlayerFeet();

        /// <summary>Every cue on <paramref name="moment"/> answering <paramref name="key"/> (and, for a clip contact,
        /// <paramref name="frame"/>), heard from <paramref name="at"/>.</summary>
        private void FireWorld(OneShotMoment moment, string key, int frame, Vector2 at) => FireWorld(moment, key, frame, at, 0);

        /// <param name="repeat">For a clip contact, how many contacts the figure already reached in this run of
        /// the clip; a cue that sounds on the first contact only answers 0.</param>
        private void FireWorld(OneShotMoment moment, string key, int frame, Vector2 at, int repeat)
        {
            if (_oneShots == null || _oneShotTuning == null || _oneShotTuning.Cues == null) return;
            OneShotCue[] cues = _oneShotTuning.Cues;
            double now = OneShotNow();
            Vector2 listener = ListenerPosition(at);
            for (int i = 0; i < cues.Length; i++)
            {
                OneShotCue c = cues[i];
                if (c == null || c.Moment != moment || !c.Answers(key)) continue;
                if (frame >= 0 && c.ContactFrame != frame) continue;
                if (!OneShotVoicing.AnswersRepeat(c, repeat)) continue;
                _oneShots.Fire(i, at, listener, InRoom(c), now);
            }
        }

        /// <summary>The player's own cues (the notebook, a letter, a task written, the camera): flat.</summary>
        private void FireFlat(OneShotMoment moment, string key)
        {
            Vector2 at = ListenerPosition(Vector2.zero);
            FireWorld(moment, key, -1, at);
        }

        /// <summary>True when the listener is in the cue's room, or the cue names none (heard anywhere in earshot).</summary>
        private static bool InRoom(OneShotCue c)
        {
            if (c == null || string.IsNullOrEmpty(c.InsideVenueId)) return true;
            IMusicVenue venue = MusicVenues.Find(c.InsideVenueId);
            return venue != null && venue.ListenerInside;
        }

        /// <summary>True when the player stands in the place tune <paramref name="placeId"/>'s area now.</summary>
        private bool InPlace(string placeId)
        {
            for (int i = 0; i < _placeDefs.Length; i++)
            {
                ScoreThemeDef d = _placeDefs[i];
                if (d == null || !string.Equals(d.Id, placeId, System.StringComparison.Ordinal)) continue;
                return ScoreThemeLogic.PlaceWanted(_regionId, d.RegionId, d.Areas, d.IndoorsOnly,
                                                   AudioDirectorLogic.IsOnBoat(_mode), PlayerStorey.Indoors, PlayerFeet());
            }
            return false;
        }

        private bool InAnyPlace(OneShotCue c)
        {
            if (c.Keys == null) return false;
            for (int k = 0; k < c.Keys.Length; k++) if (InPlace(c.Keys[k])) return true;
            return false;
        }

        /// <summary>The place cues: walking in (an edge, once per entry; the first look after a load only reads),
        /// or a moment while in it.</summary>
        private void FirePlaceCues(OneShotMoment moment, bool edgeOnly)
        {
            if (_oneShots == null || _oneShotTuning == null || _oneShotTuning.Cues == null) return;
            OneShotCue[] cues = _oneShotTuning.Cues;
            if (_inPlace.Length != cues.Length) { _inPlace = new bool[cues.Length]; _placeRead = new bool[cues.Length]; }
            Vector2 feet = PlayerFeet();
            for (int i = 0; i < cues.Length; i++)
            {
                OneShotCue c = cues[i];
                if (c == null || c.Moment != moment) continue;
                bool inside = InAnyPlace(c);
                bool fire = edgeOnly ? inside && !_inPlace[i] && _placeRead[i] : inside;
                if (edgeOnly) { _inPlace[i] = inside; _placeRead[i] = true; }
                if (fire) _oneShots.Fire(i, feet, ListenerPosition(feet), InRoom(c), OneShotNow());
            }
        }

        private void TickPlaceEntries() => FirePlaceCues(OneShotMoment.PlaceEntered, edgeOnly: true);

        /// <summary>The one-shot voices (a few for the world, capped; two for the player's own), and the clip frames
        /// the cues listen for, registered with Core's <see cref="ClipContacts"/> so the drawn figures report them.</summary>
        private void BuildOneShotVoices()
        {
            if (_oneShotTuning == null) _oneShotTuning = new OneShotTuning();
            var world = new AudioSource[Mathf.Clamp(_oneShotTuning.WorldVoices, 1, 8)];
            for (int i = 0; i < world.Length; i++) world[i] = MakeSource(OneShotPlayer.VoiceName(false, i), null, loop: false, play: false);
            var flat = new AudioSource[Mathf.Clamp(_oneShotTuning.FlatVoices, 1, 4)];
            for (int i = 0; i < flat.Length; i++) flat[i] = MakeSource(OneShotPlayer.VoiceName(true, i), null, loop: false, play: false);
            _oneShots = new OneShotPlayer(_oneShotTuning, world, flat);
            if (_oneShotTuning.Cues == null) return;
            foreach (OneShotCue c in _oneShotTuning.Cues)
            {
                if (c == null || c.Moment != OneShotMoment.ClipContact || c.Keys == null) continue;
                foreach (string key in c.Keys) ClipContacts.Register(key, c.ContactFrame);
            }
        }

        // ---- construction -------------------------------------------------------------------

        private void BuildSources()
        {
            // The gull slot empty, its clip is the procedural loop and the calls are that loop's phrases.
            bool gullSlotEmpty = _gulls == null;
            EnsurePlaceholderClips();
            _bed    = MakeSource("Bed",      _calmBed,        loop: true,  play: true);
            BuildGullVoices(gullSlotEmpty);
            // The oars are one-shots on the stroke; the engine bed loops from boot at zero volume and fades in.
            BuildOarVoices();
            BuildTalkVoices();
            BuildFootstepVoices();
            BuildRainAndHearth();
            BuildOutdoor();
            BuildOneShotVoices();
            _engine =MakeSource("Outboard", _outboardEngine, loop: true,  play: true);
            _tell   = MakeSource("WindTell", _windTell,       loop: true,  play: true);
            _cue    = MakeSource("Cue",      null,            loop: false, play: false);
            _music  = MakeSource("Music",    null,            loop: false, play: false); // one song at a time (TickMusic)
            _moderateSea = MakeSource("ModerateSea", _moderateSeaBed, loop: true, play: true);
            _roughSea = MakeSource("RoughSea", _roughSeaBed, loop: true, play: true);
            _fogHorn = MakeSource("Foghorn", null, loop: false, play: false);
            BuildSeaWalls();
        }

        /// <summary>One one-shot voice per call at once: the player starts each call on a free one.</summary>
        private void BuildGullVoices(bool gullSlotEmpty)
        {
            var voices = new AudioSource[GullCallLogic.VoiceCount(_gullCalls)];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = MakeSource(GullCallPlayer.VoiceName(i), _gulls, loop: false, play: false);
            _gullPlayer = new GullCallPlayer(_gullCalls, voices, _gulls,
                                             gullSlotEmpty ? ProceduralAudio.GullCallPhrases : null, _gullTakes);
        }

        /// <summary>A few one-shot voices for the stroke sounds, and the catch and release cut from the
        /// oar-stroke clip once, here at boot.</summary>
        private void BuildOarVoices()
        {
            if (_oarTuning == null) _oarTuning = new OarStrokeAudioTuning();
            var voices = new AudioSource[Mathf.Clamp(_oarTuning.Voices, 1, 8)];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = MakeSource(OarStrokePlayer.VoiceName(i), null, loop: false, play: false);
            _oarPlayer = new OarStrokePlayer(_oarTuning, voices, _hullRow);
            if (_oarPlayer.CatchClip == null)
                Debug.LogWarning("[Audio] the oar-stroke clip could not be cut (a compressed recording must be " +
                                 "imported Decompress On Load); the oars are silent.");
        }

        /// <summary>A few one-shot voices for the talk ticks; the clip is the set's TalkTick (silent when empty).</summary>
        private void BuildTalkVoices()
        {
            if (_talkTuning == null) _talkTuning = new TalkTickTuning();
            var voices = new AudioSource[Mathf.Clamp(_talkTuning.Voices, 1, 8)];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = MakeSource(TalkTickPlayer.VoiceName(i), _talkTick, loop: false, play: false);
            _talkPlayer = new TalkTickPlayer(_talkTuning, voices, _talkTick);
        }

        /// <summary>The player's step voices and a smaller pool for villagers (the steps are the set's takes).</summary>
        private void BuildFootstepVoices()
        {
            if (_footTuning == null) _footTuning = new FootstepTuning();
            var player = new AudioSource[Mathf.Clamp(_footTuning.PlayerVoices, 1, 4)];
            for (int i = 0; i < player.Length; i++)
                player[i] = MakeSource(FootstepPlayer.VoiceName(true, i), null, loop: false, play: false);
            var villager = new AudioSource[Mathf.Clamp(_footTuning.VillagerVoices, 0, 6)];
            for (int i = 0; i < villager.Length; i++)
                villager[i] = MakeSource(FootstepPlayer.VoiceName(false, i), null, loop: false, play: false);
            _footsteps = new FootstepPlayer(_footTuning, player, villager);
        }

        /// <summary>The two rain beds (each with a low-pass for the roof) and the hearth's loop. Made stopped:
        /// they start when the rain or the evening comes.</summary>
        private void BuildRainAndHearth()
        {
            if (_rainTuning == null) _rainTuning = new RainAudioTuning();
            if (_hearthTuning == null) _hearthTuning = new HearthAudioTuning();
            var ground = MakeSource("RainOnGround", _rainOnGround, loop: true, play: false);
            var water = MakeSource("RainOnWater", _rainOnWater, loop: true, play: false);
            var groundLp = ground.gameObject.AddComponent<AudioLowPassFilter>();
            var waterLp = water.gameObject.AddComponent<AudioLowPassFilter>();
            groundLp.enabled = false;
            waterLp.enabled = false;
            _rain = new RainBedPlayer(_rainTuning, ground, water, groundLp, waterLp);
            var thunder = new AudioSource[ThunderPlayer.Voices];
            var thunderLp = new AudioLowPassFilter[ThunderPlayer.Voices];
            for (int i = 0; i < thunder.Length; i++)
            {
                thunder[i] = MakeSource("Thunder " + (i + 1), null, loop: false, play: false);
                thunderLp[i] = thunder[i].gameObject.AddComponent<AudioLowPassFilter>();
            }
            _thunder = new ThunderPlayer(_thunderTuning, thunder, thunderLp);
            _hearth = new HearthPlayer(_hearthTuning, MakeSource("Hearth", _tavernHearth, loop: true, play: false));
        }

        private AudioSource MakeSource(string name, AudioClip clip, bool loop, bool play)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = loop;
            src.playOnAwake = false;
            src.spatialBlend = 0f;  // 2D beds/cues — not positional
            src.volume = 0f;        // ApplyMix sets the real level each frame
            if (play && clip != null) src.Play();
            return src;
        }

        private void EnsurePlaceholderClips()
        {
            // Owner SFX slot into the serialized refs; until then, procedural placeholders so the
            // adaptive mix is audible end-to-end (AUDIO-MANIFEST.md lists the real set).
            if (_calmBed        == null) _calmBed        = ProceduralAudio.CalmSeaBed();
            if (_gulls          == null) _gulls          = ProceduralAudio.GullCalls();
            if (_hullRow        == null) _hullRow        = ProceduralAudio.HullRow();
            if (_outboardEngine == null) _outboardEngine = ProceduralAudio.OutboardEngine();
            if (_windTell       == null) _windTell       = ProceduralAudio.WindTell();
            if (_catchSting     == null) _catchSting     = ProceduralAudio.CatchSting();
            if (_homeWarmth     == null) _homeWarmth     = ProceduralAudio.HomeWarmth();
            if (_moderateSeaBed == null) _moderateSeaBed = ProceduralAudio.ModerateSeaBed();
            if (_roughSeaBed    == null) _roughSeaBed    = ProceduralAudio.RoughSeaBed();
            if (_foghorn        == null) _foghorn        = ProceduralAudio.Foghorn();
        }
    }
}
