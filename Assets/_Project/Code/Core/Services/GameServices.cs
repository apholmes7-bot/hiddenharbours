namespace HiddenHarbours.Core
{
    /// <summary>
    /// A deliberately tiny service locator. The composition root (GameRoot, in the App
    /// assembly) constructs the services at boot and assigns them here; feature modules read
    /// them through the Core interfaces. This is the "start simple" wiring noted in
    /// docs/architecture/tech-architecture.md §2 — a full DI container can replace it later
    /// without changing call sites.
    /// </summary>
    public static class GameServices
    {
        public static IGameClock Clock { get; set; }
        public static IEnvironmentService Environment { get; set; }
        private static readonly System.Collections.Generic.Dictionary<string,
            (SwellClimateDef Climate, SwellShelterSettings Shelter)> SwellClimates = new();

        /// <summary>World registers bay climate assets at boot; all wave readers resolve through Core.</summary>
        public static void RegisterSwellClimate(string regionId, SwellClimateDef climate, SwellShelterSettings shelter = default)
        {
            if (!string.IsNullOrEmpty(regionId)) SwellClimates[regionId] = (climate, shelter);
        }

        public static SwellClimateDef SwellClimate => CurrentRegionId != null
            && SwellClimates.TryGetValue(CurrentRegionId, out var entry) ? entry.Climate : null;

        public static SwellShelterSettings SwellShelter => CurrentRegionId != null
            && SwellClimates.TryGetValue(CurrentRegionId, out var entry) ? entry.Shelter : default;

        /// <summary>Add ocean swell after wind memory. No local weather input reaches its derivation.</summary>
        public static WaveTrains WithSwell(in WaveTrains wind, double time, float gravity)
        {
            var climate = SwellClimate;
            if (climate == null) return wind;
            return SwellMath.Compose(in wind, climate.Climate, Environment != null ? Environment.WeatherSeeds : 0,
                time, SecondsPerDay, gravity);
        }
        public static IWallet Wallet { get; set; }

        /// <summary>
        /// The player's license wallet (St Peters opening): which fishing/gear licenses they hold.
        /// Lets Fishing gate the rod-fishes-cod catch on the cod license WITHOUT referencing Economy —
        /// the same indirection as <see cref="Wallet"/>/<c>IHold</c>. OPTIONAL and NOT part of
        /// <see cref="Ready"/>: it is null until Economy's <c>LicenseService</c> registers itself
        /// (e.g. in EditMode, or before the opening scene). Consumers must null-check — a null service
        /// means "no gating", so ungated content stays catchable.
        /// </summary>
        public static ILicenseService Licenses { get; set; }

        /// <summary>
        /// The active boat's heading + course-over-ground reporter (VS-19 compass / set-&amp;-drift).
        /// OPTIONAL and scene-scoped — like <see cref="Wallet"/> it is NOT part of <see cref="Ready"/>:
        /// it is null on foot / before a boat is aboard, and the producer (ActiveBoatProbe) registers
        /// itself when present rather than being wired on the persistent GameRoot. Consumers must
        /// null-check it (ADR 0007).
        /// </summary>
        public static IActiveBoatService ActiveBoat { get; set; }

        /// <summary>
        /// <b>Who holds the helm, and how it is decided</b> — the arbiter behind
        /// <see cref="HelmControl"/> and <see cref="HelmInstruments"/>. Relays REGISTER against the
        /// hull they ride; the Player lane DECLARES the hull the player is piloting; this grants the
        /// slot to the one registration where those meet. Enable order is not part of the question.
        ///
        /// <para>It is a get-only static rather than a settable slot because it is not a service
        /// anybody registers — it is the rule itself, and it must exist before the first relay
        /// enables. <see cref="Reset"/> empties it; nothing replaces it.</para>
        /// FLAG lead-architect: new Core contract (the helm-ownership seam).
        /// </summary>
        public static HelmSlot Helm { get; } = new HelmSlot();

        /// <summary>
        /// The active boat's piloting-control seam (ADR 0025 S1): which diegetic control the helm
        /// shows (tiller/lever), the live drive+steer to draw it with, and the input intents the
        /// overlay may send back (detent steps, drag-to-set). Same lifetime + discipline as
        /// <see cref="ActiveBoat"/>: OPTIONAL, NOT part of <see cref="Ready"/>, produced by the
        /// Boats-lane <c>HelmControlRelay</c> and null on foot / in EditMode — consumers must
        /// null-check (ADR 0007). The drive it reports IS the controller's own <c>_throttle</c>
        /// (one state, one owner — never a UI-side copy).
        ///
        /// <para><b>⚠ Read-only, and that is the fix.</b> This used to be a settable slot each relay
        /// assigned itself into on enable, which made it LAST-WRITER-WINS: two hulls alive and the one
        /// enabled last owned the helm regardless of where the player was standing (the owner's
        /// 2026-08-21 playtest — the arrival passenger shown the skipper's wheel and gauges). It now
        /// reports <see cref="HelmSlot.Control"/>: the relay of the hull the player is actually
        /// piloting, or null. To put a relay here, REGISTER it with <see cref="Helm"/> and have the
        /// Player lane declare its hull piloted — nothing may assign it.</para>
        /// FLAG lead-architect: new Core contract (the ADR 0025 S1 helm-control seam).
        /// </summary>
        public static IHelmControl HelmControl => Helm.Control;

        /// <summary>
        /// The active boat's FUEL TANK, as a plain <see cref="IFuelVessel"/> — so the economy can fill a
        /// boat without ever naming a Boats type, and the Boats lane can be filled without naming an
        /// economy one (rule 4). <c>FuelPump</c> reads this to answer "what is the player actually
        /// addressing" when they press it with empty hands on a deck.
        ///
        /// <para>Same lifetime + discipline as <see cref="ActiveBoat"/> and <see cref="HelmControl"/>:
        /// OPTIONAL, NOT part of <see cref="Ready"/>, self-registered by the Boats-lane producer
        /// (<c>BoatFuelTank</c>) on enable and identity-guarded on disable, null on foot / in EditMode.
        /// Consumers must null-check (ADR 0007).</para>
        ///
        /// <para><b>⚠ A registered tank is not the same as a tank that HOLDS anything.</b> Every hull
        /// carries the component; a hull with <c>FuelCapacityLitres = 0</c> registers and then reports no
        /// grade, no capacity and no level — which every consumer already handles, because it is the
        /// same answer an empty pair of hands gives. Do not add a "does she really have a tank" check
        /// here; ask the vessel.</para>
        /// FLAG lead-architect: new Core slot (the §9.4 refuel seam).
        /// </summary>
        public static IFuelVessel ActiveBoatFuel { get; set; }

        /// <summary>
        /// The active hull's instrument GLASS seam (ADR 0025 S2): what is fitted in this boat's helm, what
        /// those instruments read from the live sim, and the per-hull display preferences. Sibling of
        /// <see cref="HelmControl"/> — that one MOVES the boat, this one REPORTS the dash — and same
        /// lifetime + discipline: OPTIONAL, NOT part of <see cref="Ready"/>, self-registered by the
        /// Boats-lane producer (<c>HelmControlRelay</c>), null on foot / in EditMode. Consumers must
        /// null-check (ADR 0007).
        ///
        /// <para>⚠ Read-only for the same reason as <see cref="HelmControl"/>, and granted in the same
        /// breath to the SAME relay — so the dash and the throttle can never end up describing two
        /// different boats. See <see cref="HelmSlot"/>.</para>
        /// FLAG lead-architect: new Core contract (the ADR 0025 S2 helm-instrument seam).
        /// </summary>
        public static IHelmInstruments HelmInstruments => Helm.Instruments;

        /// <summary>
        /// Where the fish are (ADR 0025 S3): the schools the fish finder DRAWS and the fishing path
        /// FISHES — one model, read by both, so the marks on the glass are the same object that changes
        /// the bite (the owner's honesty invariant, <see cref="IFishSchools"/>).
        ///
        /// <para><b>⚠ Unlike every other optional service on this class, this one is NEVER null — read it
        /// without a null check.</b> Absent a registered model it is <see cref="EmptyFishSchools"/>, an
        /// honest empty sea. That is deliberate and is what lets the finder and the fish be built in
        /// parallel: the UI host draws an empty sonar with no model in the project, and the gameplay lane
        /// swaps its own in with a single assignment here, changing nothing on the UI side. It is also the
        /// right SHIPPED behaviour in a bare art scene, in EditMode, and in a region with no fish authored
        /// yet — an empty sonar is the truth there; a <c>NullReferenceException</c> is not.</para>
        ///
        /// <para>Same lifetime as <see cref="ActiveBoat"/>/<see cref="HelmInstruments"/> otherwise: the
        /// producer self-registers, and <b>must clear this on disable</b> (assign null — the getter turns
        /// that back into the empty sea) so a torn-down region cannot leave a dead model behind.</para>
        /// FLAG lead-architect: new Core contract (the ADR 0025 S3 fish-school seam).
        /// </summary>
        public static IFishSchools FishSchools
        {
            get
            {
                IFishSchools model = _fishSchools;
                // ⚠️ NEVER `_fishSchools ?? EmptyFishSchools.Instance` here. A producer is very likely a
                // MonoBehaviour, and once its scene unloads the reference is Unity's FAKE-null: `??` and
                // `?.` bypass UnityEngine.Object's overloaded `==`, so a DESTROYED producer would read as
                // live and every call through it would throw MissingReferenceException. Compile-clean,
                // runtime-red. Ask the Unity way first, then fall back.
                if (model is UnityEngine.Object producer && producer == null) return EmptyFishSchools.Instance;
                return model != null ? model : EmptyFishSchools.Instance;
            }
            set => _fishSchools = value;
        }

        private static IFishSchools _fishSchools;

        /// <summary>
        /// WHAT A HOOKED FISH DOES, by species id (<see cref="IFishBehaviourFacts"/>) — published by the
        /// Fishing module's species registrar, read by presenters that draw a fish without being allowed
        /// to know what a <c>FishSpeciesDef</c> is (rule 4). The owner's 2026-09-06 jumper ruling reaches
        /// the fight through here.
        ///
        /// <para><b>Never null</b>, exactly like <see cref="FishSchools"/>: absent a registrar it reads
        /// as <see cref="EmptyFishBehaviourFacts"/>, under which nothing jumps — so a bare scene draws a
        /// fish that fights without leaving the water rather than throwing.</para>
        /// FLAG lead-architect: new Core contract (the fish-behaviour seam).
        /// </summary>
        public static IFishBehaviourFacts FishBehaviour
        {
            get
            {
                IFishBehaviourFacts facts = _fishBehaviour;
                // The same fake-null discipline FishSchools documents: a registrar may be a
                // MonoBehaviour, and ?? / ?. would bypass UnityEngine.Object's overloaded ==.
                if (facts is UnityEngine.Object producer && producer == null)
                    return EmptyFishBehaviourFacts.Instance;
                return facts != null ? facts : EmptyFishBehaviourFacts.Instance;
            }
            set => _fishBehaviour = value;
        }

        private static IFishBehaviourFacts _fishBehaviour;

        /// <summary>
        /// WHAT A VILLAGER ANGLER LANDS at a named spot (<see cref="IShoreCatchFacts"/>), for presentation
        /// only. Published by the Fishing module; read once per session slot by an angler's stand.
        /// <para><b>Never null</b>, like <see cref="FishBehaviour"/>: absent a publisher it reads as
        /// <see cref="EmptyShoreCatchFacts"/>, under which nothing bites, so a villager reels in empty.</para>
        /// FLAG lead-architect: new Core contract (the shore catch seam, ADR 0053 §11).
        /// </summary>
        public static IShoreCatchFacts ShoreCatch
        {
            get
            {
                IShoreCatchFacts facts = _shoreCatch;
                if (facts is UnityEngine.Object producer && producer == null)
                    return EmptyShoreCatchFacts.Instance;
                return facts != null ? facts : EmptyShoreCatchFacts.Instance;
            }
            set => _shoreCatch = value;
        }

        private static IShoreCatchFacts _shoreCatch;

        /// <summary>
        /// HOW BIG A SPECIES RUNS (<see cref="IFishSizeFacts"/>) — published by the Fishing module's
        /// species registry, read by copy that names a catch's size (<see cref="LiftLine"/>). May be
        /// null (a bare scene, an EditMode rig): readers then say nothing about size.
        /// FLAG lead-architect: new Core contract (2026-11-13, the big-fish feel).
        /// </summary>
        public static IFishSizeFacts FishSizes { get; set; }

        /// <summary>
        /// WHICH SPECIES ARE PROTECTED (<see cref="IFishConservationFacts"/>) — published by the Fishing
        /// module's species registry, read through <see cref="CatchKeep"/> by every hold, pail, freezer,
        /// hand and save restore so a protected catch is never kept. May be null (a bare scene, an
        /// EditMode rig): <see cref="CatchKeep"/> then refuses nothing.
        /// FLAG lead-architect: new Core contract (2026-11-15, protected species are release-only).
        /// </summary>
        public static IFishConservationFacts FishConservation { get; set; }

        /// <summary>
        /// WHETHER AN ITEM MAY BE GIVEN (<see cref="IGiftableFacts"/>) — published by the Fishing module's
        /// species registry off <c>FishSpeciesDef.Giftable</c>, read by the world layer's gift act. May be
        /// null: the giver then uses its default for the kind of thing held (a loose catch is giftable).
        /// FLAG lead-architect: new Core contract (2026-11-15, NPC gifting).
        /// </summary>
        public static IGiftableFacts GiftableFacts { get; set; }

        /// <summary>
        /// What a radar can see (ADR 0025 S5): the NPC vessels and buoys out there right now, published
        /// by whoever is driving them and read by the scope at the helm (<see cref="IRadarContacts"/>).
        ///
        /// <para><b>⚠ Like <see cref="FishSchools"/> and unlike every other optional service on this
        /// class, this one is NEVER null — read it without a null check.</b> Absent a registered
        /// producer it is <see cref="EmptyRadarSea"/>, an honest quiet sea. The coast still paints,
        /// because land comes from <see cref="TidalTerrain"/> rather than from here, so "no producer"
        /// draws open water rather than a dead instrument — the right SHIPPED behaviour in a bare art
        /// scene, in EditMode, and in a region with no ambient fleet authored.</para>
        ///
        /// <para>Same lifetime and discipline as <see cref="FishSchools"/> otherwise: the producer
        /// self-registers, and <b>must clear this on disable</b> (assign null — the getter turns that
        /// back into the quiet sea) so a torn-down region cannot leave a dead producer behind.</para>
        /// FLAG lead-architect: new Core contract (the ADR 0025 S5 radar-contact seam).
        /// </summary>
        public static IRadarContacts RadarContacts
        {
            get
            {
                IRadarContacts model = _radarContacts;
                // ⚠️ NEVER `_radarContacts ?? EmptyRadarSea.Instance` here — the FishSchools reasoning
                // verbatim. A producer is a MonoBehaviour, and once its scene unloads the reference is
                // Unity's FAKE-null: `??`/`?.` bypass UnityEngine.Object's overloaded `==`, so a
                // DESTROYED producer would read as live and every call through it would throw.
                if (model is UnityEngine.Object producer && producer == null) return EmptyRadarSea.Instance;
                return model != null ? model : EmptyRadarSea.Instance;
            }
            set => _radarContacts = value;
        }

        private static IRadarContacts _radarContacts;

        /// <summary>
        /// The birds near the view right now (<see cref="IBirdPresence"/>) — written by the flock that
        /// draws them, read by the audio that voices them, so the gull calls come from the gulls and
        /// neither module names the other (rule 4).
        ///
        /// <para><b>⚠ NEVER null, like <see cref="RadarContacts"/> — read it without a null check.</b>
        /// Absent a registered flock it is <see cref="EmptyBirdPresence"/>, an empty sky: no birds near,
        /// so nothing calls. That is the right shipped behaviour on the title screen, in a bare scene and
        /// under a fixture that has stood the flock down.</para>
        ///
        /// <para>Same lifetime and discipline as <see cref="RadarContacts"/> otherwise: the flock
        /// registers itself when enabled and <b>must clear this on disable</b> (assign null — the getter
        /// turns that back into the empty sky) so a disabled flock is a silent one.</para>
        /// FLAG lead-architect: new Core contract (the bird-presence seam).
        /// </summary>
        public static IBirdPresence BirdPresence
        {
            get
            {
                IBirdPresence model = _birdPresence;
                // ⚠️ NEVER `_birdPresence ?? EmptyBirdPresence.Instance` here — the FishSchools reasoning
                // verbatim. A flock is a MonoBehaviour, and once it is destroyed the reference is Unity's
                // FAKE-null: `??`/`?.` bypass UnityEngine.Object's overloaded `==`, so a DESTROYED flock
                // would read as live and every call through it would throw.
                if (model is UnityEngine.Object producer && producer == null) return EmptyBirdPresence.Instance;
                return model != null ? model : EmptyBirdPresence.Instance;
            }
            set => _birdPresence = value;
        }

        private static IBirdPresence _birdPresence;

        /// <summary>
        /// The versioned save system (VS-08). Self-installing and persistent (SaveService bootstraps
        /// itself before the first scene), so unlike the others it is not wired by GameRoot. The world
        /// reads/writes persisted flags through it (the onboarding-flags consolidation off PlayerPrefs).
        /// Optional — null before the bootstrap runs (e.g. EditMode) — so consumers must null-check.
        /// </summary>
        public static ISaveService Save { get; set; }

        /// <summary>
        /// The player's look (character PR 2b, ADR 0051): the seam a picker previews and keeps a
        /// <see cref="CharacterRecipe"/> through, over <see cref="Save"/> and the shipped builder. Never
        /// null: nothing has to wire it, so a default <see cref="PlayerAppearance"/> is made on first read;
        /// a test assigns its own. Cleared by <see cref="Reset"/>, so an open preview never outlives the
        /// session that opened it (enter-play-mode options keep statics alive between plays).
        /// </summary>
        public static IPlayerAppearance Appearance
        {
            get => _appearance ??= new PlayerAppearance();
            set => _appearance = value;
        }

        private static IPlayerAppearance _appearance;

        /// <summary>
        /// The character traits (traits slice 1, owner ruling 2026-11-14): the seam a feature module asks
        /// for its own stat's combined factor through, so the walk, the till and the rod never reference
        /// each other (rule 4). Never null: a default <see cref="TraitService"/> over <see cref="Save"/>
        /// and the shipped <see cref="TraitDef"/>s is made on first read; a test assigns its own. Cleared
        /// by <see cref="Reset"/>. With no traits on the save every factor is exactly 1.
        /// FLAG lead-architect: new Core contract (traits).
        /// </summary>
        public static ITraitService Traits
        {
            get => _traits ??= new TraitService();
            set => _traits = value;
        }

        private static ITraitService _traits;

        /// <summary>
        /// Every player's rod-fishing skill (owner ruling 2026-11-25): effective rod numbers = the held
        /// rod + the angler's own skill. Fishing reads and feeds it by player key, never a single "the
        /// player" (co-op). Never null: a default <see cref="RodSkillBook"/>, kept in the save, is made on first
        /// read; a test assigns its own. Cleared by <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (rod skill).
        /// </summary>
        public static IRodSkillBook RodSkills
        {
            get => _rodSkills ??= new RodSkillBook();
            set => _rodSkills = value;
        }

        private static IRodSkillBook _rodSkills;

        /// <summary>
        /// <b>Each player's rod fit</b> (rods from parts): which line and reel are on which of his rods.
        /// Never null: a session-only <see cref="RodFittingBook"/> is made on first read; a test assigns its
        /// own. Cleared by <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (rod fitting).
        /// </summary>
        public static IRodFittingBook RodFittings
        {
            get => _rodFittings ??= new RodFittingBook();
            set => _rodFittings = value;
        }

        private static IRodFittingBook _rodFittings;

        /// <summary>
        /// Hunger and tiredness (needs slice 1, owner ruling 2026-11-14): the local player's needs over
        /// <see cref="Save"/> and <see cref="Clock"/>. A seam reads the combined trait x needs factor through
        /// <see cref="CharacterFactors.Player"/>, never this directly. Never null: a default
        /// <see cref="NeedsService"/> is made on first read; a test assigns its own. Cleared by
        /// <see cref="Reset"/>. Fed and rested, every factor is exactly 1.
        /// FLAG lead-architect: new Core contract (needs).
        /// </summary>
        public static INeedsService Needs
        {
            get => _needs ??= new NeedsService();
            set => _needs = value;
        }

        private static INeedsService _needs;

        /// <summary>
        /// The player's body (body slice 1, owner ask 2026-11-15): frame, height, mass, stomach, over
        /// <see cref="Save"/> and <see cref="Clock"/>. A seam reads its walk factor through
        /// <see cref="CharacterFactors.Player"/>, and the needs read its hunger scale; nothing else needs it.
        /// Never null: a default <see cref="BodyService"/> is made on first read; a test assigns its own.
        /// Cleared by <see cref="Reset"/>. The default body changes nothing (every factor exactly 1).
        /// FLAG lead-architect: new Core contract (body).
        /// </summary>
        public static IBodyService Body
        {
            get => _body ??= new BodyService();
            set => _body = value;
        }

        private static IBodyService _body;

        /// <summary>
        /// The messes left in the world (body slice 1), over <see cref="Save"/>. Never null: a default
        /// <see cref="MessRegistry"/> is made on first read; a test assigns its own. Cleared by
        /// <see cref="Reset"/>.
        /// </summary>
        public static IMessRegistry Messes
        {
            get => _messes ??= new MessRegistry();
            set => _messes = value;
        }

        private static IMessRegistry _messes;

        /// <summary>
        /// The player's strength and cardio, read-only (body slice 2): rod, pull and leg strength, carry
        /// capacity. The default is the <see cref="Body"/> itself when it offers them, else a neutral reading
        /// (every multiplier exactly 1). A future Fishing or Boats reader takes it from here. Cleared by
        /// <see cref="Reset"/>. FLAG lead-architect: new Core contract (strength).
        /// </summary>
        public static IPlayerStrength PlayerStrength
        {
            get => _playerStrength ?? Body as IPlayerStrength ?? NeutralStrength.Instance;
            set => _playerStrength = value;
        }

        private static IPlayerStrength _playerStrength;

        /// <summary>
        /// What the player carries, by weight (body slice 2). Never null: nothing carried by default; the hands
        /// module installs a real one when hand loads have weights. Cleared by <see cref="Reset"/>.
        /// </summary>
        public static ICarriedLoad CarriedLoad
        {
            get => _carriedLoad ?? NoCarriedLoad.Instance;
            set => _carriedLoad = value;
        }

        private static ICarriedLoad _carriedLoad;

        /// <summary>
        /// Cleanliness, the third need (cleanliness slice 1, owner ask 2026-11-15): the local player's dirt
        /// over <see cref="Save"/>, <see cref="Clock"/> and the shipped wash stations under
        /// <c>Resources/WashStations/</c>. Never null: a default <see cref="CleanlinessService"/> is made on
        /// first read; a test assigns its own. Cleared by <see cref="Reset"/>. Clean, nothing changes.
        /// FLAG lead-architect: new Core contract (cleanliness).
        /// </summary>
        public static ICleanlinessService Cleanliness
        {
            get => _cleanliness ??= new CleanlinessService();
            set => _cleanliness = value;
        }

        private static ICleanlinessService _cleanliness;

        /// <summary>
        /// Clothing (store clothing, pass 1): the shipped garments under <c>Resources/Clothing/</c> and one
        /// wardrobe per player. The needs and the dirt read the local player's worn garments through it.
        /// Never null: a default <see cref="ClothingService"/> is made on first read; a test assigns its own.
        /// Cleared by <see cref="Reset"/>. Wearing nothing, every effect is exactly 1. Session-only.
        /// FLAG lead-architect: new Core contract (clothing).
        /// </summary>
        public static IClothingService Clothing
        {
            get => _clothing ??= new ClothingService();
            set => _clothing = value;
        }

        private static IClothingService _clothing;

        /// <summary>
        /// The farm plots (farm slice 1): read-only questions about each plot's stage and the work due on it,
        /// recomputed from the Defs, the world seed and the day (rule 5). Never null: a default
        /// <see cref="FarmService"/> over the shipped Defs under <c>Resources/Farming/</c> is made on first
        /// read; a test assigns its own. Cleared by <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (farming).
        /// </summary>
        public static IFarmService Farm
        {
            get => _farm ??= new FarmService();
            set => _farm = value;
        }

        private static IFarmService _farm;

        /// <summary>
        /// Eating (first food slice): use up one unit of a food from the supply locker or the hands and lower
        /// hunger through <see cref="Needs"/> by the food's <see cref="FoodDef.HungerRelief"/>. Never null: a
        /// default <see cref="FoodEater"/> over the shipped Defs under <c>Resources/Food/</c> is made on first
        /// read; a test assigns its own. Cleared by <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (food).
        /// </summary>
        public static FoodEater Food
        {
            get => _food ??= new FoodEater();
            set => _food = value;
        }

        private static FoodEater _food;

        /// <summary>
        /// Cooking (kitchens and microwaves slice): the one <see cref="RecipeRunner"/> every kitchen station
        /// (a galley, a house kitchen, a microwave) runs recipes through; the output goes into the supply
        /// locker, where <see cref="Food"/> eats it. Never null: a default over the shipped recipes and foods
        /// is made on first read; a test assigns its own. The runner in this slot is subscribed to
        /// <see cref="GameLoaded"/> and rebinds on a load or new game, so what is cooking is always the loaded
        /// save's own <see cref="SaveData.CookJobs"/> and a job never delivers into a different save; replacing
        /// it unsubscribes the old one. Cleared by <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (cooking).
        /// </summary>
        public static RecipeRunner Cooking
        {
            get
            {
                if (_cooking == null) Cooking = new RecipeRunner();
                return _cooking;
            }
            set
            {
                if (ReferenceEquals(_cooking, value)) return;
                if (_cooking != null) EventBus.Unsubscribe(_cooking.GameLoadedHandler);
                _cooking = value;
                if (_cooking != null) EventBus.Subscribe(_cooking.GameLoadedHandler);
            }
        }

        private static RecipeRunner _cooking;

        /// <summary>
        /// The web of ties between people (relationships slice 1, owner ruling 2026-11-14): the seam a feature
        /// module records "something happened between these two" through and asks a pair's stage from, so the
        /// crew system, the cannery, the shops, talk and routines never reference each other (rule 4). Never
        /// null: a default <see cref="RelationshipService"/> over the shipped <see cref="RelationshipTieDef"/>s
        /// and <see cref="RelationshipConfig"/> is made on first read; a test assigns its own. Cleared by
        /// <see cref="Reset"/>. Saved since v29 (relationships slice 2): <see cref="RelationshipDays"/> applies
        /// each day and binds the default service's strengths to the save.
        /// FLAG lead-architect: new Core contract (relationships).
        /// </summary>
        public static IRelationshipService Relationships
        {
            get => _relationships ??= new RelationshipService();
            set => _relationships = value;
        }

        private static IRelationshipService _relationships;

        /// <summary>
        /// The reader of the island week's facts: the seam a story gate asks "does his week hold?" through,
        /// so the world never references the catch record or the sale that wrote those facts (rule 4).
        /// Never null: on first read it is built from the shipped rules asset
        /// (<see cref="CatchRecords.IslandWeekResourcesPath"/>); with no asset, or an invalid one, it is
        /// <see cref="NullIslandWeekProgress"/>, under which no fact ever holds. A test assigns its own.
        /// Cleared by <see cref="Reset"/>. It only reads: nothing is saved by it.
        /// FLAG lead-architect: new Core seam (island week).
        /// </summary>
        public static IIslandWeekProgress IslandWeek
        {
            get => _islandWeek ??= LoadIslandWeek();
            set => _islandWeek = value;
        }

        private static IIslandWeekProgress _islandWeek;

        private static IIslandWeekProgress LoadIslandWeek()
        {
            var rules = UnityEngine.Resources.Load<IslandWeekRulesDef>(CatchRecords.IslandWeekResourcesPath);
            if (rules == null || rules.ValidationError() != null) return NullIslandWeekProgress.Instance;
            return new IslandWeekProgress(rules);
        }

        /// <summary>
        /// Who is aboard which boat, in which role (crew slice R2): players and hired hands alike. Boarding
        /// enforces the hull's crew slots; <see cref="ICrewRoster.CanSail"/> answers the night and trip
        /// rules through <see cref="VoyageLimits"/>. Never null: a default <see cref="CrewRoster"/> over
        /// <see cref="Voyages"/>, the shipped roles and <see cref="CrewPolicy"/> is made on first read; a
        /// test assigns its own. Cleared by <see cref="Reset"/>. In memory only: not saved yet.
        /// FLAG lead-architect: new Core contract (crew).
        /// </summary>
        public static ICrewRoster Crew
        {
            get => _crew ??= new CrewRoster();
            set => _crew = value;
        }

        private static ICrewRoster _crew;

        /// <summary>
        /// The voyage records by hull id (crew slice R2), each joined to its hull's crew slots and bunks.
        /// The Boats module registers one (<c>BoatVoyageCatalog</c>). <b>Never null</b>: absent a
        /// registration it reads <see cref="EmptyVoyageCatalog"/>, under which every hull is unknown and the
        /// roster refuses with <see cref="VoyageRefusal.UnknownHull"/> rather than guessing. Cleared by
        /// <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (crew).
        /// </summary>
        public static IVoyageCatalog Voyages
        {
            get
            {
                IVoyageCatalog catalog = _voyages;
                // The FishSchools fake-null discipline: a registrant may be a UnityEngine.Object.
                if (catalog is UnityEngine.Object producer && producer == null) return EmptyVoyageCatalog.Instance;
                return catalog != null ? catalog : EmptyVoyageCatalog.Instance;
            }
            set => _voyages = value;
        }

        private static IVoyageCatalog _voyages;

        /// <summary>
        /// Which hull each boat owner sails (deckhand slice S2): the Boats module registers its catalog as
        /// each moored boat wakes. <b>Never null</b>: unregistered it reads <see cref="EmptyBoatOwnerHulls"/>,
        /// under which every owner is unknown. Cleared by <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (crew).
        /// </summary>
        public static IBoatOwnerHulls BoatOwnerHulls
        {
            get
            {
                IBoatOwnerHulls owners = _boatOwnerHulls;
                if (owners is UnityEngine.Object producer && producer == null) return EmptyBoatOwnerHulls.Instance;
                return owners != null ? owners : EmptyBoatOwnerHulls.Instance;
            }
            set => _boatOwnerHulls = value;
        }

        private static IBoatOwnerHulls _boatOwnerHulls;

        /// <summary>
        /// Working aboard a skipper's boat (deckhand slice S2): sign on by the boat owner's id, and who is
        /// aboard in which role, over <see cref="Crew"/>. Never null: a default <see cref="Core.CrewAboard"/>
        /// over the live services is made on first read; a test assigns its own. Cleared by
        /// <see cref="Reset"/>. In memory only: not saved yet.
        /// FLAG lead-architect: new Core contract (crew).
        /// </summary>
        public static ICrewAboard CrewAboard
        {
            get => _crewAboard ??= new Core.CrewAboard();
            set => _crewAboard = value;
        }

        private static ICrewAboard _crewAboard;

        /// <summary>
        /// The terms of hand work (deckhand slice S2): the hand's role, his share by trust stage and the
        /// muster. Loaded from <c>Resources/Crew/HandShare</c> on first read; null only when that asset is
        /// missing (content validation guards it). A test assigns its own. Cleared by <see cref="Reset"/>.
        /// </summary>
        public static HandShareDef HandShare
        {
            get => _handShare != null ? _handShare : (_handShare = HandShareDef.Load());
            set => _handShare = value;
        }

        private static HandShareDef _handShare;

        /// <summary>
        /// Whether a gated crossing (the St Peters bar at low water) can be set out on at a given game hour:
        /// the seam a cross-region NPC routine asks before it leaves one region for the next (owner ask
        /// 2026-11-15). Never null: <see cref="AlwaysOpenCrossingGate.Instance"/> until a real gate is
        /// assigned (the tide-window slice); a test assigns its own. Cleared by <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (cross-region routines).
        /// </summary>
        public static ICrossingGate CrossingGate
        {
            get => _crossingGate ?? AlwaysOpenCrossingGate.Instance;
            set => _crossingGate = value;
        }

        private static ICrossingGate _crossingGate;

        /// <summary>
        /// The active region's terrain-elevation source — the "height map" the tidal-exposure seam reads
        /// (St Peters falling tide; the future water depth-gradient shader). The <b>world</b> registers
        /// its terrain here when a region scene loads; <b>gameplay</b>/UI resolve elevation through this
        /// accessor WITHOUT referencing the World module — the same Core-mediated indirection as
        /// <see cref="ActiveBoat"/>/<see cref="Licenses"/> (CLAUDE.md rule 4, ADR 0007/0009). OPTIONAL and
        /// scene-scoped: NOT part of <see cref="Ready"/>, and null before a region wires itself (EditMode,
        /// pre-first-scene boot). <b>A null terrain means "open water"</b> — consumers treat the absence of
        /// a height map as everywhere-submerged / no walkable ground rather than throwing.
        ///
        /// <para><b>⚠ Assigning raises <see cref="TidalTerrainChanged"/>.</b> Most consumers ASK this
        /// accessor whenever they need an elevation, so they never care when the answer changed. One
        /// consumer cannot: anything that <b>pre-computes</b> from the terrain — the water shader's
        /// seabed bake — is a snapshot, and a snapshot taken while this was null is wrong for the whole
        /// visit. See <see cref="TidalTerrainChanged"/>.</para>
        /// </summary>
        public static ITidalTerrain TidalTerrain
        {
            get => _tidalTerrain;
            set
            {
                // Reference equality, and it must stay that way: the raise is what re-does downstream
                // WORK, so a self-assignment that re-raised would re-bake a seabed for nothing.
                if (ReferenceEquals(_tidalTerrain, value)) return;
                _tidalTerrain = value;
                TidalTerrainChanged?.Invoke();
            }
        }

        private static ITidalTerrain _tidalTerrain;

        /// <summary>
        /// Raised whenever <see cref="TidalTerrain"/> starts pointing at a different terrain (including
        /// at null on teardown). For consumers that PRE-COMPUTE from the height map rather than asking
        /// it per query.
        ///
        /// <para><b>Why this exists — the ordering trap it closes.</b> A region's terrain registers itself
        /// in <c>OnEnable</c> and the region's water bakes the seabed in <c>OnEnable</c>, and under the
        /// root-toggle travel model (a region's roots are switched on one at a time, in hierarchy order)
        /// which of those two runs first is decided by nothing more durable than the order two objects
        /// happen to sit in the Hierarchy window. Bake first and the water samples a terrain that is not
        /// there yet, silently falls back to its distance-to-land estimate, and — in a region that
        /// authors no land tilemap/collider/fence, which is every analytic region — that estimate is a
        /// CONSTANT: a flat seabed, no coast reveal, no depth gradient, no foam following the shore. It
        /// fails silently and it looks like a rendering bug.</para>
        ///
        /// <para>Three separate comments in the region builders declare "create the terrain BEFORE the
        /// sea" load-bearing, which is the tell: a rule that has to be restated in every builder is not
        /// enforced anywhere. This event enforces it instead — a late registration re-does the bake, so
        /// the order stops mattering and cannot regress by a drag in the Hierarchy.</para>
        ///
        /// <para><b>Subscribers must unsubscribe</b> (this is a static event; a MonoBehaviour that
        /// subscribes in <c>OnEnable</c> unsubscribes in <c>OnDisable</c>). <see cref="Reset"/>
        /// deliberately does NOT clear the list: it clears service STATE between scenes and tests, and
        /// wiping live subscribers there would silently unhook components that are still enabled.</para>
        /// </summary>
        public static event System.Action TidalTerrainChanged;

        /// <summary>
        /// The active region's <b>still water</b> — the fresh water that stands above the tide (ponds, a
        /// brook's fresh reach), as a level per plan point (<see cref="IStillWater"/>, ADR 0046). The
        /// region's painted terrain registers it on enable and clears it on disable, beside
        /// <see cref="TidalTerrain"/>; its readers compose it with the tide through
        /// <see cref="StillWaterLevels.Compose"/>: <b>water = max(tide, still)</b>.
        ///
        /// <para><b>Never null.</b> Absent a registrant — every region without a still map, a bare scene,
        /// EditMode — this reads <see cref="EmptyStillWater.Instance"/>, no still water anywhere, and every
        /// composition returns the tide bit for bit. Assign null to clear it; the getter turns that back
        /// into the empty map, as <see cref="FishSchools"/> does.</para>
        ///
        /// <para><b>⚠ Assigning raises <see cref="StillWaterChanged"/></b>, for the one kind of consumer
        /// that cannot ask per query: the render, which publishes the still map as shader globals and must
        /// re-publish when the region's still water comes or goes.</para>
        /// FLAG lead-architect: new Core contract (the still-water seam, ADR 0046).
        /// </summary>
        public static IStillWater StillWater
        {
            get
            {
                IStillWater still = _stillWater;
                // Never `??` here, for FishSchools' reason: a producer that is a UnityEngine.Object reads
                // FAKE-null once destroyed, which `??` does not see. Ask the Unity way first.
                if (still is UnityEngine.Object producer && producer == null) return EmptyStillWater.Instance;
                return still != null ? still : EmptyStillWater.Instance;
            }
            set
            {
                // Reference equality, as TidalTerrain: the raise re-publishes the render's globals, so a
                // self-assignment must not re-raise.
                if (ReferenceEquals(_stillWater, value)) return;
                _stillWater = value;
                StillWaterChanged?.Invoke();
            }
        }

        private static IStillWater _stillWater;

        /// <summary>
        /// True when <paramref name="still"/> is the still water registered right now — the RAW slot, so a
        /// registrant can clear only its own registration on teardown. (Comparing against
        /// <see cref="StillWater"/> would compare against the getter's stand-in, not the slot.)
        /// </summary>
        public static bool IsRegisteredStillWater(IStillWater still)
            => still != null && ReferenceEquals(_stillWater, still);

        /// <summary>
        /// Raised whenever <see cref="StillWater"/> starts pointing at a different still water (including
        /// at null on teardown). For consumers that publish the still map rather than ask it per query —
        /// the water render's shader globals.
        ///
        /// <para><b>Subscribers must unsubscribe</b>; <see cref="Reset"/> does not clear the list, for
        /// <see cref="TidalTerrainChanged"/>'s reason.</para>
        /// </summary>
        public static event System.Action StillWaterChanged;

        /// <summary>
        /// The ON-FOOT PLAYER's transform — "where the person walking this world actually is". The
        /// <b>App</b> travel rig is the writer (<c>RegionTravelCoordinator</c> holds the persistent,
        /// DontDestroyOnLoad player and publishes it for that player's whole lifetime); <b>World</b>
        /// content that has to react to where the player is standing reads it here WITHOUT referencing
        /// App (rule 4) — the same Core-mediated indirection as <see cref="TidalTerrain"/>, pointing the
        /// other way.
        ///
        /// <para><b>Why this must be a relay and not a serialized reference.</b> A region scene is
        /// authored and SAVED long before the player it will host exists, and Unity does not serialize
        /// references across scenes at all — so region content physically cannot be wired to the
        /// persistent player at build time. A scene builder can only name a transform inside its own
        /// scene, which for a region is at best a dev stand-in that the travel path then destroys.
        /// Anything in a region that needs the player must therefore RESOLVE it at runtime, and this is
        /// where it resolves. (The defect that produced this seam: every <c>BuildingInterior</c> outside
        /// the start scene watched a stand-in that travel had destroyed, so no door in any region you
        /// sailed to ever opened.)</para>
        ///
        /// <para><b>⚠ The getter launders Unity's FAKE-NULL.</b> A destroyed transform compares equal to
        /// null through <c>UnityEngine.Object</c>'s overloaded <c>==</c> but is not a real null
        /// reference, so a <c>??</c>/<c>?.</c> at a call site would sail straight past it and throw
        /// <c>MissingReferenceException</c> — compile-clean, runtime-red. The Unity-aware check is done
        /// once, HERE, and a REAL null is handed back, so consumers may write a plain <c>!= null</c> and
        /// be right. (Same discipline as <see cref="FishSchools"/>/<see cref="RadarContacts"/>, which
        /// substitute an empty model; there is no sensible empty transform, so this one returns null.)</para>
        ///
        /// <para>OPTIONAL and NOT part of <see cref="Ready"/>: null in EditMode, in a bare art scene, and
        /// in a region scene played directly with no persistent core. Consumers must null-check, and
        /// "nobody published a player" must mean "carry on" — never a throw.</para>
        /// FLAG lead-architect: new Core contract (the travel-aware occupant seam).
        /// </summary>
        public static UnityEngine.Transform PlayerTransform
        {
            // ⚠️ `!= null` is UnityEngine.Object's overload doing the destroyed-object check; returning
            // the literal `null` is what converts a fake-null into a real one for every caller.
            get => _playerTransform != null ? _playerTransform : null;
            set => _playerTransform = value;
        }

        private static UnityEngine.Transform _playerTransform;

        /// <summary>
        /// <b>The player's hands</b> — what is being carried right now, published by the Player lane's
        /// <c>CarryHands</c> so any other lane can ask without referencing Player (rule 4).
        ///
        /// <para><b>Why a relay and not a reference.</b> The asker is <c>ClamDig</c>, in
        /// <c>HiddenHarbours.Fishing</c>, whose asmdef references Core and Economy and must never grow a
        /// Player reference. "Is the shovel in your hands?" is therefore a question that can only be asked
        /// through Core. Same shape and same discipline as <see cref="PlayerTransform"/>: the producer
        /// publishes itself on enable, and this is where every consumer resolves it.</para>
        ///
        /// <para><b>⚠ The getter launders Unity's FAKE-NULL, and it has to do it the awkward way.</b> The
        /// field is INTERFACE-typed, and an interface reference does not carry
        /// <c>UnityEngine.Object</c>'s overloaded <c>==</c> — so a destroyed <c>CarryHands</c> would read
        /// as a perfectly live <see cref="ICarrier"/> here and every consumer's <c>!= null</c> would pass
        /// on a corpse. The cast back to <c>UnityEngine.Object</c> is what re-enters the Unity-aware
        /// comparison. Consumers may then write a plain <c>!= null</c> and be right; better still, ask
        /// <see cref="CarriedItem.InHand"/>, which is the safe form stated once.</para>
        ///
        /// <para>OPTIONAL and NOT part of <see cref="Ready"/>: null in EditMode (a plain MonoBehaviour's
        /// <c>OnEnable</c> never fires there, so nothing publishes itself), in a bare art scene, and
        /// before the persistent core boots. "Nobody published a pair of hands" must mean "carry on" —
        /// never a throw. ⚠ Note the lifetime rule the persistent core imposes: the publisher clears this
        /// in <c>OnDestroy</c>, never <c>OnDisable</c>, because root-toggling IS how a region hop works
        /// and a service cleared on disable is a service wiped mid-crossing.</para>
        /// FLAG lead-architect: new Core contract (the carry seam — see <see cref="ICarriable"/>).
        /// </summary>
        public static ICarrier Hands
        {
            get => _hands is UnityEngine.Object o && o == null ? null : _hands;
            set => _hands = value;
        }

        private static ICarrier _hands;

        /// <summary>
        /// The WRITE side of the player's hands — where an on-foot catch source puts a landed clam or fish
        /// so it is in her hands rather than teleported into a container (the owner's ruling, 2026-08-13).
        /// Published by the same <c>CarryHands</c> that publishes <see cref="Hands"/>, with the same
        /// lifetime and the same fake-null laundering.
        ///
        /// <para><b>Separate from <see cref="Hands"/> on purpose</b> — see <see cref="ICatchHands"/>. That
        /// one is read by gates many times a second; this one is written to at the instant a catch lands.
        /// A gate should not be able to reach the thing that fills your hands.</para>
        ///
        /// <para>OPTIONAL and NOT part of <see cref="Ready"/>: null in EditMode and before the persistent
        /// core boots. <b>A null here must mean "land it in the hold, as before"</b>, never a dropped
        /// catch — every caller falls back, and that fallback is what keeps every boat path working
        /// unchanged.</para>
        /// FLAG lead-architect: new Core contract (the catch-in-hand seam).
        /// </summary>
        public static ICatchHands CatchHands
        {
            get => _catchHands is UnityEngine.Object o && o == null ? null : _catchHands;
            set => _catchHands = value;
        }

        private static ICatchHands _catchHands;

        /// <summary>
        /// <b>The paper shopping bag side of the player's hands</b> (buying at the shelf, slice 2): where a
        /// store's shelf puts a bagged good, and where his storage asks for the shopping to be put away.
        /// Published by the same <c>CarryHands</c> that publishes <see cref="Hands"/>, with the same lifetime
        /// and the same fake-null laundering. Null in EditMode and before the core boots: a shelf then puts
        /// the good straight into his supplies, as the counter always did.
        /// </summary>
        public static IShoppingBagHands BagHands
        {
            get => _bagHands is UnityEngine.Object o && o == null ? null : _bagHands;
            set => _bagHands = value;
        }

        private static IShoppingBagHands _bagHands;

        /// <summary>
        /// <b>The hold she carries on her own person</b> — the clam pail on her belt, published by the
        /// Player lane's <c>ClamBucket</c> so a catch source that cannot reference Player still knows
        /// where a landed thing goes when nothing nearer will take it.
        ///
        /// <para><b>Why this exists at all (2026-09-09).</b> A clam hole carried its pail as a
        /// <em>serialized reference to one GameObject</em>, and that reference is only as good as the
        /// scene that wrote it: a hole authored in a region she is not standing in, a hole spawned by a
        /// tool, a hole whose scene was rebuilt around a different core — any of those leaves the hole
        /// with no hold and the game saying <i>"you need a bucket"</i> to a fisher with a twenty-clam pail
        /// on her belt and <c>gear.bucket</c> in her save. The pail is a fact about HER, so it is asked of
        /// her, not of the hole.</para>
        ///
        /// <para><b>⚠ Same fake-null laundering as <see cref="Hands"/>, and for the same reason</b> — the
        /// field is interface-typed, so a destroyed <c>ClamBucket</c> would read as a live
        /// <see cref="IHold"/> and every consumer's <c>!= null</c> would pass on a corpse.</para>
        ///
        /// <para><b>Lifetime: published in <c>OnEnable</c>, released in <c>OnDestroy</c> — never
        /// <c>OnDisable</c></b>, because root-toggling IS how a region hop works and a service cleared on
        /// disable is a service wiped mid-crossing. That is the rule <see cref="CatchHands"/> already
        /// states; this slot obeys it.</para>
        ///
        /// <para>OPTIONAL and NOT part of <see cref="Ready"/>: null in EditMode (nothing fires
        /// <c>OnEnable</c> there), in a bare art scene, and before the persistent core boots. A null here
        /// must mean "fall back to whatever the caller was wired to", never a dropped catch.</para>
        /// FLAG lead-architect: new Core contract (the on-person hold seam).
        /// </summary>
        public static IHold PlayerHold
        {
            get => _playerHold is UnityEngine.Object o && o == null ? null : _playerHold;
            set => _playerHold = value;
        }

        private static IHold _playerHold;

        /// <summary>
        /// The stable id of the region the player is CURRENTLY in (e.g. <c>"region.st_peters"</c>) —
        /// the travel-aware read gameplay resolves per-region content against (which fish bite HERE,
        /// now). The <b>App</b> travel rig is the writer (the active region's anchor reports itself;
        /// a region hop re-points it); <b>gameplay</b> reads it at act-time (a cast, a dig) WITHOUT
        /// referencing the App module — the same Core-mediated indirection as
        /// <see cref="TidalTerrain"/> (rule 4). OPTIONAL and NOT part of <see cref="Ready"/>: null/empty
        /// before any region reports (EditMode, a test rig, pre-boot) — consumers then fall back to
        /// their own authored region id, so nothing breaks where travel isn't wired.
        /// FLAG lead-architect: new Core contract (this fix's travel-aware region seam).
        /// </summary>
        public static string CurrentRegionId { get; set; }

        /// <summary>
        /// WHICH WAY IN the player is taking — the key of the arrival point the passage they just took
        /// names in the region they are travelling TO, or null/empty for "the region's own default
        /// arrival".
        ///
        /// <para><b>Why this is a relay and not a reference.</b> A passage is authored in the region you
        /// LEAVE and the arrival point it lands at is a <c>Transform</c> in the region you ARRIVE in — a
        /// scene that may not even be loaded when the passage fires, so the two can never be wired
        /// together directly. The passage therefore names its arrival, and the destination's anchor
        /// resolves that name against its own authored table. The <b>World</b> passage is the writer and
        /// the <b>App</b> travel coordinator is the reader, neither module referencing the other — the
        /// same Core-mediated indirection as <see cref="CurrentRegionId"/> (rule 4).</para>
        ///
        /// <para><b>⚠ CONSUME-ONCE.</b> Read it with <see cref="ConsumePendingArrivalKey"/>, never with a
        /// bare get. A key left standing outlives the crossing that set it, and the next arrival — a
        /// re-activated region, a travel that took no passage at all — would silently land the player at
        /// somebody else's beach. The writer clears it too when its travel turns out to be a no-op.</para>
        /// FLAG lead-architect: new Core contract (the per-passage arrival seam).
        /// </summary>
        public static string PendingArrivalKey { get; set; }

        /// <summary>Take the pending arrival key and clear it in one step — see the consume-once note on
        /// <see cref="PendingArrivalKey"/>. Returns null when no passage named one.</summary>
        public static string ConsumePendingArrivalKey()
        {
            string key = PendingArrivalKey;
            PendingArrivalKey = null;
            return key;
        }

        /// <summary>
        /// The world rectangle the CURRENT region occupies — <c>RegionDef.WorldCenter</c> /
        /// <c>WorldSizeMeters</c>, the one authored extent the sea sprite, the flat backdrop, the
        /// shader's height bake and the displaced mesh all already read. Same writer and same
        /// lifetime as <see cref="CurrentRegionId"/>: the active region's anchor reports it on enable
        /// (which covers BOOT as well as a hop), and clears it on disable only if it still owns it.
        ///
        /// <para>Read by the camera's bounds clamp (<c>CameraFollow</c>), which lives on the
        /// PERSISTENT core and therefore cannot carry a baked rectangle of its own — it would be the
        /// start region's extent forever. OPTIONAL and NOT part of <see cref="Ready"/>: a zero-size
        /// rect is "no region has reported", under which the clamp is inert.</para>
        ///
        /// <para>⚠️ Deliberately NOT a second place to author an extent. Anything that needs the
        /// region's rectangle reads it from the <c>RegionDef</c> like everyone else; this is the
        /// travel-aware relay for consumers that outlive the region scene, nothing more.</para>
        /// FLAG lead-architect: new Core contract (sibling of the travel-aware region seam above).
        /// </summary>
        public static UnityEngine.Rect CurrentRegionBounds { get; set; }

        /// <summary>
        /// ⭐ <b>The shared world frame</b> (ADR 0057): where every built region sits in one world, so a
        /// crossing anywhere along a shared edge lands at the same world point. Built from data
        /// (<c>WorldMap</c> + each <c>RegionDef.WorldOrigin</c>) by the persistent travel rig.
        ///
        /// <para>OPTIONAL and NOT part of <see cref="Ready"/>: <b>null means no frame</b>, and every
        /// consumer then behaves exactly as before it existed (keyed passages, fixed arrivals) — which is
        /// what every fixture with made-up region ids still gets even when a frame is live, because only
        /// regions IN the frame are governed by it.</para>
        /// FLAG lead-architect: new Core contract.
        /// </summary>
        public static WorldFrame WorldFrame { get; set; }

        /// <summary>
        /// Where the player and the player's boat are (region + local pose) — see
        /// <see cref="IWorldWhereabouts"/>. The persistent travel rig registers itself; the save reads it.
        /// OPTIONAL: null when no rig is up. FLAG lead-architect: new Core contract (ADR 0057).
        /// </summary>
        public static IWorldWhereabouts Whereabouts { get; set; }

        /// <summary>How far (m) past a region's edge a mover must go before the crossing fires — the
        /// anti-bounce band (ADR 0057). Same <c>Config != null</c> contract as the other tunables.</summary>
        public static float RegionCrossingHysteresisMetres =>
            UnityEngine.Mathf.Max(0f, Config != null ? Config.RegionCrossingHysteresisMetres
                                                     : GameConfig.DefaultRegionCrossingHysteresisMetres);

        /// <summary>How far (m) inside a region's edge a driven vehicle's body is stopped.</summary>
        public static float VehicleRegionEdgeMetres =>
            UnityEngine.Mathf.Max(0f, Config != null ? Config.VehicleRegionEdgeMetres
                                                     : GameConfig.DefaultVehicleRegionEdgeMetres);

        /// <summary>How near (m) a shared edge a mover must come before the neighbour's scene starts
        /// loading in the background (PR 1223). 0 = no preload. Same <c>Config != null</c> contract.</summary>
        public static float RegionPreloadDistanceMetres =>
            UnityEngine.Mathf.Max(0f, Config != null ? Config.RegionPreloadDistanceMetres
                                                     : GameConfig.DefaultRegionPreloadDistanceMetres);

        /// <summary>The seam fade's timings (s), fade distances and drawn margins (m) and least approach speed (m/s), owner
        /// ruling on PR 1223. Same <c>Config != null</c> contract as the other tunables.</summary>
        public static float RegionSeamFadeOutSeconds => SeamTunable(c => c.RegionSeamFadeOutSeconds, GameConfig.DefaultRegionSeamFadeOutSeconds);
        public static float RegionSeamFadeInSeconds => SeamTunable(c => c.RegionSeamFadeInSeconds, GameConfig.DefaultRegionSeamFadeInSeconds);
        public static float RegionSeamMaxBlackSeconds => SeamTunable(c => c.RegionSeamMaxBlackSeconds, GameConfig.DefaultRegionSeamMaxBlackSeconds);
        public static float RegionSeamFootFadeDistanceMetres => SeamTunable(c => c.RegionSeamFootFadeDistanceMetres, GameConfig.DefaultRegionSeamFootFadeDistanceMetres);
        public static float RegionSeamFootDrawnMarginMetres => SeamTunable(c => c.RegionSeamFootDrawnMarginMetres, GameConfig.DefaultRegionSeamFootDrawnMarginMetres);
        public static float RegionSeamBoatFadeDistanceMetres => SeamTunable(c => c.RegionSeamBoatFadeDistanceMetres, GameConfig.DefaultRegionSeamBoatFadeDistanceMetres);
        public static float RegionSeamBoatDrawnMarginMetres => SeamTunable(c => c.RegionSeamBoatDrawnMarginMetres, GameConfig.DefaultRegionSeamBoatDrawnMarginMetres);
        public static float RegionSeamMinApproachSpeed => SeamTunable(c => c.RegionSeamMinApproachSpeed, GameConfig.DefaultRegionSeamMinApproachSpeed);
        public static float RegionSeamRearmMoverLengths => SeamTunable(c => c.RegionSeamRearmMoverLengths, GameConfig.DefaultRegionSeamRearmMoverLengths);
        public static float RegionSeamRearmMinMetres => SeamTunable(c => c.RegionSeamRearmMinMetres, GameConfig.DefaultRegionSeamRearmMinMetres);
        public static float RegionSeamReturnMoverLengths => SeamTunable(c => c.RegionSeamReturnMoverLengths, GameConfig.DefaultRegionSeamReturnMoverLengths);

        /// <summary>The preload's heading gate (m/s, s), release delay (s) and the teleport cap (m/s) on a
        /// mover's speed, PR 1223. Same <c>Config != null</c> contract.</summary>
        public static float RegionPreloadMinHeadingSpeed => SeamTunable(c => c.RegionPreloadMinHeadingSpeed, GameConfig.DefaultRegionPreloadMinHeadingSpeed);
        public static float RegionPreloadHeadingSeconds => SeamTunable(c => c.RegionPreloadHeadingSeconds, GameConfig.DefaultRegionPreloadHeadingSeconds);
        public static float RegionPreloadReleaseSeconds => SeamTunable(c => c.RegionPreloadReleaseSeconds, GameConfig.DefaultRegionPreloadReleaseSeconds);
        public static float RegionMoverMaxPlausibleSpeed => SeamTunable(c => c.RegionMoverMaxPlausibleSpeed, GameConfig.DefaultRegionMoverMaxPlausibleSpeed);

        static float SeamTunable(System.Func<GameConfig, float> read, float fallback) =>
            UnityEngine.Mathf.Max(0f, Config != null ? read(Config) : fallback);

        /// <summary>
        /// How black the screen is for a seam crossing RIGHT NOW (0 clear .. 1 black): written by the travel
        /// rig's seam fade (App), read by the one screen fade (UI), so the crossing reuses the existing cover
        /// without either module referencing the other (rule 4). A plain float, polled per frame: no event,
        /// no allocation. 0 whenever no seam crossing is under way.
        /// </summary>
        public static float SeamCoverAlpha { get; set; }

        /// <summary>
        /// TRUE while the ARRIVAL OPENING is running — from the moment <c>ArrivalOpening</c> leaves
        /// <c>Dormant</c> until it hands the player the boat, and false again the instant it is torn
        /// down. The <b>App</b> opening is the writer; the <b>Art</b> mood-grade director is the reader,
        /// so the intro can carry a stronger grade than play does
        /// (<c>JuiceSettings.GradeIntroStrength</c> vs <c>GradeStrength</c>) without either module
        /// referencing the other (rule 4).
        ///
        /// <para><b>A fact and not a scene name on purpose.</b> The opening runs inside the ordinary
        /// region scene, so a look that keyed off a scene STRING would still be on after the handover
        /// and on again on every re-entry. The writer sets it from the phase itself and clears it in
        /// <c>OnDisable</c>, so a torn-down opening cannot leave it standing.</para>
        ///
        /// <para>OPTIONAL and NOT part of <see cref="Ready"/>: false is "no opening is running", which
        /// is the truth in every test rig, in the editor and in ordinary play.</para>
        /// FLAG lead-architect: new Core contract (the opening-in-progress seam the grade reads).
        /// </summary>
        public static bool OpeningCinematicRunning { get; set; }

        /// <summary>
        /// The owner's tuning asset, wired once by <c>GameRoot</c>. OPTIONAL and deliberately NOT part
        /// of <see cref="Ready"/>: EditMode, a bare art scene and every test rig run without it, and
        /// each derived read below falls back to its own <c>Default</c>, so nothing breaks unwired.
        ///
        /// <para><b>Read the derived policies, not this.</b> Exposed because <c>GameRoot</c> must set
        /// it and the wave lane must reach it, but a consumer poking at arbitrary config blocks
        /// through a global is how a service locator turns into a bag of globals. New blocks get their
        /// own accessor, as <see cref="WaveField"/> did.</para>
        /// FLAG lead-architect: new Core contract (the ADR 0018 §(5) settings unification).
        /// </summary>
        public static GameConfig Config { get; set; }

        /// <summary>Pure calendar presentation. An unbound clock leaves every rig bare.</summary>
        public static bool Festive => Config != null && Clock != null &&
            Config.IsFestive(Clock.Season, Clock.DayOfSeason);

        /// <summary>The name limit, including the fallback for an unwired config.</summary>
        public static int PlayerNameMaxLength => Config != null
            ? System.Math.Max(1, Config.PlayerNameMaxLength) : GameConfig.DefaultPlayerNameMaxLength;

        /// <summary>How many traits a character picks (the owner's two), with the fallback for an unwired
        /// config. Never below zero.</summary>
        public static int TraitPicksPerCharacter => Config != null
            ? System.Math.Max(0, Config.TraitPicksPerCharacter) : GameConfig.DefaultTraitPicksPerCharacter;

        /// <summary>The hunger and tiredness numbers, with the fallback for an unwired config.</summary>
        public static NeedsSettings NeedsSettings => Config != null ? Config.Needs : NeedsSettings.Default;

        /// <summary>The body numbers (body slice 1), with the fallback for an unwired config.</summary>
        public static BodySettings BodySettings => Config != null ? Config.Body : BodySettings.Default;

        /// <summary>The strength and cardio numbers (body slice 2), with the fallback for an unwired config.</summary>
        public static StrengthSettings StrengthSettings => Config != null ? Config.Strength : StrengthSettings.Default;

        /// <summary>The crew and trip-limit rules (crew slice R2), with the fallback for an unwired config.</summary>
        public static CrewPolicy CrewPolicy => Config != null ? Config.Crew : CrewPolicy.Default;

        /// <summary>The cleanliness numbers, with the fallback for an unwired config (or a config asset
        /// written before the block existed, which deserializes it with no source rows).</summary>
        public static CleanlinessSettings CleanlinessSettings
            => Config != null && Config.Cleanliness.Sources != null ? Config.Cleanliness : CleanlinessSettings.Default;

        /// <summary>The kitchen numbers (kitchens slice 1), with the fallback for an unwired config.</summary>
        public static KitchenSettings KitchenSettings => Config != null ? Config.Kitchen : KitchenSettings.Default;

        /// <summary>
        /// Whether a fridge has power (kitchens slice 1). Never null: <see cref="AlwaysOnKitchenPower"/>
        /// until a power model answers (⚠ SEAM: main has none). Cleared by <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (kitchens).
        /// </summary>
        public static IKitchenPower KitchenPower
        {
            get => _kitchenPower ?? AlwaysOnKitchenPower.Instance;
            set => _kitchenPower = value;
        }

        private static IKitchenPower _kitchenPower;

        /// <summary>
        /// How fast a stored item spoils, by id (kitchens slice 1). Never null:
        /// <see cref="NothingSpoilsPerishability"/> until the food Defs land (⚠ SEAM: draft PR 1227) and
        /// assign a resolver. Cleared by <see cref="Reset"/>.
        /// FLAG lead-architect: new Core contract (kitchens).
        /// </summary>
        public static IFoodPerishability FoodPerishability
        {
            get => _foodPerishability ?? NothingSpoilsPerishability.Instance;
            set => _foodPerishability = value;
        }

        private static IFoodPerishability _foodPerishability;

        /// <summary>The needs' slow tick in in-game seconds (never below one game minute), with the
        /// fallback for an unwired config. The game clock calls <see cref="INeedsService.Tick"/> this often.</summary>
        public static double NeedsTickGameSeconds
            => System.Math.Max(1d, NeedsSettings.TickGameMinutes) * SecondsPerDay / (24d * 60d);

        public static UnityEngine.Color CreatorBackdropColor => Config != null ? Config.CreatorBackdropColor : NotebookInk.Paper;
        public static float CreatorFigureHeightFraction => Config != null
            ? UnityEngine.Mathf.Clamp(Config.CreatorFigureHeightFraction, 0.1f, 0.7f) : GameConfig.DefaultCreatorFigureHeightFraction;

        /// <summary>
        /// The ONE wind → wave-train derivation every consumer reads (ADR 0018 §(5)): the shader
        /// bridge, the hull rocking, the seakeeping forces, the wake, the buoys, the trap haul and the
        /// drift weed. Falls back to <see cref="WaveFieldSettings.Default"/> with no config wired.
        ///
        /// <para>⚠️ <c>Config != null</c>, never <c>?.</c> or <c>??</c> — <see cref="GameConfig"/> is a
        /// <c>UnityEngine.Object</c>, and the null-propagating operators bypass its overloaded
        /// <c>==</c>, so a DESTROYED asset would read as non-null and throw. Compile-clean,
        /// runtime-red.</para>
        ///
        /// <para>Resolved on every read rather than cached, so dragging a slider in the GameConfig
        /// inspector during play moves the sea live — which is exactly how the owner judges it.</para>
        /// </summary>
        public static WaveFieldSettings WaveField =>
            Config != null ? Config.WaveField : WaveFieldSettings.Default;

        /// <summary>The shared presentation smoother's tunables (ADR 0018 addendum), same contract as
        /// <see cref="WaveField"/>. The SIM path does not ease — it reads the pure <c>WaveMath</c> at
        /// game time — so this governs LOOK consumers only.</summary>
        public static WaveFieldAnimatorSettings WaveFieldAnimator =>
            Config != null ? Config.WaveFieldAnimator : WaveFieldAnimatorSettings.Default;

        /// <summary>The storm seakeeping-read policy (ADR 0018 B2.5), same contract as
        /// <see cref="WaveField"/> including the <c>Config != null</c> discipline and the
        /// resolved-per-read liveness (the owner drags the storm sliders in play and the hull answers
        /// on the next frame). LOOK-side only: it scales the visual rock and weights the visual ride;
        /// the B3 FORCE path (<see cref="GameConfig.Seakeeping"/>) is a separate, untouched policy.</summary>
        public static StormRockSettings StormRock =>
            Config != null ? Config.StormRock : StormRockSettings.Default;

        /// <summary>The HULL-WEIGHT policy (water fidelity PR 10 — the footprint the sea is read over
        /// and the natural period she answers it with), same contract as <see cref="WaveField"/>
        /// including the <c>Config != null</c> discipline (never <c>?.</c>/<c>??</c> — they defeat
        /// Unity's fake-null). Read by <c>BoatWaveMotion</c>'s ride; the storm block above stays the
        /// separate, untouched STORM policy and the two compose in one filter, never two.</summary>
        public static HullWeightSettings HullWeight =>
            Config != null ? Config.HullWeight : HullWeightSettings.Default;

        /// <summary>The GROUND-TACKLE policy (the rode, the swing circle, the firm limit, the drag creep),
        /// same contract as <see cref="WaveField"/> including the <c>Config != null</c> discipline (never
        /// <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>) and the resolved-per-read liveness, so
        /// dragging the anchor sliders in play changes the next tick's hold. Falls back to
        /// <see cref="AnchorSettings.Default"/> with no config wired, which is why an unwired test rig
        /// still anchors on a dinghy-class rode rather than on a zero one.</summary>
        public static AnchorSettings Anchor =>
            Config != null ? Config.Anchor : AnchorSettings.Default;

        /// <summary>The HULL-TRIM policy (the bow answers her speed — owner 2026-09-21; where the hump
        /// sits, and the limits and lag a hull that authors none inherits), same contract as
        /// <see cref="WaveField"/> including the <c>Config != null</c> discipline (never
        /// <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>) and the resolved-per-read liveness, so
        /// dragging the trim sliders in play moves the next tick's bow. Falls back to
        /// <see cref="HullTrimSettings.Default"/> with no config wired. Read by <c>BoatController</c>,
        /// which publishes the target its one drawer eases after.
        /// FLAG lead-architect: new Core accessor (the trim block, the WaveField pattern).</summary>
        public static HullTrimSettings HullTrim =>
            Config != null ? Config.HullTrim : HullTrimSettings.Default;

        /// <summary>The BOAT-LOAD policy (how what is aboard slows, steadies and sinks a hull), same
        /// contract as <see cref="HullTrim"/>: the <c>Config != null</c> discipline and resolved per
        /// read, so the sliders move the next tick. Falls back to <see cref="BoatLoadSettings.Default"/>
        /// with no config wired. Read by <c>BoatLoadAboard</c> and the mesh drawer (the flat sea's
        /// picture). ADR 0068.</summary>
        public static BoatLoadSettings BoatLoad =>
            Config != null ? Config.BoatLoad : BoatLoadSettings.Default;

        /// <summary>What a hard wind looks like (plants, boats at their lines, lamps and spray by the water), same
        /// contract as <see cref="BoatLoad"/>. Pictures only.</summary>
        public static GaleLookSettings GaleLook =>
            Config != null ? Config.GaleLook : GaleLookSettings.Default;

        /// <summary>How a sea breaks on what stands or floats in it, same contract as <see cref="BoatLoad"/>.
        /// Pictures only.</summary>
        public static SplashSettings Splash => Config != null ? Config.Splash : SplashSettings.Usual;

        /// <summary>The SEA-YAW policy (the wind and the sea turn a hull's head), same contract as
        /// <see cref="HullTrim"/>: the <c>Config != null</c> discipline and resolved per read, so the
        /// sliders move the next tick. Falls back to <see cref="SeaYawSettings.Default"/> with no config
        /// wired. Read by <c>BoatController</c>.
        /// FLAG lead-architect: new Core accessor (the HullTrim pattern).</summary>
        public static SeaYawSettings SeaYaw =>
            Config != null ? Config.SeaYaw : SeaYawSettings.Default;

        /// <summary>The LADDER-BOARDING policy (the tide gap at which a step aboard becomes a climb, and
        /// the measured rig geometry the climb runs on), same contract as <see cref="WaveField"/> —
        /// including the <c>Config != null</c> discipline (never <c>?.</c>/<c>??</c> on a
        /// <c>UnityEngine.Object</c>) and the resolved-per-read liveness, so dragging the threshold in
        /// Play changes the very next boarding. Falls back to
        /// <see cref="LadderBoardingSettings.Default"/> with no config wired, which is why an unwired test
        /// rig still climbs the rig's real geometry rather than a zeroed one.</summary>
        public static LadderBoardingSettings LadderBoarding =>
            Config != null ? Config.LadderBoarding : LadderBoardingSettings.Default;

        /// <summary>The DOCK-LINE policy (reach, slack, the throw, the haul-in), same contract as
        /// <see cref="Anchor"/>. Numbers from the config, the same for everybody: no player's state.</summary>
        public static DockLineSettings DockLines =>
            Config != null ? Config.DockLines.OrDefault() : DockLineSettings.Default;

        /// <summary>The FUEL curve — how thirst rises with throttle, with the catch aboard and with the
        /// sea (<c>fuel-and-refuelling.md</c> §9.6.1). Same contract as <see cref="Anchor"/>, including
        /// the <c>Config != null</c> discipline (never <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>)
        /// and the resolved-per-read liveness, so dragging BurnScale in Play re-prices the very next
        /// tick. Falls back to <see cref="FuelSettings.Default"/> with no config wired — which is why an
        /// unwired test rig burns the authored curve rather than a ZEROED one, and a zeroed one would
        /// mean fuel is free and nothing ever burns.</summary>
        public static FuelSettings Fuel =>
            Config != null ? Config.Fuel : FuelSettings.Default;

        /// <summary>The wind-fetch model's tunables (ADR 0027 #1), same contract as
        /// <see cref="WaveField"/> including the <c>Config != null</c> discipline. Read by BOTH the
        /// shader bridge (which publishes them as globals) and every sim consumer that samples the
        /// field, so the lee the player sees is the lee the hull feels — the one-settings-instance
        /// rule that makes that true by construction rather than by hand. Falls back to
        /// <see cref="WaveFetchSettings.Default"/>, which is OFF.</summary>
        public static WaveFetchSettings WaveFetch =>
            Config != null ? Config.WaveFetch : WaveFetchSettings.Default;

        /// <summary>Where a hull churns the water besides her trail (the whole hull makes foam), same
        /// contract as <see cref="WaveField"/> including the <c>Config != null</c> discipline. Drawn
        /// only: read by the foam injector, never by a boat.</summary>
        public static HullFoamSettings HullFoam =>
            Config != null ? Config.HullFoam : HullFoamSettings.Default;

        /// <summary>The waves hulls make (<see cref="HullWaveSettings"/>), same contract as
        /// <see cref="HullFoam"/> including the <c>Config != null</c> discipline. Drawn only.</summary>
        public static HullWaveSettings HullWaves =>
            Config != null ? Config.HullWaves : HullWaveSettings.Default;

        /// <summary>The one foam sheet's dials (<see cref="FoamSheetSettings"/>), same contract as
        /// <see cref="HullWaves"/>. Drawn only: read by the oar splash, never by a boat's motion.</summary>
        public static FoamSheetSettings FoamSheet =>
            Config != null ? Config.FoamSheet : FoamSheetSettings.Default;

        /// <summary>The BREAKING-WAVE model's tunables (ADR 0040), same contract as
        /// <see cref="WaveField"/> and <see cref="WaveFetch"/> including the <c>Config != null</c>
        /// discipline. Read by the shader bridge (which solves the contour and publishes it) and by the
        /// seakeeping side that takes the whitewater shove, so the surf the player sees is the surf the
        /// hull is pushed by — the one-settings-instance rule again. Falls back to
        /// <see cref="BreakerSettings.Default"/>, which is the textbook physics.</summary>
        public static BreakerSettings Breakers =>
            Config != null ? Config.Breakers : BreakerSettings.Default;

        /// <summary>The LIP SPRAY's master (ADR 0040 rev 3) — 0 silent, 1 the shipped burst, 2 twice it.
        /// Resolved from <see cref="GameConfig.SurfSprayIntensityOffset"/>, whose 0 is the shipped 1 (see
        /// there for why it is stored as an offset). With no config wired the answer is the shipped 1:
        /// the emitter is ON by ruling, and "no config" must not be a silent way to switch it off.</summary>
        public static float SurfSprayIntensity =>
            Config != null ? Config.SurfSprayIntensity : 1f;

        /// <summary>
        /// <b>How much of her own rock a boat's INTERIOR draw takes</b> — ADR 0038 proposal 1's comfort
        /// clamp, same contract as <see cref="WaveField"/> including the <c>Config != null</c> discipline
        /// (never <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>) and the resolved-per-read liveness,
        /// so dragging the slider in Play calms the cabin on the very next frame. Falls back to
        /// <see cref="GameConfig.DefaultInteriorRockScale"/>, which is the ruled 0.45 — an unwired test
        /// rig therefore draws the same cabin the shipped asset does.
        ///
        /// <para><b>Clamped here, once.</b> The field carries <c>[Range(0, 1)]</c>, which the inspector
        /// honours and a hand-edited YAML does not; clamping at the single read point means no consumer
        /// can be handed a 2 (the interior out-rocking the hull it lives in) or a −1 (rocking against
        /// her).</para>
        ///
        /// <para>⚠ <b>Visual only, and one draw wide.</b> Nothing on the sim side may read this: the
        /// hull's pose, her handling and the save are all computed as if it were 1 (rule 5). It exists
        /// because a cabin fills the frame in a way a deck does not — see
        /// <c>BoatInteriorPoseMath</c>, the only thing that should be consuming it.</para>
        /// </summary>
        public static float InteriorRockScale =>
            UnityEngine.Mathf.Clamp01(Config != null ? Config.InteriorRockScale
                                                     : GameConfig.DefaultInteriorRockScale);

        /// <summary>
        /// <b>How long a vehicle door takes to travel from shut to fully open</b>, in seconds — on
        /// the same contract as <see cref="InteriorRockScale"/>: the <c>Config != null</c> discipline
        /// (never <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>, which defeats Unity's
        /// fake-null), resolved per read so the owner feels a slider move in Play, and falling back
        /// to the shipped default so an unwired test rig works a door at the shipped pace rather
        /// than instantly.
        /// </summary>
        public static float VehicleDoorSweepSeconds =>
            UnityEngine.Mathf.Max(0.05f, Config != null ? Config.VehicleDoorSweepSeconds
                                                        : GameConfig.DefaultVehicleDoorSweepSeconds);

        /// <summary>
        /// <b>How long a trailer's landing gear takes to wind between down and up</b>, in seconds.
        /// Same contract as <see cref="VehicleDoorSweepSeconds"/>, and a separate number because a
        /// hand crank is not a door — the kit's coupling discipline (couple, then wind the legs up
        /// before rolling) leans on it taking time.
        /// </summary>
        public static float VehicleGearCrankSeconds =>
            UnityEngine.Mathf.Max(0.05f, Config != null ? Config.VehicleGearCrankSeconds
                                                        : GameConfig.DefaultVehicleGearCrankSeconds);

        /// <summary>
        /// <b>How long the walk up (or down) one storey takes</b>, in seconds — ADR 0036's climb, on the
        /// same contract as <see cref="InteriorRockScale"/>: the <c>Config != null</c> discipline (never
        /// <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>), resolved per read so the owner can feel a
        /// slider move in Play, and falling back to <see cref="GameConfig.DefaultStairClimbSeconds"/> so
        /// an unwired region scene or test rig climbs at the shipped pace rather than at zero.
        ///
        /// <para>Floored at 0, and 0 is meaningful: it is the instant swap the storey mechanism had
        /// before the climb existed. Negative is not — a hand-edited YAML must not be able to run the
        /// climb backwards.</para>
        /// </summary>
        public static float StairClimbSeconds =>
            UnityEngine.Mathf.Max(0f, Config != null ? Config.StairClimbSeconds
                                                     : GameConfig.DefaultStairClimbSeconds);

        /// <summary>
        /// The dominant train's amplitude factor resolved through live services: wind growth or
        /// independent swell shelter according to the dominant slot. With no sim it returns one.
        ///
        /// <para><b>Resolve this ONCE per consumer per tick</b> — at a hull's centre, not per probe.
        /// Each active march costs up to <see cref="WaveFetch.MarchSteps"/> terrain samples; the
        /// resolved factors are shared by the probes. ADR 0018 records this approximation.</para>
        /// </summary>
        public static float FetchEnvelopeAt(UnityEngine.Vector2 worldPos)
        {
            WaveFetchSample fetch = FetchAt(worldPos);
            WaveTrains trains;
            if (!SharedWaveField.TryGet(out trains))
            {
                var environment = Environment;
                if (environment == null || Clock == null) return 1f;
                var field = WaveField;
                var sample = environment.Sample();
                trains = environment is IWaveWindSource history
                    ? WaveMemory.TrainsAt(history, Clock.TotalSeconds, in field)
                    : WaveMath.TrainsFrom(sample.WindVector, sample.SeaState01, in field);
                trains = WithSwell(in trains, Clock.TotalSeconds, field.Gravity);
            }
            return fetch.ForTrain(trains.DominantIndex, trains.Dominant.Wavelength);
        }

        /// <summary>Shared march bearing: short-window wind, matching the drawn chop.</summary>
        public static UnityEngine.Vector2 FetchWindAt(IEnvironmentService environment, double time,
                                                       in WaveFieldSettings field)
            => environment is IWaveWindSource history
                ? WaveMemory.ShortWind(history, time, in field).Wind : environment.Sample().WindVector;

        /// <summary>Clear-reach fraction and data for each train; no allocation or saved state.</summary>
        public static WaveFetchSample FetchAt(UnityEngine.Vector2 worldPos)
        {
            WaveFetchSettings settings = WaveFetch;
            IEnvironmentService environment = Environment;
            IGameClock clock = Clock;
            if (environment == null || clock == null) return WaveFetchSample.Open;
            WaveFieldSettings field = WaveField;
            var wind = HiddenHarbours.Core.WaveFetch.At(worldPos, FetchWindAt(environment, clock.TotalSeconds, in field),
                environment.WaterLevelAt(clock.TotalSeconds), TidalTerrain, in settings);
            // THE SEA'S REACH (owner, 2026-11-19): a pool the tide has cut off rides no swell. The factor is a
            // pure function of the deterministic tide and the region's flooded sill (SeaReach); exactly 1,
            // and this sample unchanged, wherever no field is published.
            float reach = SeaReach.IsActive ? SeaReach.FactorAt(worldPos, environment.WaterLevelAt(clock.TotalSeconds)) : 1f;
            var climate = SwellClimate;
            if (climate == null) return wind.WithSeaReach(reach);
            var direction = SwellMath.Direction(climate.Climate, environment.WeatherSeeds, clock.TotalSeconds, SecondsPerDay);
            return wind.WithSwell(SwellMath.ShelterAt(worldPos, direction,
                environment.WaterLevelAt(clock.TotalSeconds), TidalTerrain, climate.Climate, SwellShelter))
                       .WithSeaReach(reach);
        }

        /// <summary>Which water the sea's swell reaches (cut-off pools stay still), same contract as
        /// <see cref="WaveField"/> including the <c>Config != null</c> discipline. Read by the water's
        /// sea-reach publisher; falls back to <see cref="SeaReachSettings.Default"/>.</summary>
        public static SeaReachSettings SeaReachConfig =>
            Config != null ? Config.SeaReach : SeaReachSettings.Default;

        /// <summary>
        /// The world's day length in REAL seconds — the owner's <see cref="GameConfig.SecondsPerDay"/>
        /// when a config is wired, else <see cref="GameConfig.DefaultSecondsPerDay"/>. Same contract as
        /// <see cref="WaveField"/>, including the <c>Config != null</c> discipline (never <c>?.</c>/<c>??</c>
        /// on a <c>UnityEngine.Object</c>).
        ///
        /// <para><b>Why this accessor exists (2026-08-01).</b> The day length is the denominator under
        /// every in-game-hour pace in the game, and two self-installing hosts — <c>MoonCycle</c> and
        /// <c>DayNightController</c> — each carried their own serialized <c>1200f</c> copy of it because
        /// Core did not expose one. The moment the owner's tide-pacing ruling moved the dial to 1800 those
        /// copies became a real defect rather than untidiness: the moon's phase would advance 1.5× faster
        /// than the tide's spring/neap envelope, so the FULL MOON ON A SPRING TIDE alignment
        /// (vision-and-pillars §5.5, proved by <c>MoonMath.Phase01</c>) would drift apart within the first
        /// in-game week. One dial, one reader.</para>
        /// FLAG lead-architect: new Core contract (the clock-pace seam).
        /// </summary>
        public static float SecondsPerDay =>
            Config != null ? Config.SecondsPerDay : GameConfig.DefaultSecondsPerDay;

        /// <summary>The lunar month in in-game DAYS — the other half of the moon/tide alignment, same
        /// contract as <see cref="SecondsPerDay"/>. The tide's envelope reads
        /// <see cref="GameConfig.LunarMonthDays"/> directly; every VISUAL moon consumer reads it here, so
        /// the two can never be tuned apart.</summary>
        public static float LunarMonthDays =>
            Config != null ? Config.LunarMonthDays : GameConfig.DefaultLunarMonthDays;

        /// <summary>
        /// How long a fish may be and still ride ONE hand (metres) — the hand-slot size rule's threshold.
        /// Same contract as <see cref="SecondsPerDay"/>, including the <c>Config != null</c> discipline
        /// (never <c>?.</c>/<c>??</c> on a <see cref="Object"/>), and resolved per read so the owner can
        /// drag the dial in play and feel where the cradle starts.
        /// </summary>
        public static float MaxOneHandFishLengthMeters =>
            Config != null ? Config.MaxOneHandFishLengthMeters
                           : GameConfig.DefaultMaxOneHandFishLengthMeters;

        /// <summary>The weight → length law's coefficient (see <see cref="CatchSize"/>), same contract as
        /// <see cref="MaxOneHandFishLengthMeters"/>. The two are read together and must stay in the same
        /// units, which is why neither is a literal at a call site.</summary>
        public static float FishLengthPerKgCubeRootMeters =>
            Config != null ? Config.FishLengthPerKgCubeRootMeters
                           : GameConfig.DefaultFishLengthPerKgCubeRootMeters;

        /// <summary>The readability floor on a fish's DRAWN length, sprite px (see
        /// <see cref="GameConfig.MinDrawnFishLengthPx"/>), same contract as
        /// <see cref="MaxOneHandFishLengthMeters"/>: the config's value, or the default with none.</summary>
        public static float MinDrawnFishLengthPx =>
            Config != null ? Config.MinDrawnFishLengthPx : GameConfig.DefaultMinDrawnFishLengthPx;

        /// <summary>The longest held fish drawing that gets the contrast line, sprite px (see
        /// <see cref="GameConfig.HeldFishKeylineMaxLengthPx"/>): the config's value, or the default with none.</summary>
        public static float HeldFishKeylineMaxLengthPx =>
            Config != null ? Config.HeldFishKeylineMaxLengthPx : GameConfig.DefaultHeldFishKeylineMaxLengthPx;

        /// <summary>How dark the contrast line is (see <see cref="GameConfig.HeldFishKeylineShade"/>).</summary>
        public static float HeldFishKeylineShade =>
            Config != null ? Config.HeldFishKeylineShade : GameConfig.DefaultHeldFishKeylineShade;

        /// <summary>Where the contrast line is drawn, sprite px (see
        /// <see cref="GameConfig.HeldFishKeylineOffsetsPx"/>). Read once when a fish is put in his hands, never
        /// per frame, so the default's fresh array is no per-frame allocation.</summary>
        public static UnityEngine.Vector2[] HeldFishKeylineOffsetsPx =>
            Config != null && Config.HeldFishKeylineOffsetsPx != null
                ? Config.HeldFishKeylineOffsetsPx
                : GameConfig.DefaultHeldFishKeylineOffsetsPx();

        /// <summary>The tide table's owner tunables (VS-06) — how far the almanac page looks ahead and
        /// how finely it hunts each turn. Same contract as <see cref="WaveField"/>, including the
        /// <c>Config != null</c> discipline (never <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>).
        /// Falls back to <see cref="TideTableSettings.Default"/>, which reproduces the step sizes the
        /// HUD gauge and the editor tool already used.</summary>
        public static TideTableSettings TideTable =>
            Config != null ? Config.TideTable : TideTableSettings.Default;

        /// <summary>The notched helm throttle's tunables (ADR 0025 — detent counts, hold-to-repeat,
        /// the neutral snap window). Same contract as <see cref="WaveField"/>, including the
        /// <c>Config != null</c> discipline (never <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>).
        /// Read by the Boats input layer AND the UI overlay so a detent means the same thing to a
        /// key, a gamepad button and a mouse drag.</summary>
        public static HelmThrottleSettings HelmThrottle =>
            Config != null ? Config.HelmThrottle : HelmThrottleSettings.Default;

        /// <summary>The helm instrument overlay's tunables (ADR 0025 S1 — card placement, the
        /// click-to-focus enlargement, pointer radii). Same contract as <see cref="WaveField"/>,
        /// including the <c>Config != null</c> discipline.</summary>
        public static HelmOverlaySettings HelmOverlay =>
            Config != null ? Config.HelmOverlay : HelmOverlaySettings.Default;

        /// <summary>The depth sounder's tunables (ADR 0025 S2 — sounding cadence, the shallow-alarm
        /// defaults and travel, the flash rate, the card's placement, and the placeholder water
        /// temperature). Same contract as <see cref="WaveField"/>, including the <c>Config != null</c>
        /// discipline (never <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>). Read by BOTH the Boats
        /// relay (which takes the sounding) and the UI card (which draws it), so the instrument's
        /// behaviour and its picture can never be tuned apart.</summary>
        public static DepthSounderSettings DepthSounder =>
            Config != null ? Config.DepthSounder : DepthSounderSettings.Default;

        /// <summary>The fish finder's tunables (ADR 0025 S3 — the sonar upgrade). Same contract as
        /// <see cref="WaveField"/>, including the <c>Config != null</c> discipline (never <c>?.</c>/<c>??</c>
        /// on a <c>UnityEngine.Object</c>). Read by the UI card that draws the scale AND by the save
        /// migration's default (through <see cref="FishFinderSettings.Default"/>, which stays asset-free),
        /// so a fresh finder and a healed old save can never disagree about the range.</summary>
        public static FishFinderSettings FishFinder =>
            Config != null ? Config.FishFinder : FishFinderSettings.Default;

        /// <summary>The chartplotter's tunables (ADR 0025 S6 — nav-data caps, track spacing, the range
        /// ladder). Same contract as <see cref="WaveField"/>, including the <c>Config != null</c>
        /// discipline. Read by the track recorder AND by the glass, so what the save is allowed to hold
        /// and what the chart is allowed to show can never disagree.</summary>
        public static ChartplotterSettings Chartplotter =>
            Config != null ? Config.Chartplotter : ChartplotterSettings.Default;

        /// <summary>The radar's tunables (ADR 0025 S5 — the range ladder, gain, sea clutter, and the
        /// coastline scan's budget). Same contract as <see cref="WaveField"/>, including the
        /// <c>Config != null</c> discipline. Read by the glass AND by the land-echo scan, so what the
        /// scope shows and how far it looks for the coast can never disagree.</summary>
        public static RadarSettings Radar =>
            Config != null ? Config.Radar : RadarSettings.Default;

        /// <summary>The grabbable steering wheel's spin-feel tunables (ADR 0025 S2a — lock-to-lock
        /// turns, coast friction, self-centre, rim-grab pad). Same contract as
        /// <see cref="WaveField"/>, including the <c>Config != null</c> discipline.</summary>
        public static HelmWheelSettings HelmWheel =>
            Config != null ? Config.HelmWheel : HelmWheelSettings.Default;

        /// <summary>The autopilot's heading-hold tunables (gains, helm limits, hand-back limits). Same
        /// contract as <see cref="WaveField"/>, including the <c>Config != null</c> discipline.</summary>
        public static HelmAutopilotSettings HelmAutopilot =>
            Config != null ? Config.HelmAutopilot : HelmAutopilotSettings.Default;

        /// <summary>The mesh fleet's keyline gate (ADR 0031 — the keyline retirement): does the
        /// fullscreen resolve still flood the legacy 1 px outline around every mesh hull? Same contract
        /// as <see cref="WaveField"/>, including the <c>Config != null</c> discipline (never
        /// <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>). Falls back to
        /// <see cref="GameConfig.DefaultHullKeylineFlood"/> — <b>OFF, the retired-outline style</b> — so
        /// an unwired scene ships the new look, never the legacy one. Read per camera per frame by
        /// <c>IsoFacetHullFeature</c>; the GPU oracle fixtures force it ON through this same dial so the
        /// resolve's rig-verbatim claim stays pinned (ADR 0022 phase 3 / ADR 0031).
        /// FLAG lead-architect: new Core contract (the ADR 0031 world-art style seam).</summary>
        public static bool HullKeylineFlood =>
            Config != null ? Config.HullKeylineFlood : GameConfig.DefaultHullKeylineFlood;

        /// <summary>The ground's underwater clip (W4-4a): does the terrain skip its shading where the
        /// displaced sea covers it opaquely this frame? Same contract as <see cref="HullKeylineFlood"/>,
        /// including the <c>Config != null</c> discipline. Falls back to
        /// <see cref="GameConfig.DefaultTerrainUnderwaterClip"/> — <b>OFF</b> — so an unwired scene draws
        /// the ground everywhere, as before. Read per camera per frame by <c>IsoFacetHullFeature</c>.
        /// FLAG lead-architect: new Core contract (the W4-4 shallows-floor seam).</summary>
        public static bool TerrainUnderwaterClip =>
            Config != null ? Config.TerrainUnderwaterClip : GameConfig.DefaultTerrainUnderwaterClip;

        /// <summary>The props under the water (W4-4c): does the sea draw a shore plant wholly under the
        /// live water through its own column, over the floor? Same contract as
        /// <see cref="TerrainUnderwaterClip"/>, including the <c>Config != null</c> discipline. Falls back
        /// to <see cref="GameConfig.DefaultShallowsSubmergedProps"/> — <b>OFF</b> — so an unwired scene
        /// draws the plants as before. Read per camera per frame by <c>IsoFacetHullFeature</c> and on the
        /// tide tick by <c>ShorePlantTideView</c>.</summary>
        public static bool ShallowsSubmergedProps =>
            Config != null ? Config.ShallowsSubmergedProps : GameConfig.DefaultShallowsSubmergedProps;

        /// <summary>How many facet ids the Art registry holds back for the players' figures ashore
        /// (ADR 0056). Same contract as <see cref="HullKeylineFlood"/>, including the
        /// <c>Config != null</c> discipline; clamped to the inspector's range so a hand-edited asset
        /// cannot starve the fleet. Falls back to <see cref="GameConfig.DefaultPlayerFigureIdReserve"/>.
        /// Read ONCE per domain, when the registry builds its pool.
        /// FLAG lead-architect: new Core contract (the facet-id budget seam).</summary>
        public static int PlayerFigureIdReserve =>
            Config != null
                ? UnityEngine.Mathf.Clamp(Config.PlayerFigureIdReserve, 0, GameConfig.MaxPlayerFigureIdReserve)
                : GameConfig.DefaultPlayerFigureIdReserve;

        /// <summary>Boat reflections drawn from the hull's own meshes. Falls back to the SHIPPED default
        /// (<see cref="GameConfig.DefaultHullMeshReflections"/>, on) with no config wired.</summary>
        public static bool HullMeshReflections =>
            Config != null ? Config.HullMeshReflections : GameConfig.DefaultHullMeshReflections;
        public static int HullReflectionResolutionDivisor =>
            Config != null && Config.HullReflectionResolutionDivisor == 2 ? 2 : 1;
        public static int HullReflectionMaxHulls =>
            Config != null ? UnityEngine.Mathf.Max(1, Config.HullReflectionMaxHulls)
                : GameConfig.DefaultHullReflectionMaxHulls;
        public static int HullReflectionMaxPackets =>
            Config != null ? UnityEngine.Mathf.Max(1, Config.HullReflectionMaxPackets)
                : GameConfig.DefaultHullReflectionMaxPackets;
        public static int HullReflectionMaxTriangles =>
            Config != null ? UnityEngine.Mathf.Max(1, Config.HullReflectionMaxTriangles)
                : GameConfig.DefaultHullReflectionMaxTriangles;
        public static float HullReflectionFadeStartMeters =>
            Config != null ? UnityEngine.Mathf.Max(0f, Config.HullReflectionFadeStartMeters)
                : GameConfig.DefaultHullReflectionFadeStartMeters;
        public static float HullReflectionFadeMeters =>
            Config != null ? UnityEngine.Mathf.Max(0f, Config.HullReflectionFadeMeters)
                : GameConfig.DefaultHullReflectionFadeMeters;
        public static float HullReflectionStreakPixels =>
            Config != null ? UnityEngine.Mathf.Max(0f, Config.HullReflectionStreakPixels)
                : GameConfig.DefaultHullReflectionStreakPixels;
        public static float HullReflectionEndCutPixels =>
            Config != null ? UnityEngine.Mathf.Max(0f, Config.HullReflectionEndCutPixels)
                : GameConfig.DefaultHullReflectionEndCutPixels;
        public static float HullReflectionEndThinPixels =>
            Config != null ? UnityEngine.Mathf.Max(0f, Config.HullReflectionEndThinPixels)
                : GameConfig.DefaultHullReflectionEndThinPixels;
        public static float HullReflectionEndMinRunPixels =>
            Config != null ? UnityEngine.Mathf.Max(0f, Config.HullReflectionEndMinRunPixels)
                : GameConfig.DefaultHullReflectionEndMinRunPixels;
        /// <summary>The calm mirror's dial, clamped to 0..1 (<see cref="GameConfig.WaterMirrorStrength"/>);
        /// the ship default (0.6) with no config.</summary>
        public static float WaterMirrorStrength =>
            Config != null ? UnityEngine.Mathf.Clamp01(Config.WaterMirrorStrength)
                : GameConfig.DefaultWaterMirrorStrength;
        public static WaterMirrorSettings WaterMirror =>
            Config != null ? Config.WaterMirror : WaterMirrorSettings.Default;

        /// <summary>Do rig 9 figures blink (character PR 2a)? Same contract as
        /// <see cref="HullKeylineFlood"/>, including the <c>Config != null</c> discipline. Falls back
        /// to <see cref="GameConfig.DefaultCharacterBlink"/> (ON). Read every pose by the figure
        /// presenters. Presentation only: no sim system reads it or the blink's seed.</summary>
        public static bool CharacterBlink =>
            Config != null ? Config.CharacterBlink : GameConfig.DefaultCharacterBlink;

        /// <summary>Do figures turn their neck and head toward what they look at? Falls back to
        /// <see cref="GameConfig.DefaultCharacterHeadLook"/> (ON). Read every pose.</summary>
        public static bool CharacterHeadLook =>
            Config != null ? Config.CharacterHeadLook : GameConfig.DefaultCharacterHeadLook;

        /// <summary>Do the open eyes finish a look the head leaves undone? Falls back to
        /// <see cref="GameConfig.DefaultCharacterEyeLook"/> (ON). Read every pose.</summary>
        public static bool CharacterEyeLook =>
            Config != null ? Config.CharacterEyeLook : GameConfig.DefaultCharacterEyeLook;

        /// <summary>How near, in the figure's metres on its own ground, a look target must be. Falls
        /// back to <see cref="GameConfig.DefaultCharacterLookRadiusMetres"/>.</summary>
        public static float CharacterLookRadiusMetres =>
            Config != null ? Config.CharacterLookRadiusMetres : GameConfig.DefaultCharacterLookRadiusMetres;

        /// <summary>How high above a target's feet a figure aims, in the figure's metres. Falls back
        /// to <see cref="GameConfig.DefaultCharacterLookTargetHeightMetres"/>.</summary>
        public static float CharacterLookTargetHeightMetres =>
            Config != null ? Config.CharacterLookTargetHeightMetres
                           : GameConfig.DefaultCharacterLookTargetHeightMetres;

        /// <summary>Are rig 9 figures inked by the rig's own rules (the keyline ring on empty pixels
        /// and the one-tone depth edge)? Falls back to <see cref="GameConfig.DefaultMeshFigureKeyline"/>
        /// (ON). Read every frame by the figure renderer; OFF is the hull's rules, as before PR 2a.
        /// FLAG lead-architect: new Core contract (the figure-ink seam, beside ADR 0031's).</summary>
        public static bool MeshFigureKeyline =>
            Config != null ? Config.MeshFigureKeyline : GameConfig.DefaultMeshFigureKeyline;

        /// <summary>Are the mesh figures drawn at the art's own pixel size (the figure pixel look,
        /// route 1)? Falls back to <see cref="GameConfig.DefaultFigurePixelTarget"/> (ON). Read every
        /// frame by the figure renderers and the hull feature; OFF is the picture before the look,
        /// byte for byte.
        /// FLAG lead-architect: new Core contract (the figure pixel look's switch).</summary>
        public static bool FigurePixelTarget =>
            Config != null ? Config.FigurePixelTarget : GameConfig.DefaultFigurePixelTarget;

        /// <summary>How many facings a figure turns through while the pixel look is ON; 0 is smooth.
        /// Never below 0. Falls back to <see cref="GameConfig.DefaultFigureHeadingSteps"/> (0, the
        /// owner's D2 of 10-15). Read through <see cref="FigureHeadingDial.LiveSteps"/>.
        /// FLAG lead-architect: new Core contract (the figure heading dial).</summary>
        public static int FigureHeadingSteps =>
            System.Math.Max(0, Config != null ? Config.FigureHeadingSteps : GameConfig.DefaultFigureHeadingSteps);

        /// <summary>The boat-glow passthrough (owner's ruling, 2026-09-03 — "the glows should be
        /// constrained to their space, if its interior it should be confined to the cabin with the glow
        /// only coming through the windows"): does the fleet still wear yesterday's discs? Same contract
        /// as <see cref="WaveField"/>, including the <c>Config != null</c> discipline (never
        /// <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c> — Unity's fake-null defeats both). Falls
        /// back to <see cref="GameConfig.DefaultBoatLegacyCabinGlow"/> — <b>OFF, the confined look</b>
        /// — so an unwired scene ships the ruling, never the picture it replaced. Read by
        /// <c>BoatLamps</c> and <c>BoatWindowGlow</c> when they build; the A/B plates force it ON
        /// through this same dial, so the "yesterday, exactly" arm is the shipped code path rather than
        /// a fork of it.
        /// FLAG lead-architect: new Core contract (the boat-glow confinement seam).</summary>
        public static bool BoatLegacyCabinGlow =>
            Config != null ? Config.BoatLegacyCabinGlow : GameConfig.DefaultBoatLegacyCabinGlow;

        /// <summary>Is the RENDERED position of the camera and of every mesh vehicle rounded onto the
        /// current framing's whole-pixel grid (owner playtest 2026-08-23)? Same contract as
        /// <see cref="WaveField"/>, including the <c>Config != null</c> discipline (never
        /// <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c> — Unity's fake-null defeats both). Falls
        /// back to <see cref="GameConfig.DefaultPixelGridSnap"/> — <b>ON</b> — so an unwired scene
        /// ships the pixel discipline rather than the sub-pixel softness it exists to cure.
        /// Presentation only: no sim system reads it, and nothing it gates touches a simulated body.
        /// FLAG lead-architect: new Core contract (the pixel-grid seam).</summary>
        public static bool PixelGridSnap =>
            Config != null ? Config.PixelGridSnap : GameConfig.DefaultPixelGridSnap;

        /// <summary>
        /// <b>How much world one RENDERED screen pixel covers, right now</b> — the grid
        /// <see cref="PixelGrid"/> rounds onto. Published by the follow-cam whenever it re-frames
        /// (<c>CameraFollow.ApplyFramingHard</c>), because the grid is a property of the framing
        /// currently shown and of nothing else: <c>1/(ppu·step)</c> on an integer upscale,
        /// <c>(−step)/ppu</c> on an integer downscale — <c>CameraZoomPolicy</c>'s own ladder.
        ///
        /// <para>OPTIONAL and NOT part of <see cref="Ready"/>, exactly like
        /// <see cref="CurrentRegionBounds"/>: <b>0 means no camera has reported</b>, under which every
        /// snap is inert and positions stay the raw floats they were. An EditMode fixture, a bare art
        /// scene and every test rig therefore render byte-for-byte as they did before this existed.</para>
        ///
        /// <para>⚠️ Deliberately NOT a second place to author a zoom. The ladder is
        /// <c>CameraZoomPolicy</c>'s; this is the relay for consumers that cannot reference App
        /// (Vehicles, Art — rule 4), nothing more.</para>
        /// FLAG lead-architect: new Core contract (sibling of the region-bounds relay above).
        /// </summary>
        public static float WorldUnitsPerRenderedPixel { get; set; }

        /// <summary>Does the fisher read through foliage that draws in front of her (owner ruling,
        /// 2026-08-16)? Same contract as <see cref="WaveField"/>, including the <c>Config != null</c>
        /// discipline (never <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c> — Unity's fake-null
        /// defeats both). Falls back to <see cref="GameConfig.DefaultFoliageSilhouette"/> — <b>ON</b> —
        /// so an unwired scene ships the look the density pass was designed around, never the one where
        /// deep woods can swallow her. Read per camera per frame by <c>FoliageSilhouetteGate.Apply</c>.
        /// FLAG lead-architect: new Core contract (the foliage-silhouette seam).</summary>
        public static bool FoliageSilhouetteEnabled =>
            Config != null ? Config.FoliageSilhouette : GameConfig.DefaultFoliageSilhouette;

        /// <summary>The colour a covered foliage pixel moves toward. Same contract and same fallback
        /// discipline as <see cref="FoliageSilhouetteEnabled"/>.</summary>
        public static UnityEngine.Color FoliageSilhouetteTint =>
            Config != null ? Config.FoliageSilhouetteTint : GameConfig.DefaultFoliageSilhouetteTint;

        /// <summary>How far toward the tint a covered foliage pixel moves, 0..1. <b>0 is the OFF state
        /// as well as the amount</b> — the foliage shader branches on it and skips its texture read
        /// entirely — so this is the dial that makes the feature genuinely free when it is down, not
        /// merely invisible. Same contract and same fallback discipline as
        /// <see cref="FoliageSilhouetteEnabled"/>.</summary>
        public static float FoliageSilhouetteStrength =>
            Config != null ? Config.FoliageSilhouetteStrength
                           : GameConfig.DefaultFoliageSilhouetteStrength;

        /// <summary>The calendar's season length in days, never below 1. Same contract as
        /// <see cref="SecondsPerDay"/>, including the <c>Config != null</c> discipline (never
        /// <c>?.</c>/<c>??</c> on a <c>UnityEngine.Object</c>). Falls back to
        /// <see cref="GameConfig.DefaultDaysPerSeason"/>.</summary>
        public static int DaysPerSeason =>
            System.Math.Max(1, Config != null ? Config.DaysPerSeason : GameConfig.DefaultDaysPerSeason);

        /// <summary>The tree-snow calendar (<see cref="FoliageSnowMath"/>): the day the first snow settles,
        /// how long the cover builds, when the melt starts and how long it runs. Same contract as
        /// <see cref="WaveField"/>, including the <c>Config != null</c> discipline. Falls back to
        /// <see cref="FoliageSnowSettings.Default"/>, the proposed shape, so an unwired scene still
        /// snows on the same days the shipped asset does.</summary>
        public static FoliageSnowSettings FoliageSnow =>
            Config != null ? Config.FoliageSnow : FoliageSnowSettings.Default;

        public static DailySnow SnowFor(Season season, int day, int year)
            => FoliageSnowMath.ForDay(Environment?.WorldSeed ?? 0, year, season, day, DaysPerSeason, FoliageSnow);

        public static DailySnow SnowToday => Clock == null ? default : SnowFor(Clock.Season, Clock.DayOfSeason, Clock.Year);

        /// <summary>
        /// Rebuilds a <see cref="CatchItem"/> from a stable species id — the save-restore's species
        /// resolver (M1 §7.3: the save carries the reference, the Def's stats re-cache at load).
        /// Registered by the Fishing module's registrar bootstrap; OPTIONAL and NOT part of
        /// <see cref="Ready"/> (null in EditMode / a stripped build) — consumers skip unresolvable
        /// records rather than throwing.
        /// FLAG lead-architect: new Core contract (the hold-persistence species seam, M1 §7.3).
        /// </summary>
        public static ICatchItemFactory CatchFactory { get; set; }

        /// <summary>
        /// WHAT THE NPC FLEET LANDS, day by day (<see cref="INpcFleetLandings"/>, plan slice S7). Published by
        /// the Fishing module from its NPC pot days; read by the Economy module's market, which dips the Nine
        /// Mile Creek price after a big landing day. <b>Never null</b>: absent a publisher it reads as
        /// <see cref="EmptyNpcFleetLandings"/>, under which no boat lands anything and no price moves.
        /// Cleared by <see cref="Reset"/>. Recomputed, never saved.
        /// FLAG lead-architect: new Core contract (NPC landings into the market).
        /// </summary>
        public static INpcFleetLandings NpcFleetLandings
        {
            get => _npcFleetLandings ?? EmptyNpcFleetLandings.Instance;
            set => _npcFleetLandings = value;
        }

        private static INpcFleetLandings _npcFleetLandings;

        /// <summary>The NPC-landings market tuning (<see cref="GameConfig.NpcLandingMarket"/>), or its
        /// shipped default with no config.</summary>
        public static NpcLandingMarketSettings NpcLandingMarket =>
            Config != null ? Config.NpcLandingMarket : NpcLandingMarketSettings.Default;

        /// <summary>
        /// The player's four bus volumes (M1 §7.8's settings sheet). Registered by the self-installing
        /// <c>AudioDirector</c>, which owns the faders; read/written by the settings UI, which references
        /// only Core and therefore cannot reach the Audio module directly (rule 4). OPTIONAL and NOT part
        /// of <see cref="Ready"/> — null in EditMode and before the director installs, so the sheet shows
        /// its rows disabled rather than pretending to move a mix that isn't there.
        /// FLAG lead-architect: new Core contract (the shell's audio seam).
        /// </summary>
        public static IAudioMix AudioMix { get; set; }

        public static bool Ready => Clock != null && Environment != null;

        /// <summary>Clear references (scene teardown / tests).</summary>
        public static void Reset()
        {
            SleepFlow.Reset();   // nobody in bed, no chooser: the next session presents its own
            Clock = null;
            Environment = null;
            Wallet = null;
            Licenses = null;
            ActiveBoat = null;
            Helm.Reset();                // both faces at once — one arbiter, one grant
            FishSchools = null;          // → EmptyFishSchools.Instance; this property is never null
            FishBehaviour = null;        // → EmptyFishBehaviourFacts.Instance; likewise never null
            ShoreCatch = null;           // → EmptyShoreCatchFacts.Instance; likewise never null
            FishSizes = null;            // nullable by contract: no size word without a registry
            FishConservation = null;     // nullable by contract: nothing refused without a registry
            GiftableFacts = null;        // nullable by contract: the giver falls back to its kind default
            RadarContacts = null;        // → EmptyRadarSea.Instance; likewise never null
            BirdPresence = null;         // → EmptyBirdPresence.Instance; likewise never null
            WildlifePresences.Reset();   // the seal haul-outs re-register when their region loads
            Save = null;
            Appearance = null;           // → a fresh default on next read; drops any open preview
            Traits = null;               // → a fresh default on next read; drops its catalog and cache
            RodSkills = null;            // → a fresh default on next read; every skill back to zero
            RodFittings = null;          // → a fresh default on next read; every rod on its default parts
            Needs = null;                // → a fresh default on next read; drops its stage baseline
            Body = null;                 // → a fresh default on next read
            Messes = null;               // → a fresh default on next read
            PlayerStrength = null;       // → the body, or the neutral reading
            CarriedLoad = null;          // → NoCarriedLoad.Instance (nothing carried)
            Cleanliness = null;          // → a fresh default on next read; drops its station catalog
            Clothing = null;             // → a fresh default on next read; every wardrobe starts empty
            KitchenPower = null;       // → AlwaysOnKitchenPower.Instance; this property is never null
            FoodPerishability = null;    // → NothingSpoilsPerishability.Instance; likewise never null
            KitchenStorageCatalog.Clear();
            Farm = null;                 // → a fresh default on next read; drops its catalog and baseline
            Cooking = null;              // drops the runner; the save's cook rows stay with the save
            Food = null;                 // → a fresh default on next read; drops its loaded food book
            Relationships = null;        // → a fresh default on next read; reseeds from the shipped ties
            IslandWeek = null;           // → rebuilt from the shipped rules on next read
            Crew = null;                 // → a fresh, empty roster on next read
            Voyages = null;              // → EmptyVoyageCatalog.Instance; this property is never null
            BoatOwnerHulls = null;       // → EmptyBoatOwnerHulls.Instance; this property is never null
            CrewAboard = null;           // → a fresh default over the live services on next read
            HandShare = null;            // → reloaded from Resources on next read
            CrossingGate = null;         // → AlwaysOpenCrossingGate.Instance; this property is never null
            IslandShelvesDirectory.Clear();   // no store's shelves outlive the services
            ShelfTills.Clear();               // nor their tills
            Liftables.Clear();                // the loads re-register when their scene enables them
            TidalTerrain = null;
            StillWater = null;           // → EmptyStillWater.Instance; this property is never null
            PlayerTransform = null;
            Hands = null;
            CatchHands = null;
            BagHands = null;
            ShoppingBagContents.Clear();   // the bag stays with its save; only the last-asked game is forgotten
            PlayerStorey.Clear();          // nobody is upstairs in a building that is gone
            PlayerHold = null;
            PlayerStorage.Clear();       // no container outlives the services that listed it
            CurrentRegionId = null;
            SwellClimates.Clear();
            PendingArrivalKey = null;
            CurrentRegionBounds = default;
            SeamCoverAlpha = 0f;          // no crossing outlives its rig: the cover is clear
            WorldFrame = null;           // no frame: legacy keyed passages, as every fixture expects
            Whereabouts = null;
            OpeningCinematicRunning = false;   // a torn-down opening never leaves the intro grade on
            WorldUnitsPerRenderedPixel = 0f;   // 0 = no camera has reported; every snap inert
            Config = null;
            CatchFactory = null;
            NpcFleetLandings = null;     // → EmptyNpcFleetLandings.Instance; this property is never null
            AudioMix = null;
            LocalWeather.Clear();        // an authored local shade never outlives the services
        }
    }
}
