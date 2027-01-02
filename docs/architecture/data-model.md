# Data Model

> The catalog of data-driven content types (ScriptableObjects) and the runtime save model.
> Full field-level designs live in the matching `design/` docs; this is the architectural map
> that keeps them consistent and parallel-authorable. See `adr/0003-data-driven-content.md`.

## 1. Authoring rule (read first)

**One entity = one ScriptableObject asset = one file.** New content is a new file, never an edit
to a shared list. This is what lets many agents add fish, boats, NPCs, and recipes at the same
time without merge conflicts. Every Def has a stable **string `id`** (e.g., `fish.atlantic_cod`,
`boat.cape_islander`) that is the canonical reference used in save data and cross-references —
**never reference content by Unity object name or file path.**

## 2. Definition types (the content catalog)

| Def (ScriptableObject) | Folder | Owns | Detailed design |
|------------------------|--------|------|-----------------|
| `FishSpeciesDef` | `Data/Fish/` | id, category, rarity, regions, depth band, tide/time/season/weather windows, gear/bait, size range, base value, supply elasticity, art ref, flavor, behavior flags | `design/fish-and-content.md` |
| `BoatHullDef` / `EngineDef` / `GearDef` / `InstrumentDef` | `Data/Boats/` | the composable parts of the 8-tier ladder: length, draught, hold (HU), crew slots, seaworthiness, handling, thrust, fuel (FU), cost, unlock | `design/boats-and-navigation.md` |
| `RegionDef` | `Data/Regions/` | id, display name, unlock gate, scene ref, tide profile, depth/seabed map ref, spawn tables, hazards, NPCs present, mood/palette grade, how many of its houses are for sale (`HousesForSale`, checked against the listed `HomeDef`s) | `design/world-and-regions.md` |
| `NpcDef` | `Data/NPCs/` | id, name, role, personality, art/paperdoll, home region, relationship config, quest hooks | `design/npcs-and-routines.md` |
| `ScheduleDef` | `Data/NPCs/Schedules/` | conditional 24h schedule blocks (time + tide/weather/season/weekday/story conditions) | `design/npcs-and-routines.md` |
| `CommodityDef` | `Data/Commodities/` | id, category, base price, demand curve, elasticity, perishability/spoilage | `design/economy-and-business.md` |
| `RecipeDef` | `Data/Resources/Recipes/` | **Shipped (cooking slice, 2026-11-14):** one recipe (`recipe.snake_case`): `Station` (open string id: `station.prep`, `station.cooktop`; later `station.salt_house` etc.), one input (`InputKind`: a `fish.*` species, a `FishCategory`, or an earlier recipe's output id), `OutputId` (`food.snake_case`), `WorkSeconds`, `HungerRelief` (0..1 of a meal, cooktop outputs only). Two-step cooking (owner ruling): prep takes raw catch, the cooktop takes a prep output. Looked up through the pure `RecipeBook` (species beats category, ties by lowest id). **Planned:** several inputs with quantities and a value multiplier for the facility recipes (salt cod, smoked, canned, oil, meal, packs), added append-only | `design/economy-and-business.md` §9.1 |
| `FoodDef` | `Data/Resources/Food/` | **Shipped (first food slice, 2026-11-15):** one edible thing (`food.snake_case`) describing an item by `ItemId` (`supply.*` shop food in the supply locker, `produce.*`, `fish.*`, or a `food.*` recipe output): `EdibleRaw`, `HungerRelief` (0..1 of a meal, eating one unit as it is; 0 when not edible raw), `PreppedId`/`CookedId` (recipe output ids; required cooked form when not edible raw), `EnergyKcal` (food follow-up: kcal of one unit, what it FEEDS the body; 0 = unstated, the relief's own energy; 0 when not edible raw). Produce foods must agree with their `ProduceDef` raw figures. Eaten through Core `FoodEater` (`GameServices.Food`) into `IBodyService.Eat(meals, energyKcal, ...)`, the one path (the body relieves hunger itself, fills the stomach so overeating is sick, and stores energy past what hunger was short of as mass), which publishes `AteFood`/`EatRefused` (reason code, no text) | — |
| `CookingStationDef` | `Data/Resources/CookingStations/` | **Shipped (kitchens and microwaves slice, 2026-11-16):** one kind of kitchen station (`cooking_station.snake_case`): `Kind` (append-only `Prep` 0 / `Stove` 1 / `Microwave` 2), `AcceptedStations` (the `RecipeDef.Station` ids it runs; the stove lists `station.cooktop` and `station.microwave`), `CookTimeMultiplier` (times `RecipeDef.WorkSeconds`; the microwave 0.25), `MicrowavableOnly` (take only foods whose new `FoodDef.Microwavable` is set, so raw food is refused), `ReachMeters`, `VerbLabel` and the bubble lines. Run by the Core `RecipeRunner` (`GameServices.Cooking`), which puts the output into the supply locker for `FoodEater`. Placed through the `CookingStationFixture` prefabs in `Prefabs/Props/Kitchen/`; the cook job is keyed by the fixture `_id`, so every placed instance overrides it with its own (owner scene or boat instance + fixture, e.g. `fixture.leblanc_house.stove`) and the content test refuses a prefab default or a repeat. Microwave recipes take `RecipeInputKind.Item` (3, any stock item by id). Running cook jobs are saved as v24 `SaveData.CookJobs` rows (station key, station id, recipe id, ready game time) through `CookJobSave`: written on start, removed on finish, loaded when the runner binds to a save (rebound on `GameLoaded`); a row whose recipe or station kind no longer exists is dropped as it loads. | `docs/design/boats-and-navigation.md` (galley) |
| `FacilityDef` | `Data/Commodities/Facilities/` | processing/storage buildings: throughput, capacity, staff slots, cost | `design/economy-and-business.md` |
| `VehicleDashDef` (Core) | `Data/Vehicles/Dashes/` | A vehicle's optional `vehicle_dash.*` card defines its size, dial range in m/s, drawing order and positions at each steering angle. |
| `DashPieceDef` (Core) | `Data/Vehicles/Dashes/` | Each `dash_piece.*` has an optional housing and ordered sheet cells driven by paint, speed, steering, throttle or individual indicators. |
| `StaffRoleDef` (Core) | `Data/Resources/Staff/` | **Shipped (crew slice R2, 2026-11-15):** one role aboard a boat (`role.snake_case`): `DisplayName`, `Summary`, `TaskIds` (`task.snake_case`: what the holder does; `task.helm` is the one the voyage calculator reads) and `WorkIds` (`work.snake_case`: the fisheries or cargo it is the specialist for). Twelve roles: skipper, mate, engineer, deckhand, cook, sternman, winchman, gallows hand, hatch hand, shucker, striker, lookout. Loaded through the pure `StaffRoleBook` (`FromResources`). Players and hired hands hold the same roles. **Planned (M3-05/06):** wage band, skills, AI routine template, and the shore roles (processor, hauler, seller, manager), appended | `design/crew-roles-and-trip-limits.md`; `design/economy-and-business.md` §5.1 |
| `BoatVoyageDef` (Core) | `Data/Boats/Voyages/` | **Shipped (crew slice R2):** one per hull (`voyage.<hull>`), naming its hull by `HullId`: `LongestTrip` (`TripKind` Day/Overnight/Week/Month, before bunks), `MinCrewDay/Overnight/Week/Month`, and `Work[]` (`VoyageWorkRequirement`: `WorkId`, `MinCrew`, `RequiredRoleIds`), plus two notes for the owner (`RealWorldCrew`, `LimitedBy`). It authors **no maximum**: the day limit is `BoatHullDef.CrewSlots` and the overnight limit is the hull interior's `sleep` anchors read through `BunkCount.Of`, so a new berth (as PR 1228's second berths did) moves every limit without editing a record. Joined to its hull by the Boats `BoatVoyageCatalog` into a plain `VoyageSpec` that the pure `VoyageLimits.Check` and the in-memory `ICrewRoster` (`GameServices.Crew`, not saved yet) read. Policy knobs (hand bunk-sharing, shipped ON by owner ruling 2026-11-15; nights per trip kind; month needs a hired skipper, shipped OFF by the same ruling) are the `GameConfig.Crew` block | `design/crew-roles-and-trip-limits.md` |
| `BuyerDef` / `ContractDef` | `Data/Commodities/Buyers/` | market buyers, standing contracts, reputation requirements | `design/economy-and-business.md` |
| `LicenseDef` | `Data/Licenses/` | id, display name, fee (₲), permitted species/gear (St Peters opening — the minimal money-only licence; eligibility tower is later) | `design/progression-and-housing.md` §2.2 |
| `ShipwrightOffer` | `Data/Shipwright/` | a boat offered for sale: boat id, price, `StartsDamaged` + `RepairCost` (the damaged-dory buy+repair) | `design/economy-and-business.md` |
| `GearOffer` | `Data/Gear/` | the *economic* side of a purchasable gear item: id, display name, price (the rod/shovel/bucket). The gear *capability* (Gear flag, hold capacity) is gameplay-systems' | `design/economy-and-business.md` |
| `BaitDef` / `GearDef` | `Data/Gear/`, `Data/Bait/` | gear/bait that gate catch resolution | `design/fish-and-content.md` |
| `PropertyDef` | `Data/Regions/Property/` | houses & commercial lots: purchase, upgrade tiers, furnishing slots, comfort | `design/progression-and-housing.md` |
| `KeySceneDef` | `Data/KeyScenes/` | one key scene's placements, per variant (`today` first): piece id, kit and piece, at, z and what it stands on (ground, deck), facing, sort line, the words ids its boards carry. Placements belong to the scene, not the piece's Def, so one piece type can stand in many places; `StPetersLayerRefresh` writes them into the scene | the art desk's key-scene return (`scene.json`) |
| `WordsTableDef` | `Data/Words/` | the words a sign, name board or notice shows, by string id (`words.snake_case`); boards bake blank, so renaming a place changes a string, never a pixel | — |
| `RegionTerrainPlanDef` | `Data/Terrain/StPetersPlan/` | one region's terrain plan: seed, reference line, section feathers and warp, tide frame, bed rules, the lists of its coast, pond, stream, creek, pan, path and biome Defs, and the live walls' chunk cut (`WallToeSpanMetres`: St Peters 1 m; 2 m, the builder's own, elsewhere) | `design/st-peters-terrain-pass-9.md` §8.1 |
| `CliffWallDef` | `Data/Terrain/StPetersWalls/` | one cliff wall (`wall.stp_NNN`; append-only: a cut piece records `SplitFrom`, a retired or held id keeps its file): status, rock, class, aspect, batter, the wall it follows; per station its brow, toe, drop and toe height, its k on the wall it came from (`Stations`) and where its lines came from (`Kept`, `Measured`, `Interpolated`); optionally `TextureBrow`, the line its texture runs along where a top moved out | the class's own summary |
| `TraitDef` | `Data/Resources/Traits/` | one character trait (`trait.snake_case`): display name, one-line description, and a list of `TraitModifier`s, each a `TraitStat` (append-only enum: `WalkSpeed` 0, `SellPrice` 1, `BiteWait` 2), a kind (`Multiplier`: the value is a factor; `Additive`: the value is added to the factor) and the value. Additives on one stat sum, then multipliers apply; no drawbacks (the content validation test refuses one). Read only through `ITraitService` (owner-directed 2026-11-14) | `architecture/tech-architecture.md` §3, "Character traits" |
| `WashStationDef` | `Data/Resources/WashStations/` | one kind of wash station (`washstation.snake_case`; one asset per kind): `Kind` (append-only: `Sea` 0, `Sink` 1, `Shower` 2, `Bath` 3, `Toilet` 4), `CleanRatePerGameHour` (dirt removed per game hour), `Ceiling` (how clean it can get you, 1 = fully; strictly ordered sea < sink < shower/bath, pinned by `WashStationContentTests`), `PullsBothWays` (the sea only: also salts a cleaner player down to its base), `SitOnly` (the toilet: a seat with no function), `NeedsWater`/`NeedsPower` (no signal reads them yet). A station in the world is just this id plus an anchor, wherever it stands; read through `ICleanlinessService` (owner ask 2026-11-15) | `docs/world/washrooms-plan.md` |
| `WashroomDef` | `Data/Resources/Washrooms/` | one washroom TYPE (`washroom.snake_case`): `Kind` (append-only: `Bathroom` 0, `Outhouse` 1, `BoatHead` 2), its fixtures (`WashStationDef` refs), `HasDoor`, `DoorOpens`, `DoorFrameSeconds` / `DoorHoldOpenSeconds` (the drawn door's swing and the beat it stands open as he passes; presentation only, never saved), `DoorReachMeters` (how close to the front of the door he must stand to be offered the seat, so only from the door side), and the `Prefab` the placement lane stands (empty until authored). Ships `washroom.outhouse` only | `docs/world/washrooms-plan.md` |
| `NeedReactionDef` | `Data/Resources/NeedReactions/` | what villagers may say when a need shows (`reaction.snake_case`): the `Need`, the stage it starts `AtStage`, the `ReplyTone` (append-only: `Warm` 0, `Cranky` 1, `PutOff` 2) and the lines (one bubble each). Ships `reaction.stinky`; the dialogue lane picks a line when `NeedsNotice.ToneNow()` matches | `docs/world/washrooms-plan.md` |
| `CropDef` | `Data/Resources/Farming/Crops/` | one crop (`crop.snake_case`): sowing and harvest windows as season + day (never wrapping the year), days to mature, till lead, tend interval, harvest spread, stage thresholds, per-cell visual wobble, yield per cell, the `produce.*` item it yields. A plot's stage is a pure function of (plot, crop, world seed, day) through `FarmMath`; nothing is saved | `design/npcs-and-routines.md` |
| `FarmPlotDef` | `Data/Resources/Farming/Plots/` | one farm plot (`plot.snake_case`; the id also seeds its sowing days): region, area (empty + `AreaIsPlaceholder` until placed), cells, crop rotation by year (empty entry = rest year), tender NPC ids (`TendersArePlaceholder` while uncast), player access (`TendersOnly` 0, `OpenToHelp` 1, `SideJobByApproval` 2, `ForPurchase` 3; append-only) with approver and price | `design/npcs-and-routines.md` |
| `ProduceDef` | `Data/Resources/Farming/Produce/` | one farm produce item (`produce.snake_case`): display name, base value (₲), eaten raw?, raw hunger relief and the prepped relief it must stay under (shares of one meal, the recipe scale). Storage, eating and recipes join later | — |
| `IslandGoodDef` | `Data/Resources/IslandSupply/Goods/` | one good St Peters uses and does not make (`islandgood.snake_case`): source (`MainlandOverBar` 0, `BySea` 1, `Island` 2; append-only), unit label, daily island use in that unit, daily carried mass (kg) and volume (L) packaging included, player allowance as a share of island use, winter factor, real container, basis. Summed by the Core `SupplyPlanMath`; nothing consumes or stocks it yet | `design/island-supply.md` |
| `CarrierDef` | `Data/Resources/IslandSupply/Carriers/` | one carrier (`carrier.snake_case`): kind (`Carried` 0, `Pulled` 1, `VehicleRack` 2, `Trailer` 3, `VehicleBed` 4, `LoaderAttachment` 5, `Container` 6, `Pallet` 7; append-only), practical load kg, maker's rating kg (≥ practical), volume L, tare kg, basis. A load fits only when both mass and volume do | `design/island-supply.md` |
| `SupplyRoleDef` | `Data/Resources/IslandSupply/Roles/` | one supply run (`supplyrole.snake_case`): crew NpcDef ids (+ placeholder flag), people crossing, carrier ids (repeat for two), trip mode (`SameWindowRoundTrip` 0, `StayOver` 1, `MainlandOnly` 2; append-only), cadence days (0 = as needed), market day?, sand and road speed (m per real second), gut wade limit (m), town loading time (game h) | `design/island-supply.md` |
| `BulkMaterialDef` | `Data/Resources/IslandSupply/Bulk/` | one loose material for a bucket or tub (`bulk.snake_case`): bulk density kg/L. A fill is min(volume × density, mass limit) | `design/island-supply.md` |
| `IslandSupplyConfig` | `Data/Resources/IslandSupply/` | the one St Peters supply route config (no id): the island region whose tide gates the bar, bar length, crest and gut-bed elevations (pinned equal to `StPetersBuilder`), gut position and width, island path and mainland road legs, the run day's start and end hours, the store buffer days, the search step. The windows come from the region's tide through `TideModel`, never a copy | `design/island-supply.md` |
| `RelationshipTieDef` | `Data/Resources/Relationships/Ties/` | one starting tie between two villagers (`tie.<a>__<b>`, the `npc.` prefixes dropped, `NpcA` sorting before `NpcB` so a pair is authored once): the two `NpcDef` ids, a hidden `StartingStrength` and a writer's note. Villagers with no tie start strangers to all. Read only through `IRelationshipService`; never shown to the player as a number, bar or hearts (owner ruling 2026-11-14) | `architecture/tech-architecture.md` §3, "NPC relationships" |
| `RelationshipConfig` | `Data/Resources/Relationships/` | the one relationship config: strength bounds and stage edges (`Rival`, `Strained`, `Stranger`, `Acquaintance`, `Friend`, `Close`; no romance stage) and the rule table, one `RelationshipRule` per `RelationshipEventKind` (points per unit, a per-pair daily cap, whether it may make rivals) | `architecture/tech-architecture.md` §3, "NPC relationships" |
| `GameConfig` | `Data/Config/` | global tunables: day length, tide constants, season length, economy constants, stamina rates | several |
| `BoardingRulesDef` | `boarding_rules.default` (Resources `Boarding`) | Who may step onto somebody else's boat: the friendship it takes, when boarding closes and when a visitor is walked ashore before she leaves (game minutes), and the skipper's three lines. The rule is `Boarding`; nothing is saved. |

> `GameConfig` centralises balance numbers so the owner / `economy-sim` can tune feel without
> touching code. Treat magic numbers as a smell — promote them here.

> **Wall format change (terrain PR 5w, St Peters' 1 m cut; made under the `lead-architect` hat).**
> `CliffWallDef.Stations` went from `int[]` to `float[]`: a k that is not whole is an *interpolated*
> station, set between the whole stations either side of it, and its `BrowFrom`/`ToeFrom` read
> `CliffStationSource.Interpolated` (new, `= 2`). It adds no face of its own: `CliffWallSurface` draws
> it as a slice of the face its whole neighbours draw, so a re-cut moves no rock. `CliffWallDef.TextureBrow`
> (optional) and `RegionTerrainPlanDef.WallToeSpanMetres` are new. No asset needed a migration: Unity
> reads an old asset's whole ks into the float field as they were, an absent `TextureBrow` reads empty
> (the texture runs along the brow), and an absent `WallToeSpanMetres` reads 2 m, the cut every wall had.
> Nine Mile Creek's walls and plan are untouched.

## 3. Cross-references use ids, and resolve through `ContentDatabase`

A `RegionDef` lists the fish in its spawn tables by **id**, not by direct object reference where
it would create asset-coupling that complicates parallel authoring. `ContentDatabase` loads all
Defs at boot and resolves ids → objects. This keeps any one asset editable without dirtying others.
(Direct `ScriptableObject` references are fine for tightly-coupled, same-owner data; use ids across
module/owner boundaries.)

## 4. Runtime / save state (what's mutable vs authored)

Defs are **immutable authored data** (never written to at runtime). Mutable runtime state lives in
plain serializable DTOs owned by `SaveService` (`architecture/tech-architecture.md` §6):

| Saved state | Holds | Keyed by |
|-------------|-------|----------|
| `PlayerState` | position, region, money (₲), stamina, skills, licenses, hold/inventory | — |
| `FleetState` | owned boats: hullId, fitted engine/gear/instrument ids, upgrades, damage, hold contents | boat instance id |

> **Save schema v2 (St Peters opening)** — `SaveData` gained three append-only lists at v2:
> `OwnedLicenses[]` (the licence wallet, backing `ILicenseService`), `RepairedBoats[]` (which owned
> hulls have been repaired → usable; a boat bought damaged is owned but unusable until its id lands
> here), and `OwnedGear[]` (purchased gear ids: rod/shovel/bucket). The `v1→v2` migration is additive
> (empty new lists) and marks every already-owned boat repaired so a pre-v2 save's boat stays usable.
> Cross-lane (`SaveData`/`SaveMigration` are Core/lead-architect) — flagged for review.
| `EconomyState` | per-commodity supply level & price history, active contracts, business ledger | commodityId |
| `BusinessState` | owned facilities, staff roster (roleId, skill, morale, wage, assignment), production queues, logistics routes | facility/staff instance id |
| `WorldState` | region reveal/fog, quest & story flags, NPC relationship scores | regionId / npcId / flagId |
| `WorldClock` | `worldSeed`, `gameTime`, season/year | — |

> **Crew roster (crew slice R2, 2026-11-15): NOT saved yet.** `ICrewRoster` (`GameServices.Crew`) holds
> who is aboard which boat (a caller-chosen boat key, the hull id) and in which role (`CrewMember`:
> member id, `Player` or `HiredHand`, role id), in memory only. A later save bump owns persisting it;
> when it does, the record is the boat key, the hull id and the member list, and nothing the calculator
> derives (day max, overnight max, bunks) is stored: those are recomputed from the Defs.

> **Save schema v8 (helm instruments, ADR 0030)** — `SaveData` gained two append-only lists at v8:
> `HullInstruments[]` (flat `(hullId, instrumentId)` rows — the first PER-HULL ownership record; an
> instrument is bolted into one boat's dash, not carried) and `HullSounderPrefs[]` (per-hull sounder
> preferences: set-point, armed, units, night). Both are **sparse**: a hull with no rows carries its
> `HelmConsoleDef`'s authored default fit, so the `v7→v8` migration is a pure addition and every
> existing boat comes out exactly as authored. Read/written only through `InstrumentLocker` (Core).
> The **resolved fit** (`BoatEquipment.EffectiveFit`) and the **depth reading** are recomputed, never
> stored. Cross-lane (`SaveData`/`SaveMigration` are Core/lead-architect) — ADR 0030.

> **Save schema v9 (the fish finder's range, ADR 0025 S3 / ADR 0030 amendment)** — `SounderPrefsDto`
> gained ONE field at v9: `RangeMetres`, the finder's vertical sonar scale in metres. No new list and no
> new shape — fitting a fish finder is still one more `(hullId, instrumentId)` row in the v8 shape. The
> `v8→v9` step **heals** rather than merely defaults: a v8 row read under the v9 struct arrives with
> `RangeMetres = 0`, and zero is a divide-by-zero (every mark and the bottom contour are drawn at
> `depth / range`), so the step repairs any non-positive range to
> `FishFinderSettings.Default.DefaultRangeMetres`. The finder keeps the depth sounder's shallow alarm
> unchanged, which is why the bump is exactly one field.

> **Save schema v13 (the rest anchor, [ADR 0037](../adr/0037-rest-anchor.md))** — `SaveData` gained
> FOUR append-only scalars at v13, which only mean anything together: `RestRegion`, `RestLevel`,
> `RestPosX`, `RestPosY` — where the player last went to sleep, so a load wakes them there instead of
> at the authored spawn. Read and written only through `RestLocker`, as one `RestAnchor`.
> **Region-stamped for the reason every position in this file is** (ADR 0004 — a world position only
> means anything inside its own region's frame), and **storey-stamped** because ADR 0036 made a second
> floor a *layer* over the same footprint: the one authored player bed is upstairs at Ginny's, directly
> above her front room, so a position-only anchor would restore the right coordinates into the wrong
> room. `RestRegion == ""` is **"has never turned in"** — a new game, every save older than v13, and
> the fallback for an unreadable anchor — under which the player wakes at the spawn exactly as before.
> The `v12→v13` step **drops but does not repair**: an anchor whose position is not a finite number is
> cleared (there is no honest place to invent), while a region or storey the loader merely cannot vouch
> for is left alone and declined at the point of use.

> **Save schema v15 (the player's own build, [ADR 0051](../adr/0051-building-a-person-without-js.md))** —
> `SaveData` gained ONE field at v15: `PlayerRecipe`, a `CharacterRecipe` of rig keys (a build id, a fit
> id and the rig's twenty fields, as strings). It is written only through `IPlayerAppearance.Commit`; a
> preview never reaches it. **Keys, not colours**, for the `WornOutfitId` reason: a ramp the art
> director retunes follows into every save. EMPTY is the body as baked, which is a new game and every
> save older than v15, so the `v14→v15` step adds the empty recipe and nothing else. `WornOutfitId` (v12)
> stays where it is, because it recolours the sprite layer, which the mesh never drew. No recipe is
> healed against shipped content: the builder refuses a stale key out loud at the point of use (the
> v13 reasoning). What a recipe resolves to, a baked body and its ramps, is recomputed from the
> shipped tables and never stored.

> **Save schema v18 (character traits, owner-directed 2026-11-14)** — `SaveData` gained ONE field at
> v18: `PlayerTraits`, the ids of the `TraitDef`s the player picked (two, `GameConfig.TraitPicksPerCharacter`),
> in pick order. It is written only through `ITraitService.SetPlayerTraits`. **Ids, not numbers**: the
> bonus is read from the shipped Def every time, so the owner retuning a trait follows into every save.
> EMPTY is no traits, which is a new game and every save older than v18, so the `v17→v18` step adds the
> empty list and nothing else. An id no shipped trait claims is ignored by the maths, never healed away.
> In co-op each player will hold their own list; only the acting player's traits apply to an action.

> **Save schema v20 (the whole sleep place, owner ruling 2026-11-15: "Reloading restarts the day where
> you last slept. A sleep is a save.")** — `SaveData` gained EIGHT append-only scalars beside the v13
> anchor: `RestBedId` (the bed or bunk's stable fixture id), `RestWokeAtSeconds` (the game time the
> sleep ended), and, for a bunk aboard, `RestAboard`, `RestBoatHullId`, `RestBoatRegion`,
> `RestBoatPosX`, `RestBoatPosY`, `RestBoatRotation` (the boat root's pose as its transform held it).
> Read and written only through `RestLocker.Place` / `RestLocker.StampPlace`, as one `SleepPlace`
> (Core/Save/SleepPlace.cs); `RestLocker.Forget` clears all twelve. **Every position is in its named
> region's own scene frame**, so a shared world frame (a per-region offset) maps it with no new field.
> The `v19→v20` step reinterprets nothing: a v13..v19 bed anchor still wakes the player in that bed, a
> save with no anchor still wakes at the default spawn, and the new fields take honest empties (no bed
> id, woke-at 0 = unknown, not aboard). On load `RestWakeRestorer` applies a same-region place ashore;
> a place in ANOTHER region, or ABOARD a boat, is not applied in the wrong frame but handed to the
> `SleepPlaceWakeRequested` signal for the travel rig to honour, and the spawn stands until it does.

> **The chosen sleep (no schema step; owner ruling 2026-11-15: "Player chooses sleep duration. Time
> moves fast … cancel with a button. Maximum 8 hours")** — the save gains nothing: the wake instant is
> already `gameTime`, and `SleepPlace.WokeAtSeconds` records it. The flow is `SleepFlow` (Core/Save):
> lie down → choose → asleep (the clock is fast-forwarded with `IGameClock.FastForwardTo` at
> `GameConfig.SleepGameHoursPerRealSecond`) → wake on its own at the chosen instant or early on a
> press, and EVERY wake writes the save. Tunables: `GameConfig.SleepMinHours`, `SleepMaxHours` (held
> under `SleepPlan.RulingMaxHours` = 8), `SleepStepHours`, `SleepGameHoursPerRealSecond`;
> `NeedsSettings.SleepReliefPerGameHour` (tiredness falls this much per hour actually slept, from its
> bedtime level, stamped at the wake; hunger keeps its own stamp and rises on the clock). **Mid-sleep
> the save service refuses every write**, so a quit or an autosave during a sleep keeps the last
> completed sleep. `RestQuorum` (Core/Save) is the multiplayer seam: one of one today, one sleeper per
> bed id.

> **Save schema v21 (the body, owner ask 2026-11-15: frame, weight, metabolism, overeating)** —
> `SaveData` gained THREE fields: `PlayerBody` (a `PlayerBodyDto`: `Frame` 0..1 and `HeightScale`, chosen
> once in the creator with `ShapeChosen`; `MassKg` + `MassSinceGameSeconds`; `StomachMeals` +
> `StomachSinceGameSeconds`), `Messes` (a list of `MessRecordDto`: stable `mess.N` id, region id, position
> in that region's own frame, game time) and `NextMessSerial` (ids are never reused). Mass and stomach
> are (value, instant) pairs like a need: the value now is recomputed from the clock by `BodyMath`, and
> settled at every save write beside the needs. **Negative = unset** on frame, height and mass, which reads
> as the config default frame, height scale 1 and that body's lean mass: the reference body whose hunger
> rate and walk speed are exactly the needs slice's, so the `v20→v21` step writes the unset body and an
> empty mess list and an existing player changes nothing on load. A mess leaves the save only through
> `IMessRegistry.CleanUp`. Written only through `IBodyService` and `IMessRegistry` (Core/Body).
> **Body slice 2 rides the same v21** (strength and cardio, owner asks 2026-11-15): `PlayerBodyDto` also
> holds four `FitnessStateDto`s, `Grip`, `Back`, `Legs` and `Cardio`, each a (level, instant) pair plus the
> remembered `Peak` (muscle memory, never fades), `MaintainedAtGameSeconds` (the grace runs from it) and
> `PendingDose`. Untrained (level 0, instants negative) is the default and today's player exactly. Levels
> are read off the clock by `FitnessMath`, settled at save writes and rebased on a seek, like the mass.
> Effort is content: `ActivityDef` (`activity.*`, Resources/Activities: kcal above rest per minute or rep,
> training per fitness kind, equipment, an optional game signal) and `GymEquipmentDef`
> (`gym_equipment.*`, Resources/GymEquipment), one asset each with ledger entries. Work and the gym both
> report through `IBodyService.ReportActivity`, which raises hunger through `INeedsService.Spend`.

> **Save schema v22 (cleanliness, the third need, owner ask 2026-11-15)** — `SaveData` gained ONE field
> at v22: `PlayerCleanliness` (`PlayerCleanlinessDto`, Core/Cleanliness): the `Dirt` (0 clean .. 1
> filthy) at `SinceGameSeconds`, plus the stretch going on since `StretchSinceGameSeconds`: an
> `Activity` (`DirtActivity` as its integer; append-only enum: `None` 0, `HardWork` 1, `FishHandling` 2,
> `Bait` 3, `ClamDigging` 4, `FarmWork` 5, `EngineWork` 6, `Gym` 7) or a `WashStationId`. Like a need,
> the dirt NOW is worked out from the clock (`CleanlinessMath.DirtAt`), settled at every save write and
> rebased (stretch ended) on a clock seek. The `v21→v22` step (after the body's v21) writes clean, idle, anchored at the save's
> own time; a new game starts clean and unanchored. Written only through `ICleanlinessService`.

> **Save schema v23 (the food stores, kitchens slice 1, owner ask 2026-11-15)**: `SaveData` gained
> `KitchenStores`, a list of `KitchenStorageStateDto` (Core/Kitchen/KitchenStoresDto.cs). Each row is
> one pantry, cooler or fridge:
>
> - `Key`: where it stands. Aboard this is `fixture.boat.<owned boat id>/<interior id>.<anchor id>`
>   (`BoatInteriorKitchen.StoreKey`): it names the BOAT, not the hull, so two boats of one hull keep
>   two coolers and a store's contents stay with her across a hull swap. A building names its own key.
> - `StorageDefId`: the `KitchenStorageDef` it is.
> - `IceRunsOutAtGameSeconds`: a cooler's melt instant, or −1 when no ice is packed.
> - `IceOutAnnounced`.
> - `Powered`: a fridge's power at the last settle.
> - `Stacks`: lots of `KitchenStackDto`, each an item id, a count and the lot's freshness clock (the
>   `HeldCatchDto` shape).
>
> The cold is **stamped, not ticked**. The ice left is a pure function of the melt instant and the
> clock. A fridge's power change is banked at the slow tick. So settling once across a sleep lands
> where stepping does (rule 5). Read and written through `KitchenStores` and `KitchenStorageModel`.
> The `v22→v23` step (after the body's v21 and cleanliness's v22) adds an empty list, so no food is invented and no ice packed. The unconditional
> repair drops null or keyless rows and empty lots.
>
> The content side is `KitchenStorageDef`, one asset per store under `Resources/Kitchen/Storage`
> (`kitchen_storage.pantry_locker`, `.pantry`, `.cooler`, `.fridge`). It holds the kind, the
> capacity, the cold mode and the ice dials. The tunables are `GameConfig.Kitchen` (`KitchenSettings`).
>
> There are two named Core seams with honest defaults, on `GameServices`:
>
> - `KitchenPower` (`IKitchenPower`): defaults to every fridge powered.
> - `FoodPerishability` (`IFoodPerishability`): defaults to nothing spoiling. The food slice's
>   `FoodDef` resolver is assigned here.
>
> **The owned-boat id** (`OwnedBoatId`, Core/Boats): main's fleet keys an owned boat by its hull id
> (`OwnedBoats`, `ActiveHullId`, fuel, instruments) and owns at most one per hull, so the first boat of a
> hull has the owned-boat id = its hull id. A fleet that owns a second mints `<hull id>#2`, `#3`, … (the
> lowest free number; `OwnedBoatId.Mint`) and records it with the boat. An owned-boat id never contains
> `/`, so a boat's stores are found by the prefix `fixture.boat.<owned boat id>/`.
>
> **Sale rule** (`KitchenStores.ClearOutBoat`): selling a boat never silently deletes her food. Each of
> her stores is settled to the sale instant and emptied: the food lots, each with its own freshness
> clock, are handed back to the sale flow for the player, the whole unmelted ice bags go back to the
> supply locker (a bag already melting stays), and `KitchenBoatClearedOut` announces both; only then are
> her store rows removed. A hull SWAP moves nothing. Main has no sale flow yet; the one that lands calls
> this before dropping the boat from the fleet.

> **Save schema v24 (owner: "Save v24 yes", 2026-11-16)**: `SaveData` gained four append-only lists
> (rows in Core/Save/SaveRowsV24.cs). The `v23→v24` step gives each an empty list (an older game never
> recorded any of them, so nothing is invented); the unconditional repair drops rows that can never be
> found or used again (`HealV24Rows`).
>
> - `CaughtSpecies` (`CaughtSpeciesDto`: `SpeciesId`, `DisplayName`, `Count`, `ReleasedCount`,
>   `RecordWeightKg`): the Notebook's catch record, one row per species in first-caught order. **Wired.**
>   `CatchRecordLog` loads it when it binds to the live save and writes each counted catch's row back
>   (`CatchRecordSave`). The hand catch and the stow handoff are not saved. A second row for a species is
>   dropped by the repair; released is held inside 0..count; an unreadable record weight reads 0 (unknown).
> - `NpcGiftDays` (`NpcGiftDayDto`: `NpcId`, `DayIndex`, `Count`): the gifting daily limit, today's rows
>   only. **Data only**: the gifting lane captures and restores `GiftLedger.Shared` through it.
> - `CookJobs` (`CookJobDto`: `StationKey`, `StationId`, `RecipeId`, `ReadyAtGameSeconds`): what is cooking
>   on a placed station. **Data only**: the kitchens lane writes and restores `RecipeRunner` jobs.
> - `HullLoranWaypoints` (`LoranWaypointDto`: `HullId`, `Number`, `ChainId`, `SecondaryA`, `SecondaryB`,
>   `TdA`, `TdB`): each hull's Loran numbers, as time differences, never positions. **Data only**: the
>   Loran instrument host fills a `LoranWaypointStore` from it (`ToWaypoint` / `From`).
>
> **Considered and not added at v24:** the autopilot purchase rides the existing per-hull
> `HullInstruments` (`InstrumentLocker.Add/Owns` with an instrument id), the way the Loran receiver and
> the sounder do; cleanliness and washing already ride `PlayerCleanliness` (v22), and the wash stations
> store nothing of their own.

> **Save schema v25 (storage with memory, owner 2026-11-17: "give them storage with memory at ginnys,
> but give them more storage with the camper and small shed")**: `SaveData` gained one append-only list,
> `StoredContainers` (`StoredContainerDto`: `Key`, `ContainerDefId`, `Items`, `Catch`; each `StoredItemDto`:
> `ItemId`, `InstanceId`, `Count`, `IsInstance`, `Units`; rows in Core/Save/SaveRowsV25.cs). One row per
> non-empty container, keyed by its stable `storage.snake_case` id (`StorageIds`; the same id the
> container lists under in Core `PlayerStorage`). A world object (a rod) is an instance row naming the
> scene tool's authored id, so a load MOVES that same tool into the rack and never spawns a copy; a
> counted lot is one row per item kind. One object is in one place (storing it elsewhere moves the row),
> an emptied container leaves no row, and capacity is the caller's Def, never saved. Read and written
> through `StoredContainers`. The `v24→v25` step adds an empty list (nothing invented); the unconditional
> repair (`HealStoredContainers`) drops keyless containers and unusable items, folds a repeated key into
> the first, keeps only the FIRST occurrence of an instance id that repeats (in two containers or twice in
> one), and drops empty rows. A tool in someone's hands is in no container: any lift removes its row. A container that is a catch hold keeps its catch in the row's `Catch`
> list (`HeldCatchDto`, the same records Ginny's freezer keeps in `FreezerCatch`, via `HoldCatchCodec`):
> the camper's chest freezer (`CamperFreezer`, `FreezerDef` `freezer.camper_freezer`, 40 units, fixed id
> `storage.stpeters.camper_freezer`) takes landed catch frozen, as Ginny's does; the repair drops catch
> records with no species or quantity and folds them with the rest. **Food is not here**: the camper's
> fridge and pantry are `KitchenStorageDef`s whose state rides the v23 `KitchenStores` rows under their
> `storage.*` key. Gated stores name a deed (`DeedHomeId`, on `StowageDef`, `FreezerDef` and
> `KitchenStorageDef`); `StorageAccess`
> keeps them shut until `HomeDeeds` says the home is his. The plan of ids, Defs and Ginny's placements is
> `App/Editor/HomeStoragePlan.cs`.

> **Save schema v26 (store purchases, paid special orders, the shopping bag: ONE bump for the three,
> owner 2026-11-23)**: `SaveData` gained four append-only members (rows in Core/Save/SaveRowsV26.cs).
> **The bag and the store purchases are read and written by the game; the special orders are reserved** (see the wiring note at the end of this block). The `v25→v26` step gives
> each list an empty list and sets the counter to 1, so an older save loads with its shelves as the
> calendar says, no order, no bag, and whatever he bought simply in his supplies; nothing else moves.
> Each of the three is something the player did, which cannot be recomputed; shelf counts, deliveries and
> the villagers' buying are still rebuilt from the calendar and the seed (rule 5).
>
> - `StorePurchases` (`StorePurchaseRowDto`: `ShopId`, `ShelfLineId`, `Units` double, `Day` int, `Seconds`
>   double): one row per purchase instant per shelf line, the same four values the shelf's own running
>   record of a draw holds (line, day, seconds, units) plus the shop. Kept in (day, seconds, shop, line)
>   order, the one order they are replayed in. **Data only.** The repair drops a row with no shop or line,
>   a negative day or time, or units that are zero, negative or not finite; sorts; and folds rows equal in
>   shop, line, day and seconds into one with their units added. **The list is not left to grow:** the
>   shelf only looks back a fixed number of days (its ledger's `LookbackDays`), so the writer prunes rows
>   older than that look-back when it saves. The load repair does not prune by age (it has no clock and no
>   shelf to ask).
> - `SpecialOrders` (`SpecialOrderDto`: `OrderId`, `SellerId`, `DeliverToId`, `Lines`, `PaidPrice`,
>   `OrderedAtSeconds`, `OrderedDay`, `DueDay`, `State`; each `SpecialOrderLineDto`: `ListingId`, `Count`,
>   `PaidPrice`) and `NextSpecialOrderNumber`: **reserved, not yet used.** One row per paid order. An order
>   may hold more than one kind of good (`Lines`), and `DeliverToId` names where it is collected (empty =
>   the seller's own counter), so neither answer needs a further version. `OrderId` is
>   `order.<seller>.<n>`, for example `order.seller.leblancs.3`: n is the digits after the LAST dot (the
>   seller id has dots of its own) and comes from the counter, which starts at 1, never goes back and is
>   held above every number on a row. A line's `ListingId` is the **special-order offer's Def id**
>   (`specialorder.*`); the good it stands for is read from that offer, never from the save. `OrderedDay`
>   is the game day he paid (`DayIndex`), saved beside `OrderedAtSeconds` so "due after ordered" compares
>   two saved days and does not drift if the length of a day is retuned. `State` is an int (0 waiting,
>   1 arrived, 2 collected).
>   **Money:** the order's `PaidPrice` is the total and is the figure that stands; each line's `PaidPrice`
>   is what was paid for that line, so one line can be refunded exactly. **The repair never rewrites
>   money.** When the lines' prices do not add up to the order's total, both are kept exactly as they are;
>   reconciling them is the feature's work. The one exception is a negative price (order or line), which
>   reads 0, because it would be a refund that takes money.
>   **A paid order is never dropped by a load**: the repair has no content to look an offer up in and no
>   purse to refund to, so it drops a row only when it carries nothing (no money paid on the order AND no
>   line left). A line is dropped only when it is unusable (no listing, or a count under 1) AND has no price
>   above zero; **a line he paid for is always kept**, and so keeps its order, even if the order's own total
>   reads 0. Lines for one listing fold into the first with counts added and prices added (the lines' sum is
>   unchanged). An unreadable order time, a negative ordered day and a negative due day read 0 (due at
>   once; the due day is never changed to fit the ordered day), a negative count on a kept line reads 0, and
>   an unknown state reads as waiting. Ids are never rewritten. Refunding an order whose offer is gone, and
>   dropping collected rows, are the feature's own work.
> - `ShoppingBags` (`ShoppingBagDto`: `BagDefId`, `Held`, `Region`, `PosX`, `PosY`, `Level`, `HullId`,
>   `ByTheBed`, `Items`; each `BagItemDto`: `SupplyId`, `Count`): one row per bag that holds goods, in his
>   hand (`Held`) or set down at a region, position and storey. A list although there is one bag today.
>   `HullId` is reserved for a bag set down aboard. **Data only.** The goods in a bag stay counted in
>   `SupplyStock`; a row only says which are set aside, so **a damaged or dropped bag row can never lose
>   goods** (the worst case is "found put away") and the repair never touches `SupplyStock`. It drops a
>   bag with no kind, a set-down bag with no region, a position that is not finite or a storey below the
>   ground, items with no id or no count, folds items of one kind, holds each item to what he owns less
>   what earlier bags hold, and drops a bag left empty. A region no scene claims is kept. **A set-down bag
>   must carry its region:** the writer always fills `Region` for a bag that is not in his hand, because the
>   repair drops one that has none (it could never be found again), and its goods are then simply found put
>   away.
>
> **Wiring (no further schema change).** The bag: `ShoppingBagContents` (Core) keeps no state and reads
> and changes `ShoppingBags[0]` directly, so every save point writes the bag as it stands (held, or set
> down with region, position, storey and by-the-bed) and a load needs no adoption step; the picture is
> rebuilt from the row by the player's hands. A set-down bag always has a region (`region.unknown` where
> the game knows none). The purchases: `IslandShelvesHost` (Economy) replaces a shop's rows as each
> purchase is made (`StorePurchaseRows.ReplaceShop`, the repair's own order and fold) and hands them to
> `IslandStoreShelves.ImportPurchases` when the stores are built; rows older than the ledger's lookback are
> dropped. `SpecialOrders` and `NextSpecialOrderNumber` are untouched.
>
> **Opening a v26 save in an older build loses the three lists.** An older build does not know these
> fields: it reads the file without them, holds the version at its own, and writes the file back without
> purchases, orders or bags. Goods in a bag are safe (they are in `SupplyStock`) and the shelves read full
> again, but **a paid order is gone with its money**. Going back a version is not supported for a save that
> holds a paid order.

> **Save schema v27 (clothes, the clothing rack's sales, skills, fitted rod parts: ONE bump for the four
> lists, owner 2026-11-25 "Yes, plan v27"; ADR 0064; field list for the owner in
> `docs/design/save-v27-field-list.md`)**:
> `SaveData` gained four append-only lists (rows in Core/Save/SaveRowsV27.cs). **Data only:** nothing in the
> game reads or writes them yet; the clothing, rod-skill and rod-parts changes wire themselves to the row
> helpers. The `v26→v27` step gives each an empty list, so an older save loads with no garment owned or worn
> (`WornOutfitId` untouched), every rack full, every skill at zero and every rod on its own parts; nothing
> else moves.
>
> - `PlayerClothing` (`PlayerClothingDto`: `PlayerKey`, `OwnedClothing` and `WornClothing`, lists of
>   `clothing.*` ids): one row per player. Worn is a list of ids; the slot is the garment Def's, and the
>   wardrobe keeps one per slot. Helper: `PlayerClothingRows` (`Owned`, `Worn`, `Write`). Repair: empty key
>   is `player.local`; empty ids and repeats dropped; a worn id he does not own is added to owned; rows for one
>   player fold; no id is dropped for being unknown.
> - `ClothingRackSales` (`ClothingRackSaleDto`: `RackId`, `ClothingId`, `Units` int, `Day` int): one row per
>   rack, garment and day, in (day, rack, garment) order. Stock left = the rack Def's stock less the sum of
>   units. No player key (racks are the world's). Helper: `ClothingRackSaleRows` (`Sold`, `Record`). Repair:
>   drop rows with no id, units under 1 or a negative day; sort; fold equal rows, units added.
> - `PlayerSkills` (`PlayerSkillDto`: `PlayerKey`, `SkillId`, `Experience` int): one row per player and
>   skill. The level is derived from experience by the skill Def, never saved. Helper: `PlayerSkillRows`
>   (`Experience`, `SetExperience`). Repair: drop rows with no skill id; empty key is `player.local`;
>   negative experience reads 0; repeats keep the larger.
> - `RodFittings` (`RodFittingDto`: `PlayerKey`, `RodKey` the rod's tool id, `LineId` a `fishing_line.*` id,
>   `ReelId` a `reel.*` id): one row per player and rod he has changed. An empty part id is the rod's own
>   default part, so a rod never fitted has no row. Parts bought stay presence in `OwnedGear` (no new field);
>   consumable spare lines would need counted stock and are not in v27. Helper: `RodFittingRows` (`LineOf`,
>   `ReelOf`, `Fit`; an id whose Def is missing reads as default, the row keeps it). Repair: drop rows with no
>   rod key; empty key is `player.local`; null parts read empty; repeats fold into the first, a later row
>   only filling a part left at default; a row with both parts at default is dropped; unknown ids kept.
>
> **Player keys** (`SavePlayerKeys.Local = "player.local"`, the save's own player): stable ids, never reused.
> A later co-op step adds player records keyed the same way and leaves these rows where they are (ADR 0064 §6).
>
> **Opening a v27 save in an older build loses the four lists** (clothes, rack sales, skill, rod fittings); everything
> else stays.

> **Save schema v28 (the photo album, owner 2026-11-26: "yes build the camera now with photo record added to
> save"; ADR 0066)**: `SaveData` gained ONE append-only list, `Photos` (rows in Core/Save/SaveRowsV28.cs). The
> `v27→v28` step gives it an empty list; nothing else moves.
>
> - `Photos` (`PhotoRecordDto`: `PlayerKey`, `Number` int, `GameTimeSeconds` double, `RegionId`, `Score` int
>   0..100, `Subjects`; each `PhotoSubjectDto`: `SubjectId` a `wildlife.*` id, `Count` int, `Pose` int in
>   `WildlifePose` order, `Score` int 0..100; `Thumbnail` string): one row per kept picture. The record is
>   what was in frame and how good a picture it was; the ONE image is `Thumbnail` (owner 2026-11-26: "yes
>   photoalbum should save small pictures as little poloraids"): Base64 of a two-byte size header and RGB565
>   pixels (`PhotoThumbnail`), its size the camera def's `ThumbnailWidthPx` x `ThumbnailHeightPx` (shipped
>   96 x 68 = 17,412 characters a picture; 60 to an album, about 1 MB a player at the cap; the size stands in each picture, so older 48 x 34 ones stay as they are), empty when
>   none was taken. The PHOTO tab is an album with one print to a leaf, at a whole number of pixels, with what and
>   how many, the day and the place under it. A
>   thumbnail that does not decode is cleared on load and the record kept. `Number` is the album number,
>   unique across the list, never reused (`PhotoAlbumRows.NextNumber` = highest + 1). The album is capped per
>   player by the camera def (`AlbumCapacity`); a full album keeps nothing new. Helper: `PhotoAlbumRows`
>   (`Add`, `Count`, `Find`, `HasQualifying`). Repair: null rows and subjects with no id dropped, a photo left
>   with no subject dropped; empty key is `player.local`; a negative or non-finite time reads 0; counts under
>   1 read 1; an unknown pose reads Diving; scores clamp to 0..100; a repeated or non-positive number is
>   renumbered above the highest; rows are kept in number order. Never improves a picture.
> - **The soft background** (`PhotoSoftBackgroundDef`, Resources `Photography/PhotoSoftBackground`, one asset): `Look` is
>   Off, Soft, or SoftAndCalm (shipped); it works on the view while the camera is up and on the picture as it is
>   kept. Nothing about it is saved. An animal is held sharp by its own outline when its producer also
>   implements `IWildlifePictures`; one that does not goes soft with the rest,
>   so every producer of the game does (a test says so). The same pictures tell what of it can be seen: one
>   behind a building is neither counted, scored nor in focus (`PhotoSeen`, `LeastSeenPixels`);
>   pressed before that is known, the picture is taken at once and named a few frames later, as things
>   stood at the press. Any save finishes it first (`SaveSnapshotting`), so a quit never loses it. Animals darker than what they
>   are seen against are listed in `DarkAnimals`: with only those in focus the ground goes greyer, no darker.
>   In the kept picture the whole ground is lighter by up to `ApartMostSteps` steps when much of the animal is as dark as it.
> - Photo requests (Odile's seals) save nothing of their own: asked, pictured and done are ordinary flags, and
>   "does the album hold one that will do" is read from `Photos` (the `QuestDef` doctrine).
>
> **Opening a v28 save in an older build loses the album**; everything else stays.

> **Save schema v29 (relationships, owner 2026-12-04: "yes build relationships properly, save change is fine";
> ADR 0067)**: `SaveData` gained ONE append-only list, `RelationshipPairs` (rows in Core/Save/SaveRowsV29.cs).
> The `v28→v29` step gives it an empty list; nothing else moves.
>
> - `RelationshipPairs` (`RelationshipPairDto`: `A`, `B` person ids in ordinal order, `npc.*` or `player`;
>   `Strength` int): one row per pair the web of ties holds, in ordinal pair order. The STAGE is never saved:
>   it is worked out from the strength and the config's edges at every read, so a retune moves every save.
>   Shared world state, not per player (the player stands under `RelationshipGraph.PlayerId` for the whole
>   co-op crew), so no player key. Written by `RelationshipDays` after each midnight's apply; on load
>   (`GameLoaded`) the web is rebuilt from the shipped `RelationshipTieDef` seeds and the saved rows are laid
>   over them, so a pre-v29 save (no rows) loads everyone as seeded and a tie added by a later build starts as
>   seeded in an older v29 save. Helper: `RelationshipSaveRows` (`Read`, `Write`). Repair: null rows, rows
>   missing an id or naming one person twice dropped; each pair's ids put in ordinal order; the first row for
>   a pair kept, repeats dropped; rows kept in pair order. A strength is never changed by the repair; the
>   graph clamps it to the config's bounds when it restores (the load stays asset-free).
> - **Not saved:** events recorded since the last midnight (today's talk and gifts). A game saved by sleeping
>   crosses midnight before the wake writes, so it carries them; a quit in the middle of a day loses that
>   day's movement (the gift-day rows of v24 still remember who had a gift today).
>
> **Opening a v29 save in an older build loses the standing** (everyone back to seeded); everything else stays.

> **Save schema v30 (what he carries, what he set down on a deck, and the picking beds; owner-approved save
> changes)**: `SaveData` gained THREE append-only lists, `HeldItems` and `DeckItems` (rows in
> Core/Save/SaveRowsV30.cs) and `PickingBeds` (Core/Save/SavePickingBedRows.cs). The `v29→v30` step gives each an
> empty list; nothing else moves.
>
> - `HeldItems` (`HeldItemDto`: `PlayerKey`, `Hand` as `CarryHandSide`'s int: 1 right, 2 left, 3 both;
>   `KindId` = `ICarriable.DefId`; `InstanceId` = the placed thing's authored id, empty for a landed catch;
>   `Catch` = `HeldCatchDto` rows, a pail's catch or the one catch in the hand; `Litres` = a fuel can's): one
>   row per occupied hand, a two-handed thing one row for both. **Per player**, keyed by `SavePlayerKeys`
>   (the v27 rule); one player today, so every row is `player.local`, and co-op gives each player's hands
>   their own key with no new version. Written by `CarryHands` on `SaveSnapshotting` (raised by the save
>   service just before every write); put back on `GameLoaded` into the saved hand. The shopping bag keeps its
>   own v26 rows and is not written here.
> - `DeckItems` (`DeckItemDto`: `DeckKey`; `KindId`; `InstanceId`; `X`, `Y`, `Z` = the deck spot in the hull's
>   rig metres; `Bearing` = degrees off the bow; `Catch`; `Litres`): one row per thing standing on a deck.
>   Shared world state, not per player. `DeckKey` is the deck's own answer (`DeckSetDownHost.DeckKey`): the
>   hull id for the player's own boat (the key her fuel uses), else the boat's scene and place in it. Written
>   by the deck when something is set down or lifted and on `SaveSnapshotting`; put back at the saved spot,
>   without the placement rule, on load.
> - **Found again, never made twice.** A placed carriable (`ISavedCarriable`: tool, pail, fuel can) registers
>   its authored id in `SavedCarriables` on `Awake`. A load lifts THAT object from its scene spot into the
>   hand or onto the deck, so it is not also at its scene spot; a thing in neither list stays at its scene spot
>   as before. If a region loads while its thing is already in a hand or on a deck, the region's copy removes
>   itself. A thing whose region is not loaded yet waits and is put back when it loads; its row is written
>   again on every save meanwhile (a waiting hand row is let go if he fills that hand). A thing with no
>   authored id (spawned at runtime) cannot be found again and is not saved; a landed catch in the hand is
>   rebuilt from its row with its freshness exact.
> - Helper: `CarriedItemRows` (`Held`, `WriteHeld`, `OnDeck`, `WriteDeck`, `Heal`). Repair (asset-free,
>   idempotent): null rows, rows with no kind, a hand row naming no hand, a deck row with no deck or no id, and
>   non-finite numbers dropped; one player's hand held once (a both-hands row takes both); one placed thing in
>   one place (a hand row beats a deck row; the first of any repeat wins); empty catch rows dropped.
> - `PickingBeds` (`PickingBedRow`: `BedId`; `RegionId`; `TakenAtSeconds` = the pick times still regrowing,
>   never more than the bed holds; `LastPickSeconds` = the latest pick ever): one row per bed with picks still
>   regrowing, **once per world**, not per player. A bed with no row is full; the stock at any time is recomputed
>   from these and the clock (no stock count, no water level). Written by `PickingBedRegistry.WriteTo` on each
>   kept pick and on `SaveSnapshotting`; on load (`LoadFrom`) each bed takes its row back on its first ask, so a
>   bed on a shore not loaded yet keeps its row. A different world seed or a row from later than the clock
>   refills; a row for a bed its shore's host no longer lists is dropped. Repair (`PickingBedRows.Heal`): null,
>   id-less, repeated or non-finite rows dropped; non-finite pick times dropped; a row
>   left with no picks dropped. Trimming to capacity and ignoring a pick after the last pick are the bed's own
>   (`PickingBedSession.Restore`).
> - **Not saved:** things set down ashore away from their scene spot, a tool tucked under his arm while both
>   hands are full (it is back at its scene spot), a fuel can's level while it stands on the ground, and the
>   weight of a catch (every hold's existing rule: the species and freshness are kept).
>
> **Opening a v30 save in an older build loses what was in his hands and on deck, and refills every picking bed**
> (the placed things are back at their scene spots, a held catch is gone); everything else stays.

> **Save schema v31 (moved pallets; owner-approved 2026-12-06)**: `SaveData` gained ONE append-only list,
> `Pallets` (rows in Core/Save/SaveRowsV31.cs). The `v30→v31` step gives it an empty list; nothing else moves.
>
> - `Pallets` (`PalletRowDto`: `PalletId` = the pallet's authored key in its scene, `ILiftable.LiftableId`;
>   `KindId` = its `PalletDef.Id`; `X`, `Y` = where it stands, world metres; `Bearing` = its heading in degrees;
>   `Goods` = `PalletGoodsDto` rows, `GoodId` = `IslandGoodDef.Id` and `Units`): one row per pallet the player has
>   touched, **once per world**, not per player. A pallet is touched once forks lift it or goods are loaded onto
>   it; an untouched pallet writes nothing and stands where its scene puts it, with its authored goods.
> - **Always on the ground.** No lift and no support is saved. A pallet still on a machine's forks when the game
>   is saved is written at the spot and bearing the forks held it, and reloads standing on the ground there (the
>   machine's fork point; the machine comes back with empty forks).
> - Written by the pallet on each lift, set-down and load of goods, and on `SaveSnapshotting`. Put back on
>   `GameLoaded`, and on waking for a region loaded later, once per loaded save blob: the scene's own pallet
>   (found by its key) is moved to the row's spot and bearing and carries exactly the row's goods, found again
>   through `IslandGoodsCatalog` (the goods table by id, Resources/IslandSupply/Goods). A row of another kind is
>   ignored; a pallet on forks at that moment stays with the machine; a good the table no longer has is left
>   off and logged. A pallet with no key cannot be found again and is not saved.
> - Helper: `PalletRows` (`Find`, `Write`, `Heal`). Repair (asset-free, idempotent): null rows, rows with no id
>   or no kind, non-finite spots or bearings, and repeats (the first wins) dropped; goods lines with no good id or
>   a count that is not a finite number above zero dropped.
> - **Not saved:** a pallet's height on the forks, which machine held it, and anything a store takes off a
>   delivered pallet (out of scope: nothing takes goods off a pallet yet).
>
> **Opening a v31 save in an older build puts every pallet back where its scene put it**; everything else stays.

> **Save schema v32 (the player's pot stacks; granted 2026-12-10, ADR 0069)**: `SaveData` gained ONE append-only
> list, `PotStacks` (`PotStackRecord` in Core/Traps/PotStacks.cs). The `v31→v32` step gives it an empty list;
> nothing else moves.
>
> - `PotStacks` (`SpotId` = a wharf spot id from `PlayerPotStacksDef.WharfSpots`, or `spot.player_deck.<hull id>`;
>   `TrapDefId`; `Count`): one row per stack of his own pots. **Owned stays `PotStock`**: a row only says where some
>   of the pots he owns stand. The rest are set (`PlacedTraps`), worked on a deck, in his arms, or in the locker.
> - Written from the stacks' snapshot on `SaveSnapshotting`. A pot in his arms is written back on the stack it
>   came from (else the nearest of his stacks of that trap with room, else left out: in the locker after a load).
>   No held pot is saved. A deck that is not live is never written above the count read for it.
> - Repair (`PotStackRows.Heal`, asset-free, idempotent): null, nameless and empty rows dropped; a repeat of a spot
>   merged when it is the same trap, dropped when not; then no trap may have more stacked than owned less set.
>   When a deck becomes live, a row above its room is trimmed to it; the trimmed pots are in the locker.
> - Nothing is stowed at a load or a purchase: an older save and a bought pot leave every pot in the locker, settable
>   as before. A pot reaches a stack only by his own act ("Bring a pot out" at his wharf spot, one lobster pot per
>   press, capped by the licence allowance over every pot out of the locker). Only a lobster pot hauled for good goes
>   back onto a deck stack; a crab pot goes to the locker.
> - Not saved: the licence tier (data, `PlayerPotStacksDef.LicenceTier`, until the held licence carries one), the
>   pot in his arms, the worked deck pot.
>
> **Opening a v32 save in an older build puts all his pots back in the locker**; everything else stays.

**Recomputed, never saved:** tide height, wind, weather, sea state, visibility (from
`worldSeed + gameTime`), dormant NPC positions, authored geometry, **a boat's effective helm fit and
its depth-sounder reading** (ADR 0030), **which end of a bed the pillow is on** (see below), and
**fish schools** — where the fish are is a function of `(worldSeed, gameTime)` + place + weather like
the tide is, so the finder's marks are never stored (ADR 0025 S3). This is the determinism dividend —
small, robust saves.

> **A bed's PILLOW SIDE is content, not save state — and so the rest anchor did NOT grow a field.**
> A bed declares which end its pillow is on (`PillowSide`, in the interior-prop def's furnishing row);
> the builder resolves it against the room's own facing and hands the bed a `PillowAnchor`, and the
> sleeping pose lays the fisher head-to-pillow from it. It is **declared, never inferred from pixels**
> — the same rule as a house's door anchor, and for the same reason: the bake reports a bed as a
> plain `width × depth` rectangle that is identical at both ends, so the head end only exists because
> the rig says so (`interiorPropRig.js`: *"pillow (head end, −Y front)"*). None of it enters
> `SaveData`: the whole declaration is re-derived from content every time a room is stood, and the v13
> anchor stays exactly what ADR 0037 made it — a region, a storey and the player's own feet, none of
> which moves because a pillow is at one end or the other. **A bed with no declaration fails content
> validation**, because the failure is otherwise silent: the pose falls back to one fixed heading,
> which is right in an unturned room and wrong at the other seven facings, and a sleeper lying the
> wrong way round reads as bad art rather than as a bug.

**Deliberately NOT in that list:** where the player chose to go to sleep (v13 above). Rule 5 keeps
tide/wind/weather out of the save because they are *derivable* from `(worldSeed, gameTime)`; a bed is
derivable from nothing. It is an authored decision by the player, the same family as `WornOutfitId`
(v12) and `PlacedTraps` (v3) — storing it is not a rule-5 violation, and recomputing it is not
possible.

### Save schema v33 (approved 2026-12-20, ADR 0070)

The v31 ground rule still applies to rows without support fields and to pallets on forks.
`PalletRowDto` appends `SupportKind` (0 ground, 2 vehicle bed), `VehicleInstanceId`,
`BayId`, `SlotId`, `Tier` (zero-based) and `LocalBearingDegrees` (relative Z rotation).
The vehicle definition supplies the slot centre and floor height. The existing world pose is
the fallback if the support is missing or invalid. Goods remain on the same row.

`SaveData.RoadVehicles` contains `RoadVehicleRowDto` rows with `VehicleInstanceId`, `Region`,
`X`, `Y` (world metres) and `Bearing` (Z rotation in degrees). One key per persistent placement
across the world. The v32 upgrade starts the list empty, leaving each vehicle at its authored pose.
Every machine the player may take has a key (2026-12-31): the quad, trike and dirt bike at St Peters, and the
borrowed cars, trucks, tractor and eight-wheeler at Nine Mile Creek and Finnigan's Landing. A machine driven by a
`ScheduledTrip` has none: its place is worked out from the clock. A machine never moved writes no row. The row is
also written when her region is switched off, so a save made in another region holds where she was left.
An older build loses vehicle poses and returns supported pallets to the ground.

### Save schema v35 (ADR 0071)

`SaveData.GroundItems` contains `GroundItemDto` rows: `RegionId`; `KindId`; `InstanceId` (the placed thing's
authored id); `X`, `Y` (that region's metres); `Bearing` (compass degrees); `Litres` (a can). At most 64 rows, one
per thing set down ashore; no row means the thing is at its scene spot. A hand row or a deck row for the same thing
wins. A container's catch stays in `StoredContainers`, keyed by the same id. The upgrade starts the list empty.
v34 is kept for the notebook's conversations.

### Save schema v36 (ADR 0072)

`SaveData.BoatPlaces` contains `BoatPlaceDto` rows, one per boat the player owns: `BoatId`; `RegionId`; `X`, `Y` (her
middle, that region's metres); `Heading` (compass degrees of her bow); `Lies` (0 loose or aground, 1 painter to the
ground, 2 made fast, 3 at anchor); `BoatCleatId` and `TiedToId` (made fast); `HeldX`, `HeldY` (the far end of the line,
or the anchor); `LineMetres` (made fast). At most 64 rows. All are written together when he sleeps, and only then; a
load puts each boat there. No row, or one that cannot be used, means her home place (`BoatHomeDef`). The upgrade makes
one row, from the boat he last slept aboard, if there was one.

`SaveData.BoatIce` contains `BoatIceDto` rows, one per boat of his with ice in her hold or her lid on: `BoatId`;
`EndsAtGameSeconds` (the game second the ice gives out, which says how much there is and how far it has melted; 0 for
none); `LidOn`. Written whenever either changes, as the catch is, not at a rest. No row means no ice and an open box,
which is how every older save starts. Rows of a boat he does not own are dropped on a load.

`SaveData.DeckPots` contains `DeckPotDto` rows, one per boat of his with a pot being worked on her deck: `BoatId`;
`TrapDefId`; `InstanceId`, `PlacedAtGameSeconds` and `RegionId` (which pot, when and where she was set); `HauledSeason`,
`HauledDayOfSeason`, `HauledDaysPerSeason` (the day of the haul; 0 days in a season: not known); `Baited`, `BaitId`; and
`Animals`, in the order they came up: `SpeciesId`, `WeightKg`, `Fate` (0 in the pot, 1 on the deck, 2 banded, 3 gone
back), `GrabAttempts`, `DeckSlot`. Written when she comes aboard and before every save, dropped when she leaves the deck. A
row whose pot is also in `PlacedTraps` is dropped on a load.

`SaveData.BoatLights` contains `BoatLightsDto` rows, one per boat of his whose cabin light switch he has pressed: `BoatId`;
`Setting` (1 on, 2 off). No row means the lights keep their own rule.

`SaveData.Numbers` contains `SaveNumberDto` rows: `Key`, `Value` (a double), one row per key. Every key belongs to a
family in [the register](save-number-keys.md); helpers `SaveNumbers` and `SaveNumberKeys`. Repair: drop a row without a
key or a real value and a repeated key; keep an unknown key. Every older save starts with none. The two boat trailers
at Nine Mile Creek have rows in `RoadVehicles` under `trailer.*` keys, written as a vehicle's are.

### Save schema v37 (ADR 0073)

One shape for every ground the player lays out: the lot round the camper now; the cafe, the big lot, buildings and
factory floors later, by new ids only.

`SaveData.PlacedGrounds` contains one `PlacedGroundDto` per ground: `Ground` (its id); `LaidOut` (without it the line only says
something about the ground, such as that he bought it, and the ground is as it was found); `LastId` (the last number given to a
thing of this ground, never given again); `LastTime` (the moment it was
worked up to, in seconds of its own days of 24 hours); `Numbers` and `Words` (by name); `Grass` (text, empty where none
grows); `Patches` (`Kind`, `Col`, `Row`, `Facing`, `Day`); `Loads` (`Goods`, `Count`, `From`, `Across`, `Down` in squares,
`Level`, `Held`, `PlayerKey`, and for a thing that is one of its kind `Id`, `Inside` (goods in it), `Numbers`, `Words`). No row means the ground is as it was first found.

`SaveData.PlacedThings` contains one `PlacedThingDto` per thing standing on one: `Ground`, `Kind`, `Id` (empty where only its
square counts), `Col`, `Row`, `Level`,
`Facing`, `Goods` (name and count), `Numbers` (name and value; a name may repeat, then the order counts), `Words`.

Goods, numbers and words go by name, and the names are append-only like ids. Rows, goods and names a build does not know
are kept and written back. A ground is always written whole, in place of all its earlier rows. Repair
drops a second line for one ground, and a second row only when kind, level, square, heading and id are all alike. The upgrade starts both
lists empty.

## 5. ID & naming conventions

- Def id format: `type.snake_case_name` → `fish.atlantic_cod`, `boat.cape_islander`,
  `region.coddle_cove`, `recipe.salt_cod`, `npc.uncle_ned`.
- Asset file name: PascalCase of the entity (`AtlanticCod.asset`), with `id` set in the asset.
- ids are **append-only and stable** — once shipped in a save, never renamed (add a new one + a
  migration instead).

## 6. How agents add content safely in parallel

1. Create a new asset file in the right `Data/...` folder (one entity per file).
2. Set a unique `id` (check the existing ids; ids are append-only).
3. Fill fields per the relevant `design/` doc; reference other content by id.
4. Register the asset's exact full Def type, existing Unity GUID and stable id in a new
   `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json` file. A new id-bearing Def
   type also gets `<full-type-name>.type.json`, including a type with no assets yet; an existing
   type needs no second declaration. Follow the [addition-file shapes and metadata rules](../../Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/README.md).
   New registrations use these independent files instead of appending to the shared baseline.
   Both identity contract readers validate the baseline plus additions as one inventory, rejecting
   duplicate GUIDs, `(Type, Id)` pairs and type declarations with their source files named.
5. If new art is needed, coordinate with `art-pipeline` (placeholder is fine in M0).
6. Run `DefIdentityLedgerTests`, `DefIdentityContractTests` and `NmcH7ContentValidationTests`,
   plus the EditMode content-validation test (`qa-test` provides one: checks unique ids, resolvable
   references, required fields). Green = safe to commit.

The existing baseline rows remain in place. Converting pending PRs and adding a rule that
enforces a baseline freeze are deferred to a separate integration step.

## 7. Open questions
- Spawn tables: embedded in `RegionDef` vs separate `SpawnTableDef` assets — separate scales
  better once content grows (`economy-sim` + `world-content` to align).
- Localization: keep all display strings in a string-table keyed by id from the start so text can
  be localized later without touching Defs.
