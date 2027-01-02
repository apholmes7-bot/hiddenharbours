using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// The save schema v1 DTO (VS-08). A plain, JsonUtility-serializable container for the slice of
    /// world state that can't be recomputed — everything else (tide/wind/weather, authored geometry,
    /// dormant NPCs) is regenerated from <see cref="WorldSeed"/> + <see cref="GameTimeSeconds"/> at
    /// load, per data-model.md §4 and tech-architecture.md §6. Keep this a dumb data bag: no behaviour,
    /// public fields only (JsonUtility serializes public fields), one canonical version per release.
    ///
    /// <para>Schema evolution is append-only and goes through <see cref="SaveMigration"/>: add a field,
    /// bump <see cref="SaveMigration.CurrentVersion"/>, and teach the migrator to fill it for older
    /// saves. Never rename or repurpose a shipped field (that breaks existing saves) — add a new one and
    /// migrate, the same append-only rule Def ids follow (data-model.md §5).</para>
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>Schema version this blob was written at. Drives <see cref="SaveMigration"/>.</summary>
        public int SchemaVersion;

        /// <summary>The world's deterministic seed — the sim recomputes tide/wind/weather from this.</summary>
        public int WorldSeed;

        /// <summary>The master clock, in in-game seconds (a <c>double</c>, matching <see cref="GameTime"/>).
        /// Stored at full precision so a mid-minute save reloads to the same instant.</summary>
        public double GameTimeSeconds;

        /// <summary>The player's purse (₲).</summary>
        public int Money;

        /// <summary>Absolute day counter since a new game began (derived from the clock; see
        /// <see cref="IGameClock.DayIndex"/>). Saved for convenience/UI; the clock is the source of truth.</summary>
        public int DayIndex;

        /// <summary>Stable hull ids of every boat the player owns (e.g. "boat.dory", "boat.punt").
        /// Order is the order they were acquired. Added in v1.</summary>
        public List<string> OwnedBoats = new();

        /// <summary>Stable hull id of the active boat (e.g. "boat.punt"); empty when none is aboard yet.
        /// Always also present in <see cref="OwnedBoats"/>. Added in v1.</summary>
        public string ActiveHullId = "";

        /// <summary>The opening-sequence (and other story) flags, consolidated here from PlayerPrefs
        /// (VS-08 absorbs the VS-21 onboarding flags). Added in v1.</summary>
        public List<SaveFlag> OnboardingFlags = new();

        /// <summary>Stable ids of every license the player holds (e.g. "license.cod") — the license
        /// wallet for the St Peters opening (progression-and-housing §2.2). Append-only; order is
        /// acquisition order. Backs <c>ILicenseService</c>. Added in v2.</summary>
        public List<string> OwnedLicenses = new();

        /// <summary>Per-boat repair state: the stable hull ids the player has PAID THE SHIPWRIGHT TO
        /// REPAIR. A boat bought damaged sits in <see cref="OwnedBoats"/> but is unusable until its id
        /// also appears here. (A boat bought already-usable is repaired on grant, so it appears in
        /// both.) Added in v2 for the damaged-dory buy+repair flow.</summary>
        public List<string> RepairedBoats = new();

        /// <summary>Stable ids of every gear/equipment item the player owns (e.g. "gear.rod",
        /// "gear.shovel"). gameplay-systems maps an owned id to its Gear capability; Economy only records
        /// the purchase. Append-only; acquisition order. Added in v2.</summary>
        public List<string> OwnedGear = new();

        /// <summary>Every persistent object the player has DROPPED INTO THE WORLD — currently just placed
        /// traps (the first world-placed object; trap-fishing arc Build 0). Each entry is the irreducible
        /// PLACEMENT record only: the trap's soak progress and contents are recomputed from
        /// <see cref="WorldSeed"/> + <see cref="GameTimeSeconds"/> + the placement facts, never stored
        /// (rule 5 / determinism — the same discipline that keeps tide/wind/weather out of the save).
        /// UNUSED until the trap runtime lands (arc Build 3); this field is the durable groundwork, inert
        /// like <c>Fishing.Gear.Trap</c> until a consumer exists. Append-only; order is placement order.
        /// Added in v3. (ADR 0020, extending ADR 0008; diegetic-ui-and-inventory §4.3.)</summary>
        public List<PlacedTrapDto> PlacedTraps = new();

        /// <summary>Bait the player owns, as COUNTED stock (unlike <see cref="OwnedGear"/>, which is a
        /// presence-only wallet — bait is consumable, so it needs a quantity). One record per bait kind.
        /// UNUSED until the trap runtime lands (arc Build 3). Added in v3. (ADR 0020.)</summary>
        public List<BaitStock> BaitStock = new();

        /// <summary>Pots/traps the player OWNS, as counted stock keyed by stable TrapDef id (e.g.
        /// "trap.lobster") — the physical gear inventory behind the trap loop's P2 money wheel: pots are
        /// BOUGHT at the shipwright, not conjured. This is the OWNED total; how many are free to set is
        /// DERIVED (owned − deployed-in-<see cref="PlacedTraps"/> − aboard-the-deck) by
        /// <see cref="PotLocker"/>, never stored — the same recompute-don't-store discipline as the soak
        /// (rule 5). One record per trap kind. Added in v4. (ADR 0020 addendum.)</summary>
        public List<PotStock> PotStock = new();

        /// <summary>Fishing longline placements and haul progress, never their recomputable catch. Added in v16.</summary>
        public List<PlacedLonglineDto> PlacedLonglines = new();

        /// <summary>Owned fishing tubs by longline Def id; available stock is owned less set. Added in v16.</summary>
        public List<TubStock> TubStock = new();

        /// <summary>The BOAT hold's catch (M1 §7.3 — freshness must survive a save). One record per run
        /// of identical units: species id, quantity, and the three <c>FreshnessState</c> fields — the
        /// save carries the species REFERENCE and the clock, never the Def's stats (rule 2); the item
        /// is rebuilt from the Def at load. Spoil stays a pure function of <c>(state, now)</c>, so the
        /// restored numbers land exactly (the #289 settle-on-read guarantee). Added in v5.</summary>
        public List<HeldCatchDto> BoatHoldCatch = new();

        /// <summary>The hand-carried clam PAIL's catch — same record shape as
        /// <see cref="BoatHoldCatch"/>, its own list because it is its own container (a clam dug on
        /// the flats must reload into your hand, not the boat). Added in v5.</summary>
        public List<HeldCatchDto> BucketCatch = new();

        /// <summary>Ginny's FREEZER's catch (the third hold the §7.3 slice created — banked catch
        /// must not evaporate on reload). Same record shape. Added in v5.</summary>
        public List<HeldCatchDto> FreezerCatch = new();

        /// <summary>Consumable SUPPLIES the player owns, as counted stock keyed by a stable SupplyDef id
        /// (e.g. "supply.ice") — the third counted wallet beside <see cref="BaitStock"/> and
        /// <see cref="PotStock"/>, read and written only through <see cref="SupplyLocker"/>.
        ///
        /// <para><b>Why its own list and not more gear.</b> <see cref="OwnedGear"/> is presence-only ("you
        /// have a rod or you don't"); a bag of ice is spent. Bait's list is species-facing and keyed by
        /// BaitId, so ice does not belong in it either. This one list is deliberately GENERIC so the rest of
        /// the §7.3 cold chain (lids, and later fuel cans) lands as new Def assets rather than new save
        /// fields — one schema bump for the shape, none for the content. Added in v7 (plan-to-m1 §7.5).</para></summary>
        public List<SupplyStock> SupplyStock = new();

        /// <summary>Helm instruments the player has BOUGHT for a specific hull — the first PER-HULL
        /// ownership record (ADR 0030). One flat row per (hull, instrument) pair, read and written only
        /// through <see cref="InstrumentLocker"/>.
        ///
        /// <para><b>Sparse by construction:</b> a hull with no row here simply carries its console's
        /// AUTHORED default fit. Only the player's <i>deviations</i> are state — the resolved fit is
        /// recomputed by <c>BoatEquipment.EffectiveFit</c> and never stored (rule 5), exactly as that
        /// class's own doc demands. Added in v8 (ADR 0025 S2).</para></summary>
        public List<HullInstrument> HullInstruments = new();

        /// <summary>Per-hull depth-sounder PREFERENCES — the shallow set-point, armed, units and night
        /// backlight the player last left on that boat's glass. Sparse like
        /// <see cref="HullInstruments"/> (absent hull = the owner's configured defaults) and read/written
        /// only through <see cref="InstrumentLocker"/>.
        ///
        /// <para>⚠ <b>Preferences, never sim inputs</b> — and emphatically not a cached depth: the
        /// reading itself is recomputed from the one height map every tick (rule 5). Added in v8.</para></summary>
        public List<SounderPrefsDto> HullSounderPrefs = new();

        /// <summary>How much fuel each owned hull has aboard, in LITRES (<c>fuel-and-refuelling.md</c>
        /// §9.3). Added in v14.
        ///
        /// <para><b>⭐ SPARSE BY CONSTRUCTION, and a missing row means FULL — not empty.</b> The writer
        /// records a row for every owned hull whose level is NOT full and none for the ones that are, so a
        /// dry boat always has an explicit <c>0</c> and a brim-full one costs nothing. Three reasons the
        /// default is full, and the third is the binding one:</para>
        /// <list type="number">
        /// <item><description>A boat you just bought arrives fuelled — that is what a sale does, and a
        /// shipwright who hands you a dry boat you cannot move off his wharf is a bug shaped like
        /// realism. The absent row IS the "new boat arrives full" rule; there is no second
        /// mechanism.</description></item>
        /// <item><description>Failing full is the forgiving direction (P5). A wrong default that strands
        /// you is the exact spiral canon forbids.</description></item>
        /// <item><description><b>The migration contract forbids the alternative.</b>
        /// <see cref="SaveMigration"/>'s own rule is that a step only ADDS — it never reinterprets
        /// existing values. A v13 save belongs to a player for whom fuel did not exist; deciding on load
        /// that their boat is empty INVENTS A CONSEQUENCE for them. Full is the only reading that gives
        /// them what they had.</description></item>
        /// </list>
        ///
        /// <para>Keyed by hull id like <see cref="HullInstruments"/> and <see cref="HullSounderPrefs"/>,
        /// because the level belongs to the BOAT and not to the skipper: sell her and buy her back and
        /// the fuel is where you left it. Levels are clamped to the hull's capacity on load, so a stale
        /// row from a re-tuned Def cannot state more than she can hold.</para></summary>
        public List<HullFuelDto> HullFuel = new();

        // ---- navigation (the chartplotter's data — ADR 0025 S6, added in v10) ----------------------
        // PER SAVE, not per hull, and that is a deliberate departure from the instrument records above.
        // A waypoint is the SKIPPER's knowledge of the water, not a fitting in one boat's dash: buying a
        // bigger hull does not make you forget where the wreck is, and the track is a record of where
        // YOU have been. The instrument that DISPLAYS them is still owned per hull (HullInstruments) —
        // the glass is equipment, the knowledge is not.
        //
        // ⚠ Every row is REGION-STAMPED because a world position only means anything inside its own
        // region's frame. Flat region-stamped lists, not a per-region map, so the caps in
        // ChartplotterSettings bound the whole thing absolutely rather than per place visited.

        /// <summary>Positions the player has marked on the chart, across all regions. Capped at
        /// <see cref="ChartplotterSettings.MaxWaypoints"/>; read and written only through
        /// <see cref="NavLocker"/>. Added in v10.</summary>
        public List<NavWaypointDto> NavWaypoints = new();

        /// <summary>The single planned route, in order, as world positions. Capped at
        /// <see cref="ChartplotterSettings.MaxRouteLegs"/> legs. One route, not a library: a route is a
        /// working plan for the passage you are on. Added in v10.</summary>
        public List<NavRoutePointDto> NavRoute = new();

        /// <summary>The track breadcrumb — a RING BUFFER of where the boat has been, oldest first.
        /// Capped at <see cref="ChartplotterSettings.MaxTrackPoints"/>; the oldest crumb is dropped when
        /// it fills, which is the right thing to lose. Added in v10.</summary>
        public List<NavTrackPointDto> NavTrack = new();

        /// <summary>
        /// The lines the player has written in her notebook's My Notes tab, IN HER ORDER. Added in
        /// v11.
        ///
        /// <para><b>⭐ This is the only player-authored PROSE in the save file, and the only list
        /// here that is UNCAPPED.</b> Every other list above has a ceiling because the game generates
        /// its contents — waypoints, track crumbs, catch — and an unbounded generator is a leak. This
        /// one is typed by a person, a line at a time, so it cannot run away; and a cap enforced at
        /// rest would silently delete something she wrote. If a limit is ever wanted it belongs at
        /// the point of ENTRY, where she can see it, never in a loader. See
        /// <see cref="PlayerNoteDto"/>.</para>
        ///
        /// <para>Quests and knowledge pages are deliberately NOT here: those are a view over flags
        /// that already exist (<c>QuestBoard</c>), so they need no save surface at all. Her own notes
        /// are the one part of the notebook that nothing else could reconstruct.</para>
        /// </summary>
        public List<PlayerNoteDto> PlayerNotes = new();

        /// <summary>
        /// What the player is WEARING — the stable <c>CharacterOutfitDef</c> id chosen at the wardrobe
        /// (e.g. <c>outfit.harbour_teal</c>). Empty means "as the sheets were baked", which is both the
        /// new-game state and the honest answer for every save written before there was a wardrobe.
        /// Added in v12.
        ///
        /// <para><b>One string is the whole cost of the wardrobe.</b> The fisher's appearance is a
        /// palette swap over one set of baked sheets (ADR 0029), so what has to persist is the NAME of a
        /// colour choice and never any pixels — the same economy that lets a boat's paint ride as a
        /// ~250-byte ramp table over an unchanged hull mesh.</para>
        ///
        /// <para><b>An id, not the colour keys.</b> Storing <c>outfit</c>/<c>shirt</c> keys directly
        /// would freeze a pairing the art director may want to retune, and would let a save name a
        /// combination no preset ever offered. An id resolves through <c>CharacterWardrobeDef</c>, so a
        /// preset can be recoloured and every save wearing it follows — and a RETIRED id is a content
        /// migration, exactly as a retired ramp key is.</para>
        ///
        /// <para>⚠ An id the wardrobe cannot resolve falls back to the baked look and says so in the
        /// log; it is never silently remapped to a neighbouring outfit.</para>
        /// </summary>
        public string WornOutfitId = "";

        /// <summary>
        /// Per-hull chartplotter PREFERENCES — night backlight, orientation and range rung. Sparse like
        /// <see cref="HullSounderPrefs"/> (absent hull = the owner's configured defaults) and
        /// read/written only through <see cref="InstrumentLocker"/>.
        ///
        /// <para>Per HULL while the three lists above are per SAVE, and deliberately: those hold the
        /// skipper's knowledge of the water, this holds the setup of one boat's glass. See
        /// <see cref="Core.ChartplotterPrefs"/> for why it is its own record rather than more fields on
        /// the sounder's.</para>
        ///
        /// <para>Added in v10 — the SAME version the nav lists landed at, as an additive member. A v10
        /// save written before it existed simply has no rows, which reads as "never touched", so there
        /// is no migration step and no version bump.</para></summary>
        public List<ChartplotterPrefsDto> HullChartplotterPrefs = new();

        /// <summary>
        /// Per-hull RADAR preferences — standby/transmit + orientation, range rung and night backlight.
        /// Sparse like <see cref="HullChartplotterPrefs"/> (absent hull = the owner's configured
        /// defaults) and read/written only through <see cref="InstrumentLocker"/>.
        ///
        /// <para>Its own record rather than more fields on the plotter's, for the reason
        /// <see cref="Core.RadarPrefs"/> gives: the radar and the plotter are two separate instruments
        /// fitted in two separate brow stations at the same time, so one record would mean a press on
        /// one re-lighting the other.</para>
        ///
        /// <para>Added in v10 as an additive member, the plotter's row's own precedent (ADR 0030). A v10
        /// save written before it existed simply has no rows, which reads as "never touched", so there
        /// is no migration step and no version bump.</para></summary>
        public List<RadarPrefsDto> HullRadarPrefs = new();

        // ---- the rest anchor (ADR 0037, added in v13) ---------------------------------------------
        // WHERE THE PLAYER WENT TO SLEEP, so that loading wakes them there instead of at the dev spawn.
        // Four flat fields, deliberately not a nested DTO: there is exactly ONE of these per save (you
        // sleep in one bed at a time), so a list's shape would promise a plurality that does not exist,
        // and JsonUtility renders four scalars more legibly than an object for a hand-inspected file.
        // Read and written only through RestLocker, which hands them out as a single RestAnchor.
        //
        // ⚠ A POSITION IS NOT ENOUGH ON ITS OWN, TWICE OVER, which is the whole reason this is four
        // fields and not two. It is meaningless outside its REGION (the law NavWaypoints states above:
        // "a world position only means anything inside its own region's frame"), and — new here — it is
        // meaningless outside its STOREY, because ADR 0036 made a second floor a LAYER over the same
        // footprint. The one authored player bed in the game is upstairs at Ginny's, and the ground
        // floor holds that same (x, y): an anchor that stored only the position would wake the player
        // in her front room and look, exactly, like the feature working.

        /// <summary>Stable region id the player last turned in in (e.g. <c>region.st_peters</c>).
        /// <b>EMPTY means never rested</b> — the whole switch: a save with no anchor wakes at the
        /// authored spawn, which is precisely how every save written before v13 behaved. Added in
        /// v13.</summary>
        public string RestRegion = "";

        /// <summary>World X of the spot the player stood on to turn in. Flat float on the
        /// <see cref="PlacedTrapDto.PosX"/> precedent (this file stores no vectors). Meaningless unless
        /// <see cref="RestRegion"/> is set. Added in v13.</summary>
        public float RestPosX;

        /// <summary>World Y of that spot (see <see cref="RestPosX"/>). Added in v13.</summary>
        public float RestPosY;

        /// <summary>Which STOREY of the building that spot is on — 0 the ground floor (and everywhere
        /// outdoors), 1 the floor above, matching <c>BuildingInterior.Level</c>. Added in v13.
        ///
        /// <para><b>Zero is the honest default</b>, which is what lets the field be appended with no
        /// heal: every save written before there were storeys was written by a player standing on the
        /// ground.</para></summary>
        public int RestLevel;

        // ---- the rest of the sleep place (owner ruling 2026-11-15, added in v20) ------------------
        // "Reloading restarts the day where you last slept. A sleep is a save." The four fields above say
        // WHERE the player stood; these say which bed it was, when they woke, and, for a bunk aboard, where
        // the boat lay. Flat scalars on the same precedent, read and written only through RestLocker as one
        // SleepPlace. All positions are in the named region's own scene frame (see SleepPlace).

        /// <summary>The stable fixture id of the bed or bunk last slept in. Empty for an unnamed bed and
        /// for every save written before v20. Added in v20.</summary>
        public string RestBedId = "";

        /// <summary>The game time the last sleep ended (<see cref="IGameClock.TotalSeconds"/>). Meaningless
        /// unless <see cref="RestRegion"/> is set. Added in v20.</summary>
        public double RestWokeAtSeconds;

        /// <summary>True when the last sleep was in a bunk aboard a boat. Added in v20; false is the honest
        /// default for every older save (a pre-v20 bunk rest recorded no place at all).</summary>
        public bool RestAboard;

        /// <summary>The hull id of the boat slept aboard. Meaningful only when <see cref="RestAboard"/>.
        /// Added in v20.</summary>
        public string RestBoatHullId = "";

        /// <summary>The region the boat lay in. Meaningful only when <see cref="RestAboard"/>. Added in
        /// v20.</summary>
        public string RestBoatRegion = "";

        /// <summary>The boat root's X in <see cref="RestBoatRegion"/>'s frame. Added in v20.</summary>
        public float RestBoatPosX;

        /// <summary>The boat root's Y in <see cref="RestBoatRegion"/>'s frame. Added in v20.</summary>
        public float RestBoatPosY;

        /// <summary>The boat root's rotation about Z in degrees, as its transform held it. Added in v20.</summary>
        public float RestBoatRotation;

        /// <summary>
        /// <b>The player's own build</b> (character PR 2b, ADR 0051, added in v15): a
        /// <see cref="CharacterRecipe"/> of rig keys the builder resolves against shipped tables. EMPTY
        /// means the body as baked, which is both the new-game state and the honest answer for every save
        /// written before there was a builder. Written only through <see cref="IPlayerAppearance.Commit"/>;
        /// a preview never reaches it.
        ///
        /// <para><b>Keys, not colours</b>, for the <see cref="WornOutfitId"/> reason: a save names a
        /// choice and never a pixel, so a ramp the art director retunes follows into every save. The
        /// recipe carries its own <see cref="CharacterRecipe.SchemaVersion"/> and the fit it was made
        /// against, so a recipe from a later rig is refused out loud rather than drawn wrong.</para>
        ///
        /// <para><b>Beside <see cref="WornOutfitId"/>, not instead of it.</b> The wardrobe recolours the
        /// sprite layer, which the mesh never drew; v15 leaves that id exactly where it was.</para>
        /// </summary>
        public CharacterRecipe PlayerRecipe = new CharacterRecipe();

        /// <summary>The chosen player name, added in v17. Empty means no name.</summary>
        public string PlayerName = "";

        /// <summary>
        /// The clam holes that have been spent (dug, or the clam took fright), each with the game time
        /// it happened at. A hole in this list stays spent until the tide has come in over the flat
        /// again; then it is fresh, and its row is dropped the next time any hole is spent.
        ///
        /// <para><b>A fact, not the tide.</b> Only WHEN a hole was spent is stored. Which tide that
        /// moment belongs to, and whether the flood has been since, are recomputed from the clock through
        /// <see cref="IEnvironmentService.TideCycleIndexAt"/> (rule 5) — the
        /// <see cref="PlacedTrapDto.PlacementGameTimeSeconds"/> precedent: keep the timestamp, derive the
        /// rest.</para>
        ///
        /// <para>Added in v17 as an additive member on the <see cref="HullChartplotterPrefs"/> precedent:
        /// an absent list is the correct old-save state (no hole has been dug), so there is no migration
        /// step and no version bump. Bounded by the number of authored holes — one row per hole id.</para>
        /// FLAG lead-architect: additive save member (clam flats, catch-honesty).
        /// </summary>
        public List<SpentClamHoleDto> SpentClamHoles = new();

        /// <summary>
        /// <b>The player's traits</b> (traits slice 1, owner ruling 2026-11-14, added in v18): the ids of the
        /// <see cref="TraitDef"/>s the player picked, in pick order. EMPTY means no traits, which is both
        /// the new-game state and the honest answer for every save written before traits existed. Written
        /// only through <see cref="ITraitService.SetPlayerTraits"/>.
        ///
        /// <para><b>Ids, not numbers</b>, for the <see cref="WornOutfitId"/> reason: a save names a choice
        /// and never a bonus, so a number the owner retunes follows into every save. An id no shipped trait
        /// claims is ignored by the maths, never a crash.</para>
        /// FLAG lead-architect: save schema v18 (traits).
        /// </summary>
        public List<string> PlayerTraits = new();

        /// <summary>
        /// <b>The player's hunger and tiredness</b> (needs slice 1, owner ruling 2026-11-14, added in v19):
        /// per need, the level at one instant and that instant on the game clock. The level now is worked
        /// out from the clock (<see cref="NeedsMath.LevelAt"/>), never stored as a ticking number. A new game
        /// starts fed and rested and unanchored (the first slow tick anchors it); an older save is migrated
        /// to fed and rested at its own saved time. Written only through <see cref="INeedsService"/>.
        /// FLAG lead-architect: save schema v19 (needs).
        /// </summary>
        public PlayerNeedsDto PlayerNeeds = new();

        /// <summary>
        /// <b>The player's body</b> (body slice 1, owner ask 2026-11-15, added in v21): the frame and height
        /// the creator chose, the mass at one instant and the stomach at one instant. Values now are worked
        /// out from the clock (<see cref="BodyMath"/>). Unset (negative) shape and mass read as the default
        /// body at its lean mass, which is today's player exactly; a new game and every older save start
        /// there. Written only through <see cref="IBodyService"/>.
        /// FLAG lead-architect: save schema v21 (body).
        /// </summary>
        public PlayerBodyDto PlayerBody = new();

        /// <summary>
        /// <b>Messes left in the world</b> (body slice 1, added in v21), oldest first: where the player was
        /// sick. Removed only by <see cref="IMessRegistry.CleanUp"/>. Written only through
        /// <see cref="IMessRegistry"/>.
        /// </summary>
        public List<MessRecordDto> Messes = new();

        /// <summary>The last mess id serial handed out (<c>mess.N</c>), so an id is never reused, even after
        /// its mess is cleaned up. Added in v21; 0 = none yet.</summary>
        public int NextMessSerial;

        /// <summary>
        /// <b>The player's cleanliness</b> (cleanliness slice 1, owner ask 2026-11-15, added in v22): the dirt
        /// at one instant, that instant, and the stretch of work or the wash going on since. The dirt now is
        /// worked out from the clock (<see cref="CleanlinessMath.DirtAt"/>). A new game starts clean and
        /// unanchored; an older save is migrated to clean at its own saved time. Written only through
        /// <see cref="ICleanlinessService"/>.
        /// FLAG lead-architect: save schema v22 (cleanliness).
        /// </summary>
        public PlayerCleanlinessDto PlayerCleanliness = new();

        /// <summary>
        /// The food stores (kitchens slice 1): a galley's pantry, cooler and fridge aboard, and later a
        /// home's, a shop's or a player-built kitchen's, each keyed by where it stands
        /// (<see cref="KitchenStorageStateDto.Key"/>). Contents and freshness clocks are saved; a cooler's
        /// cold is one saved instant (when its ice runs out), never a ticking number. Written only through
        /// <see cref="KitchenStores"/>. Added in v23; every older save starts with none.
        /// FLAG lead-architect: save schema v23 (kitchens).
        /// </summary>
        public List<KitchenStorageStateDto> KitchenStores = new();

        /// <summary>
        /// <b>The catch record</b> (the Notebook's catch page): one row per species caught, in first-caught
        /// order, with the count, the released count and the record weight. Written only through
        /// <see cref="CatchRecordLog"/>. Added in v24; every older save starts with none (catches made
        /// before v24 were never recorded, so nothing is invented).
        /// FLAG lead-architect: save schema v24 (catch record, gift days, cook jobs, Loran numbers).
        /// </summary>
        public List<CaughtSpeciesDto> CaughtSpecies = new();

        /// <summary>
        /// <b>Gifts accepted today, per person</b> (the gifting daily limit). Only today's rows are kept.
        /// Added in v24 as data only: the gifting lane captures and restores it. Older saves start empty.
        /// </summary>
        public List<NpcGiftDayDto> NpcGiftDays = new();

        /// <summary>
        /// <b>Cook jobs running on placed stations</b> (kitchens and microwaves). Added in v24; a row is
        /// written when a job starts, removed when it finishes, and restored on load by
        /// <see cref="CookJobSave"/>. Older saves start with nothing cooking.
        /// </summary>
        public List<CookJobDto> CookJobs = new();

        /// <summary>
        /// <b>The Loran numbers each hull's receiver remembers</b>, as time differences. Added in v24; read and
        /// written per hull by a <c>LoranWaypointStore</c> bound to this save (<c>LoranWaypointSave</c>).
        /// Older saves start with none.
        /// </summary>
        public List<LoranWaypointDto> HullLoranWaypoints = new();

        /// <summary>
        /// <b>What is in the player's storage containers</b> (gear lockers, rod racks, a shed's stores), one row
        /// per container keyed by where it stands (<see cref="StoredContainerDto.Key"/>). A world object is
        /// kept by its stable instance id, so the load puts that same object back rather than making another;
        /// a counted lot is kept by kind and count. Food stores stay in <see cref="KitchenStores"/>. Written
        /// only through <see cref="StoredContainers"/>. Added in v25 (owner 2026-11-17: storage with memory);
        /// every older save starts with every container empty, and its tools lie where the world places them.
        /// FLAG lead-architect: save schema v25 (storage contents).
        /// </summary>
        public List<StoredContainerDto> StoredContainers = new();

        // ---- save v26: store purchases, paid special orders, the shopping bag ----------------------
        // ONE bump carrying exactly these three things. Each is something the player did, which cannot be
        // recomputed; nothing derived is here (shelf counts, deliveries and the villagers' buying are
        // rebuilt from the calendar and the seed, rule 5). Rows in SaveRowsV26.cs.

        /// <summary>
        /// <b>What the player took off the store shelves</b>, one row per purchase instant per shelf line,
        /// kept in (day, seconds, shop, line) order so replaying them over the calendar always gives the
        /// same shelves. Written as each purchase is made and read back when the stores are built. Older saves start
        /// with none, so their shelves are exactly what the calendar says.
        /// </summary>
        public List<StorePurchaseRowDto> StorePurchases = new();

        /// <summary>
        /// <b>Special orders the player has paid for</b>, one row per order. Added in v26 and
        /// <b>reserved, not yet used</b>. A row that carries money or goods is never dropped by the load
        /// repair. Older saves start with none.
        /// </summary>
        public List<SpecialOrderDto> SpecialOrders = new();

        /// <summary>
        /// The number the next special order takes (the n of <see cref="SpecialOrderDto.OrderId"/>). Starts
        /// at 1, only ever goes up, and is held above every number already on a row, so no order number is
        /// used twice. A saved counter, not a random id (rule 5). Added in v26, reserved with the orders.
        /// </summary>
        public int NextSpecialOrderNumber = 1;

        /// <summary>
        /// <b>The player's shopping bags that hold goods</b>, in his hand or set down, one row per bag. The
        /// goods stay counted in <see cref="SupplyStock"/>; a row only says which are set aside in the bag.
        /// A list although the game has one bag today, so more bags need no new version. The bag is read
        /// and changed here directly (<see cref="ShoppingBagContents"/>). Older saves start with none (their
        /// goods are simply in his supplies).
        /// </summary>
        public List<ShoppingBagDto> ShoppingBags = new();

        // ---- save v27: clothes, the clothing rack's sales, skills (ADR 0064) -------------------------
        // ONE bump carrying exactly these three lists. Each is something the player did, which cannot be
        // recomputed. The two per-player lists are rows keyed by a player key (SavePlayerKeys) from the
        // start, so a save with more players later adds rows and never moves these. Rows in SaveRowsV27.cs.

        /// <summary>
        /// <b>The clothes each player owns and has on</b>, one row per player (garment ids only). Added in v27
        /// as <b>data only</b>: written and read through <see cref="PlayerClothingRows"/>. Older saves start
        /// with none: he owns no garment and wears only his own outfit colours.
        /// </summary>
        public List<PlayerClothingDto> PlayerClothing = new();

        /// <summary>
        /// <b>Garments sold off each clothing rack</b>, one row per rack, garment and day, kept in (day, rack,
        /// garment) order. A rack's stock is its Def's less what these rows sold. Added in v27 as <b>data
        /// only</b> (<see cref="ClothingRackSaleRows"/>). Older saves start with none: every rack is full.
        /// </summary>
        public List<ClothingRackSaleDto> ClothingRackSales = new();

        /// <summary>
        /// <b>Each player's experience in each skill</b>, one row per player and skill (the rod-fishing skill
        /// first). The level is worked out from it, never saved. Added in v27 (<see cref="PlayerSkillRows"/>);
        /// the rod-fishing skill's row is kept by <see cref="RodSkillBook"/>. Older saves start with none: every skill at zero.
        /// </summary>
        public List<PlayerSkillDto> PlayerSkills = new();

        /// <summary>
        /// <b>The line and reel each player has fitted to each rod</b>, one row per player and rod; an empty part
        /// id is the rod's own part, so a rod never fitted has no row. The parts he owns stay in
        /// <see cref="OwnedGear"/>. Added in v27 as <b>data only</b> (<see cref="RodFittingRows"/>). Older saves
        /// start with none: every rod carries its own parts.
        /// </summary>
        public List<RodFittingDto> RodFittings = new();

        // ---- save v28: the photo album (owner 2026-11-26: "build the camera now with photo record added
        // to save") -------------------------------------------------------------------------------------
        // ONE bump carrying exactly this list. A picture is something the player did, which cannot be
        // recomputed. Rows keyed by a player key from the start (the v27 rule). Rows in SaveRowsV28.cs.

        /// <summary>
        /// <b>The pictures each player has taken and kept</b>, one row per picture, in number order. A record
        /// of what was in frame (subject ids, counts, poses, scores, game time, region) and one small
        /// thumbnail per picture (owner 2026-11-26: "yes photoalbum should save small pictures as little
        /// poloraids"; <see cref="PhotoThumbnail"/>, sized by the camera def). Added in v28
        /// (<see cref="PhotoAlbumRows"/>). Older saves start with an empty album.
        /// </summary>
        public List<PhotoRecordDto> Photos = new();

        // ---- save v29: relationships (owner 2026-12-04: "yes build relationships properly, save change is
        // fine") ------------------------------------------------------------------------------------------
        // ONE bump carrying exactly this list. How people stand with the player and each other is shaped by
        // what the player did, so it cannot be recomputed. Rows in SaveRowsV29.cs.

        /// <summary>
        /// <b>How every pair in the web of ties stands</b>, one row per pair in ordinal pair order: the two ids
        /// and the hidden strength (<see cref="RelationshipPairDto"/>). Written by <see cref="RelationshipDays"/>
        /// after each day's apply and laid over the shipped seeds on load. Added in v29
        /// (<see cref="RelationshipSaveRows"/>). Older saves start with none: everyone stands as seeded.
        /// </summary>
        public List<RelationshipPairDto> RelationshipPairs = new();

        // ---- save v30: what he carries, what he set down on a deck, and the picking beds -------------
        // ONE bump carrying exactly these three lists. Where a thing is (in which hand, on which deck spot),
        // what is in it, and which shellfish he picked when are things the player did, which cannot be
        // recomputed. Rows in SaveRowsV30.cs and SavePickingBedRows.cs.

        /// <summary>
        /// <b>What is in each player's hands</b>, one row per occupied hand (a two-handed thing is one row for
        /// both): the kind, the placed thing's authored id, the hand, and its contents (a pail's catch, a can's
        /// litres, a held catch). Written by the hands just before a save (<see cref="SaveSnapshotting"/>) and
        /// put back on load. Added in v30 (<see cref="CarriedItemRows"/>). Older saves start with none: his
        /// hands are empty and every placed thing is at its scene spot. The shopping bag keeps its own rows.
        /// </summary>
        public List<HeldItemDto> HeldItems = new();

        /// <summary>
        /// <b>What stands on each boat's deck</b>, one row per thing: the deck, the kind, the placed thing's
        /// authored id, its deck spot in rig metres, its bearing off the bow, and its contents. Written by the
        /// deck when something is set down or lifted and just before a save, and put back on load. Added in v30
        /// (<see cref="CarriedItemRows"/>). Older saves start with none.
        /// </summary>
        public List<DeckItemDto> DeckItems = new();

        /// <summary>
        /// <b>Each shore picking bed's outstanding picks</b>, one row per bed with picks still regrowing, once
        /// per world (not per player): the bed id, its region, the pick times still regrowing and the last pick
        /// time. A bed with no row is full. The stock at any time is recomputed from these and the clock. Written
        /// on each pick and just before a save, taken back by each bed on its first ask after a load. Added in
        /// v30 (<see cref="PickingBedRows"/>). Older saves start with none: every bed is full.
        /// </summary>
        public List<PickingBedRow> PickingBeds = new();

        // ---- save v31: moved pallets ----------------------------------------------------------------------

        /// <summary>
        /// <b>Each pallet the player has moved</b>, one row per pallet, once per world (not per player): its authored
        /// key, its kind, where it stands and its bearing, and its goods. No lift: a pallet on forks at save time is
        /// written at the fork point and reloads on the ground there. Written by the pallet on each lift, set-down
        /// and load and just before a save; taken back on load. Added in v31 (<see cref="PalletRows"/>). Older saves
        /// start with none: every pallet stands where its scene puts it.
        /// </summary>
        public List<PalletRowDto> Pallets = new();

        // ---- save v32: the player's pot stacks -------------------------------------------------------------

        /// <summary>
        /// <b>The player's own pot stacks</b>, one row per stack: the spot it stands on (a wharf spot or a hull's
        /// deck), the trap it is of and how many pots are in it (<see cref="PotStackRecord"/>). Written from the
        /// stacks' snapshot just before every save, with a pot in his arms put back on the stack it came from (or
        /// the nearest of his stacks with room); no held pot is ever saved. The pots he OWNS stay
        /// <see cref="PotStock"/>: a row only says where some of them stand, and the load repair never lets a
        /// kind's rows hold more than he owns and has not set (<see cref="PotStackRows"/>). Added in v32. An older
        /// save starts with none, and its owned, unset pots are stowed on his wharf spot at the first load.
        /// </summary>
        public List<PotStackRecord> PotStacks = new();

        /// <summary>v33. World poses of keyed road placements. Absent means use the scene pose.</summary>
        public List<RoadVehicleRowDto> RoadVehicles = new();

        /// <summary>v35. Things set down ashore away from their scene spot (<see cref="GroundItemRows"/>). No row
        /// means the thing stands where its scene placed it.</summary>
        public List<GroundItemDto> GroundItems = new();

        /// <summary>v36. Where each of his boats lay when he last slept (<see cref="BoatPlaceRows"/>). No row means
        /// she is at her home place.</summary>
        public List<BoatPlaceDto> BoatPlaces = new();

        /// <summary>v36. The ice in each of his boats' holds (<see cref="BoatIceRows"/>). No row means none.</summary>
        public List<BoatIceDto> BoatIce = new();

        /// <summary>v36. The pot being worked on each of his boats' decks (<see cref="DeckPotRows"/>). No row means none.</summary>
        public List<DeckPotDto> DeckPots = new();

        /// <summary>v36. What the switch of each boat's cabin lights is set to (<see cref="BoatLightsRows"/>). No row
        /// means he never touched it.</summary>
        public List<BoatLightsDto> BoatLights = new();

        /// <summary>v36. Small numbers under registered keys (<see cref="SaveNumbers"/>, <see cref="SaveNumberKeys"/>). No
        /// row means what the game did before that number was kept. A key this build does not know stays.</summary>
        public List<SaveNumberDto> Numbers = new();

        /// <summary>v37. The grounds the player has laid out (<see cref="PlacedGroundRows"/>). No line means a ground is
        /// as it was first found.</summary>
        public List<PlacedGroundDto> PlacedGrounds = new();

        /// <summary>v37. What stands on them.</summary>
        public List<PlacedThingDto> PlacedThings = new();
    }

    /// <summary>
    /// One spent clam hole: which hole, and the game time it was spent at. Flat and JsonUtility-friendly.
    /// Deliberately carries nothing about the tide — see <see cref="SaveData.SpentClamHoles"/>.
    /// </summary>
    [Serializable]
    public struct SpentClamHoleDto
    {
        /// <summary>The hole's stable authored id (<c>fixture.clam_hole.&lt;cell&gt;</c>). A hole with no
        /// authored id is never written here: its fallback id does not survive a reload.</summary>
        public string HoleId;

        /// <summary>The game clock (<c>IGameClock.TotalSeconds</c>) at the moment the hole was spent.</summary>
        public double SpentAtGameSeconds;

        public SpentClamHoleDto(string holeId, double spentAtGameSeconds)
        {
            HoleId = holeId;
            SpentAtGameSeconds = spentAtGameSeconds;
        }
    }

    /// <summary>
    /// One hull's persisted chartplotter preferences — the flat, JsonUtility-friendly record of
    /// <see cref="Core.ChartplotterPrefs"/> keyed by hull id, on the <see cref="SounderPrefsDto"/>
    /// pattern.
    /// </summary>
    [Serializable]
    public struct ChartplotterPrefsDto
    {
        /// <summary>Stable hull id these preferences belong to.</summary>
        public string HullId;

        /// <summary>Amber night backlight rather than the day palette.</summary>
        public bool Night;

        /// <summary>Chart turned course-up rather than north-up.</summary>
        public bool HeadUp;

        /// <summary>
        /// Which rung of the range ladder the glass is on (0 = closest).
        ///
        /// <para><b>Zero is a LEGAL value here</b>, unlike <see cref="SounderPrefsDto.RangeMetres"/> —
        /// it is the closest range, not a divide-by-zero — so a row is never "healed" away from it. The
        /// absent-row case is what yields the owner's default rung, and that distinction is the whole
        /// reason the rung is stored rather than the resulting nautical miles.</para>
        /// </summary>
        public int RangeStep;

        public ChartplotterPrefsDto(string hullId, in ChartplotterPrefs prefs)
        {
            HullId = hullId;
            Night = prefs.Night;
            HeadUp = prefs.HeadUp;
            RangeStep = prefs.RangeStep;
        }

        /// <summary>This record as the runtime value.</summary>
        public ChartplotterPrefs Prefs => new ChartplotterPrefs(Night, HeadUp, RangeStep);
    }

    /// <summary>
    /// One hull's persisted RADAR preferences — the flat, JsonUtility-friendly record of
    /// <see cref="Core.RadarPrefs"/> keyed by hull id, on the <see cref="ChartplotterPrefsDto"/> pattern.
    /// </summary>
    [Serializable]
    public struct RadarPrefsDto
    {
        /// <summary>Stable hull id these preferences belong to.</summary>
        public string HullId;

        /// <summary>Amber night phosphor rather than the green day palette.</summary>
        public bool Night;

        /// <summary>
        /// The <see cref="RadarMode"/> as an integer — standby (0), head-up (1), north-up (2).
        ///
        /// <para>Stored flat rather than as the enum for the <see cref="NavWaypointDto.Kind"/> reason:
        /// JsonUtility round-trips an enum as its integer anyway, and naming that here means an unknown
        /// future value is visible as a number rather than silently deserialized to the first member.
        /// Out-of-range values heal to <see cref="RadarMode.Standby"/> on read, which is the safe
        /// answer — a set that is not radiating is never a lie about what is out there.</para>
        /// </summary>
        public int Mode;

        /// <summary>Which rung of the range ladder the scope is on (0 = closest). Zero is a LEGAL
        /// value — the closest range — so a row is never healed away from it; the ABSENT row is what
        /// yields the owner's default rung (<see cref="ChartplotterPrefsDto.RangeStep"/>'s note).</summary>
        public int RangeStep;

        public RadarPrefsDto(string hullId, in RadarPrefs prefs)
        {
            HullId = hullId;
            Night = prefs.Night;
            Mode = (int)prefs.Mode;
            RangeStep = prefs.RangeStep;
        }

        /// <summary>This record as the runtime value, with an out-of-range mode healed to standby.</summary>
        public RadarPrefs Prefs => new RadarPrefs(
            Night,
            Mode >= (int)RadarMode.Standby && Mode <= (int)RadarMode.NorthUp
                ? (RadarMode)Mode : RadarMode.Standby,
            RangeStep);
    }

    /// <summary>One marked waypoint, flattened for JsonUtility (the <see cref="HullInstrument"/>
    /// flat-scalar precedent). <see cref="Kind"/> is the integer of <see cref="NavWaypointKind"/>.</summary>
    [Serializable]
    public struct NavWaypointDto
    {
        public string RegionId;
        public string Name;
        public float X;
        public float Y;
        public int Kind;

        public NavWaypointDto(in NavWaypoint w)
        {
            RegionId = w.RegionId;
            Name = w.Name;
            X = w.Pos.x;
            Y = w.Pos.y;
            Kind = (int)w.Kind;
        }

        public NavWaypoint ToWaypoint() => new NavWaypoint(
            RegionId, Name, new UnityEngine.Vector2(X, Y), (NavWaypointKind)Kind);
    }

    /// <summary>One point on the planned route.</summary>
    [Serializable]
    public struct NavRoutePointDto
    {
        public string RegionId;
        public float X;
        public float Y;

        public NavRoutePointDto(string regionId, UnityEngine.Vector2 pos)
        {
            RegionId = regionId;
            X = pos.x;
            Y = pos.y;
        }

        public UnityEngine.Vector2 Pos => new UnityEngine.Vector2(X, Y);
    }

    /// <summary>One track breadcrumb.</summary>
    [Serializable]
    public struct NavTrackPointDto
    {
        public string RegionId;
        public float X;
        public float Y;

        public NavTrackPointDto(string regionId, UnityEngine.Vector2 pos)
        {
            RegionId = regionId;
            X = pos.x;
            Y = pos.y;
        }

        public NavTrackPoint ToPoint() => new NavTrackPoint(RegionId, new UnityEngine.Vector2(X, Y));
    }

    /// <summary>
    /// One line the PLAYER wrote in her notebook — her own list, in her own order.
    ///
    /// <para>Flat scalars, the <see cref="NavWaypointDto"/> / <see cref="HullInstrument"/> precedent:
    /// JsonUtility cannot do nested or nullable, and a note is human-readable in the on-disk JSON
    /// this way.</para>
    ///
    /// <para><b>⚠ NOTHING MAY NORMALISE <see cref="Text"/>.</b> Not the migration, not a loader, not
    /// a "tidy" pass: no trimming, no truncation, no re-encoding, no collapsing of whitespace. This
    /// is the one field in the save file that is the player's own prose rather than the game's
    /// record of itself, and the only correct transformation is none. A cap belongs at the point of
    /// ENTRY, where she can see it happen, never at rest — which is also why this DTO deliberately
    /// does NOT follow nav's <c>HealNavData</c>, the one part of its precedent that does not apply.
    /// <c>SaveMigrationV11Tests</c> pins it with prose that a tidying pass would visibly damage.</para>
    ///
    /// <para><b>No id, deliberately.</b> Order in <see cref="SaveData.PlayerNotes"/> IS the order on
    /// her page, exactly as nav's rows are positional. If a stable handle is ever needed — reordering
    /// by drag, say — an id is an append-only field away.</para>
    /// </summary>
    [Serializable]
    public struct PlayerNoteDto
    {
        /// <summary>What she wrote. Never normalised — see the type remarks.</summary>
        public string Text;

        /// <summary>Does this line carry a checkbox at all? The kit distinguishes a PROSE line (no
        /// box, runs the full title width) from a TASK line (the shared checkbox, text at step
        /// width), so the two are different drawings and not merely different states.</summary>
        public bool IsTask;

        /// <summary>Ticked. Meaningless unless <see cref="IsTask"/> — a prose line has nothing to
        /// tick — and preserved rather than forced, so toggling a line between prose and task does
        /// not silently lose the tick.</summary>
        public bool Done;
    }

    /// <summary>
    /// One instrument owned against one hull — the per-hull twin of the presence-only
    /// <see cref="SaveData.OwnedGear"/> wallet. Kept as a FLAT (hull, instrument) pair rather than a
    /// nested id list per hull, following the <see cref="PlacedTrapDto"/> flat-scalar precedent: it stays
    /// JsonUtility-friendly and human-readable in the on-disk JSON, and fitting another instrument to a
    /// hull is one more row rather than a reshaped record.
    /// </summary>
    [Serializable]
    public struct HullInstrument
    {
        /// <summary>Stable hull id the instrument is fitted to (e.g. "boat.skiff"). Instruments are
        /// physically bolted into ONE boat's dash — only the watch is carried between hulls.</summary>
        public string HullId;

        /// <summary>Stable instrument id (e.g. "instrument.depth_sounder"). Append-only (rule 2); the
        /// canonical list is <c>BoatEquipment</c>'s consts.</summary>
        public string InstrumentId;

        public HullInstrument(string hullId, string instrumentId)
        {
            HullId = hullId;
            InstrumentId = instrumentId;
        }
    }

    /// <summary>
    /// One hull's persisted sounder preferences — the flat, JsonUtility-friendly record of
    /// <see cref="Core.SounderPrefs"/> keyed by hull id. Flat scalars for the same reason
    /// <see cref="HeldCatchDto"/> flattens its freshness triple: clean JSON, no nested containers.
    /// </summary>
    [Serializable]
    public struct SounderPrefsDto
    {
        /// <summary>Stable hull id these preferences belong to.</summary>
        public string HullId;

        /// <summary>Shallow set-point in METRES (unit-independent — see <see cref="Core.SounderPrefs"/>).</summary>
        public float AlarmMetres;

        /// <summary>Is the shallow alarm armed?</summary>
        public bool Armed;

        /// <summary>Display in feet rather than metres.</summary>
        public bool Feet;

        /// <summary>Amber night backlight rather than the day panel.</summary>
        public bool Night;

        /// <summary>
        /// The fish finder's vertical scale in METRES — NEW at schema v9 (ADR 0025 S3).
        ///
        /// <para><b>⚠ A v8 row deserialized under this struct arrives with 0, and 0 is not a small range —
        /// it is a divide-by-zero</b> (the contour and every mark are drawn at <c>depth / range</c>). The
        /// v8→v9 migration therefore HEALS a non-positive value to the shipped default rather than merely
        /// defaulting the field on new rows. See <see cref="SaveMigration"/>.</para>
        /// </summary>
        public float RangeMetres;

        public SounderPrefsDto(string hullId, in SounderPrefs prefs)
        {
            HullId = hullId;
            AlarmMetres = prefs.AlarmMetres;
            Armed = prefs.Armed;
            Feet = prefs.Feet;
            Night = prefs.Night;
            RangeMetres = prefs.RangeMetres;
        }

        /// <summary>This record as the runtime value.</summary>
        public SounderPrefs Prefs => new SounderPrefs(AlarmMetres, Armed, Feet, Night, RangeMetres);
    }

    /// <summary>
    /// What one hull has in her tank, in litres. Flat scalars, the <see cref="SounderPrefsDto"/>
    /// precedent: clean JSON, no nested containers.
    ///
    /// <para><b>⚠ Litres, and fuel-units are the same number</b> — §9.1's identity, stated in full on
    /// <c>BoatHullDef.FuelCapacityLitres</c>. There is no conversion anywhere and none should be added.</para>
    /// </summary>
    [Serializable]
    public struct HullFuelDto
    {
        /// <summary>Stable hull id this level belongs to, e.g. <c>boat.dory_outboard</c>.</summary>
        public string HullId;

        /// <summary>Litres aboard. Clamped to the hull's <c>FuelCapacityLitres</c> on load — a Def the
        /// owner has re-tuned smaller must not leave a boat carrying more than she can hold.</summary>
        public float Litres;

        public HullFuelDto(string hullId, float litres)
        {
            HullId = hullId;
            Litres = litres;
        }
    }

    /// <summary>
    /// One run of identical held catch: a species (by stable id — the Def is resolved at load, rule 2),
    /// how many, and the freshness clock all of them share (<c>FreshnessState</c>'s three fields, flat
    /// scalars for clean JSON — the <see cref="PlacedTrapDto"/> precedent). Units landed at different
    /// instants carry different clocks and therefore occupy different records; <see cref="Quantity"/>
    /// compresses the common same-haul case without ever merging distinct freshness.
    /// </summary>
    [Serializable]
    public struct HeldCatchDto
    {
        /// <summary>Stable species Def id (e.g. "fish.atlantic_cod"), resolved at load.</summary>
        public string SpeciesId;

        /// <summary>How many units share this exact freshness state (≥ 1).</summary>
        public int Quantity;

        /// <summary>Spoil banked as of <see cref="LastSettleGameSeconds"/> (FreshnessState.SpoilAccrued).</summary>
        public float SpoilAccrued;

        /// <summary>The clock instant the banked spoil is correct at (FreshnessState.LastSettleGameSeconds),
        /// full precision like <see cref="SaveData.GameTimeSeconds"/>.</summary>
        public double LastSettleGameSeconds;

        /// <summary>The <c>StorageMode</c> held since, as its stable int value (append-only enum).</summary>
        public int Mode;

        public HeldCatchDto(string speciesId, int quantity, float spoilAccrued,
                            double lastSettleGameSeconds, int mode)
        {
            SpeciesId = speciesId;
            Quantity = quantity;
            SpoilAccrued = spoilAccrued;
            LastSettleGameSeconds = lastSettleGameSeconds;
            Mode = mode;
        }

        /// <summary>This record's clock as the runtime <see cref="FreshnessState"/>.</summary>
        public FreshnessState Freshness => new FreshnessState(SpoilAccrued, LastSettleGameSeconds,
                                                              (StorageMode)Mode);
    }

    /// <summary>
    /// The persisted PLACEMENT record for one world-placed trap — the irreducible facts that cannot be
    /// recomputed (a player's placement choice), and nothing else. The trap's soak progress and catch are
    /// a deterministic function of <see cref="SaveData.WorldSeed"/> + <see cref="PlacementGameTimeSeconds"/>
    /// → now + the trap/bait Defs, so they are RECOMPUTED, never stored (rule 5), exactly as tide/wind are.
    ///
    /// <para>Shaped as a special case of the future world-placed-CONTAINER record
    /// (diegetic-ui-and-inventory §4.3): a stable instance id, a Def id, a position, a region, and a
    /// placement time are the same skeleton a placed bucket/rack would carry — a later container ADR can
    /// generalize this, but we keep it concrete and minimal now (ADR 0020, no generic system yet).</para>
    /// </summary>
    [Serializable]
    public struct PlacedTrapDto
    {
        /// <summary>Stable id UNIQUE PER PLACED INSTANCE (many traps of the same kind can be down at once).
        /// The sim keys this trap's deterministic soak stream on this id, so it must survive save/load.</summary>
        public string InstanceId;

        /// <summary>Stable Def id of the trap KIND (e.g. "trap.lobster_pot"), resolved against the
        /// ContentDatabase at load. The save carries the reference, never the trap's stats (rules 2/6).</summary>
        public string TrapDefId;

        /// <summary>World X position. Stored as two flat floats (not a Vector2) to keep the JSON clean and
        /// human-readable; <see cref="SaveData"/> stores no vectors, so this sets the flat-scalar precedent.</summary>
        public float PosX;

        /// <summary>World Y position (see <see cref="PosX"/>).</summary>
        public float PosY;

        /// <summary>Stable Def id of the bait loaded (e.g. "bait.herring"), or empty for an unbaited trap.
        /// What's baited drives what soaks — an irreducible placement fact, not derivable.</summary>
        public string BaitId;

        /// <summary>The game-clock instant the trap was placed, at full precision (matching
        /// <see cref="SaveData.GameTimeSeconds"/>). The anchor the deterministic soak is computed FROM;
        /// storing the anchor, not the result, is what keeps the catch recomputable (rule 5).</summary>
        public double PlacementGameTimeSeconds;

        /// <summary>Region id the trap lives in (scene-per-region, ADR 0004), so a trap in an unloaded
        /// region is still recorded and restored when that region loads.</summary>
        public string Region;
    }

    /// <summary>
    /// One bait kind the player owns, with a quantity. Bait is consumable (spent to arm a trap), so unlike
    /// the presence-only <see cref="SaveData.OwnedGear"/> wallet it carries a <see cref="Count"/>. A list of
    /// these is JsonUtility-friendly where a Dictionary is not (same reason <see cref="SaveFlag"/> is).
    /// </summary>
    [Serializable]
    public struct BaitStock
    {
        /// <summary>Stable bait Def id (e.g. "bait.herring").</summary>
        public string BaitId;

        /// <summary>How many of this bait the player holds.</summary>
        public int Count;

        public BaitStock(string baitId, int count)
        {
            BaitId = baitId;
            Count = count;
        }
    }

    /// <summary>
    /// One pot/trap kind the player owns, with a quantity — the counted-gear twin of
    /// <see cref="BaitStock"/> (pots are finite physical stock, so like bait they carry a
    /// <see cref="Count"/>, not just presence). Keyed by the stable TrapDef id, never the offer id —
    /// the save records WHAT you own; where you bought it is the economy's business. A list of these is
    /// JsonUtility-friendly where a Dictionary is not (the <see cref="SaveFlag"/> reason).
    /// </summary>
    [Serializable]
    public struct PotStock
    {
        /// <summary>Stable trap Def id (e.g. "trap.lobster").</summary>
        public string TrapDefId;

        /// <summary>How many of this pot kind the player OWNS (deployed + aboard + spare — the physical
        /// total; the free-to-set number is derived by <see cref="PotLocker"/>).</summary>
        public int Count;

        public PotStock(string trapDefId, int count)
        {
            TrapDefId = trapDefId;
            Count = count;
        }
    }

    /// <summary>Flat placement facts and progress from either end of a fishing longline.</summary>
    [Serializable]
    public struct PlacedLonglineDto
    {
        public string InstanceId;
        public string LonglineDefId;
        public string Region;
        public float EndAX;
        public float EndAY;
        public float EndBX;
        public float EndBY;
        public double SetGameTimeSeconds;
        public string BaitId;
        public int Tubs;
        public int HooksHauledFromA;
        public int HooksHauledFromB;
    }

    /// <summary>One longline tub kind's owned total; deployed tubs remain owned.</summary>
    [Serializable]
    public struct TubStock
    {
        public string LonglineDefId;
        public int Count;

        public TubStock(string longlineDefId, int count)
        {
            LonglineDefId = longlineDefId;
            Count = count;
        }
    }

    /// <summary>
    /// One consumable supply the player owns, with a quantity — the generic counted-stock sibling of
    /// <see cref="BaitStock"/>/<see cref="PotStock"/>, keyed by the stable SupplyDef id (e.g. "supply.ice").
    /// Generic on purpose: ice is the first, lids are next (§7.3's cold chain), and each is a Def asset, not
    /// another save field. A list of these is JsonUtility-friendly where a Dictionary is not (the
    /// <see cref="SaveFlag"/> reason).
    /// </summary>
    [Serializable]
    public struct SupplyStock
    {
        /// <summary>Stable supply Def id (e.g. "supply.ice").</summary>
        public string SupplyId;

        /// <summary>How many of this supply the player holds.</summary>
        public int Count;

        public SupplyStock(string supplyId, int count)
        {
            SupplyId = supplyId;
            Count = count;
        }
    }

    /// <summary>
    /// One persisted boolean flag, keyed by a stable string id (e.g. "met_ginny"). A list of these is
    /// JsonUtility-friendly where a Dictionary is not, and stays readable in the on-disk JSON.
    /// </summary>
    [Serializable]
    public struct SaveFlag
    {
        public string Key;
        public bool Value;

        public SaveFlag(string key, bool value)
        {
            Key = key;
            Value = value;
        }
    }
}
